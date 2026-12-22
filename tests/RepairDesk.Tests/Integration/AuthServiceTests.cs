using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class AuthServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.ServerConnectionString is null ? Task.CompletedTask : fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private AuthService CreateService() =>
        new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    [PostgresFact]
    public async Task HasAnyAccount_IsFalseUntilTheFirstAccountIsCreated()
    {
        var service = CreateService();
        Assert.False(await service.HasAnyAccountAsync());

        await service.CreateFirstAccountAsync("admin", "0910000001", "pa55word", "pa55word");

        Assert.True(await service.HasAnyAccountAsync());
    }

    [PostgresFact]
    public async Task CreateFirstAccount_StoresASaltedHash_NotThePassword()
    {
        var service = CreateService();

        var session = await service.CreateFirstAccountAsync("Admin", "0910000001", "pa55word", "pa55word");

        Assert.Equal("Admin", session.DisplayName);
        await using var context = fixture.RequireDatabase().CreateContext();
        var stored = await context.StaffAccounts.AsNoTracking().SingleAsync();
        Assert.Equal(session.StaffAccountId, stored.Id);
        Assert.Equal(32, stored.PasswordHash.Length);
        Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes("pa55word"), stored.PasswordHash);
        Assert.True(stored.VerifyPassword("pa55word"));
    }

    [PostgresFact]
    public async Task CreateFirstAccount_IsRejected_WhenAnAccountAlreadyExists()
    {
        var service = CreateService();
        await service.CreateFirstAccountAsync("admin", "0910000001", "pa55word", "pa55word");

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.CreateFirstAccountAsync("second", "0910000001", "pa55word", "pa55word"));

        Assert.Contains("حساب", ex.Message);
        Assert.Equal(BusinessRuleCode.AccountAlreadyExists, ex.Code);
        Assert.Equal(1, await fixture.RequireDatabase().CreateContext().StaffAccounts.CountAsync());
    }

    [PostgresFact]
    public async Task CreateFirstAccount_ValidatesInputWithArabicMessages()
    {
        var service = CreateService();

        var blank = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateFirstAccountAsync(" ", "0910000001", "pa55word", "pa55word"));
        var shortPassword = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateFirstAccountAsync("admin", "0910000001", "123", "123"));
        var mismatch = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateFirstAccountAsync("admin", "0910000001", "pa55word", "pa55wor"));

        Assert.Contains("الاسم الكامل", blank.Message);
        Assert.Contains("كلمة المرور", shortPassword.Message);
        Assert.Contains("غير متطابقتين", mismatch.Message);
        Assert.False(await service.HasAnyAccountAsync());
    }

    [PostgresFact]
    public async Task CreateFirstAccount_ConcurrentSetupsWithDifferentPhoneNumbers_CreateExactlyOneAccount()
    {
        const int attempts = 8;
        var service = CreateService();
        using var barrier = new Barrier(attempts);

        var tasks = Enumerable.Range(0, attempts).Select(i => Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                await service.CreateFirstAccountAsync($"user{i}", $"091000000{i}", "pa55word", "pa55word");
                return (Exception?)null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        })).ToArray();
        var outcomes = await Task.WhenAll(tasks);

        Assert.Equal(1, outcomes.Count(e => e is null));
        Assert.All(outcomes.Where(e => e is not null), e => Assert.IsType<BusinessRuleException>(e));
        Assert.All(outcomes.OfType<BusinessRuleException>(), e => Assert.Equal(BusinessRuleCode.AccountAlreadyExists, e.Code));
        await using var context = fixture.RequireDatabase().CreateContext();
        Assert.Equal(1, await context.StaffAccounts.CountAsync());
    }

    [PostgresFact]
    public async Task CreateFirstAccount_RejectsAnExcessivelyLongPassword()
    {
        var tooLong = new string('x', 257);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService().CreateFirstAccountAsync("admin", "0910000001", tooLong, tooLong));
    }

    [PostgresFact]
    public async Task Login_Succeeds_WithCorrectCredentials_NormalizingArabicDigits()
    {
        var service = CreateService();
        var created = await service.CreateFirstAccountAsync("admin", "0910000001", "pa55word", "pa55word");

        var session = await service.LoginAsync(" ٠٩١٠٠٠٠٠٠١ ", "pa55word");

        Assert.Equal(created.StaffAccountId, session.StaffAccountId);
    }

    [PostgresFact]
    public async Task Login_GivesTheSameArabicError_ForWrongPasswordAndUnknownUser()
    {
        var service = CreateService();
        await service.CreateFirstAccountAsync("admin", "0910000001", "pa55word", "pa55word");

        var wrongPassword = await Assert.ThrowsAsync<BusinessRuleException>(() => service.LoginAsync("0910000001", "nope-nope"));
        var unknownUser = await Assert.ThrowsAsync<BusinessRuleException>(() => service.LoginAsync("0920000001", "pa55word"));

        Assert.Equal(wrongPassword.Message, unknownUser.Message);
        Assert.Contains("غير صحيحة", wrongPassword.Message);
    }

    [PostgresFact]
    public async Task Database_RejectsDuplicateNormalizedPhoneNumbers_ByUniqueIndex()
    {
        var database = fixture.RequireDatabase();
        await using (var context = database.CreateContext())
        {
            context.StaffAccounts.Add(StaffAccount.Create("admin", "0910000001", "pa55word", DateTime.UtcNow));
            await context.SaveChangesAsync();
        }

        await using var duplicate = database.CreateContext();
        duplicate.StaffAccounts.Add(StaffAccount.Create("Other", "٠٩١٠٠٠٠٠٠١", "other-pass", DateTime.UtcNow));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal(RepairDesk.DataAccess.ConstraintNames.StaffAccountPhoneNumberUnique, pg.ConstraintName);
    }

    [PostgresFact]
    public async Task StaffAccount_XminConcurrencyToken_IsPopulatedByPostgres()
    {
        var database = fixture.RequireDatabase();
        await using var context = database.CreateContext();
        var account = StaffAccount.Create("admin", "0910000001", "pa55word", DateTime.UtcNow);
        context.StaffAccounts.Add(account);
        await context.SaveChangesAsync();

        Assert.NotEqual(0u, context.Entry(account).Property<uint>("xmin").CurrentValue);
    }
}
