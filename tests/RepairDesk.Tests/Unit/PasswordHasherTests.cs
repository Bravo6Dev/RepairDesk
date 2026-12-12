using System.Text;
using RepairDesk.DataAccess.Security;

namespace RepairDesk.Tests.Unit;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_ReturnsTrue_ForTheOriginalPassword()
    {
        var result = PasswordHasher.Hash("correct horse");

        Assert.True(PasswordHasher.Verify("correct horse", result.Hash, result.Salt, result.Iterations));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForAWrongPassword()
    {
        var result = PasswordHasher.Hash("correct horse");

        Assert.False(PasswordHasher.Verify("wrong horse", result.Hash, result.Salt, result.Iterations));
    }

    [Fact]
    public void Hash_UsesAFreshSaltEachTime()
    {
        var first = PasswordHasher.Hash("same password");
        var second = PasswordHasher.Hash("same password");

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenStoredHashHasTheWrongLength()
    {
        var result = PasswordHasher.Hash("secret1");

        Assert.False(PasswordHasher.Verify("secret1", result.Hash[..8], result.Salt, result.Iterations));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForAnAbsurdStoredIterationCount()
    {
        var result = PasswordHasher.Hash("secret1");

        Assert.False(PasswordHasher.Verify("secret1", result.Hash, result.Salt, int.MaxValue));
    }

    [Fact]
    public void Verify_MatchesPublishedPbkdf2Sha256Vector()
    {
        // Known-answer vector: PBKDF2-HMAC-SHA256, P="password", S="salt", c=1, dkLen=32.
        var expected = Convert.FromHexString("120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b");

        Assert.True(PasswordHasher.Verify("password", expected, Encoding.ASCII.GetBytes("salt"), iterations: 1));
    }
}
