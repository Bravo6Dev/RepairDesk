using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomersPage : ListPage<CustomerListItem>
{
    private readonly CustomerService _customers;

    public CustomersPage(CustomerService customers, Func<CustomerListItem, Task> open)
        : this(customers, open, Buttons.Default(Strings.Details), Buttons.Default(Strings.Edit), Buttons.DangerText(Strings.Delete)) { }

    private CustomersPage(CustomerService customers, Func<CustomerListItem, Task> open,
        AntdUI.Button details, AntdUI.Button edit, AntdUI.Button delete)
        : base(Strings.CustomersTitle, Strings.SearchHint, Strings.CustomerNew, Strings.NoCustomers, details, edit, delete)
    {
        _customers = customers;
        Grid.Columns.AddRange(
            Grids.Column("name", Strings.FullName, 2),
            Grids.Column("phone", Strings.Phone, 1.4f),
            Grids.Column("email", Strings.Email, 2, priority: 1),
            Grids.Number("devices", Strings.DeviceCount));
        Bind(Keys.Delete, delete);
        CreateButton.Click += (_, _) => Edit(null);
        details.Click += async (_, _) =>
        {
            if (Selected is not { } item) return;
            await open(item);
            if (!IsDisposed && !Visible) VisibleChanged += RefreshOnReturn;
        };
        edit.Click += async (_, _) => await EditSelectedAsync(edit);
        delete.Click += (_, _) =>
        {
            if (Selected is not { } item) return;
            using var dialog = CustomerEditForm.ConfirmDelete(customers, item.Id, item.FullName, item.Version);
            if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
    }

    private void RefreshOnReturn(object? sender, EventArgs e)
    {
        if (!Visible) return;
        VisibleChanged -= RefreshOnReturn;
        RefreshList();
    }

    protected override Task<IReadOnlyList<CustomerListItem>> LoadItemsAsync(string term, CancellationToken token)
        => _customers.SearchAsync(term, token);

    protected override int Id(CustomerListItem item) => item.Id;
    protected override object[] Cells(CustomerListItem item) =>
        [item.FullName, item.Phone, item.Email ?? "-", item.DeviceCount];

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
