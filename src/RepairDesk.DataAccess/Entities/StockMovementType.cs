namespace RepairDesk.DataAccess.Entities;

/// <summary>Why a spare part's quantity changed. Consumption and return are written by the repair slices.</summary>
public enum StockMovementType
{
    StockIn,
    RepairConsumption,
    Return,
    Adjustment,
}
