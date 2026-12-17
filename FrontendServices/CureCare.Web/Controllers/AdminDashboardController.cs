using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminDashboardController : BaseController
{
    private static readonly HashSet<string> AllowedApprovalStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "Approved", "Rejected", "Pending" };

    private readonly IDoctorApiService _doctorApiService;
    private readonly IPatientApiService _patientApiService;
    private readonly IAppointmentApiService _appointmentApiService;

    public AdminDashboardController(
        IDoctorApiService doctorApiService,
        IPatientApiService patientApiService,
        IAppointmentApiService appointmentApiService)
    {
        _doctorApiService = doctorApiService;
        _patientApiService = patientApiService;
        _appointmentApiService = appointmentApiService;
    }

    [HttpGet]
    public Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Overview(cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var doctorsTask = _doctorApiService.GetAllDoctorsAsync(cancellationToken);
        var patientsTask = _patientApiService.GetAllPatientsAsync(cancellationToken);
        var appointmentsTask = _appointmentApiService.GetAllAppointmentsAsync(cancellationToken);

        await Task.WhenAll(doctorsTask, patientsTask, appointmentsTask);

        var doctorsResult = await doctorsTask;
        var patientsResult = await patientsTask;
        var appointmentsResult = await appointmentsTask;

        var doctors = doctorsResult.Succeeded && doctorsResult.Data is not null
            ? doctorsResult.Data
            : new List<DoctorResponseViewModel>();

        var patients = patientsResult.Succeeded && patientsResult.Data is not null
            ? patientsResult.Data
            : new List<PatientResponseViewModel>();

        var model = new AdminDashboardViewModel
        {
            TotalDoctors = doctors.Count,
            ApprovedDoctors = doctors.Count(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)),
            PendingDoctors = doctors.Count(d => string.Equals(d.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)),
            RejectedDoctors = doctors.Count(d => string.Equals(d.ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)),
            ActiveDoctors = doctors.Count(d => d.IsActive),
            TotalPatients = patients.Count,
            TotalAppointments = appointmentsResult.Succeeded && appointmentsResult.Data is not null
                ? appointmentsResult.Data.Count
                : 0,
            AppointmentsPendingIntegration = !_appointmentApiService.IsConfigured || appointmentsResult.IsIntegrationPending,
            PendingDoctorList = doctors
                .Where(d => string.Equals(d.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(d => d.CreatedAt)
                .Take(6)
                .ToList(),
            RecentPatients = patients
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .ToList(),
            DoctorServiceError = doctorsResult.Succeeded ? null : doctorsResult.ErrorMessage,
            PatientServiceError = patientsResult.Succeeded ? null : patientsResult.ErrorMessage
        };

        return View("Overview", model);
    }

    [HttpGet]
    public async Task<IActionResult> ManageDoctors(
        string? searchQuery,
        string? statusFilter,
        CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var result = await _doctorApiService.GetAllDoctorsAsync(cancellationToken);
        var allDoctors = result.Succeeded && result.Data is not null
            ? result.Data
            : new List<DoctorResponseViewModel>();

        IEnumerable<DoctorResponseViewModel> filtered = allDoctors;

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            filtered = filtered.Where(d =>
                string.Equals(d.ApprovalStatus, statusFilter.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var q = searchQuery.Trim();
            filtered = filtered.Where(d =>
                d.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.Specialization.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.Qualification.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.City.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.Email.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return View(new AdminManageDoctorsViewModel
        {
            SearchQuery = searchQuery,
            StatusFilter = statusFilter,
            Doctors = filtered.OrderByDescending(d => d.CreatedAt).ToList(),
            TotalCount = allDoctors.Count,
            ApprovedCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)),
            PendingCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)),
            RejectedCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)),
            ServiceErrorMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> DoctorDetails(
        Guid id,
        string? returnAction = null,
        string? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var result = await _doctorApiService.GetDoctorByIdAsync(id, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            if (result.IsServiceUnavailable)
            {
                return View(new AdminDoctorDetailsViewModel
                {
                    ServiceErrorMessage = result.ErrorMessage,
                    ReturnAction = returnAction,
                    StatusFilter = statusFilter
                });
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "Doctor profile not found.";
            return RedirectToAction(nameof(ManageDoctors), new { statusFilter });
        }

        return View(new AdminDoctorDetailsViewModel
        {
            Doctor = result.Data,
            ReturnAction = returnAction,
            StatusFilter = statusFilter
        });
    }

    [HttpGet]
    public async Task<IActionResult> DoctorApprovals(string? statusFilter, CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var effectiveStatus = string.IsNullOrWhiteSpace(statusFilter) ? "Pending" : statusFilter.Trim();
        var result = await _doctorApiService.GetAllDoctorsAsync(cancellationToken);
        var allDoctors = result.Succeeded && result.Data is not null
            ? result.Data
            : new List<DoctorResponseViewModel>();

        var filtered = string.Equals(effectiveStatus, "All", StringComparison.OrdinalIgnoreCase)
            ? allDoctors
            : allDoctors.Where(d => string.Equals(d.ApprovalStatus, effectiveStatus, StringComparison.OrdinalIgnoreCase));

        return View(new AdminManageDoctorsViewModel
        {
            StatusFilter = effectiveStatus,
            Doctors = filtered.OrderByDescending(d => d.CreatedAt).ToList(),
            TotalCount = allDoctors.Count,
            ApprovedCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)),
            PendingCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)),
            RejectedCount = allDoctors.Count(d => string.Equals(d.ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)),
            ServiceErrorMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDoctorApproval(
        Guid doctorId,
        string status,
        string? returnAction,
        string? statusFilter,
        string? searchQuery,
        CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        if (doctorId == Guid.Empty || string.IsNullOrWhiteSpace(status) || !AllowedApprovalStatuses.Contains(status.Trim()))
        {
            TempData["ErrorMessage"] = "Invalid doctor approval request.";
            return RedirectToAction(nameof(ManageDoctors), new { statusFilter, searchQuery });
        }

        var normalizedStatus = AllowedApprovalStatuses.First(s =>
            string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase));

        var result = await _doctorApiService.UpdateApprovalStatusAsync(doctorId, normalizedStatus, cancellationToken);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"Doctor registration status updated to {normalizedStatus}.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Failed to update doctor approval status.";
        }

        if (string.Equals(returnAction, nameof(DoctorDetails), StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(DoctorDetails), new { id = doctorId, statusFilter });
        }

        if (string.Equals(returnAction, nameof(Overview), StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(Overview));
        }

        if (string.Equals(returnAction, nameof(DoctorApprovals), StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(DoctorApprovals), new { statusFilter });
        }

        return RedirectToAction(nameof(ManageDoctors), new { statusFilter, searchQuery });
    }

    [HttpGet]
    public async Task<IActionResult> ManagePatients(string? searchQuery, CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var result = await _patientApiService.GetAllPatientsAsync(cancellationToken);
        var patients = result.Succeeded && result.Data is not null
            ? result.Data
            : new List<PatientResponseViewModel>();

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var q = searchQuery.Trim();
            patients = patients.Where(p =>
                p.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.PhoneNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(p.BloodGroup) && p.BloodGroup.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        return View(new AdminManagePatientsViewModel
        {
            SearchQuery = searchQuery,
            Patients = patients.OrderByDescending(p => p.CreatedAt).ToList(),
            ServiceErrorMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> ManageAppointments(string? statusFilter, CancellationToken cancellationToken)
    {
        if (!IsServerAdminAuthorized())
            return Forbid();

        var result = await _appointmentApiService.GetAllAppointmentsAsync(cancellationToken);
        var appointments = result.Succeeded && result.Data is not null
            ? result.Data
            : new List<AppointmentViewModel>();

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            appointments = appointments
                .Where(a => string.Equals(a.Status, statusFilter.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return View(new AdminManageAppointmentsViewModel
        {
            StatusFilter = statusFilter,
            Appointments = appointments.OrderByDescending(a => a.AppointmentDate).ToList(),
            IsIntegrationPending = result.IsIntegrationPending,
            ServiceMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    private bool IsServerAdminAuthorized() =>
        User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
}
