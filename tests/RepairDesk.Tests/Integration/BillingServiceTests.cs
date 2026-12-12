using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class BillingServiceTests(PostgresFixture fixture) : IAsyncLifetime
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
        var part = SparePart.Create("قرص SSD", "SSD-1", "تخزين", 100m, 150m, 1, 500, _staffId, DateTime.UtcNow);
        context.SpareParts.Add(part);
        await context.SaveChangesAsync();
        _customerId = customer.Id;
        _technicianId = technician.Id;
        _partId = part.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private RepairService CreateRepairs() => new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private BillingService CreateBilling() => new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private static async Task<uint> VersionAsync(RepairService service, int id) => (await service.GetAsync(id)).Version;

    private static async Task AssertRuleAsync(BusinessRuleCode code, Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(action);
        Assert.Equal(code, ex.Code);
    }

    /// <summary>
    /// A Completed repair on a fresh device: approved at <paramref name="approved"/>, <paramref name="partQuantity"/> parts at 150
    /// and <paramref name="labor"/> labor (default 100 + 2 x 150 = 400 against an approval of 450).
    /// </summary>
    private async Task<int> CompletedAsync(RepairService repairs, decimal approved = 450m, decimal labor = 100m, int partQuantity = 2)
    {
        int deviceId;
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var device = Device.Create(_customerId, DeviceType.Laptop, "Dell", "XPS", $"SN-{Guid.NewGuid():N}", null);
            context.Devices.Add(device);
            await context.SaveChangesAsync();
            deviceId = device.Id;
        }

        var id = await repairs.ReceiveAsync(deviceId, "لا يعمل", _staffId);
        await repairs.AssignTechnicianAsync(id, _technicianId, await VersionAsync(repairs, id));
        await repairs.StartDiagnosisAsync(id, _staffId, await VersionAsync(repairs, id));
        await repairs.RecordDiagnosisAsync(id, "اللوحة الأم", approved, await VersionAsync(repairs, id));
        await repairs.SendForApprovalAsync(id, _staffId, await VersionAsync(repairs, id));
        await repairs.ApproveAsync(id, approved, null, _staffId, await VersionAsync(repairs, id));
        if (partQuantity > 0)
        {
            await repairs.ConsumePartAsync(id, _partId, partQuantity, _staffId, await VersionAsync(repairs, id));
        }

        await repairs.SetLaborCostAsync(id, labor, await VersionAsync(repairs, id));
        await repairs.CompleteAsync(id, _staffId, await VersionAsync(repairs, id));
        return id;
    }

    private async Task<(int RepairId, int InvoiceId)> InvoicedAsync(RepairService repairs, BillingService billing, decimal discount = 0m)
    {
        var id = await CompletedAsync(repairs);
        await billing.CreateInvoiceAsync(id, discount, await VersionAsync(repairs, id));
        return (id, (await billing.GetByRepairAsync(id))!.Id);
    }

    private static async Task<uint> InvoiceVersionAsync(BillingService billing, int repairId) => (await billing.GetByRepairAsync(repairId))!.Version;

    [PostgresFact]
    public async Task Preview_ShowsLaborPartLinesSubtotalAndTheLatestApproval_WithoutCreatingAnything()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs, approved: 350m);

        var preview = await billing.PreviewAsync(id);

        Assert.Equal((100m, 300m, 400m, 350m), (preview.LaborAmount, preview.PartsTotal, preview.Subtotal, preview.LatestApprovedAmount));
        Assert.Equal(50m, preview.MinimumDiscount); // cost after discount must be covered by the approval
        var line = Assert.Single(preview.Lines);
        Assert.Equal(("SSD-1", 2, 150m, 300m), (line.Sku, line.Quantity, line.UnitPrice, line.LineTotal));
        Assert.False(preview.HasInvoice);
        Assert.Null(await billing.GetByRepairAsync(id));
        Assert.Null((await repairs.GetAsync(id)).InvoicedAtUtc);
    }

    [PostgresFact]
    public async Task CreateInvoice_SnapshotsTheRepair_MarksItInvoiced_AndLaterPriceChangesDoNotAlterIt()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs);

        await billing.CreateInvoiceAsync(id, 40m, await VersionAsync(repairs, id));
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var part = await context.SpareParts.SingleAsync(p => p.Id == _partId);
            part.UpdateDetails("اسم جديد", part.Sku, part.Category, 120m, 999m, 1, DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        var invoice = (await billing.GetByRepairAsync(id))!;
        Assert.Matches(@"^INV-\d{6}$", invoice.InvoiceNumber);
        Assert.Equal((100m, 400m, 40m, 360m, 0m, 360m), (invoice.LaborAmount, invoice.Subtotal, invoice.Discount, invoice.Total, invoice.PaidAmount, invoice.Outstanding));
        Assert.Equal(InvoicePaymentStatus.Unpaid, invoice.PaymentStatus);
        var line = Assert.Single(invoice.Lines);
        Assert.Equal(("قرص SSD", "SSD-1", 2, 150m, 300m), (line.PartName, line.Sku, line.Quantity, line.UnitPrice, line.LineTotal));
        Assert.NotNull((await repairs.GetAsync(id)).InvoicedAtUtc);
        Assert.True((await billing.PreviewAsync(id)).HasInvoice);
    }

    [PostgresFact]
    public async Task CreateInvoice_EnforcesTheLatestApproval_ThenAReapprovalCoversTheActualCost()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs, approved: 350m); // actual cost 400

        await AssertRuleAsync(BusinessRuleCode.ReapprovalRequired,
            async () => await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id)));
        Assert.Null((await repairs.GetAsync(id)).InvoicedAtUtc);

        await repairs.ReapproveAsync(id, 400m, "وافق العميل", _staffId, await VersionAsync(repairs, id));
        await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id));

        Assert.Equal(400m, (await billing.GetByRepairAsync(id))!.Total);
    }

    [PostgresFact]
    public async Task CreateInvoice_IsRefused_ForBadDiscount_WrongStatus_StaleVersion_UnknownRepair_AndDuplicates()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs);
        var version = await VersionAsync(repairs, id);

        await AssertRuleAsync(BusinessRuleCode.DiscountExceedsSubtotal, () => billing.CreateInvoiceAsync(id, 400.001m, version));
        var negative = await Assert.ThrowsAsync<BusinessRuleException>(() => billing.CreateInvoiceAsync(id, -1m, version));
        Assert.Equal(BusinessRuleCode.General, negative.Code);
        Assert.Contains("الخصم", negative.Message);
        await AssertRuleAsync(BusinessRuleCode.NotFound, () => billing.CreateInvoiceAsync(99999, 0m, version));
        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => billing.CreateInvoiceAsync(id, 0m, version - 1));

        var inProgress = await repairs.GetAsync(id);
        await repairs.ReopenAsync(id, "عطل جديد", _staffId, inProgress.Version);
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition,
            async () => await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id)));
        await repairs.CompleteAsync(id, _staffId, await VersionAsync(repairs, id));

        await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id));
        await AssertRuleAsync(BusinessRuleCode.RepairAlreadyInvoiced,
            async () => await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id)));
        await AssertRuleAsync(BusinessRuleCode.RepairAlreadyInvoiced,
            async () => await repairs.ReopenAsync(id, "x", _staffId, await VersionAsync(repairs, id)));
    }

    [PostgresFact]
    public async Task RecordPayment_AccumulatesStoredPaidAmount_AndRefusesMoreThanOutstanding()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var (repairId, invoiceId) = await InvoicedAsync(repairs, billing);

        await billing.RecordPaymentAsync(invoiceId, 150m, _staffId, await InvoiceVersionAsync(billing, repairId));
        var partial = (await billing.GetByRepairAsync(repairId))!;
        Assert.Equal((150m, 250m, InvoicePaymentStatus.PartiallyPaid), (partial.PaidAmount, partial.Outstanding, partial.PaymentStatus));
        var payment = Assert.Single(partial.Payments);
        Assert.Equal((150m, "admin"), (payment.Amount, payment.StaffUsername));

        await AssertRuleAsync(BusinessRuleCode.PaymentExceedsOutstanding,
            async () => await billing.RecordPaymentAsync(invoiceId, 250.001m, _staffId, await InvoiceVersionAsync(billing, repairId)));
        var bad = await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await billing.RecordPaymentAsync(invoiceId, 0m, _staffId, await InvoiceVersionAsync(billing, repairId)));
        Assert.Contains("الدفعة", bad.Message);
        await AssertRuleAsync(BusinessRuleCode.NotFound,
            () => billing.RecordPaymentAsync(99999, 1m, _staffId, 1));

        await billing.RecordPaymentAsync(invoiceId, 250m, _staffId, await InvoiceVersionAsync(billing, repairId));
        var paid = (await billing.GetByRepairAsync(repairId))!;
        Assert.Equal((400m, 0m, InvoicePaymentStatus.Paid), (paid.PaidAmount, paid.Outstanding, paid.PaymentStatus));
    }

    [PostgresFact]
    public async Task RecordPayment_WithAStaleVersion_IsAConflict_AndChangesNothing()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var (repairId, invoiceId) = await InvoicedAsync(repairs, billing);
        var stale = await InvoiceVersionAsync(billing, repairId);
        await billing.RecordPaymentAsync(invoiceId, 100m, _staffId, stale);

        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => billing.RecordPaymentAsync(invoiceId, 100m, _staffId, stale));

        Assert.Equal(100m, (await billing.GetByRepairAsync(repairId))!.PaidAmount);
    }

    [PostgresFact]
    public async Task Deliver_NeedsAnInvoicePaidInFull_ThenTheDeliveredRepairIsImmutable()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs);

        await AssertRuleAsync(BusinessRuleCode.InvoiceRequired,
            async () => await billing.DeliverAsync(id, _staffId, await VersionAsync(repairs, id)));

        await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id));
        var invoiceId = (await billing.GetByRepairAsync(id))!.Id;
        await billing.RecordPaymentAsync(invoiceId, 399.999m, _staffId, await InvoiceVersionAsync(billing, id));
        await AssertRuleAsync(BusinessRuleCode.InvoiceNotPaid,
            async () => await billing.DeliverAsync(id, _staffId, await VersionAsync(repairs, id)));
        await AssertRuleAsync(BusinessRuleCode.ConcurrencyConflict, () => billing.DeliverAsync(id, _staffId, 1));

        await billing.RecordPaymentAsync(invoiceId, 0.001m, _staffId, await InvoiceVersionAsync(billing, id));
        await billing.DeliverAsync(id, _staffId, await VersionAsync(repairs, id));

        var detail = await repairs.GetAsync(id);
        Assert.Equal(RepairStatus.Delivered, detail.Status);
        Assert.NotNull(detail.DeliveredAtUtc);
        Assert.Equal((RepairStatus.Completed, RepairStatus.Delivered), (detail.History.Last().FromStatus!.Value, detail.History.Last().ToStatus));

        var version = detail.Version;
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => billing.DeliverAsync(id, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => repairs.ReopenAsync(id, "x", _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => repairs.CancelAsync(id, "x", _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => repairs.ConsumePartAsync(id, _partId, 1, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => repairs.SetLaborCostAsync(id, 1m, version));
        await AssertRuleAsync(BusinessRuleCode.InvalidRepairTransition, () => repairs.ReapproveAsync(id, 9m, null, _staffId, version));
        await AssertRuleAsync(BusinessRuleCode.PaymentExceedsOutstanding, async () => await billing.RecordPaymentAsync(invoiceId, 1m, _staffId, await InvoiceVersionAsync(billing, id)));
    }

    [PostgresFact]
    public async Task Deliver_AllowsAZeroTotalInvoice_WithoutAnyPayment()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var id = await CompletedAsync(repairs, approved: 0m, labor: 0m, partQuantity: 0);

        await billing.CreateInvoiceAsync(id, 0m, await VersionAsync(repairs, id));
        await billing.DeliverAsync(id, _staffId, await VersionAsync(repairs, id));

        Assert.Equal(RepairStatus.Delivered, (await repairs.GetAsync(id)).Status);
    }

    /// <summary>Runs the actions together (released by a gate); returns the success count and the failure codes.</summary>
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
    public async Task DuplicateInvoiceCreation_ForOneRepair_LetsExactlyOneSucceed()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        for (var i = 0; i < 25; i++)
        {
            var id = await CompletedAsync(repairs);
            var version = await VersionAsync(repairs, id);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => billing.CreateInvoiceAsync(id, 0m, version),
                () => billing.CreateInvoiceAsync(id, 0m, version),
                () => billing.CreateInvoiceAsync(id, 10m, version),
            ]);

            Assert.Equal(1, succeeded);
            Assert.All(failures, f => Assert.Contains(f, new[] { BusinessRuleCode.ConcurrencyConflict, BusinessRuleCode.RepairAlreadyInvoiced }));
            await using var context = fixture.RequireDatabase().CreateContext();
            Assert.Equal(1, await context.Invoices.CountAsync(inv => inv.RepairOrderId == id));
        }
    }

    [PostgresFact]
    public async Task ConcurrentPayments_NeverOverpay_AndPaidAmountEqualsThePaymentSum()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        for (var i = 0; i < 25; i++)
        {
            var (repairId, invoiceId) = await InvoicedAsync(repairs, billing); // total 400
            var version = await InvoiceVersionAsync(billing, repairId);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => billing.RecordPaymentAsync(invoiceId, 300m, _staffId, version),
                () => billing.RecordPaymentAsync(invoiceId, 300m, _staffId, version),
                () => billing.RecordPaymentAsync(invoiceId, 250m, _staffId, version),
            ]);

            Assert.Equal(1, succeeded);
            Assert.All(failures, f => Assert.Equal(BusinessRuleCode.ConcurrencyConflict, f));
            await using var context = fixture.RequireDatabase().CreateContext();
            var invoice = await context.Invoices.SingleAsync(inv => inv.Id == invoiceId);
            Assert.InRange(invoice.PaidAmount, 250m, 300m);
            Assert.Equal(invoice.PaidAmount, await context.Payments.Where(p => p.InvoiceId == invoiceId).SumAsync(p => p.Amount));
            Assert.True(invoice.PaidAmount <= invoice.Total);
        }
    }

    [PostgresFact]
    public async Task ConcurrentPaymentsWithFreshVersions_StillNeverOverpay()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        var (repairId, invoiceId) = await InvoicedAsync(repairs, billing); // total 400

        // Each caller re-reads the version just before paying, as the UI does after a refresh.
        Task Pay(decimal amount) => Task.Run(async () =>
            await billing.RecordPaymentAsync(invoiceId, amount, _staffId, await InvoiceVersionAsync(billing, repairId)));
        var (_, _) = await RunTogetherAsync(Enumerable.Range(0, 12).Select<int, Func<Task>>(_ => () => Pay(100m)));

        await using var context = fixture.RequireDatabase().CreateContext();
        var invoice = await context.Invoices.SingleAsync(inv => inv.Id == invoiceId);
        Assert.InRange(invoice.PaidAmount, 100m, 400m);
        Assert.Equal(invoice.PaidAmount, await context.Payments.Where(p => p.InvoiceId == invoiceId).SumAsync(p => p.Amount));
    }

    [PostgresFact]
    public async Task DeliveryVersusPayment_NeverDeliversAnUnpaidInvoice()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        for (var i = 0; i < 25; i++)
        {
            var (repairId, invoiceId) = await InvoicedAsync(repairs, billing); // total 400
            await billing.RecordPaymentAsync(invoiceId, 300m, _staffId, await InvoiceVersionAsync(billing, repairId));
            var repairVersion = await VersionAsync(repairs, repairId);
            var invoiceVersion = await InvoiceVersionAsync(billing, repairId);

            await RunTogetherAsync(
            [
                () => billing.RecordPaymentAsync(invoiceId, 100m, _staffId, invoiceVersion),
                () => billing.DeliverAsync(repairId, _staffId, repairVersion),
            ]);

            await using var context = fixture.RequireDatabase().CreateContext();
            var repair = await context.RepairOrders.SingleAsync(r => r.Id == repairId);
            var invoice = await context.Invoices.SingleAsync(inv => inv.Id == invoiceId);
            if (repair.Status == RepairStatus.Delivered)
            {
                Assert.Equal(invoice.Total, invoice.PaidAmount);
                Assert.NotNull(repair.DeliveredAt);
            }

            Assert.Equal(invoice.PaidAmount, await context.Payments.Where(p => p.InvoiceId == invoiceId).SumAsync(p => p.Amount));
            Assert.True(invoice.PaidAmount <= invoice.Total);
        }
    }

    [PostgresFact]
    public async Task DeliveryVersusReopen_LeavesAConsistentInvoicedRepair()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        for (var i = 0; i < 25; i++)
        {
            var (repairId, invoiceId) = await InvoicedAsync(repairs, billing);
            await billing.RecordPaymentAsync(invoiceId, 400m, _staffId, await InvoiceVersionAsync(billing, repairId));
            var version = await VersionAsync(repairs, repairId);

            var (succeeded, failures) = await RunTogetherAsync(
            [
                () => billing.DeliverAsync(repairId, _staffId, version),
                () => repairs.ReopenAsync(repairId, "عطل جديد", _staffId, version),
            ]);

            Assert.Equal(1, succeeded); // the invoice exists, so only delivery can win
            Assert.Single(failures);
            var detail = await repairs.GetAsync(repairId);
            Assert.Equal(RepairStatus.Delivered, detail.Status);
            Assert.NotNull(detail.InvoicedAtUtc);
            Assert.NotNull(detail.CompletedAtUtc);
        }
    }

    [PostgresFact]
    public async Task InvoiceCreationVersusReopen_LetExactlyOneWin()
    {
        var repairs = CreateRepairs();
        var billing = CreateBilling();
        for (var i = 0; i < 25; i++)
        {
            var id = await CompletedAsync(repairs);
            var version = await VersionAsync(repairs, id);

            var (succeeded, _) = await RunTogetherAsync(
            [
                () => billing.CreateInvoiceAsync(id, 0m, version),
                () => repairs.ReopenAsync(id, "عطل جديد", _staffId, version),
            ]);

            Assert.Equal(1, succeeded);
            var detail = await repairs.GetAsync(id);
            Assert.Equal(detail.InvoicedAtUtc is not null, detail.Status == RepairStatus.Completed);
            await using var context = fixture.RequireDatabase().CreateContext();
            Assert.Equal(detail.InvoicedAtUtc is not null ? 1 : 0, await context.Invoices.CountAsync(inv => inv.RepairOrderId == id));
        }
    }
}
