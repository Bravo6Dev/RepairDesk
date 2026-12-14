using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Basic grid view of the eight reports. No rendering engine: printing and export are deferred.</summary>
internal sealed class ReportsPage : ShellPage
{
    private enum Kind { RepairInvoice, Revenue, Technicians, ByStatus, MostUsedParts, LowStock, CustomerHistory, Outstanding }

    private static readonly (Kind Kind, string Title)[] Kinds =
    [
        (Kind.RepairInvoice, Strings.ReportRepairInvoice), (Kind.Revenue, Strings.ReportRevenue),
        (Kind.Technicians, Strings.ReportTechnicians), (Kind.ByStatus, Strings.ReportByStatus),
        (Kind.MostUsedParts, Strings.ReportMostUsedParts), (Kind.LowStock, Strings.ReportLowStock),
        (Kind.CustomerHistory, Strings.ReportCustomerHistory), (Kind.Outstanding, Strings.ReportOutstanding),
    ];

    private readonly ReportQueries _reports;
    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly CancellationTokenSource _cts = new();
    private readonly ComboBox _kind = Combo();
    private readonly DateTimePicker _from = DatePicker();
    private readonly DateTimePicker _to = DatePicker();
    private readonly ComboBox _grouping = Combo();
    private readonly ComboBox _repair = Combo();
    private readonly ComboBox _customer = Combo();
    private readonly Label _fromLabel = new() { Text = Strings.DateFrom, AutoSize = true, Anchor = AnchorStyles.Right };
    private readonly Label _toLabel = new() { Text = Strings.DateTo, AutoSize = true, Anchor = AnchorStyles.Right };
    private readonly Label _groupingLabel = new() { Text = Strings.Grouping, AutoSize = true, Anchor = AnchorStyles.Right };
    private readonly Label _repairLabel = new() { Text = Strings.ReportPickRepair, AutoSize = true, Anchor = AnchorStyles.Right };
    private readonly Label _customerLabel = new() { Text = Strings.ReportPickCustomer, AutoSize = true, Anchor = AnchorStyles.Right };
    private readonly AntdUI.Button _run = FormBuilder.ActionButton(Strings.RunReport, AntdUI.TTypeMini.Primary, 130);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _summary = new() { Dock = DockStyle.Bottom, Height = 30, Font = Theme.Type.Emphasis };
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private bool _busy;

    public ReportsPage(ReportQueries reports, RepairService repairs, CustomerService customers)
    {
        Bind(Keys.F5, _run);
        _reports = reports;
        _repairs = repairs;
        _customers = customers;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.ReportsTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Top, Height = 40 };
        var note = new Label { Text = Strings.ReportsPreviewNote, Dock = DockStyle.Top, Height = 24, ForeColor = Theme.Colors.TextSecondary, Font = Theme.Type.Caption };

        _kind.DataSource = Kinds.Select(k => k.Title).ToList();
        _grouping.DataSource = new[] { Strings.GroupByDay, Strings.GroupByMonth };
        // Default range: the current month on the Africa/Tripoli calendar, not the machine's local time zone.
        var (firstDay, lastDay) = ReportingCalendar.CurrentMonthDates(DateTime.UtcNow);
        _from.Value = firstDay.ToDateTime(TimeOnly.MinValue);
        _to.Value = lastDay.ToDateTime(TimeOnly.MinValue);
        _from.ShowCheckBox = true;
        _to.ShowCheckBox = true;

        var options = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, RightToLeft = RightToLeft.Yes, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
        options.Controls.AddRange([
            new Label { Text = Strings.ReportKind, AutoSize = true, Margin = new Padding(6, 8, 6, 3) }, _kind,
            _fromLabel, _from, _toLabel, _to, _groupingLabel, _grouping, _repairLabel, _repair, _customerLabel, _customer, _run]);
        foreach (var label in new[] { _fromLabel, _toLabel, _groupingLabel, _repairLabel, _customerLabel })
        {
            label.Margin = new Padding(6, 8, 6, 3);
        }

        var host = new Panel { Dock = DockStyle.Fill };
        host.Controls.Add(_grid);
        host.Controls.Add(_empty);
        Controls.Add(host);
        Controls.Add(_summary);
        Controls.Add(options);
        Controls.Add(note);
        Controls.Add(title);

