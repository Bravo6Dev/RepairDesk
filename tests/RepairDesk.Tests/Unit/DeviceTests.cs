using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class DeviceTests
{
    [Fact]
    public void Create_TrimsFields_AndTurnsBlankOptionalsIntoNull()
    {
        var device = Device.Create(7, DeviceType.Laptop, "  Dell ", " XPS 13 ", "  ", " ملاحظة ");

        Assert.Equal(7, device.CustomerId);
        Assert.Equal(DeviceType.Laptop, device.Type);
        Assert.Equal("Dell", device.Brand);
        Assert.Equal("XPS 13", device.Model);
        Assert.Null(device.SerialNumber);
        Assert.Equal("ملاحظة", device.Notes);
    }

    [Theory]
    [InlineData("", "XPS", "brand")]
    [InlineData("  ", "XPS", "brand")]
    [InlineData("Dell", "", "model")]
    [InlineData("Dell", " ", "model")]
    public void Create_RejectsMissingBrandOrModel(string brand, string model, string parameter)
    {
        var ex = Assert.Throws<ArgumentException>(() => Device.Create(1, DeviceType.Laptop, brand, model, null, null));

        Assert.Equal(parameter, ex.ParamName);
    }

    [Fact]
    public void Create_RejectsAnUndefinedType()
    {
        var ex = Assert.Throws<ArgumentException>(() => Device.Create(1, (DeviceType)999, "Dell", "XPS", null, null));

        Assert.Equal("type", ex.ParamName);
    }

    [Fact]
    public void Update_ChangesDetails_ButNotTheOwner()
    {
        var device = Device.Create(7, DeviceType.Laptop, "Dell", "XPS", null, null);

        device.Update(DeviceType.Desktop, "HP", "Elite", "SN-1", "n");

        Assert.Equal(DeviceType.Desktop, device.Type);
        Assert.Equal("HP", device.Brand);
        Assert.Equal("Elite", device.Model);
        Assert.Equal("SN-1", device.SerialNumber);
        Assert.Equal(7, device.CustomerId);
    }

    [Fact]
    public void Update_LeavesStateUntouchedOnFailure()
    {
        var device = Device.Create(7, DeviceType.Laptop, "Dell", "XPS", null, null);

        Assert.Throws<ArgumentException>(() => device.Update(DeviceType.Desktop, "HP", " ", null, null));

        Assert.Equal(DeviceType.Laptop, device.Type);
        Assert.Equal("Dell", device.Brand);
    }
}
