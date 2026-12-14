using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Repair list with search and active-only filter; reception and the details form open from here.</summary>
internal sealed class RepairsPage : ShellPage
{
    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly TechnicianService _technicians;
    private readonly InventoryService _inventory;
    private readonly BillingService _billing;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _search = new() { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, PlaceholderText = Strings.RepairSearchHint, Margin = new Padding(3, 8, 3, 3) };
    private readonly CheckBox _activeOnly = new() { Text = Strings.ActiveOnly, AutoSize = true, Checked = true, RightToLeft = RightToLeft.Yes, Anchor = AnchorStyles.Right, Margin = new Padding(3, 10, 3, 3) };
    private readonly AntdUI.Button _searchButton = FormBuilder.ActionButton(Strings.Search, AntdUI.TTypeMini.Primary, 90);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly AntdUI.Button _receive = FormBuilder.ActionButton(Strings.ReceiveDevice, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _open = FormBuilder.ActionButton(Strings.OpenRepair);
    private int _loadSequence;

    public RepairsPage(RepairService repairs, CustomerService customers, TechnicianService technicians, InventoryService inventory, BillingService billing, int staffAccountId)
    {
        BindListShortcuts(_search, _grid, _searchButton, _receive, _open);
        _repairs = repairs;
        _customers = customers;
        _technicians = technicians;
        _inventory = inventory;
        _billing = billing;
        _staffAccountId = staffAccountId;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.RepairsTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Top, Height = 40 };
        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 44, ColumnCount = 3, RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Absolute, 110) },
        };
        searchRow.Controls.Add(_search, 0, 0);
        searchRow.Controls.Add(_activeOnly, 1, 0);
        searchRow.Controls.Add(_searchButton, 2, 0);

        _grid.Columns.AddRange(
            FormBuilder.Column("number", Strings.RepairNumber, 0.9f),
            FormBuilder.Column("status", Strings.Status, 1f),
            FormBuilder.Column("customer", Strings.Customer, 1.4f),
            FormBuilder.Column("device", Strings.Device, 1.4f),
            FormBuilder.Column("technician", Strings.Technician, 1.2f),
            FormBuilder.Column("issue", Strings.ReportedIssue, 2f),
            FormBuilder.Column("received", Strings.ReceivedAt, 1.1f));

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_empty);
        var bar = FormBuilder.ButtonBar();
        bar.Controls.AddRange([_receive, _open]);

        Controls.Add(gridHost);
        Controls.Add(bar);
        Controls.Add(searchRow);
        Controls.Add(title);

        _searchButton.Click += async (_, _) => await ReloadAsync();
        _activeOnly.CheckedChanged += async (_, _) => await ReloadAsync();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await ReloadAsync();
            }
        };
        _receive.Click += async (_, _) => await ReceiveAsync();
        _open.Click += async (_, _) => await OpenAsync();
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await OpenAsync();
            }
        };
        _grid.SelectionChanged += (_, _) => _open.Enabled = Selected is not null;
        _open.Enabled = false;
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

    private RepairListItem? Selected => _grid.CurrentRow?.Tag as RepairListItem;

    private async Task ReloadAsync(int? selectId = null)
    {
        var sequence = ++_loadSequence; // a slower, older search must not overwrite a newer one
        var term = _search.Text;
        var activeOnly = _activeOnly.Checked;
        var selectedId = selectId ?? Selected?.Id;

        IReadOnlyList<RepairListItem>? items = null;
        _empty.Text = Strings.Loading;
        _empty.Visible = true;
        _empty.BringToFront();
        var outcome = await Dialogs.RunAsync(this, async () => items = await _repairs.ListAsync(term, activeOnly, _cts.Token));
        if (IsDisposed || sequence != _loadSequence)
        {
            return;
        }

        _grid.Rows.Clear();
        if (outcome != ActionOutcome.Succeeded || items is null)
        {
            _empty.Text = Strings.DatabaseError;
            return;
        }

        foreach (var item in items)
        {
            var index = _grid.Rows.Add(
                item.RepairNumber, Strings.RepairStatusName(item.Status), item.CustomerName, item.DeviceName,
                item.TechnicianName ?? Strings.NoTechnicianAssigned, item.ReportedIssue,
                Format.Date(item.ReceivedAtUtc.ToLocalTime()));
            _grid.Rows[index].Tag = item;
            if (item.Id == selectedId)
            {
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
            }
        }

        _empty.Text = string.IsNullOrWhiteSpace(term) ? Strings.NoRepairsYet : Strings.NoSearchResults;
        _empty.Visible = items.Count == 0;
        if (items.Count > 0)
        {
            _grid.BringToFront();
        }

        _open.Enabled = Selected is not null;
    }

    private async Task ReceiveAsync()
    {
        using var form = new ReceiveRepairForm(_repairs, _customers, _staffAccountId);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await ReloadAsync(form.CreatedId);
        }
    }

    private async Task OpenAsync()
    {
        if (Selected is not { } item)
        {
            return;
        }

        using var form = new RepairDetailsForm(_repairs, _technicians, _inventory, _billing, item.Id, _staffAccountId);
        form.ShowDialog(FindForm());
        if (!IsDisposed)
        {
            await ReloadAsync(item.Id); // whatever happened inside, show the current list
        }
    }
}
