using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IPaymentService
{
    //  CRUD 
    Task<List<Payment>> GetAllAsync();
    Task<Payment?>      GetByIdAsync(int id);
    Task<Payment>       AddAsync(Payment payment);
    Task<Payment>       UpdateAsync(Payment payment);
    Task<bool>          DeleteAsync(int id);

    //  F
    Task<Payment?>      GetByOrderAsync(int orderId);

    /// Cash / Card / MobileWallet
    Task<List<Payment>> GetByMethodAsync(string method);

  
    Task<List<Payment>> GetByDateRangeAsync(DateTime from, DateTime to);

    // ── B
   
    Task<Payment>       ProcessPaymentAsync(int orderId, decimal amount, string method, string? reference = null);

   
    Task<decimal>       GetDailyRevenueAsync(DateTime date);

  
    Task<decimal>       GetRevenueByDateRangeAsync(DateTime from, DateTime to);

   
    Task<bool>          IsOrderPaidAsync(int orderId);
}
