using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Controls;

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
    private async Task<int> RepairAsync(DateTime receivedAt, RepairStatus upTo, decimal approved = 400m, decimal labor = 400m)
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

        await repairs.ApproveAsync(id, null, _staffId, await VersionAsync(repairs, id));
        if (upTo == RepairStatus.InProgress)
        {
            return id;
        }

        await repairs.SetLaborCostAsync(id, labor, await VersionAsync(repairs, id));
        await repairs.CompleteAsync(id, _staffId, await VersionAsync(repairs, id));
        return id;
    }

    [PostgresFact]
    public async Task WorkloadCounts_MatchTheRepairOrderFilters()
    {
        await DeliverAtAsync(Utc(2026, 12, 1));
        await RepairAsync(Utc(2026, 12, 2), RepairStatus.Completed);
        await RepairAsync(Utc(2026, 12, 2), RepairStatus.Completed);
        await RepairAsync(Utc(2026, 12, 2), RepairStatus.Completed);
        await RepairAsync(Utc(2026, 12, 3), RepairStatus.InProgress);
        await RepairAsync(Utc(2026, 12, 3), RepairStatus.InProgress);
        await RepairAsync(Utc(2026, 12, 4), RepairStatus.Received);
        await RepairAsync(Utc(2026, 12, 5), RepairStatus.AwaitingApproval);
        var cancelled = await RepairAsync(Utc(2026, 12, 6), RepairStatus.Received);
        await Repairs.CancelAsync(cancelled, "العميل غير مهتم", _staffId, await VersionAsync(Repairs, cancelled));

        var snapshot = await Dashboard.GetAsync();
        var all = await Repairs.ListAsync(null, activeOnly: false);
        Assert.Equal((7, 1, 2, 3), (snapshot.ActiveRepairs, snapshot.AwaitingApproval, snapshot.InProgress, snapshot.ReadyForDelivery));
        Assert.Equal(RepairListFilter.Active.Rows(all).Count, snapshot.ActiveRepairs);
        Assert.Equal(RepairListFilter.AwaitingApproval.Rows(all).Count, snapshot.AwaitingApproval);
        Assert.Equal(RepairListFilter.InProgress.Rows(all).Count, snapshot.InProgress);
        Assert.Equal(RepairListFilter.Completed.Rows(all).Count, snapshot.ReadyForDelivery);
    }

    [PostgresFact]
    public async Task LatestOrders_ReturnsFiveNewestAcrossAllStatuses_WithStableTies()
    {
        await RepairAsync(Utc(2026, 12, 1), RepairStatus.Received);
        var second = await RepairAsync(Utc(2026, 12, 2), RepairStatus.Received);
        var third = await RepairAsync(Utc(2026, 12, 3), RepairStatus.Received);
        var fourth = await RepairAsync(Utc(2026, 12, 4), RepairStatus.Received);
        var fifth = await RepairAsync(Utc(2026, 12, 5), RepairStatus.Received);
        var cancelled = await RepairAsync(Utc(2026, 12, 5), RepairStatus.Received);
        await Repairs.CancelAsync(cancelled, "العميل غير مهتم", _staffId, await VersionAsync(Repairs, cancelled));

        var latest = (await Dashboard.GetAsync()).LatestOrders;

        Assert.Equal([cancelled, fifth, fourth, third, second], latest.Select(order => order.Id));
        Assert.Equal(RepairStatus.Cancelled, latest[0].Status);
        Assert.Equal("أحمد علي", latest[0].CustomerName);
    }

    [PostgresFact]
    public async Task EmptyDashboard_ShowsZeroForEveryPeriodAndNoOrders()
    {
        var snapshot = await Dashboard.GetAsync();

        Assert.Equal((0, 0, 0, 0), (snapshot.ActiveRepairs, snapshot.AwaitingApproval, snapshot.InProgress, snapshot.ReadyForDelivery));
        Assert.Equal(7, snapshot.DeliveredWeek.Count);
        Assert.Equal(12, snapshot.DeliveredYear.Count);
        Assert.All(snapshot.DeliveredWeek.Concat(snapshot.DeliveredYear), bucket => Assert.Equal(0, bucket.Count));
        Assert.Empty(snapshot.LatestOrders);
    }

    [PostgresFact]
    public async Task CompletedWithin_UsesTheCompletionInstant_AndIncludesDeliveredRepairs()
    {
        var month = ReportingCalendar.MonthRange(Utc(2026, 12, 12));
        await RepairAsync(month.StartUtc.AddSeconds(-1), RepairStatus.Completed);
        await DeliverAtAsync(month.StartUtc.AddDays(1)); // Completed exactly at month start.
        var completed = await RepairAsync(Utc(2026, 12, 5), RepairStatus.Completed);
        await RepairAsync(month.EndUtc, RepairStatus.Completed);

        var list = await Repairs.ListAsync(null, activeOnly: true, completedWithin: month);

        Assert.Collection(list,
            order => Assert.Equal(completed, order.Id),
            order => Assert.Equal(RepairStatus.Delivered, order.Status));
    }

    [PostgresFact]
    public async Task DeliveredWeek_StartsAtTripoliMidnight_AndIncludesDaysWithZeroDeliveries()
    {
        await DeliverAtAsync(Utc(2026, 12, 5, 21, 59, 59));
        await DeliverAtAsync(Utc(2026, 12, 5, 22));
        await DeliverAtAsync(Utc(2026, 12, 8, 22));
        await DeliverAtAsync(Utc(2026, 12, 12, 21, 59, 59));
        await DeliverAtAsync(Utc(2026, 12, 12, 22));
        await RepairAsync(Utc(2026, 12, 8), RepairStatus.Completed);
        _clock.Set(Utc(2026, 12, 11, 22)); // Midnight at the start of 12 December in Tripoli.

        var week = (await Dashboard.GetAsync()).DeliveredWeek;

        Assert.Equal(Enumerable.Range(6, 7).Select(day => new DateOnly(2026, 12, day)), week.Select(bucket => bucket.Start));
        Assert.Equal([1, 0, 0, 1, 0, 0, 1], week.Select(bucket => bucket.Count));
    }


    [PostgresFact]
    public async Task DeliveredYear_UsesTripoliYearAndMonthBoundaries_AndIncludesFutureMonths()
    {
        await DeliverAtAsync(Utc(2025, 12, 31, 21, 59, 59));
        await DeliverAtAsync(Utc(2025, 12, 31, 22));
        await DeliverAtAsync(Utc(2026, 1, 31, 21, 59, 59));
        await DeliverAtAsync(Utc(2026, 1, 31, 22));
        await DeliverAtAsync(Utc(2026, 3, 31, 22));
        _clock.Set(Utc(2026, 3, 22));

        var year = (await Dashboard.GetAsync()).DeliveredYear;

        Assert.Equal(Enumerable.Range(1, 12).Select(month => new DateOnly(2026, month, 1)), year.Select(bucket => bucket.Start));
        Assert.Equal([2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], year.Select(bucket => bucket.Count));
    }

    private async Task DeliverAtAsync(DateTime deliveredAt)
    {
        var id = await RepairAsync(deliveredAt.AddDays(-1), RepairStatus.Completed, approved: 0m, labor: 0m);
        await Billing.CreateInvoiceAsync(id, 0m, await VersionAsync(Repairs, id));
        _clock.Set(deliveredAt);
        await Billing.DeliverAsync(id, _staffId, await VersionAsync(Repairs, id));
    }

}
