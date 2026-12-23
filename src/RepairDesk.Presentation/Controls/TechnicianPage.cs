using System.Drawing.Drawing2D;
using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class TechnicianPage : ShellPage
{
    private const int WeekHeight = 32;
    private const int ChartHeadingHeight = 52;
    private readonly MainForm _shell;
    private readonly TechnicianService _technicians;
    private readonly int _id;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly LoadingOverlay _loading = new();
    private readonly EmptyState _failure = new();
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
    private readonly TableLayoutPanel _content = new()
    {
        Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        RightToLeft = RightToLeft.Yes,
    };
    private readonly Panel _avatar = new() { Width = 64, Dock = DockStyle.Right, Margin = new Padding(0, 0, 12, 0) };
    private readonly Label _name = Caption("", Theme.Type.PageTitle);
    private readonly Label _contact = Caption("", Theme.Type.Body);
    private readonly Label _active = TechniciansPage.MetricValue();
    private readonly Label _completed = TechniciansPage.MetricValue();
    private readonly Label _awaiting = TechniciansPage.MetricValue();
    private readonly Card _chart = new();
    private readonly DataGridView _orders = Grids.Create();
    private readonly Label _orderCount = Caption("", Theme.Type.Caption);
    private readonly Label _noOrders = Caption(Strings.TechnicianNoAssignedOrders, Theme.Type.Body);
    private readonly Card _ordersCard;
    private TechnicianDetail? _detail;
    private bool _loadingOverview;

    public TechnicianPage(MainForm shell, TechnicianService technicians, int id, Action<int> openRepair)
    {
        _shell = shell;
        _technicians = technicians;
        _id = id;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Sizes.PagePadding, Theme.Space.Sm, Theme.Sizes.PagePadding, Theme.Space.Md);
        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var back = Buttons.Default("→  " + Strings.BackToTechnicians, Theme.Sizes.ButtonLong);
        back.AccessibleName = Strings.BackToTechnicians;
        back.Anchor = AnchorStyles.None;
        back.TabStop = true;
        back.Click += async (_, _) => await _shell.BackAsync();
        var navigation = ListControls.Row(Theme.Sizes.PageHeader, back, new Panel { Dock = DockStyle.Fill });
        var body = new Panel { Dock = DockStyle.Fill };
        _scroll.Controls.Add(_content);
        body.Controls.AddRange([_scroll, _failure, _loading]);
        Controls.AddRange([body, navigation]);

        AddSection(IdentityCard(), 116);
        var metrics = ListControls.Row(Theme.Sizes.KpiCardHeight,
            TechniciansPage.Metric(Strings.ActiveRepairsCard, Strings.TechnicianWorkInProgress, _active,
                OutlineIcons.Repair, Theme.Colors.Info, Theme.Colors.InfoTint),
            TechniciansPage.Metric(Strings.CompletedCount, Strings.TechnicianCompletionPeriod, _completed,
                "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20m-4-10 3 3 5-6", Theme.Colors.Success, Theme.Colors.SuccessTint),
            TechniciansPage.Metric(Strings.RepairStatusName(RepairStatus.AwaitingApproval), Strings.TechnicianAwaitingCustomer, _awaiting,
                "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20m0-15v5l3 2", Theme.Colors.Warning, Theme.Colors.WarningTint));
        metrics.Dock = DockStyle.Fill;
        AddSection(metrics, Theme.Sizes.KpiCardHeight);
        AddSection(_chart, 0);
        _ordersCard = OrdersCard(openRepair);
        AddSection(_ordersCard, 0);
        _scroll.Hide();
        Load += async (_, _) => await ReloadAsync();
    }

    private void AddSection(Control section, int height)
    {
        var row = _content.RowCount++;
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        section.Margin = new Padding(0, 0, 0, Theme.Space.Md);
        _content.Controls.Add(section, 0, row);
    }

    private Card IdentityCard()
    {
        var edit = Buttons.Default(Strings.TechnicianEdit, Theme.Sizes.ButtonLong);
        var delete = Buttons.Danger(Strings.Delete);
        edit.Anchor = delete.Anchor = AnchorStyles.None;
        edit.TabStop = delete.TabStop = true;
        edit.Click += async (_, _) => await EditAsync();
        delete.Click += async (_, _) => await DeleteAsync();
        var text = new Panel { Dock = DockStyle.Fill };
        _name.Dock = DockStyle.Top;
        _name.Height = Theme.Sizes.ControlHeight;
        text.Controls.AddRange([_contact, _name]);
        _contact.ForeColor = Theme.Colors.TextSecondary;
        var identity = new Panel { Dock = DockStyle.Fill };
        identity.Controls.AddRange([text, _avatar]);
        _avatar.Paint += (_, e) =>
        {
            if (_detail == null) return;
            var size = Math.Min(_avatar.Width, _avatar.Height);
            var bounds = new Rectangle(0, (_avatar.Height - size) / 2, size, size);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Theme.Colors.Avatar);
            e.Graphics.FillEllipse(fill, bounds);
            TextRenderer.DrawText(e.Graphics, StringInfo.GetNextTextElement(_detail.FullName), Theme.Type.Kpi,
                bounds, Theme.Colors.Primary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        var header = new Card();
        var row = ListControls.Row(0, identity, edit, delete);
        row.Dock = DockStyle.Fill;
        header.Controls.Add(row);
        return header;
    }

    private Card OrdersCard(Action<int> openRepair)
    {
        var openColumn = RepairsPage.OpenColumn();
        RepairsPage.ConfigureGrid(_orders, openColumn);
        _orders.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == openColumn.Index && _orders.Rows[e.RowIndex].Tag is int id) openRepair(id);
        };
        _orders.KeyDown += (_, e) =>
        {
            if (e.KeyData != Keys.Enter || _orders.CurrentRow?.Tag is not int id) return;
            e.SuppressKeyPress = true;
            openRepair(id);
        };
        _noOrders.TextAlign = ContentAlignment.MiddleCenter;
        var title = Caption(Strings.TechnicianAssignedOrders, Theme.Type.SectionTitle);
        _orderCount.Dock = DockStyle.None;
        _orderCount.AutoSize = true;
        _orderCount.Anchor = AnchorStyles.None;
        var card = new Card { Padding = new Padding(Theme.Space.Sm) };
        card.Controls.AddRange([_orders, _noOrders, ListControls.Row(Theme.Sizes.ControlHeight, title, _orderCount)]);
        return card;
    }

    private void ShowWeeks(IReadOnlyList<TechnicianCompletionWeek> weeks)
    {
        while (_chart.Controls.Count > 0) _chart.Controls[0].Dispose();
        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = weeks.Count + 2 };
        rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var heading = Theme.Scale(this, ChartHeadingHeight / 2);
        rows.RowStyles.Add(new RowStyle(SizeType.Absolute, heading));
        rows.RowStyles.Add(new RowStyle(SizeType.Absolute, heading));
        rows.Controls.Add(Caption(Strings.TechnicianMonthlyPerformance, Theme.Type.SectionTitle), 0, 0);
        rows.Controls.Add(Caption(Strings.TechnicianWeeklyCompletions, Theme.Type.Caption), 0, 1);

        var max = Math.Max(1, weeks.Max(week => week.Count));
        var rowHeight = Theme.Scale(this, WeekHeight);
        foreach (var (week, index) in weeks.Select((week, index) => (week, index)))
        {
            var name = Caption(string.Format(Strings.TechnicianWeek, index + 1), Theme.Type.Body);
            name.Dock = DockStyle.Right;
            name.Width = Theme.Scale(this, 110);
            var count = Caption(week.Count.ToString(), Theme.Type.Emphasis);
            count.Dock = DockStyle.Left;
            count.Width = Theme.Scale(this, 48);
            count.TextAlign = ContentAlignment.MiddleCenter;
            var track = new Panel { Dock = DockStyle.Fill };
            track.Paint += (_, e) =>
            {
                var height = Theme.Scale(track, 9);
                var bounds = new Rectangle(0, (track.Height - height) / 2, track.Width, height);
                if (bounds.Width <= 0) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var background = new SolidBrush(Theme.Colors.Divider);
                e.Graphics.FillRoundedRectangle(background, bounds, new Size(height, height));
                var width = (int)Math.Round(bounds.Width * (double)week.Count / max);
                if (width == 0) return;
                using var fill = new SolidBrush(Theme.Colors.Focus);
                bounds.X = bounds.Right - width;
                bounds.Width = width;
                var corner = Math.Min(width, height);
                e.Graphics.FillRoundedRectangle(fill, bounds, new Size(corner, corner));
            };
            track.Resize += (_, _) => track.Invalidate();
            rows.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            var row = ListControls.Row(0, name, track, count);
            row.Dock = DockStyle.Fill;
            rows.Controls.Add(row, 0, index + 2);
        }
        _chart.Controls.Add(rows);
        _content.RowStyles[_content.GetRow(_chart)].Height = 2 * heading + rowHeight * weeks.Count +
            _chart.Padding.Vertical + _chart.Margin.Vertical;
    }

    private static Label Caption(string text, Font font) => new()
    {
        Text = text, Font = font, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true, UseMnemonic = false,
    };

    public override void OnReturned() => _ = ReloadAsync();

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        _ = ReloadAsync();
        return true;
    }

    private async Task EditAsync()
    {
        if (_detail is not { } detail) return;
        using var dialog = new TechnicianEditForm(_technicians, detail);
        if (dialog.ShowDialog(_shell) != DialogResult.Cancel) await ReloadAsync();
    }

    private async Task DeleteAsync()
    {
        if (_detail is not { } detail) return;
        using var dialog = new ConfirmDialog(Strings.DeleteTechnicianTitle,
            string.Format(Strings.TechnicianDeleteConfirm, detail.FullName), Strings.Delete,
            () => _technicians.DeleteAsync(detail.Id, detail.Version), danger: true);
        var result = dialog.ShowDialog(_shell);
        if (result == DialogResult.OK) await _shell.BackAsync();
        else if (result != DialogResult.Cancel) await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (_loadingOverview) return;
        _loadingOverview = true;
        _scroll.Enabled = false;
        _failure.Hide();
        _loading.Begin();
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var overview = await _technicians.GetOverviewAsync(_id, _lifetime.Token);
            if (!IsDisposed) Display(overview);
        }, message => error = message);
        if (IsDisposed) return;
        _loadingOverview = false;
        _loading.End();
        _scroll.Enabled = true;
        if (outcome != ActionOutcome.Succeeded)
        {
            _scroll.Hide();
            _failure.Display(error, Strings.StartupRetry, () => _ = ReloadAsync());
        }
    }

    private void Display(TechnicianOverview overview)
    {
        var scroll = -_scroll.AutoScrollPosition.Y;
        var selected = _orders.CurrentRow?.Tag as int?;
        var first = _orders.FirstDisplayedScrollingRowIndex;
        _detail = overview.Technician;
        _name.Text = _detail.FullName;
        _contact.Text = $"{_detail.Specialization}  ·  \u200e{_detail.Phone}\u200e";
        _avatar.Invalidate();
        _active.Text = overview.ActiveCount.ToString();
        _completed.Text = overview.CompletedThisMonth.ToString();
        _awaiting.Text = overview.AwaitingApprovalCount.ToString();
        ShowWeeks(overview.Weeks);
        _orderCount.Text = $"{overview.Orders.Count} {Strings.TechnicianActiveOrders}";
        _orders.Rows.Clear();
        foreach (var order in overview.Orders)
            _orders.Rows[_orders.Rows.Add(RepairsPage.OrderCells(order))].Tag = order.Id;
        _orders.Visible = overview.Orders.Count > 0;
        _noOrders.Visible = overview.Orders.Count == 0;
        var orderBodyHeight = overview.Orders.Count == 0 ? Theme.Sizes.GridRow :
            Theme.Sizes.GridHeader + Math.Min(4, overview.Orders.Count) * Theme.Sizes.GridRow;
        _content.RowStyles[_content.GetRow(_ordersCard)].Height =
            Theme.Scale(this, Theme.Sizes.ControlHeight + orderBodyHeight) + _ordersCard.Margin.Vertical +
            _ordersCard.Padding.Vertical + SystemInformation.HorizontalScrollBarHeight;
        _scroll.Show();
        if (selected is int id && _orders.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => Equals(row.Tag, id)) is { } row)
            _orders.CurrentCell = row.Cells[0];
        if (first >= 0 && _orders.RowCount > 0)
            _orders.FirstDisplayedScrollingRowIndex = Math.Min(first, _orders.RowCount - 1);
        _scroll.AutoScrollPosition = new Point(0, scroll);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
