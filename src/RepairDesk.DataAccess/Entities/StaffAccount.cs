using System.Text.RegularExpressions;
using RepairDesk.DataAccess.Security;

namespace RepairDesk.DataAccess.Entities;

public class StaffAccount
{
    public const int MinPasswordLength = 6;
    public const int MaxDisplayNameLength = 50;
    public const int MaxPasswordLength = 256;

    public const int PhoneNumberLength = 10;
    private static readonly Regex PhonePattern = new(@"\A09[1-4][0-9]{7}\z");

    private StaffAccount()
    {
        DisplayName = string.Empty;
        PhoneNumber = string.Empty;
        PasswordHash = [];
        PasswordSalt = [];
    }

    public int Id { get; private set; }
    public string DisplayName { get; private set; }
    public string PhoneNumber { get; private set; }
    public byte[] PasswordHash { get; private set; }
    public byte[] PasswordSalt { get; private set; }
    public int Iterations { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public byte[]? ProfilePhoto { get; private set; }

    public static string? NormalizePhoneNumber(string? phoneNumber)
    {
        var trimmed = phoneNumber?.Trim();
        if (trimmed?.Length != PhoneNumberLength)
        {
            return null;
        }

        var digits = trimmed.ToCharArray();
        for (var i = 0; i < digits.Length; i++)
        {
            digits[i] = digits[i] switch
            {
                >= '٠' and <= '٩' => (char)('0' + digits[i] - '٠'),
                >= '۰' and <= '۹' => (char)('0' + digits[i] - '۰'),
                _ => digits[i],
            };
        }

        var normalized = new string(digits);
        return PhonePattern.IsMatch(normalized) ? normalized : null;
    }

    public static StaffAccount Create(string displayName, string phoneNumber, string password, DateTime createdAtUtc)
    {
        var name = RequireDisplayName(displayName);

        var normalizedPhone = NormalizePhoneNumber(phoneNumber)
            ?? throw new ArgumentException("Enter a local Libyan mobile phone number.", nameof(phoneNumber));

        if (password is null || password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
        {
            throw new ArgumentException($"Password must be {MinPasswordLength}-{MaxPasswordLength} characters.", nameof(password));
        }

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(createdAtUtc));
        }

        var account = new StaffAccount
        {
            DisplayName = name,
            PhoneNumber = normalizedPhone,
            CreatedAt = createdAtUtc,
        };
        account.SetPassword(password);
        return account;
    }

    public bool VerifyPassword(string password) =>
        PasswordHasher.Verify(password, PasswordHash, PasswordSalt, Iterations);

    public void Rename(string displayName) => DisplayName = RequireDisplayName(displayName);

    public void ChangeProfilePhoto(byte[]? processedPhoto) => ProfilePhoto = processedPhoto;

    public bool TryChangePhoneNumber(string phoneNumber, string? currentPassword)
    {
        var normalizedPhone = NormalizePhoneNumber(phoneNumber)
            ?? throw new ArgumentException("Enter a local Libyan mobile phone number.", nameof(phoneNumber));
        if (normalizedPhone == PhoneNumber)
        {
            return true;
        }

        if (currentPassword is null || currentPassword.Length is < MinPasswordLength or > MaxPasswordLength
            || !VerifyPassword(currentPassword))
        {
            return false;
        }

        PhoneNumber = normalizedPhone;
        return true;
    }

    private static string RequireDisplayName(string displayName)
    {
        var name = displayName?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxDisplayNameLength)
        {
            throw new ArgumentException($"Display name must be 1-{MaxDisplayNameLength} characters.", nameof(displayName));
        }

        return name;
    }

    public PasswordChangeResult ChangePassword(string? currentPassword, string? newPassword, string? confirmation)
    {
        if (currentPassword is not { Length: >= MinPasswordLength and <= MaxPasswordLength }
            || !VerifyPassword(currentPassword))
        {
            return PasswordChangeResult.IncorrectCurrentPassword;
        }

        if (newPassword is not { Length: >= MinPasswordLength and <= MaxPasswordLength })
        {
            return PasswordChangeResult.InvalidLength;
        }

        if (newPassword != confirmation)
        {
            return PasswordChangeResult.ConfirmationMismatch;
        }

        if (newPassword == currentPassword)
        {
            return PasswordChangeResult.ReusedPassword;
        }

        SetPassword(newPassword);
        return PasswordChangeResult.Changed;
    }

    private void SetPassword(string password)
    {
        var hashed = PasswordHasher.Hash(password);
        PasswordHash = hashed.Hash;
        PasswordSalt = hashed.Salt;
        Iterations = hashed.Iterations;
    }

    public enum PasswordChangeResult
    {
        Changed,
        IncorrectCurrentPassword,
        InvalidLength,
        ConfirmationMismatch,
        ReusedPassword,
    }
}
