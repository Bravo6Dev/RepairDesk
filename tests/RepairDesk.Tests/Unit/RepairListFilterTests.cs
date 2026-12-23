using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public sealed class RepairListFilterTests
{
    [Fact]
    public void QuickFiltersUseTheCurrentSearchResultsAndKeepTheirOrder()
    {
        RepairListItem[] searchResults =
        [
            Order(8, RepairStatus.Completed),
            Order(7, RepairStatus.Delivered),
            Order(6, RepairStatus.Received),
            Order(5, RepairStatus.InProgress),
            Order(4, RepairStatus.AwaitingApproval),
            Order(3, RepairStatus.Cancelled),
            Order(2, RepairStatus.Diagnosing),
            Order(1, RepairStatus.Completed),
        ];

        Assert.Equal([8, 6, 5, 4, 2, 1], Ids(RepairListFilter.Active));
        Assert.Equal([4], Ids(RepairListFilter.AwaitingApproval));
        Assert.Equal([5], Ids(RepairListFilter.InProgress));
        Assert.Equal([8, 1], Ids(RepairListFilter.Completed));
        Assert.Equal([8, 7, 6, 5, 4, 3, 2, 1], Ids(RepairListFilter.All));

        IEnumerable<int> Ids(RepairListFilter filter) => filter.Rows(searchResults).Select(order => order.Id);
    }

    private static RepairListItem Order(int id, RepairStatus status) =>
        new(id, $"R-{id}", status, "عميل", "Dell Latitude", null, "عطل", DateTime.UnixEpoch, 0);
}
