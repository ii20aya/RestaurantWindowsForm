using RestaurantOS.Data.Models;

namespace RestaurantOS.Services.Interfaces;

public interface IDailyReportService
{
    //  CRUD 
    Task<List<DailyReport>> GetAllAsync();
    Task<DailyReport?>      GetByIdAsync(int id);
    Task<DailyReport>       AddAsync(DailyReport report);
    Task<bool>              DeleteAsync(int id);

    //  Filter
    
    Task<DailyReport?>      GetByDateAsync(DateTime date);

    
    Task<List<DailyReport>> GetByDateRangeAsync(DateTime from, DateTime to);

    //  B L 
  
    Task<DailyReport>       GenerateDailyReportAsync(DateTime date);

   
    Task<decimal>           GetTotalRevenueAsync(DateTime from, DateTime to);

   
    Task<decimal>           GetAverageDailyRevenueAsync(DateTime from, DateTime to);

  
    Task<DailyReport?>      GetBestDayAsync(DateTime from, DateTime to);
}
