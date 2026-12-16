
using AuthService.DataAccessLayer.Data;
using AuthService.DataAccessLayer.Entities;
using AuthService.DataAccessLayer.RepositoriesContracts;
using Microsoft.EntityFrameworkCore;

namespace AuthService.DataAccessLayer.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AuthDbContext _db;

    public UserRepository(AuthDbContext db)
    {
        _db = db;
    }

    public async Task<User> AddAsync(User user)
    {
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _db.Users
            .Include(user => user.UserRoles)
            .FirstOrDefaultAsync(user => user.Email == email);
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _db.Users
            .Include(user => user.UserRoles)
            .FirstOrDefaultAsync(user => user.Id == id);
    }

    public async Task UpdateAsync(User user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }

    public async Task AddRoleAsync(UserRole userRole)
    {
        bool alreadyExists = await _db.UserRoles.AnyAsync(role =>
            role.UserId == userRole.UserId &&
            role.Role == userRole.Role);

        if (alreadyExists)
            return;

        await _db.UserRoles.AddAsync(userRole);
        await _db.SaveChangesAsync();
    }

    public async Task<List<string>> GetRolesByUserIdAsync(int userId)
    {
        return await _db.UserRoles
            .Where(role => role.UserId == userId)
            .Select(role => role.Role)
            .ToListAsync();
    }
}
