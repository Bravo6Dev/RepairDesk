using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class CustomerTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_TrimsFields_AndTurnsBlankOptionalsIntoNull()
    {
        var customer = Customer.Create("  أحمد علي  ", " 0912345678 ", "  ", null, "  VIP ", Now);

        Assert.Equal("أحمد علي", customer.FullName);
        Assert.Equal("0912345678", customer.Phone);
        Assert.Null(customer.Email);
        Assert.Null(customer.Address);
        Assert.Equal("VIP", customer.Notes);
        Assert.Equal(Now, customer.CreatedAt);
    }

    [Theory]
    [InlineData("", "0912345678", "fullName")]
    [InlineData("   ", "0912345678", "fullName")]
    [InlineData("أحمد", "", "phone")]
    [InlineData("أحمد", "  ", "phone")]
    public void Create_RejectsMissingRequiredFields(string name, string phone, string parameter)
    {
        var ex = Assert.Throws<ArgumentException>(() => Customer.Create(name, phone, null, null, null, Now));

        Assert.Equal(parameter, ex.ParamName);
    }

    [Fact]
    public void Create_RejectsTooLongValues()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => Customer.Create(new string('x', Customer.MaxFullNameLength + 1), "1", null, null, null, Now));

        Assert.Equal("fullName", ex.ParamName);
    }

    [Fact]
    public void Create_RejectsNonUtcTimestamp()
    {
        Assert.Throws<ArgumentException>(
            () => Customer.Create("أحمد", "1", null, null, null, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public void Update_ReplacesDetails_AndKeepsCreationTimestamp()
    {
        var customer = Customer.Create("أحمد", "1", null, null, null, Now);

        customer.Update("محمد", "2", "m@example.com", "طرابلس", "ملاحظة");

        Assert.Equal("محمد", customer.FullName);
        Assert.Equal("2", customer.Phone);
        Assert.Equal("m@example.com", customer.Email);
        Assert.Equal("طرابلس", customer.Address);
        Assert.Equal("ملاحظة", customer.Notes);
        Assert.Equal(Now, customer.CreatedAt);
    }

    [Fact]
    public void Update_AppliesTheSameValidationAsCreate_AndLeavesStateUntouchedOnFailure()
    {
        var customer = Customer.Create("أحمد", "1", null, null, null, Now);

        Assert.Throws<ArgumentException>(() => customer.Update("محمد", " ", null, null, null));

        Assert.Equal("أحمد", customer.FullName);
        Assert.Equal("1", customer.Phone);
    }

    [Fact]
    public void Devices_AreExposedReadOnly()
    {
        var customer = Customer.Create("أحمد", "1", null, null, null, Now);

        Assert.False(customer.Devices is ICollection<Device> { IsReadOnly: false });
        Assert.Empty(customer.Devices);
    }
}
