using BCrypt.Net;

namespace RepairDesk.DataAccess.Security;

/// <summary>BCrypt password hashing. The stored string carries the version, work factor and salt.</summary>
public static class PasswordHasher
{
    public const int WorkFactor = 12;

    // "Enhanced" pre-hashes with SHA-384: plain BCrypt silently ignores everything after 72 bytes.
    public static string Hash(string password) =>
        BCrypt.Net.BCrypt.EnhancedHashPassword(password, WorkFactor);

    public static bool Verify(string password, string hash)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(hash);

        try
        {
            return BCrypt.Net.BCrypt.EnhancedVerify(password, hash);
        }
        catch (Exception ex) when (ex is SaltParseException or ArgumentException)
        {
            return false;
        }
    }
}
