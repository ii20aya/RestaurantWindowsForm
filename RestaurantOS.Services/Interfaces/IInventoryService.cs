using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IInventoryService
{
    //  CRUD
    Task<List<InventoryItem>> GetAllAsync();
    Task<InventoryItem?>      GetByIdAsync(int id);
    Task<InventoryItem>       AddAsync(InventoryItem item);
    Task<InventoryItem>       UpdateAsync(InventoryItem item);
    Task<bool>                DeleteAsync(int id);

    //  Filter
   
    Task<InventoryItem?>      GetByProductAsync(int productId);

   
    Task<List<InventoryItem>> GetLowStockAsync();

    //  B L 
    Task<bool>                DecreaseQuantityAsync(int productId, int amount);

   
    Task<bool>                IncreaseQuantityAsync(int productId, int amount);

  
    Task<bool>                SetLowStockAlertAsync(int productId, int alertLevel);

  
    Task<int>                 GetOutOfStockCountAsync();

    
    Task<bool>                IsStockAvailableAsync(int productId, int requiredQuantity);
}
