using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class PaymentService : IPaymentService
{
    private readonly RestaurantDbContext _db;

    public PaymentService(RestaurantDbContext db) => _db = db;

    public async Task<List<Payment>> GetAllAsync()
        => await _db.Payments
                    .Include(p => p.Order)
                    .OrderByDescending(p => p.PaidAt)
                    .ToListAsync();

    public async Task<Payment?> GetByIdAsync(int id)
        => await _db.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Payment> AddAsync(Payment payment)
    {
        payment.PaidAt = DateTime.Now;
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();
        return payment;
    }

    public async Task<Payment> UpdateAsync(Payment payment)
    {
        _db.Payments.Update(payment);
        await _db.SaveChangesAsync();
        return payment;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment == null) return false;

        _db.Payments.Remove(payment);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<Payment?> GetByOrderAsync(int orderId)
        => await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);

    public async Task<List<Payment>> GetByMethodAsync(string method)
    {
        var methodEnum = Enum.Parse<PaymentMethod>(method, ignoreCase: true);
        return await _db.Payments
                        .Include(p => p.Order)
                        .Where(p => p.Method == methodEnum)
                        .OrderByDescending(p => p.PaidAt)
                        .ToListAsync();
    }

    public async Task<List<Payment>> GetByDateRangeAsync(DateTime from, DateTime to)
        => await _db.Payments
                    .Include(p => p.Order)
                    .Where(p => p.PaidAt >= from && p.PaidAt <= to)
                    .OrderByDescending(p => p.PaidAt)
                    .ToListAsync();

    public async Task<Payment> ProcessPaymentAsync(int orderId, decimal amount, string method, string? reference = null)
    {
        var order = await _db.Orders.FindAsync(orderId)
                    ?? throw new InvalidOperationException("الأوردر مش موجود");

        bool alreadyPaid = await _db.Payments.AnyAsync(p => p.OrderId == orderId);
        if (alreadyPaid) throw new InvalidOperationException("الأوردر ده اتدفع قبل كده");

        var methodEnum = Enum.Parse<PaymentMethod>(method, ignoreCase: true);

        var payment = new Payment
        {
            OrderId   = orderId,
            Amount    = amount,
            Method    = methodEnum,
            Reference = reference,
            PaidAt    = DateTime.Now
        };

        _db.Payments.Add(payment);
        order.Status = OrderStatus.Completed;
        await _db.SaveChangesAsync();
        return payment;
    }

    public async Task<decimal> GetDailyRevenueAsync(DateTime date)
    {
        var start = date.Date;
        var end   = start.AddDays(1);
        return await _db.Payments
                        .Where(p => p.PaidAt >= start && p.PaidAt < end)
                        .SumAsync(p => p.Amount);
    }

    public async Task<decimal> GetRevenueByDateRangeAsync(DateTime from, DateTime to)
        => await _db.Payments
                    .Where(p => p.PaidAt >= from && p.PaidAt <= to)
                    .SumAsync(p => p.Amount);

    public async Task<bool> IsOrderPaidAsync(int orderId)
        => await _db.Payments.AnyAsync(p => p.OrderId == orderId);
}
