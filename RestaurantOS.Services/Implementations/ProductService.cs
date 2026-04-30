using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class ProductService : IProductService
{
    private readonly RestaurantDbContext _db;

    public ProductService(RestaurantDbContext db) => _db = db;

    public async Task<List<Product>> GetAllAsync()
        => await _db.Products
                    .Include(p => p.Category)
                    .OrderBy(p => p.Name)
                    .ToListAsync();

    public async Task<Product?> GetByIdAsync(int id)
        => await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Product> AddAsync(Product product)
    {
        product.CreatedAt = DateTime.Now;
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return product;
    }

    public async Task<Product> UpdateAsync(Product product)
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync();
        return product;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Product>> GetAvailableAsync()
        => await _db.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsAvailable)
                    .OrderBy(p => p.Name)
                    .ToListAsync();

    public async Task<List<Product>> GetByCategoryAsync(int categoryId)
        => await _db.Products
                    .Where(p => p.CategoryId == categoryId)
                    .OrderBy(p => p.Name)
                    .ToListAsync();

    public async Task<List<Product>> SearchAsync(string keyword)
    {
        keyword = keyword.ToLower().Trim();
        return await _db.Products
                        .Include(p => p.Category)
                        .Where(p => p.Name.ToLower().Contains(keyword) ||
                                    (p.Description != null && p.Description.ToLower().Contains(keyword)))
                        .OrderBy(p => p.Name)
                        .ToListAsync();
    }

    public async Task<bool> ToggleAvailabilityAsync(int productId)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return false;

        product.IsAvailable = !product.IsAvailable;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdatePriceAsync(int productId, decimal newPrice)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null || newPrice < 0) return false;

        product.Price = newPrice;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> NameExistsAsync(string name, int categoryId, int? excludeId = null)
        => await _db.Products.AnyAsync(p =>
            p.Name == name &&
            p.CategoryId == categoryId &&
            (excludeId == null || p.Id != excludeId));

    public async Task<List<Product>> GetWithInventoryAsync()
        => await _db.Products
                    .Include(p => p.Category)
                    .Include(p => p.InventoryItem)
                    .OrderBy(p => p.Name)
                    .ToListAsync();
}
