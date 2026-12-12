using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class InvoiceTests
{
    private const int Staff = 3;
    private static readonly DateTime Received = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static DateTime At(int hours) => Received.AddHours(hours);

    private static SparePart NewPart(string sku, decimal selling, int quantity = 10) =>
        SparePart.Create("قطعة " + sku, sku, "عام", 50m, selling, 1, quantity, Staff, Received);

    /// <summary>
    /// A Completed repair: labor 100 + 2 x 150 SSD (parts 300) = 400 actual cost, approved at <paramref name="approved"/>.
    /// </summary>
    private static RepairOrder Completed(decimal approved = 450m, decimal labor = 100m)
    {
        var repair = RepairOrder.Receive(1, "لا يعمل", Staff, Received);
        repair.AssignTechnician(7, At(1));
        repair.StartDiagnosis(Staff, At(2));
        repair.RecordDiagnosis("اللوحة الأم تالفة", approved, At(3));
        repair.SendForApproval(Staff, At(4));
        repair.ApproveEstimate(approved, null, Staff, At(5));
        repair.ConsumePart(NewPart("SSD-1", 150m), 2, Staff, At(6));
        repair.SetLaborCost(labor, At(7));
        repair.Complete(Staff, At(8));
        return repair;
    }

    private static void AssertRule(RepairRule expected, Action action)
    {
        var ex = Assert.Throws<RepairRuleException>(action);
        Assert.Equal(expected, ex.Rule);
    }

    [Fact]
    public void Create_SnapshotsLaborAndPartLines_AppliesTheDiscount_AndMarksTheRepairInvoiced()
    {
        var repair = Completed();

        var invoice = Invoice.Create(repair, 40m, At(10));

        Assert.Same(repair, invoice.RepairOrder);
        Assert.Equal(100m, invoice.LaborAmount);
        Assert.Equal(400m, invoice.Subtotal);
        Assert.Equal(40m, invoice.Discount);
        Assert.Equal(360m, invoice.Total);
        Assert.Equal(0m, invoice.PaidAmount);
        Assert.Equal(360m, invoice.Outstanding);
        Assert.Equal(InvoicePaymentStatus.Unpaid, invoice.PaymentStatus);
        Assert.Equal(At(10), invoice.IssuedAt);
        var line = Assert.Single(invoice.Lines);
        Assert.Equal("قطعة SSD-1", line.PartName);
        Assert.Equal("SSD-1", line.Sku);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(150m, line.UnitPrice);
        Assert.Equal(300m, line.LineTotal);
        Assert.Equal(At(10), repair.InvoicedAt);
    }

    [Fact]
    public void Create_LeavesOutFullyReturnedParts()
    {
        var repair = Completed();
        var extra = NewPart("CBL-1", 20m);
        repair.Reopen("نسيان قطعة", Staff, At(9));
        repair.ConsumePart(extra, 1, Staff, At(9));
        repair.ReturnPart(extra, 1, Staff, At(9));
        repair.Complete(Staff, At(9));

        var invoice = Invoice.Create(repair, 0m, At(10));

        Assert.Equal("SSD-1", Assert.Single(invoice.Lines).Sku);
        Assert.Equal(400m, invoice.Subtotal);
    }

    [Fact]
    public void Create_RejectsADiscountAboveTheSubtotal_AndChangesNothing()
    {
        var repair = Completed();

        AssertRule(RepairRule.DiscountExceedsSubtotal, () => Invoice.Create(repair, 400.001m, At(10)));

        Assert.Null(repair.InvoicedAt);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1.0005)]
    public void Create_RejectsANegativeOrOverPreciseDiscount(double discount)
    {
        var repair = Completed();

        Assert.Throws<ArgumentException>(() => Invoice.Create(repair, (decimal)discount, At(10)));
        Assert.Null(repair.InvoicedAt);
    }

    [Fact]
    public void Create_RejectsAnActualCostAboveTheLatestApproval_UntilAReapprovalCoversIt()
    {
        var repair = Completed(approved: 350m); // actual cost is 400

        AssertRule(RepairRule.ReapprovalRequired, () => Invoice.Create(repair, 0m, At(10)));
        Assert.Null(repair.InvoicedAt);

        repair.RecordReapproval(400m, "وافق العميل", Staff, At(11));
        var invoice = Invoice.Create(repair, 0m, At(12));

        Assert.Equal(400m, invoice.Total);
    }

    [Fact]
    public void Create_ComparesTheCostAfterDiscountWithTheLatestApproval()
    {
        var repair = Completed(approved: 350m);

        var invoice = Invoice.Create(repair, 50m, At(10)); // 400 - 50 = 350, covered

        Assert.Equal(350m, invoice.Total);
    }

    [Fact]
    public void Create_UsesTheLatestApproval_NotTheHighestOne()
    {
        var repair = Completed(approved: 450m);
        repair.RecordReapproval(300m, "اتفاق على خفض", Staff, At(9)); // later and lower: it governs

        AssertRule(RepairRule.ReapprovalRequired, () => Invoice.Create(repair, 0m, At(10)));
    }

    [Fact]
    public void Create_IsRefused_UnlessTheRepairIsCompleted()
    {
        var repair = RepairOrder.Receive(1, "x", Staff, Received);

        AssertRule(RepairRule.InvalidTransition, () => Invoice.Create(repair, 0m, At(1)));
    }

    [Fact]
    public void Create_IsRefused_ForARepairThatIsAlreadyInvoiced()
    {
        var repair = Completed();
        Invoice.Create(repair, 0m, At(10));

        AssertRule(RepairRule.AlreadyInvoiced, () => Invoice.Create(repair, 0m, At(11)));
    }

    [Fact]
    public void Create_AllowsAZeroTotalInvoice_WhichIsSettledFromTheStart()
    {
        var invoice = Invoice.Create(CompletedZeroTotal(), 0m, At(7));

        Assert.Equal(0m, invoice.Total);
        Assert.Equal(InvoicePaymentStatus.Paid, invoice.PaymentStatus);
        Assert.Empty(invoice.Lines);
    }

    [Fact]
    public void RecordPayment_AccumulatesThePaidAmount_AndMovesFromUnpaidToPartiallyPaidToPaid()
    {
        var invoice = Invoice.Create(Completed(), 0m, At(10));

        invoice.RecordPayment(150m, Staff, At(11));

        Assert.Equal(150m, invoice.PaidAmount);
        Assert.Equal(250m, invoice.Outstanding);
        Assert.Equal(InvoicePaymentStatus.PartiallyPaid, invoice.PaymentStatus);
        var payment = Assert.Single(invoice.Payments);
        Assert.Equal(150m, payment.Amount);
        Assert.Equal(At(11), payment.PaidAt);
        Assert.Equal(Staff, payment.StaffAccountId);
        Assert.Equal(At(11), invoice.UpdatedAt);

        invoice.RecordPayment(250m, Staff, At(12));

        Assert.Equal(0m, invoice.Outstanding);
        Assert.Equal(InvoicePaymentStatus.Paid, invoice.PaymentStatus);
        Assert.Equal(2, invoice.Payments.Count);
    }

    [Fact]
    public void RecordPayment_RefusesMoreThanTheOutstandingBalance_AndChangesNothing()
    {
        var invoice = Invoice.Create(Completed(), 0m, At(10));
        invoice.RecordPayment(300m, Staff, At(11));

        AssertRule(RepairRule.PaymentExceedsOutstanding, () => invoice.RecordPayment(100.001m, Staff, At(12)));

        Assert.Equal(300m, invoice.PaidAmount);
        Assert.Single(invoice.Payments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.0005)]
    public void RecordPayment_RejectsANonPositiveOrOverPreciseAmount(double amount)
    {
        var invoice = Invoice.Create(Completed(), 0m, At(10));

        Assert.Throws<ArgumentException>(() => invoice.RecordPayment((decimal)amount, Staff, At(11)));
        Assert.Empty(invoice.Payments);
    }

    private static RepairOrder CompletedZeroTotal()
    {
        var repair = RepairOrder.Receive(1, "x", Staff, Received);
        repair.AssignTechnician(7, At(1));
        repair.StartDiagnosis(Staff, At(2));
        repair.RecordDiagnosis("لا عطل", 0m, At(3));
        repair.SendForApproval(Staff, At(4));
        repair.ApproveEstimate(0m, null, Staff, At(5));
        repair.Complete(Staff, At(6));
        return repair;
    }

    [Fact]
    public void RecordPayment_IsRefusedOnAZeroTotalInvoice()
    {
        var invoice = Invoice.Create(CompletedZeroTotal(), 0m, At(7));

        AssertRule(RepairRule.PaymentExceedsOutstanding, () => invoice.RecordPayment(1m, Staff, At(8)));
    }

    [Fact]
    public void Deliver_IsRefused_WithoutAnInvoice()
    {
        var repair = Completed();

        AssertRule(RepairRule.InvoiceRequired, () => repair.Deliver(null, Staff, At(11)));
        Assert.Equal(RepairStatus.Completed, repair.Status);
    }

    [Fact]
    public void Deliver_IsRefused_UntilTheInvoiceIsPaidInFull()
    {
        var repair = Completed();
        var invoice = Invoice.Create(repair, 0m, At(10));
        invoice.RecordPayment(399.999m, Staff, At(11));

        AssertRule(RepairRule.InvoiceNotPaid, () => repair.Deliver(invoice, Staff, At(12)));

        Assert.Equal(RepairStatus.Completed, repair.Status);
        Assert.Null(repair.DeliveredAt);
    }

    [Fact]
    public void Deliver_IsRefused_ForAnotherRepairsInvoice()
    {
        var repair = Completed();
        var other = Completed();
        var otherInvoice = Invoice.Create(other, 0m, At(10));
        otherInvoice.RecordPayment(400m, Staff, At(11));
        Invoice.Create(repair, 0m, At(10));

        AssertRule(RepairRule.InvoiceRequired, () => repair.Deliver(otherInvoice, Staff, At(12)));
    }

    [Fact]
    public void Deliver_HandsTheDeviceBack_RecordsHistory_AndTouchesBothRoots()
    {
        var repair = Completed();
        var invoice = Invoice.Create(repair, 0m, At(10));
        invoice.RecordPayment(400m, Staff, At(11));

        repair.Deliver(invoice, Staff, At(12));

        Assert.Equal(RepairStatus.Delivered, repair.Status);
        Assert.Equal(At(12), repair.DeliveredAt);
        Assert.Equal(At(12), repair.UpdatedAt);
        Assert.Equal(At(12), invoice.UpdatedAt);
        var last = repair.StatusHistory.Last();
        Assert.Equal(RepairStatus.Completed, last.FromStatus);
        Assert.Equal(RepairStatus.Delivered, last.ToStatus);
    }

    [Fact]
    public void Deliver_AllowsAZeroTotalInvoiceWithoutAnyPayment()
    {
        var repair = CompletedZeroTotal();
        var invoice = Invoice.Create(repair, 0m, At(7));

        repair.Deliver(invoice, Staff, At(8));

        Assert.Equal(RepairStatus.Delivered, repair.Status);
    }

    [Fact]
    public void ADeliveredRepairIsImmutable()
    {
        var repair = Completed();
        var invoice = Invoice.Create(repair, 0m, At(10));
        invoice.RecordPayment(400m, Staff, At(11));
        repair.Deliver(invoice, Staff, At(12));
        var part = NewPart("SSD-2", 10m);

        AssertRule(RepairRule.InvalidTransition, () => repair.Deliver(invoice, Staff, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.Reopen("x", Staff, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.Cancel("x", Staff, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.ConsumePart(part, 1, Staff, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.SetLaborCost(1m, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.RecordReapproval(1m, null, Staff, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.AssignTechnician(8, At(13)));
        AssertRule(RepairRule.InvalidTransition, () => repair.Complete(Staff, At(13)));
        Assert.Equal(RepairStatus.Delivered, repair.Status);
    }

    [Fact]
    public void AnInvoicedRepair_CannotBeReopenedOrHaveItsCostEdited()
    {
        var repair = Completed();
        Invoice.Create(repair, 0m, At(10));

        AssertRule(RepairRule.AlreadyInvoiced, () => repair.Reopen("x", Staff, At(11)));
        AssertRule(RepairRule.InvalidTransition, () => repair.SetLaborCost(1m, At(11)));
    }
}
