using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class RepairServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    private int _staffId;
    private int _technicianId;
    private int _deviceId;

    public async Task InitializeAsync()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            return;
        }

        await fixture.ResetAsync();
        await using var context = fixture.RequireDatabase().CreateContext();
        _staffId = await TestData.SeedStaffAsync(context, "Admin");
        var customer = Customer.Create("أحمد علي", "0911111111", null, null, null, DateTime.UtcNow);
        context.Customers.Add(customer);
        var technician = Technician.Create("خالد سالم", "0912345678", "لابتوب");
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        _technicianId = technician.Id;
        _deviceId = await NewDeviceAsync(context, customer.Id, "SN-0");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<int> NewDeviceAsync(RepairDesk.DataAccess.RepairDbContext context, int customerId, string serial)
    {
        var device = Device.Create(customerId, DeviceType.Laptop, "Dell", "XPS", serial, null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return device.Id;
    }

    private RepairService CreateService() => new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private async Task<int> NewDeviceAsync(string serial)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var customerId = await context.Customers.Select(c => c.Id).FirstAsync();
        return await NewDeviceAsync(context, customerId, serial);
    }

    private static async Task AssertRuleAsync(BusinessRuleCode code, Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(action);
        Assert.Equal(code, ex.Code);
    }

    private async Task<(int Id, uint Version)> AwaitingApprovalAsync(RepairService service, bool assign = true)
    {
        var id = await service.ReceiveAsync(_deviceId, "لا يعمل", _staffId);
        if (assign)
        {
            await service.AssignTechnicianAsync(id, _technicianId, (await service.GetAsync(id)).Version);
        }

        await service.StartDiagnosisAsync(id, _staffId, (await service.GetAsync(id)).Version);
        await service.RecordDiagnosisAsync(id, "اللوحة الأم", 450m, (await service.GetAsync(id)).Version);
        await service.SendForApprovalAsync(id, _staffId, (await service.GetAsync(id)).Version);
        return (id, (await service.GetAsync(id)).Version);
    }

    [PostgresFact]
    public async Task CompleteWithLabor_SavesLaborAndCompletesOnlyOnTheDisplayedVersion()
    {
        var service = CreateService();
        var (id, _) = await AwaitingApprovalAsync(service);
        await service.ApproveAsync(id, null, _staffId, (await service.GetAsync(id)).Version);
        var shown = await service.GetAsync(id);

        // Someone else changes the repair after the user's screen loaded.
        await service.SetLaborCostAsync(id, 10m, shown.Version);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.CompleteAsync(id, 75.5m, _staffId, shown.Version));
        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
        var unchanged = await service.GetAsync(id);
        Assert.Equal(RepairStatus.InProgress, unchanged.Status);
        Assert.Equal(10m, unchanged.LaborCost);

        await service.CompleteAsync(id, 75.5m, _staffId, unchanged.Version);
        var done = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Completed, done.Status);
        Assert.Equal(75.5m, done.LaborCost);
    }

    [PostgresFact]
    public async Task SendForApproval_SavesDisplayedDiagnosisAndEstimateOnlyOnTheDisplayedVersion()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "لا يعمل", _staffId);
        await service.StartDiagnosisAsync(id, _staffId, (await service.GetAsync(id)).Version);
        var shown = await service.GetAsync(id);
        await service.RecordDiagnosisAsync(id, "البطارية", 80m, shown.Version);

        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict,
            () => service.SendForApprovalAsync(id, "الشاشة", 125.750m, _staffId, shown.Version));
        var current = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Diagnosing, current.Status);
        Assert.Equal("البطارية", current.Diagnosis);

        await service.SendForApprovalAsync(id, "الشاشة", 125.750m, _staffId, current.Version);
        var sent = await service.GetAsync(id);
        Assert.Equal(RepairStatus.AwaitingApproval, sent.Status);
        Assert.Equal("الشاشة", sent.Diagnosis);
        Assert.Equal(125.750m, sent.EstimatedCost);
    }

    [PostgresFact]
    public async Task Receive_CreatesAReceivedRepair_WithNumberAndFirstHistory()
    {
        var service = CreateService();

        var id = await service.ReceiveAsync(_deviceId, " لا يعمل ", _staffId);

        var detail = await service.GetAsync(id);
        Assert.Matches(@"^R-\d{6}$", detail.RepairNumber);
        Assert.Equal(RepairStatus.Received, detail.Status);
        Assert.Equal("لا يعمل", detail.ReportedIssue);
        Assert.Equal("Dell XPS", detail.DeviceName);
        Assert.Equal("أحمد علي", detail.CustomerName);
        var entry = Assert.Single(detail.History);
        Assert.Null(entry.FromStatus);
        Assert.Equal("Admin", entry.StaffDisplayName);
    }

    [PostgresFact]
    public async Task Receive_RejectsBlankIssue_UnknownDevice_AndASecondActiveRepair()
    {
        var service = CreateService();

        var blank = await Assert.ThrowsAsync<BusinessRuleException>(() => service.ReceiveAsync(_deviceId, " ", _staffId));
        Assert.Contains("المشكلة", blank.Message);
        await AssertRuleAsync(BusinessRuleCode.NotFound, () => service.ReceiveAsync(99999, "x", _staffId));

        await service.ReceiveAsync(_deviceId, "أولى", _staffId);
        await AssertRuleAsync(BusinessRuleCode.DeviceHasActiveRepair, () => service.ReceiveAsync(_deviceId, "ثانية", _staffId));
        Assert.Single(await service.ListAsync(null, activeOnly: false));
    }

    [PostgresFact]
    public async Task FullHappyPath_ReachesInProgress_WithApprovalAndHistory()
    {
        var service = CreateService();
        var (id, version) = await AwaitingApprovalAsync(service);

        await service.ApproveAsync(id, "هاتفيًا", _staffId, version);

        var detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.InProgress, detail.Status);
        Assert.Equal("خالد سالم", detail.TechnicianName);
        Assert.Equal(450m, Assert.Single(detail.Approvals).Amount);
        Assert.Equal(
            [RepairStatus.Received, RepairStatus.Diagnosing, RepairStatus.AwaitingApproval, RepairStatus.InProgress],
            detail.History.Select(h => h.ToStatus));
    }

    [PostgresFact]
    public async Task Approve_WithoutATechnician_IsRefused_AndChangesNothing()
    {
        var service = CreateService();
        var (id, version) = await AwaitingApprovalAsync(service, assign: false);

        await AssertRuleAsync(BusinessRuleCode.TechnicianRequired, () => service.ApproveAsync(id, null, _staffId, version));

        var detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.AwaitingApproval, detail.Status);
        Assert.Empty(detail.Approvals);
    }

    [PostgresFact]
    public async Task SendForApproval_WithoutADiagnosis_IsRefused()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "x", _staffId);
        await service.StartDiagnosisAsync(id, _staffId, (await service.GetAsync(id)).Version);

        await AssertRuleAsync(
            BusinessRuleCode.DiagnosisRequired,
            async () => await service.SendForApprovalAsync(id, _staffId, (await service.GetAsync(id)).Version));
    }

    [PostgresFact]
    public async Task InvalidTransitions_AreRejected_WithAnArabicMessage()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "x", _staffId);
        var version = (await service.GetAsync(id)).Version;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveAsync(id, null, _staffId, version));
        Assert.Equal(BusinessRuleCode.InvalidRepairTransition, ex.Code);
        Assert.Contains("الحالة", ex.Message);
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => service.SendForApprovalAsync(id, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => service.ReviseAsync(id, "x", _staffId, version));
        Assert.Equal(RepairStatus.Received, (await service.GetAsync(id)).Status);
    }

    [PostgresFact]
    public async Task Revise_ReturnsToDiagnosing_WithReason_AndASecondRoundWorks()
    {
        var service = CreateService();
        var (id, version) = await AwaitingApprovalAsync(service);

        await service.ReviseAsync(id, "طلب تخفيض", _staffId, version);
        var revised = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Diagnosing, revised.Status);
        Assert.Equal("طلب تخفيض", revised.History.Last().Note);

        await service.RecordDiagnosisAsync(id, "محدّث", 300m, revised.Version);
        await service.SendForApprovalAsync(id, _staffId, (await service.GetAsync(id)).Version);
        await service.ApproveAsync(id, null, _staffId, (await service.GetAsync(id)).Version);

        var approved = await service.GetAsync(id);
        Assert.Equal(RepairStatus.InProgress, approved.Status);
        Assert.Equal(300m, Assert.Single(approved.Approvals).Amount);
    }

    [PostgresFact]
    public async Task Cancel_RecordsReason_ClosesTheRepair_AndFreesTheDevice()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "x", _staffId);

        await AssertRuleAsync(BusinessRuleCode.General, async () => await service.CancelAsync(id, " ", _staffId, (await service.GetAsync(id)).Version));
        await service.CancelAsync(id, "رفض العميل", _staffId, (await service.GetAsync(id)).Version);

        var detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Cancelled, detail.Status);
        Assert.Equal("رفض العميل", detail.CancellationReason);
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => service.CancelAsync(id, "مرة أخرى", _staffId, detail.Version));
        await service.ReceiveAsync(_deviceId, "جديدة", _staffId); // device is free again
    }

    [PostgresFact]
    public async Task AssignTechnician_Reassigns_AndRejectsAnUnknownTechnician()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "x", _staffId);
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            context.Technicians.Add(Technician.Create("سعد", "0922222222", "شبكات"));
            await context.SaveChangesAsync();
        }

        await service.AssignTechnicianAsync(id, _technicianId, (await service.GetAsync(id)).Version);
        var second = await fixture.RequireDatabase().CreateContext().Technicians.Where(t => t.FullName == "سعد").Select(t => t.Id).SingleAsync();
        await service.AssignTechnicianAsync(id, second, (await service.GetAsync(id)).Version);

        Assert.Equal("سعد", (await service.GetAsync(id)).TechnicianName);
        await AssertRuleAsync(
            BusinessRuleCode.NotFound,
            async () => await service.AssignTechnicianAsync(id, 99999, (await service.GetAsync(id)).Version));
    }

    [PostgresFact]
    public async Task List_FiltersByTermAndActiveOnly_NewestFirst()
    {
        var service = CreateService();
        var other = await NewDeviceAsync("SN-ABC");
        var first = await service.ReceiveAsync(_deviceId, "شاشة مكسورة", _staffId);
        var second = await service.ReceiveAsync(other, "لا يعمل", _staffId);
        await service.CancelAsync(first, "x", _staffId, (await service.GetAsync(first)).Version);

        Assert.Equal([second, first], (await service.ListAsync(null, activeOnly: false)).Select(r => r.Id));
        Assert.Equal([second], (await service.ListAsync(null, activeOnly: true)).Select(r => r.Id));
        Assert.Equal([first], (await service.ListAsync("مكسورة", false)).Select(r => r.Id));
        Assert.Equal([second], (await service.ListAsync("sn-abc", false)).Select(r => r.Id));
        Assert.Equal([second], (await service.ListAsync("أحمد", true)).Select(r => r.Id));
        Assert.Empty(await service.ListAsync("%", false));
    }

    [PostgresFact]
    public async Task Get_OfAMissingRepair_IsNotFound()
    {
        await AssertRuleAsync(BusinessRuleCode.NotFound, () => CreateService().GetAsync(99999));
    }

    [PostgresFact]
    public async Task StaleVersion_IsAConcurrencyConflict_WithoutChangingAnything()
    {
        var service = CreateService();
        var id = await service.ReceiveAsync(_deviceId, "x", _staffId);
        var stale = (await service.GetAsync(id)).Version;
        await service.AssignTechnicianAsync(id, _technicianId, stale);

        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => service.StartDiagnosisAsync(id, _staffId, stale));

        Assert.Equal(RepairStatus.Received, (await service.GetAsync(id)).Status);
    }

    [PostgresFact]
    public async Task StaleVersion_AfterAnotherChangeAlreadyCommitted_IsAConflict_NotAnInvalidTransition()
    {
        var service = CreateService();
        var (id, stale) = await AwaitingApprovalAsync(service);
        await service.CancelAsync(id, "إلغاء من نافذة أخرى", _staffId, stale); // the repair is now Cancelled

        // Approving from AwaitingApproval is invalid against the new state, but the user's real problem is staleness.
        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => service.ApproveAsync(id, null, _staffId, stale));
        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => service.CancelAsync(id, "مرة أخرى", _staffId, stale));

        var detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Cancelled, detail.Status);
        Assert.Empty(detail.Approvals);

        // With a fresh version the same call is a genuine invalid transition.
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => service.ApproveAsync(id, null, _staffId, detail.Version));
    }

    /// <summary>Runs the actions together (released by a barrier); returns the success count and the failure codes.</summary>
    private static async Task<(int Succeeded, List<BusinessRuleCode> Failures)> RunTogetherAsync(IEnumerable<Func<Task>> actions)
    {
        using var gate = new ManualResetEventSlim(false);
        var tasks = actions.Select(action => Task.Run(async () =>
        {
            gate.Wait();
            try
            {
                await action();
                return (BusinessRuleCode?)null;
            }
            catch (BusinessRuleException ex)
            {
                return ex.Code;
            }
        })).ToList();
        gate.Set();
        var results = await Task.WhenAll(tasks);
        return (results.Count(r => r is null), results.Where(r => r is not null).Select(r => r!.Value).ToList());
    }

    [PostgresFact]
    public async Task ConcurrentReceives_ForOneDevice_LetExactlyOneSucceed()
    {
        var service = CreateService();
        for (var i = 0; i < 30; i++)
        {
            var device = await NewDeviceAsync($"RACE-{i}");

            var (succeeded, failures) = await RunTogetherAsync(Enumerable.Range(0, 3)
                .Select<int, Func<Task>>(_ => () => service.ReceiveAsync(device, "سباق", _staffId)));

            Assert.Equal(1, succeeded);
            Assert.All(failures, code => Assert.Equal(BusinessRuleCode.DeviceHasActiveRepair, code));
            Assert.Single(await service.ListAsync($"RACE-{i}", activeOnly: false));
        }
    }

    [PostgresFact]
    public async Task ConflictingTransitions_CancelVersusApprove_LetExactlyOneWin()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            var device = await NewDeviceAsync($"CVA-{i}");
            _deviceId = device;
            var (id, version) = await AwaitingApprovalAsync(service);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => service.ApproveAsync(id, null, _staffId, version),
                () => service.CancelAsync(id, "إلغاء", _staffId, version),
            ]);

            Assert.Equal(1, succeeded);
            Assert.Equal(BusinessRuleCode.ConcurrencyConflict, Assert.Single(failures));
            var detail = await service.GetAsync(id);
            Assert.Contains(detail.Status, new[] { RepairStatus.InProgress, RepairStatus.Cancelled });
            Assert.Equal(detail.Status == RepairStatus.InProgress ? 1 : 0, detail.Approvals.Count);
            Assert.Equal(detail.Status == RepairStatus.Cancelled, detail.History.Last().ToStatus == RepairStatus.Cancelled);
        }
    }

    [PostgresFact]
    public async Task ConcurrentIdenticalTransitions_ApplyOnlyOnce()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            _deviceId = await NewDeviceAsync($"SAME-{i}");
            var (id, version) = await AwaitingApprovalAsync(service);

            var (succeeded, failures) = await RunTogetherAsync(Enumerable.Range(0, 3)
                .Select<int, Func<Task>>(_ => () => service.ApproveAsync(id, null, _staffId, version)));

            Assert.Equal(1, succeeded);
            Assert.All(failures, code => Assert.Equal(BusinessRuleCode.ConcurrencyConflict, code)); // whatever the interleaving
            Assert.Single((await service.GetAsync(id)).Approvals);
        }
    }
}
