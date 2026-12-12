namespace RepairDesk.DataAccess.Entities;

/// <summary>
/// A repair order's usage of one spare part: quantity consumed and returned, plus the prices fixed at first
/// consumption (later catalog price edits never change them). One row per (repair, part); only
/// <see cref="RepairOrder"/> creates and changes it, together with the matching stock movement.
/// </summary>
public class RepairPart
{
    private RepairPart()
    {
        SparePart = null!;
    }

    public int Id { get; private set; }
    public int RepairOrderId { get; private set; }
    public int SparePartId { get; private set; }
    public SparePart SparePart { get; private set; }
    public int QuantityConsumed { get; private set; }
    public int QuantityReturned { get; private set; }
    public decimal UnitSellingPrice { get; private set; }
    public decimal UnitPurchasePrice { get; private set; }

    /// <summary>Consumed minus returned: what stays used (and billable) on the repair.</summary>
    public int NetQuantity => QuantityConsumed - QuantityReturned;

    /// <summary>What could still be returned to stock.</summary>
    public int Returnable => NetQuantity;

    public decimal LineTotal => NetQuantity * UnitSellingPrice;

    internal static RepairPart Create(SparePart part) =>
        new() { SparePart = part, SparePartId = part.Id, UnitSellingPrice = part.SellingPrice, UnitPurchasePrice = part.PurchasePrice };

    internal void Consume(int quantity) => QuantityConsumed += quantity;

    internal void Return(int quantity) => QuantityReturned += quantity;
}
