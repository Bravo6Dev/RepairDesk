using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomersPage : ListPage<CustomerListItem>
{
    private readonly CustomerService _customers;

    public CustomersPage(CustomerService customers, Func<CustomerListItem, Task> open)
        : base(Strings.CustomersTitle, Strings.SearchHint, Strings.CustomerAdd, Strings.NoCustomers,
            item => _ = open(item), subtitle: Strings.CustomersSubtitle)
    {
        _customers = customers;
        var name = Grids.Column("name", Strings.CustomerName, 1.5f);
        name.DefaultCellStyle.Font = Theme.Type.Emphasis;
        Grid.Columns.AddRange(
            name,
            Grids.Column("phone", Strings.Phone, 1.2f),
            Grids.Column("email", Strings.Email, 1.6f),
            Grids.Column("address", Strings.Address, 1.5f));
        CreateButton.Click += (_, _) => Edit(null);
        AddRowActions(async item => await EditAsync(item), item =>
        {
            using var dialog = CustomerEditForm.ConfirmDelete(customers, item.Id, item.FullName, item.Version);
            if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        });
    }

    protected override async Task<ListResult> LoadItemsAsync(string term, CancellationToken token)
        => new(await _customers.SearchAsync(term, token));

    protected override int Id(CustomerListItem item) => item.Id;
    protected override object[] Cells(CustomerListItem item) =>
        [item.FullName, item.Phone, item.Email ?? "—", item.Address ?? "—"];

    private async Task EditAsync(CustomerListItem item)
    {
        Enabled = false;
        CustomerDetail? detail = null;
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(item.Id),
            message => error = message);
        if (IsDisposed) return;
        Enabled = true;
        if (outcome == ActionOutcome.Stale) RefreshList();
        else if (detail == null) ShowLoadFailure(error);
        else Edit(detail);
    }

    private void Edit(CustomerDetail? customer)
    {
        using var form = new CustomerEditForm(_customers, customer);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
    }
}
