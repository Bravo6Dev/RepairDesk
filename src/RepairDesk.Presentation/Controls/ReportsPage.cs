using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Controls;

internal sealed class ReportsPage : ShellPage
{
    internal enum Kind { Revenue, Outstanding, RepairInvoice, ByStatus, Technicians, CustomerHistory, MostUsedParts, LowStock }

    private readonly ReportQueries _reports;
    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly CancellationTokenSource _cts = new();
    private readonly DateTimePicker _from = DatePicker();
    private readonly DateTimePicker _to = DatePicker();
    private readonly ComboBox _grouping = Combo();
    private readonly ComboBox _choice = Combo();
    private readonly Label _choiceLabel = new();
    private readonly TableLayoutPanel _menu = new() { Dock = DockStyle.Right, Width = Theme.Sizes.MenuWidth, ColumnCount = 1 };
    private readonly TableLayoutPanel _dates;
    private readonly Panel _picker;
    private readonly AntdUI.Button _run = Buttons.Primary(Strings.RunReport);
    private readonly AntdUI.Button _preview = Buttons.Default(Strings.ReportPreview, 144);
    private readonly DataGridView _grid = Grids.Create();
    private readonly Label _invoiceHeader = new()
    {
        Dock = DockStyle.Top, Height = Theme.Space.Xl, Visible = false,
        AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly Label _summary = new()
    {
        Dock = DockStyle.Fill, Font = Theme.Type.Emphasis, TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true, UseMnemonic = false,
    };
    private readonly Label _message = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Visible = false,
    };
    private readonly EmptyState _failure = new();
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private Kind _kind;
    private bool UsesDates => _kind is not (Kind.RepairInvoice or Kind.CustomerHistory or Kind.LowStock);

