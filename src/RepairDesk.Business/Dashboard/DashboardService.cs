using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Live workload, delivery activity and latest repair orders.</summary>
public class DashboardService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    public async Task<DashboardSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        var today = ReportingCalendar.LocalDate(timeProvider.UtcNow());
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repairs = context.RepairOrders.AsNoTracking();
        var counts = await repairs
            .Where(r => r.Status != RepairStatus.Delivered && r.Status != RepairStatus.Cancelled)
            .GroupBy(r => r.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);
        var active = counts.Values.Sum();

        var week = Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6)).ToArray();
        var weekStarts = week.Select(day => ReportingCalendar.DateRange(day, day).StartUtc).ToArray();
        var weekEnd = ReportingCalendar.DateRange(today, today).EndUtc;
        var deliveredWeek = await CountDeliveriesAsync(repairs, week, weekStarts, weekEnd, cancellationToken);

        var year = Enumerable.Range(1, 12).Select(month => new DateOnly(today.Year, month, 1)).ToArray();
        var yearStarts = year.Select(first => ReportingCalendar.MonthRange(first.Year, first.Month).StartUtc).ToArray();
        var currentMonthEnd = ReportingCalendar.MonthRange(today.Year, today.Month).EndUtc;
        var deliveredYear = await CountDeliveriesAsync(repairs, year, yearStarts, currentMonthEnd, cancellationToken);

        var latestOrders = await RepairService.ListItems(repairs, context).Take(5).ToListAsync(cancellationToken);
        return new DashboardSnapshot(active, counts.GetValueOrDefault(RepairStatus.AwaitingApproval),
            counts.GetValueOrDefault(RepairStatus.InProgress), counts.GetValueOrDefault(RepairStatus.Completed),
            deliveredWeek, deliveredYear, latestOrders);
    }

    private static async Task<IReadOnlyList<DeliveryBucket>> CountDeliveriesAsync(
        IQueryable<RepairOrder> repairs, DateOnly[] dates, DateTime[] starts, DateTime end, CancellationToken cancellationToken)
    {
        // Every instant in the window falls in the latest Tripoli bucket whose start it has reached.
        var first = starts[0];
        var counts = await repairs
            .Where(r => r.Status == RepairStatus.Delivered && r.DeliveredAt >= first && r.DeliveredAt < end)
            .GroupBy(r => starts.Count(start => start <= r.DeliveredAt))
            .Select(group => new { Bucket = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Bucket, row => row.Count, cancellationToken);

        return dates.Select((date, index) => new DeliveryBucket(date, counts.GetValueOrDefault(index + 1))).ToArray();
    }
}
