using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairsPage : ListPage<RepairListItem>
{
    private readonly RepairService _repairs;
    private readonly (RepairListFilter Filter, Button Button, string Label)[] _filters;
    private readonly Button _chip;
    private readonly DateOnly? _completedMonth;
    private readonly RepairStatus? _chipStatus;
    private RepairListFilter? _selected;
    private IReadOnlyList<RepairListItem>? _results;

    public RepairsPage(RepairService repairs, Action<int> open, Action receive, DateOnly? completedMonth = null, RepairStatus? status = null)
        : this(repairs, open, receive, completedMonth, status, new DataGridViewLinkColumn
        {
            CellTemplate = new OpenOrderCell { ToolTipText = Strings.OpenRepair },
            Text = Strings.OpenRepair,
            Name = "open",
            HeaderText = " ",
            UseColumnTextForLinkValue = true,
            LinkBehavior = LinkBehavior.NeverUnderline,
            LinkColor = Theme.Colors.Primary,
            ActiveLinkColor = Theme.Colors.PrimaryHover,
            TrackVisitedState = false,
            FillWeight = 48,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter },
        }) { }

    private RepairsPage(RepairService repairs, Action<int> open, Action receive, DateOnly? completedMonth,
        RepairStatus? initialStatus, DataGridViewLinkColumn openColumn)
        : base(Strings.RepairsTitle, Strings.RepairSearchHint, Strings.ReceiveDevice, Strings.NoRepairsYet,
            filter: null, actions: [], rowAction: (openColumn, order => open(order.Id)))
    {
        _repairs = repairs;
        _completedMonth = completedMonth;
        _chipStatus = initialStatus;
        var number = Grids.Column("number", Strings.RepairListNumber, 1.20f);
        number.DefaultCellStyle.Font = Theme.Type.Emphasis;
        number.DefaultCellStyle.ForeColor = Theme.Colors.Primary;
        var customer = Grids.Column("customer", Strings.Customer, 1.20f);
        customer.DefaultCellStyle.Font = Theme.Type.Emphasis;
        Grid.Columns.AddRange(number, customer,
            Grids.Column("device", Strings.Device, 1.42f),
            Grids.Column("status", Strings.Status, 1.50f),
            Grids.Column("technician", Strings.Technician, 1.10f),
            Grids.Column("received", Strings.ReceivedAt, 1.10f),
            openColumn);
        Grid.HandleCreated += (_, _) => SizeColumns();
        Grid.DpiChangedAfterParent += (_, _) => SizeColumns();

        _filters =
        [
            Filter(RepairListFilter.Active, Strings.ActiveFilter),
            Filter(RepairListFilter.AwaitingApproval, Strings.RepairStatusName(RepairStatus.AwaitingApproval)),
            Filter(RepairListFilter.InProgress, Strings.RepairInProgressFilter),
            Filter(RepairListFilter.Completed, Strings.CompletedCount),
            Filter(RepairListFilter.All, Strings.AllFilter),
        ];
        _selected = initialStatus switch
        {
            RepairStatus.AwaitingApproval => RepairListFilter.AwaitingApproval,
            RepairStatus.InProgress => RepairListFilter.InProgress,
            RepairStatus.Completed => RepairListFilter.Completed,
            null when !completedMonth.HasValue => RepairListFilter.Active,
            _ => null,
        };
        // Preserve the existing dashboard entry points until its V4 metrics land.
        _chip = FilterButton(initialStatus is { } status ? Strings.StatusChip(status) : Strings.MonthChip);
        _chip.Click += (_, _) => SelectFilter(RepairListFilter.Active, reload: true);
        AddFilterRow(ListControls.Row(Theme.Sizes.FilterButtonHeight + Theme.Space.Md,
            [_chip, .._filters.Select(filter => filter.Button)]));
        UpdateFilters();
        CreateButton.Click += (_, _) => receive();
    }

    private void SizeColumns()
    {
        int[] minimumWidths = [108, 84, 96, 132, 78, 90, 48];
        var inset = new Padding(Theme.Scale(Grid, Theme.Space.Sm), 0, Theme.Scale(Grid, Theme.Space.Sm), 0);
        foreach (DataGridViewColumn column in Grid.Columns)
        {
            column.MinimumWidth = Theme.Scale(Grid, minimumWidths[column.Index]);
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

    private void SelectFilter(RepairListFilter filter, bool reload = false)
    {
        _selected = filter;
        if (reload || _results == null)
        {
            _results = null;
            UpdateFilters();
            RefreshList();
        }
        else UpdateFilters();
    }

    private void UpdateFilters()
    {
        _chip.Visible = _selected == null;
        foreach (var (filter, button, label) in _filters)
        {
            var selected = filter == _selected;
            var rows = _results == null ? null : filter.Rows(_results);
            button.Visible = _selected != null;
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
        if (_selected != null && _results is { Count: 0 }) return false;
        empty.Display(Strings.NoSearchResults, Strings.ClearFilter, () => SelectFilter(
            _selected == null ? RepairListFilter.Active : RepairListFilter.All, reload: _selected == null));
        return true;
    }

    protected override Task<IReadOnlyList<RepairListItem>> LoadItemsAsync(string term, CancellationToken token)
    {
        _results = null;
        return _repairs.ListAsync(term, activeOnly: false, token,
            completedWithin: _selected == null && _completedMonth is { } month ? ReportingCalendar.MonthRange(month.Year, month.Month) : null);
    }

    protected override void DisplayItems(IReadOnlyList<RepairListItem> items)
    {
        _results = items;
        if (_selected == null)
            base.DisplayItems(_chipStatus is { } status ? items.Where(order => order.Status == status).ToList() : items);
        else UpdateFilters();
    }

    protected override int Id(RepairListItem item) => item.Id;
    protected override object[] Cells(RepairListItem item) =>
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
            public override string? Name { get => Strings.OpenRepair; set => base.Name = value; }
            public override string DefaultAction => Strings.OpenRepair;
        }
    }
}
