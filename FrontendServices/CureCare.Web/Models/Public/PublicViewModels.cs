using System.ComponentModel.DataAnnotations;

namespace CureCare.Web.Models;

public class HomeViewModel
{
    public List<DoctorResponseViewModel> FeaturedDoctors { get; set; } = new();
    public int ApprovedDoctorCount { get; set; }
    public List<string> AvailableSpecializations { get; set; } = new();
    public string? DoctorDirectoryNotice { get; set; }
}

public class FindDoctorsViewModel
{
    public string? Name { get; set; }
    public string? Specialization { get; set; }
    public string? City { get; set; }
    public List<DoctorResponseViewModel> Doctors { get; set; } = new();
    public List<string> AvailableSpecializations { get; set; } = new();
    public List<string> AvailableCities { get; set; } = new();
    public string? ServiceErrorMessage { get; set; }
    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Name) ||
        !string.IsNullOrWhiteSpace(Specialization) ||
        !string.IsNullOrWhiteSpace(City);
}

public class DoctorDetailsViewModel
{
    public DoctorResponseViewModel Doctor { get; set; } = new();
    public List<DoctorResponseViewModel> RelatedDoctors { get; set; } = new();
}

public class ContactFormViewModel
{
    [Required(ErrorMessage = "Your full name is required.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please select a subject.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your message.")]
    [StringLength(1500, MinimumLength = 10, ErrorMessage = "Message must be at least 10 characters.")]
    public string Message { get; set; } = string.Empty;
}
