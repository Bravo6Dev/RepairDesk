using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class TechnicianSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private async Task<int> SeedTechnicianAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var technician = Technician.Create("خالد سالم", "0912345678", "صيانة اللابتوب");
        context.Technicians.Add(technician);
        await context.SaveChangesAsync();
        return technician.Id;
    }

    private async Task<int> SeedRepairAsync(int? technicianId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var customer = Customer.Create("أحمد علي", "0911111111", null, null, null, Now);
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        var repair = RepairOrder.Receive(device.Id, "لا يعمل", await TestData.SeedStaffAsync(context), Now);
        if (technicianId is { } id)
        {
            repair.AssignTechnician(id, Now);
        }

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
    public async Task Technician_RoundTrips_WithArabicText()
    {
        var id = await SeedTechnicianAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        var technician = await context.Technicians.SingleAsync(t => t.Id == id);

        Assert.Equal("خالد سالم", technician.FullName);
        Assert.Equal("صيانة اللابتوب", technician.Specialization);
    }

    [PostgresFact]
    public async Task RepairOrder_CanStayUnassigned_OrReferenceATechnician()
    {
        var technicianId = await SeedTechnicianAsync();
        var unassigned = await SeedRepairAsync(null);

        await using var context = fixture.RequireDatabase().CreateContext();
        Assert.Null((await context.RepairOrders.SingleAsync(r => r.Id == unassigned)).TechnicianId);

        var assigned = await SeedRepairAsync(technicianId);
        await using var check = fixture.RequireDatabase().CreateContext();
        Assert.Equal(technicianId, (await check.RepairOrders.SingleAsync(r => r.Id == assigned)).TechnicianId);
    }

    [PostgresFact]
    public async Task Database_RejectsARepairForAMissingTechnician()
    {
        var error = await ExpectPostgresErrorAsync(() => SeedRepairAsync(999999));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingATechnicianWhoHasRepairs()
    {
        var technicianId = await SeedTechnicianAsync();
        await SeedRepairAsync(technicianId);

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM technicians WHERE id = {technicianId}"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task Technician_StaleEdit_IsRejectedByTheXminToken()
    {
        var id = await SeedTechnicianAsync();
        var database = fixture.RequireDatabase();
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var a = await first.Technicians.SingleAsync(t => t.Id == id);
        var b = await second.Technicians.SingleAsync(t => t.Id == id);

        a.Update("اسم أول", a.Phone, a.Specialization);
        await first.SaveChangesAsync();
        b.Update("اسم ثان", b.Phone, b.Specialization);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
