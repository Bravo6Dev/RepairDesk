using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairsPage : ListPage<RepairListItem>
{
    private readonly RepairService _repairs;
    private readonly Button _active = Buttons.Default(Strings.ActiveFilter);
    private readonly Button _all = Buttons.Default(Strings.AllFilter);
    private readonly Button _chip = Buttons.Default(Strings.MonthChip, Theme.Sizes.ChipWidth);
    private readonly (Button Button, RepairStatus? Status)[] _filters;
    private readonly DateOnly? _completedMonth;
    private readonly RepairStatus? _chipStatus;
    private Button _selected;
    private IReadOnlyList<RepairListItem>? _results;

    public RepairsPage(RepairService repairs, Action<int> open, Action receive, DateOnly? completedMonth = null, RepairStatus? status = null)
        : this(repairs, open, receive, completedMonth, status, Buttons.Default(Strings.OpenRepair)) { }

    private RepairsPage(RepairService repairs, Action<int> open, Action receive, DateOnly? completedMonth, RepairStatus? initialStatus, Button details)
        : base(Strings.RepairsTitle, Strings.RepairSearchHint, Strings.ReceiveDevice, Strings.NoRepairsYet, details)
    {
        _repairs = repairs;
        _completedMonth = completedMonth;
        _chipStatus = initialStatus;
        Grid.Columns.AddRange(
            Grids.Column("number", Strings.RepairNumber, 1.35f),
            Grids.Column("status", Strings.Status, 1.6f),
            Grids.Column("customer", Strings.Customer, 1.35f),
            Grids.Column("device", Strings.Device, 1.6f),
            Grids.Column("received", Strings.ReceivedAt, 1.5f),
            Grids.Column("technician", Strings.Technician, 1.1f, priority: 2),
            Grids.Column("issue", Strings.ReportedIssue, 2f, priority: 1));

        _filters =
        [
            (_active, null),
            (Buttons.Default(Strings.RepairStatusName(RepairStatus.AwaitingApproval), Theme.Sizes.ButtonFilterLarge), RepairStatus.AwaitingApproval),
            (Buttons.Default(Strings.RepairStatusName(RepairStatus.InProgress), Theme.Sizes.ButtonFilterMedium), RepairStatus.InProgress),
            (Buttons.Default(Strings.CompletedCount, Theme.Sizes.ButtonFilterSmall), RepairStatus.Completed),
            (_all, null),
        ];
        _selected = completedMonth.HasValue ? _chip : _active;
        if (initialStatus is { } status)
        {
            _selected = _filters.FirstOrDefault(f => f.Status == status).Button ?? _chip;
            _chip.Text = Strings.StatusChip(status);
        }
        foreach (var (button, _) in _filters)
        {
            button.Tag = button.Text;
            button.Visible = _selected != _chip;
            button.Click += (_, _) => SelectFilter(button);
        }
        _chip.Visible = _selected == _chip;
        _chip.Click += (_, _) => ClearChip();
        AddFilterRow(ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Md,
            [_chip, .._filters.Select(f => f.Button)]));
        CreateButton.Click += (_, _) => receive();
        details.Click += (_, _) =>
        {
            if (Selected is not { } repair) return;
            open(repair.Id);
        };
    }

    public override void OnReturned() => RefreshList();

    protected override void ShowLoadFailure(string error)
    {
        _results = null;
        foreach (var (button, _) in _filters)
        {
            button.Enabled = true;
            button.Text = (string)button.Tag!;
        }
        base.ShowLoadFailure(error);
    }

    private void ClearChip()
    {
        _chip.Hide();
        _selected = _active;
        foreach (var (button, _) in _filters) button.Show();
        RefreshList();
    }

    protected override bool ShowFilteredEmpty(EmptyState empty)
    {
        if (_selected != _chip && _results is { Count: 0 }) return false;
        empty.Display(Strings.NoSearchResults, Strings.ClearFilter,
            _selected == _chip ? ClearChip : () => SelectFilter(_all));
        return true;
    }

    protected override Task<IReadOnlyList<RepairListItem>> LoadItemsAsync(string term, CancellationToken token)
    {
        _results = null;
        // One snapshot supplies the All count and the active subset for this search.
        return _repairs.ListAsync(term, activeOnly: false, token,
            completedWithin: _selected == _chip && _completedMonth is { } month ? ReportingCalendar.MonthRange(month.Year, month.Month) : null);
    }

    protected override void DisplayItems(IReadOnlyList<RepairListItem> items)
    {
        _results = items;
        if (_selected == _chip)
            base.DisplayItems(_chipStatus is { } status ? items.Where(r => r.Status == status).ToList() : items);
        else SelectFilter(_selected);
    }

    private void SelectFilter(Button selected)
    {
        _selected = selected;
        if (_results == null)
        {
            RefreshList();
            return;
        }
        var active = _results.Where(r => r.Status is not (RepairStatus.Delivered or RepairStatus.Cancelled)).ToList();
        foreach (var (button, status) in _filters)
        {
            var rows = button == _all ? _results : status == null ? active : active.Where(r => r.Status == status).ToList();
            button.Type = button == selected ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default;
            button.Text = $"{button.Tag}  ·  {rows.Count}";
            if (button == selected) base.DisplayItems(rows);
        }
    }

    protected override int Id(RepairListItem item) => item.Id;
    protected override object[] Cells(RepairListItem item) =>
        [item.RepairNumber, StatusBadge.Repair(item.Status), item.CustomerName, item.DeviceName,
         Format.Date(item.ReceivedAtUtc.ToLocalTime()), item.TechnicianName ?? Strings.NoTechnicianAssigned, item.ReportedIssue];
}
