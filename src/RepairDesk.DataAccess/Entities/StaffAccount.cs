using RepairDesk.DataAccess.Security;

namespace RepairDesk.DataAccess.Entities;

public class StaffAccount
{
    public const int MinPasswordLength = 6;
    public const int MaxUsernameLength = 50;
    public const int MaxPasswordLength = 256;

    private StaffAccount()
    {
        Username = string.Empty;
        PasswordHash = [];
        PasswordSalt = [];
    }

    public int Id { get; private set; }
    public string Username { get; private set; }
    public byte[] PasswordHash { get; private set; }
    public byte[] PasswordSalt { get; private set; }
    public int Iterations { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>Usernames are trimmed and lower-cased so they are unique case-insensitively.</summary>
    public static string NormalizeUsername(string? username) => (username ?? string.Empty).Trim().ToLowerInvariant();

    public static StaffAccount Create(string username, string password, DateTime createdAtUtc)
    {
        var normalized = NormalizeUsername(username);
        if (normalized.Length == 0 || normalized.Length > MaxUsernameLength)
        {
            throw new ArgumentException($"Username must be 1-{MaxUsernameLength} characters.", nameof(username));
        }

        if (password is null || password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
        {
            throw new ArgumentException($"Password must be {MinPasswordLength}-{MaxPasswordLength} characters.", nameof(password));
        }

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(createdAtUtc));
        }

        var hashed = PasswordHasher.Hash(password);
        return new StaffAccount
        {
            Username = normalized,
            PasswordHash = hashed.Hash,
            PasswordSalt = hashed.Salt,
            Iterations = hashed.Iterations,
            CreatedAt = createdAtUtc,
        };
    }

    public bool VerifyPassword(string password) =>
        PasswordHasher.Verify(password, PasswordHash, PasswordSalt, Iterations);
}
