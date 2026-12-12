using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class StaffAccountTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_NormalizesUsername_AndStoresOnlyAHash()
    {
        var account = StaffAccount.Create("  Admin  ", "pa55word", Now);

        Assert.Equal("admin", account.Username);
        Assert.Equal(Now, account.CreatedAt);
        Assert.NotEmpty(account.PasswordHash);
        Assert.NotEmpty(account.PasswordSalt);
        Assert.True(account.Iterations > 0);
        Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes("pa55word"), account.PasswordHash);
    }

    [Fact]
    public void VerifyPassword_AcceptsTheRightPassword_AndRejectsOthers()
    {
        var account = StaffAccount.Create("admin", "pa55word", Now);

        Assert.True(account.VerifyPassword("pa55word"));
        Assert.False(account.VerifyPassword("pa55wor"));
        Assert.False(account.VerifyPassword(""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsBlankUsername(string username)
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create(username, "pa55word", Now));
    }

    [Fact]
    public void Create_RejectsAPasswordShorterThanSixCharacters()
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", "12345", Now));
    }

    [Fact]
    public void Create_RejectsAPasswordLongerThanTheMaximum()
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", new string('x', 257), Now));
    }

    [Fact]
    public void Create_RejectsNonUtcTimestamps()
    {
        var local = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", "pa55word", local));
    }
}
