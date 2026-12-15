using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class PatientsController : BaseController
{
    private readonly IPatientApiService _patientApiService;

    public PatientsController(IPatientApiService patientApiService)
    {
        _patientApiService = patientApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _patientApiService.GetAllPatientsAsync(cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View("ApiError");
        }

        return View(result.Data ?? new List<PatientResponseViewModel>());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreatePatientViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePatientViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _patientApiService.CreatePatientAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            ApplyApiErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Patient registered successfully.";
        return RedirectToAction("ManagePatients", "AdminDashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await _patientApiService.GetPatientByIdAsync(id, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            if (result.IsServiceUnavailable)
                return View("ApiError");

            return NotFound();
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _patientApiService.GetPatientByIdAsync(id, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            if (result.IsServiceUnavailable)
                return View("ApiError");

            return NotFound();
        }

        var patient = result.Data;
        return View(new UpdatePatientViewModel
        {
            Id = patient.Id,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            BloodGroup = patient.BloodGroup,
            PhoneNumber = patient.PhoneNumber,
            Address = patient.Address
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdatePatientViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _patientApiService.UpdatePatientAsync(id, model, cancellationToken);
        if (!result.Succeeded)
        {
            ApplyApiErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Patient details updated successfully.";
        return RedirectToAction("ManagePatients", "AdminDashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _patientApiService.GetPatientByIdAsync(id, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            if (result.IsServiceUnavailable)
                return View("ApiError");

            return NotFound();
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        var result = await _patientApiService.DeletePatientAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not delete patient.";
            return RedirectToAction("ManagePatients", "AdminDashboard");
        }

        TempData["SuccessMessage"] = "Patient record deleted.";
        return RedirectToAction("ManagePatients", "AdminDashboard");
    }
}
