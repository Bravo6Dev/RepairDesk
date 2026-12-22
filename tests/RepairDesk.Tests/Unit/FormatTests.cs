using System.Globalization;
using RepairDesk.Presentation.Design;

namespace RepairDesk.Tests.Unit;

public class FormatTests
{
    [Theory]
    [InlineData(21, "الثلاثاء، 22 ديسمبر 2026")]
    [InlineData(22, "الأربعاء، 23 ديسمبر 2026")]
    public void ShellDate_ShowsTheArabicGregorianDateInTripoli(int utcHour, string expected)
    {
        var utc = new DateTime(2026, 12, 22, utcHour, 0, 0, DateTimeKind.Utc);
        Assert.Equal(expected, Format.ShellDate(utc));
    }

    [Theory]
    [InlineData("12.5", 12.5)]
    [InlineData(" 0 ", 0)]
    [InlineData("999999999.999", 999999999.999)]
    [InlineData("0.001", 0.001)]
    public void TryParseMoney_AcceptsAWholeNonNegativeAmountWithUpToThreeDecimals(string text, double expected)
    {
        Assert.True(Format.TryParseMoney(text, out var amount));
        Assert.Equal((decimal)expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("1.2345")]
    [InlineData("1000000000")]
    [InlineData("1,5")]
    [InlineData("1e3")]
    public void TryParseMoney_RejectsEverythingElse(string text) =>
        Assert.False(Format.TryParseMoney(text, out _));

    [Fact]
    public void Input_ShowsThreeDecimalsWithAPointRegardlessOfCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ar-LY");
        try
        {
            Assert.Equal("1250.500", Format.Input(1250.5m));
            Assert.Equal("0.000", Format.Input(0m));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public void Input_RoundTripsThroughTryParseMoney()
    {
        Assert.True(Format.TryParseMoney(Format.Input(312.875m), out var amount));
        Assert.Equal(312.875m, amount);
    }
}
