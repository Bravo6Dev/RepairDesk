using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Descriptive and pricing data of a part. Quantity is deliberately absent: it changes only through movements.</summary>
public sealed record SparePartInput(
    string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice, int MinStock);

/// <summary><see cref="Version"/> is the concurrency token (xmin) of the row as read.</summary>
public sealed record SparePartListItem(
    int Id, string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice,
    int Quantity, int MinStock, bool IsLowStock, uint Version)
{
    public StockStatus Status => Quantity == 0 ? StockStatus.OutOfStock
        : IsLowStock ? StockStatus.Low : StockStatus.Available;
}

public enum StockStatus { Low, OutOfStock, Available }

public enum InventoryFilter { All, Low, OutOfStock, Available }

public sealed record InventorySummary(int PartCount, decimal PurchaseValue, int LowStockCount, int OutOfStockCount);

public sealed record InventoryOverview(IReadOnlyList<SparePartListItem> Items, InventorySummary Summary);

public sealed record SparePartDetail(
    int Id, string Name, string Sku, string Category, decimal PurchasePrice, decimal SellingPrice,
    int Quantity, int MinStock, bool IsLowStock, uint Version)
{
    public decimal PurchaseValue => Quantity * PurchasePrice;
    public decimal PotentialSellingValue => Quantity * SellingPrice;
    public decimal UnitPriceDifference => SellingPrice - PurchasePrice;
}

public sealed record StockMovementItem(
    int Id, StockMovementType Type, int QuantityDelta, string? Reason, string StaffDisplayName, DateTime CreatedAtUtc,
    string? RepairNumber);
