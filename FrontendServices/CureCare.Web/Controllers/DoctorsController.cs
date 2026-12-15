using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

/// <summary>
/// Public doctor directory and profile pages.
/// Displays only Approved and Active doctors.
/// </summary>
public class DoctorsController : BaseController
{
    private readonly IDoctorApiService _doctorApiService;

    public DoctorsController(IDoctorApiService doctorApiService)
    {
        _doctorApiService = doctorApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? name,
        string? specialization,
        string? city,
        CancellationToken cancellationToken)
    {
        var allApprovedTask = _doctorApiService.GetApprovedActiveDoctorsAsync(cancellationToken);
        var filteredTask = _doctorApiService.SearchApprovedDoctorsAsync(name, specialization, city, cancellationToken);

        await Task.WhenAll(allApprovedTask, filteredTask);

        var allApprovedResult = await allApprovedTask;
        var filteredResult = await filteredTask;

        var allApproved = allApprovedResult.Succeeded && allApprovedResult.Data is not null
            ? allApprovedResult.Data
            : new List<DoctorResponseViewModel>();

        // Ensure public search results strictly show Approved and Active doctors
        var doctors = filteredResult.Succeeded && filteredResult.Data is not null
            ? filteredResult.Data
                .Where(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase) && d.IsActive)
                .ToList()
            : new List<DoctorResponseViewModel>();

        var model = new FindDoctorsViewModel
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
            ServiceErrorMessage = filteredResult.Succeeded ? null : filteredResult.ErrorMessage
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var doctorResult = await _doctorApiService.GetDoctorByIdAsync(id, cancellationToken);
        if (!doctorResult.Succeeded || doctorResult.Data is null)
        {
            if (doctorResult.IsServiceUnavailable)
            {
                TempData["ErrorMessage"] = doctorResult.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            return NotFound();
        }

        var doctor = doctorResult.Data;
        var isPubliclyVisible =
            string.Equals(doctor.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase) &&
            doctor.IsActive;

        if (!isPubliclyVisible && !User.IsInRole("Admin"))
        {
            return NotFound();
        }

        var allApprovedResult = await _doctorApiService.GetApprovedActiveDoctorsAsync(cancellationToken);
        var related = allApprovedResult.Succeeded && allApprovedResult.Data is not null
            ? allApprovedResult.Data
                .Where(d => d.Id != doctor.Id &&
                            string.Equals(d.Specialization, doctor.Specialization, StringComparison.OrdinalIgnoreCase))
                .Take(3)
                .ToList()
            : new List<DoctorResponseViewModel>();

        return View(new DoctorDetailsViewModel
        {
            Doctor = doctor,
            RelatedDoctors = related
        });
    }
}
