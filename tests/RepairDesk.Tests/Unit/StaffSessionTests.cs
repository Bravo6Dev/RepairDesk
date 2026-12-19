using RepairDesk.Business;

namespace RepairDesk.Tests.Unit;

public class StaffSessionTests
{
    [Fact]
    public void AccountIdentity_CannotBeCreatedOrReassignedByACaller()
    {
        Assert.Empty(typeof(StaffSession).GetConstructors());
        Assert.Null(typeof(StaffSession).GetProperty(nameof(StaffSession.StaffAccountId))!.SetMethod);
    }
}
