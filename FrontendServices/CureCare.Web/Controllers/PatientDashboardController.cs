using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

[Authorize(Roles = "Patient,User")]
public class PatientDashboardController : BaseController
{
    private const string LinkedPatientSessionKey = "CureCare.LinkedPatientId";

    private readonly IPatientApiService _patientApiService;
    private readonly IDoctorApiService _doctorApiService;
    private readonly IAppointmentApiService _appointmentApiService;

    public PatientDashboardController(
        IPatientApiService patientApiService,
        IDoctorApiService doctorApiService,
        IAppointmentApiService appointmentApiService)
    {
        _patientApiService = patientApiService;
        _doctorApiService = doctorApiService;
        _appointmentApiService = appointmentApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var model = await BuildProfileViewModelAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkExistingProfile(Guid searchPatientId, CancellationToken cancellationToken)
    {
        if (searchPatientId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Please enter a valid Patient ID to link your record.";
            return RedirectToAction(nameof(Profile));
        }

        var result = await _patientApiService.GetPatientByIdAsync(searchPatientId, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Patient record not found.";
            return RedirectToAction(nameof(Profile));
        }

        HttpContext.Session.SetString(LinkedPatientSessionKey, result.Data.Id.ToString());
        TempData["SuccessMessage"] = $"Linked patient profile for {result.Data.FullName}.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePatientProfile(
        [Bind(Prefix = "NewProfile")] CreatePatientViewModel newProfile,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildProfileViewModelAsync(cancellationToken);
            invalidModel.NewProfile = newProfile;
            return View(nameof(Profile), invalidModel);
        }

        var result = await _patientApiService.CreatePatientAsync(newProfile, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            var errorModel = await BuildProfileViewModelAsync(cancellationToken);
            errorModel.NewProfile = newProfile;
            ApplyApiErrors(result);
            return View(nameof(Profile), errorModel);
        }

        HttpContext.Session.SetString(LinkedPatientSessionKey, result.Data.Id.ToString());
        TempData["SuccessMessage"] = "Your patient profile has been created in PatientService.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePatientProfile(
        [Bind(Prefix = "EditProfile")] UpdatePatientViewModel editProfile,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildProfileViewModelAsync(cancellationToken);
            invalidModel.EditProfile = editProfile;
            return View(nameof(Profile), invalidModel);
        }

        var result = await _patientApiService.UpdatePatientAsync(editProfile.Id, editProfile, cancellationToken);
        if (!result.Succeeded)
        {
            var errorModel = await BuildProfileViewModelAsync(cancellationToken);
            errorModel.EditProfile = editProfile;
            ApplyApiErrors(result);
            return View(nameof(Profile), errorModel);
        }

