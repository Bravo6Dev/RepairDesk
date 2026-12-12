using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class RepairPartSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Seeds staff, a part (stock 5) and an InProgress repair; returns their ids.</summary>
    private async Task<(int StaffId, int PartId, int RepairId)> SeedAsync()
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
        return (staffId, part.Id, repair.Id);
    }

    private async Task ConsumeAsync(int repairId, int partId, int quantity, int staffId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var repair = await context.RepairOrders.Include(r => r.Parts).SingleAsync(r => r.Id == repairId);
        var part = await context.SpareParts.SingleAsync(p => p.Id == partId);
        repair.ConsumePart(part, quantity, staffId, Now.AddHours(1));
        await context.SaveChangesAsync();
    }

    private static async Task<PostgresException> ExpectPostgresErrorAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(action);
        return Assert.IsType<PostgresException>(ex is DbUpdateException ? ex.InnerException : ex);
    }

    [PostgresFact]
    public async Task Consumption_RoundTrips_UsageSnapshotAndLinkedMovement_WithStoredQuantityMatchingMovements()
    {
        var (staffId, partId, repairId) = await SeedAsync();

        await ConsumeAsync(repairId, partId, 2, staffId);

        await using var read = fixture.RequireDatabase().CreateContext();
        var repair = await read.RepairOrders.Include(r => r.Parts).SingleAsync(r => r.Id == repairId);
        var line = Assert.Single(repair.Parts);
        Assert.Equal((partId, 2, 0, 150m, 100m), (line.SparePartId, line.QuantityConsumed, line.QuantityReturned, line.UnitSellingPrice, line.UnitPurchasePrice));
        var movement = await read.StockMovements.SingleAsync(m => m.Type == StockMovementType.RepairConsumption);
        Assert.Equal(-2, movement.QuantityDelta);
        Assert.Equal(repairId, movement.RepairOrderId);
        Assert.Equal(line.Id, movement.RepairPartId);
        var part = await read.SpareParts.SingleAsync(p => p.Id == partId);
        Assert.Equal(3, part.Quantity);
        Assert.Equal(part.Quantity, await read.StockMovements.Where(m => m.SparePartId == partId).SumAsync(m => m.QuantityDelta));
    }

    [PostgresFact]
    public async Task Database_RejectsASecondUsageRow_ForTheSameRepairAndPart()
    {
        var (staffId, partId, repairId) = await SeedAsync();
        await ConsumeAsync(repairId, partId, 1, staffId);

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_parts (repair_order_id, spare_part_id, quantity_consumed, quantity_returned, unit_selling_price, unit_purchase_price) VALUES ({repairId}, {partId}, 1, 0, 1, 1)"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal(ConstraintNames.RepairPartUnique, error.ConstraintName);
    }

    [PostgresTheory]
    [InlineData(2, 3)]
    [InlineData(2, -1)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public async Task Database_RejectsInvalidUsageQuantities(int consumed, int returned)
    {
        var (_, partId, repairId) = await SeedAsync();

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_parts (repair_order_id, spare_part_id, quantity_consumed, quantity_returned, unit_selling_price, unit_purchase_price) VALUES ({repairId}, {partId}, {consumed}, {returned}, 1, 1)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal(ConstraintNames.RepairPartQuantities, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsNegativeUsagePrices()
    {
        var (_, partId, repairId) = await SeedAsync();

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_parts (repair_order_id, spare_part_id, quantity_consumed, quantity_returned, unit_selling_price, unit_purchase_price) VALUES ({repairId}, {partId}, 1, 0, -1, 1)"));

        Assert.Equal(ConstraintNames.RepairPartPricesNonNegative, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingAPart_OrARepair_ThatHasUsage()
    {
        var (staffId, partId, repairId) = await SeedAsync();
        await ConsumeAsync(repairId, partId, 1, staffId);

        var part = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM spare_parts WHERE id = {partId}"));
        var repair = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM repair_orders WHERE id = {repairId}"));
        var usage = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync("DELETE FROM repair_parts"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, part.SqlState);
        Assert.Equal(PostgresErrorCodes.RestrictViolation, repair.SqlState);
        Assert.Equal(PostgresErrorCodes.RestrictViolation, usage.SqlState); // a movement points at it
    }

    [PostgresFact]
    public async Task Database_RejectsANegativeLaborCost()
    {
        var (_, _, repairId) = await SeedAsync();

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"UPDATE repair_orders SET labor_cost = -1 WHERE id = {repairId}"));

        Assert.Equal(ConstraintNames.RepairLaborNonNegative, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsACompletedRepair_WithoutACompletionDate_AndInvoicingBeforeCompletion()
    {
        var (_, _, repairId) = await SeedAsync();

        var completed = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"UPDATE repair_orders SET status = 'Completed' WHERE id = {repairId}"));
        var invoiced = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"UPDATE repair_orders SET invoiced_at = now() WHERE id = {repairId}"));

        Assert.Equal(ConstraintNames.RepairCompletedHasDate, completed.ConstraintName);
        Assert.Equal(ConstraintNames.RepairInvoicedState, invoiced.ConstraintName);
    }

    [PostgresFact]
    public async Task CompletionAndLabor_RoundTrip_AndReopenClearsTheDate()
    {
        var (staffId, _, repairId) = await SeedAsync();
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var repair = await context.RepairOrders.SingleAsync(r => r.Id == repairId);
            repair.SetLaborCost(75.125m, Now.AddHours(2));
            repair.Complete(staffId, Now.AddHours(3));
            await context.SaveChangesAsync();
        }

        await using (var read = fixture.RequireDatabase().CreateContext())
        {
            var repair = await read.RepairOrders.SingleAsync(r => r.Id == repairId);
            Assert.Equal(75.125m, repair.LaborCost);
            Assert.Equal(Now.AddHours(3), repair.CompletedAt);
            Assert.Equal(DateTimeKind.Utc, repair.CompletedAt!.Value.Kind);
            repair.Reopen("عطل جديد", staffId, Now.AddHours(4));
            await read.SaveChangesAsync();
        }

        await using var after = fixture.RequireDatabase().CreateContext();
        var reopened = await after.RepairOrders.SingleAsync(r => r.Id == repairId);
        Assert.Null(reopened.CompletedAt);
        Assert.Equal(RepairStatus.InProgress, reopened.Status);
    }
}
