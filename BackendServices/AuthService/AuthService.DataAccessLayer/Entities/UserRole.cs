
namespace AuthService.DataAccessLayer.Entities;

public class UserRole
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Role { get; set; } = string.Empty;

    // Navigation property for the associated user.
    public User User { get; set; } = null!;
}
