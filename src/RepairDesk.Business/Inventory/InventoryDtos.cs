using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Descriptive and pricing data of a part. Quantity is deliberately absent: it changes only through movements.</summary>
public sealed record SparePartInput(
    string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice, int MinStock);

/// <summary><see cref="Version"/> is the concurrency token (xmin) of the row as read.</summary>
public sealed record SparePartListItem(
    int Id, string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice,
    int Quantity, int MinStock, bool IsLowStock, uint Version);

public sealed record SparePartDetail(
    int Id, string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice,
    int Quantity, int MinStock, bool IsLowStock, uint Version);

public sealed record StockMovementItem(
    int Id, StockMovementType Type, int QuantityDelta, string? Reason, string StaffDisplayName, DateTime CreatedAtUtc);
