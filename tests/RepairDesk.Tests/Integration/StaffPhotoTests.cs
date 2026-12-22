using RepairDesk.Business;
using SkiaSharp;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class StaffPhotoTests(PostgresFixture fixture) : IAsyncLifetime
{
    private const string Phone = "0910000001";
    private const string Password = "test-password";

    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null
        ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [PostgresFact]
    public async Task ProfileSave_PersistsPhotoAndNameTogetherAcrossSignIns()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, Password, Password);
        var original = await auth.GetProfileAsync(session);
        Assert.Null(original.Photo);

        var change = CreatePhoto(SKColors.CornflowerBlue);
        var saved = await auth.SaveProfileAsync(session, "سالم أحمد", change, original.Version);

        var fresh = await auth.GetProfileAsync(await auth.LoginAsync(Phone, Password));
        Assert.Equal("سالم أحمد", fresh.Session.DisplayName);
        Assert.Equal(saved.Version, fresh.Version);
        Assert.NotNull(fresh.Photo);
        Assert.Equal(change.GetPhotoBytes(), fresh.Photo);
    }

    [PostgresFact]
    public async Task ProfileSave_ReplacesRetainsAndRemovesTheSavedPhoto()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, Password, Password);
        var profile = await auth.GetProfileAsync(session);
        var photo = CreatePhoto(SKColors.CornflowerBlue);
        var saved = await auth.SaveProfileAsync(session, "سالم", photo, profile.Version);

        var renamed = await auth.SaveProfileAsync(session, "سالم أحمد", saved.Version);
        Assert.Equal(photo.GetPhotoBytes(), (await auth.GetProfileAsync(session)).Photo);

        var replacement = CreatePhoto(SKColors.Coral);
        var replaced = await auth.SaveProfileAsync(session, renamed.Session.DisplayName, replacement, renamed.Version);
        Assert.Equal(replacement.GetPhotoBytes(), (await auth.GetProfileAsync(session)).Photo);

        await auth.SaveProfileAsync(session, renamed.Session.DisplayName, ProfilePhotoChange.Remove, replaced.Version);
        Assert.Null((await auth.GetProfileAsync(session)).Photo);
    }

    [PostgresFact]
    public async Task ProfileSave_RejectsInvalidAndStaleEditsWithoutOverwritingThePhoto()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var first = await auth.CreateFirstAccountAsync("سالم", Phone, Password, Password);
        var second = await auth.LoginAsync(Phone, Password);
        var old = await auth.GetProfileAsync(second);
        var photo = CreatePhoto(SKColors.CornflowerBlue);
        var saved = await auth.SaveProfileAsync(first, "سالم أحمد", photo, old.Version);

        var stale = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.SaveProfileAsync(second, "اسم قديم", ProfilePhotoChange.Remove, old.Version));
        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, stale.Code);
        Assert.Contains("تم تعديل هذا السجل", stale.Message);

        var invalid = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.SaveProfileAsync(first, " ", ProfilePhotoChange.Remove, saved.Version));
        Assert.Equal("الاسم الكامل مطلوب.", invalid.Message);

        var fresh = await auth.GetProfileAsync(second);
        Assert.Equal(saved.Session, fresh.Session);
        Assert.Equal(saved.Version, fresh.Version);
        Assert.Equal(photo.GetPhotoBytes(), fresh.Photo);
    }

    [PostgresFact]
    public async Task ProfileSave_CommitsPhoneNameAndPhotoTogetherAfterPasswordVerification()
    {
        const string newPhone = "0920000002";
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, Password, Password);
        var original = await auth.GetProfileAsync(session);
        var photo = CreatePhoto(SKColors.Coral);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.SaveProfileAsync(session, "سالم أحمد", photo, original.Version, newPhone, "wrong-password"));
        Assert.Equal(BusinessRuleCode.IncorrectCurrentPassword, error.Code);
        Assert.Equal(original, await auth.GetProfileAsync(await auth.LoginAsync(Phone, Password)));

        await auth.SaveProfileAsync(session, "سالم أحمد", photo, original.Version, newPhone, Password);

        var fresh = await auth.GetProfileAsync(await auth.LoginAsync(newPhone, Password));
        Assert.Equal("سالم أحمد", fresh.Session.DisplayName);
        Assert.Equal(newPhone, fresh.PhoneNumber);
        Assert.Equal(photo.GetPhotoBytes(), fresh.Photo);
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(Phone, Password));
    }

    [PostgresFact]
    public async Task PendingPhoto_CanBeSavedAfterAnIndependentPasswordChange()
    {
        var auth = new AuthService(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);
        var session = await auth.CreateFirstAccountAsync("سالم", Phone, Password, Password);
        var original = await auth.GetProfileAsync(session);
        var photo = CreatePhoto(SKColors.Coral);
        var refreshedVersion = await auth.ChangePasswordAsync(session, Password, "new-password",
            "new-password", original.Version);

        Assert.Null((await auth.GetProfileAsync(session)).Photo);
        await auth.SaveProfileAsync(session, original.Session.DisplayName, photo, refreshedVersion);

        var fresh = await auth.GetProfileAsync(await auth.LoginAsync(Phone, "new-password"));
        Assert.Equal(photo.GetPhotoBytes(), fresh.Photo);
    }

    private static ProfilePhotoChange CreatePhoto(SKColor color)
    {
        using var bitmap = new SKBitmap(10, 20);
        bitmap.Erase(color);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = encoded.AsStream();
        return ProfilePhotoChange.FromImage(stream);
    }
}
