using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record CustomerInput(string FullName, string Phone, string? Email, string? Address, string? Notes);

public sealed record CustomerListItem(int Id, string FullName, string Phone, string? Email, string? Address, uint Version);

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
