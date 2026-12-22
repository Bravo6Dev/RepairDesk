using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class StaffAccountTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_NormalizesPhoneAndName_AndStoresOnlyAHash()
    {
        var account = StaffAccount.Create("  Admin  ", " ٠٩١۰۰۰۰۰۰۱ ", "pa55word", Now);

        Assert.Equal("Admin", account.DisplayName);
        Assert.Equal("0910000001", account.PhoneNumber);
        Assert.Equal(Now, account.CreatedAt);
        Assert.NotEmpty(account.PasswordHash);
        Assert.NotEmpty(account.PasswordSalt);
        Assert.True(account.Iterations > 0);
        Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes("pa55word"), account.PasswordHash);
    }

    [Fact]
    public void VerifyPassword_AcceptsTheRightPassword_AndRejectsOthers()
    {
        var account = StaffAccount.Create("admin", "0910000001", "pa55word", Now);

        Assert.True(account.VerifyPassword("pa55word"));
        Assert.False(account.VerifyPassword("pa55wor"));
        Assert.False(account.VerifyPassword(""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsBlankDisplayName(string displayName)
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create(displayName, "0910000001", "pa55word", Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0900000001")]
    [InlineData("0950000001")]
    [InlineData("091000001")]
    [InlineData("09100000011")]
    [InlineData("+218910000001")]
    [InlineData("091-0000001")]
    public void Create_RejectsInvalidPhoneNumbers(string phoneNumber)
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create("Admin", phoneNumber, "pa55word", Now));
    }

    [Fact]
    public void Create_RejectsAPasswordShorterThanSixCharacters()
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", "0910000001", "12345", Now));
    }

    [Fact]
    public void Create_RejectsAPasswordLongerThanTheMaximum()
    {
        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", "0910000001", new string('x', 257), Now));
    }

    [Fact]
    public void Create_RejectsNonUtcTimestamps()
    {
        var local = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => StaffAccount.Create("admin", "0910000001", "pa55word", local));
    }
}
