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
    private readonly Button _month = Buttons.Default(Strings.MonthChip, 184);
    private readonly (Button Button, RepairStatus? Status)[] _filters;
    private Button _selected;
    private IReadOnlyList<RepairListItem>? _results;

    public RepairsPage(RepairService repairs, Action<int> open, Action receive, bool completedThisMonth = false)
        : this(repairs, open, receive, completedThisMonth, Buttons.Default(Strings.OpenRepair)) { }

    private RepairsPage(RepairService repairs, Action<int> open, Action receive, bool completedThisMonth, Button details)
        : base(Strings.RepairsTitle, Strings.RepairSearchHint, Strings.ReceiveDevice, Strings.NoRepairsYet, details)
    {
        _repairs = repairs;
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
            (Buttons.Default(Strings.RepairStatusName(RepairStatus.AwaitingApproval), 156), RepairStatus.AwaitingApproval),
            (Buttons.Default(Strings.RepairStatusName(RepairStatus.InProgress), 128), RepairStatus.InProgress),
            (Buttons.Default(Strings.CompletedCount, 112), RepairStatus.Completed),
            (_all, null),
        ];
        _selected = completedThisMonth ? _month : _active;
        foreach (var (button, _) in _filters)
        {
            button.Tag = button.Text;
            button.Visible = !completedThisMonth;
            button.Click += (_, _) => SelectFilter(button);
        }
        _month.Visible = completedThisMonth;
        _month.Click += (_, _) => ClearMonth();
        AddFilterRow(ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Md,
            [_month, .._filters.Select(f => f.Button)]));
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

    private void ClearMonth()
    {
        _month.Hide();
        _selected = _active;
        foreach (var (button, _) in _filters) button.Show();
        RefreshList();
    }

    protected override bool ShowFilteredEmpty(EmptyState empty)
    {
        if (_selected != _month && _results is { Count: 0 }) return false;
        empty.Display(Strings.NoSearchResults, Strings.ClearFilter,
            _selected == _month ? ClearMonth : () => SelectFilter(_all));
        return true;
    }

    protected override Task<IReadOnlyList<RepairListItem>> LoadItemsAsync(string term, CancellationToken token)
    {
        foreach (var (button, _) in _filters) button.Enabled = false;
        // One snapshot supplies the All count and the active subset for this search.
        return _repairs.ListAsync(term, activeOnly: false, token,
            completedWithin: _selected == _month ? ReportingCalendar.MonthRange(DateTime.UtcNow) : null);
    }

    protected override void DisplayItems(IReadOnlyList<RepairListItem> items)
    {
        _results = items;
        if (_selected == _month) base.DisplayItems(items);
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
            button.Enabled = true;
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
