namespace RepairDesk.DataAccess.Entities;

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

    public int NetQuantity => QuantityConsumed - QuantityReturned;

    public int Returnable => NetQuantity;

    public decimal LineTotal => NetQuantity * UnitSellingPrice;

    internal static RepairPart Create(SparePart part) =>
        new() { SparePart = part, SparePartId = part.Id, UnitSellingPrice = part.SellingPrice, UnitPurchasePrice = part.PurchasePrice };

    internal void Consume(int quantity) => QuantityConsumed += quantity;

    internal void Return(int quantity) => QuantityReturned += quantity;
}
