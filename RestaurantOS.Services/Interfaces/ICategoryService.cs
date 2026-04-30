using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface ICategoryService
{
    //  CRUD 
    Task<List<Category>> GetAllAsync();
    Task<Category?>      GetByIdAsync(int id);
    Task<Category>       AddAsync(Category category);
    Task<Category>       UpdateAsync(Category category);
    Task<bool>           DeleteAsync(int id);

    //  B L
  
    Task<List<Product>>  GetProductsByCategoryAsync(int categoryId);

   
    Task<bool>           NameExistsAsync(string name, int? excludeId = null);

    Task<int>            GetProductCountAsync(int categoryId);
}
