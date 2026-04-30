using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class UserService : IUserService
{
    private readonly RestaurantDbContext _db;

    public UserService(RestaurantDbContext db) => _db = db;

    public async Task<List<User>> GetAllAsync()
        => await _db.Users.OrderBy(u => u.Username).ToListAsync();

    public async Task<User?> GetByIdAsync(int id)
        => await _db.Users.FindAsync(id);

    public async Task<User> AddAsync(User user, string plainPassword)
    {
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword, workFactor: 12);
        user.CreatedAt    = DateTime.Now;
        user.IsActive     = true;

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return false;

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<User?> LoginAsync(string username, string password)
    {
        var user = await _db.Users
                            .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

        if (user == null) return null;

        bool passwordCorrect = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        return passwordCorrect ? user : null;
    }

    public async Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return false;

        if (!BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash)) return false;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleActiveAsync(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return false;

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<User>> GetByRoleAsync(string role)
    {
        var roleEnum = Enum.Parse<UserRole>(role, ignoreCase: true);
        return await _db.Users
                        .Where(u => u.Role == roleEnum)
                        .OrderBy(u => u.Username)
                        .ToListAsync();
    }

    public async Task<bool> UsernameExistsAsync(string username, int? excludeId = null)
        => await _db.Users.AnyAsync(u =>
            u.Username == username && (excludeId == null || u.Id != excludeId));
}
