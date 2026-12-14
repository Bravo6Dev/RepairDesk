using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class BillingFlowTests
{
    private static InvoicePreview Preview(decimal labor, decimal partLine, decimal? approved) =>
        new(1, "R-000001", RepairStatus.Completed, 1, labor,
            partLine == 0 ? [] : [new InvoiceLineItem("Screen", "SKU1", 1, partLine, partLine)], approved, false);

    private static InvoiceDetail Invoice(decimal total, decimal paid) =>
        new(1, "INV-1", 1, "R-000001", "c", "d", 0, total, 0, total, paid, DateTime.UtcNow, 1, [], []);

    [Fact]
    public void TotalAfter_SubtractsTheDiscountFromTheSubtotal() =>
        Assert.Equal(130m, Preview(100m, 50m, 150m).TotalAfter(20m));

    [Theory]
    [InlineData(0, true)]
    [InlineData(19.999, true)]
    [InlineData(20, false)]
    [InlineData(50, false)]
    public void NeedsReapproval_WhenTheTotalAfterDiscountExceedsTheLatestApproval(double discount, bool expected) =>
        Assert.Equal(expected, Preview(100m, 70m, 150m).NeedsReapproval((decimal)discount));

    [Fact]
    public void NeedsReapproval_IsFalseWithoutAnyApproval() =>
        Assert.False(Preview(100m, 70m, null).NeedsReapproval(0m));

    [Theory]
    [InlineData(RepairStatus.Completed, null, BillingAction.CreateInvoice)]
    [InlineData(RepairStatus.InProgress, null, BillingAction.None)]
    [InlineData(RepairStatus.Delivered, null, BillingAction.None)]
    public void Next_WithoutAnInvoice_IsCreationOnlyForACompletedRepair(RepairStatus status, InvoiceDetail? invoice, BillingAction expected) =>
        Assert.Equal(expected, BillingFlow.Next(status, invoice));

    [Fact]
    public void Next_WithAnOutstandingBalance_IsRecordPayment() =>
        Assert.Equal(BillingAction.RecordPayment, BillingFlow.Next(RepairStatus.Completed, Invoice(100m, 40m)));

    [Fact]
    public void Next_AtZeroBalance_IsDeliver() =>
        Assert.Equal(BillingAction.Deliver, BillingFlow.Next(RepairStatus.Completed, Invoice(100m, 100m)));

    [Fact]
    public void Next_AfterDelivery_IsNone() =>
        Assert.Equal(BillingAction.None, BillingFlow.Next(RepairStatus.Delivered, Invoice(100m, 100m)));
}
