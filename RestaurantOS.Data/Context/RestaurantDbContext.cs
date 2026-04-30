using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;

namespace RestaurantOS.Data.Context;

public class RestaurantDbContext : DbContext
{
  
    public RestaurantDbContext(DbContextOptions<RestaurantDbContext> options) : base(options) { }

    public DbSet<User>          Users          => Set<User>();
    public DbSet<Category>      Categories     => Set<Category>();
    public DbSet<Product>       Products       => Set<Product>();
    public DbSet<Order>         Orders         => Set<Order>();
    public DbSet<OrderItem>     OrderItems     => Set<OrderItem>();
    public DbSet<Payment>       Payments       => Set<Payment>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<DailyReport>   DailyReports   => Set<DailyReport>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(
                "Data Source=localhost\\SQLEXPRESS;Initial Catalog=RestaurantDB;Integrated Security=True;TrustServerCertificate=True");
        }
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        mb.Entity<Product>(e =>
        {
            e.Property(p => p.Price).HasColumnType("decimal(18,2)");
            e.HasOne(p => p.Category).WithMany(c => c.Products)
             .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Order>(e =>
        {
            e.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(o => o.User).WithMany(u => u.Orders)
             .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<OrderItem>(e =>
        {
            e.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.LineTotal).HasColumnType("decimal(18,2)");
            e.HasOne(i => i.Order).WithMany(o => o.OrderItems)
             .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Product).WithMany(p => p.OrderItems)
             .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Payment>(e =>
        {
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Method).HasConversion<string>().HasMaxLength(30);
            e.HasOne(p => p.Order).WithOne(o => o.Payment)
             .HasForeignKey<Payment>(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<InventoryItem>(e =>
        {
            e.HasOne(i => i.Product).WithOne(p => p.InventoryItem)
             .HasForeignKey<InventoryItem>(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Order>().HasIndex(o => o.OrderDate);
        mb.Entity<DailyReport>().HasIndex(r => r.ReportDate).IsUnique();
    }
}
