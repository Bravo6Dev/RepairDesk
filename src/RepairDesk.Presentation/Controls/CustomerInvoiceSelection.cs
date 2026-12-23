using RepairDesk.Business;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomerInvoiceSelection(IReadOnlyList<RepairInvoiceReport> invoices)
{
    private readonly HashSet<int> _selected = [];

    public IReadOnlyList<RepairInvoiceReport> Invoices { get; } = invoices;
    public int Count => _selected.Count;

    public bool IsSelected(int invoiceId) => _selected.Contains(invoiceId);

    public bool SetSelected(int invoiceId, bool selected) =>
        selected ? _selected.Add(invoiceId) : _selected.Remove(invoiceId);

    public void SetAll(bool selected)
    {
        if (selected) _selected.UnionWith(Invoices.Select(invoice => invoice.InvoiceId));
        else _selected.Clear();
    }

    public RepairInvoiceReport[] GetSelected() =>
        Invoices.Where(invoice => IsSelected(invoice.InvoiceId)).ToArray();
}
