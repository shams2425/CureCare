using System.ComponentModel.DataAnnotations;

namespace CureCare.Web.Models;

public class DoctorRegisterViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Phone number must be between 7 and 20 characters.")]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Qualification is required.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Qualification (e.g., MBBS, MD)")]
    public string Qualification { get; set; } = string.Empty;

    [Required(ErrorMessage = "Specialization is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string Specialization { get; set; } = string.Empty;

    [Required(ErrorMessage = "Years of experience is required.")]
    [Range(0, 70, ErrorMessage = "Experience must be between 0 and 70 years.")]
    [Display(Name = "Years of Experience")]
    public int ExperienceYears { get; set; }

    [Required(ErrorMessage = "Consultation fee is required.")]
    [Range(0, 100000, ErrorMessage = "Consultation fee must be a positive amount.")]
    [Display(Name = "Consultation Fee")]
    public decimal ConsultationFee { get; set; }

    [Required(ErrorMessage = "City is required.")]
    [StringLength(80, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Url(ErrorMessage = "Please enter a valid image URL.")]
    [Display(Name = "Profile Image URL (Optional)")]
    public string? ProfileImageUrl { get; set; }
}
