using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class InventoryPage : ListPage<SparePartListItem>
{
    private readonly InventoryService _inventory;
    private readonly Label _partCount = MetricCard.Value();
    private readonly Label _purchaseValue = MetricCard.Value();
    private readonly Label _lowCount = MetricCard.Value();
    private readonly Label _outCount = MetricCard.Value();
    private readonly Label _resultCount = new()
    {
        Dock = DockStyle.Bottom, Height = Theme.Space.Xxl, Font = Theme.Type.Caption,
        TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Colors.TextSecondary, Visible = false,
    };
    private readonly (InventoryFilter Filter, Button Button)[] _filters;
    private InventoryFilter _selectedFilter;
    private InventorySummary? _summary;

    public InventoryPage(MainForm shell, InventoryService inventory, int staffAccountId)
        : this(inventory, staffAccountId,
            async item => await shell.PushAsync(item.Name, () => new SparePartPage(shell, inventory, staffAccountId, item.Id)),
            new FlowLayoutPanel
            {
                AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Top, Margin = Padding.Empty,
                Padding = new Padding(0, (Theme.Sizes.ControlHeight - Theme.Sizes.FilterButtonHeight) / 2, 0, 0),
            },
            Grids.OpenArrow(Strings.Details), Buttons.Danger(Strings.Delete, 74)) { }

    private InventoryPage(InventoryService inventory, int staffAccountId, Action<SparePartListItem> open,
        FlowLayoutPanel filters, DataGridViewLinkColumn details, Button delete)
        : base(Strings.InventoryTitle, Strings.InventorySearchHint, Strings.InventoryAdd, Strings.NoSpareParts,
            filters, [delete], rowAction: (details, open), subtitle: Strings.InventorySubtitle)
    {
        _inventory = inventory;
        _filters =
        [
            (InventoryFilter.All, Buttons.Filter(Strings.AllFilter, 56)),
            (InventoryFilter.Low, Buttons.Filter(Strings.StockLow, 70)),
            (InventoryFilter.OutOfStock, Buttons.Filter(Strings.InventoryOutFilter, 58)),
            (InventoryFilter.Available, Buttons.Filter(Strings.StockOk, 64)),
        ];
        foreach (var (filter, button) in _filters)
        {
            button.TabStop = true;
            button.Click += (_, _) => SelectFilter(filter);
            filters.Controls.Add(button);
        }
        UpdateFilters();

        var name = Grids.Column("name", Strings.InventoryPartColumn, 1.65f);
        name.DefaultCellStyle.Font = Theme.Type.Emphasis;
        var quantity = Grids.Number("quantity", Strings.Quantity, .65f);
        quantity.DefaultCellStyle.Font = Theme.Type.Emphasis;
        Grid.Columns.AddRange(name, Grids.Column("sku", Strings.Sku, 1.2f), quantity,
            Grids.Number("min", Strings.MinStock, .85f),
            Grids.Number("purchase", Format.MoneyHeader(Strings.InventoryPurchaseColumn)),
            Grids.Number("selling", Format.MoneyHeader(Strings.InventorySellingColumn)),
            Grids.Column("status", Strings.StockStatus, 1.4f), details);
        Grid.HandleCreated += (_, _) => SizeColumns();
        Grid.DpiChangedAfterParent += (_, _) => SizeColumns();
        Grid.Parent!.Controls.Add(_resultCount);

        AddHeaderRow(ListControls.Row(Theme.Sizes.KpiCardHeight,
            MetricCard.Create(Strings.InventoryPartCount, Strings.InventoryRegisteredParts, _partCount,
                OutlineIcons.Stock, Theme.Colors.Brown, Theme.Colors.BrownTint, () => SelectFilter(InventoryFilter.All)),
            MetricCard.Create(Strings.InventoryPurchaseValue, Format.MoneyHeader(Strings.InventoryAtPurchasePrice), _purchaseValue,
                "M3 6h18v12H3zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6", Theme.Colors.Success, Theme.Colors.SuccessTint),
            MetricCard.Create(Strings.InventoryLowStock, Strings.InventoryNeedsRestock, _lowCount,
                "M12 3 2 20h20zM12 9v4m0 3v.1", Theme.Colors.Warning, Theme.Colors.WarningTint,
                () => SelectFilter(InventoryFilter.Low)),
            MetricCard.Create(Strings.InventoryOutOfStock, Strings.InventoryUnavailable, _outCount,
                OutlineIcons.Stock, Theme.Colors.Error, Theme.Colors.ErrorTint, () => SelectFilter(InventoryFilter.OutOfStock))));
        ShowSummary(null);

        Bind(Keys.Delete, delete);
        CreateButton.Click += (_, _) =>
        {
            using var form = new SparePartEditForm(inventory, staffAccountId);
            if (form.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
        delete.Click += (_, _) =>
        {
            if (Selected is not { } item) return;
            using var dialog = ConfirmDelete(inventory, item.Id, item.Name, item.Version);
            if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
    }

    private void SizeColumns()
    {
        int[] minimumWidths = [136, 94, 66, 80, 93, 93, 128, 44];
        var inset = new Padding(Theme.Scale(Grid, Theme.Space.Sm), 0, Theme.Scale(Grid, Theme.Space.Sm), 0);
        foreach (DataGridViewColumn column in Grid.Columns)
        {
            column.MinimumWidth = Theme.Scale(Grid, minimumWidths[column.Index]);
            column.HeaderCell.Style.Padding = column.DefaultCellStyle.Padding = inset;
        }
    }

    private void SelectFilter(InventoryFilter filter)
    {
        if (_selectedFilter == filter) return;
        _selectedFilter = filter;
        UpdateFilters();
        RefreshList();
    }

    private void UpdateFilters()
    {
        foreach (var (filter, button) in _filters)
            button.Type = filter == _selectedFilter ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default;
    }

    protected override bool ShowFilteredEmpty(EmptyState empty)
    {
        if (_selectedFilter == InventoryFilter.All || _summary?.PartCount == 0) return false;
        empty.Display(Strings.NoInventoryFilterMatches, Strings.ClearFilter, () => SelectFilter(InventoryFilter.All));
        return true;
    }

    protected override async Task<ListResult> LoadItemsAsync(string term, CancellationToken token)
    {
        var overview = await _inventory.GetOverviewAsync(term, _selectedFilter, token);
        return new(overview.Items, () =>
        {
            ShowSummary(overview.Summary);
            _resultCount.Text = string.Format(Strings.InventoryResultCount, overview.Items.Count, overview.Summary.PartCount);
            _resultCount.Show();
        });
    }

    protected override void ShowLoadFailure(string error)
    {
        ShowSummary(null);
        _resultCount.Hide();
        base.ShowLoadFailure(error);
    }

    private void ShowSummary(InventorySummary? summary)
    {
        _summary = summary;
        _partCount.Text = summary?.PartCount.ToString() ?? "—";
        _purchaseValue.Text = summary is null ? "—" : Format.Money(summary.PurchaseValue);
        _lowCount.Text = summary?.LowStockCount.ToString() ?? "—";
        _outCount.Text = summary?.OutOfStockCount.ToString() ?? "—";
    }

    protected override int Id(SparePartListItem item) => item.Id;

    protected override object[] Cells(SparePartListItem item)
    {
        var badge = StatusBadge.Stock(item.Quantity, item.IsLowStock);
        badge = item.Status switch
        {
            Business.StockStatus.OutOfStock => badge with { Text = Strings.InventoryOutBadge },
            Business.StockStatus.Low => badge with { Text = Strings.InventoryLowStock },
            _ => badge,
        };
        return [item.Name, item.Sku, item.Quantity, item.MinStock,
            Format.Money(item.PurchasePrice), Format.Money(item.SellingPrice), badge];
    }

    internal static ConfirmDialog ConfirmDelete(InventoryService inventory, int id, string name, uint version)
        => new(Strings.DeletePart, string.Format(Strings.SparePartDeleteConfirm, name), Strings.Delete,
            () => inventory.DeleteAsync(id, version), danger: true);
}
