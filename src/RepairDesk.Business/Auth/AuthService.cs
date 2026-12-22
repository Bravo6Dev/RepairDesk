using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;
using RepairDesk.DataAccess.Security;

namespace RepairDesk.Business;

public class AuthService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    private const long FirstAccountLockKey = 0x5245504149524445; // arbitrary app-specific advisory lock id

    // Verified against when the phone number is unknown to keep password verification work consistent.
    private static readonly PasswordHashResult DummyHash = PasswordHasher.Hash("dummy-password");

    public async Task<bool> HasAnyAccountAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.StaffAccounts.AnyAsync(cancellationToken);
    }

    public async Task<StaffSession> CreateFirstAccountAsync(
        string displayName, string phoneNumber, string password, string passwordConfirmation, CancellationToken cancellationToken = default)
    {
        var name = ValidateDisplayName(displayName);

        var normalizedPhone = StaffAccount.NormalizePhoneNumber(phoneNumber);
        if (normalizedPhone is null)
        {
            throw new BusinessRuleException(Messages.InvalidPhoneNumber);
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

        var account = StaffAccount.Create(name, normalizedPhone, password, timeProvider.UtcNow());
        context.StaffAccounts.Add(account);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(ConstraintNames.StaffAccountPhoneNumberUnique))
        {
            throw new BusinessRuleException(Messages.PhoneNumberTaken);
        }

        return new StaffSession(account.Id, account.DisplayName);
    }

    public async Task<StaffSession> LoginAsync(string phoneNumber, string password, CancellationToken cancellationToken = default)
    {
        var normalized = StaffAccount.NormalizePhoneNumber(phoneNumber);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var account = await context.StaffAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.PhoneNumber == normalized, cancellationToken);

        if (account is null)
        {
            PasswordHasher.Verify(password ?? string.Empty, DummyHash.Hash, DummyHash.Salt, DummyHash.Iterations);
            throw new BusinessRuleException(Messages.InvalidCredentials);
        }

        if (!account.VerifyPassword(password ?? string.Empty))
        {
            throw new BusinessRuleException(Messages.InvalidCredentials);
        }

        return new StaffSession(account.Id, account.DisplayName);
    }

    public async Task<StaffProfile> GetProfileAsync(StaffSession session, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.StaffAccounts.AsNoTracking()
            .Where(account => account.Id == session.StaffAccountId)
            .Select(account => new StaffProfile(new StaffSession(account.Id, account.DisplayName),
                account.PhoneNumber, account.CreatedAt, EF.Property<uint>(account, ServiceSupport.VersionColumn))
                { Photo = account.ProfilePhoto })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.StaffAccountNotFound, BusinessRuleCode.NotFound);
    }

    public Task<StaffProfile> SaveProfileAsync(StaffSession session, string? displayName, uint version,
        CancellationToken cancellationToken = default) =>
        SaveProfileAsync(session, displayName, version, null, null, cancellationToken);

    public Task<StaffProfile> SaveProfileAsync(StaffSession session, string? displayName, uint version,
        string? phoneNumber, string? currentPassword,
        CancellationToken cancellationToken = default) =>
        SaveProfileAsync(session, displayName, null, version, phoneNumber, currentPassword, cancellationToken);

    /// <summary>Saves the profile in one write. Null phone and photo edits retain their saved values.</summary>
    public async Task<StaffProfile> SaveProfileAsync(StaffSession session, string? displayName,
        ProfilePhotoChange? photoChange, uint version, string? phoneNumber = null, string? currentPassword = null,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var account = await context.StaffAccounts
            .SingleOrDefaultAsync(account => account.Id == session.StaffAccountId, cancellationToken)
            ?? throw new BusinessRuleException(Messages.StaffAccountNotFound, BusinessRuleCode.NotFound);
        var versionProperty = context.Entry(account).Property<uint>(ServiceSupport.VersionColumn);
        if (versionProperty.OriginalValue != version)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }

        account.Rename(ValidateDisplayName(displayName));
        if (phoneNumber is not null)
        {
            var normalizedPhone = StaffAccount.NormalizePhoneNumber(phoneNumber)
                ?? throw new BusinessRuleException(Messages.InvalidPhoneNumber, BusinessRuleCode.InvalidPhoneNumber);
            if (!account.TryChangePhoneNumber(normalizedPhone, currentPassword))
            {
                throw new BusinessRuleException(Messages.IncorrectCurrentPassword, BusinessRuleCode.IncorrectCurrentPassword);
            }
        }

        if (photoChange is not null)
        {
            account.ChangeProfilePhoto(photoChange.GetPhotoBytes());
        }

        try
        {
            await context.SaveTranslatedAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(ConstraintNames.StaffAccountPhoneNumberUnique))
        {
            throw new BusinessRuleException(Messages.PhoneNumberTaken, BusinessRuleCode.PhoneNumberTaken);
        }

        return new StaffProfile(new StaffSession(account.Id, account.DisplayName), account.PhoneNumber,
            account.CreatedAt, versionProperty.CurrentValue) { Photo = account.ProfilePhoto };
    }

    private static string ValidateDisplayName(string? displayName)
    {
        var name = displayName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new BusinessRuleException(Messages.DisplayNameRequired);
        }

        if (name.Length > StaffAccount.MaxDisplayNameLength)
        {
            throw new BusinessRuleException(Messages.DisplayNameTooLong);
        }

        return name;
    }

    public async Task<uint> ChangePasswordAsync(StaffSession session, string? currentPassword, string? newPassword,
        string? confirmation, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var account = await context.StaffAccounts
            .SingleOrDefaultAsync(account => account.Id == session.StaffAccountId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new BusinessRuleException(Messages.StaffAccountNotFound, BusinessRuleCode.NotFound);
        var versionProperty = context.Entry(account).Property<uint>(ServiceSupport.VersionColumn);
        if (versionProperty.OriginalValue != version)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }

        var result = account.ChangePassword(currentPassword, newPassword, confirmation);
        if (result != StaffAccount.PasswordChangeResult.Changed)
        {
            throw result switch
            {
                StaffAccount.PasswordChangeResult.IncorrectCurrentPassword =>
                    new BusinessRuleException(Messages.IncorrectCurrentPassword, BusinessRuleCode.IncorrectCurrentPassword),
                StaffAccount.PasswordChangeResult.InvalidLength => new BusinessRuleException(Messages.PasswordLength),
                StaffAccount.PasswordChangeResult.ConfirmationMismatch => new BusinessRuleException(Messages.PasswordsMismatch),
                StaffAccount.PasswordChangeResult.ReusedPassword => new BusinessRuleException(Messages.PasswordChangeReused),
                _ => new InvalidOperationException("Unknown password change result."),
            };
        }

        await context.SaveTranslatedAsync(cancellationToken);
        return versionProperty.CurrentValue;
    }
}
