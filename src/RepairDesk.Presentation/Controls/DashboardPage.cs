using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Dashboard: four headline figures, the repair status distribution and the twelve-month revenue trend. Read-only.</summary>
internal sealed class DashboardPage : ShellPage
{
    private readonly DashboardService _dashboard;
    private readonly CancellationTokenSource _cts = new();
    private readonly Label _active = CardValue();
    private readonly Label _completed = CardValue();
    private readonly Label _revenue = CardValue();
    private readonly Label _lowStock = CardValue();
    private readonly DataGridView _statusGrid = FormBuilder.ReadOnlyGrid();
    private readonly DataGridView _trendGrid = FormBuilder.ReadOnlyGrid();
    private readonly Label _message = new() { Dock = DockStyle.Top, Height = 24, ForeColor = Theme.Colors.Error, Visible = false };
    private readonly AntdUI.Button _refresh = FormBuilder.ActionButton(Strings.Refresh, AntdUI.TTypeMini.Primary, 90);
    private int _loadSequence;

    public DashboardPage(DashboardService dashboard)
    {
        Bind(Keys.F5, _refresh);
        _dashboard = dashboard;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.DashboardTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Fill };
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            ColumnCount = 2,
            RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 110) },
        };
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(_refresh, 1, 0);

        var cards = new TableLayoutPanel { Dock = DockStyle.Top, Height = 100, ColumnCount = 4, RightToLeft = RightToLeft.Yes };
        for (var i = 0; i < 4; i++)
        {
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        cards.Controls.Add(Card(Strings.ActiveRepairsCard, _active), 0, 0);
        cards.Controls.Add(Card(Strings.CompletedThisMonthCard, _completed), 1, 0);
        cards.Controls.Add(Card(Strings.RevenueThisMonthCard, _revenue), 2, 0);
        cards.Controls.Add(Card(Strings.LowStockCard, _lowStock), 3, 0);

        _statusGrid.Columns.AddRange(FormBuilder.Column("status", Strings.Status, 2f), FormBuilder.Column("count", Strings.Count, 1f));
        _trendGrid.Columns.AddRange(FormBuilder.Column("month", Strings.Month, 1.5f), FormBuilder.Column("revenue", Format.MoneyHeader(Strings.Revenue), 1.5f));

        var grids = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RightToLeft = RightToLeft.Yes };
        grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        grids.Controls.Add(Section(Strings.StatusDistributionTitle, _statusGrid), 0, 0);
        grids.Controls.Add(Section(Strings.MonthlyTrendTitle, _trendGrid), 1, 0);

        var note = new Label { Text = Strings.DashboardNote, Dock = DockStyle.Bottom, Height = 40, ForeColor = Theme.Colors.TextSecondary, Font = Theme.Type.Caption };

        Controls.Add(grids);
        Controls.Add(note);
        Controls.Add(_message);
        Controls.Add(cards);
        Controls.Add(header);

        _refresh.Click += async (_, _) => await ReloadAsync();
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

    private static Label CardValue() => new() { Dock = DockStyle.Fill, Font = Theme.Type.Kpi, TextAlign = ContentAlignment.MiddleCenter, Text = "-" };

    private static Panel Card(string caption, Label value)
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Colors.Surface, Margin = new Padding(Theme.Space.Md / 2), Padding = new Padding(8) };
        panel.Controls.Add(value);
        panel.Controls.Add(new Label { Text = caption, Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Colors.TextSecondary, TextAlign = ContentAlignment.MiddleCenter });
        return panel;
    }

    private static Panel Section(string caption, DataGridView grid)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(Theme.Space.Md / 2), Padding = new Padding(0, 4, 0, 0) };
        panel.Controls.Add(grid);
        panel.Controls.Add(new Label { Text = caption, Dock = DockStyle.Top, Height = 28, Font = Theme.Type.Emphasis });
        return panel;
    }

    private async Task ReloadAsync()
    {
        var sequence = ++_loadSequence;
        DashboardSnapshot? snapshot = null;
        _refresh.Enabled = false;
        var outcome = await Dialogs.RunAsync(this, async () => snapshot = await _dashboard.GetAsync(_cts.Token));
        if (IsDisposed || sequence != _loadSequence)
        {
            return;
        }

        _refresh.Enabled = true;
        _message.Visible = outcome != ActionOutcome.Succeeded || snapshot is null;
        _message.Text = Strings.DatabaseError;
        if (snapshot is null)
        {
            return;
        }

        _active.Text = snapshot.ActiveRepairs.ToString();
        _completed.Text = snapshot.CompletedThisMonth.ToString();
        _revenue.Text = Format.Total(snapshot.CollectedRevenueThisMonth);
        _lowStock.Text = snapshot.LowStockCount.ToString();

        _statusGrid.Rows.Clear();
        foreach (var item in snapshot.StatusDistribution)
        {
            _statusGrid.Rows.Add(Strings.RepairStatusName(item.Status), item.Count);
        }

        _trendGrid.Rows.Clear();
        foreach (var item in snapshot.MonthlyTrend)
        {
            _trendGrid.Rows.Add(Format.Month(new DateOnly(item.Year, item.Month, 1)), Format.Money(item.Revenue));
        }
    }
}
