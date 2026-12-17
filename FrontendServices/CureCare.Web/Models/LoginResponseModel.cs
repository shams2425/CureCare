namespace CureCare.Web.Models;

/// <summary>
/// Matches AuthService.BusinessLogicLayer.DTOs.LoginResponseDto,
/// with optional JWT fields prepared for future JWT authentication.
/// </summary>
public class LoginResponseModel
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = new();

    // Reserved for future JWT integration
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