        _kind.SelectedIndexChanged += (_, _) => UpdateOptions();
        _run.Click += async (_, _) => await RunAsync();
        UpdateOptions();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode)
        {
            return;
        }

        await Dialogs.RunAsync(this, async () =>
        {
            var repairs = await _repairs.ListAsync(null, false, _cts.Token);
            _repair.DataSource = repairs.Select(r => new Choice(r.Id, $"{r.RepairNumber} - {r.CustomerName}")).ToList();
            var customers = await _customers.SearchAsync(null, _cts.Token);
            _customer.DataSource = customers.Select(c => new Choice(c.Id, c.FullName)).ToList();
        });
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

    private sealed record Choice(int Id, string Text)
    {
        public override string ToString() => Text;
    }

    private static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes, Width = 190, Margin = new Padding(3, 4, 3, 3) };

    private static DateTimePicker DatePicker() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy'/'MM'/'dd", RightToLeft = RightToLeft.Yes, RightToLeftLayout = true, Width = 130, Margin = new Padding(3, 4, 3, 3) };

    private Kind Current => Kinds[Math.Max(_kind.SelectedIndex, 0)].Kind;

    private void UpdateOptions()
    {
        var kind = Current;
        var usesDates = kind is Kind.Revenue or Kind.Technicians or Kind.ByStatus or Kind.MostUsedParts or Kind.Outstanding;
        foreach (var control in new Control[] { _from, _to, _fromLabel, _toLabel })
        {
            control.Visible = usesDates;
        }

        // Revenue needs a period; the others treat an unchecked date as an open bound.
        _from.ShowCheckBox = _to.ShowCheckBox = kind != Kind.Revenue;
        if (kind == Kind.Revenue)
        {
            _from.Checked = _to.Checked = true;
        }

        _grouping.Visible = _groupingLabel.Visible = kind == Kind.Revenue;
        _repair.Visible = _repairLabel.Visible = kind == Kind.RepairInvoice;
        _customer.Visible = _customerLabel.Visible = kind == Kind.CustomerHistory;
    }

    private DateOnly? From => _from.ShowCheckBox && !_from.Checked ? null : DateOnly.FromDateTime(_from.Value);
    private DateOnly? To => _to.ShowCheckBox && !_to.Checked ? null : DateOnly.FromDateTime(_to.Value);

    private void SetColumns(params (string Header, float Weight)[] columns)
    {
        _grid.Rows.Clear();
        _grid.Columns.Clear();
        for (var i = 0; i < columns.Length; i++)
        {
            _grid.Columns.Add(FormBuilder.Column($"c{i}", columns[i].Header, columns[i].Weight));
        }
    }

    private static string Day(DateTime utc) => Format.Date(ReportingCalendar.LocalDate(utc));
    private static string Day(DateTime? utc) => utc is { } v ? Day(v) : "-";

    private async Task RunAsync()
    {
        if (_busy)
        {
            return;
        }

        if (From is { } f && To is { } t && t < f)
        {
            Dialogs.Error(this, Strings.ReportInvalidRange);
            return;
        }

        var kind = Current;
        var grouping = _grouping.SelectedIndex == 1 ? RevenueGrouping.Month : RevenueGrouping.Day;
        var repairId = (_repair.SelectedItem as Choice)?.Id;
        var customerId = (_customer.SelectedItem as Choice)?.Id;
        var (from, to) = (From, To);

        _busy = true;
        _run.Enabled = false;
        _empty.Text = Strings.Loading;
        _empty.Visible = true;
        _empty.BringToFront();
        Action? render = null;
        var outcome = await Dialogs.RunAsync(this, async () => render = await BuildAsync(kind, from, to, grouping, repairId, customerId));
        _busy = false;
        if (IsDisposed)
        {
            return;
        }

        _run.Enabled = true;
        _summary.Text = string.Empty;
        _grid.Rows.Clear();
        if (outcome != ActionOutcome.Succeeded || render is null)
        {
            _empty.Text = Strings.DatabaseError;
            return;
        }

        render();
        _empty.Visible = _grid.Rows.Count == 0;
        _empty.Text = kind == Kind.RepairInvoice ? Strings.ReportNoInvoice : Strings.ReportNoRows;
        if (_grid.Rows.Count > 0)
        {
            _grid.BringToFront();
        }
    }

    /// <summary>Runs the query and returns the action that fills the grid once the result is known to be good.</summary>
    private async Task<Action> BuildAsync(Kind kind, DateOnly? from, DateOnly? to, RevenueGrouping grouping, int? repairId, int? customerId)
    {
        var ct = _cts.Token;
        switch (kind)
        {
            case Kind.RepairInvoice:
            {
                var report = repairId is { } id ? await _reports.RepairInvoiceAsync(id, ct) : null;
                return () =>
                {
                    if (report is null)
                    {
                        return;
                    }

                    SetColumns((Strings.Description, 3f), (Strings.Quantity, 1f), (Format.MoneyHeader(Strings.Amount), 1.2f), (Format.MoneyHeader(Strings.TotalLabel), 1.2f));
                    _grid.Rows.Add($"{report.InvoiceNumber} / {report.RepairNumber} - {report.CustomerName} ({report.DeviceName})", "", "", "");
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
                    SetColumns((Strings.Period, 1.5f), (Strings.PaymentsCount, 1f), (Format.MoneyHeader(Strings.Total), 1.5f));
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(grouping == RevenueGrouping.Month ? Format.Month(row.PeriodStart) : Format.Date(row.PeriodStart), row.PaymentCount, Format.Money(row.Total));
                    }

                    _summary.Text = Strings.ReportTotalPrefix + Format.Total(report.Total);
                };
            }

            case Kind.Technicians:
            {
                var rows = await _reports.TechnicianPerformanceAsync(from, to, ct);
                return () =>
                {
                    SetColumns((Strings.Technician, 2f), (Strings.AssignedCount, 1f), (Strings.CompletedCount, 1f), (Strings.AverageDuration, 1.5f));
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
                    SetColumns((Strings.Status, 2f), (Strings.Count, 1f));
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(Strings.RepairStatusName(row.Status), row.Count);
                    }
                };
            }

            case Kind.MostUsedParts:
            {
                var rows = await _reports.MostUsedPartsAsync(from, to, 20, ct);
                return () =>
                {
                    SetColumns((Strings.PartName, 2f), (Strings.Sku, 1.2f), (Strings.NetUsed, 1f));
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
                    SetColumns((Strings.PartName, 2f), (Strings.Sku, 1.2f), (Strings.Category, 1f), (Strings.Quantity, 0.8f), (Strings.MinStock, 0.8f));
                    foreach (var row in rows)
                    {
                        _grid.Rows.Add(row.Name, row.Sku, row.Category, row.Quantity, row.MinStock);
                    }
                };
            }

            case Kind.CustomerHistory:
            {
                var report = customerId is { } id ? await _reports.CustomerRepairHistoryAsync(id, ct) : null;
                return () =>
                {
                    if (report is null)
                    {
                        return;
                    }

                    SetColumns(
                        (Strings.RepairNumber, 1f), (Strings.Device, 1.5f), (Strings.Status, 1f), (Strings.ReceivedOn, 1f),
                        (Strings.CompletedOn, 1f), (Strings.DeliveredOn, 1f), (Strings.InvoiceNumberLabel, 1f), (Format.MoneyHeader(Strings.InvoiceTotalLabel), 1f));
                    foreach (var row in report.Repairs)
                    {
                        _grid.Rows.Add(
                            row.RepairNumber, row.DeviceName, Strings.RepairStatusName(row.Status), Day(row.ReceivedAtUtc),
                            Day(row.CompletedAtUtc), Day(row.DeliveredAtUtc), row.InvoiceNumber ?? "-", row.InvoiceTotal is { } t ? Format.Money(t) : "-");
                    }

                    _summary.Text = report.CustomerName + " - " + report.Phone;
                };
            }

            default:
            {
                var report = await _reports.OutstandingInvoicesAsync(from, to, ct);
                return () =>
                {
                    SetColumns(
                        (Strings.InvoiceNumberLabel, 1f), (Strings.RepairNumber, 1f), (Strings.Customer, 1.5f), (Strings.IssuedOn, 1f),
                        (Format.MoneyHeader(Strings.TotalLabel), 1f), (Format.MoneyHeader(Strings.PaidLabel), 1f), (Format.MoneyHeader(Strings.RemainingLabel), 1f));
                    foreach (var row in report.Rows)
                    {
                        _grid.Rows.Add(
                            row.InvoiceNumber, row.RepairNumber, row.CustomerName, Day(row.IssuedAtUtc), Format.Money(row.Total), Format.Money(row.PaidAmount), Format.Money(row.Remaining));
                    }

                    _summary.Text = Strings.ReportTotalPrefix + Format.Total(report.TotalRemaining);
                };
            }
        }
    }
}
