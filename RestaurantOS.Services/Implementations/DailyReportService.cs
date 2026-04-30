using Microsoft.EntityFrameworkCore;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS.Services.Implementations;

public class DailyReportService : IDailyReportService
{
    private readonly RestaurantDbContext _db;

    public DailyReportService(RestaurantDbContext db) => _db = db;

    public async Task<List<DailyReport>> GetAllAsync()
        => await _db.DailyReports
                    .OrderByDescending(r => r.ReportDate)
                    .ToListAsync();

    public async Task<DailyReport?> GetByIdAsync(int id)
        => await _db.DailyReports.FindAsync(id);

    public async Task<DailyReport> AddAsync(DailyReport report)
    {
        report.GeneratedAt = DateTime.Now;
        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync();
        return report;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var report = await _db.DailyReports.FindAsync(id);
        if (report == null) return false;

        _db.DailyReports.Remove(report);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<DailyReport?> GetByDateAsync(DateTime date)
        => await _db.DailyReports
                    .FirstOrDefaultAsync(r => r.ReportDate == DateOnly.FromDateTime(date));

    public async Task<List<DailyReport>> GetByDateRangeAsync(DateTime from, DateTime to)
    {
        var fromDate = DateOnly.FromDateTime(from);
        var toDate   = DateOnly.FromDateTime(to);

        return await _db.DailyReports
                        .Where(r => r.ReportDate >= fromDate && r.ReportDate <= toDate)
                        .OrderByDescending(r => r.ReportDate)
                        .ToListAsync();
    }

    public async Task<DailyReport> GenerateDailyReportAsync(DateTime date)
    {
        var dateOnly = DateOnly.FromDateTime(date);
        var dayStart = date.Date;
        var dayEnd   = dayStart.AddDays(1);

        var completedOrders = await _db.Orders
                                       .Where(o => o.OrderDate >= dayStart &&
                                                   o.OrderDate <  dayEnd   &&
                                                   o.Status == OrderStatus.Completed)
                                       .ToListAsync();

        var payments = await _db.Payments
                                .Where(p => p.PaidAt >= dayStart && p.PaidAt < dayEnd)
                                .ToListAsync();

        decimal totalRevenue   = payments.Sum(p => p.Amount);
        decimal estimatedCost  = totalRevenue * 0.70m;
        decimal totalProfit    = totalRevenue - estimatedCost;

        var existing = await GetByDateAsync(date);
        if (existing != null)
        {
            existing.TotalOrders  = completedOrders.Count;
            existing.TotalRevenue = totalRevenue;
            existing.TotalProfit  = totalProfit;
            existing.GeneratedAt  = DateTime.Now;
            await _db.SaveChangesAsync();
            return existing;
        }

        var report = new DailyReport
        {
            ReportDate   = dateOnly,
            TotalOrders  = completedOrders.Count,
            TotalRevenue = totalRevenue,
            TotalProfit  = totalProfit,
            GeneratedAt  = DateTime.Now
        };

        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync();
        return report;
    }

    public async Task<decimal> GetTotalRevenueAsync(DateTime from, DateTime to)
    {
        var fromDate = DateOnly.FromDateTime(from);
        var toDate   = DateOnly.FromDateTime(to);
        return await _db.DailyReports
                        .Where(r => r.ReportDate >= fromDate && r.ReportDate <= toDate)
                        .SumAsync(r => r.TotalRevenue);
    }

    public async Task<decimal> GetAverageDailyRevenueAsync(DateTime from, DateTime to)
    {
        var fromDate = DateOnly.FromDateTime(from);
        var toDate   = DateOnly.FromDateTime(to);
        var reports  = await _db.DailyReports
                                .Where(r => r.ReportDate >= fromDate && r.ReportDate <= toDate)
                                .ToListAsync();

        if (reports.Count == 0) return 0;
        return reports.Average(r => r.TotalRevenue);
    }

    public async Task<DailyReport?> GetBestDayAsync(DateTime from, DateTime to)
    {
        var fromDate = DateOnly.FromDateTime(from);
        var toDate   = DateOnly.FromDateTime(to);
        return await _db.DailyReports
                        .Where(r => r.ReportDate >= fromDate && r.ReportDate <= toDate)
                        .OrderByDescending(r => r.TotalRevenue)
                        .FirstOrDefaultAsync();
    }
}
