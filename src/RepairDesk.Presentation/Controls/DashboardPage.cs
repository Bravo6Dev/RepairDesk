using System.Drawing.Drawing2D;
using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class DashboardPage : ShellPage
{
    private static readonly CultureInfo ChartCulture = new("ar-LY", useUserOverride: false);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Panel _body = new() { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
    private readonly EmptyState _failure = new();
    private readonly LoadingOverlay _loading;
    private readonly DashboardService _dashboard;
    private readonly Func<RepairListFilter, Task> _showOrders;
    private readonly Action<int> _openOrder;
    private bool _reloading;
    private bool _showYear;

    public DashboardPage(DashboardService dashboard, string staffName, Func<RepairListFilter, Task> showOrders,
        Action<int> openOrder, Action receive)
    {
        _dashboard = dashboard;
        _showOrders = showOrders;
        _openOrder = openOrder;
        _loading = new(_body.Hide);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;

        var receiveButton = Buttons.Primary(Strings.Reception, OutlineIcons.Add);
        receiveButton.Anchor = AnchorStyles.None;
        receiveButton.TabStop = true;
        receiveButton.Click += (_, _) => receive();
        var title = Label(Strings.DashboardGreeting(staffName), Theme.Type.PageTitle, ContentAlignment.MiddleLeft);
        var header = ListControls.Row(Theme.Sizes.PageHeader, title, receiveButton);
        header.TabIndex = 0;
        _body.TabIndex = 1;
        Controls.AddRange([_loading, _failure, _body, header]);
        Resize += (_, _) => Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));
        Load += (_, _) => Reload();
    }

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        Reload();
        return true;
    }

    public override void OnReturned() => Reload();

    private async void Reload()
    {
        if (_reloading) return;
        _reloading = true;
        _failure.Hide();
        _loading.Begin();
        var error = Strings.DatabaseError;
        DashboardSnapshot? snapshot = null;
        await Dialogs.RunAsync(this, async () => snapshot = await _dashboard.GetAsync(_lifetime.Token), message => error = message);
        if (IsDisposed) return;
        _loading.End();
        _reloading = false;
        _body.Visible = snapshot != null;
        if (snapshot == null)
        {
            _failure.Display(error, Strings.StartupRetry, Reload);
            return;
        }

        var scroll = _body.VerticalScroll.Value;
        _body.SuspendLayout();
        while (_body.Controls.Count > 0) _body.Controls[0].Dispose();
        var cards = WorkloadCards(snapshot);
        var chart = DeliveryChart(snapshot);
        var latest = LatestOrders(snapshot.LatestOrders);
        cards.TabIndex = 0;
        chart.TabIndex = 1;
        latest.TabIndex = 2;
        _body.Controls.AddRange([latest, Gap(), chart, Gap(), cards]);
        _body.ResumeLayout();
        _body.AutoScrollPosition = new Point(0, scroll);
    }

    private Panel Gap() => new() { Dock = DockStyle.Top, Height = Theme.Scale(this, Theme.Space.Lg) };

    private TableLayoutPanel WorkloadCards(DashboardSnapshot snapshot)
    {
        var cards = new TableLayoutPanel { Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes };
        var items = new[]
        {
            Metric(Strings.ActiveRepairsCard, snapshot.ActiveRepairs, Strings.ActiveRepairsCaption,
                RepairListFilter.Active, OutlineIcons.Dashboard, Theme.Colors.Brown, Theme.Colors.BrownTint),
            Metric(Strings.RepairStatusName(RepairStatus.AwaitingApproval), snapshot.AwaitingApproval,
                Strings.AwaitingApprovalCaption, RepairListFilter.AwaitingApproval, OutlineIcons.Calendar,
                Theme.Colors.Warning, Theme.Colors.WarningTint),
            Metric(Strings.RepairStatusName(RepairStatus.InProgress), snapshot.InProgress, Strings.InProgressCaption,
                RepairListFilter.InProgress, OutlineIcons.Repair, Theme.Colors.Info, Theme.Colors.InfoTint),
            Metric(Strings.ReadyForDeliveryCard, snapshot.ReadyForDelivery, Strings.ReadyForDeliveryCaption,
                RepairListFilter.Completed, OutlineIcons.Check, Theme.Colors.Success, Theme.Colors.SuccessTint),
        };
        void Arrange()
        {
            var columns = cards.Width < Theme.Scale(cards, 720) ? 2 : 4;
            if (cards.ColumnCount == columns) return;
            cards.SuspendLayout();
            cards.Controls.Clear();
            cards.ColumnCount = columns;
            cards.RowCount = items.Length / columns;
            cards.ColumnStyles.Clear();
            cards.RowStyles.Clear();
            for (var i = 0; i < columns; i++) cards.ColumnStyles.Add(new(SizeType.Percent, 100f / columns));
            for (var i = 0; i < cards.RowCount; i++) cards.RowStyles.Add(new(SizeType.Percent, 100f / cards.RowCount));
            cards.Height = Theme.Scale(cards, 134) * cards.RowCount;
            for (var i = 0; i < items.Length; i++) cards.Controls.Add(items[i], i % columns, i / columns);
            cards.ResumeLayout();
        }
        cards.Resize += (_, _) => Arrange();
        Arrange();
        return cards;
    }

    private Card Metric(string title, int count, string caption, RepairListFilter filter, string iconPath, Color ink, Color tint)
    {
        var card = new Card
        {
            Padding = new(Theme.Scale(this, Theme.Space.Xs)),
            Margin = new(Theme.Scale(this, Theme.Space.Xs)),
        };
        var button = new Button
        {
            AccessibleName = $"{title} {count}",
            Dock = DockStyle.Fill, Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, BackColor = Theme.Colors.Surface,
            FlatAppearance = { BorderSize = 0, MouseOverBackColor = Theme.Colors.AppBackground },
        };
        Bitmap? icon = null;
        void LoadIcon()
        {
            icon?.Dispose();
            icon = OutlineIcons.Render(iconPath, Theme.Scale(button, 18), ink);
        }
        button.HandleCreated += (_, _) => LoadIcon();
        button.DpiChangedAfterParent += (_, _) => LoadIcon();
        button.Disposed += (_, _) => icon?.Dispose();
        button.Click += async (_, _) => await _showOrders(filter);
        button.Paint += (_, e) =>
        {
            var inset = Theme.Scale(button, Theme.Space.Md);
            var size = Theme.Scale(button, 32);
            var y = inset;
            var width = Math.Max(0, button.Width - 2 * inset);
            var textSize = Theme.Scale(button, 23);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var background = new SolidBrush(tint);
            var iconBounds = new Rectangle(inset, y, size, size);
            e.Graphics.FillRoundedRectangle(background, iconBounds, new Size(Theme.Scale(button, 8), Theme.Scale(button, 8)));
            if (icon != null)
                e.Graphics.DrawImageUnscaled(icon, iconBounds.X + (size - icon.Width) / 2, iconBounds.Y + (size - icon.Height) / 2);

            var titleLeft = iconBounds.Right + Theme.Scale(button, Theme.Space.Sm);
            Draw(e.Graphics, title, Theme.Type.Emphasis, new(titleLeft, y, Math.Max(0, button.Width - inset - titleLeft), size),
                Theme.Colors.TextSecondary, TextFormatFlags.Right);
            y += size + Theme.Scale(button, Theme.Space.Sm);
            var valueSize = Theme.Scale(button, 32);
            Draw(e.Graphics, count.ToString(), Theme.Type.Kpi, new(inset, y, width, valueSize),
                Theme.Colors.TextPrimary, TextFormatFlags.Right);
            y += valueSize;
            Draw(e.Graphics, caption, Theme.Type.Caption, new(inset, y, width, textSize),
                Theme.Colors.TextSecondary, TextFormatFlags.Right);
        };
        card.Controls.Add(button);
        return card;
    }

    private Card DeliveryChart(DashboardSnapshot snapshot)
    {
        var card = new Card
        {
            Dock = DockStyle.Top, Height = Theme.Scale(this, Theme.Sizes.ChartHeight),
            RightToLeft = RightToLeft.Yes, Padding = new(Theme.Scale(this, Theme.Sizes.CardPadding)),
        };
        var plot = new Panel { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No };
        var week = PeriodButton(Strings.DeliveredLastSevenDays);
        var year = PeriodButton(Strings.DeliveredThisYear);
        var title = Label(Strings.DeliveredDevices, Theme.Type.SectionTitle, ContentAlignment.MiddleLeft);
        title.Dock = DockStyle.Top;
        title.Height = Theme.Scale(this, Theme.Space.Xxl);
        var scope = Label(Strings.DeliveredDevicesScope, Theme.Type.Caption, ContentAlignment.MiddleLeft);
        scope.ForeColor = Theme.Colors.TextSecondary;
        var heading = new Panel { Dock = DockStyle.Fill };
        heading.Controls.AddRange([scope, title]);
        var header = ListControls.Row(Theme.Scale(this, Theme.Sizes.PageHeader), heading, week, year);
        var total = Label("", Theme.Type.Kpi, ContentAlignment.MiddleLeft);
        total.Dock = DockStyle.None;
        total.AutoSize = true;
        total.Anchor = AnchorStyles.None;
        var totalCaption = Label(Strings.DeliveredPeriodCaption, Theme.Type.Body, ContentAlignment.MiddleLeft);
        totalCaption.ForeColor = Theme.Colors.TextSecondary;
        var summary = ListControls.Row(Theme.Scale(this, Theme.Sizes.ControlHeight), total, totalCaption);
        card.Controls.AddRange([plot, summary, header]);

        IReadOnlyList<DeliveryBucket> buckets = snapshot.DeliveredWeek;
        string[] labels = [];
        void SelectPeriod(bool showYear)
        {
            _showYear = showYear;
            week.Type = showYear ? AntdUI.TTypeMini.Default : AntdUI.TTypeMini.Primary;
            year.Type = showYear ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default;
            buckets = showYear ? snapshot.DeliveredYear : snapshot.DeliveredWeek;
            labels = buckets.Select(bucket => bucket.Start.ToString(showYear ? "MMMM" : "dddd", ChartCulture)).ToArray();
            total.Text = buckets.Sum(bucket => bucket.Count).ToString();
            plot.AccessibleName = string.Join("، ", buckets.Select((bucket, i) => $"{labels[i]} {bucket.Count}"));
            plot.Invalidate();
        }

        week.Click += (_, _) => SelectPeriod(false);
        year.Click += (_, _) => SelectPeriod(true);
        plot.Resize += (_, _) => plot.Invalidate();
        plot.Paint += (_, e) =>
        {
            var labelHeight = Theme.Scale(plot, Theme.Space.Xl);
            var baseline = plot.Height - labelHeight;
            var range = baseline - labelHeight;
            if (plot.Width < buckets.Count || range <= 0) return;

            var maximum = Math.Max(1, buckets.Max(bucket => bucket.Count));
            using var line = new Pen(Theme.Colors.Divider);
            using var bar = new SolidBrush(Theme.Colors.Avatar);
            using var last = new SolidBrush(Theme.Colors.Primary);
            for (var i = 0; i <= 4; i++)
            {
                var y = baseline - i * range / 4;
                e.Graphics.DrawLine(line, 0, y, plot.Width, y);
            }

            // WinForms mirrors the surrounding controls. Plot coordinates always run from oldest to newest.
            for (var i = 0; i < buckets.Count; i++)
            {
                var x = i * plot.Width / buckets.Count;
                var width = (i + 1) * plot.Width / buckets.Count - x;
                var count = buckets[i].Count;
                var height = (int)Math.Ceiling((double)count / maximum * range);
                var barWidth = Math.Max(1, Math.Min(width * 2 / 3, Theme.Scale(plot, 56)));
                var top = baseline - height;
                if (height > 0)
                {
                    var fill = i == buckets.Count - 1 ? last : bar;
                    var left = x + (width - barWidth) / 2;
                    var radius = Math.Min(Theme.Scale(plot, 6), Math.Min(barWidth, height));
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.FillRoundedRectangle(fill, new Rectangle(left, top, barWidth, height), new Size(radius, radius));
                    e.Graphics.FillRectangle(fill, left, baseline - radius / 2, barWidth, radius / 2);
                    e.Graphics.SmoothingMode = SmoothingMode.None;
                }
                Draw(e.Graphics, count.ToString(), Theme.Type.CaptionEmphasis, new(x, top - labelHeight, width, labelHeight),
                    Theme.Colors.TextPrimary, TextFormatFlags.HorizontalCenter);
                var label = labels[i];
                if (TextRenderer.MeasureText(e.Graphics, label, Theme.Type.Caption).Width > width)
                    label = buckets[i].Start.ToString(_showYear ? "MM" : "dd/MM", CultureInfo.InvariantCulture);
                Draw(e.Graphics, label, Theme.Type.Caption, new(x, baseline, width, labelHeight),
                    Theme.Colors.TextSecondary, TextFormatFlags.HorizontalCenter);
            }
        };
        SelectPeriod(_showYear);
        return card;
    }

    private Card LatestOrders(IReadOnlyList<RepairListItem> orders)
    {
        var card = new Card
        {
            Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes, Padding = new(Theme.Scale(this, Theme.Space.Xs)),
        };
        var all = NativeButton(Strings.ViewAllOrders + " ←");
        all.ForeColor = Theme.Colors.Primary;
        all.FlatAppearance.BorderSize = 0;
        all.Click += async (_, _) => await _showOrders(RepairListFilter.All);
        var title = Label(Strings.LatestRepairOrders, Theme.Type.SectionTitle, ContentAlignment.MiddleLeft);
        var header = ListControls.Row(Theme.Scale(this, Theme.Sizes.ControlHeight), title, all);
        header.Padding = new(Theme.Scale(this, Theme.Space.Md), 0, Theme.Scale(this, Theme.Space.Md), 0);

        if (orders.Count == 0)
        {
            card.Height = header.Height + Theme.Scale(this, Theme.Sizes.GridRow);
            card.Controls.AddRange([Label(Strings.NoLatestOrders, Theme.Type.Body, ContentAlignment.MiddleCenter), header]);
            return card;
        }

        var grid = Grids.Create();
        var openColumn = RepairsPage.OpenColumn();
        RepairsPage.ConfigureGrid(grid, openColumn);
        grid.ScrollBars = ScrollBars.Horizontal;
        foreach (var order in orders)
        {
            var row = grid.Rows[grid.Rows.Add(RepairsPage.OrderCells(order))];
            row.Tag = order.Id;
        }
        void SetHeight()
        {
            var horizontalScroll = grid.Columns.Cast<DataGridViewColumn>().Sum(column => column.MinimumWidth) > grid.ClientSize.Width;
            card.Height = header.Height + Theme.Scale(this, Theme.Sizes.GridHeader + orders.Count * Theme.Sizes.GridRow) + card.Padding.Vertical
                + (horizontalScroll ? SystemInformation.HorizontalScrollBarHeight : 0);
        }
        grid.Resize += (_, _) => SetHeight();
        grid.HandleCreated += (_, _) =>
        {
            foreach (DataGridViewRow row in grid.Rows) row.Height = grid.RowTemplate.Height;
            grid.ClearSelection();
            SetHeight();
        };
        grid.DpiChangedAfterParent += (_, _) => SetHeight();
        grid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == openColumn.Index && grid.Rows[e.RowIndex].Tag is int id) _openOrder(id);
        };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyData != Keys.Enter || grid.CurrentRow?.Tag is not int id) return;
            e.SuppressKeyPress = true;
            _openOrder(id);
        };
        card.Controls.AddRange([grid, header]);
        SetHeight();
        return card;
    }

    private static Label Label(string text, Font font, ContentAlignment alignment) => new()
    {
        Text = text, Font = font, Dock = DockStyle.Fill, TextAlign = alignment,
        ForeColor = Theme.Colors.TextPrimary, UseMnemonic = false, AutoEllipsis = true,
    };

    private Button NativeButton(string text) => new()
    {
        Text = text, Font = Theme.Type.Button, Anchor = AnchorStyles.None, AutoSize = true,
        Padding = new(Theme.Scale(this, Theme.Space.Sm), 0, Theme.Scale(this, Theme.Space.Sm), 0),
        MinimumSize = new(0, Theme.Scale(this, Theme.Sizes.CompactButtonHeight)),
        FlatStyle = FlatStyle.Flat, BackColor = Theme.Colors.Surface, Cursor = Cursors.Hand, UseMnemonic = false,
        FlatAppearance = { BorderColor = Theme.Colors.Border, MouseOverBackColor = Theme.Colors.Selected },
    };

    private static AntdUI.Button PeriodButton(string text)
    {
        var button = Buttons.Filter(text);
        button.Anchor = AnchorStyles.None;
        button.TabStop = true;
        return button;
    }

    private static void Draw(Graphics graphics, string text, Font font, Rectangle bounds, Color color, TextFormatFlags alignment) =>
        TextRenderer.DrawText(graphics, text, font, bounds, color, alignment | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft | TextFormatFlags.EndEllipsis);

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
