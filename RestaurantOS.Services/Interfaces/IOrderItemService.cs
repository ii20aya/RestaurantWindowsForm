using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IOrderItemService
{
    //  CRUD
    Task<List<OrderItem>> GetAllAsync();
    Task<OrderItem?>      GetByIdAsync(int id);
    Task<OrderItem>       AddAsync(OrderItem item);
    Task<OrderItem>       UpdateAsync(OrderItem item);
    Task<bool>            DeleteAsync(int id);

    //  F
    
    Task<List<OrderItem>> GetByOrderAsync(int orderId);

    //  B
    Task<bool>            UpdateQuantityAsync(int itemId, int newQuantity);

   
    Task<bool>            RemoveFromOrderAsync(int itemId);

   
    Task<OrderItem>       AddToOrderAsync(int orderId, int productId, int quantity);

  
    Task<decimal>         GetOrderTotalAsync(int orderId);
}
