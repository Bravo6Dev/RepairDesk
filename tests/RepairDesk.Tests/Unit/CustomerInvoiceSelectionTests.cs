using RepairDesk.Business;
using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class CustomerInvoiceSelectionTests
{
    [Fact]
    public void IndividualSelectionsAreReturnedInDisplayOrder()
    {
        RepairInvoiceReport[] invoices = [Invoice(8), Invoice(6), Invoice(9)];
        var selection = new CustomerInvoiceSelection(invoices);

        Assert.Equal(0, selection.Count);
        selection.SetSelected(9, true);
        Assert.Equal([9], selection.GetSelected().Select(i => i.InvoiceId));
        selection.SetSelected(8, true);
        Assert.Equal(2, selection.Count);
        Assert.Equal([8, 9], selection.GetSelected().Select(i => i.InvoiceId));
        selection.SetSelected(9, false);
        Assert.Equal([8], selection.GetSelected().Select(i => i.InvoiceId));
    }

    [Fact]
    public void SelectAllAndClearAllApplyToTheCurrentCustomersInvoices()
    {
        var selection = new CustomerInvoiceSelection([Invoice(8), Invoice(6), Invoice(9)]);
        selection.SetSelected(6, true);

        selection.SetAll(true);
        Assert.Equal(3, selection.Count);
        Assert.Equal([8, 6, 9], selection.GetSelected().Select(i => i.InvoiceId));

        selection.SetAll(false);
        Assert.Equal(0, selection.Count);
        Assert.Empty(selection.GetSelected());
        Assert.Equal(3, selection.Invoices.Count);
    }

    private static RepairInvoiceReport Invoice(int id) => new(id, $"INV-{id}", id, $"R-{id}",
        "أحمد سالم", "0910000000", "Dell XPS", null, DateTime.UnixEpoch, 40m, 40m, 0m, 40m, 0m, [], []);
}
