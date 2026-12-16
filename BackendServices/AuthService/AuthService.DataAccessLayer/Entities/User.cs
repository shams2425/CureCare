namespace AuthService.DataAccessLayer.Entities;

public class User
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }

    // A user can have multiple roles.
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
