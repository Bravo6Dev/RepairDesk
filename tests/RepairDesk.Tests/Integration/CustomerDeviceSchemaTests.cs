using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CustomerDeviceSchemaTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private async Task<(int CustomerId, int DeviceId)> SeedCustomerWithDeviceAsync()
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var customer = Customer.Create("أحمد علي", "0912345678", null, null, null, Now);
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS 13", "SN-1", null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        return (customer.Id, device.Id);
    }

    private static async Task<PostgresException> ExpectPostgresErrorAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAnyAsync<Exception>(action);
        return Assert.IsType<PostgresException>(ex is DbUpdateException ? ex.InnerException : ex);
    }

    [PostgresFact]
    public async Task CustomerAndDevice_RoundTrip_WithArabicTextAndUtcTimestamp()
    {
        var (customerId, deviceId) = await SeedCustomerWithDeviceAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        var customer = await context.Customers.Include(c => c.Devices).SingleAsync(c => c.Id == customerId);

        Assert.Equal("أحمد علي", customer.FullName);
        Assert.Equal(Now, customer.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, customer.CreatedAt.Kind);
        var device = Assert.Single(customer.Devices);
        Assert.Equal(deviceId, device.Id);
        Assert.Equal(DeviceType.Laptop, device.Type);
    }

    [PostgresFact]
    public async Task DeviceType_IsStoredAsReadableText()
    {
        await SeedCustomerWithDeviceAsync();

        await using var context = fixture.RequireDatabase().CreateContext();
        var stored = await context.Database.SqlQuery<string>($"SELECT type AS \"Value\" FROM devices").SingleAsync();

        Assert.Equal("Laptop", stored);
    }

    [PostgresFact]
    public async Task Database_RejectsADeviceWithoutAnExistingCustomer()
    {
        var database = fixture.RequireDatabase();

        var error = await ExpectPostgresErrorAsync(() => database.ExecuteAsync(
            "INSERT INTO devices (customer_id, type, brand, model) VALUES (999999, 'Laptop', 'Dell', 'XPS')"));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingACustomerWhoOwnsDevices()
    {
        var (customerId, _) = await SeedCustomerWithDeviceAsync();

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM customers WHERE id = {customerId}"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task Database_RestrictsDeletingADeviceThatHasRepairs()
    {
        var (_, deviceId) = await SeedCustomerWithDeviceAsync();
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            context.RepairOrders.Add(RepairOrder.Receive(deviceId, "لا يعمل", await TestData.SeedStaffAsync(context), Now));
            await context.SaveChangesAsync();
        }

        var error = await ExpectPostgresErrorAsync(
            () => fixture.RequireDatabase().ExecuteAsync($"DELETE FROM devices WHERE id = {deviceId}"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task RepairOrder_GetsAGeneratedRepairNumber_FromTheSequence()
    {
        var (_, deviceId) = await SeedCustomerWithDeviceAsync();
        await using var context = fixture.RequireDatabase().CreateContext();
        var repair = RepairOrder.Receive(deviceId, "لا يعمل", await TestData.SeedStaffAsync(context), Now);
        context.RepairOrders.Add(repair);
        await context.SaveChangesAsync();

        Assert.Matches(@"^R-\d{6}$", repair.RepairNumber);
    }

    [PostgresFact]
    public async Task Customer_StaleEdit_IsRejectedByTheXminToken()
    {
        var (customerId, _) = await SeedCustomerWithDeviceAsync();
        var database = fixture.RequireDatabase();
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var a = await first.Customers.SingleAsync(c => c.Id == customerId);
        var b = await second.Customers.SingleAsync(c => c.Id == customerId);

        a.Update("اسم أول", a.Phone, null, null, null);
        await first.SaveChangesAsync();
        b.Update("اسم ثان", b.Phone, null, null, null);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task Device_StaleEdit_IsRejectedByTheXminToken()
    {
        var (_, deviceId) = await SeedCustomerWithDeviceAsync();
        var database = fixture.RequireDatabase();
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var a = await first.Devices.SingleAsync(d => d.Id == deviceId);
        var b = await second.Devices.SingleAsync(d => d.Id == deviceId);

        a.Update(a.Type, "HP", a.Model, null, null);
        await first.SaveChangesAsync();
        b.Update(b.Type, "Lenovo", b.Model, null, null);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
