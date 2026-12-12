using System.Security.Cryptography;
using System.Text;

namespace RepairDesk.DataAccess.Security;

public readonly record struct PasswordHashResult(byte[] Hash, byte[] Salt, int Iterations);

/// <summary>Salted PBKDF2-HMAC-SHA256 password hashing with constant-time verification.</summary>
public static class PasswordHasher
{
    public const int DefaultIterations = 600_000;
    public const int MaxIterations = 10_000_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static PasswordHashResult Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt, DefaultIterations, HashSize);
        return new PasswordHashResult(hash, salt, DefaultIterations);
    }

    public static bool Verify(string password, byte[] hash, byte[] salt, int iterations)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(salt);

        if (iterations is < 1 or > MaxIterations || hash.Length != HashSize || salt.Length == 0)
        {
            return false;
        }

        var actual = Derive(password, salt, iterations, hash.Length);
        return CryptographicOperations.FixedTimeEquals(actual, hash);
    }

    private static byte[] Derive(string password, byte[] salt, int iterations, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, length);
}
