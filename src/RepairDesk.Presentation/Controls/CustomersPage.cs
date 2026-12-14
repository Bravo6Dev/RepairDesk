using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Customer list with search, add, edit, delete and a details dialog (devices and repair history).</summary>
internal sealed class CustomersPage : ShellPage
{
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _search = new() { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, PlaceholderText = Strings.SearchHint, Margin = new Padding(3, 8, 3, 3) };
    private readonly AntdUI.Button _searchButton = FormBuilder.ActionButton(Strings.Search, AntdUI.TTypeMini.Primary, 90);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly AntdUI.Button _add = FormBuilder.ActionButton(Strings.Add, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _edit = FormBuilder.ActionButton(Strings.Edit);
    private readonly AntdUI.Button _delete = FormBuilder.ActionButton(Strings.Delete);
    private readonly AntdUI.Button _details = FormBuilder.ActionButton(Strings.Details);
    private int _loadSequence;
    private bool _busy;
    public override bool IsWriting => _busy;

    public CustomersPage(CustomerService customers, DeviceService devices)
    {
        BindListShortcuts(_search, _grid, _searchButton, _add, _details, _delete);
        _customers = customers;
        _devices = devices;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.CustomersTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Top, Height = 40 };

        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            ColumnCount = 2,
            RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 110) },
        };
        searchRow.Controls.Add(_search, 0, 0);
        searchRow.Controls.Add(_searchButton, 1, 0);

        _grid.Columns.AddRange(
            FormBuilder.Column("name", Strings.FullName, 2f),
            FormBuilder.Column("phone", Strings.Phone),
            FormBuilder.Column("email", Strings.Email, 1.5f),
            FormBuilder.Column("devices", Strings.DeviceCount, 0.6f));

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_empty);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.AddRange([_add, _edit, _delete, _details]);

        Controls.Add(gridHost);
        Controls.Add(bar);
        Controls.Add(searchRow);
        Controls.Add(title);

        _searchButton.Click += async (_, _) => await ReloadAsync();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await ReloadAsync();
            }
        };
        _add.Click += async (_, _) => await AddAsync();
        _edit.Click += async (_, _) => await EditAsync();
        _delete.Click += async (_, _) => await DeleteAsync();
        _details.Click += async (_, _) => await ShowDetailsAsync();
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await ShowDetailsAsync();
            }
        };
        _grid.SelectionChanged += (_, _) => UpdateButtons();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            await ReloadAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Cancel();
            _cts.Dispose();
        }

        base.Dispose(disposing);
    }

    private CustomerListItem? Selected => _grid.CurrentRow?.Tag as CustomerListItem;

    private async Task ReloadAsync()
    {
        var sequence = ++_loadSequence; // a slower, older search must not overwrite a newer one
        var term = _search.Text;
        var selectedId = Selected?.Id;

        IReadOnlyList<CustomerListItem>? items = null;
        _empty.Text = Strings.Loading;
        _empty.Visible = true;
        _empty.BringToFront();
        var outcome = await Dialogs.RunAsync(this, async () => items = await _customers.SearchAsync(term, _cts.Token));
        if (IsDisposed || sequence != _loadSequence)
        {
            return;
        }

        _grid.Rows.Clear();
        if (outcome != ActionOutcome.Succeeded || items is null)
        {
            _empty.Text = Strings.DatabaseError;
            UpdateButtons();
            return;
        }

        foreach (var item in items)
        {
            var index = _grid.Rows.Add(item.FullName, item.Phone, item.Email ?? "-", item.DeviceCount);
            _grid.Rows[index].Tag = item;
            if (item.Id == selectedId)
            {
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
            }
        }

        _empty.Text = string.IsNullOrWhiteSpace(term) ? Strings.NoCustomers : Strings.NoSearchResults;
        _empty.Visible = items.Count == 0;
        if (items.Count > 0)
        {
            _grid.BringToFront();
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var hasSelection = Selected is not null;
        _edit.Enabled = !_busy && hasSelection;
        _delete.Enabled = !_busy && hasSelection;
        _details.Enabled = !_busy && hasSelection;
        _add.Enabled = !_busy;
    }

    private async Task AddAsync()
    {
        using var form = new CustomerEditForm(_customers);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task EditAsync()
    {
        if (_busy || Selected is not { } item)
        {
            return;
        }

        // Reads fresh details for the form, but the version sent back is the one in this fresh read
        // (the user edits what they are looking at in the dialog, not the older list row).
        CustomerDetail? detail = null;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(item.Id, _cts.Token));
        if (outcome != ActionOutcome.Succeeded || detail is null)
        {
            await ReloadAsync();
            return;
        }

        using var form = new CustomerEditForm(_customers, detail);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (_busy || Selected is not { } item)
        {
            return;
        }

        if (!Dialogs.Confirm(this, string.Format(Strings.CustomerDeleteConfirm, item.FullName)))
        {
            return;
        }

        _busy = true;
        UpdateButtons();
        await Dialogs.RunAsync(this, () => _customers.DeleteAsync(item.Id, item.Version, _cts.Token));
        _busy = false;
        if (!IsDisposed)
        {
            await ReloadAsync(); // refresh after success, refusal or conflict alike
        }
    }

    private async Task ShowDetailsAsync()
    {
        if (Selected is not { } item)
        {
            return;
        }

        using var form = new CustomerDetailsForm(_customers, _devices, item.Id);
        form.ShowDialog(FindForm());
        await ReloadAsync();
    }
}
