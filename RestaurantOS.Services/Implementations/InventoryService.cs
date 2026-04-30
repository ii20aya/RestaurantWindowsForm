using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class InventoryService : IInventoryService
{
    private readonly RestaurantDbContext _db;

    public InventoryService(RestaurantDbContext db) => _db = db;

    public async Task<List<InventoryItem>> GetAllAsync()
        => await _db.InventoryItems
                    .Include(i => i.Product)
                    .OrderBy(i => i.Product.Name)
                    .ToListAsync();

    public async Task<InventoryItem?> GetByIdAsync(int id)
        => await _db.InventoryItems
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<InventoryItem> AddAsync(InventoryItem item)
    {
        item.UpdatedAt = DateTime.Now;
        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task<InventoryItem> UpdateAsync(InventoryItem item)
    {
        item.UpdatedAt = DateTime.Now;
        _db.InventoryItems.Update(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var item = await _db.InventoryItems.FindAsync(id);
        if (item == null) return false;

        _db.InventoryItems.Remove(item);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<InventoryItem?> GetByProductAsync(int productId)
        => await _db.InventoryItems
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.ProductId == productId);

    public async Task<List<InventoryItem>> GetLowStockAsync()
        => await _db.InventoryItems
                    .Include(i => i.Product)
                    .Where(i => i.Quantity <= i.LowStockAlertThreshold)
                    .OrderBy(i => i.Quantity)
                    .ToListAsync();

    public async Task<bool> DecreaseQuantityAsync(int productId, int amount)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
        if (item == null || item.Quantity < amount) return false;

        item.Quantity  -= amount;
        item.UpdatedAt  = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IncreaseQuantityAsync(int productId, int amount)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
        if (item == null) return false;

        item.Quantity  += amount;
        item.UpdatedAt  = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetLowStockAlertAsync(int productId, int alertLevel)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
        if (item == null || alertLevel < 0) return false;

        item.LowStockAlertThreshold = alertLevel;
        item.UpdatedAt              = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<int> GetOutOfStockCountAsync()
        => await _db.InventoryItems.CountAsync(i => i.Quantity == 0);

    public async Task<bool> IsStockAvailableAsync(int productId, int requiredQuantity)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
        return item != null && item.Quantity >= requiredQuantity;
    }
}
