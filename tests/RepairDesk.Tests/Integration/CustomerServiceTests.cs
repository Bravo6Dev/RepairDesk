using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CustomerServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private CustomerService CreateService() =>
        new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private DeviceService CreateDeviceService() =>
        new(fixture.RequireDatabase().CreateContextFactory());

    private static CustomerInput Input(string name = "أحمد علي", string phone = "0912345678") =>
        new(name, phone, null, null, null);

    [PostgresFact]
    public async Task Create_StoresTheCustomer_WithAServerSideUtcTimestamp()
    {
        var before = DateTime.UtcNow;

        var id = await CreateService().CreateAsync(new CustomerInput(" أحمد علي ", "0912345678", "a@b.ly", "طرابلس", "ملاحظة"));

        var detail = await CreateService().GetAsync(id);
        Assert.Equal("أحمد علي", detail.FullName);
        Assert.Equal("a@b.ly", detail.Email);
        Assert.InRange(detail.CreatedAt, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        Assert.Equal(DateTimeKind.Utc, detail.CreatedAt.Kind);
        Assert.Empty(detail.Devices);
    }

    [PostgresTheory]
    [InlineData("", "1", "اسم العميل")]
    [InlineData("أحمد", " ", "رقم الهاتف")]
    public async Task Create_ReportsMissingRequiredFields_InArabic(string name, string phone, string expectedFragment)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(Input(name, phone)));

        Assert.Contains(expectedFragment, ex.Message);
        Assert.Empty(await CreateService().SearchAsync(null));
    }

    [PostgresFact]
    public async Task Search_FindsByNamePhoneOrDeviceSerial_IgnoringCase_AndEscapesWildcards()
    {
        var service = CreateService();
        var ahmed = await service.CreateAsync(Input("Ahmed Ali", "0911111111"));
        var sara = await service.CreateAsync(Input("Sara Omar", "0922222222"));
        await CreateDeviceService().AddAsync(sara, new DeviceInput(DeviceType.Laptop, "Dell", "XPS", "SN-ABC-1", null));

        Assert.Equal([ahmed], (await service.SearchAsync("ahMED")).Select(x => x.Id));
        Assert.Equal([sara], (await service.SearchAsync("0922")).Select(x => x.Id));
        Assert.Equal([sara], (await service.SearchAsync("sn-abc")).Select(x => x.Id));
        Assert.Empty(await service.SearchAsync("%"));
        Assert.Empty(await service.SearchAsync("_"));
        Assert.Equal(2, (await service.SearchAsync("  ")).Count);
    }

    [PostgresFact]
    public async Task Search_ReturnsDeviceCounts_OrderedByName()
    {
        var service = CreateService();
        var b = await service.CreateAsync(Input("بسام"));
        var a = await service.CreateAsync(Input("أنس"));
        await CreateDeviceService().AddAsync(b, new DeviceInput(DeviceType.Desktop, "HP", "Elite", null, null));

        var list = await service.SearchAsync(null);

        Assert.Equal([a, b], list.Select(x => x.Id));
        Assert.Equal([0, 1], list.Select(x => x.DeviceCount));
    }

    [PostgresFact]
    public async Task ListAndDetail_CarryTheVersionTheUserSaw_ForCustomersAndDevices()
    {
        var service = CreateService();
        var devices = CreateDeviceService();
        var id = await service.CreateAsync(Input());
        var deviceId = await devices.AddAsync(id, new DeviceInput(DeviceType.Laptop, "Dell", "XPS", null, null));

        var listed = Assert.Single(await service.SearchAsync(null));
        var detail = await service.GetAsync(id);

        Assert.Equal(detail.Version, listed.Version);
        Assert.Equal((await devices.GetAsync(deviceId)).Version, Assert.Single(detail.Devices).Version);
    }

    [PostgresFact]
    public async Task Update_ChangesDetails()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var current = await service.GetAsync(id);

        await service.UpdateAsync(id, new CustomerInput("محمد", "0933333333", null, null, null), current.Version);

        var updated = await service.GetAsync(id);
        Assert.Equal("محمد", updated.FullName);
        Assert.Equal("0933333333", updated.Phone);
        Assert.NotEqual(current.Version, updated.Version);
    }

    [PostgresFact]
    public async Task Update_WithAStaleVersion_IsRejectedWithAConflict_AndKeepsTheOtherEdit()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var stale = (await service.GetAsync(id)).Version;
        await service.UpdateAsync(id, Input("الأول"), stale);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(id, Input("الثاني"), stale));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
        Assert.Equal("الأول", (await service.GetAsync(id)).FullName);
    }

    [PostgresFact]
    public async Task Update_OfAMissingCustomer_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().UpdateAsync(12345, Input(), 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresFact]
    public async Task Delete_RemovesACustomerWithoutDevices()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());

        await service.DeleteAsync(id, (await service.GetAsync(id)).Version);

        Assert.Empty(await service.SearchAsync(null));
    }

    [PostgresFact]
    public async Task Delete_IsRefused_WhileTheCustomerStillHasDevices_ThenAllowedAfterTheyAreDeleted()
    {
        var service = CreateService();
        var devices = CreateDeviceService();
        var id = await service.CreateAsync(Input());
        var deviceId = await devices.AddAsync(id, new DeviceInput(DeviceType.Laptop, "Dell", "XPS", null, null));

        var version = (await service.GetAsync(id)).Version;
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, version));
        Assert.Equal(BusinessRuleCode.CustomerHasDevices, ex.Code);
        Assert.Single(await service.SearchAsync(null));

        await devices.DeleteAsync(deviceId, (await devices.GetAsync(deviceId)).Version);
        await service.DeleteAsync(id, (await service.GetAsync(id)).Version);
        Assert.Empty(await service.SearchAsync(null));
    }

    [PostgresFact]
    public async Task Delete_WhenADeviceIsAddedConcurrently_IsStillRefusedByTheDatabaseRestrict()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var version = (await service.GetAsync(id)).Version;

        // Simulate the race: the service's "no devices" check passed, then a device appears before the DELETE.
        var racing = new CustomerService(
            new InterceptingFactory(fixture.RequireDatabase(), async () =>
                await fixture.RequireDatabase().ExecuteAsync(
                    $"INSERT INTO devices (customer_id, type, brand, model) VALUES ({id}, 'Laptop', 'Dell', 'XPS')")),
            TimeProvider.System);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => racing.DeleteAsync(id, version));

        Assert.Equal(BusinessRuleCode.CustomerHasDevices, ex.Code);
        Assert.Single(await service.SearchAsync(null));
    }

    [PostgresFact]
    public async Task Delete_OfAMissingCustomer_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(12345, 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresFact]
    public async Task Get_ShowsEachDevice_WithItsRepairHistory_NewestFirst()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var deviceId = await CreateDeviceService().AddAsync(id, new DeviceInput(DeviceType.Laptop, "Dell", "XPS", "SN-1", null));
        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var staffId = await TestData.SeedStaffAsync(context);
            var first = RepairOrder.Receive(deviceId, "لا يعمل", staffId, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            first.Cancel("اختبار", staffId, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)); // one active repair per device
            context.RepairOrders.Add(first);
            await context.SaveChangesAsync();
            context.RepairOrders.Add(RepairOrder.Receive(deviceId, "شاشة مكسورة", staffId, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)));
            await context.SaveChangesAsync();
        }

        var detail = await service.GetAsync(id);

        var device = Assert.Single(detail.Devices);
        Assert.Equal(2, device.Repairs.Count);
        Assert.Equal(["شاشة مكسورة", "لا يعمل"], device.Repairs.Select(r => r.ReportedIssue));
        Assert.All(device.Repairs, r => Assert.Matches(@"^R-\d{6}$", r.RepairNumber));
        Assert.True(string.CompareOrdinal(device.Repairs[0].RepairNumber, device.Repairs[1].RepairNumber) > 0);
        Assert.Equal([RepairStatus.Received, RepairStatus.Cancelled], device.Repairs.Select(r => r.Status));
    }

    private sealed class InterceptingFactory(TestDatabase database, Func<Task> beforeSave) : IDbContextFactory<RepairDesk.DataAccess.RepairDbContext>
    {
        public RepairDesk.DataAccess.RepairDbContext CreateDbContext()
        {
            var context = database.CreateContext();
            context.SavingChanges += (_, _) => beforeSave().GetAwaiter().GetResult();
            return context;
        }
    }
}
