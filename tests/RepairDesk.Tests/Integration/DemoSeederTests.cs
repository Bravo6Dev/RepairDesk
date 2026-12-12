using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class DemoSeederTests(PostgresFixture fixture) : IAsyncLifetime
{
    private readonly TestClock _clock = new(new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc));

    public async Task InitializeAsync()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            return;
        }

        await fixture.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private DemoSeeder Seeder()
    {
        var factory = fixture.RequireDatabase().CreateContextFactory();
        return new DemoSeeder(
            factory, new CustomerService(factory, _clock), new DeviceService(factory), new TechnicianService(factory),
            new InventoryService(factory, _clock), new RepairService(factory, _clock), new BillingService(factory, _clock));
    }

    private async Task<int> StaffAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        return await TestData.SeedStaffAsync(context, "Admin");
    }

    [PostgresFact]
    public async Task Seed_RefusesWhenThereIsNoStaffAccount()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => Seeder().SeedAsync());

        Assert.Equal(BusinessRuleCode.NoStaffAccount, ex.Code);
        await using var context = fixture.RequireDatabase().CreateContext();
        Assert.False(await context.Customers.AnyAsync());
    }

    [PostgresFact]
    public async Task Seed_CreatesRepairsInEveryDemoState_ThroughTheRealRules()
    {
        await StaffAsync();

        var result = await Seeder().SeedAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        var byStatus = await context.RepairOrders.GroupBy(r => r.Status).ToDictionaryAsync(g => g.Key, g => g.Count());
        Assert.Equal(1, byStatus[RepairStatus.Received]);
        Assert.Equal(1, byStatus[RepairStatus.Diagnosing]);
        Assert.Equal(1, byStatus[RepairStatus.AwaitingApproval]);
        Assert.Equal(1, byStatus[RepairStatus.InProgress]);
        Assert.Equal(2, byStatus[RepairStatus.Completed]);
        Assert.Equal(1, byStatus[RepairStatus.Delivered]);
        Assert.Equal(1, byStatus[RepairStatus.Cancelled]);
        Assert.Equal(8, result.Repairs);
        Assert.Equal(8, result.Devices);
        Assert.Equal(await context.Customers.CountAsync(), result.Customers);
        Assert.Equal(await context.SpareParts.CountAsync(), result.Parts);
        Assert.Equal(await context.Devices.CountAsync(), result.Devices);
        Assert.Equal(await context.Technicians.CountAsync(), result.Technicians);
        Assert.Equal(await context.RepairOrders.CountAsync(), result.Repairs);
    }

    [PostgresFact]
    public async Task Seed_LeavesStockEqualToItsMovements_AndOneLowStockPart()
    {
        await StaffAsync();
        await Seeder().SeedAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        var parts = await context.SpareParts.AsNoTracking().ToListAsync();
        foreach (var part in parts)
        {
            var sum = await context.StockMovements.Where(m => m.SparePartId == part.Id).SumAsync(m => m.QuantityDelta);
            Assert.Equal(part.Quantity, sum);
        }

        Assert.Equal(1, parts.Count(p => p.Quantity <= p.MinStock));
    }

    [PostgresFact]
    public async Task Seed_LeavesOnePartiallyPaidInvoiceAndOneFullyPaidDeliveredOne()
    {
        await StaffAsync();
        await Seeder().SeedAsync();

        var factory = fixture.RequireDatabase().CreateContextFactory();
        var outstanding = (await new ReportQueries(factory).OutstandingInvoicesAsync(null, null)).Rows;
        var dashboard = await new DashboardService(factory, _clock).GetAsync();

        var row = Assert.Single(outstanding);
        Assert.True(row.PaidAmount > 0 && row.PaidAmount < row.Total);
        Assert.Equal(1, dashboard.StatusDistribution.Single(s => s.Status == RepairStatus.Delivered).Count);
        await using var context = fixture.RequireDatabase().CreateContext();
        Assert.Equal(await context.Payments.SumAsync(p => p.Amount), dashboard.CollectedRevenueThisMonth);
    }

    [PostgresFact]
    public async Task Seed_RefusesToRunTwice_AndAddsNothing()
    {
        await StaffAsync();
        await Seeder().SeedAsync();
        await using var before = fixture.RequireDatabase().CreateContext();
        var customers = await before.Customers.CountAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => Seeder().SeedAsync());

        Assert.Equal(BusinessRuleCode.DemoDataAlreadyExists, ex.Code);
        await using var after = fixture.RequireDatabase().CreateContext();
        Assert.Equal(customers, await after.Customers.CountAsync());
    }

    [PostgresFact]
    public async Task Seed_CreatesNoStaffAccount()
    {
        await StaffAsync();
        await Seeder().SeedAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        Assert.Equal(1, await context.StaffAccounts.CountAsync());
    }
}
