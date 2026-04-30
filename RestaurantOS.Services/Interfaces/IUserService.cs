using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IUserService
{
    //  CRUD 
    Task<List<User>> GetAllAsync();
    Task<User?>      GetByIdAsync(int id);
    Task<User>       AddAsync(User user, string plainPassword);
    Task<User>       UpdateAsync(User user);
    Task<bool>       DeleteAsync(int id);

    //  Auth 
    
    Task<User?>      LoginAsync(string username, string password);


    Task<bool>       ChangePasswordAsync(int userId, string oldPassword, string newPassword);

    //  B Logic
    Task<bool>       ToggleActiveAsync(int userId);

 
    Task<List<User>> GetByRoleAsync(string role);

   
    Task<bool>       UsernameExistsAsync(string username, int? excludeId = null);
}
