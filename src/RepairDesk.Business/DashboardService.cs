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

        // One grouped query: each payment is bucketed by how many Tripoli month starts are at or before it,
        // so the half-open [start, end) boundaries stay exactly those of ReportingCalendar.
        var local = ReportingCalendar.LocalDate(now);
        var months = Enumerable.Range(0, TrendMonths)
            .Select(i => new DateOnly(local.Year, local.Month, 1).AddMonths(i - (TrendMonths - 1)))
            .ToList();
        var starts = months.Select(m => ReportingCalendar.MonthRange(m.Year, m.Month).StartUtc).ToList();
        var windowEnd = monthEnd;

        var sums = await context.Payments.AsNoTracking()
            .Where(p => p.PaidAt >= starts[0] && p.PaidAt < windowEnd)
            .GroupBy(p => starts.Count(s => s <= p.PaidAt))
            .Select(g => new { Bucket = g.Key, Total = g.Sum(p => p.Amount) })
            .ToListAsync(cancellationToken);
        var byMonth = new decimal[TrendMonths];
        foreach (var row in sums)
        {
            byMonth[row.Bucket - 1] = row.Total;
        }

        var trend = months.Select((m, i) => new MonthlyRevenue(m.Year, m.Month, byMonth[i])).ToList();

        return new DashboardSnapshot(active, completed, trend[^1].Revenue, lowStock, distribution, trend);
    }
}
