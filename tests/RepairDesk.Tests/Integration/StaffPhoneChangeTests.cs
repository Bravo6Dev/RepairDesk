using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class StaffPhoneChangeTests(PostgresFixture fixture) : IAsyncLifetime
{
    private const string OldPhone = "0910000001";
    private const string NewPhone = "0940000003";
    private const string Password = "pa55word";

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [PostgresTheory]
    [InlineData(NewPhone)]
    [InlineData(" ٠٩٤٠٠٠٠٠٠٣ ")]
    public async Task ProfileSave_ChangesTheNameAndSignInPhoneTogether(string phone)
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", OldPhone, Password, Password);
        var original = await auth.GetProfileAsync(session);

        var saved = await auth.SaveProfileAsync(session, "سالم أحمد", original.Version, phone, Password);

        Assert.Equal(session.StaffAccountId, saved.Session.StaffAccountId);
        Assert.Equal("سالم أحمد", saved.Session.DisplayName);
        Assert.Equal(NewPhone, saved.PhoneNumber);
        Assert.Equal(original.CreatedAt, saved.CreatedAt);
        Assert.NotEqual(original.Version, saved.Version);
        Assert.Equal(saved, await auth.GetProfileAsync(session));
        Assert.Equal(saved.Session, await auth.LoginAsync(NewPhone, Password));
        Assert.Equal(saved.Session, await auth.LoginAsync("٠٩٤٠٠٠٠٠٠٣", Password));
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(OldPhone, Password));
    }

    [PostgresFact]
    public async Task ProfileSave_EquivalentPhoneDoesNotRequireAPassword()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", OldPhone, Password, Password);
        var original = await auth.GetProfileAsync(session);
        const string equivalentPhone = " ٠٩١٠٠٠٠٠٠١ ";

        Assert.False(original.RequiresCurrentPassword(equivalentPhone));
        Assert.True(original.RequiresCurrentPassword(NewPhone));
        var saved = await auth.SaveProfileAsync(session, "سالم أحمد", original.Version, equivalentPhone, null);

        Assert.Equal(OldPhone, saved.PhoneNumber);
        Assert.Equal("سالم أحمد", saved.Session.DisplayName);
        Assert.Equal(saved.Session, await auth.LoginAsync(OldPhone, Password));
    }

    [PostgresTheory]
    [InlineData(NewPhone, null, "كلمة المرور الحالية غير صحيحة.")]
    [InlineData(NewPhone, "wrong-password", "كلمة المرور الحالية غير صحيحة.")]
    [InlineData("0950000003", Password, "أدخل رقم هاتف ليبيًا من 10 أرقام يبدأ بـ 091 أو 092 أو 093 أو 094.")]
    [InlineData("09400000031", Password, "أدخل رقم هاتف ليبيًا من 10 أرقام يبدأ بـ 091 أو 092 أو 093 أو 094.")]
    public async Task ProfileSave_RejectsInvalidInputWithoutChangingTheProfile(string phone, string? password, string message)
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", OldPhone, Password, Password);
        var original = await auth.GetProfileAsync(session);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => auth.SaveProfileAsync(session, "سالم أحمد", original.Version, phone, password));

        Assert.Equal(message, error.Message);
        Assert.Equal(original, await auth.GetProfileAsync(session));
        Assert.Equal(session, await auth.LoginAsync(OldPhone, Password));
    }

    [PostgresFact]
    public async Task ProfileSave_OnlyOneAccountCanClaimACompetingPhoneNumber()
    {
        const string otherPhone = "0920000002";
        var database = fixture.RequireDatabase();
        var auth = new AuthService(database.CreateContextFactory(), TimeProvider.System);
        var first = await auth.CreateFirstAccountAsync("سالم", OldPhone, Password, Password);
        await using (var context = database.CreateContext())
        {
            context.StaffAccounts.Add(StaffAccount.Create("علي", otherPhone, Password, DateTime.UtcNow));
            await context.SaveChangesAsync();
        }
        var second = await auth.LoginAsync(otherPhone, Password);
        var originals = new[] { await auth.GetProfileAsync(first), await auth.GetProfileAsync(second) };

        var results = await Task.WhenAll(originals.Select(ClaimPhoneAsync));

        var winner = Assert.Single(results.OfType<StaffProfile>());
        Assert.Equal(NewPhone, winner.PhoneNumber);
        Assert.Equal(winner.Session, await auth.LoginAsync(NewPhone, Password));
        var loser = Assert.Single(originals, profile => profile.Session.StaffAccountId != winner.Session.StaffAccountId);
        Assert.Equal(loser, await auth.GetProfileAsync(loser.Session));
        Assert.Equal(loser.Session, await auth.LoginAsync(loser.PhoneNumber, Password));

        async Task<StaffProfile?> ClaimPhoneAsync(StaffProfile profile)
        {
            try
            {
                return await auth.SaveProfileAsync(profile.Session, profile.Session.DisplayName + " أحمد",
                    profile.Version, NewPhone, Password);
            }
            catch (BusinessRuleException error) when (error.Code == BusinessRuleCode.PhoneNumberTaken)
            {
                Assert.Equal("رقم الهاتف مستخدم مسبقًا.", error.Message);
                return null;
            }
        }
    }

    [PostgresFact]
    public async Task ProfileSave_RejectsAStalePhoneChangeWithoutOverwritingTheLatestProfile()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", OldPhone, Password, Password);
        var secondSession = await auth.LoginAsync(OldPhone, Password);
        var original = await auth.GetProfileAsync(secondSession);
        var latest = await auth.SaveProfileAsync(session, "سالم أحمد", original.Version);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => auth.SaveProfileAsync(secondSession, "اسم قديم", original.Version, NewPhone, Password));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, error.Code);
        Assert.Equal("تم تعديل هذا السجل من مستخدم آخر. تم تحديث البيانات المعروضة، راجعها ثم أعد المحاولة.", error.Message);
        Assert.Equal(latest, await auth.GetProfileAsync(secondSession));
        Assert.Equal(latest.Session, await auth.LoginAsync(OldPhone, Password));
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(NewPhone, Password));
    }
}
