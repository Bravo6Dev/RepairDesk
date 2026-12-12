using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;
using RepairDesk.DataAccess.Security;

namespace RepairDesk.Business;

public class AuthService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    private const long FirstAccountLockKey = 0x5245504149524445; // arbitrary app-specific advisory lock id

    // Verified against when the username is unknown, so response time does not reveal which usernames exist.
    private static readonly PasswordHashResult DummyHash = PasswordHasher.Hash("dummy-password");

    public async Task<bool> HasAnyAccountAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.StaffAccounts.AnyAsync(cancellationToken);
    }

    public async Task<StaffSession> CreateFirstAccountAsync(
        string username, string password, string passwordConfirmation, CancellationToken cancellationToken = default)
    {
        var normalized = StaffAccount.NormalizeUsername(username);
        if (normalized.Length == 0)
        {
            throw new BusinessRuleException(Messages.UsernameRequired);
        }

        if (normalized.Length > StaffAccount.MaxUsernameLength)
        {
            throw new BusinessRuleException(Messages.UsernameTooLong);
        }

        if (password is null || password.Length < StaffAccount.MinPasswordLength || password.Length > StaffAccount.MaxPasswordLength)
        {
            throw new BusinessRuleException(Messages.PasswordLength);
        }

        if (password != passwordConfirmation)
        {
            throw new BusinessRuleException(Messages.PasswordsMismatch);
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Serializes concurrent first-run setups: the check and the insert below must not interleave.
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({FirstAccountLockKey})", cancellationToken);

        if (await context.StaffAccounts.AnyAsync(cancellationToken))
        {
            throw new BusinessRuleException(Messages.AccountAlreadyExists, BusinessRuleCode.AccountAlreadyExists);
        }

        var account = StaffAccount.Create(normalized, password, timeProvider.GetUtcNow().UtcDateTime);
        context.StaffAccounts.Add(account);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(ConstraintNames.StaffAccountUsernameUnique))
        {
            throw new BusinessRuleException(Messages.UsernameTaken);
        }

        return new StaffSession(account.Id, account.Username);
    }

    public async Task<StaffSession> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalized = StaffAccount.NormalizeUsername(username);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var account = await context.StaffAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Username == normalized, cancellationToken);

        if (account is null)
        {
            PasswordHasher.Verify(password ?? string.Empty, DummyHash.Hash, DummyHash.Salt, DummyHash.Iterations);
            throw new BusinessRuleException(Messages.InvalidCredentials);
        }

        if (!account.VerifyPassword(password ?? string.Empty))
        {
            throw new BusinessRuleException(Messages.InvalidCredentials);
        }

        return new StaffSession(account.Id, account.Username);
    }
}
