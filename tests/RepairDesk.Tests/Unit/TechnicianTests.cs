using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class TechnicianTests
{
    [Fact]
    public void Create_TrimsFields()
    {
        var technician = Technician.Create("  خالد سالم  ", " 0912345678 ", " صيانة اللابتوب ");

        Assert.Equal("خالد سالم", technician.FullName);
        Assert.Equal("0912345678", technician.Phone);
        Assert.Equal("صيانة اللابتوب", technician.Specialization);
    }

    [Theory]
    [InlineData("", "1", "س", "fullName")]
    [InlineData("   ", "1", "س", "fullName")]
    [InlineData("خالد", "", "س", "phone")]
    [InlineData("خالد", "  ", "س", "phone")]
    [InlineData("خالد", "1", "", "specialization")]
    [InlineData("خالد", "1", "  ", "specialization")]
    public void Create_RejectsMissingRequiredFields(string name, string phone, string specialization, string parameter)
    {
        var ex = Assert.Throws<ArgumentException>(() => Technician.Create(name, phone, specialization));

        Assert.Equal(parameter, ex.ParamName);
    }

    [Fact]
    public void Create_RejectsTooLongValues()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => Technician.Create("خالد", "1", new string('x', Technician.MaxSpecializationLength + 1)));

        Assert.Equal("specialization", ex.ParamName);
    }

    [Fact]
    public void Update_ReplacesDetails()
    {
        var technician = Technician.Create("خالد", "1", "شبكات");

        technician.Update("سالم", "2", "طابعات");

        Assert.Equal("سالم", technician.FullName);
        Assert.Equal("2", technician.Phone);
        Assert.Equal("طابعات", technician.Specialization);
    }

    [Fact]
    public void Update_AppliesTheSameValidation_AndLeavesStateUntouchedOnFailure()
    {
        var technician = Technician.Create("خالد", "1", "شبكات");

        Assert.Throws<ArgumentException>(() => technician.Update("سالم", "2", " "));

        Assert.Equal("خالد", technician.FullName);
        Assert.Equal("1", technician.Phone);
        Assert.Equal("شبكات", technician.Specialization);
    }
}
