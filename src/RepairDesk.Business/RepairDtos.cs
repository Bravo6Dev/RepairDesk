using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary><see cref="Version"/> is the repair row's concurrency token (xmin) as read.</summary>
public sealed record RepairListItem(
    int Id, string RepairNumber, RepairStatus Status, string CustomerName, string DeviceName,
    string? TechnicianName, string ReportedIssue, DateTime ReceivedAtUtc, uint Version);

public sealed record RepairHistoryItem(
    RepairStatus? FromStatus, RepairStatus ToStatus, DateTime ChangedAtUtc, string? Note, string StaffDisplayName);

public sealed record RepairApprovalItem(decimal Amount, DateTime ApprovedAtUtc, string? Note, string StaffDisplayName);

/// <summary>One part used by a repair. <see cref="UnitSellingPrice"/> is the snapshot taken at first consumption.</summary>
public sealed record RepairPartItem(
    int SparePartId, string Name, string Sku, int QuantityConsumed, int QuantityReturned, decimal UnitSellingPrice)
{
    public int NetQuantity => QuantityConsumed - QuantityReturned;
    public decimal LineTotal => NetQuantity * UnitSellingPrice;
}

/// <summary>A quantity of a used part to put back into stock when cancelling.</summary>
public sealed record PartReturnInput(int SparePartId, int Quantity);

/// <summary>
/// <see cref="ActualCost"/> is labor plus net parts before discount; <see cref="RequiresReapproval"/> is true when it
/// exceeds <see cref="LatestApprovedAmount"/>.
/// </summary>
public sealed record RepairDetail(
    int Id, string RepairNumber, RepairStatus Status, int DeviceId, string DeviceName, string CustomerName,
    int? TechnicianId, string? TechnicianName, string ReportedIssue, string? Diagnosis, decimal? EstimatedCost,
    DateTime ReceivedAtUtc, DateTime? CancelledAtUtc, string? CancellationReason, uint Version,
    IReadOnlyList<RepairHistoryItem> History, IReadOnlyList<RepairApprovalItem> Approvals,
    decimal LaborCost, DateTime? CompletedAtUtc, DateTime? InvoicedAtUtc, IReadOnlyList<RepairPartItem> Parts,
    DateTime? DeliveredAtUtc = null)
{
    public decimal PartsTotal => Parts.Sum(p => p.LineTotal);
    public decimal ActualCost => LaborCost + PartsTotal;
    public decimal? LatestApprovedAmount => Approvals.Count == 0 ? null : Approvals[^1].Amount;
    public bool RequiresReapproval => LatestApprovedAmount is { } approved && ActualCost > approved;
}
