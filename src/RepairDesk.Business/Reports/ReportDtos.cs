using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record CustomerActivityMatch(int CustomerId, string CustomerName, string Phone, int InvoiceCount);

public sealed record CustomerActivityReport(IReadOnlyList<RepairInvoiceReport> Invoices)
{
    public int InvoiceCount => Invoices.Count;
    public decimal PaidAmount => Invoices.Sum(i => i.PaidAmount);
    public decimal Outstanding => Invoices.Sum(i => i.Outstanding);
}

public enum RevenueGrouping
{
    Day,
    Month,
}

// 1. Repair invoice
public sealed record RepairInvoiceReport(
    int InvoiceId, string InvoiceNumber, int RepairId, string RepairNumber, string CustomerName, string CustomerPhone,
    string DeviceName, string? TechnicianName,
    DateTime IssuedAtUtc, decimal LaborAmount, decimal Subtotal, decimal Discount, decimal Total, decimal PaidAmount,
    IReadOnlyList<InvoiceLineItem> Lines, IReadOnlyList<InvoicePaymentItem> Payments)
{
    public decimal PartsTotal => Subtotal - LaborAmount;
    public decimal Outstanding => Total - PaidAmount;
    public InvoicePaymentStatus PaymentStatus =>
        Outstanding == 0 ? InvoicePaymentStatus.Paid
        : PaidAmount == 0 ? InvoicePaymentStatus.Unpaid
        : InvoicePaymentStatus.PartiallyPaid;
}

// 2. Revenue by period (payments collected, grouped by Africa/Tripoli day or month)
public sealed record RevenuePeriodRow(DateOnly PeriodStart, int PaymentCount, decimal Total);

public sealed record RevenueReport(IReadOnlyList<RevenuePeriodRow> Rows)
{
    public int PaymentCount => Rows.Sum(r => r.PaymentCount);
    public decimal Total => Rows.Sum(r => r.Total);
}

// 3. Technician performance
/// <summary>Assigned: repairs received in the range. Completed: repairs completed in the range. Average: receipt to completion over the completed ones.</summary>
public sealed record TechnicianPerformanceRow(int TechnicianId, string TechnicianName, int Assigned, int Completed, TimeSpan? AverageDuration);

// 4. Repairs by status
public sealed record RepairsByStatusRow(RepairStatus Status, int Count);

// 5. Most-used parts
public sealed record MostUsedPartRow(int SparePartId, string Name, string Sku, int NetQuantity);

// 6. Low stock
public sealed record LowStockRow(int SparePartId, string Name, string Sku, string Category, int Quantity, int MinStock);

// 7. Customer repair history
public sealed record CustomerRepairRow(
    int RepairId, string RepairNumber, string DeviceName, RepairStatus Status, DateTime ReceivedAtUtc,
    DateTime? CompletedAtUtc, DateTime? DeliveredAtUtc, string? InvoiceNumber, decimal? InvoiceTotal);

public sealed record CustomerRepairHistoryReport(int CustomerId, string CustomerName, string Phone, IReadOnlyList<CustomerRepairRow> Repairs);

// 8. Outstanding invoices
public sealed record OutstandingInvoiceRow(
    int InvoiceId, string InvoiceNumber, int RepairId, string RepairNumber, string CustomerName, DateTime IssuedAtUtc,
    decimal Total, decimal PaidAmount)
{
    public decimal Remaining => Total - PaidAmount;
}

public sealed record OutstandingInvoicesReport(IReadOnlyList<OutstandingInvoiceRow> Rows)
{
    public decimal Total => Rows.Sum(r => r.Total);
    public decimal PaidAmount => Rows.Sum(r => r.PaidAmount);
    public decimal TotalRemaining => Rows.Sum(r => r.Remaining);
}
