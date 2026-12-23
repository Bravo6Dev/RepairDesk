using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairsPage : ListPage<RepairListItem>
{
    private readonly RepairService _repairs;
    private readonly (RepairListFilter Filter, Button Button, string Label)[] _filters;
    private RepairListFilter _selected;
    private IReadOnlyList<RepairListItem>? _results;

    public RepairsPage(RepairService repairs, Action<int> open, Action receive, RepairListFilter filter = RepairListFilter.Active)
        : this(repairs, open, receive, filter, OpenColumn()) { }

    private RepairsPage(RepairService repairs, Action<int> open, Action receive, RepairListFilter filter,
        DataGridViewLinkColumn openColumn)
        : base(Strings.RepairsTitle, Strings.RepairSearchHint, Strings.ReceiveDevice, Strings.NoRepairsYet,
            filter: null, actions: [], rowAction: (openColumn, order => open(order.Id)))
    {
        _repairs = repairs;
        ConfigureGrid(Grid, openColumn);
        _filters =
        [
            Filter(RepairListFilter.Active, Strings.ActiveFilter),
            Filter(RepairListFilter.AwaitingApproval, Strings.RepairStatusName(RepairStatus.AwaitingApproval)),
            Filter(RepairListFilter.InProgress, Strings.RepairInProgressFilter),
            Filter(RepairListFilter.Completed, Strings.CompletedCount),
            Filter(RepairListFilter.All, Strings.AllFilter),
        ];
        _selected = filter;
        AddHeaderRow(ListControls.Row(Theme.Sizes.FilterButtonHeight + Theme.Space.Md,
            _filters.Select(item => item.Button).ToArray()));
        UpdateFilters();
        CreateButton.Click += (_, _) => receive();
    }

    internal static DataGridViewLinkColumn OpenColumn(string caption = Strings.OpenRepair) => new DataGridViewLinkColumn
        {
            CellTemplate = new OpenOrderCell { ToolTipText = caption },
            Text = caption,
            Name = "open",
            HeaderText = " ",
            UseColumnTextForLinkValue = true,
            LinkBehavior = LinkBehavior.NeverUnderline,
            LinkColor = Theme.Colors.Primary,
            ActiveLinkColor = Theme.Colors.PrimaryHover,
            TrackVisitedState = false,
            FillWeight = 48,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter },
        };

    internal static void ConfigureGrid(DataGridView grid, DataGridViewLinkColumn openColumn)
    {
        var number = Grids.Column("number", Strings.RepairListNumber, 1.20f);
        number.DefaultCellStyle.Font = Theme.Type.Emphasis;
        number.DefaultCellStyle.ForeColor = Theme.Colors.Primary;
        var customer = Grids.Column("customer", Strings.Customer, 1.20f);
        customer.DefaultCellStyle.Font = Theme.Type.Emphasis;
        grid.Columns.AddRange(number, customer,
            Grids.Column("device", Strings.Device, 1.42f),
            Grids.Column("status", Strings.Status, 1.50f),
            Grids.Column("technician", Strings.Technician, 1.10f),
            Grids.Column("received", Strings.ReceivedAt, 1.10f),
            openColumn);
        grid.HandleCreated += (_, _) => SizeColumns(grid);
        grid.DpiChangedAfterParent += (_, _) => SizeColumns(grid);
    }

    private static void SizeColumns(DataGridView grid)
    {
        int[] minimumWidths = [108, 84, 96, 132, 78, 90, 48];
        var inset = new Padding(Theme.Scale(grid, Theme.Space.Sm), 0, Theme.Scale(grid, Theme.Space.Sm), 0);
        foreach (DataGridViewColumn column in grid.Columns)
        {
            column.MinimumWidth = Theme.Scale(grid, minimumWidths[column.Index]);
            column.HeaderCell.Style.Padding = column.DefaultCellStyle.Padding = inset;
        }
    }

    private (RepairListFilter, Button, string) Filter(RepairListFilter filter, string label)
    {
        var button = FilterButton(label);
        button.Click += (_, _) => SelectFilter(filter);
        return (filter, button, label);
    }

    private static Button FilterButton(string label)
    {
        var button = Buttons.Filter(label);
        button.AutoSizeMode = AntdUI.TAutoSize.Width;
        button.Anchor = AnchorStyles.None;
        button.TabStop = true;
        return button;
    }

    private void SelectFilter(RepairListFilter filter)
    {
        _selected = filter;
        UpdateFilters();
    }

    private void UpdateFilters()
    {
        foreach (var (filter, button, label) in _filters)
        {
            var selected = filter == _selected;
            var rows = _results == null ? null : filter.Rows(_results);
            button.Text = rows == null ? label : $"{label}  ·  {rows.Count}";
            button.Type = selected ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default;
            if (selected && rows != null) base.DisplayItems(rows);
        }
    }

    protected override void ShowLoadFailure(string error)
    {
        _results = null;
        UpdateFilters();
        base.ShowLoadFailure(error);
    }

    protected override bool ShowFilteredEmpty(EmptyState empty)
    {
        if (_results is { Count: 0 }) return false;
        empty.Display(Strings.NoSearchResults, Strings.ClearFilter, () => SelectFilter(RepairListFilter.All));
        return true;
    }

    protected override async Task<ListResult> LoadItemsAsync(string term, CancellationToken token)
    {
        _results = null;
        return new(await _repairs.ListAsync(term, activeOnly: false, token));
    }

    protected override void DisplayItems(IReadOnlyList<RepairListItem> items)
    {
        _results = items;
        UpdateFilters();
    }

    protected override int Id(RepairListItem item) => item.Id;
    protected override object[] Cells(RepairListItem item) => OrderCells(item);

    internal static object[] OrderCells(RepairListItem item) =>
        [item.RepairNumber, item.CustomerName, item.DeviceName, RepairBadge(item.Status),
         item.TechnicianName ?? Strings.NoTechnicianAssigned, Format.Date(item.ReceivedAtUtc.ToLocalTime())];

    private static StatusBadge RepairBadge(RepairStatus status)
    {
        var badge = StatusBadge.Repair(status);
        return status == RepairStatus.InProgress ? badge with { Text = Strings.RepairInProgressFilter } : badge;
    }

    private sealed class OpenOrderCell : DataGridViewLinkCell
    {
        protected override object GetValue(int rowIndex) => "←";

        protected override AccessibleObject CreateAccessibilityInstance() => new OpenOrderAccessibleObject(this);

        private sealed class OpenOrderAccessibleObject(OpenOrderCell owner) : DataGridViewLinkCellAccessibleObject(owner)
        {
            public override string? Name { get => owner.ToolTipText; set => base.Name = value; }
            public override string DefaultAction => owner.ToolTipText;
        }
    }
}
