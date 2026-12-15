using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminDashboardController : BaseController
{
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
    public async Task<IActionResult> Overview(CancellationToken cancellationToken)
    {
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

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ManageDoctors(
        string? searchQuery,
        string? statusFilter,
        CancellationToken cancellationToken)
    {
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
    public async Task<IActionResult> DoctorApprovals(string? statusFilter, CancellationToken cancellationToken)
    {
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
        CancellationToken cancellationToken)
    {
        var result = await _doctorApiService.UpdateApprovalStatusAsync(doctorId, status, cancellationToken);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"Doctor registration status updated to {status}.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Failed to update doctor approval status.";
        }

        var targetAction = string.Equals(returnAction, nameof(ManageDoctors), StringComparison.OrdinalIgnoreCase)
            ? nameof(ManageDoctors)
            : nameof(DoctorApprovals);

        return RedirectToAction(targetAction, new { statusFilter });
    }

    [HttpGet]
    public async Task<IActionResult> ManagePatients(string? searchQuery, CancellationToken cancellationToken)
    {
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
}
