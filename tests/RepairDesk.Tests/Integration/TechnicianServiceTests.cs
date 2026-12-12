using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class TechnicianServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private TechnicianService CreateService() => new(fixture.RequireDatabase().CreateContextFactory());

    private static TechnicianInput Input(string name = "خالد سالم", string phone = "0912345678", string specialization = "لابتوب") =>
        new(name, phone, specialization);

    private async Task AssignRepairAsync(int technicianId)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var now = DateTime.UtcNow;
        var customer = Customer.Create("أحمد", "1", null, null, null, now);
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
        context.Devices.Add(device);
        await context.SaveChangesAsync();
        var repair = RepairOrder.Receive(device.Id, "لا يعمل", await TestData.SeedStaffAsync(context), now);
        repair.AssignTechnician(technicianId, now);
        context.RepairOrders.Add(repair);
        await context.SaveChangesAsync();
    }

    [PostgresFact]
    public async Task Create_StoresTheTechnician_TrimmingInput()
    {
        var service = CreateService();

        var id = await service.CreateAsync(Input(" خالد سالم ", " 0912345678 ", " شبكات "));

        var detail = await service.GetAsync(id);
        Assert.Equal("خالد سالم", detail.FullName);
        Assert.Equal("0912345678", detail.Phone);
        Assert.Equal("شبكات", detail.Specialization);
    }

    [PostgresTheory]
    [InlineData("", "1", "س", "اسم الفني")]
    [InlineData("خالد", " ", "س", "رقم الهاتف")]
    [InlineData("خالد", "1", " ", "التخصص")]
    public async Task Create_ReportsMissingRequiredFields_InArabic(string name, string phone, string specialization, string fragment)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(Input(name, phone, specialization)));

        Assert.Contains(fragment, ex.Message);
        Assert.Empty(await CreateService().ListAsync(null));
    }

    [PostgresFact]
    public async Task List_IsOrderedByName_AndCountsAssignedRepairs()
    {
        var service = CreateService();
        var b = await service.CreateAsync(Input("بسام"));
        var a = await service.CreateAsync(Input("أنس"));
        await AssignRepairAsync(b);
        await AssignRepairAsync(b);

        var list = await service.ListAsync(null);

        Assert.Equal([a, b], list.Select(x => x.Id));
        Assert.Equal([0, 2], list.Select(x => x.AssignedCount));
    }

    [PostgresFact]
    public async Task List_ReportsActiveCompletedAndAverageDuration_FromRealRepairs()
    {
        var service = CreateService();
        var busy = await service.CreateAsync(Input("بسام"));
        var idle = await service.CreateAsync(Input("أنس"));
        var received = new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var staff = await TestData.SeedStaffAsync(context);
            var customer = Customer.Create("أحمد", "1", null, null, null, received);
            context.Customers.Add(customer);
            await context.SaveChangesAsync();
            foreach (var (serial, hours) in new[] { ("a", 24), ("b", 48) })
            {
                var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", serial, null);
                context.Devices.Add(device);
                await context.SaveChangesAsync();
                var repair = RepairOrder.Receive(device.Id, "لا يعمل", staff, received);
                repair.AssignTechnician(busy, received);
                repair.StartDiagnosis(staff, received);
                repair.RecordDiagnosis("عطل", 100m, received);
                repair.SendForApproval(staff, received);
                repair.ApproveEstimate(100m, null, staff, received);
                repair.Complete(staff, received.AddHours(hours));
                context.RepairOrders.Add(repair);
                await context.SaveChangesAsync();
            }

            var openDevice = Device.Create(customer.Id, DeviceType.Laptop, "Apple", "MacBook", "c", null);
            context.Devices.Add(openDevice);
            await context.SaveChangesAsync();
            var open = RepairOrder.Receive(openDevice.Id, "شاشة", staff, received);
            open.AssignTechnician(busy, received);
            context.RepairOrders.Add(open);
            await context.SaveChangesAsync();
        }

        var list = await service.ListAsync(null);

        var busyItem = list.Single(x => x.Id == busy);
        Assert.Equal(3, busyItem.AssignedCount);
        Assert.Equal(1, busyItem.ActiveCount);
        Assert.Equal(2, busyItem.CompletedCount);
        Assert.Equal(TimeSpan.FromHours(36), busyItem.AverageDuration);
        var idleItem = list.Single(x => x.Id == idle);
        Assert.Equal((0, 0, 0), (idleItem.AssignedCount, idleItem.ActiveCount, idleItem.CompletedCount));
        Assert.Null(idleItem.AverageDuration);
    }

    [PostgresFact]
    public async Task List_FiltersByNamePhoneOrSpecialization_IgnoringCase_AndEscapesWildcards()
    {
        var service = CreateService();
        var ahmed = await service.CreateAsync(Input("Ahmed", "0911111111", "Laptops"));
        var sara = await service.CreateAsync(Input("Sara", "0922222222", "Printers"));

        Assert.Equal([ahmed], (await service.ListAsync("ahMED")).Select(x => x.Id));
        Assert.Equal([sara], (await service.ListAsync("0922")).Select(x => x.Id));
        Assert.Equal([sara], (await service.ListAsync("print")).Select(x => x.Id));
        Assert.Empty(await service.ListAsync("%"));
        Assert.Equal(2, (await service.ListAsync("  ")).Count);
    }

    [PostgresFact]
    public async Task ListAndDetail_CarryTheVersionTheUserSaw()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());

        Assert.Equal((await service.GetAsync(id)).Version, Assert.Single(await service.ListAsync(null)).Version);
    }

    [PostgresFact]
    public async Task Get_OfAMissingTechnician_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().GetAsync(12345));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresFact]
    public async Task Update_ChangesDetails()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var current = await service.GetAsync(id);

        await service.UpdateAsync(id, Input("سالم", "0933333333", "طابعات"), current.Version);

        var updated = await service.GetAsync(id);
        Assert.Equal("سالم", updated.FullName);
        Assert.Equal("طابعات", updated.Specialization);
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
    public async Task Update_WithInvalidInput_IsRejected_AndChangesNothing()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var current = await service.GetAsync(id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(id, Input("سالم", "1", " "), current.Version));

        Assert.Equal("خالد سالم", (await service.GetAsync(id)).FullName);
    }

    [PostgresFact]
    public async Task Update_OfAMissingTechnician_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().UpdateAsync(12345, Input(), 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresFact]
    public async Task Delete_RemovesATechnicianWithoutRepairs()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());

        await service.DeleteAsync(id, (await service.GetAsync(id)).Version);

        Assert.Empty(await service.ListAsync(null));
    }

    [PostgresFact]
    public async Task Delete_IsRefused_ForATechnicianWithRepairs()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        await AssignRepairAsync(id);

        var version = (await service.GetAsync(id)).Version;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, version));

        Assert.Equal(BusinessRuleCode.TechnicianHasRepairs, ex.Code);
        Assert.Single(await service.ListAsync(null));
    }

    [PostgresFact]
    public async Task Delete_WithAStaleVersion_IsRejectedWithAConflict()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input());
        var stale = (await service.GetAsync(id)).Version;
        await service.UpdateAsync(id, Input("جديد"), stale);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, stale));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
        Assert.Single(await service.ListAsync(null));
    }

    [PostgresFact]
    public async Task Delete_OfAMissingTechnician_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(12345, 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }
}
