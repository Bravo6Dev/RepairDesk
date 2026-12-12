namespace RepairDesk.DataAccess.Entities;

/// <summary>A part line copied from the repair's usage at invoice creation. No link to the catalog, so later edits never change it.</summary>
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
