using System.ComponentModel.DataAnnotations;

namespace CureCare.Web.Models;

public class DoctorDashboardViewModel
{
    public DoctorResponseViewModel? Doctor { get; set; }
    public int PendingRequestsCount { get; set; }
    public int ConfirmedAppointmentsCount { get; set; }
    public bool AppointmentsPendingIntegration { get; set; }
    public string? ServiceErrorMessage { get; set; }
}

public class EditDoctorProfileViewModel
{
    [Required]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone]
    [StringLength(20, MinimumLength = 7)]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Qualification is required.")]
    [StringLength(120, MinimumLength = 2)]
    public string Qualification { get; set; } = string.Empty;

    [Required(ErrorMessage = "Specialization is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string Specialization { get; set; } = string.Empty;

    [Required(ErrorMessage = "Experience years is required.")]
    [Range(0, 70)]
    [Display(Name = "Years of Experience")]
    public int ExperienceYears { get; set; }

    [Required(ErrorMessage = "Consultation fee is required.")]
    [Range(0, 100000)]
    [Display(Name = "Consultation Fee")]
    public decimal ConsultationFee { get; set; }

    [Required(ErrorMessage = "City is required.")]
    [StringLength(80, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Url(ErrorMessage = "Please enter a valid URL.")]
    [Display(Name = "Profile Image URL")]
    public string? ProfileImageUrl { get; set; }

    public string ApprovalStatus { get; set; } = "Pending";
    public bool IsActive { get; set; }
}

public class DoctorApprovalStatusViewModel
{
    public DoctorResponseViewModel? Doctor { get; set; }
    public string? ServiceErrorMessage { get; set; }
}
