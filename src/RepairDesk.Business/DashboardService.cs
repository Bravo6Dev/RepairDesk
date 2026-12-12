using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Read-only dashboard metrics computed from live data; nothing is cached or hardcoded.</summary>
public class DashboardService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    public const int TrendMonths = 12;

    public async Task<DashboardSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var (monthStart, monthEnd) = ReportingCalendar.MonthRange(now);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repairs = context.RepairOrders.AsNoTracking();

        var active = await repairs.CountAsync(
            r => r.Status != RepairStatus.Delivered && r.Status != RepairStatus.Cancelled, cancellationToken);
        var completed = await repairs.CountAsync(
            r => r.CompletedAt >= monthStart && r.CompletedAt < monthEnd, cancellationToken);
        var lowStock = await context.SpareParts.AsNoTracking().CountAsync(p => p.Quantity <= p.MinStock, cancellationToken);

        var counts = await repairs
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count, cancellationToken);
        var distribution = Enum.GetValues<RepairStatus>()
            .Select(s => new StatusCount(s, counts.GetValueOrDefault(s)))
            .ToList();

        var local = ReportingCalendar.LocalDate(now);
        var trend = new List<MonthlyRevenue>(TrendMonths);
        for (var back = TrendMonths - 1; back >= 0; back--)
        {
            var month = new DateOnly(local.Year, local.Month, 1).AddMonths(-back);
            var (start, end) = ReportingCalendar.MonthRange(month.Year, month.Month);
            var revenue = await context.Payments.AsNoTracking()
                .Where(p => p.PaidAt >= start && p.PaidAt < end)
                .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
            trend.Add(new MonthlyRevenue(month.Year, month.Month, revenue));
        }

        return new DashboardSnapshot(active, completed, trend[^1].Revenue, lowStock, distribution, trend);
    }
}
