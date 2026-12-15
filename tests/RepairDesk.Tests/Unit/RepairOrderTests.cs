using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class RepairOrderTests
{
    private const int Staff = 3;
    private static readonly DateTime Received = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static DateTime At(int hours) => Received.AddHours(hours);

    private static RepairOrder NewRepair() => RepairOrder.Receive(1, "لا يعمل", Staff, Received);

    private static RepairOrder Diagnosing()
    {
        var repair = NewRepair();
        repair.StartDiagnosis(Staff, At(1));
        return repair;
    }

    private static RepairOrder AwaitingApproval(bool withTechnician = true)
    {
        var repair = Diagnosing();
        if (withTechnician)
        {
            repair.AssignTechnician(7, At(2));
        }

        repair.RecordDiagnosis("اللوحة الأم تالفة", 450m, At(3));
        repair.SendForApproval(Staff, At(4));
        return repair;
    }

    private static RepairOrder InProgress()
    {
        var repair = AwaitingApproval();
        repair.ApproveEstimate("وافق العميل هاتفيًا", Staff, At(5));
        return repair;
    }

    private static void AssertRule(RepairRule expected, Action action)
    {
        var ex = Assert.Throws<RepairRuleException>(action);
        Assert.Equal(expected, ex.Rule);
    }

    [Fact]
    public void Receive_StartsReceived_Unassigned_WithAFirstHistoryEntry()
    {
        var repair = NewRepair();

        Assert.Null(repair.TechnicianId);
        Assert.Equal(RepairStatus.Received, repair.Status);
        var entry = Assert.Single(repair.StatusHistory);
        Assert.Null(entry.FromStatus);
        Assert.Equal(RepairStatus.Received, entry.ToStatus);
        Assert.Equal(Staff, entry.StaffAccountId);
        Assert.Equal(Received, entry.ChangedAt);
    }

    [Fact]
    public void Receive_RejectsBlankIssue_AndNonUtcTime()
    {
        Assert.Throws<ArgumentException>(() => RepairOrder.Receive(1, "  ", Staff, Received));
        Assert.Throws<ArgumentException>(() => RepairOrder.Receive(1, "x", Staff, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public void AssignTechnician_SetsAndReassigns_AndTouchesUpdatedAt()
    {
        var repair = NewRepair();

        repair.AssignTechnician(7, At(2));
        Assert.Equal(7, repair.TechnicianId);
        Assert.Equal(At(2), repair.UpdatedAt);

        repair.AssignTechnician(8, At(3));
        Assert.Equal(8, repair.TechnicianId);
        Assert.Equal(RepairStatus.Received, repair.Status);
    }

    [Fact]
    public void AssignTechnician_RejectsNonUtcTimestamp()
    {
        var repair = NewRepair();

        Assert.Throws<ArgumentException>(() => repair.AssignTechnician(7, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
        Assert.Null(repair.TechnicianId);
    }

    [Fact]
    public void AssignTechnician_IsRefused_OnceTheRepairIsCancelled()
    {
        var repair = NewRepair();
        repair.Cancel("رفض العميل", Staff, At(1));

        AssertRule(RepairRule.InvalidTransition, () => repair.AssignTechnician(7, At(2)));
    }

    [Fact]
    public void StartDiagnosis_MovesReceivedToDiagnosing_AndWritesHistory()
    {
        var repair = Diagnosing();

        Assert.Equal(RepairStatus.Diagnosing, repair.Status);
        var last = repair.StatusHistory.Last();
        Assert.Equal(RepairStatus.Received, last.FromStatus);
        Assert.Equal(RepairStatus.Diagnosing, last.ToStatus);
        Assert.Equal(At(1), repair.UpdatedAt);
    }

    [Fact]
    public void StartDiagnosis_IsRefused_FromAnyOtherStatus()
    {
        var repair = Diagnosing();

        AssertRule(RepairRule.InvalidTransition, () => repair.StartDiagnosis(Staff, At(2)));
    }

    [Fact]
    public void RecordDiagnosis_StoresDiagnosisAndEstimate_OnlyWhileDiagnosing()
    {
        var repair = NewRepair();
        AssertRule(RepairRule.InvalidTransition, () => repair.RecordDiagnosis("x", 10m, At(1)));

        repair.StartDiagnosis(Staff, At(1));
        repair.RecordDiagnosis("  اللوحة الأم تالفة ", 450.5m, At(2));

        Assert.Equal("اللوحة الأم تالفة", repair.Diagnosis);
        Assert.Equal(450.5m, repair.EstimatedCost);
    }

    [Fact]
    public void RecordDiagnosis_RejectsBlankText_AndBadMoney_WithoutChangingAnything()
    {
        var repair = Diagnosing();

        Assert.Throws<ArgumentException>(() => repair.RecordDiagnosis(" ", 10m, At(2)));
        Assert.Throws<ArgumentException>(() => repair.RecordDiagnosis("x", -1m, At(2)));
        Assert.Throws<ArgumentException>(() => repair.RecordDiagnosis("x", 1.2345m, At(2)));
        Assert.Null(repair.Diagnosis);
        Assert.Null(repair.EstimatedCost);
    }

    [Fact]
    public void SendForApproval_NeedsADiagnosisAndAnEstimate()
    {
        var repair = Diagnosing();

        AssertRule(RepairRule.DiagnosisRequired, () => repair.SendForApproval(Staff, At(2)));
    }

    [Fact]
    public void SendForApproval_MovesToAwaitingApproval()
    {
        var repair = AwaitingApproval();

        Assert.Equal(RepairStatus.AwaitingApproval, repair.Status);
        Assert.Equal(RepairStatus.AwaitingApproval, repair.StatusHistory.Last().ToStatus);
    }

    [Fact]
    public void ApproveEstimate_RecordsTheExactEstimateAfterRevision()
    {
        var repair = AwaitingApproval();
        repair.Revise("تعديل التقدير", Staff, At(5));
        repair.RecordDiagnosis("تشخيص محدّث", 312.875m, At(6));
        repair.SendForApproval(Staff, At(7));

        repair.ApproveEstimate(null, Staff, At(8));

        Assert.Equal(312.875m, Assert.Single(repair.Approvals).Amount);
    }

    [Fact]
    public void ApproveEstimate_RecordsAnApproval_AndMovesToInProgress()
    {
        var repair = InProgress();

        Assert.Equal(RepairStatus.InProgress, repair.Status);
        var approval = Assert.Single(repair.Approvals);
        Assert.Equal(450m, approval.Amount);
        Assert.Equal("وافق العميل هاتفيًا", approval.Note);
        Assert.Equal(Staff, approval.StaffAccountId);
        Assert.Equal(At(5), approval.ApprovedAt);
        Assert.Equal(RepairStatus.InProgress, repair.StatusHistory.Last().ToStatus);
    }

    [Fact]
    public void ApproveEstimate_NeedsATechnician()
    {
        var repair = AwaitingApproval(withTechnician: false);

        AssertRule(RepairRule.TechnicianRequired, () => repair.ApproveEstimate(null, Staff, At(5)));
        Assert.Equal(RepairStatus.AwaitingApproval, repair.Status);
        Assert.Empty(repair.Approvals);
    }

    [Fact]
    public void ApproveEstimate_WithoutAnEstimate_IsRefusedAsABusinessRule()
    {
        var repair = AwaitingApproval();
        // Unreachable through the public API (SendForApproval requires an estimate); a corrupted row must still not NRE.
        typeof(RepairOrder).GetProperty(nameof(RepairOrder.EstimatedCost))!.SetValue(repair, null);

        AssertRule(RepairRule.DiagnosisRequired, () => repair.ApproveEstimate(null, Staff, At(5)));
        Assert.Equal(RepairStatus.AwaitingApproval, repair.Status);
        Assert.Empty(repair.Approvals);
    }

    [Fact]
    public void ApproveEstimate_IsRefused_FromOtherStatuses()
    {
        AssertRule(RepairRule.InvalidTransition, () => Diagnosing().ApproveEstimate(null, Staff, At(5)));
    }

    [Fact]
    public void Revise_ReturnsToDiagnosing_WithAMandatoryReason()
    {
        var repair = AwaitingApproval();

        Assert.Throws<ArgumentException>(() => repair.Revise(" ", Staff, At(5)));
        repair.Revise("العميل طلب تخفيض التكلفة", Staff, At(5));

        Assert.Equal(RepairStatus.Diagnosing, repair.Status);
        var last = repair.StatusHistory.Last();
        Assert.Equal(RepairStatus.AwaitingApproval, last.FromStatus);
        Assert.Equal("العميل طلب تخفيض التكلفة", last.Note);
    }

    [Fact]
    public void Revise_IsRefused_OutsideAwaitingApproval()
    {
        AssertRule(RepairRule.InvalidTransition, () => Diagnosing().Revise("x", Staff, At(5)));
        AssertRule(RepairRule.InvalidTransition, () => InProgress().Revise("x", Staff, At(6)));
    }

    [Fact]
    public void Revise_AllowsAFullSecondRound()
    {
        var repair = AwaitingApproval();
        repair.Revise("تعديل", Staff, At(5));
        repair.RecordDiagnosis("تشخيص محدّث", 300m, At(6));
        repair.SendForApproval(Staff, At(7));
        repair.ApproveEstimate(null, Staff, At(8));

        Assert.Equal(RepairStatus.InProgress, repair.Status);
        Assert.Equal(300m, Assert.Single(repair.Approvals).Amount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Cancel_IsAllowed_BeforeCompletion_AndRecordsReasonAndHistory(int stage)
    {
        var repair = stage switch
        {
            0 => NewRepair(),
            1 => Diagnosing(),
            2 => AwaitingApproval(),
            _ => InProgress(),
        };
        var from = repair.Status;

        repair.Cancel(" رفض العميل ", Staff, At(10));

        Assert.Equal(RepairStatus.Cancelled, repair.Status);
        Assert.Equal("رفض العميل", repair.CancellationReason);
        Assert.Equal(At(10), repair.CancelledAt);
        var last = repair.StatusHistory.Last();
        Assert.Equal(from, last.FromStatus);
        Assert.Equal(RepairStatus.Cancelled, last.ToStatus);
        Assert.Equal("رفض العميل", last.Note);
    }

    [Fact]
    public void Cancel_NeedsAReason_AndIsFinal()
    {
        var repair = NewRepair();

        Assert.Throws<ArgumentException>(() => repair.Cancel(" ", Staff, At(1)));
        Assert.Equal(RepairStatus.Received, repair.Status);

        repair.Cancel("سبب", Staff, At(1));
        AssertRule(RepairRule.InvalidTransition, () => repair.Cancel("مرة أخرى", Staff, At(2)));
        AssertRule(RepairRule.InvalidTransition, () => repair.StartDiagnosis(Staff, At(2)));
    }

    [Fact]
    public void StatusHistory_AndApprovals_AreReadOnlyViews()
    {
        var repair = InProgress();

        Assert.False(repair.StatusHistory is List<RepairStatusHistory>);
        Assert.Equal(
            [RepairStatus.Received, RepairStatus.Diagnosing, RepairStatus.AwaitingApproval, RepairStatus.InProgress],
            repair.StatusHistory.Select(h => h.ToStatus));
    }
}
