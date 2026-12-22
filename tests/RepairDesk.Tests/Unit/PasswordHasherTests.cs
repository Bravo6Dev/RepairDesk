using RepairDesk.DataAccess.Security;

namespace RepairDesk.Tests.Unit;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_ReturnsTrue_ForTheOriginalPassword()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.True(PasswordHasher.Verify("correct horse", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForAWrongPassword()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.False(PasswordHasher.Verify("wrong horse", hash));
    }

    [Fact]
    public void Hash_ProducesABcryptStringWithWorkFactor12()
    {
        var hash = PasswordHasher.Hash("secret1");

        Assert.Matches(@"\A\$2[ab]\$12\$[./A-Za-z0-9]{53}\z", hash);
    }

    [Fact]
    public void Hash_UsesAFreshSaltEachTime()
    {
        Assert.NotEqual(PasswordHasher.Hash("same password"), PasswordHasher.Hash("same password"));
    }

    // Plain BCrypt ignores everything after 72 bytes; 36 Arabic letters already fill them.
    [Theory]
    [InlineData('x', 72)]
    [InlineData('س', 36)]
    public void Verify_CountsCharactersBeyondBcryptsSeventyTwoByteLimit(char filler, int count)
    {
        var prefix = new string(filler, count);
        var hash = PasswordHasher.Hash(prefix + "first");

        Assert.False(PasswordHasher.Verify(prefix + "other", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("$2a$12$tooshort")]
    [InlineData("$2a$99$abcdefghijklmnopqrstuuabcdefghijklmnopqrstuvwxyz01234")]
    public void Verify_ReturnsFalse_ForAMalformedStoredHash(string storedHash)
    {
        Assert.False(PasswordHasher.Verify("secret1", storedHash));
    }
}