        TempData["SuccessMessage"] = "Patient profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> SearchDoctors(
        string? name,
        string? specialization,
        string? city,
        CancellationToken cancellationToken)
    {
        var allApprovedTask = _doctorApiService.GetApprovedActiveDoctorsAsync(cancellationToken);
        var searchTask = _doctorApiService.SearchApprovedDoctorsAsync(name, specialization, city, cancellationToken);
        await Task.WhenAll(allApprovedTask, searchTask);

        var allApproved = (await allApprovedTask).Data ?? new List<DoctorResponseViewModel>();
        var searchResult = await searchTask;

        var doctors = searchResult.Succeeded && searchResult.Data is not null
            ? searchResult.Data
                .Where(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase) && d.IsActive)
                .ToList()
            : new List<DoctorResponseViewModel>();

        var model = new PatientSearchDoctorsViewModel
        {
            Name = name,
            Specialization = specialization,
            City = city,
            Doctors = doctors,
            AvailableSpecializations = allApproved
                .Select(d => d.Specialization)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList(),
            AvailableCities = allApproved
                .Select(d => d.City)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList(),
            ServiceErrorMessage = searchResult.Succeeded ? null : searchResult.ErrorMessage
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> BookAppointment(Guid? doctorId, CancellationToken cancellationToken)
    {
        var model = await BuildBookAppointmentModelAsync(doctorId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookAppointment(BookAppointmentViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var hydrated = await BuildBookAppointmentModelAsync(model.DoctorId, cancellationToken);
            model.AvailableDoctors = hydrated.AvailableDoctors;
            model.SelectedDoctor = hydrated.SelectedDoctor;
            model.IsAppointmentServicePending = hydrated.IsAppointmentServicePending;
            return View(model);
        }

        var result = await _appointmentApiService.CreateAppointmentAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            var hydrated = await BuildBookAppointmentModelAsync(model.DoctorId, cancellationToken);
            model.AvailableDoctors = hydrated.AvailableDoctors;
            model.SelectedDoctor = hydrated.SelectedDoctor;
            model.IsAppointmentServicePending = result.IsIntegrationPending;
            model.ServiceMessage = result.ErrorMessage;
            ApplyApiErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Appointment request submitted successfully.";
        return RedirectToAction(nameof(MyAppointments));
    }

    [HttpGet]
    public async Task<IActionResult> MyAppointments(CancellationToken cancellationToken)
    {
        var patientId = GetSessionPatientId();
        var result = await _appointmentApiService.GetPatientAppointmentsAsync(patientId, cancellationToken);

        var upcoming = result.Succeeded && result.Data is not null
            ? result.Data
                .Where(a => !string.Equals(a.Status, "Completed", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(a.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.AppointmentDate)
                .ToList()
            : new List<AppointmentViewModel>();

        return View(new AppointmentListViewModel
        {
            PageTitle = "My Appointments",
            PageSubtitle = "Track your upcoming consultations and pending appointment requests.",
            Appointments = upcoming,
            IsIntegrationPending = result.IsIntegrationPending,
            ServiceMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> AppointmentHistory(CancellationToken cancellationToken)
    {
        var patientId = GetSessionPatientId();
        var result = await _appointmentApiService.GetPatientAppointmentsAsync(patientId, cancellationToken);

        var history = result.Succeeded && result.Data is not null
            ? result.Data
                .Where(a => string.Equals(a.Status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(a.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.AppointmentDate)
                .ToList()
            : new List<AppointmentViewModel>();

        return View(new AppointmentListViewModel
        {
            PageTitle = "Appointment History",
            PageSubtitle = "Review past completed consultations and cancelled visits.",
            Appointments = history,
            IsIntegrationPending = result.IsIntegrationPending,
            ServiceMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    private Guid? GetSessionPatientId()
    {
        var raw = HttpContext.Session.GetString(LinkedPatientSessionKey);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private async Task<PatientProfileViewModel> BuildProfileViewModelAsync(CancellationToken cancellationToken)
    {
        var vm = new PatientProfileViewModel
        {
            AuthUserId = CurrentAuthUserId ?? 0,
            AccountFullName = CurrentUserName,
            AccountEmail = CurrentUserEmail,
            NewProfile = new CreatePatientViewModel
            {
                FullName = CurrentUserName
            }
        };

        var sessionId = GetSessionPatientId();
        if (sessionId.HasValue)
        {
            var singleResult = await _patientApiService.GetPatientByIdAsync(sessionId.Value, cancellationToken);
            if (singleResult.Succeeded && singleResult.Data is not null)
            {
                vm.LinkedPatient = singleResult.Data;
            }
            else if (singleResult.IsServiceUnavailable)
            {
                vm.ServiceErrorMessage = singleResult.ErrorMessage;
            }
        }
        else
        {
            var allPatientsResult = await _patientApiService.GetAllPatientsAsync(cancellationToken);
            if (!allPatientsResult.Succeeded)
            {
                vm.ServiceErrorMessage = allPatientsResult.ErrorMessage;
            }
            else if (allPatientsResult.Data is not null)
            {
                var match = allPatientsResult.Data.FirstOrDefault(p =>
                    string.Equals(p.FullName, CurrentUserName, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    vm.LinkedPatient = match;
                    HttpContext.Session.SetString(LinkedPatientSessionKey, match.Id.ToString());
                }
            }
        }

        if (vm.LinkedPatient is not null)
        {
            vm.EditProfile = new UpdatePatientViewModel
            {
                Id = vm.LinkedPatient.Id,
                FullName = vm.LinkedPatient.FullName,
                DateOfBirth = vm.LinkedPatient.DateOfBirth,
                Gender = vm.LinkedPatient.Gender,
                BloodGroup = vm.LinkedPatient.BloodGroup,
                PhoneNumber = vm.LinkedPatient.PhoneNumber,
                Address = vm.LinkedPatient.Address
            };
        }

        return vm;
    }

    private async Task<BookAppointmentViewModel> BuildBookAppointmentModelAsync(
        Guid? doctorId,
        CancellationToken cancellationToken)
    {
        var doctorsResult = await _doctorApiService.GetApprovedActiveDoctorsAsync(cancellationToken);
        var doctors = doctorsResult.Succeeded && doctorsResult.Data is not null
            ? doctorsResult.Data
            : new List<DoctorResponseViewModel>();

        var selected = doctorId.HasValue
            ? doctors.FirstOrDefault(d => d.Id == doctorId.Value)
            : null;

        return new BookAppointmentViewModel
        {
            DoctorId = selected?.Id ?? doctorId,
            PatientId = GetSessionPatientId(),
            PatientName = CurrentUserName,
            AppointmentDate = DateTime.Today.AddDays(1),
            SelectedDoctor = selected,
            AvailableDoctors = doctors,
            IsAppointmentServicePending = !_appointmentApiService.IsConfigured,
            ServiceMessage = doctorsResult.Succeeded ? null : doctorsResult.ErrorMessage
        };
    }
}
