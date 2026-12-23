using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class ReportQueriesTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0) => new(y, m, d, h, min, 0, DateTimeKind.Utc);
    private static readonly DateOnly Dec1 = new(2026, 12, 1);
    private static readonly DateOnly Dec31 = new(2026, 12, 31);

    private readonly TestClock _clock = new(Utc(2026, 11, 1));
    private int _staffId;
    private int _t1;
    private int _t2;
    private int _customer1;
    private int _customer2;
    private int _ssd;
    private int _ram;
    private int _r1;
    private int _r2;
    private int _r3;

    public async Task InitializeAsync()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            return;
        }

        await fixture.ResetAsync();
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            _staffId = await TestData.SeedStaffAsync(context, "Admin");
            var c1 = Customer.Create("أحمد علي", "0911111111", null, "طرابلس", null, DateTime.UtcNow);
            var c2 = Customer.Create("سارة محمد", "0922222222", null, null, null, DateTime.UtcNow);
            var t1 = Technician.Create("خالد سالم", "0912345678", "لابتوب");
            var t2 = Technician.Create("ياسر عمر", "0933333333", "طابعات");
            context.AddRange(c1, c2, t1, t2);
            await context.SaveChangesAsync();
            (_customer1, _customer2, _t1, _t2) = (c1.Id, c2.Id, t1.Id, t2.Id);
        }

        await SeedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private RepairService Repairs => new(fixture.RequireDatabase().CreateContextFactory(), _clock);
    private BillingService Billing => new(fixture.RequireDatabase().CreateContextFactory(), _clock);
    private ReportQueries Reports => new(fixture.RequireDatabase().CreateContextFactory());

    private static async Task<uint> VersionAsync(RepairService service, int id) => (await service.GetAsync(id)).Version;

    private async Task<int> NewDeviceAsync(int customerId, DeviceType type)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var device = Device.Create(customerId, type, "Dell", "XPS", $"SN-{Guid.NewGuid():N}", null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return device.Id;
    }

    /// <summary>Receives a repair and moves it to InProgress (approved at <paramref name="approved"/>), stamping every step at <paramref name="receivedAt"/>.</summary>
    private async Task<int> InProgressAsync(int customerId, DeviceType type, int technicianId, DateTime receivedAt, decimal approved)
    {
        var repairs = Repairs;
        _clock.Set(receivedAt);
        var id = await repairs.ReceiveAsync(await NewDeviceAsync(customerId, type), "لا يعمل", _staffId);
        await repairs.AssignTechnicianAsync(id, technicianId, await VersionAsync(repairs, id));
        await repairs.StartDiagnosisAsync(id, _staffId, await VersionAsync(repairs, id));
        await repairs.RecordDiagnosisAsync(id, "عطل", approved, await VersionAsync(repairs, id));
        await repairs.SendForApprovalAsync(id, _staffId, await VersionAsync(repairs, id));
        await repairs.ApproveAsync(id, null, _staffId, await VersionAsync(repairs, id));
        return id;
    }

    private async Task CompleteAsync(int repairId, decimal labor, DateTime at)
    {
        var repairs = Repairs;
        _clock.Set(at);
        await repairs.SetLaborCostAsync(repairId, labor, await VersionAsync(repairs, repairId));
        await repairs.CompleteAsync(repairId, _staffId, await VersionAsync(repairs, repairId));
    }

    private async Task PayAsync(int repairId, decimal amount, DateTime at)
    {
        _clock.Set(at);
        var invoice = (await Billing.GetByRepairAsync(repairId))!;
        await Billing.RecordPaymentAsync(invoice.Id, amount, _staffId, invoice.Version);
    }

    /// <summary>
    /// Hand-computed data (Tripoli = UTC+2). R1: customer 1 laptop, technician 1, received 1 Dec 08:00, 2 SSD at 150, labor 100,
    /// completed 3 Dec 08:00 (48 h), invoiced with discount 40 (total 360), paid 100 on 3 Dec 09:00 and 60 on 3 Dec 22:30 UTC
    /// (= 4 Dec local). R2: customer 1 printer, technician 1, received 2 Dec 08:00, labor 200, completed 2 Dec 20:00 (12 h),
    /// invoiced 200, paid in full 10 Dec and delivered. R3: customer 1, technician 1, received 8 Dec, in progress, 4 RAM consumed
    /// and 1 returned. R4: customer 2, technician 2, received 10 Nov, cancelled. Low stock: a battery at its threshold and an empty cable.
    /// </summary>
    private async Task SeedAsync()
    {
        _clock.Set(Utc(2026, 11, 1));
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        _ssd = await inventory.CreateAsync(new SparePartInput("قرص SSD", "SSD-1", "تخزين", 100m, 150m, 1), 500, _staffId);
        _ram = await inventory.CreateAsync(new SparePartInput("ذاكرة RAM", "RAM-1", "ذاكرة", 50m, 80m, 1), 500, _staffId);
        await inventory.CreateAsync(new SparePartInput("بطارية", "BAT-1", "طاقة", 10m, 15m, 5), 5, _staffId);
        await inventory.CreateAsync(new SparePartInput("كابل", "CBL-1", "ملحقات", 1m, 2m, 0), 0, _staffId);

        var repairs = Repairs;
        var r4 = await InProgressAsync(_customer2, DeviceType.Desktop, _t2, Utc(2026, 11, 10, 8), 100m);
        _clock.Set(Utc(2026, 11, 10, 9));
        await repairs.CancelAsync(r4, "العميل غير مهتم", _staffId, await VersionAsync(repairs, r4));

        _r1 = await InProgressAsync(_customer1, DeviceType.Laptop, _t1, Utc(2026, 12, 1, 8), 450m);
        _clock.Set(Utc(2026, 12, 2, 8));
        await repairs.ConsumePartAsync(_r1, _ssd, 2, _staffId, await VersionAsync(repairs, _r1));
        await CompleteAsync(_r1, 100m, Utc(2026, 12, 3, 8));
        _clock.Set(Utc(2026, 12, 3, 8, 30));
        await Billing.CreateInvoiceAsync(_r1, 40m, await VersionAsync(repairs, _r1));
        await PayAsync(_r1, 100m, Utc(2026, 12, 3, 9));
        await PayAsync(_r1, 60m, Utc(2026, 12, 3, 22, 30));

        _r2 = await InProgressAsync(_customer1, DeviceType.Printer, _t1, Utc(2026, 12, 2, 8), 200m);
        await CompleteAsync(_r2, 200m, Utc(2026, 12, 2, 20));
        _clock.Set(Utc(2026, 12, 2, 21));
        await Billing.CreateInvoiceAsync(_r2, 0m, await VersionAsync(repairs, _r2));
        await PayAsync(_r2, 200m, Utc(2026, 12, 10, 8));
        _clock.Set(Utc(2026, 12, 10, 9));
        await Billing.DeliverAsync(_r2, _staffId, await VersionAsync(repairs, _r2));

        _r3 = await InProgressAsync(_customer1, DeviceType.Laptop, _t1, Utc(2026, 12, 8, 8), 400m);
        _clock.Set(Utc(2026, 12, 8, 9));
        await repairs.ConsumePartAsync(_r3, _ram, 4, _staffId, await VersionAsync(repairs, _r3));
        _clock.Set(Utc(2026, 12, 8, 10));
        await repairs.ReturnPartAsync(_r3, _ram, 1, _staffId, await VersionAsync(repairs, _r3));
    }

    [PostgresFact]
    public async Task CustomerActivitySearch_FoldsAlefAndDistinguishesIdenticalNamesByPhoneAndInvoiceCount()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var namesake = Customer.Create("أحمد علي", "0931111111", null, null, null, DateTime.UtcNow);
        context.Customers.Add(namesake);
        await context.SaveChangesAsync();

        foreach (var term in new[] { "احمد", "أحمد", "إحمد", "آحمد" })
        {
            var matches = await Reports.SearchCustomerActivityAsync($" {term} ");
            Assert.Equal(
                [(_customer1, "أحمد علي", "0911111111", 2), (namesake.Id, "أحمد علي", "0931111111", 0)],
                matches.Select(m => (m.CustomerId, m.CustomerName, m.Phone, m.InvoiceCount)));
            Assert.Equal("طرابلس", matches[0].Address);
            Assert.Null(matches[1].Address);
        }

        Assert.Empty(await Reports.SearchCustomerActivityAsync("0911111111"));
        Assert.Empty(await Reports.SearchCustomerActivityAsync("%"));
    }

    [PostgresFact]
    public async Task CustomerActivity_ShowsOnlyTheSelectedCustomersInvoicesWithSavedAmountsNewestFirst()
    {
        int namesakeId;
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var namesake = Customer.Create("أحمد علي", "0931111111", null, null, null, DateTime.UtcNow);
            context.Customers.Add(namesake);
            await context.SaveChangesAsync();
            namesakeId = namesake.Id;
        }

        var otherRepair = await InProgressAsync(namesakeId, DeviceType.Laptop, _t2, Utc(2026, 12, 11), 90m);
        await CompleteAsync(otherRepair, 90m, Utc(2026, 12, 12));
        await Billing.CreateInvoiceAsync(otherRepair, 0m, await VersionAsync(Repairs, otherRepair));
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        var part = await inventory.GetAsync(_ssd);
        await inventory.UpdateDetailsAsync(_ssd, new SparePartInput("قرص جديد", "SSD-1", "تخزين", 100m, 250m, 1), part.Version);

        var report = await Reports.CustomerActivityAsync(_customer1);

        Assert.Equal((2, 360m, 200m), (report.InvoiceCount, report.PaidAmount, report.Outstanding));
        Assert.Collection(report.Invoices,
            partial =>
            {
                Assert.Equal((_r1, Utc(2026, 12, 3, 8, 30), "أحمد علي", "Dell XPS", "خالد سالم"),
                    (partial.RepairId, partial.IssuedAtUtc, partial.CustomerName, partial.DeviceName, partial.TechnicianName));
                Assert.Equal((300m, 100m, 40m, 360m, 160m, 200m, InvoicePaymentStatus.PartiallyPaid),
                    (partial.PartsTotal, partial.LaborAmount, partial.Discount, partial.Total, partial.PaidAmount, partial.Outstanding, partial.PaymentStatus));
                var line = Assert.Single(partial.Lines);
                Assert.Equal(("قرص SSD", 2, 150m, 300m), (line.PartName, line.Quantity, line.UnitPrice, line.LineTotal));
            },
            full =>
            {
                Assert.Equal((_r2, 200m, 200m, 0m, InvoicePaymentStatus.Paid),
                    (full.RepairId, full.Total, full.PaidAmount, full.Outstanding, full.PaymentStatus));
                Assert.Empty(full.Lines);
            });

        var other = await Reports.CustomerActivityAsync(namesakeId);
        Assert.Equal(otherRepair, Assert.Single(other.Invoices).RepairId);
        Assert.Equal((1, 0m, 90m), (other.InvoiceCount, other.PaidAmount, other.Outstanding));
        Assert.Equal(InvoicePaymentStatus.Unpaid, other.Invoices[0].PaymentStatus);

        var empty = await Reports.CustomerActivityAsync(_customer2);
        Assert.Empty(empty.Invoices);
        Assert.Equal((0, 0m, 0m), (empty.InvoiceCount, empty.PaidAmount, empty.Outstanding));
    }

    [PostgresFact]
    public async Task RepairInvoice_ShowsTechnicianAndKeepsSavedAmountsAfterCatalogPriceChange()
    {
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        var part = await inventory.GetAsync(_ssd);
        await inventory.UpdateDetailsAsync(_ssd, new SparePartInput("قرص SSD جديد", "SSD-1", "تخزين", 120m, 250m, 1), part.Version);

        var report = await Reports.RepairInvoiceAsync(_r1);

        Assert.NotNull(report);
        Assert.Matches(@"^INV-\d{6}$", report.InvoiceNumber);
        Assert.Matches(@"^R-\d{6}$", report.RepairNumber);
        Assert.Equal(("أحمد علي", "0911111111", "Dell XPS", "خالد سالم"),
            (report.CustomerName, report.CustomerPhone, report.DeviceName, report.TechnicianName));
        Assert.Equal((100m, 300m, 400m, 40m, 360m, 160m, 200m), (report.LaborAmount, report.PartsTotal, report.Subtotal, report.Discount, report.Total, report.PaidAmount, report.Outstanding));
        Assert.Equal(InvoicePaymentStatus.PartiallyPaid, report.PaymentStatus);
        var line = Assert.Single(report.Lines);
        Assert.Equal(("قرص SSD", 2, 150m, 300m), (line.PartName, line.Quantity, line.UnitPrice, line.LineTotal));
        Assert.Equal([100m, 60m], report.Payments.Select(p => p.Amount));
    }

    [PostgresFact]
    public async Task RepairInvoice_IsNullForARepairWithoutAnInvoice()
    {
        Assert.Null(await Reports.RepairInvoiceAsync(_r3));
        Assert.Null(await Reports.RepairInvoiceAsync(99999));
    }

    [PostgresFact]
    public async Task RevenueByPeriod_GroupsPaymentsByTripoliDay_AndSumsTheTotal()
    {
        var report = await Reports.RevenueByPeriodAsync(Dec1, Dec31, RevenueGrouping.Day);

        Assert.Equal(
            [(new DateOnly(2026, 12, 3), 1, 100m), (new DateOnly(2026, 12, 4), 1, 60m), (new DateOnly(2026, 12, 10), 1, 200m)], // 22:30 UTC on 3 Dec is 4 Dec locally
            report.Rows.Select(r => (r.PeriodStart, r.PaymentCount, r.Total)));
        Assert.Equal((3, 360m), (report.PaymentCount, report.Total));
    }

    [PostgresFact]
    public async Task RevenueByPeriod_GroupsByMonth_AndFiltersWithHalfOpenLocalDays()
    {
        var monthly = await Reports.RevenueByPeriodAsync(Dec1, Dec31, RevenueGrouping.Month);
        Assert.Equal([(new DateOnly(2026, 12, 1), 3, 360m)], monthly.Rows.Select(r => (r.PeriodStart, r.PaymentCount, r.Total)));

        var oneDay = await Reports.RevenueByPeriodAsync(new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3), RevenueGrouping.Day);
        Assert.Equal(100m, oneDay.Total); // the 22:30 UTC payment belongs to 4 Dec

        var empty = await Reports.RevenueByPeriodAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), RevenueGrouping.Day);
        Assert.Empty(empty.Rows);
        Assert.Equal(0m, empty.Total);
    }

    [PostgresFact]
    public async Task RevenueByPeriod_RejectsAnEndBeforeTheStart()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => Reports.RevenueByPeriodAsync(Dec31, Dec1, RevenueGrouping.Day));
    }

    [PostgresFact]
    public async Task TechnicianPerformance_CountsActiveCompletedAndDelivered_ByTheirOwnDates()
    {
        var cancelled = await InProgressAsync(_customer2, DeviceType.Desktop, _t2, Utc(2026, 12, 5), 100m);
        await Repairs.CancelAsync(cancelled, "العميل غير مهتم", _staffId, await VersionAsync(Repairs, cancelled));
        var rows = await Reports.TechnicianPerformanceAsync(Dec1, Dec31);

        var one = rows.Single(r => r.TechnicianId == _t1);
        Assert.Equal((1, 2, 1), (one.Active, one.Completed, one.Delivered));
        var two = rows.Single(r => r.TechnicianId == _t2);
        Assert.Equal((0, 0, 0), (two.Active, two.Completed, two.Delivered));

        var deliveryDay = Dec1.AddDays(9);
        var delivered = (await Reports.TechnicianPerformanceAsync(deliveryDay, deliveryDay)).Single(r => r.TechnicianId == _t1);
        Assert.Equal((0, 0, 1), (delivered.Active, delivered.Completed, delivered.Delivered));

        var completionDay = Dec1.AddDays(2);
        var completed = (await Reports.TechnicianPerformanceAsync(completionDay, completionDay)).Single(r => r.TechnicianId == _t1);
        Assert.Equal((0, 1, 0), (completed.Active, completed.Completed, completed.Delivered));
    }

    [PostgresFact]
    public async Task TechnicianPerformance_WithoutDates_CoversAllHistory()
    {
        var rows = await Reports.TechnicianPerformanceAsync(null, null);

        Assert.Collection(rows,
            one => Assert.Equal((_t1, 1, 2, 1), (one.TechnicianId, one.Active, one.Completed, one.Delivered)),
            two => Assert.Equal((_t2, 0, 0, 0), (two.TechnicianId, two.Active, two.Completed, two.Delivered)));
    }

    [PostgresFact]
    public async Task RepairsByStatus_CountsEveryStatus_AndFiltersByReceivedDate()
    {
        var all = await Reports.RepairsByStatusAsync(null, null);
        Assert.Equal(
            [(RepairStatus.Received, 0), (RepairStatus.Diagnosing, 0), (RepairStatus.AwaitingApproval, 0), (RepairStatus.InProgress, 1),
             (RepairStatus.Completed, 1), (RepairStatus.Delivered, 1), (RepairStatus.Cancelled, 1)],
            all.Select(r => (r.Status, r.Count)));

        var december = await Reports.RepairsByStatusAsync(Dec1, Dec31);
        Assert.Equal(0, december.Single(r => r.Status == RepairStatus.Cancelled).Count);
        Assert.Equal(3, december.Sum(r => r.Count));
    }

    [PostgresFact]
    public async Task MostUsedParts_ReportsNetQuantitiesSortedDescending()
    {
        var rows = await Reports.MostUsedPartsAsync(null, null);

        Assert.Equal([("RAM-1", 3), ("SSD-1", 2)], rows.Select(r => (r.Sku, r.NetQuantity))); // 4 consumed, 1 returned
    }

    [PostgresFact]
    public async Task MostUsedParts_IncludesEveryPartBeyondTheFirstTwenty()
    {
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        var repair = await InProgressAsync(_customer2, DeviceType.Laptop, _t2, Utc(2026, 12, 15), 500m);
        var repairs = Repairs;
        for (var i = 0; i < 21; i++)
        {
            var part = await inventory.CreateAsync(new($"Part {i}", $"TEST-{i}", "Test", 1m, 2m, 0), 1, _staffId);
            await repairs.ConsumePartAsync(repair, part, 1, _staffId, await VersionAsync(repairs, repair));
        }

        var rows = await Reports.MostUsedPartsAsync(new DateOnly(2026, 12, 15), Dec31);

        Assert.Equal(21, rows.Count);
        Assert.Equal(21, rows.Sum(row => row.NetQuantity));
        Assert.Equal(42m, rows.Sum(row => row.NetValue));
    }

    [PostgresFact]
    public async Task MostUsedParts_ValuesEachConsumptionAndReturnAtItsSavedSellingPrice()
    {
        var inventory = new InventoryService(fixture.RequireDatabase().CreateContextFactory(), _clock);
        var ram = await inventory.GetAsync(_ram);
        await inventory.UpdateDetailsAsync(_ram, new(ram.Name, ram.Sku, ram.Category, ram.PurchasePrice, 120m, ram.MinStock), ram.Version);

        var newRepair = await InProgressAsync(_customer2, DeviceType.Laptop, _t2, Utc(2026, 12, 12), 500m);
        var repairs = Repairs;
        await repairs.ConsumePartAsync(newRepair, _ram, 2, _staffId, await VersionAsync(repairs, newRepair));
        ram = await inventory.GetAsync(_ram);
        await inventory.UpdateDetailsAsync(_ram, new(ram.Name, ram.Sku, ram.Category, ram.PurchasePrice, 200m, ram.MinStock), ram.Version);

        var rows = await Reports.MostUsedPartsAsync(Dec1, Dec31);

        Assert.Equal([("RAM-1", 5, 480m), ("SSD-1", 2, 300m)], rows.Select(r => (r.Sku, r.NetQuantity, r.NetValue)));
    }

    [PostgresFact]
    public async Task MostUsedParts_FiltersByMovementDate()
    {
        var fromDec5 = await Reports.MostUsedPartsAsync(new DateOnly(2026, 12, 5), Dec31);
        Assert.Equal([("RAM-1", 3)], fromDec5.Select(r => (r.Sku, r.NetQuantity)));
    }

    [PostgresFact]
    public async Task LowStock_ListsPartsAtOrBelowTheirThreshold_EmptiestFirst()
    {
        var rows = await Reports.LowStockAsync();

        Assert.Equal([("CBL-1", 0, 0), ("BAT-1", 5, 5)], rows.Select(r => (r.Sku, r.Quantity, r.MinStock)));
    }

    [PostgresFact]
    public async Task CustomerRepairHistory_ListsDevicesAndRepairsNewestFirst_WithInvoiceFigures()
    {
        var history = await Reports.CustomerRepairHistoryAsync(_customer1);

        Assert.Equal("أحمد علي", history.CustomerName);
        Assert.Equal([_r3, _r2, _r1], history.Repairs.Select(r => r.RepairId));
        var r1 = history.Repairs.Single(r => r.RepairId == _r1);
        Assert.Equal((RepairStatus.Completed, "Dell XPS", 360m), (r1.Status, r1.DeviceName, r1.InvoiceTotal));
        Assert.NotNull(r1.CompletedAtUtc);
        Assert.Null(history.Repairs.Single(r => r.RepairId == _r3).InvoiceTotal);
        Assert.NotNull(history.Repairs.Single(r => r.RepairId == _r2).DeliveredAtUtc);
    }

    [PostgresFact]
    public async Task CustomerRepairHistory_IncludesCancelledRepairs_AndRefusesAnUnknownCustomer()
    {
        var other = await Reports.CustomerRepairHistoryAsync(_customer2);
        Assert.Equal(RepairStatus.Cancelled, Assert.Single(other.Repairs).Status);

        var unknown = await Assert.ThrowsAsync<BusinessRuleException>(() => Reports.CustomerRepairHistoryAsync(99999));
        Assert.Equal(BusinessRuleCode.NotFound, unknown.Code);
    }

    [PostgresFact]
    public async Task OutstandingInvoices_ListsUnsettledInvoicesWithTheirRemainingBalance()
    {
        var report = await Reports.OutstandingInvoicesAsync(null, null);

        var row = Assert.Single(report.Rows); // R2 is fully paid
        Assert.Equal((_r1, "أحمد علي", 360m, 160m, 200m), (row.RepairId, row.CustomerName, row.Total, row.PaidAmount, row.Remaining));
        Assert.Equal(200m, report.TotalRemaining);
    }

    [PostgresFact]
    public async Task OutstandingInvoices_FiltersByIssueDate()
    {
        var none = await Reports.OutstandingInvoicesAsync(new DateOnly(2026, 12, 5), Dec31);
        Assert.Empty(none.Rows);
        Assert.Equal(0m, none.TotalRemaining);
    }
}
