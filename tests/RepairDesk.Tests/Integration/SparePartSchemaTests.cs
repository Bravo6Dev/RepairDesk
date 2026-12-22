using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class SparePartSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private async Task<int> SeedStaffAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var staff = StaffAccount.Create("admin", "0910000001", "secret1", Now);
        context.StaffAccounts.Add(staff);
        await context.SaveChangesAsync();
        return staff.Id;
    }

    private async Task<int> SeedPartAsync(int staffId, string sku = "SSD-1", int opening = 5)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var part = SparePart.Create("قرص SSD", sku, "تخزين", 100.5m, 150m, 2, opening, staffId, Now);
        context.SpareParts.Add(part);
        await context.SaveChangesAsync();
        return part.Id;
    }

    private static async Task<PostgresException> ExpectPostgresErrorAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(action);
        return Assert.IsType<PostgresException>(ex is DbUpdateException ? ex.InnerException : ex);
    }

    [PostgresFact]
    public async Task Part_RoundTrips_WithMovements_PricesAndUtcTimestamp()
    {
        var staffId = await SeedStaffAsync();
        var id = await SeedPartAsync(staffId);

        await using var context = fixture.RequireDatabase().CreateContext();
        var part = await context.SpareParts.Include(p => p.Movements).SingleAsync(p => p.Id == id);

        Assert.Equal("قرص SSD", part.Name);
        Assert.Equal("SSD-1", part.Sku);
        Assert.Equal(100.5m, part.PurchasePrice);
        Assert.Equal(5, part.Quantity);
        Assert.Equal(Now, part.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, part.UpdatedAt.Kind);
        var movement = Assert.Single(part.Movements);
        Assert.Equal(StockMovementType.StockIn, movement.Type);
        Assert.Equal(5, movement.QuantityDelta);
        Assert.Equal(staffId, movement.StaffAccountId);
    }

    [PostgresFact]
    public async Task Database_RejectsADuplicateSku()
    {
        var staffId = await SeedStaffAsync();
        await SeedPartAsync(staffId, "DUP-1");

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => SeedPartAsync(staffId, "dup-1"));

        Assert.True(ex.IsUniqueViolation(ConstraintNames.SparePartSkuUnique));
    }

    [PostgresTheory]
    [InlineData("quantity = -1", ConstraintNames.SparePartQuantityNonNegative)]
    [InlineData("purchase_price = -0.001", ConstraintNames.SparePartPricesNonNegative)]
    [InlineData("selling_price = -1", ConstraintNames.SparePartPricesNonNegative)]
    [InlineData("min_stock = -1", ConstraintNames.SparePartMinStockNonNegative)]
    public async Task Database_RejectsNegativeValuesWrittenWithRawSql(string assignment, string constraint)
    {
        var id = await SeedPartAsync(await SeedStaffAsync());

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"UPDATE spare_parts SET {assignment} WHERE id = {id}"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal(constraint, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsAZeroDeltaMovement()
    {
        var staffId = await SeedStaffAsync();
        var id = await SeedPartAsync(staffId);

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO stock_movements (spare_part_id, type, quantity_delta, staff_account_id, created_at) " +
            $"VALUES ({id}, 'Adjustment', 0, {staffId}, now())"));

        Assert.Equal(ConstraintNames.StockMovementDeltaNonZero, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsAMovementForAMissingPartOrStaff()
    {
        var staffId = await SeedStaffAsync();
        var id = await SeedPartAsync(staffId);

        var missingPart = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO stock_movements (spare_part_id, type, quantity_delta, staff_account_id, created_at) " +
            $"VALUES (999999, 'StockIn', 1, {staffId}, now())"));
        var missingStaff = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO stock_movements (spare_part_id, type, quantity_delta, staff_account_id, created_at) " +
            $"VALUES ({id}, 'StockIn', 1, 999999, now())"));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, missingPart.SqlState);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, missingStaff.SqlState);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingAPartThatHasMovements()
    {
        var id = await SeedPartAsync(await SeedStaffAsync());

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM spare_parts WHERE id = {id}"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task StaleWriter_IsRejectedByTheXminToken()
    {
        var staffId = await SeedStaffAsync();
        var id = await SeedPartAsync(staffId);
        var database = fixture.RequireDatabase();
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var a = await first.SpareParts.SingleAsync(p => p.Id == id);
        var b = await second.SpareParts.SingleAsync(p => p.Id == id);

        a.Adjust(-1, "جرد", staffId, Now.AddMinutes(1));
        await first.SaveChangesAsync();
        b.Adjust(-1, "جرد", staffId, Now.AddMinutes(2));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
