using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class StaffProfileTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [PostgresFact]
    public async Task ProfileSave_UpdatesOnlyTheSignedInAccountAndKeepsItsIdentity()
    {
        var database = fixture.RequireDatabase();
        var auth = new AuthService(database.CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", "0910000001", "pa55word", "pa55word");
        var createdAt = new DateTime(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);
        await using (var context = database.CreateContext())
        {
            context.StaffAccounts.Add(StaffAccount.Create("علي", "0920000002", "other-pass", createdAt));
            await context.SaveChangesAsync();
        }
        var other = await auth.LoginAsync("0920000002", "other-pass");

        var profile = await auth.GetProfileAsync(session);
        Assert.Equal(session, profile.Session);
        Assert.Equal("0910000001", profile.PhoneNumber);
        Assert.NotEqual(0u, profile.Version);
        Assert.Equal(createdAt, (await auth.GetProfileAsync(other)).CreatedAt);

        var saved = await auth.SaveProfileAsync(session, "  سالم أحمد  ", profile.Version);

        Assert.Equal(session.StaffAccountId, saved.Session.StaffAccountId);
        Assert.Equal("سالم أحمد", saved.Session.DisplayName);
        Assert.Equal(profile.CreatedAt, saved.CreatedAt);
        Assert.NotEqual(profile.Version, saved.Version);
        Assert.Equal(saved, await auth.GetProfileAsync(session));
        Assert.Equal(saved.Session, await auth.LoginAsync("0910000001", "pa55word"));
        Assert.Equal(other, (await auth.GetProfileAsync(other)).Session);
    }

    [PostgresTheory]
    [InlineData(null, "الاسم الكامل مطلوب.")]
    [InlineData("   ", "الاسم الكامل مطلوب.")]
    [InlineData("123456789012345678901234567890123456789012345678901", "الاسم الكامل يجب ألا يتجاوز 50 حرفًا.")]
    public async Task ProfileSave_RejectsInvalidNamesWithoutChangingTheProfile(string? name, string message)
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", "0910000001", "pa55word", "pa55word");
        var original = await auth.GetProfileAsync(session);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => auth.SaveProfileAsync(session, name, original.Version));

        Assert.Equal(message, error.Message);
        Assert.Equal(original, await auth.GetProfileAsync(session));
    }

    [PostgresFact]
    public async Task ProfileSave_ChangesTheNameOnExistingRepairHistory()
    {
        var database = fixture.RequireDatabase();
        var auth = new AuthService(database.CreateContextFactory(), TimeProvider.System);
        var repairs = new RepairService(database.CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", "0910000001", "pa55word", "pa55word");
        int deviceId;
        await using (var context = database.CreateContext())
        {
            var customer = Customer.Create("علي", "0920000002", null, null, null, DateTime.UtcNow);
            context.Customers.Add(customer);
            await context.SaveChangesAsync();
            var device = Device.Create(customer.Id, DeviceType.Laptop, "Dell", "XPS", null, null);
            context.Devices.Add(device);
            await context.SaveChangesAsync();
            deviceId = device.Id;
        }
        var repairId = await repairs.ReceiveAsync(deviceId, "لا يعمل", session.StaffAccountId);
        var original = Assert.Single((await repairs.GetAsync(repairId)).History);
        Assert.Equal("سالم", original.StaffDisplayName);

        var profile = await auth.GetProfileAsync(session);
        await auth.SaveProfileAsync(session, "سالم أحمد", profile.Version);

        var reopened = Assert.Single((await repairs.GetAsync(repairId)).History);
        Assert.Equal(original with { StaffDisplayName = "سالم أحمد" }, reopened);
    }

    [PostgresFact]
    public async Task ProfileSave_RejectsOneOfTwoCompetingSavesAndAcceptsAFreshEdit()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var first = await auth.CreateFirstAccountAsync("سالم", "0910000001", "pa55word", "pa55word");
        var second = await auth.LoginAsync("0910000001", "pa55word");
        var firstProfile = await auth.GetProfileAsync(first);
        var secondProfile = await auth.GetProfileAsync(second);

        var outcomes = await Task.WhenAll(
            TrySaveAsync(firstProfile, "سالم أحمد"),
            TrySaveAsync(secondProfile, "سالم محمد"));

        var winner = Assert.Single(outcomes.OfType<StaffProfile>());
        var latest = await auth.GetProfileAsync(second);
        Assert.Equal(winner, latest);
        var stale = await Assert.ThrowsAsync<BusinessRuleException>(
            () => auth.SaveProfileAsync(second, "اسم قديم", secondProfile.Version));
        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, stale.Code);
        Assert.Equal(winner, await auth.GetProfileAsync(second));

        var maximumLengthName = new string('س', 50);
        var saved = await auth.SaveProfileAsync(latest.Session, maximumLengthName, latest.Version);
        Assert.Equal(maximumLengthName, saved.Session.DisplayName);

        async Task<StaffProfile?> TrySaveAsync(StaffProfile profile, string name)
        {
            try
            {
                return await auth.SaveProfileAsync(profile.Session, name, profile.Version);
            }
            catch (BusinessRuleException ex) when (ex.Code == BusinessRuleCode.ConcurrencyConflict)
            {
                return null;
            }
        }
    }
}
