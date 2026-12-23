namespace RepairDesk.Business;

public sealed record DeliveryBucket(DateOnly Start, int Count);

public sealed record DashboardSnapshot(
    int ActiveRepairs, int AwaitingApproval, int InProgress, int ReadyForDelivery,
    IReadOnlyList<DeliveryBucket> DeliveredWeek, IReadOnlyList<DeliveryBucket> DeliveredYear,
    IReadOnlyList<RepairListItem> LatestOrders);
