using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Controls;

internal sealed class ReportsPage : ShellPage
{
    internal enum Kind { Revenue, Outstanding, CustomerActivity, Technicians, MostUsedParts, LowStock }

    internal static IReadOnlyList<(string Title, IReadOnlyList<(Kind Kind, string Title, string Icon)> Entries)> Navigation { get; } =
    [
        (Strings.ReportFinancial, [(Kind.Revenue, Strings.ReportRevenue, OutlineIcons.Money),
            (Kind.Outstanding, Strings.ReportOutstanding, OutlineIcons.File),
            (Kind.CustomerActivity, Strings.ReportCustomerActivity, OutlineIcons.Person)]),
        (Strings.ReportOperational, [(Kind.Technicians, Strings.ReportTechnicians, OutlineIcons.Person)]),
        (Strings.ReportInventory, [(Kind.MostUsedParts, Strings.ReportMostUsedParts, OutlineIcons.Stock),
            (Kind.LowStock, Strings.ReportLowStock, OutlineIcons.Warning)]),
    ];

    private readonly ReportQueries _reports;
    private readonly CustomerActivityView _customerActivity;
    private readonly CancellationTokenSource _cts = new();
    private readonly DateTimePicker _from = DatePicker();
    private readonly DateTimePicker _to = DatePicker();
    private readonly ComboBox _grouping = Combo();
    private readonly TableLayoutPanel _menu = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1 };
    private readonly TableLayoutPanel _dates;
    private readonly Card _standardReport;
    private readonly AntdUI.Button _run = Buttons.Primary(Strings.RunReport);
    private readonly AntdUI.Button _preview = Buttons.Default(Strings.ReportPrint);
    private readonly Label _reportTitle = new()
    {
        Dock = DockStyle.Fill, Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly DataGridView _grid = Grids.Create();
    private readonly Label _summary = new()
    {
        Dock = DockStyle.Fill, Font = Theme.Type.Emphasis, TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true, UseMnemonic = false,
    };
    private readonly Label _summaryAmount = new()
    {
        Dock = DockStyle.Left, Width = 280, Font = Theme.Type.Kpi, ForeColor = Theme.Colors.Brown,
        TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true, UseMnemonic = false,
    };
    private readonly Label _message = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Visible = false,
    };
    private readonly EmptyState _failure = new();
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private Kind _kind;
    private PreviewResult? _previewResult;
    private bool UsesDates => _kind is not (Kind.CustomerActivity or Kind.LowStock);

    public ReportsPage(ReportQueries reports,
        Kind initialReport = Kind.Revenue, (DateOnly First, DateOnly Last)? period = null)
    {
        _reports = reports;
        _customerActivity = new CustomerActivityView(reports) { Dock = DockStyle.Fill, TabIndex = 1 };
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Resize += (_, _) => Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));

        foreach (var (group, entries) in Navigation)
            AddGroup(group, entries);
        var navigationCard = new Card { Dock = DockStyle.Top, AutoSize = true, Padding = new(Theme.Space.Sm) };
        navigationCard.Controls.Add(_menu);
        var navigation = new Panel
        {
            Dock = DockStyle.Right, Width = 218, AutoScroll = true,
            Padding = new(Theme.Space.Md, 0, 0, 0), TabIndex = 0,
        };
        navigation.Controls.Add(navigationCard);

        var (first, last) = period ?? ReportingCalendar.CurrentMonthDates(DateTime.UtcNow);
        _from.Value = first.ToDateTime(TimeOnly.MinValue);
        _to.Value = last.ToDateTime(TimeOnly.MinValue);
        _grouping.Items.AddRange([Strings.GroupByDay, Strings.GroupByMonth]);
        _grouping.SelectedIndex = 0;
        _dates = ListControls.Row(Theme.Sizes.PageHeader, Field(new() { Text = Strings.DateFrom }, _from),
            Field(new() { Text = Strings.DateTo }, _to), Field(new() { Text = Strings.Grouping }, _grouping));
        _dates.Dock = DockStyle.Fill;
        _run.Width = 112;
        _run.Anchor = AnchorStyles.Bottom;
        _run.Margin = new(Theme.Space.Xs, 0, 0, Theme.Space.Md);
        _preview.Anchor = AnchorStyles.None;
        _preview.IconSvg = OutlineIcons.Svg(OutlineIcons.Print, Theme.Colors.Primary);
        _preview.IconPosition = AntdUI.TAlignMini.Right;
        var heading = ListControls.Row(Theme.Sizes.PageHeader, _reportTitle, _preview);
        var filters = ListControls.Row(Theme.Sizes.PageHeader + Theme.Space.Sm, _dates, _run);
        heading.TabIndex = 0;
        filters.TabIndex = 1;
        var results = new Panel { Dock = DockStyle.Fill, TabIndex = 2 };
        results.Controls.AddRange([_grid, _message, _failure]);
        var totals = new Panel
        {
            Dock = DockStyle.Top, Height = Theme.Sizes.PageHeader, Padding = new(Theme.Space.Sm),
            BackColor = Theme.Colors.BrownTint,
        };
        _summary.TextChanged += (_, _) => totals.Visible = _summary.Text.Length > 0;
        totals.Visible = false;
        totals.Controls.AddRange([_summary, _summaryAmount]);
        _standardReport = new Card { TabIndex = 1 };
        _standardReport.Controls.AddRange([results, totals, filters, heading]);
        var title = new Label
        {
            Dock = DockStyle.Top, Height = Theme.Space.Xxl, Font = Theme.Type.PageTitle,
            Text = Strings.ReportsTitle, TextAlign = ContentAlignment.MiddleLeft,
        };
        var subtitle = new Label
        {
            Dock = DockStyle.Top, Height = Theme.Space.Xl, Font = Theme.Type.Caption,
            ForeColor = Theme.Colors.TextSecondary, Text = Strings.ReportsSubtitle, TextAlign = ContentAlignment.MiddleLeft,
        };
        var pageHeading = new Panel { Dock = DockStyle.Top, Height = Theme.Sizes.PageHeader + Theme.Space.Sm };
        pageHeading.Controls.AddRange([subtitle, title]);
        Controls.AddRange([_customerActivity, _standardReport, navigation, pageHeading]);
        Bind(Keys.F5, _run);
        _run.Click += async (_, _) => await RunAsync();
        _preview.Click += async (_, _) => await PreviewAsync();
        _from.ValueChanged += (_, _) => InvalidatePreview();
        _to.ValueChanged += (_, _) => InvalidatePreview();
        _grouping.SelectedIndexChanged += (_, _) => InvalidatePreview();
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            ShowMessage(Strings.Loading);
        };
        SelectReport(initialReport);
        Load += async (_, _) => await RunAsync();
    }

    private void AddGroup(string title, IReadOnlyList<(Kind Kind, string Title, string Icon)> entries)
    {
        _menu.RowStyles.Add(new(SizeType.Absolute, Theme.Space.Xxl));
        _menu.Controls.Add(new Label
        {
            Text = title, Font = Theme.Type.Caption, ForeColor = Theme.Colors.TextSecondary,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        });
        foreach (var (kind, text, icon) in entries)
        {
            var button = Buttons.Default(text);
            button.Dock = DockStyle.Fill;
            button.TextAlign = ContentAlignment.MiddleRight;
            button.IconSvg = OutlineIcons.Svg(icon, Theme.Colors.Primary);
            button.IconPosition = AntdUI.TAlignMini.Right;
            button.IconSize = new Size(16, 16);
            button.Tag = kind;
            button.BorderWidth = 0;
            button.Click += async (_, _) =>
            {
                if (_kind == kind) return;
                SelectReport(kind);
                await RunAsync();
            };
            _menu.RowStyles.Add(new(SizeType.Absolute, Theme.Sizes.FilterButtonHeight));
            _menu.Controls.Add(button);
        }
    }

    private static Panel Field(Label label, Control input)
    {
        label.Dock = DockStyle.Top;
        label.Height = Theme.Space.Xl;
        input.Dock = DockStyle.Top;
        var field = new Panel { Dock = DockStyle.Fill, Margin = new(Theme.Space.Xs, 0, Theme.Space.Xs, 0) };
        field.Controls.AddRange([input, label]);
        return field;
    }

    private void SelectReport(Kind kind)
    {
        _kind = kind;
        foreach (var button in _menu.Controls.OfType<AntdUI.Button>())
        {
            var selected = Equals(button.Tag, kind);
            button.Ghost = !selected;
            button.DefaultBack = selected ? Theme.Colors.Selected : null;
            if (selected) _reportTitle.Text = button.Text;
        }

        _dates.Visible = UsesDates;
        _preview.Visible = kind != Kind.CustomerActivity;
        _preview.Enabled = kind == Kind.Outstanding;
        _summaryAmount.Visible = kind is Kind.Revenue or Kind.Outstanding or Kind.MostUsedParts or Kind.LowStock;
        _from.ShowCheckBox = _to.ShowCheckBox = kind != Kind.Revenue;
        if (kind == Kind.Revenue) _from.Checked = _to.Checked = true;
        _grouping.Parent!.Visible = kind == Kind.Revenue;
        _dates.ColumnStyles[2].Width = kind == Kind.Revenue ? 100 : 0;
        _standardReport.Visible = kind != Kind.CustomerActivity;
        _customerActivity.Visible = kind == Kind.CustomerActivity;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _delay.Dispose();
            _cts.Cancel();
            _cts.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed record PreviewResult(DateOnly? From, DateOnly? To, Func<DateOnly, ReportDocument> Build);

    private static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Type.Input };

    private static DateTimePicker DatePicker() => new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = Format.DatePickerFormat,
        RightToLeft = RightToLeft.Yes, RightToLeftLayout = true, Font = Theme.Type.Input,
    };

    private DateOnly? From => !UsesDates || (_from.ShowCheckBox && !_from.Checked) ? null : DateOnly.FromDateTime(_from.Value);
    private DateOnly? To => !UsesDates || (_to.ShowCheckBox && !_to.Checked) ? null : DateOnly.FromDateTime(_to.Value);

    private void ShowMessage(string text)
    {
        _grid.Hide();
        _message.Text = text;
        _message.Show();
        _message.BringToFront();
    }

    private void InvalidatePreview()
    {
        _previewResult = null;
        _preview.Enabled = _kind == Kind.Outstanding;
    }

    private async Task PreviewAsync()
    {
        var kind = _kind;
        var result = _previewResult;
        bool CanPreview() => !IsDisposed && Visible && _kind == kind &&
            (kind == Kind.Outstanding || result is not null && ReferenceEquals(result, _previewResult) &&
                result.From == From && result.To == To);

        if (!CanPreview())
        {
            if (result is not null) InvalidatePreview();
            return;
        }
        if (_preview.Loading) return;

        var (from, to) = (From, To);
        if (from > to)
        {
            Dialogs.Error(this, Strings.ReportInvalidRange);
            return;
        }

        _preview.Text = Strings.Loading;
        _preview.Loading = true;
        try
        {
            await Dialogs.RunAsync(this, async () =>
            {
                var printDate = ReportingCalendar.LocalDate(DateTime.UtcNow);
                ReportDocument document;
                if (result is not null)
                {
                    document = result.Build(printDate);
                }
                else
                {
                    var data = await _reports.OutstandingInvoicesAsync(from, to, _cts.Token);
                    document = OutstandingInvoicesLayout.Create(data, from, to, printDate);
                }
                if (!CanPreview()) return;

                using var preview = new ReportPreview(document);
                await preview.PrepareAsync();
                if (!CanPreview()) return;

                if (preview.ShowDialog(this) == DialogResult.Abort)
                    Dialogs.Error(this, Strings.ReportPreviewFailed);
            }, error =>
            {
                if (CanPreview())
                    Dialogs.Error(this, error);
            });
        }
        finally
        {
            if (!IsDisposed)
            {
                _preview.Loading = false;
                _preview.Text = Strings.ReportPrint;
            }
        }
    }

    private async Task RunAsync()
    {
        if (_kind == Kind.CustomerActivity || _run.Loading) return;
        InvalidatePreview();
        _grid.Rows.Clear();
        _grid.Columns.Clear();
        _summary.Text = "";
        _summaryAmount.Text = "";
        _failure.Hide();
        _message.Hide();
        var (from, to) = (From, To);
        if (from > to)
        {
            ShowMessage(Strings.ReportInvalidRange);
            return;
        }

        _menu.Enabled = _dates.Enabled = false;
        _run.Loading = true;
        _delay.Start();
        var error = Strings.DatabaseError;
        Action? render = null;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var grouping = _grouping.SelectedIndex == 1 ? RevenueGrouping.Month : RevenueGrouping.Day;
            render = await BuildAsync(_kind, from, to, grouping);
        }, message => error = message);
        if (IsDisposed) return;

        _delay.Stop();
        _message.Hide();
        _run.Loading = false;
        _menu.Enabled = _dates.Enabled = true;
        if (outcome != ActionOutcome.Succeeded || render == null)
        {
            _grid.Hide();
            _failure.Display(error, Strings.StartupRetry, async () => await RunAsync());
            return;
        }
        render();
        if (_grid.Rows.Count == 0)
            ShowMessage(Strings.ReportNoRows);
        else
            _grid.Show();
    }

    private void SetColumns(params DataGridViewColumn[] columns)
    {
        _grid.Columns.AddRange(columns);
        Grids.ApplyColumnPriorities(_grid);
    }

    private static DataGridViewColumn TextColumn(string title, float weight = 1, int priority = 0) =>
        Grids.Column(title, title, weight, priority);

    private static DataGridViewColumn Number(string title, float weight = 1, int priority = 0) =>
        Grids.Number(title, title, weight, priority);

    private static DataGridViewColumn Money(string title, int priority = 0) =>
        Number(Format.MoneyHeader(title), 1.3f, priority);

    /// <summary>Runs the query and returns the action that fills the grid once the result is known to be good.</summary>
    private async Task<Action> BuildAsync(Kind kind, DateOnly? from, DateOnly? to, RevenueGrouping grouping)
    {
        var ct = _cts.Token;
        switch (kind)
        {
            case Kind.Revenue:
            {
                var first = from!.Value;
                var last = to!.Value;
                var report = await _reports.RevenueByPeriodAsync(first, last, grouping, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.Period), Number(Strings.PaymentsCount), Money(Strings.ReportCollectedAmount));
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(RevenueLayout.PeriodText(row.PeriodStart, grouping), row.PaymentCount, Format.Money(row.Total));
                    }

                    _summaryAmount.Text = Format.Total(report.Total);
                    _summary.Text = Strings.ReportRevenueTotal;
                    _previewResult = new(first, last, printDate => RevenueLayout.Create(report, first, last, grouping, printDate));
                    _preview.Enabled = true;
                };
            }

            case Kind.Technicians:
            {
                var rows = await _reports.TechnicianPerformanceAsync(from, to, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.Technician, 1.6f), Number(Strings.ReportActiveOrders, 1.3f),
                        Number(Strings.CompletedCount), Number(Strings.DeliveredCount));
                    _summary.Text = TechnicianPerformanceLayout.Summary(rows);
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.TechnicianName, row.Active, row.Completed, row.Delivered);
                    }
                    _previewResult = new(from, to, printDate => TechnicianPerformanceLayout.Create(rows, from, to, printDate));
                    _preview.Enabled = true;
                };
            }

            case Kind.MostUsedParts:
            {
                var rows = await _reports.MostUsedPartsAsync(from, to, 20, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.ReportStockItem, 2), Number(Strings.ReportUsedQuantity, 1.3f), Money(Strings.ReportUsedPartsValue));
                    _summary.Text = Strings.ReportUsedPartsTotal;
                    _summaryAmount.Text = MostUsedPartsLayout.TotalQuantity(rows);
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.Name, row.NetQuantity, Format.Money(row.NetValue));
                    }
                    _previewResult = new(from, to, printDate => MostUsedPartsLayout.Create(rows, from, to, printDate));
                    _preview.Enabled = true;
                };
            }

            case Kind.LowStock:
            {
                var rows = await _reports.LowStockAsync(ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.ReportStockItem, 2), Number(Strings.ReportAvailableQuantity),
                        Number(Strings.MinStock), TextColumn(Strings.StockStatus, 1.4f));
                    _summary.Text = Strings.ReportStockReviewTotal;
                    _summaryAmount.Text = LowStockLayout.PartCount(rows);
                    foreach (var row in rows)
                    {
                        var badge = StatusBadge.Stock(row.Quantity, low: true) with { Text = LowStockLayout.StatusText(row) };
                        _grid.Rows.Add(row.Name, row.Quantity, row.MinStock, badge);
                    }
                    _previewResult = new(null, null, printDate => LowStockLayout.Create(rows, printDate));
                    _preview.Enabled = true;
                };
            }

            case Kind.Outstanding:
            {
                var report = await _reports.OutstandingInvoicesAsync(from, to, ct);
                return () =>
                {
                    var remaining = Money(Strings.RemainingLabel);
                    remaining.DefaultCellStyle.Font = Theme.Type.Emphasis;
                    remaining.DefaultCellStyle.ForeColor = Theme.Colors.Error;
                    remaining.DefaultCellStyle.SelectionForeColor = Theme.Colors.Error;
                    SetColumns(
                        TextColumn(Strings.InvoiceNumberLabel, 1.3f), TextColumn(Strings.Customer, 1.7f),
                        Money(Strings.TotalLabel), Money(Strings.PaidLabel), remaining);
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(
                            row.InvoiceNumber, row.CustomerName, Format.Money(row.Total), Format.Money(row.PaidAmount), Format.Money(row.Remaining));
                    }

                    _summaryAmount.Text = Format.Total(report.TotalRemaining);
                    _summary.Text = Strings.ReportOutstandingTotal;
                };
            }

            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
