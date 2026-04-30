using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IOrderService
{
    //  CRUD
    Task<List<Order>> GetAllAsync();
    Task<Order?>      GetByIdAsync(int id);
    Task<Order>       AddAsync(Order order);
    Task<Order>       UpdateAsync(Order order);
    Task<bool>        DeleteAsync(int id);

    //  F
    ///  Pending / Completed / Cancelled
    Task<List<Order>> GetByStatusAsync(string status);

   
    Task<List<Order>> GetByUserAsync(int userId);

   
    Task<List<Order>> GetByDateRangeAsync(DateTime from, DateTime to);

  
    Task<List<Order>> GetTodayOrdersAsync();

    //  B
    Task<Order>       CreateOrderWithItemsAsync(Order order, List<OrderItem> items);

  
    Task<bool>        UpdateStatusAsync(int orderId, string newStatus);

    /// Completed not will work</summary>
    Task<bool>        CancelOrderAsync(int orderId);

    Task<decimal>     RecalculateTotalAsync(int orderId);


    Task<Order?>      GetOrderDetailsAsync(int orderId);
}
