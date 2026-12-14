using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class DashboardServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0, int s = 0) => new(y, m, d, h, min, s, DateTimeKind.Utc);

    private readonly TestClock _clock = new(Utc(2026, 11, 1));
    private int _staffId;
    private int _technicianId;
    private int _customerId;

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
        var technician = Technician.Create("خالد سالم", "0912345678", "لابتوب");
        context.Customers.Add(customer);
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        _customerId = customer.Id;
        _technicianId = technician.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private RepairService Repairs => new(fixture.RequireDatabase().CreateContextFactory(), _clock);
    private BillingService Billing => new(fixture.RequireDatabase().CreateContextFactory(), _clock);
    private DashboardService Dashboard => new(fixture.RequireDatabase().CreateContextFactory(), _clock);

    private static async Task<uint> VersionAsync(RepairService service, int id) => (await service.GetAsync(id)).Version;

    /// <summary>Receives a repair on a fresh device at <paramref name="receivedAt"/> and advances it through <paramref name="steps"/> (labor only, approved at <paramref name="approved"/>).</summary>
    private async Task<int> RepairAsync(DateTime receivedAt, RepairStatus upTo, decimal approved = 400m, decimal labor = 400m, DateTime? completedAt = null)
    {
        int deviceId;
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var device = Device.Create(_customerId, DeviceType.Laptop, "Dell", "XPS", $"SN-{Guid.NewGuid():N}", null);
            context.Devices.Add(device);
            await context.SaveChangesAsync();
            deviceId = device.Id;
        }

        var repairs = Repairs;
        _clock.Set(receivedAt);
        var id = await repairs.ReceiveAsync(deviceId, "لا يعمل", _staffId);
        if (upTo == RepairStatus.Received)
        {
            return id;
        }

        await repairs.AssignTechnicianAsync(id, _technicianId, await VersionAsync(repairs, id));
        await repairs.StartDiagnosisAsync(id, _staffId, await VersionAsync(repairs, id));
        if (upTo == RepairStatus.Diagnosing)
        {
            return id;
        }

        await repairs.RecordDiagnosisAsync(id, "اللوحة الأم", approved, await VersionAsync(repairs, id));
        await repairs.SendForApprovalAsync(id, _staffId, await VersionAsync(repairs, id));
        if (upTo == RepairStatus.AwaitingApproval)
        {
            return id;
        }

        await repairs.ApproveAsync(id, approved, null, _staffId, await VersionAsync(repairs, id));
        if (upTo == RepairStatus.InProgress)
        {
            return id;
        }

        await repairs.SetLaborCostAsync(id, labor, await VersionAsync(repairs, id));
        _clock.Set(completedAt ?? receivedAt);
        await repairs.CompleteAsync(id, _staffId, await VersionAsync(repairs, id));
        return id;
    }

    private async Task PayAsync(int repairId, decimal amount, DateTime at)
    {
        var billing = Billing;
        _clock.Set(at);
        var invoice = (await billing.GetByRepairAsync(repairId))!;
        await billing.RecordPaymentAsync(invoice.Id, amount, _staffId, invoice.Version);
    }

    /// <summary>
    /// Hand-computed scenario, "now" = 12 Dec 2026 12:00 UTC (December in Tripoli, which starts 30 Nov 22:00 UTC):
    /// A completed in November, invoiced 400, paid 100 at 21:59:59 (November) and 300 at 22:00:00 (December), then delivered;
    /// B completed on 5 Dec, not invoiced; C in progress; D received; E awaiting approval; F cancelled; a low-stock part and a healthy one.
    /// </summary>
    private async Task SeedScenarioAsync()
    {
        var a = await RepairAsync(Utc(2026, 11, 30, 20), RepairStatus.Completed, completedAt: Utc(2026, 11, 30, 21, 30));
        _clock.Set(Utc(2026, 11, 30, 21, 40));
        await Billing.CreateInvoiceAsync(a, 0m, await VersionAsync(Repairs, a));
        await PayAsync(a, 100m, Utc(2026, 11, 30, 21, 59, 59));
        await PayAsync(a, 300m, Utc(2026, 11, 30, 22, 0, 0));
        _clock.Set(Utc(2026, 12, 1, 8));
        await Billing.DeliverAsync(a, _staffId, await VersionAsync(Repairs, a));

        await RepairAsync(Utc(2026, 12, 2), RepairStatus.Completed, approved: 100m, labor: 50m, completedAt: Utc(2026, 12, 5));
        await RepairAsync(Utc(2026, 12, 3), RepairStatus.InProgress);
        await RepairAsync(Utc(2026, 12, 4), RepairStatus.Received);
        await RepairAsync(Utc(2026, 12, 4, 6), RepairStatus.AwaitingApproval);
        var f = await RepairAsync(Utc(2026, 12, 6), RepairStatus.Received);
        _clock.Set(Utc(2026, 12, 6, 1));
        await Repairs.CancelAsync(f, "العميل غير مهتم", _staffId, await VersionAsync(Repairs, f));

        _clock.Set(Utc(2026, 12, 7));
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        await inventory.CreateAsync(new SparePartInput("بطارية", "BAT-1", "طاقة", 10m, 15m, 5), 5, _staffId);   // 5 <= 5: low
        await inventory.CreateAsync(new SparePartInput("ذاكرة", "RAM-1", "ذاكرة", 10m, 15m, 5), 6, _staffId);   // 6 > 5: fine
        await inventory.CreateAsync(new SparePartInput("كابل", "CBL-1", "ملحقات", 1m, 2m, 0), 0, _staffId);     // 0 <= 0: low

        _clock.Set(Utc(2026, 12, 12, 12));
    }

    [PostgresFact]
    public async Task Snapshot_MatchesTheHandComputedScenario()
    {
        await SeedScenarioAsync();

        var snapshot = await Dashboard.GetAsync();

        Assert.Equal(4, snapshot.ActiveRepairs);            // B completed, C in progress, D received, E awaiting approval
        Assert.Equal(1, snapshot.CompletedThisMonth);       // B; A was completed in November and delivered in December
        Assert.Equal(300m, snapshot.CollectedRevenueThisMonth);
        Assert.Equal(2, snapshot.LowStockCount);
        Assert.Equal(
            [(RepairStatus.Received, 1), (RepairStatus.Diagnosing, 0), (RepairStatus.AwaitingApproval, 1), (RepairStatus.InProgress, 1),
             (RepairStatus.Completed, 1), (RepairStatus.Delivered, 1), (RepairStatus.Cancelled, 1)],
            snapshot.StatusDistribution.Select(s => (s.Status, s.Count)));
    }

    [PostgresFact]
    public async Task MonthlyTrend_HasTwelveLocalMonthsOldestFirst_AndSplitsPaymentsAtTheTripoliMidnight()
    {
        await SeedScenarioAsync();

        var trend = (await Dashboard.GetAsync()).MonthlyTrend;

        Assert.Equal(12, trend.Count);
        Assert.Equal((2026, 1), (trend[0].Year, trend[0].Month));
        Assert.Equal((2026, 12), (trend[^1].Year, trend[^1].Month));
        Assert.Equal(100m, trend.Single(m => m is { Year: 2026, Month: 11 }).Revenue); // paid 21:59:59 UTC = 23:59:59 in Tripoli
        Assert.Equal(300m, trend.Single(m => m is { Year: 2026, Month: 12 }).Revenue); // paid 22:00:00 UTC = 00:00:00 on 1 Dec
        Assert.Equal(400m, trend.Sum(m => m.Revenue));
    }

    [PostgresFact]
    public async Task Snapshot_OfAnEmptyDatabase_IsAllZero_WithEveryStatusAndMonthPresent()
    {
        _clock.Set(Utc(2026, 12, 12, 12));

        var snapshot = await Dashboard.GetAsync();

        Assert.Equal((0, 0, 0m, 0), (snapshot.ActiveRepairs, snapshot.CompletedThisMonth, snapshot.CollectedRevenueThisMonth, snapshot.LowStockCount));
        Assert.Equal(Enum.GetValues<RepairStatus>().Length, snapshot.StatusDistribution.Count);
        Assert.All(snapshot.StatusDistribution, s => Assert.Equal(0, s.Count));
        Assert.Equal(12, snapshot.MonthlyTrend.Count);
        Assert.All(snapshot.MonthlyTrend, m => Assert.Equal(0m, m.Revenue));
    }

    [PostgresFact]
    public async Task CompletedWithin_MatchesDashboardMonth_IncludingDeliveredRepairs()
    {
        var now = Utc(2026, 12, 12);
        var month = ReportingCalendar.MonthRange(now);
        await RepairAsync(month.StartUtc.AddSeconds(-1), RepairStatus.Completed);
        var delivered = await RepairAsync(Utc(2026, 11, 29), RepairStatus.Completed, completedAt: month.StartUtc);
        await Billing.CreateInvoiceAsync(delivered, 0m, await VersionAsync(Repairs, delivered));
        await PayAsync(delivered, 400m, Utc(2026, 12, 1));
        await Billing.DeliverAsync(delivered, _staffId, await VersionAsync(Repairs, delivered));
        var completed = await RepairAsync(Utc(2026, 12, 5), RepairStatus.Completed);
        await RepairAsync(month.EndUtc, RepairStatus.Completed);
        _clock.Set(now);

        var list = await Repairs.ListAsync(null, activeOnly: true, completedWithin: month);

        Assert.Equal([completed, delivered], list.Select(r => r.Id));
        Assert.Equal((await Dashboard.GetAsync()).CompletedThisMonth, list.Count);
    }

    [PostgresFact]
    public async Task CompletedThisMonth_UsesTheCompletionInstant_NotTheCurrentStatus_AndAHalfOpenMonth()
    {
        // Completed at 21:59:59 UTC on 30 Nov (still November) and exactly 22:00:00 UTC (December).
        await RepairAsync(Utc(2026, 11, 30, 20), RepairStatus.Completed, completedAt: Utc(2026, 11, 30, 21, 59, 59));
        await RepairAsync(Utc(2026, 11, 30, 20), RepairStatus.Completed, completedAt: Utc(2026, 11, 30, 22, 0, 0));
        _clock.Set(Utc(2026, 12, 12, 12));

        Assert.Equal(1, (await Dashboard.GetAsync()).CompletedThisMonth);
    }
}
