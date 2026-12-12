using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary><see cref="Version"/> is the repair row's concurrency token (xmin) as read.</summary>
public sealed record RepairListItem(
    int Id, string RepairNumber, RepairStatus Status, string CustomerName, string DeviceName,
    string? TechnicianName, string ReportedIssue, DateTime ReceivedAtUtc, uint Version);

public sealed record RepairHistoryItem(
    RepairStatus? FromStatus, RepairStatus ToStatus, DateTime ChangedAtUtc, string? Note, string StaffUsername);

public sealed record RepairApprovalItem(decimal Amount, DateTime ApprovedAtUtc, string? Note, string StaffUsername);

public sealed record RepairDetail(
    int Id, string RepairNumber, RepairStatus Status, int DeviceId, string DeviceName, string CustomerName,
    int? TechnicianId, string? TechnicianName, string ReportedIssue, string? Diagnosis, decimal? EstimatedCost,
    DateTime ReceivedAtUtc, DateTime? CancelledAtUtc, string? CancellationReason, uint Version,
    IReadOnlyList<RepairHistoryItem> History, IReadOnlyList<RepairApprovalItem> Approvals);
