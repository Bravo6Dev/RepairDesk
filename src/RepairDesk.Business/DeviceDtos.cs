using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record DeviceInput(DeviceType Type, string Brand, string Model, string? SerialNumber, string? Notes);

/// <summary><see cref="Version"/> is the row's concurrency token; send it back with the edit or delete.</summary>
public sealed record DeviceDetail(
    int Id,
    int CustomerId,
    DeviceType Type,
    string Brand,
    string Model,
    string? SerialNumber,
    string? Notes,
    int RepairCount,
    uint Version);
