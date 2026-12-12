using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class BillingSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Seeds a Completed repair (labor 100 + 2 x 150 part = 400, approved 450) and returns (staff, repair).</summary>
    private async Task<(int StaffId, int RepairId)> SeedCompletedAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var staffId = await TestData.SeedStaffAsync(context);
        var customer = Customer.Create("أحمد علي", "0911111111", null, null, null, Now);
        context.Customers.Add(customer);
        var technician = Technician.Create("خالد", "0912345678", "لابتوب");
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
        context.Devices.Add(device);
        var part = SparePart.Create("قرص SSD", "SSD-1", "تخزين", 100m, 150m, 1, 5, staffId, Now);
        context.SpareParts.Add(part);
        await context.SaveChangesAsync();

        var repair = RepairOrder.Receive(device.Id, "لا يعمل", staffId, Now);
        repair.AssignTechnician(technician.Id, Now);
        repair.StartDiagnosis(staffId, Now);
        repair.RecordDiagnosis("اللوحة", 450m, Now);
        repair.SendForApproval(staffId, Now);
        repair.ApproveEstimate(450m, null, staffId, Now);
        context.RepairOrders.Add(repair);
        await context.SaveChangesAsync();

        repair.ConsumePart(part, 2, staffId, Now);
        repair.SetLaborCost(100m, Now);
        repair.Complete(staffId, Now);
        await context.SaveChangesAsync();
        return (staffId, repair.Id);
    }

    private async Task<int> InvoiceAsync(int repairId, decimal discount = 0m)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var repair = await context.RepairOrders.Include(r => r.Parts).ThenInclude(p => p.SparePart).Include(r => r.Approvals)
            .SingleAsync(r => r.Id == repairId);
        var invoice = Invoice.Create(repair, discount, Now.AddHours(1));
        context.Invoices.Add(invoice);
        await context.SaveChangesAsync();
        return invoice.Id;
    }

    private static async Task<PostgresException> ExpectPostgresErrorAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(action);
        return Assert.IsType<PostgresException>(ex is DbUpdateException ? ex.InnerException : ex);
    }

    private Task<PostgresException> SqlErrorAsync(string sql) => ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(sql));

    [PostgresFact]
    public async Task Invoice_RoundTrips_WithGeneratedNumber_SnapshotLines_Payments_AndTheInvoicedRepair()
    {
        var (staffId, repairId) = await SeedCompletedAsync();
        var invoiceId = await InvoiceAsync(repairId, discount: 40m);
        await using (var pay = fixture.RequireDatabase().CreateContext())
        {
            var invoice = await pay.Invoices.SingleAsync(i => i.Id == invoiceId);
            invoice.RecordPayment(100m, staffId, Now.AddHours(2));
            await pay.SaveChangesAsync();
        }

        await using var read = fixture.RequireDatabase().CreateContext();
        var stored = await read.Invoices.Include(i => i.Lines).Include(i => i.Payments).SingleAsync(i => i.Id == invoiceId);
        Assert.Matches(@"^INV-\d{6}$", stored.InvoiceNumber);
        Assert.Equal((repairId, 100m, 400m, 40m, 360m, 100m), (stored.RepairOrderId, stored.LaborAmount, stored.Subtotal, stored.Discount, stored.Total, stored.PaidAmount));
        var line = Assert.Single(stored.Lines);
        Assert.Equal(("قرص SSD", "SSD-1", 2, 150m, 300m), (line.PartName, line.Sku, line.Quantity, line.UnitPrice, line.LineTotal));
        Assert.Equal(stored.PaidAmount, await read.Payments.Where(p => p.InvoiceId == invoiceId).SumAsync(p => p.Amount));
        Assert.NotNull((await read.RepairOrders.SingleAsync(r => r.Id == repairId)).InvoicedAt);
    }

    [PostgresFact]
    public async Task Database_RejectsASecondInvoiceForTheSameRepair()
    {
        var (_, repairId) = await SeedCompletedAsync();
        await InvoiceAsync(repairId);

        var error = await SqlErrorAsync(
            $"INSERT INTO invoices (repair_order_id, labor_amount, subtotal, discount, total, paid_amount, issued_at, updated_at) VALUES ({repairId}, 0, 0, 0, 0, 0, now(), now())");

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal(ConstraintNames.InvoiceOnePerRepair, error.ConstraintName);
    }

    [PostgresTheory]
    [InlineData("100, 400, 401, -1, 0", ConstraintNames.InvoiceAmountsNonNegative)] // negative discount
    [InlineData("100, 400, 500, -100, 0", ConstraintNames.InvoiceAmountsNonNegative)]
    [InlineData("100, 400, 401, 401, 0", ConstraintNames.InvoiceDiscountWithinSubtotal)]
    [InlineData("100, 400, 100, 40, 0", ConstraintNames.InvoiceTotalConsistent)]
    [InlineData("100, 400, 360, 40, 361", ConstraintNames.InvoicePaidWithinTotal)]
    [InlineData("100, 400, 360, 40, -1", ConstraintNames.InvoicePaidWithinTotal)]
    public async Task Database_RejectsInconsistentInvoiceAmounts(string values, string constraint)
    {
        var (_, repairId) = await SeedCompletedAsync();

        // values: labor, subtotal, total, discount, paid
        var v = values.Split(',', StringSplitOptions.TrimEntries);
        var error = await SqlErrorAsync(
            $"INSERT INTO invoices (repair_order_id, labor_amount, subtotal, total, discount, paid_amount, issued_at, updated_at) VALUES ({repairId}, {v[0]}, {v[1]}, {v[2]}, {v[3]}, {v[4]}, now(), now())");

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal(constraint, error.ConstraintName);
    }

    [PostgresTheory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Database_RejectsANonPositivePayment(int amount)
    {
        var (staffId, repairId) = await SeedCompletedAsync();
        var invoiceId = await InvoiceAsync(repairId);

        var error = await SqlErrorAsync(
            $"INSERT INTO payments (invoice_id, amount, paid_at, staff_account_id) VALUES ({invoiceId}, {amount}, now(), {staffId})");

        Assert.Equal(ConstraintNames.PaymentAmountPositive, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsAnInvoiceLineWhoseTotalDoesNotMatch_OrWithNoQuantity()
    {
        var (_, repairId) = await SeedCompletedAsync();
        var invoiceId = await InvoiceAsync(repairId);

        var total = await SqlErrorAsync(
            $"INSERT INTO invoice_lines (invoice_id, part_name, sku, quantity, unit_price, line_total) VALUES ({invoiceId}, 'x', 'x', 2, 10, 21)");
        var quantity = await SqlErrorAsync(
            $"INSERT INTO invoice_lines (invoice_id, part_name, sku, quantity, unit_price, line_total) VALUES ({invoiceId}, 'x', 'x', 0, 10, 0)");

        Assert.Equal(ConstraintNames.InvoiceLineValues, total.ConstraintName);
        Assert.Equal(ConstraintNames.InvoiceLineValues, quantity.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingARepairOrAnInvoice_ThatIsBilled_AndCascadesLines()
    {
        var (staffId, repairId) = await SeedCompletedAsync();
        var invoiceId = await InvoiceAsync(repairId);
        await fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO payments (invoice_id, amount, paid_at, staff_account_id) VALUES ({invoiceId}, 10, now(), {staffId})");

        var repair = await SqlErrorAsync($"DELETE FROM repair_orders WHERE id = {repairId}");
        var invoice = await SqlErrorAsync($"DELETE FROM invoices WHERE id = {invoiceId}");
        var staff = await SqlErrorAsync($"DELETE FROM staff_accounts WHERE id = {staffId}");

        Assert.Equal(PostgresErrorCodes.RestrictViolation, repair.SqlState);
        Assert.Equal(PostgresErrorCodes.RestrictViolation, invoice.SqlState); // a payment points at it
        Assert.Equal(PostgresErrorCodes.RestrictViolation, staff.SqlState);

        await fixture.RequireDatabase().ExecuteAsync($"DELETE FROM payments WHERE invoice_id = {invoiceId}");
        await fixture.RequireDatabase().ExecuteAsync($"DELETE FROM invoices WHERE id = {invoiceId}");
        await using var read = fixture.RequireDatabase().CreateContext();
        Assert.Empty(await read.InvoiceLines.ToListAsync());
    }

    [PostgresFact]
    public async Task Database_RejectsADeliveredRepair_WithoutDeliveryDateOrInvoice()
    {
        var (_, repairId) = await SeedCompletedAsync();

        var noInvoice = await SqlErrorAsync($"UPDATE repair_orders SET status = 'Delivered', delivered_at = now() WHERE id = {repairId}");
        await InvoiceAsync(repairId);
        var noDate = await SqlErrorAsync($"UPDATE repair_orders SET status = 'Delivered' WHERE id = {repairId}");

        Assert.Equal(ConstraintNames.RepairDeliveredState, noInvoice.ConstraintName);
        Assert.Equal(ConstraintNames.RepairDeliveredState, noDate.ConstraintName);
    }

    [PostgresFact]
    public async Task StaleInvoiceSave_IsRejectedByTheVersionToken()
    {
        var (staffId, repairId) = await SeedCompletedAsync();
        var invoiceId = await InvoiceAsync(repairId);
        await using var first = fixture.RequireDatabase().CreateContext();
        await using var second = fixture.RequireDatabase().CreateContext();
        var a = await first.Invoices.SingleAsync(i => i.Id == invoiceId);
        var b = await second.Invoices.SingleAsync(i => i.Id == invoiceId);
        a.RecordPayment(10m, staffId, Now.AddHours(2));
        b.RecordPayment(10m, staffId, Now.AddHours(2));
        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
