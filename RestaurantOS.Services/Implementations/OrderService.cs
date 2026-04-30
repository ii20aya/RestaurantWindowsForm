using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly RestaurantDbContext _db;

    public OrderService(RestaurantDbContext db) => _db = db;

    public async Task<List<Order>> GetAllAsync()
        => await _db.Orders
                    .Include(o => o.User)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

    public async Task<Order?> GetByIdAsync(int id)
        => await _db.Orders.Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<Order> AddAsync(Order order)
    {
        order.OrderDate = DateTime.Now;
        order.Status    = OrderStatus.Pending;
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task<Order> UpdateAsync(Order order)
    {
        _db.Orders.Update(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return false;

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Order>> GetByStatusAsync(string status)
    {
        var statusEnum = Enum.Parse<OrderStatus>(status, ignoreCase: true);
        return await _db.Orders
                        .Include(o => o.User)
                        .Where(o => o.Status == statusEnum)
                        .OrderByDescending(o => o.OrderDate)
                        .ToListAsync();
    }

    public async Task<List<Order>> GetByUserAsync(int userId)
        => await _db.Orders
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

    public async Task<List<Order>> GetByDateRangeAsync(DateTime from, DateTime to)
        => await _db.Orders
                    .Include(o => o.User)
                    .Where(o => o.OrderDate >= from && o.OrderDate <= to)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

    public async Task<List<Order>> GetTodayOrdersAsync()
    {
        var start = DateTime.Today;
        var end   = start.AddDays(1);
        return await _db.Orders
                        .Include(o => o.User)
                        .Where(o => o.OrderDate >= start && o.OrderDate < end)
                        .OrderByDescending(o => o.OrderDate)
                        .ToListAsync();
    }

    public async Task<Order> CreateOrderWithItemsAsync(Order order, List<OrderItem> items)
    {
        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            order.OrderDate   = DateTime.Now;
            order.Status      = OrderStatus.Pending;
            order.TotalAmount = items.Sum(i => i.LineTotal);

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            foreach (var item in items)
            {
                item.OrderId = order.Id;
                _db.OrderItems.Add(item);
            }
            await _db.SaveChangesAsync();

            foreach (var item in items)
            {
                var inv = await _db.InventoryItems
                                   .FirstOrDefaultAsync(i => i.ProductId == item.ProductId);
                if (inv != null)
                {
                    inv.Quantity  -= item.Quantity;
                    inv.UpdatedAt  = DateTime.Now;
                }
            }
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();
            return order;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> UpdateStatusAsync(int orderId, string newStatus)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return false;

        order.Status = Enum.Parse<OrderStatus>(newStatus, ignoreCase: true);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CancelOrderAsync(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null || order.Status == OrderStatus.Completed) return false;

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> RecalculateTotalAsync(int orderId)
    {
        var total = await _db.OrderItems
                             .Where(i => i.OrderId == orderId)
                             .SumAsync(i => i.LineTotal);

        var order = await _db.Orders.FindAsync(orderId);
        if (order != null)
        {
            order.TotalAmount = total;
            await _db.SaveChangesAsync();
        }

        return total;
    }

    public async Task<Order?> GetOrderDetailsAsync(int orderId)
        => await _db.Orders
                    .Include(o => o.User)
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                    .Include(o => o.Payment)
                    .FirstOrDefaultAsync(o => o.Id == orderId);
}
