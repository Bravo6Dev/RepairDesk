using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>
/// The eight reports as plain DTOs, independent of any rendering engine. Dates are Africa/Tripoli calendar days, inclusive on
/// both ends and converted to half-open UTC ranges; a null bound is open. Read-only, no tracking.
/// </summary>
public class ReportQueries(IDbContextFactory<RepairDbContext> contextFactory)
{
    /// <summary>Itemized invoice of a repair, or null when the repair has no invoice.</summary>
    public async Task<RepairInvoiceReport?> RepairInvoiceAsync(int repairId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var head = await context.Invoices.AsNoTracking()
            .Where(i => i.RepairOrderId == repairId)
            .Select(i => new
            {
                i.Id, i.InvoiceNumber, i.RepairOrderId, RepairNumber = i.RepairOrder.RepairNumber,
                CustomerName = i.RepairOrder.Device.Customer.FullName,
                CustomerPhone = i.RepairOrder.Device.Customer.Phone,
                DeviceName = i.RepairOrder.Device.Brand + " " + i.RepairOrder.Device.Model,
                i.IssuedAt, i.LaborAmount, i.Subtotal, i.Discount, i.Total, i.PaidAmount,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (head is null)
        {
            return null;
        }

        var lines = await context.InvoiceLines.AsNoTracking()
            .Where(l => l.InvoiceId == head.Id)
            .OrderBy(l => l.Id)
            .Select(l => new InvoiceLineItem(l.PartName, l.Sku, l.Quantity, l.UnitPrice, l.LineTotal))
            .ToListAsync(cancellationToken);
        var payments = await context.Payments.AsNoTracking()
            .Where(p => p.InvoiceId == head.Id)
            .OrderBy(p => p.PaidAt).ThenBy(p => p.Id)
            .Select(p => new InvoicePaymentItem(
                p.Amount, p.PaidAt, context.StaffAccounts.Where(s => s.Id == p.StaffAccountId).Select(s => s.Username).Single()))
            .ToListAsync(cancellationToken);

        return new RepairInvoiceReport(
            head.Id, head.InvoiceNumber, head.RepairOrderId, head.RepairNumber, head.CustomerName, head.CustomerPhone, head.DeviceName,
            head.IssuedAt, head.LaborAmount, head.Subtotal, head.Discount, head.Total, head.PaidAmount, lines, payments);
    }

    /// <summary>Payments collected in the range, grouped by Tripoli day or month; periods without payments are omitted.</summary>
    public async Task<RevenueReport> RevenueByPeriodAsync(
        DateOnly from, DateOnly to, RevenueGrouping grouping, CancellationToken cancellationToken = default)
    {
        var (start, end) = Bounds(from, to);
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var payments = await context.Payments.AsNoTracking()
            .Where(p => p.PaidAt >= start && p.PaidAt < end)
            .Select(p => new { p.PaidAt, p.Amount })
            .ToListAsync(cancellationToken);

        // The Tripoli day or month of each instant is computed here: the time zone rules live in one place (ReportingCalendar).
        var rows = payments
            .GroupBy(p => PeriodStart(ReportingCalendar.LocalDate(p.PaidAt), grouping))
            .OrderBy(g => g.Key)
            .Select(g => new RevenuePeriodRow(g.Key, g.Count(), g.Sum(p => p.Amount)))
            .ToList();
        return new RevenueReport(rows);
    }

    /// <summary>One row per technician (including those with no work), most completed repairs first.</summary>
    public async Task<IReadOnlyList<TechnicianPerformanceRow>> TechnicianPerformanceAsync(
        DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var (start, end) = OpenBounds(from, to);
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var technicians = await context.Technicians.AsNoTracking()
            .Select(t => new { t.Id, t.FullName })
            .ToListAsync(cancellationToken);
        var repairs = await context.RepairOrders.AsNoTracking()
            .Where(r => r.TechnicianId != null)
            .Where(r => (r.ReceivedAt >= start && r.ReceivedAt < end) || (r.CompletedAt >= start && r.CompletedAt < end))
            .Select(r => new { TechnicianId = r.TechnicianId!.Value, r.ReceivedAt, r.CompletedAt })
            .ToListAsync(cancellationToken);

        return technicians
            .Select(t =>
            {
                var mine = repairs.Where(r => r.TechnicianId == t.Id).ToList();
                var completed = mine.Where(r => r.CompletedAt >= start && r.CompletedAt < end).ToList();
                TimeSpan? average = completed.Count == 0
                    ? null
                    : TimeSpan.FromTicks((long)completed.Average(r => (r.CompletedAt!.Value - r.ReceivedAt).Ticks));
                return new TechnicianPerformanceRow(
                    t.Id, t.FullName, mine.Count(r => r.ReceivedAt >= start && r.ReceivedAt < end), completed.Count, average);
            })
            .OrderByDescending(r => r.Completed).ThenBy(r => r.TechnicianName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Every status with its count of repairs received in the range, in lifecycle order (zeros included).</summary>
    public async Task<IReadOnlyList<RepairsByStatusRow>> RepairsByStatusAsync(
        DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var (start, end) = OpenBounds(from, to);
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var counts = await context.RepairOrders.AsNoTracking()
            .Where(r => r.ReceivedAt >= start && r.ReceivedAt < end)
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count, cancellationToken);

        return Enum.GetValues<RepairStatus>().Select(s => new RepairsByStatusRow(s, counts.GetValueOrDefault(s))).ToList();
    }

    /// <summary>
    /// Net quantity used (consumed minus returned) per part from the stock movements dated in the range, largest first.
    /// Parts with no net use are omitted. <paramref name="top"/> caps the row count.
    /// </summary>
    public async Task<IReadOnlyList<MostUsedPartRow>> MostUsedPartsAsync(
        DateOnly? from, DateOnly? to, int top, CancellationToken cancellationToken = default)
    {
        var (start, end) = OpenBounds(from, to);
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await context.StockMovements.AsNoTracking()
            .Where(m => (m.Type == StockMovementType.RepairConsumption || m.Type == StockMovementType.Return)
                        && m.CreatedAt >= start && m.CreatedAt < end)
            .GroupBy(m => m.SparePartId)
            .Select(g => new { SparePartId = g.Key, Net = -g.Sum(m => m.QuantityDelta) })
            .Where(g => g.Net > 0)
            .Join(context.SpareParts, g => g.SparePartId, p => p.Id, (g, p) => new { p.Id, p.Name, p.Sku, g.Net })
            .OrderByDescending(r => r.Net).ThenBy(r => r.Name)
            .Take(Math.Max(top, 0))
            .ToListAsync(cancellationToken);
        return rows.Select(r => new MostUsedPartRow(r.Id, r.Name, r.Sku, r.Net)).ToList();
    }

    /// <summary>Parts at or below their minimum, emptiest first.</summary>
    public async Task<IReadOnlyList<LowStockRow>> LowStockAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.SpareParts.AsNoTracking()
            .Where(p => p.Quantity <= p.MinStock)
            .OrderBy(p => p.Quantity).ThenBy(p => p.Name)
            .Select(p => new LowStockRow(p.Id, p.Name, p.Sku, p.Category, p.Quantity, p.MinStock))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Every repair of every device of the customer, newest first, with the invoice figures when one exists.</summary>
    public async Task<CustomerRepairHistoryReport> CustomerRepairHistoryAsync(int customerId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new { c.Id, c.FullName, c.Phone })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.CustomerNotFound, BusinessRuleCode.NotFound);

        var rows = await context.RepairOrders.AsNoTracking()
            .Where(r => r.Device.CustomerId == customerId)
            .OrderByDescending(r => r.ReceivedAt).ThenByDescending(r => r.Id)
            .Select(r => new
            {
                r.Id, r.RepairNumber, DeviceName = r.Device.Brand + " " + r.Device.Model, r.Status, r.ReceivedAt, r.CompletedAt, r.DeliveredAt,
                InvoiceNumber = context.Invoices.Where(i => i.RepairOrderId == r.Id).Select(i => i.InvoiceNumber).FirstOrDefault(),
                InvoiceTotal = context.Invoices.Where(i => i.RepairOrderId == r.Id).Select(i => (decimal?)i.Total).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var repairs = rows
            .Select(r => new CustomerRepairRow(
                r.Id, r.RepairNumber, r.DeviceName, r.Status, r.ReceivedAt, r.CompletedAt, r.DeliveredAt, r.InvoiceNumber, r.InvoiceTotal))
            .ToList();
        return new CustomerRepairHistoryReport(customer.Id, customer.FullName, customer.Phone, repairs);
    }

    /// <summary>Invoices with a remaining balance, oldest first, optionally limited to an issue-date range.</summary>
    public async Task<OutstandingInvoicesReport> OutstandingInvoicesAsync(
        DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var (start, end) = OpenBounds(from, to);
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await context.Invoices.AsNoTracking()
            .Where(i => i.Total > i.PaidAmount && i.IssuedAt >= start && i.IssuedAt < end)
            .OrderBy(i => i.IssuedAt).ThenBy(i => i.Id)
            .Select(i => new OutstandingInvoiceRow(
                i.Id, i.InvoiceNumber, i.RepairOrderId, i.RepairOrder.RepairNumber, i.RepairOrder.Device.Customer.FullName,
                i.IssuedAt, i.Total, i.PaidAmount))
            .ToListAsync(cancellationToken);
        return new OutstandingInvoicesReport(rows);
    }

    private static DateOnly PeriodStart(DateOnly day, RevenueGrouping grouping) =>
        grouping == RevenueGrouping.Month ? new DateOnly(day.Year, day.Month, 1) : day;

    private static (DateTime Start, DateTime End) Bounds(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new BusinessRuleException(Messages.InvalidDateRange);
        }

        return ReportingCalendar.DateRange(from, to);
    }

    private static (DateTime Start, DateTime End) OpenBounds(DateOnly? from, DateOnly? to)
    {
        if (from is { } f && to is { } t && t < f)
        {
            throw new BusinessRuleException(Messages.InvalidDateRange);
        }

        var start = from is { } a ? ReportingCalendar.DateRange(a, a).StartUtc : DateTime.MinValue.ToUniversalTime();
        var end = to is { } b ? ReportingCalendar.DateRange(b, b).EndUtc : DateTime.MaxValue.ToUniversalTime();
        return (start, end);
    }
}
