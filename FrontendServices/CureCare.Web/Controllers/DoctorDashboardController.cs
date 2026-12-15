using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorDashboardController : BaseController
{
    private readonly IDoctorApiService _doctorApiService;
    private readonly IAppointmentApiService _appointmentApiService;

    public DoctorDashboardController(
        IDoctorApiService doctorApiService,
        IAppointmentApiService appointmentApiService)
    {
        _doctorApiService = doctorApiService;
        _appointmentApiService = appointmentApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var (doctor, error) = await LoadCurrentDoctorAsync(cancellationToken);
        var model = new DoctorDashboardViewModel
        {
            Doctor = doctor,
            ServiceErrorMessage = error,
            AppointmentsPendingIntegration = !_appointmentApiService.IsConfigured
        };

        if (doctor is not null && _appointmentApiService.IsConfigured)
        {
            var apptResult = await _appointmentApiService.GetDoctorAppointmentsAsync(
                doctor.Id, cancellationToken);
            if (apptResult.Succeeded && apptResult.Data is not null)
            {
                model.PendingRequestsCount = apptResult.Data.Count(a =>
                    string.Equals(a.Status, "Pending", StringComparison.OrdinalIgnoreCase));
                model.ConfirmedAppointmentsCount = apptResult.Data.Count(a =>
                    string.Equals(a.Status, "Confirmed", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.Status, "Approved", StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                model.AppointmentsPendingIntegration = apptResult.IsIntegrationPending;
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile(CancellationToken cancellationToken)
    {
        var (doctor, error) = await LoadCurrentDoctorAsync(cancellationToken);
        if (doctor is null)
        {
            TempData["ErrorMessage"] = error ?? "Unable to load your doctor profile.";
            return RedirectToAction(nameof(Profile));
        }

        return View(new EditDoctorProfileViewModel
        {
            Id = doctor.Id,
            FullName = doctor.FullName,
            Email = doctor.Email,
            PhoneNumber = doctor.PhoneNumber,
            Qualification = doctor.Qualification,
            Specialization = doctor.Specialization,
            ExperienceYears = doctor.ExperienceYears,
            ConsultationFee = doctor.ConsultationFee,
            City = doctor.City,
            ProfileImageUrl = doctor.ProfileImageUrl,
            ApprovalStatus = doctor.ApprovalStatus,
            IsActive = doctor.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(EditDoctorProfileViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _doctorApiService.UpdateDoctorAsync(model.Id, new UpdateDoctorRequestDto
        {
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

        if (!result.Succeeded)
        {
            ApplyApiErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Your professional profile has been updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> AppointmentRequests(CancellationToken cancellationToken)
    {
        var (doctor, error) = await LoadCurrentDoctorAsync(cancellationToken);
        if (doctor is null)
        {
            return View(new AppointmentListViewModel
            {
                PageTitle = "Appointment Requests",
                PageSubtitle = "Review incoming patient consultation requests.",
                ServiceMessage = error ?? "Doctor profile could not be loaded."
            });
        }

        var result = await _appointmentApiService.GetDoctorAppointmentsAsync(doctor.Id, cancellationToken);
        var requests = result.Succeeded && result.Data is not null
            ? result.Data.Where(a => string.Equals(a.Status, "Pending", StringComparison.OrdinalIgnoreCase)).ToList()
            : new List<AppointmentViewModel>();

        return View(new AppointmentListViewModel
        {
            PageTitle = "Appointment Requests",
            PageSubtitle = "Accept or decline incoming patient appointment requests.",
            Appointments = requests,
            IsIntegrationPending = result.IsIntegrationPending,
            ServiceMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAppointmentStatus(Guid appointmentId, string status, CancellationToken cancellationToken)
    {
        var result = await _appointmentApiService.UpdateAppointmentStatusAsync(appointmentId, status, cancellationToken);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"Appointment marked as {status}.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not update appointment status.";
        }

        return RedirectToAction(nameof(AppointmentRequests));
    }

    [HttpGet]
    public async Task<IActionResult> MyAppointments(CancellationToken cancellationToken)
    {
        var (doctor, error) = await LoadCurrentDoctorAsync(cancellationToken);
        if (doctor is null)
        {
            return View(new AppointmentListViewModel
            {
                PageTitle = "My Appointments",
                PageSubtitle = "Confirmed and completed patient consultations.",
                ServiceMessage = error ?? "Doctor profile could not be loaded."
            });
        }

        var result = await _appointmentApiService.GetDoctorAppointmentsAsync(doctor.Id, cancellationToken);
        var appointments = result.Succeeded && result.Data is not null
            ? result.Data.Where(a => !string.Equals(a.Status, "Pending", StringComparison.OrdinalIgnoreCase)).ToList()
            : new List<AppointmentViewModel>();

        return View(new AppointmentListViewModel
        {
            PageTitle = "My Appointments",
            PageSubtitle = "View your confirmed, completed, and cancelled consultations.",
            Appointments = appointments,
            IsIntegrationPending = result.IsIntegrationPending,
            ServiceMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> ApprovalStatus(CancellationToken cancellationToken)
    {
        var (doctor, error) = await LoadCurrentDoctorAsync(cancellationToken);
        return View(new DoctorApprovalStatusViewModel
        {
            Doctor = doctor,
            ServiceErrorMessage = error
        });
    }

    private async Task<(DoctorResponseViewModel? Doctor, string? ErrorMessage)> LoadCurrentDoctorAsync(
        CancellationToken cancellationToken)
    {
        if (CurrentAuthUserId.HasValue)
        {
            var byUser = await _doctorApiService.GetDoctorByUserIdAsync(CurrentAuthUserId.Value, cancellationToken);
            if (byUser.Succeeded && byUser.Data is not null)
                return (byUser.Data, null);

            if (!CurrentDoctorId.HasValue)
                return (null, byUser.ErrorMessage);
        }

        if (CurrentDoctorId.HasValue)
        {
            var byId = await _doctorApiService.GetDoctorByIdAsync(CurrentDoctorId.Value, cancellationToken);
            return (byId.Data, byId.Succeeded ? null : byId.ErrorMessage);
        }

        return (null, "Doctor identity could not be resolved from your session.");
    }
}
