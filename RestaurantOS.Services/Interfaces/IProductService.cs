using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IProductService
{
    //  CRUD 
    Task<List<Product>> GetAllAsync();
    Task<Product?>      GetByIdAsync(int id);
    Task<Product>       AddAsync(Product product);
    Task<Product>       UpdateAsync(Product product);
    Task<bool>          DeleteAsync(int id);

    //  F & Search
    Task<List<Product>> GetAvailableAsync();

   
    Task<List<Product>> GetByCategoryAsync(int categoryId);

  
    Task<List<Product>> SearchAsync(string keyword);

    //  B L
    Task<bool>          ToggleAvailabilityAsync(int productId);

  
    Task<bool>          UpdatePriceAsync(int productId, decimal newPrice);

    
    Task<bool>          NameExistsAsync(string name, int categoryId, int? excludeId = null);


    Task<List<Product>> GetWithInventoryAsync();
}
