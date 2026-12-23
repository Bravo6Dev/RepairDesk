namespace RepairDesk.DataAccess.Entities;

public class StockMovement
{
    public const int MaxReasonLength = 500;
    public const string OpeningBalanceReason = "رصيد افتتاحي";

    private StockMovement()
    {
    }

    public int Id { get; private set; }
    public int SparePartId { get; private set; }
    public StockMovementType Type { get; private set; }

    public int QuantityDelta { get; private set; }
    public string? Reason { get; private set; }
    public int StaffAccountId { get; private set; }

    public int? RepairOrderId { get; private set; }
    public int? RepairPartId { get; private set; }
    public RepairPart? RepairPart { get; private set; }
    public DateTime CreatedAt { get; private set; }

    internal static StockMovement Create(
        StockMovementType type, int quantityDelta, string? reason, int staffAccountId, DateTime createdAtUtc,
        int? repairOrderId = null, RepairPart? repairPart = null) =>
        new()
        {
            Type = type,
            QuantityDelta = quantityDelta,
            Reason = reason,
            StaffAccountId = staffAccountId,
            CreatedAt = createdAtUtc,
            RepairOrderId = repairOrderId,
            RepairPart = repairPart,
        };
}
