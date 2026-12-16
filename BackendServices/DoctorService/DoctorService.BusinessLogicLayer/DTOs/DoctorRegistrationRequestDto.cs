
using System.ComponentModel.DataAnnotations;

namespace DoctorService.BusinessLogicLayer.DTOs;

public class DoctorRegistrationRequestDto
{
    // AuthService account details.
    [Required]
    public string? FullName { get; set; }

    [Required]
    [EmailAddress]
    public string? Email { get; set; }

    [Required]
    [MinLength(8)]
    public string? Password { get; set; }

    // Doctor profile details.
    [Required]
    public string? PhoneNumber { get; set; }

    [Required]
    public string? Qualification { get; set; }

    [Required]
    public string? Specialization { get; set; }

    [Range(0, 60)]
    public int ExperienceYears { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal ConsultationFee { get; set; }

    [Required]
    public string? City { get; set; }

    public string? ProfileImageUrl { get; set; }
}
