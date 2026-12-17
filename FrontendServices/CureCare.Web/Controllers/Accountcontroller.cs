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
        if (HasRole(user, "Admin"))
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
        if (HasRole(user, "Admin"))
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
    /// Submits the complete doctor registration request directly to DoctorService
    /// (POST api/Doctor/register). DoctorService coordinates with AuthService
    /// internally to create the user account, resolve UserId, and save the profile.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoctorRegister(DoctorRegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var doctorResult = await _doctorApiService.RegisterDoctorProfileAsync(new CreateDoctorRequestDto
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Password = model.Password,
            PhoneNumber = model.PhoneNumber.Trim(),
            Qualification = model.Qualification.Trim(),
            Specialization = model.Specialization.Trim(),
            ExperienceYears = model.ExperienceYears,
            ConsultationFee = model.ConsultationFee,
            City = model.City.Trim(),
            ProfileImageUrl = string.IsNullOrWhiteSpace(model.ProfileImageUrl) ? null : model.ProfileImageUrl.Trim()
        }, cancellationToken);

        if (!doctorResult.Succeeded)
        {
            ApplyApiErrors(doctorResult);
            return View(model);
        }

        TempData["SuccessMessage"] =
            "Doctor registration successful! Your profile is currently Pending admin approval. You can sign in to view your approval status.";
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
        if (!HasRole(user, "Admin"))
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
        return View(new AdminRegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterAdmin(AdminRegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Read setup secret strictly from server-side configuration (User Secrets / env / server config).
        var setupSecret = _configuration["AdminSetup:Secret"];
        if (string.IsNullOrWhiteSpace(setupSecret))
        {
            ModelState.AddModelError(string.Empty, "Admin registration is not configured on the server.");
            return View(model);
        }

        var registerResult = await _authApiService.RegisterAdminAsync(new AuthRegisterRequestDto
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Password = model.Password
        }, setupSecret, cancellationToken);

        if (!registerResult.Succeeded)
        {
            ApplyApiErrors(registerResult);
            return View(model);
        }

        TempData["SuccessMessage"] = "Admin account registered successfully. Please log in.";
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

    private static bool HasRole(LoginResponseModel user, string role) =>
        user.Roles?.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) == true;

    private static string GetDisplayName(LoginResponseModel user) =>
        string.IsNullOrWhiteSpace(user.FullName)
            ? (user.Email ?? "User")
            : user.FullName;

    private static List<Claim> BuildBaseClaims(LoginResponseModel user, string portalRole)
    {
        var authRoles = user.Roles is { Count: > 0 }
            ? string.Join(",", user.Roles)
            : "User";

        return new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, GetDisplayName(user)),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Role, portalRole),
            new("AuthServiceRole", authRoles)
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
