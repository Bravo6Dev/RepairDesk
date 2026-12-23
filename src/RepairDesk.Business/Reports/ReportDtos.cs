using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record CustomerActivityMatch(int CustomerId, string CustomerName, string Phone, int InvoiceCount, string? Address);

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

public sealed record RevenuePeriodRow(DateOnly PeriodStart, int PaymentCount, decimal Total);

public sealed record RevenueReport(IReadOnlyList<RevenuePeriodRow> Rows)
{
    public int PaymentCount => Rows.Sum(r => r.PaymentCount);
    public decimal Total => Rows.Sum(r => r.Total);
}

public sealed record TechnicianPerformanceRow(int TechnicianId, string TechnicianName, int Active, int Completed, int Delivered);

public sealed record RepairsByStatusRow(RepairStatus Status, int Count);

public sealed record MostUsedPartRow(int SparePartId, string Name, string Sku, int NetQuantity, decimal NetValue);

public sealed record LowStockRow(int SparePartId, string Name, string Sku, string Category, int Quantity, int MinStock);

public sealed record CustomerRepairRow(
    int RepairId, string RepairNumber, string DeviceName, RepairStatus Status, DateTime ReceivedAtUtc,
    DateTime? CompletedAtUtc, DateTime? DeliveredAtUtc, string? InvoiceNumber, decimal? InvoiceTotal);

public sealed record CustomerRepairHistoryReport(int CustomerId, string CustomerName, string Phone, IReadOnlyList<CustomerRepairRow> Repairs);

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
