using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Spare parts list with search, low-stock filter, add/edit/delete, stock in, adjustment and movements.</summary>
internal sealed class InventoryPage : ShellPage
{
    private readonly InventoryService _inventory;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _search = new() { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, PlaceholderText = Strings.InventorySearchHint, Margin = new Padding(3, 8, 3, 3) };
    private readonly CheckBox _lowOnly = new() { Text = Strings.LowStockOnly, AutoSize = true, RightToLeft = RightToLeft.Yes, Anchor = AnchorStyles.Right, Margin = new Padding(3, 10, 3, 3) };
    private readonly AntdUI.Button _searchButton = FormBuilder.ActionButton(Strings.Search, AntdUI.TTypeMini.Primary, 90);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly AntdUI.Button _add = FormBuilder.ActionButton(Strings.Add, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _edit = FormBuilder.ActionButton(Strings.Edit);
    private readonly AntdUI.Button _delete = FormBuilder.ActionButton(Strings.Delete);
    private readonly AntdUI.Button _stockIn = FormBuilder.ActionButton(Strings.StockIn, width: 130);
    private readonly AntdUI.Button _adjust = FormBuilder.ActionButton(Strings.StockAdjust);
    private readonly AntdUI.Button _movements = FormBuilder.ActionButton(Strings.Movements);
    private int _loadSequence;
    private bool _busy;
    public override bool IsWriting => _busy;

    public InventoryPage(InventoryService inventory, int staffAccountId)
    {
        BindListShortcuts(_search, _grid, _searchButton, _add, _edit, _delete);
        _inventory = inventory;
        _staffAccountId = staffAccountId;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.InventoryTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Top, Height = 40 };

        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            ColumnCount = 3,
            RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Absolute, 110) },
        };
        searchRow.Controls.Add(_search, 0, 0);
        searchRow.Controls.Add(_lowOnly, 1, 0);
        searchRow.Controls.Add(_searchButton, 2, 0);

        _grid.Columns.AddRange(
            FormBuilder.Column("name", Strings.PartName, 2f),
            FormBuilder.Column("sku", Strings.Sku, 1.2f),
            FormBuilder.Column("category", Strings.Category, 1f),
            FormBuilder.Column("purchase", Strings.PurchasePrice, 1f),
            FormBuilder.Column("selling", Strings.SellingPrice, 1f),
            FormBuilder.Column("quantity", Strings.Quantity, 0.7f),
            FormBuilder.Column("min", Strings.MinStock, 0.7f),
            FormBuilder.Column("status", Strings.StockStatus, 0.8f));

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_empty);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.AddRange([_add, _edit, _delete, _stockIn, _adjust, _movements]);

        Controls.Add(gridHost);
        Controls.Add(bar);
        Controls.Add(searchRow);
        Controls.Add(title);

        _searchButton.Click += async (_, _) => await ReloadAsync();
        _lowOnly.CheckedChanged += async (_, _) => await ReloadAsync();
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
        _stockIn.Click += async (_, _) => await ChangeStockAsync(isAdjustment: false);
        _adjust.Click += async (_, _) => await ChangeStockAsync(isAdjustment: true);
        _movements.Click += (_, _) => ShowMovements();
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditAsync();
            }
        };
        _grid.SelectionChanged += (_, _) => UpdateButtons();
        UpdateButtons();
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

    private SparePartListItem? Selected => _grid.CurrentRow?.Tag as SparePartListItem;

    private async Task ReloadAsync()
    {
        var sequence = ++_loadSequence; // a slower, older search must not overwrite a newer one
        var term = _search.Text;
        var lowOnly = _lowOnly.Checked;
        var selectedId = Selected?.Id;

        IReadOnlyList<SparePartListItem>? items = null;
        _empty.Text = Strings.Loading;
        _empty.Visible = true;
        _empty.BringToFront();
        var outcome = await Dialogs.RunAsync(this, async () => items = await _inventory.ListAsync(term, lowOnly, _cts.Token));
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
            var index = _grid.Rows.Add(
                item.Name, item.Sku, item.Category,
                Format.Money(item.PurchasePrice), Format.Money(item.SellingPrice),
                item.Quantity, item.MinStock, item.IsLowStock ? Strings.StockLow : Strings.StockOk);
            var row = _grid.Rows[index];
            row.Tag = item;
            if (item.IsLowStock)
            {
                row.Cells["status"].Style.ForeColor = Theme.Colors.Error;
                row.Cells["quantity"].Style.ForeColor = Theme.Colors.Error;
            }

            if (item.Id == selectedId)
            {
                _grid.CurrentCell = row.Cells[0];
            }
        }

        _empty.Text = !string.IsNullOrWhiteSpace(term) ? Strings.NoSearchResults
            : lowOnly ? Strings.NoLowStock
            : Strings.NoSpareParts;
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
        _add.Enabled = !_busy;
        foreach (var button in new[] { _edit, _delete, _stockIn, _adjust, _movements })
        {
            button.Enabled = !_busy && hasSelection;
        }
    }

    private async Task AddAsync()
    {
        using var form = new SparePartEditForm(_inventory, _staffAccountId);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    /// <summary>Reads the part fresh so a dialog edits what the user sees and sends back that row's version.</summary>
    private async Task<SparePartDetail?> LoadSelectedAsync(SparePartListItem item)
    {
        SparePartDetail? detail = null;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _inventory.GetAsync(item.Id, _cts.Token));
        if (outcome == ActionOutcome.Succeeded && detail is not null)
        {
            return detail;
        }

        await ReloadAsync();
        return null;
    }

    private async Task EditAsync()
    {
        if (_busy || Selected is not { } item || await LoadSelectedAsync(item) is not { } detail)
        {
            return;
        }

        using var form = new SparePartEditForm(_inventory, _staffAccountId, detail);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task ChangeStockAsync(bool isAdjustment)
    {
        if (_busy || Selected is not { } item || await LoadSelectedAsync(item) is not { } detail)
        {
            return;
        }

        using var form = new StockChangeForm(_inventory, _staffAccountId, detail, isAdjustment);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private void ShowMovements()
    {
        if (Selected is not { } item)
        {
            return;
        }

        using var form = new MovementsForm(_inventory, item);
        form.ShowDialog(FindForm());
    }

    private async Task DeleteAsync()
    {
        if (_busy || Selected is not { } item)
        {
            return;
        }

        if (!Dialogs.Confirm(this, string.Format(Strings.SparePartDeleteConfirm, item.Name)))
        {
            return;
        }

        _busy = true;
        UpdateButtons();
        await Dialogs.RunAsync(this, () => _inventory.DeleteAsync(item.Id, item.Version, _cts.Token));
        _busy = false;
        if (!IsDisposed)
        {
            await ReloadAsync(); // refresh after success, refusal or conflict alike
        }
    }
}
