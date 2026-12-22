using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record CustomerInput(string FullName, string Phone, string? Email, string? Address, string? Notes);

public sealed record CustomerListItem(int Id, string FullName, string Phone, string? Email, int DeviceCount, uint Version);

public sealed record RepairSummary(int Id, string RepairNumber, RepairStatus Status, string ReportedIssue, DateTime ReceivedAt);

public sealed record DeviceSummary(
    int Id,
    DeviceType Type,
    string Brand,
    string Model,
    string? SerialNumber,
    string? Notes,
    uint Version,
    IReadOnlyList<RepairSummary> Repairs);

/// <summary><see cref="Version"/> is the row's concurrency token; send it back with the edit or delete.</summary>
public sealed record CustomerDetail(
    int Id,
    string FullName,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAt,
    uint Version,
    IReadOnlyList<DeviceSummary> Devices);
