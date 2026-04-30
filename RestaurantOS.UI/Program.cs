using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantOS.Data.Context;
using RestaurantOS.Services.Implementations;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS;

internal static class Program
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        //  DI  
        var services = new ServiceCollection();

        // DbContext 
        services.AddDbContext<RestaurantDbContext>(options =>
            options.UseSqlServer(
                "Data Source=localhost\\SQLEXPRESS;" +
                "Initial Catalog=RestaurantDB;" +
                "Integrated Security=True;" +
                "TrustServerCertificate=True"));

        // Services
        services.AddScoped<ICategoryService,    CategoryService>();
        services.AddScoped<IProductService,     ProductService>();
        services.AddScoped<IInventoryService,   InventoryService>();
        services.AddScoped<IUserService,        UserService>();
        services.AddScoped<IOrderService,       OrderService>();
        services.AddScoped<IOrderItemService,   OrderItemService>();
        services.AddScoped<IPaymentService,     PaymentService>();
        services.AddScoped<IDailyReportService, DailyReportService>();


        services.AddTransient<MainForm>();

        ServiceProvider = services.BuildServiceProvider();

      
        Application.Run(ServiceProvider.GetRequiredService<MainForm>());
    }
}
