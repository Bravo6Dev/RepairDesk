using RepairDesk.Business;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class StaffPasswordTests(PostgresFixture fixture) : IAsyncLifetime
{
    private const string Phone = "0910000001";
    private const string CurrentPassword = "old-password";
    private const string NewPassword = "new-password";

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [PostgresTheory]
    [InlineData(6)]
    [InlineData(256)]
    public async Task PasswordChange_RotatesCredentialsAndKeepsTheStaffSessionUsable(int passwordLength)
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, CurrentPassword, CurrentPassword);
        var original = await auth.GetProfileAsync(session);

        var newPassword = new string('ج', passwordLength);
        var version = await auth.ChangePasswordAsync(session, CurrentPassword, newPassword, newPassword, original.Version);

        Assert.NotEqual(original.Version, version);
        Assert.Equal(original with { Version = version }, await auth.GetProfileAsync(session));
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(Phone, CurrentPassword));
        Assert.Equal(session, await auth.LoginAsync(Phone, newPassword));

        var stale = await Assert.ThrowsAsync<BusinessRuleException>(
            () => auth.SaveProfileAsync(session, "اسم قديم", original.Version));
        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, stale.Code);

        var saved = await auth.SaveProfileAsync(session, "سالم أحمد", version);
        Assert.Equal("سالم أحمد", saved.Session.DisplayName);
        Assert.Equal(saved.Session, await auth.LoginAsync(Phone, newPassword));
    }

    [PostgresTheory]
    [InlineData("incorrect", 12, true, "كلمة المرور الحالية غير صحيحة.")]
    [InlineData(CurrentPassword, 12, false, "كلمتا المرور غير متطابقتين.")]
    [InlineData(CurrentPassword, 0, true, "كلمة المرور يجب أن تكون بين 6 و256 حرفًا.")]
    [InlineData(CurrentPassword, 5, true, "كلمة المرور يجب أن تكون بين 6 و256 حرفًا.")]
    [InlineData(CurrentPassword, 257, true, "كلمة المرور يجب أن تكون بين 6 و256 حرفًا.")]
    public async Task PasswordChange_RejectsInvalidInputWithoutWriting(
        string enteredPassword, int passwordLength, bool confirm, string expectedMessage)
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, CurrentPassword, CurrentPassword);
        var original = await auth.GetProfileAsync(session);
        var newPassword = new string('ن', passwordLength);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.ChangePasswordAsync(
            session, enteredPassword, newPassword, confirm ? newPassword : "different", original.Version));

        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(original, await auth.GetProfileAsync(session));
        Assert.Equal(session, await auth.LoginAsync(Phone, CurrentPassword));
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(Phone, newPassword));
    }

    [PostgresFact]
    public async Task PasswordChange_RejectsReuseWithoutWriting()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, CurrentPassword, CurrentPassword);
        var original = await auth.GetProfileAsync(session);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.ChangePasswordAsync(
            session, CurrentPassword, CurrentPassword, CurrentPassword, original.Version));

        Assert.Equal("يجب أن تختلف كلمة المرور الجديدة عن كلمة المرور الحالية.", error.Message);
        Assert.Equal(original, await auth.GetProfileAsync(session));
        Assert.Equal(session, await auth.LoginAsync(Phone, CurrentPassword));
    }

    [PostgresFact]
    public async Task PasswordChange_AndCompetingProfileSaveCannotBothUseTheSameVersion()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, CurrentPassword, CurrentPassword);
        var otherSession = await auth.LoginAsync(Phone, CurrentPassword);
        var original = await auth.GetProfileAsync(session);
        const string revisedName = "سالم أحمد";

        var rotate = Record.ExceptionAsync(() => auth.ChangePasswordAsync(
            session, CurrentPassword, NewPassword, NewPassword, original.Version));
        var rename = Record.ExceptionAsync(() => auth.SaveProfileAsync(otherSession, revisedName, original.Version));
        var outcomes = await Task.WhenAll(rotate, rename);

        var failure = Assert.IsType<BusinessRuleException>(Assert.Single(outcomes.OfType<Exception>()));
        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, failure.Code);
        var passwordChanged = await rotate is null;
        var activePassword = passwordChanged ? NewPassword : CurrentPassword;
        var rejectedPassword = passwordChanged ? CurrentPassword : NewPassword;
        var signedIn = await auth.LoginAsync(Phone, activePassword);
        Assert.Equal(passwordChanged ? session.DisplayName : revisedName, signedIn.DisplayName);
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(Phone, rejectedPassword));
    }
}
