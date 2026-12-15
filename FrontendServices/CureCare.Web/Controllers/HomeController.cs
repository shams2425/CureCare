using System.Diagnostics;
using CureCare.Web.Models;
using CureCare.Web.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

public class HomeController : BaseController
{
    private readonly IDoctorApiService _doctorApiService;

    public HomeController(IDoctorApiService doctorApiService)
    {
        _doctorApiService = doctorApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var doctorsResult = await _doctorApiService.GetApprovedActiveDoctorsAsync(cancellationToken);

        var doctors = doctorsResult.Succeeded && doctorsResult.Data is not null
            ? doctorsResult.Data
            : new List<DoctorResponseViewModel>();

        var model = new HomeViewModel
        {
            FeaturedDoctors = doctors.Take(6).ToList(),
            ApprovedDoctorCount = doctors.Count,
            AvailableSpecializations = doctors
                .Select(d => d.Specialization)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList(),
            DoctorDirectoryNotice = doctorsResult.Succeeded ? null : doctorsResult.ErrorMessage
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult About()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact()
    {
        return View(new ContactFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Contact(ContactFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        TempData["SuccessMessage"] =
            "Thank you for contacting CureCare. Our patient care desk has received your inquiry and will respond shortly.";

        return RedirectToAction(nameof(Contact));
    }

    [HttpGet]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
