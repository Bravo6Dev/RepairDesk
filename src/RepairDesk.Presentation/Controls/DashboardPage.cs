using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class DashboardPage : ShellPage
{
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Panel _body = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly EmptyState _failure = new();
    private readonly Label _loading = new()
    {
        Dock = DockStyle.Fill, Text = Strings.Loading, TextAlign = ContentAlignment.MiddleCenter, Visible = false,
    };
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private readonly AntdUI.Button _refresh = Buttons.Primary(Strings.Refresh, "ReloadOutlined");

    public DashboardPage(DashboardService dashboard, Func<DateOnly?, RepairStatus?, Task> repairs,
        Func<(DateOnly First, DateOnly Last), Task> revenue, Func<Task> lowStock)
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        var title = new Label
        {
            Dock = DockStyle.Fill, Text = Strings.DashboardTitle, Font = Theme.Type.PageTitle,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _refresh.Anchor = AnchorStyles.None;
        var header = ListControls.Row(Theme.Sizes.PageHeader, title, _refresh);
        header.TabIndex = 0;
        _body.TabIndex = 1;
        Controls.AddRange([_loading, _failure, _body, header]);
        Resize += (_, _) => Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _body.Hide();
            _loading.Show();
        };
        Bind(Keys.F5, _refresh);
        _refresh.Click += (_, _) => Reload();
        Load += (_, _) => Reload();

        async void Reload()
        {
            if (!_refresh.Enabled) return;
            _refresh.Enabled = _body.Enabled = false;
            _failure.Hide();
            _delay.Start();
            var error = Strings.DatabaseError;
            DashboardSnapshot? snapshot = null;
            await Dialogs.RunAsync(this, async () => snapshot = await dashboard.GetAsync(_lifetime.Token), message => error = message);
            if (IsDisposed) return;
            _delay.Stop();
            _loading.Hide();
            _refresh.Enabled = _body.Enabled = true;
            _body.Visible = snapshot != null;
            if (snapshot == null)
            {
                _failure.Display(error, Strings.StartupRetry, Reload);
                return;
            }

            // The final bucket identifies the displayed Tripoli month even across midnight.
            var last = snapshot.MonthlyTrend[^1];
            var first = new DateOnly(last.Year, last.Month, 1);
            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Top, Height = Theme.Scale(this, 120), ColumnCount = 4, RowCount = 1,
            };
            for (var i = 0; i < 4; i++) cards.ColumnStyles.Add(new(SizeType.Percent, 25));
            cards.Controls.AddRange([
                Metric(Strings.ActiveRepairsCard, snapshot.ActiveRepairs.ToString(), () => repairs(null, null)),
                Metric(Strings.CompletedThisMonthCard, snapshot.CompletedThisMonth.ToString(), () => repairs(first, null)),
                Metric(Strings.RevenueThisMonthCard, Format.Total(snapshot.CollectedRevenueThisMonth),
                    () => revenue((first, first.AddMonths(1).AddDays(-1))), Strings.CollectedRevenueCaption),
                Metric(Strings.LowStockCard, snapshot.LowStockCount.ToString(), lowStock),
            ]);
            while (_body.Controls.Count > 0) _body.Controls[0].Dispose();
            var statuses = StatusChart(snapshot.StatusDistribution, status => repairs(null, status));
            var charts = Charts(statuses, RevenueChart(snapshot.MonthlyTrend));
            cards.TabIndex = 0;
            charts.TabIndex = 1;
            _body.Controls.AddRange([charts, cards]);
        }
    }

    private static Panel Charts(Card statuses, Card revenue)
    {
        var panel = new Panel { Dock = DockStyle.Top };
        panel.Controls.AddRange([statuses, revenue]);
        panel.Resize += (_, _) =>
        {
            var gap = Theme.Scale(panel, Theme.Space.Md);
            var height = Theme.Scale(panel, 320);
            var width = panel.Width - 2 * Theme.Scale(panel, Theme.Space.Xs);
            if (width <= 0) return;
            var split = width >= Theme.Scale(panel, 1060);
            var right = split ? width / 3 : width;
            var inset = (panel.Width - width) / 2;
            panel.Height = split ? height + gap : 2 * (height + gap);
            statuses.SetBounds(panel.Width - inset - right, gap, right, height);
            revenue.SetBounds(inset, split ? gap : height + 2 * gap, split ? width - right - gap : width, height);
        };
        return panel;
    }

    private Card RevenueChart(IReadOnlyList<MonthlyRevenue> months)
    {
        var chart = new Panel { Dock = DockStyle.Fill };
        var maximum = months.Max(m => m.Revenue);
        var labels = months.Select(m => Format.Money(m.Revenue)).ToArray();
        chart.AccessibleName = string.Join(", ", months.Select((m, i) =>
            $"{Format.Month(new DateOnly(m.Year, m.Month, 1))} {labels[i]}"));
        chart.Resize += (_, _) => chart.Invalidate();
        chart.Paint += (_, e) =>
        {
            var line = Theme.Scale(chart, Theme.Space.Xl);
            var baseline = chart.Height - line;
            var slot = chart.Width / months.Count;
            if (slot <= 0 || baseline <= line) return;
            var widest = labels.Max(label => TextRenderer.MeasureText(e.Graphics, label, Theme.Type.Caption).Width);
            var lines = Math.Min(months.Count, (widest + slot - 1) / slot);
            var available = Math.Max(0, baseline - lines * line);
            using var fill = new SolidBrush(Theme.Colors.Primary);
            using var rule = new Pen(Theme.Colors.Border);
            e.Graphics.DrawLine(rule, 0, baseline, chart.Width, baseline);
            for (var i = 0; i < months.Count; i++)
            {
                var month = months[i];
                var x = chart.Width - (i + 1) * chart.Width / months.Count;
                var height = maximum == 0 ? 0 : (int)Math.Ceiling(month.Revenue / maximum * available);
                var top = baseline - height;
                e.Graphics.FillRectangle(fill, x + slot / 4, top, slot / 2, height);
                var date = Format.Month(new DateOnly(month.Year, month.Month, 1));
                Draw(e.Graphics, date, Theme.Type.Caption, new(x, baseline, slot, line), Theme.Colors.TextSecondary);
                var width = lines * slot;
                var left = Math.Clamp(x + (slot - width) / 2, 0, chart.Width - width);
                var y = lines == 1 ? top - line : (i % lines) * line;
                Draw(e.Graphics, labels[i], Theme.Type.Caption, new(left, y, width, line), Theme.Colors.TextPrimary);
            }
        };
        return Section(Format.MoneyHeader(Strings.MonthlyTrendTitle), chart);
    }

    private Card StatusChart(IReadOnlyList<StatusCount> counts, Func<RepairStatus, Task> open)
    {
        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = counts.Count };
        var max = Math.Max(1, counts.Max(s => s.Count));
        foreach (var item in counts)
        {
            var badge = StatusBadge.Repair(item.Status);
            var button = ChartButton($"{badge.Text} {item.Count}", () => open(item.Status));
            button.Paint += (_, e) =>
            {
                var label = Theme.Scale(button, 132);
                var number = Theme.Scale(button, Theme.Space.Xxxl);
                var width = button.Width - label - number;
                if (width <= 0) return;
                var height = Theme.Scale(button, Theme.Space.Md);
                var track = new Rectangle(number, (button.Height - height) / 2, width, height);
                using var background = new SolidBrush(Theme.Colors.Divider);
                using var bar = new SolidBrush(badge.Ink);
                e.Graphics.FillRectangle(background, track);
                var length = (int)Math.Ceiling(width * (double)item.Count / max);
                e.Graphics.FillRectangle(bar, track.Right - length, track.Y, length, height);
                Draw(e.Graphics, badge.Text, Theme.Type.Emphasis, new(track.Right, 0, label, button.Height), badge.Ink);
                Draw(e.Graphics, item.Count.ToString(), Theme.Type.Emphasis, new(0, 0, number, button.Height), badge.Ink);
            };
            rows.RowStyles.Add(new(SizeType.Percent, 100f / counts.Count));
            rows.Controls.Add(button);
        }
        return Section(Strings.StatusDistributionTitle, rows);
    }

    private Card Section(string title, Control chart)
    {
        var section = new Card
        {
            Dock = DockStyle.None,
            Padding = new(Theme.Scale(this, Theme.Sizes.CardPadding)),
        };
        section.Controls.AddRange([chart, new Label
        {
            Dock = DockStyle.Top, Height = Theme.Scale(this, Theme.Sizes.ControlHeight),
            Text = title, Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
        }]);
        return section;
    }

    private Card Metric(string title, string value, Func<Task> open, string? caption = null)
    {
        var card = new Card { Padding = new(1), Margin = new(Theme.Scale(this, Theme.Space.Xs)) };
        var button = ChartButton($"{title} {value} {caption}", open);
        button.Paint += (_, e) =>
        {
            var bounds = button.ClientRectangle;
            var line = bounds.Height / 4;
            var font = Theme.Type.Kpi;
            if (TextRenderer.MeasureText(e.Graphics, value, font).Width > bounds.Width) font = Theme.Type.SectionTitle;
            if (TextRenderer.MeasureText(e.Graphics, value, font).Width > bounds.Width) font = Theme.Type.Emphasis;
            Draw(e.Graphics, title, Theme.Type.Emphasis, new(0, 0, bounds.Width, line + line / 2), Theme.Colors.TextSecondary);
            Draw(e.Graphics, value, font, new(0, line, bounds.Width, 2 * line), Theme.Colors.Primary);
            if (caption != null)
                Draw(e.Graphics, caption, Theme.Type.Caption, new(0, 3 * line, bounds.Width, line), Theme.Colors.TextSecondary);
        };
        card.Controls.Add(button);
        return card;
    }

    private static Button ChartButton(string name, Func<Task> open)
    {
        var button = new Button
        {
            AccessibleName = name, Dock = DockStyle.Fill, Margin = Padding.Empty, Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat, BackColor = Theme.Colors.Surface,
            FlatAppearance = { BorderSize = 0, MouseOverBackColor = Theme.Colors.AppBackground },
        };
        button.Click += async (_, _) => await open();
        return button;
    }

    private static void Draw(Graphics graphics, string text, Font font, Rectangle bounds, Color color) =>
        TextRenderer.DrawText(graphics, text, font, bounds, color, TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _delay.Dispose();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
