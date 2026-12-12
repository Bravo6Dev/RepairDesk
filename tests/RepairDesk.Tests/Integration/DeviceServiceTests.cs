using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class DeviceServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private DeviceService CreateService() => new(fixture.RequireDatabase().CreateContextFactory());

    private CustomerService CreateCustomers() =>
        new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private static DeviceInput Laptop(string brand = "Dell") => new(DeviceType.Laptop, brand, "XPS 13", "SN-1", null);

    private Task<int> SeedCustomerAsync() =>
        CreateCustomers().CreateAsync(new CustomerInput("أحمد علي", "0912345678", null, null, null));

    private async Task ReceiveRepairAsync(int deviceId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        context.RepairOrders.Add(RepairOrder.Receive(deviceId, "لا يعمل", await TestData.SeedStaffAsync(context), DateTime.UtcNow));
        await context.SaveChangesAsync();
    }

    [PostgresFact]
    public async Task Add_StoresTheDeviceForTheCustomer()
    {
        var customerId = await SeedCustomerAsync();

        var id = await CreateService().AddAsync(customerId, Laptop());

        var device = await CreateService().GetAsync(id);
        Assert.Equal(customerId, device.CustomerId);
        Assert.Equal(DeviceType.Laptop, device.Type);
        Assert.Equal("SN-1", device.SerialNumber);
        Assert.Equal(0, device.RepairCount);
    }

    [PostgresFact]
    public async Task Add_ForAMissingCustomer_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(999999, Laptop()));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresTheory]
    [InlineData("", "XPS", "الماركة")]
    [InlineData("Dell", " ", "الموديل")]
    public async Task Add_ReportsMissingBrandOrModel_InArabic(string brand, string model, string fragment)
    {
        var customerId = await SeedCustomerAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().AddAsync(customerId, new DeviceInput(DeviceType.Laptop, brand, model, null, null)));

        Assert.Contains(fragment, ex.Message);
        Assert.Empty((await CreateCustomers().GetAsync(customerId)).Devices);
    }

    [PostgresFact]
    public async Task Update_ChangesDetails_AndRejectsAStaleVersion()
    {
        var customerId = await SeedCustomerAsync();
        var service = CreateService();
        var id = await service.AddAsync(customerId, Laptop());
        var stale = (await service.GetAsync(id)).Version;

        await service.UpdateAsync(id, Laptop("HP"), stale);
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(id, Laptop("Lenovo"), stale));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
        Assert.Equal("HP", (await service.GetAsync(id)).Brand);
    }

    [PostgresFact]
    public async Task Delete_RemovesADeviceWithoutRepairs()
    {
        var customerId = await SeedCustomerAsync();
        var service = CreateService();
        var id = await service.AddAsync(customerId, Laptop());

        await service.DeleteAsync(id, (await service.GetAsync(id)).Version);

        Assert.Empty((await CreateCustomers().GetAsync(customerId)).Devices);
    }

    [PostgresFact]
    public async Task Delete_IsRefused_ForADeviceWithRepairHistory()
    {
        var customerId = await SeedCustomerAsync();
        var service = CreateService();
        var id = await service.AddAsync(customerId, Laptop());
        await ReceiveRepairAsync(id);
        var device = await service.GetAsync(id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, device.Version));

        Assert.Equal(BusinessRuleCode.DeviceHasRepairs, ex.Code);
        Assert.Equal(1, (await service.GetAsync(id)).RepairCount);
    }

    [PostgresFact]
    public async Task Delete_WhenARepairIsReceivedConcurrently_IsStillRefusedByTheDatabaseRestrict()
    {
        var customerId = await SeedCustomerAsync();
        var id = await CreateService().AddAsync(customerId, Laptop());
        var version = (await CreateService().GetAsync(id)).Version;
        var database = fixture.RequireDatabase();

        var racing = new DeviceService(new SavingHookFactory(database, () => database.ExecuteAsync(
            $"INSERT INTO repair_orders (device_id, reported_issue, status, received_at, updated_at) " +
            $"VALUES ({id}, 'x', 'Received', now(), now())")));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => racing.DeleteAsync(id, version));

        Assert.Equal(BusinessRuleCode.DeviceHasRepairs, ex.Code);
        Assert.Equal(1, (await CreateService().GetAsync(id)).RepairCount);
    }

    [PostgresFact]
    public async Task Delete_OfAMissingDevice_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(424242, 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    private sealed class SavingHookFactory(TestDatabase database, Func<Task> beforeSave) : IDbContextFactory<RepairDbContext>
    {
        public RepairDbContext CreateDbContext()
        {
            var context = database.CreateContext();
            context.SavingChanges += (_, _) => beforeSave().GetAwaiter().GetResult();
            return context;
        }
    }
}
