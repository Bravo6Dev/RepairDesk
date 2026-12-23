using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class TechnicianServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private TechnicianService CreateService(TimeProvider? clock = null) => new(fixture.RequireDatabase().CreateContextFactory(), clock ?? TimeProvider.System);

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
    public async Task List_ReportsActiveAndCompletionsWithinTheTripoliMonth()
    {
        var service = CreateService(new TestClock(new DateTime(2026, 11, 30, 22, 0, 0, DateTimeKind.Utc)));
        var busy = await service.CreateAsync(Input("بسام"));
        var idle = await service.CreateAsync(Input("أنس"));
        var received = new DateTime(2026, 11, 29, 8, 0, 0, DateTimeKind.Utc);
        var monthStart = new DateTime(2026, 11, 30, 22, 0, 0, DateTimeKind.Utc);
        var nextMonth = new DateTime(2026, 12, 31, 22, 0, 0, DateTimeKind.Utc);

        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var staff = await TestData.SeedStaffAsync(context);
            var customer = Customer.Create("أحمد", "1", null, null, null, received);
            context.Customers.Add(customer);
            await context.SaveChangesAsync();
            foreach (var completedAt in new[] { monthStart.AddSeconds(-1), monthStart, nextMonth.AddSeconds(-1), nextMonth })
            {
                var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
                context.Devices.Add(device);
                await context.SaveChangesAsync();
                var repair = RepairOrder.Receive(device.Id, "لا يعمل", staff, received);
                repair.AssignTechnician(busy, received);
                repair.StartDiagnosis(staff, received);
                repair.RecordDiagnosis("عطل", 100m, received);
                repair.SendForApproval(staff, received);
                repair.ApproveEstimate(null, staff, received);
                repair.Complete(staff, completedAt);
                context.RepairOrders.Add(repair);
                if (completedAt == monthStart)
                {
                    var invoice = Invoice.Create(repair, 0m, nextMonth);
                    context.Invoices.Add(invoice);
                    repair.Deliver(invoice, staff, nextMonth);
                }
                await context.SaveChangesAsync();
            }

            foreach (var (assigned, cancelled) in new[] { (true, false), (true, true), (false, false) })
            {
                var device = Device.Create(customer.Id, DeviceType.Laptop, "Apple", "MacBook", null, null);
                context.Devices.Add(device);
                await context.SaveChangesAsync();
                var repair = RepairOrder.Receive(device.Id, "شاشة", staff, received);
                if (assigned) repair.AssignTechnician(busy, received);
                if (cancelled) repair.Cancel("طلب العميل", staff, monthStart);
                context.RepairOrders.Add(repair);
            }
            await context.SaveChangesAsync();
        }

        var workload = await service.GetWorkloadAsync(null);
        var list = workload.Items;

        Assert.Equal((2, 1, 2), (workload.TechnicianCount, workload.ActiveCount, workload.CompletedThisMonth));
        var busyItem = list.Single(x => x.Id == busy);
        Assert.Equal(6, busyItem.AssignedCount);
        Assert.Equal(1, busyItem.ActiveCount);
        Assert.Equal(2, busyItem.CompletedThisMonth);
        var idleItem = list.Single(x => x.Id == idle);
        Assert.Equal((0, 0, 0), (idleItem.AssignedCount, idleItem.ActiveCount, idleItem.CompletedThisMonth));
    }

    [PostgresFact]
    public async Task Overview_UsesAssignedOrdersAndElapsedTripoliWeekBuckets()
    {
        var today = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
        var service = CreateService(new TestClock(today));
        var technician = await service.CreateAsync(Input());
        var other = await service.CreateAsync(Input("آخر"));
        var received = today.AddDays(-32);
        var monthStart = new DateTime(2026, 11, 30, 22, 0, 0, DateTimeKind.Utc);
        var assigned = new List<(int Id, DateTime ReceivedAt)>();

        await using (var context = fixture.RequireDatabase().CreateContext())
        {
            var staff = await TestData.SeedStaffAsync(context);
            var customer = Customer.Create("أحمد", "1", null, null, null, received);
            context.Customers.Add(customer);
            await context.SaveChangesAsync();

            async Task<RepairOrder> ReceiveAsync(int owner, DateTime at)
            {
                var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
                context.Devices.Add(device);
                await context.SaveChangesAsync();
                var repair = RepairOrder.Receive(device.Id, "لا يعمل", staff, at);
                repair.AssignTechnician(owner, at);
                context.RepairOrders.Add(repair);
                await context.SaveChangesAsync();
                if (owner == technician) assigned.Add((repair.Id, at));
                return repair;
            }

            foreach (var completedAt in new[] { monthStart.AddSeconds(-1), monthStart, monthStart.AddDays(7).AddSeconds(-1),
                         monthStart.AddDays(7), monthStart.AddDays(21), monthStart.AddDays(28),
                         monthStart.AddDays(29), monthStart.AddDays(31) })
            {
                var repair = await ReceiveAsync(technician, received);
                repair.StartDiagnosis(staff, received);
                repair.RecordDiagnosis("عطل", 100m, received);
                repair.SendForApproval(staff, received);
                repair.ApproveEstimate(null, staff, received);
                repair.Complete(staff, completedAt);
                if (completedAt == monthStart)
                {
                    var invoice = Invoice.Create(repair, 0m, completedAt);
                    context.Invoices.Add(invoice);
                    repair.Deliver(invoice, staff, completedAt);
                }
                await context.SaveChangesAsync();
            }

            var cancelled = await ReceiveAsync(technician, received);
            cancelled.Cancel("طلب العميل", staff, received);
            var awaiting = await ReceiveAsync(technician, received.AddDays(1));
            awaiting.StartDiagnosis(staff, received.AddDays(1));
            awaiting.RecordDiagnosis("عطل", 100m, received.AddDays(1));
            awaiting.SendForApproval(staff, received.AddDays(1));
            await ReceiveAsync(technician, received.AddDays(1));
            await ReceiveAsync(other, received.AddDays(2));
            await ReceiveAsync(technician, received);
            await context.SaveChangesAsync();
        }

        var overview = await service.GetOverviewAsync(technician);
        Assert.Equal((await service.GetAsync(technician)), overview.Technician);
        Assert.Equal((3, 6, 1), (overview.ActiveCount, overview.CompletedThisMonth, overview.AwaitingApprovalCount));
        Assert.Equal([2, 1, 0, 1, 1], overview.Weeks.Select(week => week.Count));
        Assert.Equal([1, 8, 15, 22, 29], overview.Weeks.Select(week => week.Start.Day));
        Assert.Equal([7, 14, 21, 28, 29], overview.Weeks.Select(week => week.End.Day));
        Assert.Equal(assigned.OrderByDescending(order => order.ReceivedAt).ThenByDescending(order => order.Id).Select(order => order.Id),
            overview.Orders.Select(order => order.Id));
    }


    [PostgresFact]
    public async Task Workload_KeepsTeamTotalsWhenSearchMatchesNoTechnicians()
    {
        var service = CreateService();
        var busy = await service.CreateAsync(Input("بسام"));
        await service.CreateAsync(Input("أنس"));
        await AssignRepairAsync(busy);
        await AssignRepairAsync(busy);

        var workload = await service.GetWorkloadAsync("غير موجود");

        Assert.Empty(workload.Items);
        Assert.Equal((2, 2, 0), (workload.TechnicianCount, workload.ActiveCount, workload.CompletedThisMonth));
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
