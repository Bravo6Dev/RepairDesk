using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class RepairTabsTests
{
    [Theory]
    [InlineData(RepairStatus.Received, (int)RepairTab.Diagnosis)]
    [InlineData(RepairStatus.Diagnosing, (int)RepairTab.Diagnosis)]
    [InlineData(RepairStatus.AwaitingApproval, (int)RepairTab.Diagnosis)]
    [InlineData(RepairStatus.InProgress, (int)RepairTab.Parts)]
    [InlineData(RepairStatus.Completed, (int)RepairTab.Billing)]
    [InlineData(RepairStatus.Delivered, (int)RepairTab.Billing)]
    [InlineData(RepairStatus.Cancelled, (int)RepairTab.History)]
    public void OpeningAnOrderShowsTheTabForItsStatus(RepairStatus status, int expected) =>
        Assert.Equal((RepairTab)expected, RepairTabs.ForStatus(status));
}
