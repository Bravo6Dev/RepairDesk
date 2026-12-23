using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public static class RepairStatusRules
{
    private static readonly RepairStatus[] TerminalStatuses = [RepairStatus.Delivered, RepairStatus.Cancelled];
    private static readonly RepairStatus[] TechnicianQueueExcludedStatuses = [.. TerminalStatuses, RepairStatus.Completed];

    public static bool IsActive(RepairStatus status) => !TerminalStatuses.Contains(status);

    internal static bool IsInTechnicianQueue(RepairStatus status) => !TechnicianQueueExcludedStatuses.Contains(status);

    internal static IQueryable<RepairOrder> Active(this IQueryable<RepairOrder> orders) =>
        orders.Where(order => !TerminalStatuses.Contains(order.Status));

    internal static IQueryable<RepairOrder> InTechnicianQueue(this IQueryable<RepairOrder> orders) =>
        orders.Where(order => !TechnicianQueueExcludedStatuses.Contains(order.Status));
}
