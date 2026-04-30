using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class OrderItemService : IOrderItemService
{
    private readonly RestaurantDbContext _db;

    public OrderItemService(RestaurantDbContext db) => _db = db;

    public async Task<List<OrderItem>> GetAllAsync()
        => await _db.OrderItems
                    .Include(i => i.Product)
                    .Include(i => i.Order)
                    .ToListAsync();

    public async Task<OrderItem?> GetByIdAsync(int id)
        => await _db.OrderItems.Include(i => i.Product).FirstOrDefaultAsync(i => i.Id == id);

    public async Task<OrderItem> AddAsync(OrderItem item)
    {
        item.LineTotal = item.Quantity * item.UnitPrice;
        _db.OrderItems.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task<OrderItem> UpdateAsync(OrderItem item)
    {
        item.LineTotal = item.Quantity * item.UnitPrice;
        _db.OrderItems.Update(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var item = await _db.OrderItems.FindAsync(id);
        if (item == null) return false;

        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<OrderItem>> GetByOrderAsync(int orderId)
        => await _db.OrderItems
                    .Include(i => i.Product)
                    .Where(i => i.OrderId == orderId)
                    .ToListAsync();

    public async Task<bool> UpdateQuantityAsync(int itemId, int newQuantity)
    {
        if (newQuantity <= 0) return false;

        var item = await _db.OrderItems.FindAsync(itemId);
        if (item == null) return false;

        int diff = newQuantity - item.Quantity;
        if (diff != 0)
        {
            var inv = await _db.InventoryItems
                               .FirstOrDefaultAsync(i => i.ProductId == item.ProductId);
            if (inv != null)
            {
                inv.Quantity  -= diff;
                inv.UpdatedAt  = DateTime.Now;
            }
        }

        item.Quantity  = newQuantity;
        item.LineTotal = newQuantity * item.UnitPrice;
        await _db.SaveChangesAsync();

        await UpdateOrderTotalAsync(item.OrderId);
        return true;
    }

    public async Task<bool> RemoveFromOrderAsync(int itemId)
    {
        var item = await _db.OrderItems.FindAsync(itemId);
        if (item == null) return false;

        int orderId = item.OrderId;

        var inv = await _db.InventoryItems
                           .FirstOrDefaultAsync(i => i.ProductId == item.ProductId);
        if (inv != null)
        {
            inv.Quantity  += item.Quantity;
            inv.UpdatedAt  = DateTime.Now;
        }

        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync();

        await UpdateOrderTotalAsync(orderId);
        return true;
    }

    public async Task<OrderItem> AddToOrderAsync(int orderId, int productId, int quantity)
    {
        var product = await _db.Products.FindAsync(productId)
                      ?? throw new InvalidOperationException("المنتج مش موجود");

        var inv = await _db.InventoryItems
                           .FirstOrDefaultAsync(i => i.ProductId == productId);
        if (inv != null && inv.Quantity < quantity)
            throw new InvalidOperationException($"المخزون مش كافي. المتاح: {inv.Quantity}");

        var item = new OrderItem
        {
            OrderId   = orderId,
            ProductId = productId,
            Quantity  = quantity,
            UnitPrice = product.Price,
            LineTotal = quantity * product.Price
        };

        _db.OrderItems.Add(item);

        if (inv != null)
        {
            inv.Quantity  -= quantity;
            inv.UpdatedAt  = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        await UpdateOrderTotalAsync(orderId);
        return item;
    }

    public async Task<decimal> GetOrderTotalAsync(int orderId)
        => await _db.OrderItems
                    .Where(i => i.OrderId == orderId)
                    .SumAsync(i => i.LineTotal);

    //  Helper
    private async Task UpdateOrderTotalAsync(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return;

        order.TotalAmount = await GetOrderTotalAsync(orderId);
        await _db.SaveChangesAsync();
    }
}
