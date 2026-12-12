using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class RepairLifecycleSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(int StaffId, int DeviceId)> SeedAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var staffId = await TestData.SeedStaffAsync(context);
        var customer = Customer.Create("أحمد علي", "0911111111", null, null, null, Now);
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return (staffId, device.Id);
    }

    private async Task<int> ReceiveAsync(int deviceId, int staffId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var repair = RepairOrder.Receive(deviceId, "لا يعمل", staffId, Now);
        context.RepairOrders.Add(repair);
        await context.SaveChangesAsync();
        return repair.Id;
    }

    private static async Task<PostgresException> ExpectPostgresErrorAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(action);
        return Assert.IsType<PostgresException>(ex is DbUpdateException ? ex.InnerException : ex);
    }

    [PostgresFact]
    public async Task History_Approvals_AndLifecycleFields_RoundTrip()
    {
        var (staffId, deviceId) = await SeedAsync();
        int id;
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var repair = RepairOrder.Receive(deviceId, "لا يعمل", staffId, Now);
            repair.AssignTechnician(await SeedTechnicianAsync(context), Now);
            repair.StartDiagnosis(staffId, Now.AddHours(1));
            repair.RecordDiagnosis("اللوحة الأم", 450.125m, Now.AddHours(2));
            repair.SendForApproval(staffId, Now.AddHours(3));
            repair.ApproveEstimate(450.125m, "هاتفيًا", staffId, Now.AddHours(4));
            context.RepairOrders.Add(repair);
            await context.SaveChangesAsync();
            id = repair.Id;
        }

        await using var read = fixture.RequireDatabase().CreateContext();
        var loaded = await read.RepairOrders.Include(r => r.StatusHistory).Include(r => r.Approvals).SingleAsync(r => r.Id == id);

        Assert.Equal(RepairStatus.InProgress, loaded.Status);
        Assert.Equal("اللوحة الأم", loaded.Diagnosis);
        Assert.Equal(450.125m, loaded.EstimatedCost);
        Assert.Equal(4, loaded.StatusHistory.Count);
        Assert.Equal(450.125m, Assert.Single(loaded.Approvals).Amount);
        Assert.Equal("InProgress", await read.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM repair_orders").SingleAsync());
    }

    private static async Task<int> SeedTechnicianAsync(RepairDbContext context)
    {
        var technician = Technician.Create("خالد", "0912345678", "لابتوب");
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        return technician.Id;
    }

    [PostgresFact]
    public async Task Database_RejectsASecondActiveRepair_ForTheSameDevice()
    {
        var (staffId, deviceId) = await SeedAsync();
        await ReceiveAsync(deviceId, staffId);

        await using var context = fixture.RequireDatabase().CreateContext();
        context.RepairOrders.Add(RepairOrder.Receive(deviceId, "مشكلة ثانية", staffId, Now));
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        Assert.True(ex.IsUniqueViolation(ConstraintNames.RepairOneActivePerDevice));
    }

    [PostgresFact]
    public async Task Database_AllowsANewRepair_OnceThePreviousOneIsCancelled()
    {
        var (staffId, deviceId) = await SeedAsync();
        var firstId = await ReceiveAsync(deviceId, staffId);
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var first = await context.RepairOrders.SingleAsync(r => r.Id == firstId);
            first.Cancel("رفض العميل", staffId, Now.AddHours(1));
            await context.SaveChangesAsync();
        }

        var secondId = await ReceiveAsync(deviceId, staffId);

        Assert.NotEqual(firstId, secondId);
    }

    [PostgresFact]
    public async Task Database_RejectsACancelledRepair_WithoutAReason()
    {
        var (staffId, deviceId) = await SeedAsync();
        var id = await ReceiveAsync(deviceId, staffId);

        var error = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"UPDATE repair_orders SET status = 'Cancelled' WHERE id = {id}"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal(ConstraintNames.RepairCancelledHasReason, error.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsNegativeEstimate_AndNegativeApproval()
    {
        var (staffId, deviceId) = await SeedAsync();
        var id = await ReceiveAsync(deviceId, staffId);

        var estimate = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"UPDATE repair_orders SET estimated_cost = -1 WHERE id = {id}"));
        var approval = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_approvals (repair_order_id, amount, approved_at, staff_account_id) VALUES ({id}, -5, now(), {staffId})"));

        Assert.Equal(ConstraintNames.RepairCostsNonNegative, estimate.ConstraintName);
        Assert.Equal(ConstraintNames.RepairApprovalAmountNonNegative, approval.ConstraintName);
    }

    [PostgresFact]
    public async Task Database_RejectsAHistoryRow_WithoutAnExistingStaffAccountOrRepair()
    {
        var (staffId, deviceId) = await SeedAsync();
        var id = await ReceiveAsync(deviceId, staffId);

        var staff = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_status_history (repair_order_id, to_status, changed_at, staff_account_id) VALUES ({id}, 'Received', now(), 999999)"));
        var repair = await ExpectPostgresErrorAsync(() => fixture.RequireDatabase().ExecuteAsync(
            $"INSERT INTO repair_status_history (repair_order_id, to_status, changed_at, staff_account_id) VALUES (999999, 'Received', now(), {staffId})"));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, staff.SqlState);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, repair.SqlState);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingAStaffAccount_ThatWroteHistory()
    {
        var (staffId, deviceId) = await SeedAsync();
        await ReceiveAsync(deviceId, staffId);

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM staff_accounts WHERE id = {staffId}"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task RepairNumbers_AreUnique_AndIncrease()
    {
        var (staffId, deviceId) = await SeedAsync();
        var first = await ReceiveAsync(deviceId, staffId);
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            (await context.RepairOrders.SingleAsync(r => r.Id == first)).Cancel("x", staffId, Now);
            await context.SaveChangesAsync();
        }

        await ReceiveAsync(deviceId, staffId);

        await using var read = fixture.RequireDatabase().CreateContext();
        var numbers = await read.RepairOrders.OrderBy(r => r.Id).Select(r => r.RepairNumber).ToListAsync();
        Assert.Equal(2, numbers.Distinct().Count());
        Assert.All(numbers, n => Assert.Matches(@"^R-\d{6}$", n));
    }

    [PostgresFact]
    public async Task RepairOrder_StaleStatusChange_IsRejectedByTheXminToken()
    {
        var (staffId, deviceId) = await SeedAsync();
        var id = await ReceiveAsync(deviceId, staffId);
        await using var first = fixture.RequireDatabase().CreateContext();
        await using var second = fixture.RequireDatabase().CreateContext();
        var a = await first.RepairOrders.SingleAsync(r => r.Id == id);
        var b = await second.RepairOrders.SingleAsync(r => r.Id == id);

        a.Cancel("إلغاء", staffId, Now.AddHours(1));
        await first.SaveChangesAsync();
        b.StartDiagnosis(staffId, Now.AddHours(1));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
