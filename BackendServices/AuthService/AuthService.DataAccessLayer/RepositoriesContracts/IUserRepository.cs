using AuthService.DataAccessLayer.Entities;

namespace AuthService.DataAccessLayer.RepositoriesContracts;

public interface IUserRepository
{
    // Finds a user by their unique ID.
    Task<User?> GetByIdAsync(int id);

    // Finds a user by their email address.
    Task<User?> GetByEmailAsync(string email);

    // Saves a new user to the database.
    Task<User> AddAsync(User user);

    // Updates an existing user's information.
    Task UpdateAsync(User user);

    // Assigns a new role to an existing user.
    Task AddRoleAsync(UserRole userRole);

    // Retrieves all roles assigned to a user.
    Task<List<string>> GetRolesByUserIdAsync(int userId);
}
