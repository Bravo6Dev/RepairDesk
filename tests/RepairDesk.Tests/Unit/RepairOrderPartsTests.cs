using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class RepairOrderPartsTests
{
    private const int Staff = 3;
    private static readonly DateTime Received = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static DateTime At(int hours) => Received.AddHours(hours);

    private static RepairOrder InProgress()
    {
        var repair = RepairOrder.Receive(1, "لا يعمل", Staff, Received);
        repair.AssignTechnician(7, At(1));
        repair.StartDiagnosis(Staff, At(2));
        repair.RecordDiagnosis("اللوحة الأم تالفة", 450m, At(3));
        repair.SendForApproval(Staff, At(4));
        repair.ApproveEstimate(450m, null, Staff, At(5));
        return repair;
    }

    private static SparePart NewPart(int quantity = 5, string sku = "SSD-1", decimal selling = 150m, decimal purchase = 100m) =>
        SparePart.Create("قرص SSD", sku, "تخزين", purchase, selling, 1, quantity, Staff, Received);

    private static void AssertRule(RepairRule expected, Action action)
    {
        var ex = Assert.Throws<RepairRuleException>(action);
        Assert.Equal(expected, ex.Rule);
    }

    [Fact]
    public void ConsumePart_TakesStock_RecordsUsageWithPriceSnapshot_AndAMovement()
    {
        var repair = InProgress();
        var part = NewPart(quantity: 5);

        repair.ConsumePart(part, 2, Staff, At(6));

        Assert.Equal(3, part.Quantity);
        var line = Assert.Single(repair.Parts);
        Assert.Same(part, line.SparePart);
        Assert.Equal(2, line.QuantityConsumed);
        Assert.Equal(0, line.QuantityReturned);
        Assert.Equal(150m, line.UnitSellingPrice);
        Assert.Equal(100m, line.UnitPurchasePrice);
        var movement = part.Movements.Last();
        Assert.Equal(StockMovementType.RepairConsumption, movement.Type);
        Assert.Equal(-2, movement.QuantityDelta);
        Assert.Same(line, movement.RepairPart);
        Assert.Equal(At(6), repair.UpdatedAt);
    }

    [Fact]
    public void ConsumePart_AgainForTheSamePart_ReusesTheLine_AndKeepsTheFirstPriceSnapshot()
    {
        var repair = InProgress();
        var part = NewPart();
        repair.ConsumePart(part, 1, Staff, At(6));
        part.UpdateDetails("قرص SSD", "SSD-1", "تخزين", 120m, 200m, 1, At(7));

        repair.ConsumePart(part, 2, Staff, At(8));

        var line = Assert.Single(repair.Parts);
        Assert.Equal(3, line.QuantityConsumed);
        Assert.Equal(150m, line.UnitSellingPrice);
        Assert.Equal(100m, line.UnitPurchasePrice);
        Assert.Equal(2, part.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ConsumePart_RejectsANonPositiveQuantity(int quantity)
    {
        var repair = InProgress();
        var part = NewPart();

        Assert.Throws<ArgumentException>(() => repair.ConsumePart(part, quantity, Staff, At(6)));
        Assert.Empty(repair.Parts);
        Assert.Equal(5, part.Quantity);
    }

    [Fact]
    public void ConsumePart_IsRefusedWithoutEnoughStock_AndChangesNothing()
    {
        var repair = InProgress();
        var part = NewPart(quantity: 2);

        AssertRule(RepairRule.InsufficientStock, () => repair.ConsumePart(part, 3, Staff, At(6)));

        Assert.Empty(repair.Parts);
        Assert.Equal(2, part.Quantity);
        Assert.Single(part.Movements);
        Assert.Equal(At(5), repair.UpdatedAt);
    }

    [Fact]
    public void ConsumePart_IsRefused_UnlessTheRepairIsInProgress()
    {
        var part = NewPart();
        var received = RepairOrder.Receive(1, "x", Staff, Received);

        AssertRule(RepairRule.InvalidTransition, () => received.ConsumePart(part, 1, Staff, At(1)));
        Assert.Equal(5, part.Quantity);
    }

    [Fact]
    public void ReturnPart_RestoresStock_AndRecordsAReturnMovement_KeepingTheNetUsage()
    {
        var repair = InProgress();
        var part = NewPart(quantity: 5);
        repair.ConsumePart(part, 3, Staff, At(6));

        repair.ReturnPart(part, 2, Staff, At(7));

        var line = Assert.Single(repair.Parts);
        Assert.Equal(2, line.QuantityReturned);
        Assert.Equal(1, line.NetQuantity);
        Assert.Equal(4, part.Quantity);
        var movement = part.Movements.Last();
        Assert.Equal(StockMovementType.Return, movement.Type);
        Assert.Equal(2, movement.QuantityDelta);
        Assert.Same(line, movement.RepairPart);
        Assert.Equal(At(7), repair.UpdatedAt);
    }

    [Fact]
    public void ReturnPart_NeverExceedsWhatWasConsumed_AcrossSeveralReturns()
    {
        var repair = InProgress();
        var part = NewPart(quantity: 5);
        repair.ConsumePart(part, 2, Staff, At(6));
        repair.ReturnPart(part, 1, Staff, At(7));

        AssertRule(RepairRule.ReturnExceedsConsumed, () => repair.ReturnPart(part, 2, Staff, At(8)));

        Assert.Equal(1, repair.Parts.Single().QuantityReturned);
        Assert.Equal(4, part.Quantity);
    }

    [Fact]
    public void ReturnPart_IsRefused_ForAPartTheRepairNeverUsed_AndForBadQuantities()
    {
        var repair = InProgress();
        var used = NewPart();
        var other = NewPart(sku: "RAM-1");
        repair.ConsumePart(used, 1, Staff, At(6));

        AssertRule(RepairRule.PartNotUsed, () => repair.ReturnPart(other, 1, Staff, At(7)));
        Assert.Throws<ArgumentException>(() => repair.ReturnPart(used, 0, Staff, At(7)));
        Assert.Equal(5, other.Quantity);
    }

    [Fact]
    public void ReturnPart_IsRefused_OnceTheRepairIsCompleted()
    {
        var repair = InProgress();
        var part = NewPart();
        repair.ConsumePart(part, 2, Staff, At(6));
        repair.Complete(Staff, At(7));

        AssertRule(RepairRule.InvalidTransition, () => repair.ReturnPart(part, 1, Staff, At(8)));
        AssertRule(RepairRule.InvalidTransition, () => repair.ConsumePart(part, 1, Staff, At(8)));
        Assert.Equal(3, part.Quantity);
    }

    [Fact]
    public void SetLaborCost_StoresTheAmount_WhileInProgress_AndRejectsBadMoney()
    {
        var repair = InProgress();
        Assert.Equal(0m, repair.LaborCost);

        repair.SetLaborCost(100.5m, At(6));

        Assert.Equal(100.5m, repair.LaborCost);
        Assert.Equal(At(6), repair.UpdatedAt);
        Assert.Throws<ArgumentException>(() => repair.SetLaborCost(-1m, At(7)));
        Assert.Throws<ArgumentException>(() => repair.SetLaborCost(1.2345m, At(7)));
        Assert.Equal(100.5m, repair.LaborCost);
    }

    [Fact]
    public void SetLaborCost_IsRefused_OutsideInProgress()
    {
        var repair = InProgress();
        repair.Complete(Staff, At(6));

        AssertRule(RepairRule.InvalidTransition, () => repair.SetLaborCost(50m, At(7)));
    }

    [Fact]
    public void ActualCost_IsLaborPlusNetPartsAtTheirSnapshotPrices()
    {
        var repair = InProgress();
        var ssd = NewPart(quantity: 5, selling: 150m);
        var cable = NewPart(quantity: 5, sku: "CAB-1", selling: 20.25m);
        repair.ConsumePart(ssd, 2, Staff, At(6));
        repair.ConsumePart(cable, 4, Staff, At(7));
        repair.ReturnPart(cable, 1, Staff, At(8));
        repair.SetLaborCost(100m, At(9));

        Assert.Equal(300m + 60.75m, repair.PartsTotal);
        Assert.Equal(460.75m, repair.ActualCostBeforeDiscount);
    }

    [Fact]
    public void Complete_MovesInProgressToCompleted_SettingCompletedAt_AndWritingHistory()
    {
        var repair = InProgress();

        repair.Complete(Staff, At(6));

        Assert.Equal(RepairStatus.Completed, repair.Status);
        Assert.Equal(At(6), repair.CompletedAt);
        var last = repair.StatusHistory.Last();
        Assert.Equal(RepairStatus.InProgress, last.FromStatus);
        Assert.Equal(RepairStatus.Completed, last.ToStatus);
    }

    [Fact]
    public void Complete_IsRefused_FromAnyOtherStatus()
    {
        var repair = RepairOrder.Receive(1, "x", Staff, Received);

        AssertRule(RepairRule.InvalidTransition, () => repair.Complete(Staff, At(1)));
    }

    [Fact]
    public void Reopen_ReturnsToInProgress_ClearsCompletedAt_AndRecordsTheReason()
    {
        var repair = InProgress();
        repair.Complete(Staff, At(6));

        repair.Reopen("  عطل ظهر مجددًا ", Staff, At(7));

        Assert.Equal(RepairStatus.InProgress, repair.Status);
        Assert.Null(repair.CompletedAt);
        var last = repair.StatusHistory.Last();
        Assert.Equal(RepairStatus.Completed, last.FromStatus);
        Assert.Equal(RepairStatus.InProgress, last.ToStatus);
        Assert.Equal("عطل ظهر مجددًا", last.Note);
    }

    [Fact]
    public void Reopen_NeedsAReason_AndACompletedRepair()
    {
        var repair = InProgress();
        AssertRule(RepairRule.InvalidTransition, () => repair.Reopen("سبب", Staff, At(6)));

        repair.Complete(Staff, At(6));
        Assert.Throws<ArgumentException>(() => repair.Reopen(" ", Staff, At(7)));
        Assert.Equal(RepairStatus.Completed, repair.Status);
    }

    [Fact]
    public void Reopen_IsRefused_OnceInvoiced_AndMarkInvoicedNeedsACompletedRepair()
    {
        var repair = InProgress();
        AssertRule(RepairRule.InvalidTransition, () => repair.MarkInvoiced(At(6)));
        repair.Complete(Staff, At(6));

        repair.MarkInvoiced(At(7));

        Assert.Equal(At(7), repair.InvoicedAt);
        AssertRule(RepairRule.AlreadyInvoiced, () => repair.Reopen("سبب", Staff, At(8)));
        AssertRule(RepairRule.AlreadyInvoiced, () => repair.MarkInvoiced(At(8)));
        Assert.Equal(RepairStatus.Completed, repair.Status);
        Assert.Equal(At(6), repair.CompletedAt);
    }

    [Fact]
    public void Cancel_WithReturns_RestoresOnlyThoseQuantities_AndTheRestStaysConsumed()
    {
        var repair = InProgress();
        var ssd = NewPart(quantity: 5);
        var cable = NewPart(quantity: 5, sku: "CAB-1");
        repair.ConsumePart(ssd, 3, Staff, At(6));
        repair.ConsumePart(cable, 2, Staff, At(7));

        repair.Cancel("رفض العميل الإصلاح", [new PartReturn(ssd, 2)], Staff, At(8));

        Assert.Equal(RepairStatus.Cancelled, repair.Status);
        Assert.Equal(At(8), repair.CancelledAt);
        Assert.Equal(4, ssd.Quantity);
        Assert.Equal(3, cable.Quantity);
        Assert.Equal(2, repair.Parts.Single(p => p.SparePart == ssd).QuantityReturned);
        Assert.Equal(0, repair.Parts.Single(p => p.SparePart == cable).QuantityReturned);
        Assert.Equal(StockMovementType.Return, ssd.Movements.Last().Type);
        Assert.Equal("رفض العميل الإصلاح", repair.StatusHistory.Last().Note);
    }

    [Fact]
    public void Cancel_WithoutReturns_LeavesStockAndUsageUntouched()
    {
        var repair = InProgress();
        var part = NewPart(quantity: 5);
        repair.ConsumePart(part, 2, Staff, At(6));

        repair.Cancel("لا إصلاح", Staff, At(7));

        Assert.Equal(RepairStatus.Cancelled, repair.Status);
        Assert.Equal(3, part.Quantity);
        Assert.Equal(0, repair.Parts.Single().QuantityReturned);
    }

    [Fact]
    public void Cancel_RefusesAnInvalidReturn_WithoutChangingAnythingNotEvenTheValidLines()
    {
        var repair = InProgress();
        var ssd = NewPart(quantity: 5);
        var cable = NewPart(quantity: 5, sku: "CAB-1");
        repair.ConsumePart(ssd, 2, Staff, At(6));
        repair.ConsumePart(cable, 1, Staff, At(7));

        AssertRule(RepairRule.ReturnExceedsConsumed,
            () => repair.Cancel("x", [new PartReturn(ssd, 1), new PartReturn(cable, 2)], Staff, At(8)));

        Assert.Equal(RepairStatus.InProgress, repair.Status);
        Assert.Null(repair.CancelledAt);
        Assert.Null(repair.CancellationReason);
        Assert.Equal(3, ssd.Quantity);
        Assert.Equal(4, cable.Quantity);
        Assert.All(repair.Parts, p => Assert.Equal(0, p.QuantityReturned));
        Assert.Equal(At(7), repair.UpdatedAt);
    }

    [Fact]
    public void Cancel_RefusesAReturnForAPartTheRepairNeverUsed_IncludingARepairWithNoPartsYet()
    {
        var part = NewPart(quantity: 5);

        var noParts = InProgress();
        AssertRule(RepairRule.PartNotUsed, () => noParts.Cancel("x", [new PartReturn(part, 1)], Staff, At(6)));
        Assert.Equal(RepairStatus.InProgress, noParts.Status);

        var received = RepairOrder.Receive(1, "x", Staff, Received);
        AssertRule(RepairRule.PartNotUsed, () => received.Cancel("x", [new PartReturn(part, 1)], Staff, At(1)));
        Assert.Equal(5, part.Quantity);
    }

    [Fact]
    public void Cancel_RejectsDuplicateOrNonPositiveReturnLines()
    {
        var repair = InProgress();
        var part = NewPart();
        repair.ConsumePart(part, 3, Staff, At(6));

        Assert.Throws<ArgumentException>(() => repair.Cancel("x", [new PartReturn(part, 1), new PartReturn(part, 1)], Staff, At(7)));
        Assert.Throws<ArgumentException>(() => repair.Cancel("x", [new PartReturn(part, 0)], Staff, At(7)));
        Assert.Equal(RepairStatus.InProgress, repair.Status);
    }

    [Fact]
    public void Cancel_IsRefused_ForACompletedRepair()
    {
        var repair = InProgress();
        repair.Complete(Staff, At(6));

        AssertRule(RepairRule.InvalidTransition, () => repair.Cancel("x", [], Staff, At(7)));
    }

    [Fact]
    public void RecordReapproval_AddsAnApproval_WithoutChangingStatus_WhileInProgressOrCompleted()
    {
        var repair = InProgress();

        repair.RecordReapproval(600m, " زيادة التكلفة ", Staff, At(6));
        repair.Complete(Staff, At(7));
        repair.RecordReapproval(650m, null, Staff, At(8));

        Assert.Equal([450m, 600m, 650m], repair.Approvals.Select(a => a.Amount));
        Assert.Equal("زيادة التكلفة", repair.Approvals.ElementAt(1).Note);
        Assert.Equal(RepairStatus.Completed, repair.Status);
        Assert.Equal(At(8), repair.UpdatedAt);
        Assert.Equal(650m, repair.LatestApprovedAmount);
    }

    [Fact]
    public void RecordReapproval_IsRefused_BeforeWorkStarts_OnceInvoiced_AndForBadAmounts()
    {
        var awaiting = RepairOrder.Receive(1, "x", Staff, Received);
        AssertRule(RepairRule.InvalidTransition, () => awaiting.RecordReapproval(10m, null, Staff, At(1)));

        var repair = InProgress();
        Assert.Throws<ArgumentException>(() => repair.RecordReapproval(-1m, null, Staff, At(6)));
        repair.Complete(Staff, At(6));
        repair.MarkInvoiced(At(7));
        AssertRule(RepairRule.AlreadyInvoiced, () => repair.RecordReapproval(900m, null, Staff, At(8)));
        Assert.Single(repair.Approvals);
    }

    [Fact]
    public void RequiresReapproval_WhenTheActualCostExceedsTheLatestApproval()
    {
        var repair = InProgress(); // approved 450
        var part = NewPart(quantity: 5, selling: 150m);
        repair.ConsumePart(part, 2, Staff, At(6));
        repair.SetLaborCost(150m, At(7));
        Assert.False(repair.RequiresReapproval); // 300 + 150 = 450, equal is fine

        repair.SetLaborCost(150.001m, At(8));
        Assert.True(repair.RequiresReapproval);

        repair.RecordReapproval(450.001m, null, Staff, At(9));
        Assert.False(repair.RequiresReapproval);
    }
}
