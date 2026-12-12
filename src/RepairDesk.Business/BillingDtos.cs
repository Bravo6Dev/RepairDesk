using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>A part line of an invoice (or of its preview), at the price saved on the repair.</summary>
public sealed record InvoiceLineItem(string PartName, string Sku, int Quantity, decimal UnitPrice, decimal LineTotal);

/// <summary>
/// What the invoice would contain now. <see cref="RepairVersion"/> is the repair's xmin as read; creating the invoice with it
/// fails as a conflict if the repair changed meanwhile. <see cref="MinimumDiscount"/> is the smallest discount that brings the
/// cost within the latest approval (zero when already covered).
/// </summary>
public sealed record InvoicePreview(
    int RepairId, string RepairNumber, RepairStatus Status, uint RepairVersion, decimal LaborAmount,
    IReadOnlyList<InvoiceLineItem> Lines, decimal? LatestApprovedAmount, bool HasInvoice)
{
    public decimal PartsTotal => Lines.Sum(l => l.LineTotal);
    public decimal Subtotal => LaborAmount + PartsTotal;
    public decimal MinimumDiscount => LatestApprovedAmount is { } approved ? Math.Max(0m, Subtotal - approved) : 0m;
}

public sealed record InvoicePaymentItem(decimal Amount, DateTime PaidAtUtc, string StaffUsername);

/// <summary><see cref="Version"/> is the invoice row's concurrency token (xmin) as read; payments must present it.</summary>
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
