using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomersPage : ListPage<CustomerListItem>
{
    private readonly CustomerService _customers;

    public CustomersPage(CustomerService customers, Func<CustomerListItem, Task> open)
        : this(customers, open, RepairsPage.OpenColumn(Strings.Details), Buttons.Default(Strings.Edit), Buttons.Danger(Strings.Delete)) { }

    private CustomersPage(CustomerService customers, Func<CustomerListItem, Task> open,
        DataGridViewLinkColumn details, AntdUI.Button edit, AntdUI.Button delete)
        : base(Strings.CustomersTitle, Strings.SearchHint, Strings.CustomerAdd, Strings.NoCustomers,
            filter: null, actions: [edit, delete], rowAction: (details, item => _ = open(item)),
            subtitle: Strings.CustomersSubtitle)
    {
        _customers = customers;
        var name = Grids.Column("name", Strings.CustomerName, 1.5f);
        name.DefaultCellStyle.Font = Theme.Type.Emphasis;
        details.MinimumWidth = 48;
        Grid.Columns.AddRange(
            name,
            Grids.Column("phone", Strings.Phone, 1.2f),
            Grids.Column("email", Strings.Email, 1.6f),
            Grids.Column("address", Strings.Address, 1.5f),
            details);
        Bind(Keys.Delete, delete);
        CreateButton.Click += (_, _) => Edit(null);
        edit.Click += async (_, _) => await EditSelectedAsync(edit);
        delete.Click += (_, _) =>
        {
            if (Selected is not { } item) return;
            using var dialog = CustomerEditForm.ConfirmDelete(customers, item.Id, item.FullName, item.Version);
            if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
    }

    protected override async Task<ListResult> LoadItemsAsync(string term, CancellationToken token)
        => new(await _customers.SearchAsync(term, token));

    protected override int Id(CustomerListItem item) => item.Id;
    protected override object[] Cells(CustomerListItem item) =>
        [item.FullName, item.Phone, item.Email ?? "—", item.Address ?? "—"];

    private async Task EditSelectedAsync(AntdUI.Button edit)
    {
        if (Selected is not { } item || !Enabled) return;
        Enabled = false;
        edit.Loading = true;
        CustomerDetail? detail = null;
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(item.Id),
            message => error = message);
        if (IsDisposed) return;
        edit.Loading = false;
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
