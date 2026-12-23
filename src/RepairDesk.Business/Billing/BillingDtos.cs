using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record InvoiceLineItem(string PartName, string Sku, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record InvoicePreview(
    int RepairId, string RepairNumber, RepairStatus Status, uint RepairVersion, decimal LaborAmount,
    IReadOnlyList<InvoiceLineItem> Lines, decimal? LatestApprovedAmount, bool HasInvoice)
{
    public decimal PartsTotal => Lines.Sum(l => l.LineTotal);
    public decimal Subtotal => LaborAmount + PartsTotal;
    public decimal TotalAfter(decimal discount) => Subtotal - discount;

    public bool NeedsReapproval(decimal discount) => LatestApprovedAmount is { } approved && TotalAfter(discount) > approved;

    public decimal MinimumDiscount => LatestApprovedAmount is { } approved ? Math.Max(0m, Subtotal - approved) : 0m;
}

public sealed record InvoicePaymentItem(decimal Amount, DateTime PaidAtUtc, string StaffDisplayName);

public sealed record InvoiceDetail(
    int Id, string InvoiceNumber, int RepairId, string RepairNumber, string CustomerName, string DeviceName,
    decimal LaborAmount, decimal Subtotal, decimal Discount, decimal Total, decimal PaidAmount, DateTime IssuedAtUtc,
    uint Version, IReadOnlyList<InvoiceLineItem> Lines, IReadOnlyList<InvoicePaymentItem> Payments)
{
    public decimal Outstanding => Total - PaidAmount;

    public InvoicePaymentStatus PaymentStatus =>
        Outstanding == 0 ? InvoicePaymentStatus.Paid
        : PaidAmount == 0 ? InvoicePaymentStatus.Unpaid
        : InvoicePaymentStatus.PartiallyPaid;
}

public enum BillingAction { None, CreateInvoice, RecordPayment, Deliver }

public static class BillingFlow
{
    public static BillingAction Next(RepairStatus status, InvoiceDetail? invoice) =>
        status != RepairStatus.Completed ? BillingAction.None
        : invoice is null ? BillingAction.CreateInvoice
        : invoice.Outstanding > 0 ? BillingAction.RecordPayment
        : BillingAction.Deliver;
}
