using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RepairDesk.Business;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;
using System.Data.Common;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class RepairPartsServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    private int _staffId;
    private int _technicianId;
    private int _customerId;
    private int _partId;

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
        _customerId = customer.Id;
        _technicianId = technician.Id;
        _partId = await NewPartAsync("SSD-1", quantity: 5);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private RepairService CreateService() => new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private async Task<int> NewPartAsync(string sku, int quantity, decimal selling = 150m)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var part = SparePart.Create("قطعة " + sku, sku, "عام", 100m, selling, 1, quantity, _staffId, DateTime.UtcNow);
        context.SpareParts.Add(part);
        await context.SaveChangesAsync();
        return part.Id;
    }

    private async Task<int> NewDeviceAsync(string serial)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var device = Device.Create(_customerId, DeviceType.Laptop, "Dell", "XPS", serial, null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return device.Id;
    }

    /// <summary>A new repair on a fresh device, approved at <paramref name="approved"/> and InProgress.</summary>
    private async Task<int> InProgressAsync(RepairService service, decimal approved = 450m)
    {
        var deviceId = await NewDeviceAsync($"SN-{Guid.NewGuid():N}");
        var id = await service.ReceiveAsync(deviceId, "لا يعمل", _staffId);
        await service.AssignTechnicianAsync(id, _technicianId, await VersionAsync(service, id));
        await service.StartDiagnosisAsync(id, _staffId, await VersionAsync(service, id));
        await service.RecordDiagnosisAsync(id, "اللوحة الأم", approved, await VersionAsync(service, id));
        await service.SendForApprovalAsync(id, _staffId, await VersionAsync(service, id));
        await service.ApproveAsync(id, null, _staffId, await VersionAsync(service, id));
        return id;
    }

    private static async Task<uint> VersionAsync(RepairService service, int id) => (await service.GetAsync(id)).Version;

    private static async Task AssertRuleAsync(BusinessRuleCode code, Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(action);
        Assert.Equal(code, ex.Code);
    }

    private async Task<(int Quantity, int MovementSum)> StockAsync(int partId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var quantity = await context.SpareParts.Where(p => p.Id == partId).Select(p => p.Quantity).SingleAsync();
        var sum = await context.StockMovements.Where(m => m.SparePartId == partId).SumAsync(m => m.QuantityDelta);
        return (quantity, sum);
    }

    [PostgresFact]
    public async Task ListMovements_ShowsRepairNumbersAndKeepsUnlinkedAdjustmentHistory()
    {
        var repairs = CreateService();
        var id = await InProgressAsync(repairs);
        var repairNumber = (await repairs.GetAsync(id)).RepairNumber;
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

        await repairs.ConsumePartAsync(id, _partId, 2, _staffId, await VersionAsync(repairs, id));
        await repairs.ReturnPartAsync(id, _partId, 1, _staffId, await VersionAsync(repairs, id));
        await inventory.AdjustAsync(_partId, -1, "جرد المخزون", _staffId);

        var movements = await inventory.ListMovementsAsync(_partId);
        Assert.Equal(
            [
                (StockMovementType.Adjustment, null, "جرد المخزون"),
                (StockMovementType.Return, repairNumber, null),
                (StockMovementType.RepairConsumption, repairNumber, null),
                (StockMovementType.StockIn, null, StockMovement.OpeningBalanceReason),
            ],
            movements.Select(m => (m.Type, m.RepairNumber, m.Reason)));
    }

    [PostgresFact]
    public async Task ConsumePart_RecordsUsageWithSnapshot_AndAPriceChangeLaterDoesNotAlterIt()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);

        await service.ConsumePartAsync(id, _partId, 2, _staffId, await VersionAsync(service, id));
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var part = await context.SpareParts.SingleAsync(p => p.Id == _partId);
            part.UpdateDetails(part.Name, part.Sku, part.Category, 120m, 999m, 1, DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        await service.ConsumePartAsync(id, _partId, 1, _staffId, await VersionAsync(service, id));

        var detail = await service.GetAsync(id);
        var line = Assert.Single(detail.Parts);
        Assert.Equal(3, line.QuantityConsumed);
        Assert.Equal(150m, line.UnitSellingPrice);
        Assert.Equal(450m, line.LineTotal);
        Assert.Equal(450m, detail.PartsTotal);
        Assert.Equal((2, 2), await StockAsync(_partId));
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var consumption = (await inventory.ListMovementsAsync(_partId)).Where(m => m.Type == StockMovementType.RepairConsumption).ToList();
        Assert.Equal([-1, -2], consumption.Select(m => m.QuantityDelta));
    }

    [PostgresFact]
    public async Task ConsumePart_IsRefused_ForInsufficientStock_WrongStatus_UnknownPart_BadQuantity_AndStaleVersion()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);
        var version = await VersionAsync(service, id);

        await AssertRuleAsync(BusinessRuleCode.InsufficientStock, () => service.ConsumePartAsync(id, _partId, 6, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.NotFound, () => service.ConsumePartAsync(id, 99999, 1, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.NotFound, () => service.ConsumePartAsync(99999, _partId, 1, _staffId, version));
        var bad = await Assert.ThrowsAsync<BusinessRuleException>(() => service.ConsumePartAsync(id, _partId, 0, _staffId, version));
        Assert.Equal(BusinessRuleCode.General, bad.Code);
        Assert.Contains("الكمية", bad.Message);

        await service.ConsumePartAsync(id, _partId, 1, _staffId, version);
        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => service.ConsumePartAsync(id, _partId, 1, _staffId, version));

        var received = await service.ReceiveAsync(await NewDeviceAsync("SN-R"), "x", _staffId);
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition,
            async () => await service.ConsumePartAsync(received, _partId, 1, _staffId, await VersionAsync(service, received)));
        Assert.Equal((4, 4), await StockAsync(_partId));
    }

    [PostgresFact]
    public async Task ReturnPart_RestoresStock_AndNeverExceedsTheConsumedQuantity()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);
        await service.ConsumePartAsync(id, _partId, 3, _staffId, await VersionAsync(service, id));

        await service.ReturnPartAsync(id, _partId, 2, _staffId, await VersionAsync(service, id));

        var line = Assert.Single((await service.GetAsync(id)).Parts);
        Assert.Equal((3, 2, 1), (line.QuantityConsumed, line.QuantityReturned, line.NetQuantity));
        Assert.Equal((4, 4), await StockAsync(_partId));
        await AssertRuleAsync(BusinessRuleCode.ReturnExceedsConsumed,
            async () => await service.ReturnPartAsync(id, _partId, 2, _staffId, await VersionAsync(service, id)));
        var other = await NewPartAsync("RAM-1", 3);
        await AssertRuleAsync(BusinessRuleCode.PartNotUsed,
            async () => await service.ReturnPartAsync(id, other, 1, _staffId, await VersionAsync(service, id)));
        Assert.Equal((4, 4), await StockAsync(_partId));
        Assert.Equal((3, 3), await StockAsync(other));
    }

    [PostgresFact]
    public async Task Labor_Completion_Reopen_AndReapproval_FlowThroughTheDetail()
    {
        var service = CreateService();
        var id = await InProgressAsync(service, approved: 450m);
        await service.ConsumePartAsync(id, _partId, 2, _staffId, await VersionAsync(service, id)); // 300
        await service.SetLaborCostAsync(id, 100m, await VersionAsync(service, id));
        var detail = await service.GetAsync(id);
        Assert.Equal((100m, 300m, 400m, false), (detail.LaborCost, detail.PartsTotal, detail.ActualCost, detail.RequiresReapproval));

        await service.SetLaborCostAsync(id, 200m, detail.Version);
        await service.CompleteAsync(id, _staffId, await VersionAsync(service, id));
        detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Completed, detail.Status);
        Assert.NotNull(detail.CompletedAtUtc);
        Assert.Equal((500m, 450m, true), (detail.ActualCost, detail.LatestApprovedAmount, detail.RequiresReapproval));

        await service.ReapproveAsync(id, 500m, "وافق العميل", _staffId, detail.Version);
        detail = await service.GetAsync(id);
        Assert.False(detail.RequiresReapproval);
        Assert.Equal([450m, 500m], detail.Approvals.Select(a => a.Amount));

        await service.ReopenAsync(id, "عطل جديد", _staffId, detail.Version);
        detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.InProgress, detail.Status);
        Assert.Null(detail.CompletedAtUtc);
        Assert.Equal("عطل جديد", detail.History.Last().Note);
    }

    [PostgresFact]
    public async Task Complete_Reopen_Labor_AndReapproval_RejectInvalidStatesAndInput()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition,
            async () => await service.ReopenAsync(id, "سبب", _staffId, await VersionAsync(service, id)));
        var bad = await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await service.SetLaborCostAsync(id, -1m, await VersionAsync(service, id)));
        Assert.Contains("العمالة", bad.Message);
        await service.CompleteAsync(id, _staffId, await VersionAsync(service, id));

        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition,
            async () => await service.SetLaborCostAsync(id, 10m, await VersionAsync(service, id)));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition,
            async () => await service.CompleteAsync(id, _staffId, await VersionAsync(service, id)));
        var blank = await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await service.ReopenAsync(id, " ", _staffId, await VersionAsync(service, id)));
        Assert.Contains("السبب", blank.Message);

        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync("UPDATE repair_orders SET invoiced_at = now()");
        }

        await AssertRuleAsync(BusinessRuleCode.RepairAlreadyInvoiced,
            async () => await service.ReopenAsync(id, "سبب", _staffId, await VersionAsync(service, id)));
        await AssertRuleAsync(BusinessRuleCode.RepairAlreadyInvoiced,
            async () => await service.ReapproveAsync(id, 900m, null, _staffId, await VersionAsync(service, id)));
        Assert.Equal(RepairStatus.Completed, (await service.GetAsync(id)).Status);
    }

    [PostgresFact]
    public async Task Cancel_WithReturns_RestoresTheChosenQuantities_AndTheRestStaysConsumed()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);
        var cable = await NewPartAsync("CAB-1", 4);
        await service.ConsumePartAsync(id, _partId, 3, _staffId, await VersionAsync(service, id));
        await service.ConsumePartAsync(id, cable, 2, _staffId, await VersionAsync(service, id));

        await service.CancelAsync(id, "رفض العميل", [new PartReturnInput(_partId, 2)], _staffId, await VersionAsync(service, id));

        var detail = await service.GetAsync(id);
        Assert.Equal(RepairStatus.Cancelled, detail.Status);
        Assert.Equal([2, 0], detail.Parts.OrderBy(p => p.SparePartId).Select(p => p.QuantityReturned));
        Assert.Equal((4, 4), await StockAsync(_partId));
        Assert.Equal((2, 2), await StockAsync(cable));
    }

    [PostgresFact]
    public async Task Cancel_RefusesAnInvalidReturn_AndChangesNothing_IncludingARepairWithNoPartsYet()
    {
        var service = CreateService();
        var id = await InProgressAsync(service);

        await AssertRuleAsync(BusinessRuleCode.PartNotUsed,
            async () => await service.CancelAsync(id, "x", [new PartReturnInput(_partId, 1)], _staffId, await VersionAsync(service, id)));
        Assert.Equal(RepairStatus.InProgress, (await service.GetAsync(id)).Status);

        await service.ConsumePartAsync(id, _partId, 1, _staffId, await VersionAsync(service, id));
        await AssertRuleAsync(BusinessRuleCode.ReturnExceedsConsumed,
            async () => await service.CancelAsync(id, "x", [new PartReturnInput(_partId, 2)], _staffId, await VersionAsync(service, id)));
        Assert.Equal(RepairStatus.InProgress, (await service.GetAsync(id)).Status);
        Assert.Equal((4, 4), await StockAsync(_partId));

        // Cancelling without naming returns keeps the part consumed.
        await service.CancelAsync(id, "لا إصلاح", _staffId, await VersionAsync(service, id));
        Assert.Equal((4, 4), await StockAsync(_partId));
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
    public async Task LastUnitRace_TwoRepairsConsumingTheLastUnit_LetExactlyOneSucceed()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            var part = await NewPartAsync($"LAST-{i}", quantity: 1);
            var first = await InProgressAsync(service);
            var second = await InProgressAsync(service);
            var v1 = await VersionAsync(service, first);
            var v2 = await VersionAsync(service, second);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => service.ConsumePartAsync(first, part, 1, _staffId, v1),
                () => service.ConsumePartAsync(second, part, 1, _staffId, v2),
            ]);

            Assert.Equal(1, succeeded);
            Assert.Contains(Assert.Single(failures), new[] { BusinessRuleCode.ConcurrencyConflict, BusinessRuleCode.InsufficientStock });
            Assert.Equal((0, 0), await StockAsync(part));
            await using var context = fixture.RequireDatabase().CreateContext();
            Assert.Equal(1, await context.StockMovements.CountAsync(m => m.SparePartId == part && m.Type == StockMovementType.RepairConsumption));
            Assert.Equal(1, await context.RepairParts.CountAsync(p => p.SparePartId == part));
        }
    }

    [PostgresFact]
    public async Task CancelVersusConsume_OnOneRepair_LetExactlyOneWin_AndStockStaysConsistent()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            var part = await NewPartAsync($"CVC-{i}", quantity: 3);
            var id = await InProgressAsync(service);
            await service.ConsumePartAsync(id, part, 1, _staffId, await VersionAsync(service, id));
            var version = await VersionAsync(service, id);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => service.ConsumePartAsync(id, part, 1, _staffId, version),
                () => service.CancelAsync(id, "إلغاء", [new PartReturnInput(part, 1)], _staffId, version),
            ]);

            Assert.Equal(1, succeeded);
            Assert.Equal(BusinessRuleCode.ConcurrencyConflict, Assert.Single(failures));
            var detail = await service.GetAsync(id);
            var line = Assert.Single(detail.Parts);
            var stock = await StockAsync(part);
            Assert.Equal(stock.Quantity, stock.MovementSum);
            if (detail.Status == RepairStatus.Cancelled)
            {
                Assert.Equal((1, 1, 3), (line.QuantityConsumed, line.QuantityReturned, stock.Quantity));
            }
            else
            {
                Assert.Equal((2, 0, 1), (line.QuantityConsumed, line.QuantityReturned, stock.Quantity));
            }
        }
    }

    [PostgresFact]
    public async Task ConcurrentReturns_NeverReturnMoreThanWasConsumed()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            var part = await NewPartAsync($"RET-{i}", quantity: 3);
            var id = await InProgressAsync(service);
            await service.ConsumePartAsync(id, part, 2, _staffId, await VersionAsync(service, id));
            var version = await VersionAsync(service, id);

            var (succeeded, _) = await RunTogetherAsync(
            [
                () => service.ReturnPartAsync(id, part, 2, _staffId, version),
                () => service.ReturnPartAsync(id, part, 2, _staffId, version),
            ]);

            Assert.Equal(1, succeeded);
            var line = Assert.Single((await service.GetAsync(id)).Parts);
            Assert.Equal((2, 2), (line.QuantityConsumed, line.QuantityReturned));
            var stock = await StockAsync(part);
            Assert.Equal((3, 3), (stock.Quantity, stock.MovementSum));
        }
    }

    [PostgresFact]
    public async Task Cancel_IsAtomic_AFaultAfterEveryWrite_RollsBackEverything()
    {
        var database = fixture.RequireDatabase();
        var seedService = CreateService();
        var id = await InProgressAsync(seedService);
        var cable = await NewPartAsync("CAB-9", 4);
        await seedService.ConsumePartAsync(id, _partId, 3, _staffId, await VersionAsync(seedService, id));
        await seedService.ConsumePartAsync(id, cable, 2, _staffId, await VersionAsync(seedService, id));
        var before = await seedService.GetAsync(id);

        var fault = new FaultInjector();
        var faulty = new RepairService(new FaultingFactory(database, fault), TimeProvider.System);
        await Assert.ThrowsAnyAsync<Exception>(() => faulty.CancelAsync(
            id, "رفض", [new PartReturnInput(_partId, 2), new PartReturnInput(cable, 1)], _staffId, before.Version));

        Assert.True(fault.Fired);
        Assert.Contains(fault.Executed, sql => sql.StartsWith("UPDATE", StringComparison.Ordinal) && sql.Contains("spare_parts", StringComparison.Ordinal));
        Assert.Contains(fault.Executed, sql => sql.StartsWith("UPDATE", StringComparison.Ordinal) && sql.Contains("repair_parts", StringComparison.Ordinal));
        Assert.Contains(fault.Executed, sql => sql.Contains("INSERT INTO stock_movements", StringComparison.Ordinal));
        Assert.Contains(fault.Executed, sql => sql.Contains("INSERT INTO repair_status_history", StringComparison.Ordinal));
        var after = await seedService.GetAsync(id);
        Assert.Equal(RepairStatus.InProgress, after.Status);
        Assert.Equal(before.History.Count, after.History.Count);
        Assert.Equal(before.Version, after.Version);
        Assert.All(after.Parts, p => Assert.Equal(0, p.QuantityReturned));
        Assert.Equal((2, 2), await StockAsync(_partId));
        Assert.Equal((2, 2), await StockAsync(cable));
    }

    /// <summary>Records every write command, then fails the commit: all writes were sent, none may survive.</summary>
    private sealed class FaultInjector
    {
        public List<string> Executed { get; } = [];
        public bool Fired { get; private set; }
        public Recorder CommandRecorder => new(this);
        public CommitFault Commit => new(this);

        public sealed class Recorder(FaultInjector owner) : DbCommandInterceptor
        {
            public override InterceptionResult<DbDataReader> ReaderExecuting(
                DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                owner.Record(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
                DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
                CancellationToken cancellationToken = default)
            {
                owner.Record(command);
                return ValueTask.FromResult(result);
            }

            public override InterceptionResult<int> NonQueryExecuting(
                DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
            {
                owner.Record(command);
                return result;
            }

            public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
                DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
            {
                owner.Record(command);
                return ValueTask.FromResult(result);
            }
        }

        public sealed class CommitFault(FaultInjector owner) : DbTransactionInterceptor
        {
            public override ValueTask<InterceptionResult> TransactionCommittingAsync(
                DbTransaction transaction, TransactionEventData eventData, InterceptionResult result,
                CancellationToken cancellationToken = default)
            {
                owner.Fired = true;
                throw new InvalidOperationException("Injected fault before commit.");
            }

            public override InterceptionResult TransactionCommitting(
                DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
            {
                owner.Fired = true;
                throw new InvalidOperationException("Injected fault before commit.");
            }
        }

        private void Record(DbCommand command)
        {
            if (command.CommandText.StartsWith("INSERT", StringComparison.Ordinal) ||
                command.CommandText.StartsWith("UPDATE", StringComparison.Ordinal))
            {
                lock (Executed)
                {
                    Executed.Add(command.CommandText);
                }
            }
        }
    }

    private sealed class FaultingFactory(TestDatabase database, FaultInjector injector) : IDbContextFactory<RepairDbContext>
    {
        public RepairDbContext CreateDbContext() => new(
            new DbContextOptionsBuilder<RepairDbContext>().UseNpgsql(database.ConnectionString).AddInterceptors(injector.CommandRecorder, injector.Commit).Options);
    }
}
