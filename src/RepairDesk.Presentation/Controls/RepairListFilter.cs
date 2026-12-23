using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Presentation.Controls;

internal enum RepairListFilter
{
    Active,
    AwaitingApproval,
    InProgress,
    Completed,
    All,
}

internal static class RepairListFilters
{
    public static IReadOnlyList<RepairListItem> Rows(this RepairListFilter filter, IReadOnlyList<RepairListItem> results) =>
        filter switch
        {
            RepairListFilter.Active => results.Where(order => RepairStatusRules.IsActive(order.Status)).ToList(),
            RepairListFilter.AwaitingApproval => results.Where(order => order.Status == RepairStatus.AwaitingApproval).ToList(),
            RepairListFilter.InProgress => results.Where(order => order.Status == RepairStatus.InProgress).ToList(),
            RepairListFilter.Completed => results.Where(order => order.Status == RepairStatus.Completed).ToList(),
            RepairListFilter.All => results,
            _ => throw new ArgumentOutOfRangeException(nameof(filter)),
        };
}
