using System.Security.Claims;
using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

public class AccountController : BaseController
{
    private readonly IAuthApiService _authApiService;
    private readonly IDoctorApiService _doctorApiService;
    private readonly IConfiguration _configuration;

    public AccountController(
        IAuthApiService authApiService,
        IDoctorApiService doctorApiService,
        IConfiguration configuration)
    {
        _authApiService = authApiService;
        _doctorApiService = doctorApiService;
        _configuration = configuration;
    }

    // ==================== PATIENT AUTH ====================

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpGet]
    public IActionResult PatientLogin(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View("Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View("Login", model);

        var loginResult = await _authApiService.LoginAsync(new AuthLoginRequestDto
        {
            Email = model.Email!,
            Password = model.Password!
        }, cancellationToken);

        if (!loginResult.Succeeded || loginResult.Data is null)
        {
            ApplyApiErrors(loginResult);
            return View("Login", model);
        }

        var user = loginResult.Data;
        if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Please use Admin Login for an Admin account.");
            return View("Login", model);
        }

        var claims = BuildBaseClaims(user, "Patient");
        await SignInCookieAsync(claims, user.Token);

        TempData["SuccessMessage"] = $"Welcome back, {GetDisplayName(user)}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Profile", "PatientDashboard");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpGet]
    public IActionResult PatientRegister()
    {
        return View("Register");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return View("Register", model);

        var registerResult = await _authApiService.RegisterAsync(new AuthRegisterRequestDto
        {
            FullName = model.FullName!,
            Email = model.Email!,
            Password = model.Password!
        }, cancellationToken);

        if (!registerResult.Succeeded)
        {
            ApplyApiErrors(registerResult);
            return View("Register", model);
        }

        TempData["SuccessMessage"] = "Patient account created successfully. Please log in to continue.";
        return RedirectToAction(nameof(Login));
    }

    // ==================== DOCTOR AUTH ====================

    [HttpGet]
    public IActionResult DoctorLogin(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoctorLogin(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var loginResult = await _authApiService.LoginAsync(new AuthLoginRequestDto
        {
            Email = model.Email!,
            Password = model.Password!
        }, cancellationToken);

        if (!loginResult.Succeeded || loginResult.Data is null)
        {
            ApplyApiErrors(loginResult);
            return View(model);
        }

        var user = loginResult.Data;
        if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Please use Admin Login for an Admin account.");
            return View(model);
        }

        // Verify doctor profile exists in DoctorService via AuthService UserId
        var doctorProfileResult = await _doctorApiService.GetDoctorByUserIdAsync(user.Id, cancellationToken);
        if (!doctorProfileResult.Succeeded || doctorProfileResult.Data is null)
        {
            var errorMsg = doctorProfileResult.IsServiceUnavailable
                ? doctorProfileResult.ErrorMessage!
                : "No doctor profile is linked to this account yet. Please register as a doctor or sign in via Patient Login.";

            ModelState.AddModelError(string.Empty, errorMsg);
            return View(model);
        }

        var doctor = doctorProfileResult.Data;
        var claims = BuildBaseClaims(user, "Doctor");
        claims.Add(new Claim("DoctorId", doctor.Id.ToString()));
        claims.Add(new Claim("ApprovalStatus", doctor.ApprovalStatus));

        await SignInCookieAsync(claims, user.Token);

        TempData["SuccessMessage"] = $"Welcome back, Dr. {doctor.FullName}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Profile", "DoctorDashboard");
    }

    [HttpGet]
    public IActionResult DoctorRegister()
    {
        return View(new DoctorRegisterViewModel());
    }

    /// <summary>
    /// Registers a doctor account in AuthService, retrieves the created UserId,
    /// and creates the professional profile in DoctorService (status defaults to Pending).
    /// Unified backend orchestration via API Gateway/saga remains pending on the backend.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoctorRegister(DoctorRegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Step 1: Create AuthService user account
        var authRegisterResult = await _authApiService.RegisterAsync(new AuthRegisterRequestDto
        {
            FullName = model.FullName,
            Email = model.Email,
            Password = model.Password
        }, cancellationToken);

        if (!authRegisterResult.Succeeded)
        {
            ApplyApiErrors(authRegisterResult);
            return View(model);
        }

        // Step 2: Obtain the newly created UserId via AuthService login
        // (Pending unified backend doctor registration orchestration)
        var authLoginResult = await _authApiService.LoginAsync(new AuthLoginRequestDto
        {
            Email = model.Email,
            Password = model.Password
        }, cancellationToken);

        if (!authLoginResult.Succeeded || authLoginResult.Data is null || authLoginResult.Data.Id <= 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your login account was created in AuthService, but we could not retrieve your UserId to complete DoctorService registration. Please contact support.");
            return View(model);
        }

        // Step 3: Create Doctor profile in DoctorService (ApprovalStatus = Pending)
        var doctorResult = await _doctorApiService.RegisterDoctorProfileAsync(new CreateDoctorRequestDto
        {
            UserId = authLoginResult.Data.Id,
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Qualification = model.Qualification,
            Specialization = model.Specialization,
            ExperienceYears = model.ExperienceYears,
            ConsultationFee = model.ConsultationFee,
            City = model.City,
            ProfileImageUrl = string.IsNullOrWhiteSpace(model.ProfileImageUrl) ? null : model.ProfileImageUrl.Trim()
        }, cancellationToken);

        if (!doctorResult.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                $"Auth account created, but DoctorService profile creation failed: {doctorResult.ErrorMessage}");
            return View(model);
        }

        TempData["SuccessMessage"] =
            "Doctor registration submitted! Your profile is currently Pending admin approval. You can sign in to view your approval status.";
        return RedirectToAction(nameof(DoctorLogin));
    }

    // ==================== ADMIN AUTH ====================

    [HttpGet]
    public IActionResult AdminLogin(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminLogin(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var loginResult = await _authApiService.LoginAsync(new AuthLoginRequestDto
        {
            Email = model.Email!,
            Password = model.Password!
        }, cancellationToken);

        if (!loginResult.Succeeded || loginResult.Data is null)
        {
            ApplyApiErrors(loginResult);
            return View(model);
        }

        var user = loginResult.Data;
        if (!string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "This account is not registered as an Admin.");
            return View(model);
        }

        var claims = BuildBaseClaims(user, "Admin");
        await SignInCookieAsync(claims, user.Token);

        TempData["SuccessMessage"] = $"Welcome back, {GetDisplayName(user)}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Overview", "AdminDashboard");
    }

    [HttpGet]
    public IActionResult RegisterAdmin()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterAdmin(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var setupSecret = _configuration["AdminSetup:Secret"];
        if (string.IsNullOrWhiteSpace(setupSecret))
        {
            ModelState.AddModelError(string.Empty, "Admin registration is not configured.");
            return View(model);
        }

        var registerResult = await _authApiService.RegisterAdminAsync(new AuthRegisterRequestDto
        {
            FullName = model.FullName!,
            Email = model.Email!,
            Password = model.Password!
        }, setupSecret, cancellationToken);

        if (!registerResult.Succeeded)
        {
            ApplyApiErrors(registerResult);
            return View(model);
        }

        TempData["SuccessMessage"] = "Admin registered successfully. Please log in.";
        return RedirectToAction(nameof(AdminLogin));
    }

    // ==================== SHARED ====================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("CureCareCookie");
        HttpContext.Session.Clear();
        TempData["SuccessMessage"] = "You have logged out successfully.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private static string GetDisplayName(LoginResponseModel user) =>
        string.IsNullOrWhiteSpace(user.FullName)
            ? (user.Email ?? "User")
            : user.FullName;

    private static List<Claim> BuildBaseClaims(LoginResponseModel user, string portalRole)
    {
        return new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, GetDisplayName(user)),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Role, portalRole),
            new("AuthServiceRole", user.Role ?? "User")
        };
    }

    private async Task SignInCookieAsync(IEnumerable<Claim> claims, string? jwtToken)
    {
        var identity = new ClaimsIdentity(claims, "CureCareCookie");
        var principal = new ClaimsPrincipal(identity);
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = true
        };

        // Store future JWT access token when AuthService begins issuing tokens
        if (!string.IsNullOrWhiteSpace(jwtToken))
        {
            properties.StoreTokens(new[]
            {
                new AuthenticationToken { Name = "access_token", Value = jwtToken }
            });
        }

        await HttpContext.SignInAsync("CureCareCookie", principal, properties);
    }
}
