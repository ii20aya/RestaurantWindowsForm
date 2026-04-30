using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class CategoryService : ICategoryService
{
    private readonly RestaurantDbContext _db;

    public CategoryService(RestaurantDbContext db) => _db = db;

    public async Task<List<Category>> GetAllAsync()
        => await _db.Categories.OrderBy(c => c.Name).ToListAsync();

    public async Task<Category?> GetByIdAsync(int id)
        => await _db.Categories.FindAsync(id);

    public async Task<Category> AddAsync(Category category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task<Category> UpdateAsync(Category category)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return false;

        bool hasProducts = await _db.Products.AnyAsync(p => p.CategoryId == id);
        if (hasProducts) return false;

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Product>> GetProductsByCategoryAsync(int categoryId)
        => await _db.Products
                    .Where(p => p.CategoryId == categoryId)
                    .OrderBy(p => p.Name)
                    .ToListAsync();

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
        => await _db.Categories.AnyAsync(c =>
            c.Name == name && (excludeId == null || c.Id != excludeId));

    public async Task<int> GetProductCountAsync(int categoryId)
        => await _db.Products.CountAsync(p => p.CategoryId == categoryId);
}