    public ReportsPage(ReportQueries reports, RepairService repairs, CustomerService customers,
        Kind initialReport = Kind.Revenue, (DateOnly First, DateOnly Last)? period = null)
    {
        _reports = reports;
        _repairs = repairs;
        _customers = customers;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Resize += (_, _) => Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));

        AddGroup(Strings.ReportFinancial, (Kind.Revenue, Strings.ReportRevenue),
            (Kind.Outstanding, Strings.ReportOutstanding), (Kind.RepairInvoice, Strings.ReportRepairInvoice));
        AddGroup(Strings.ReportOperational, (Kind.ByStatus, Strings.ReportByStatus),
            (Kind.Technicians, Strings.ReportTechnicians), (Kind.CustomerHistory, Strings.ReportCustomerHistory));
        AddGroup(Strings.Inventory, (Kind.MostUsedParts, Strings.ReportMostUsedParts), (Kind.LowStock, Strings.ReportLowStock));

        var (first, last) = period ?? ReportingCalendar.CurrentMonthDates(DateTime.UtcNow);
        _from.Value = first.ToDateTime(TimeOnly.MinValue);
        _to.Value = last.ToDateTime(TimeOnly.MinValue);
        _grouping.Items.AddRange([Strings.GroupByDay, Strings.GroupByMonth]);
        _grouping.SelectedIndex = 0;
        _dates = ListControls.Row(Theme.Sizes.PageHeader, Field(new() { Text = Strings.DateFrom }, _from),
            Field(new() { Text = Strings.DateTo }, _to), Field(new() { Text = Strings.Grouping }, _grouping));
        _dates.Dock = DockStyle.Fill;
        _picker = Field(_choiceLabel, _choice);
        var inputs = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        inputs.Controls.AddRange([_dates, _picker]);
        _run.Width = 112;
        _run.Anchor = AnchorStyles.Bottom;
        _run.Margin = new(Theme.Space.Xs, 0, 0, Theme.Space.Md);
        _preview.Anchor = _run.Anchor;
        _preview.Margin = _run.Margin;
        var filters = ListControls.Row(Theme.Sizes.PageHeader + Theme.Space.Sm, inputs, _run, _preview);
        var results = new Card { Padding = new(Theme.Space.Sm), TabIndex = 1 };
        results.Controls.AddRange([_grid, _message, _failure, _invoiceHeader]);
        var footer = new Card { Dock = DockStyle.Bottom, Height = Theme.Sizes.PageHeader, Padding = new(Theme.Space.Sm) };
        footer.Controls.Add(_summary);
        var content = new Panel { Dock = DockStyle.Fill, TabIndex = 1 };
        content.Controls.AddRange([results, footer, filters]);
        var title = new Label
        {
            Dock = DockStyle.Top, Height = Theme.Sizes.PageHeader, Font = Theme.Type.PageTitle, Text = Strings.ReportsTitle,
        };
        Controls.AddRange([content, _menu, title]);
        Bind(Keys.F5, _run);
        _run.Click += async (_, _) => await RunAsync();
        _preview.Click += async (_, _) => await PreviewAsync();
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            ShowMessage(Strings.Loading);
        };
        SelectReport(initialReport);
        Load += async (_, _) => await RunAsync();
    }

    private void AddGroup(string title, params (Kind Kind, string Title)[] entries)
    {
        _menu.RowStyles.Add(new(SizeType.Percent, 1));
        _menu.Controls.Add(new Label
        {
            Text = title, Font = Theme.Type.SectionTitle, ForeColor = Theme.Colors.Primary,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        });
        foreach (var (kind, text) in entries)
        {
            var button = Buttons.Default(text);
            button.Dock = DockStyle.Fill;
            button.Tag = kind;
            button.BorderWidth = 0;
            button.Click += async (_, _) =>
            {
                if (_kind == kind) return;
                SelectReport(kind);
                await RunAsync();
            };
            _menu.RowStyles.Add(new(SizeType.Percent, 1));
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
            button.Type = selected ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default;
            button.Ghost = !selected;
        }

        _dates.Visible = UsesDates;
        _preview.Visible = kind == Kind.Outstanding;
        _from.ShowCheckBox = _to.ShowCheckBox = kind != Kind.Revenue;
        if (kind == Kind.Revenue) _from.Checked = _to.Checked = true;
        _grouping.Parent!.Visible = kind == Kind.Revenue;
        _picker.Visible = kind is Kind.RepairInvoice or Kind.CustomerHistory;
        _choiceLabel.Text = kind == Kind.RepairInvoice ? Strings.ReportPickRepair : Strings.ReportPickCustomer;
        _choice.DataSource = null;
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

    private sealed record Choice(int Id, string Text)
    {
        public override string ToString() => Text;
    }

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
        _message.Text = text;
        _message.Show();
        _message.BringToFront();
    }

    private async Task PreviewAsync()
    {
        bool CanPreview() => !IsDisposed && Visible && _kind == Kind.Outstanding;

        if (!CanPreview() || _preview.Loading) return;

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
                var data = await _reports.OutstandingInvoicesAsync(from, to, _cts.Token);
                if (!CanPreview()) return;

                var input = new OutstandingInvoicesReportInput(data, from, to, ReportingCalendar.LocalDate(DateTime.UtcNow));
                using var preview = new OutstandingInvoicesPreview(input);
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
                _preview.Text = Strings.ReportPreview;
            }
        }
    }

    private async Task RunAsync()
    {
        if (_run.Loading) return;
        _grid.Rows.Clear();
        _grid.Columns.Clear();
        _invoiceHeader.Hide();
        _summary.Text = "";
        _failure.Hide();
        _message.Hide();
        var (from, to) = (From, To);
        if (from > to)
        {
            ShowMessage(Strings.ReportInvalidRange);
            return;
        }

        _menu.Enabled = _dates.Enabled = _picker.Enabled = false;
        _run.Loading = true;
        _delay.Start();
        var error = Strings.DatabaseError;
        Action? render = null;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var ct = _cts.Token;
            if (_choice.Items.Count == 0 && _kind is Kind.RepairInvoice or Kind.CustomerHistory)
            {
                var choices = _kind == Kind.RepairInvoice
                    ? (await _repairs.ListAsync(null, false, ct)).Select(r => new Choice(r.Id, $"{r.RepairNumber} - {r.CustomerName}"))
                    : (await _customers.SearchAsync(null, ct)).Select(c => new Choice(c.Id, c.FullName));
                if (IsDisposed) return;
                _choice.DataSource = choices.ToList();
            }
            var grouping = _grouping.SelectedIndex == 1 ? RevenueGrouping.Month : RevenueGrouping.Day;
            render = await BuildAsync(_kind, from, to, grouping, (_choice.SelectedItem as Choice)?.Id);
        }, message => error = message);
        if (IsDisposed) return;

        _delay.Stop();
        _message.Hide();
        _run.Loading = false;
        _menu.Enabled = _dates.Enabled = _picker.Enabled = true;
        if (outcome != ActionOutcome.Succeeded || render == null)
        {
            _failure.Display(error, Strings.StartupRetry, async () => await RunAsync());
            return;
        }
        render();
        if (_grid.Rows.Count == 0)
            ShowMessage(_kind == Kind.RepairInvoice ? Strings.ReportNoInvoice : Strings.ReportNoRows);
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

    private static StatusBadge Badge(RepairStatus status)
    {
        var text = Strings.RepairStatusName(status);
        return status switch
        {
            RepairStatus.Received => new(text, Theme.Colors.Brown800, Theme.Colors.Brown100),
            RepairStatus.Diagnosing => new(text, Theme.Colors.Info, Theme.Colors.InfoTint),
            RepairStatus.AwaitingApproval => new(text, Theme.Colors.Warning, Theme.Colors.WarningTint),
            RepairStatus.InProgress => new(text, Theme.Colors.Brown800, Theme.Colors.Selected),
            RepairStatus.Completed => new(text, Theme.Colors.Success, Theme.Colors.SuccessTint),
            RepairStatus.Delivered => new(text, Theme.Colors.TextSecondary, Theme.Colors.Surface, true),
            _ => new(text, Theme.Colors.Error, Theme.Colors.ErrorTint),
        };
    }

    private void SummarizePayments(decimal total, decimal paid, decimal remaining) =>
        _summary.Text = $"{Strings.TotalLabel} {Format.Total(total)}    {Strings.PaidLabel} {Format.Total(paid)}    {Strings.RemainingLabel} {Format.Total(remaining)}";

    private static string Day(DateTime utc) => Format.Date(ReportingCalendar.LocalDate(utc));
    private static string Day(DateTime? utc) => utc is { } v ? Day(v) : "-";

    /// <summary>Runs the query and returns the action that fills the grid once the result is known to be good.</summary>
    private async Task<Action> BuildAsync(Kind kind, DateOnly? from, DateOnly? to, RevenueGrouping grouping, int? choiceId)
    {
        var ct = _cts.Token;
        switch (kind)
        {
            case Kind.RepairInvoice:
            {
                var report = choiceId is { } id ? await _reports.RepairInvoiceAsync(id, ct) : null;
                return () =>
                {
                    if (report is null)
                    {
                        return;
                    }

                    SetColumns(TextColumn(Strings.Description, 2.4f), Number(Strings.Quantity, 0.8f),
                        Number(Strings.UnitPrice, 1.6f), Money(Strings.TotalLabel));
                    _invoiceHeader.Text = $"{report.InvoiceNumber}   •   {report.RepairNumber}   •   {report.CustomerName}   •   {report.DeviceName}";
                    _invoiceHeader.Show();
                    SummarizePayments(report.Total, report.PaidAmount, report.Outstanding);
                    _grid.Rows.Add(Strings.LaborLabel, "", "", Format.Money(report.LaborAmount));
                    foreach (var line in report.Lines)
                    {
                        _grid.Rows.Add($"{line.PartName} ({line.Sku})", line.Quantity, Format.Money(line.UnitPrice), Format.Money(line.LineTotal));
                    }

                    _grid.Rows.Add(Strings.SubtotalLabel, "", "", Format.Money(report.Subtotal));
                    _grid.Rows.Add(Strings.DiscountLabel, "", "", Format.Money(report.Discount));
                    _grid.Rows.Add(Strings.TotalLabel, "", "", Format.Money(report.Total));
                    foreach (var payment in report.Payments)
                    {
                        _grid.Rows.Add($"{Strings.PaymentLabel} {Day(payment.PaidAtUtc)}", "", "", Format.Money(payment.Amount));
                    }

                    _grid.Rows.Add(Strings.RemainingLabel, "", "", Format.Money(report.Outstanding));
                };
            }

            case Kind.Revenue:
            {
                var report = await _reports.RevenueByPeriodAsync(from!.Value, to!.Value, grouping, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.Period), Number(Strings.PaymentsCount), Money(Strings.Total));
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(grouping == RevenueGrouping.Month ? Format.Month(row.PeriodStart) : Format.Date(row.PeriodStart), row.PaymentCount, Format.Money(row.Total));
                    }

                    _summary.Text = $"{Strings.PaymentsCount} {report.PaymentCount}    {Strings.ReportTotalPrefix}{Format.Total(report.Total)}";
                };
            }

            case Kind.Technicians:
            {
                var rows = await _reports.TechnicianPerformanceAsync(from, to, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.Technician, 1.6f), Number(Strings.AssignedCount),
                        Number(Strings.CompletedCount), Number(Strings.AverageDuration, 1.8f));
                    _summary.Text = $"{Strings.AssignedCount} {rows.Sum(r => r.Assigned)}    {Strings.CompletedCount} {rows.Sum(r => r.Completed)}";
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.TechnicianName, row.Assigned, row.Completed, Strings.AverageDurationText(row.AverageDuration));
                    }
                };
            }

            case Kind.ByStatus:
            {
                var rows = await _reports.RepairsByStatusAsync(from, to, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.Status, 2), Number(Strings.Count));
                    _summary.Text = $"{Strings.RepairsCount} {rows.Sum(r => r.Count)}";
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(Badge(row.Status), row.Count);
                    }
                };
            }

            case Kind.MostUsedParts:
            {
                var rows = await _reports.MostUsedPartsAsync(from, to, 20, ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.PartName, 2), TextColumn(Strings.Sku), Number(Strings.NetUsed, 1.3f));
                    _summary.Text = $"{Strings.PartsLabel} {rows.Count}    {Strings.NetUsed} {rows.Sum(r => (long)r.NetQuantity)}";
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.Name, row.Sku, row.NetQuantity);
                    }
                };
            }

            case Kind.LowStock:
            {
                var rows = await _reports.LowStockAsync(ct);
                return () =>
                {
                    SetColumns(TextColumn(Strings.PartName, 2), TextColumn(Strings.Sku, 1.2f), TextColumn(Strings.Category, priority: 2),
                        Number(Strings.Quantity), Number(Strings.MinStock));
                    _summary.Text = $"{Strings.PartsLabel} {rows.Count}    {Strings.Quantity} {rows.Sum(r => (long)r.Quantity)}";
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.Name, row.Sku, row.Category, row.Quantity, row.MinStock);
                    }
                };
            }

            case Kind.CustomerHistory:
            {
                var report = choiceId is { } id ? await _reports.CustomerRepairHistoryAsync(id, ct) : null;
                return () =>
                {
                    if (report is null)
                    {
                        return;
                    }

                    SetColumns(
                        TextColumn(Strings.RepairNumber), TextColumn(Strings.Device, 1.5f), TextColumn(Strings.Status, 1.4f),
                        TextColumn(Strings.ReceivedOn, priority: 2),
                        TextColumn(Strings.CompletedOn, priority: 1),
                        TextColumn(Strings.DeliveredOn, priority: 1), TextColumn(Strings.InvoiceNumberLabel, priority: 1),
                        Money(Strings.InvoiceTotalLabel));
                    foreach (var row in report.Repairs)
                    {
                        _grid.Rows.Add(
                            row.RepairNumber, row.DeviceName, Badge(row.Status), Day(row.ReceivedAtUtc),
                            Day(row.CompletedAtUtc), Day(row.DeliveredAtUtc), row.InvoiceNumber ?? "-", row.InvoiceTotal is { } t ? Format.Money(t) : "-");
                    }

                    _summary.Text = $"{Strings.RepairsCount} {report.Repairs.Count}    {Strings.InvoiceTotalLabel} {Format.Total(report.Repairs.Sum(r => r.InvoiceTotal ?? 0))}    {report.Phone}";
                };
            }

            default:
            {
                var report = await _reports.OutstandingInvoicesAsync(from, to, ct);
                return () =>
                {
                    SetColumns(
                        TextColumn(Strings.InvoiceNumberLabel, 1.2f), TextColumn(Strings.RepairNumber, priority: 1),
                        TextColumn(Strings.Customer, 1.5f), TextColumn(Strings.IssuedOn, priority: 2),
                        Money(Strings.TotalLabel), Money(Strings.PaidLabel, priority: 2), Money(Strings.RemainingLabel));
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(
                            row.InvoiceNumber, row.RepairNumber, row.CustomerName, Day(row.IssuedAtUtc), Format.Money(row.Total), Format.Money(row.PaidAmount), Format.Money(row.Remaining));
                    }

                    SummarizePayments(report.Total, report.PaidAmount, report.TotalRemaining);
                };
            }
        }
    }
}
