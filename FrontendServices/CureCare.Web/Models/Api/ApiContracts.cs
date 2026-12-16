namespace CureCare.Web.Models;

public class AuthRegisterRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthLoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Matches the updated DoctorService POST /api/Doctor/register request contract.
/// AuthService user creation and UserId resolution happen internally via DoctorService.
/// </summary>
public class CreateDoctorRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal ConsultationFee { get; set; }
    public string City { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
}

/// <summary>
/// Matches DoctorService.BusinessLogicLayer.DTOs.UpdateDoctorDto.
/// </summary>
public class UpdateDoctorRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal ConsultationFee { get; set; }
    public string City { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
}

/// <summary>
/// Matches DoctorService.BusinessLogicLayer.DTOs.DoctorResponseDto.
/// </summary>
public class DoctorResponseViewModel
{
    public Guid Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal ConsultationFee { get; set; }
    public string City { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
    public string ApprovalStatus { get; set; } = "Pending";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
