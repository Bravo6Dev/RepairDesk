namespace RepairDesk.DataAccess.Entities;

public class InvoiceLine
{
    private InvoiceLine()
    {
        PartName = string.Empty;
        Sku = string.Empty;
    }

    public int Id { get; private set; }
    public int InvoiceId { get; private set; }
    public string PartName { get; private set; }
    public string Sku { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }

    internal static InvoiceLine From(RepairPart part) =>
        new()
        {
            PartName = part.SparePart.Name,
            Sku = part.SparePart.Sku,
            Quantity = part.NetQuantity,
            UnitPrice = part.UnitSellingPrice,
            LineTotal = part.LineTotal,
        };
}
