using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomerActivityView : UserControl
{
    private readonly ReportQueries _reports;
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
    private readonly TableLayoutPanel _sections = Stack();
    private readonly TableLayoutPanel _lookup = Stack();
    private readonly TableLayoutPanel _invoices = Stack();
    private readonly TextBox _search = new()
    {
        Font = Theme.Type.Input, RightToLeft = RightToLeft.Yes,
        PlaceholderText = Strings.CustomerActivitySearch, AccessibleName = Strings.CustomerActivitySearch,
    };
    private readonly DataGridView _matches = Grids.Create();
    private readonly Label _searchMessage = TextLabel("", Theme.Type.Caption);
    private readonly Label _customer = TextLabel("", Theme.Type.Emphasis);
    private readonly Label _address = TextLabel("", Theme.Type.Caption);
    private readonly Label _phone = TextLabel("", Theme.Type.Caption);
    private readonly AntdUI.Button _change = Buttons.Default(Strings.CustomerActivityChangeCustomer, Theme.Sizes.ButtonWide);
    private readonly Label _invoiceCount = MetricCard.Value();
    private readonly Label _paid = MetricCard.Value();
    private readonly Label _outstanding = MetricCard.Value();
    private readonly TableLayoutPanel _summary;
    private readonly CheckBox _selectAll = new()
    {
        Text = Strings.CustomerActivitySelectAll, Font = Theme.Type.Body, AutoSize = true,
        Anchor = AnchorStyles.None, AutoCheck = false,
    };
    private readonly Label _selectionCount = new()
    {
        Font = Theme.Type.Caption, ForeColor = Theme.Colors.TextSecondary, AutoSize = true,
        Anchor = AnchorStyles.None,
    };
    private readonly AntdUI.Button _printSelected = Buttons.Primary(Strings.CustomerActivityPrintSelected);
    private readonly AntdUI.Button _printAll = Buttons.Default(Strings.CustomerActivityPrintAll);
    private readonly AntdUI.Button _exportSelected = Buttons.Default(Strings.CustomerActivityExportSelected, Theme.Sizes.ButtonWide);
    private readonly AntdUI.Button _exportAll = Buttons.Default(Strings.CustomerActivityExportAll, Theme.Sizes.ButtonWide);
    private readonly Card _actions;
    private readonly List<CheckBox> _invoiceChecks = [];
    private readonly Label _invoiceMessage = TextLabel("", Theme.Type.Body);
    private readonly AntdUI.Button _retry = Buttons.Default(Strings.StartupRetry, Theme.Sizes.ButtonWide);
    private readonly Panel _searchInput;
    private readonly TableLayoutPanel _selectedCustomer;
    private CancellationTokenSource? _request;
    private int? _selectedCustomerId;
    private CustomerInvoiceSelection? _selection;
    private bool _outputting;

    public CustomerActivityView(ReportQueries reports)
    {
        _reports = reports;
        BackColor = Theme.Colors.AppBackground;
        Controls.Add(_scroll);
        _scroll.Controls.Add(_sections);

        var searchBox = ListControls.SearchBox(_search, async () =>
        {
            if (_matches.Visible) _matches.Focus();
            else await SearchAsync(debounce: false);
        });
        searchBox.Height = Theme.Sizes.ControlHeight;
        _searchInput = searchBox;

        _matches.Dock = DockStyle.Top;
        _matches.AccessibleName = Strings.CustomerActivityPickMatch;
        _matches.Cursor = Cursors.Hand;
        _matches.StandardTab = true;
        _matches.Columns.AddRange(
            Grids.Column(nameof(CustomerActivityMatch.CustomerName), Strings.Customer, 2),
            Grids.Number(nameof(CustomerActivityMatch.Phone), Strings.Phone, 1.4f),
            Grids.Number(nameof(CustomerActivityMatch.InvoiceCount), Strings.CustomerActivityInvoiceCount, 1.2f));
        _matches.CellClick += async (_, e) => await SelectMatchAsync(e.RowIndex);
        _matches.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Enter) e.IsInputKey = true;
        };
        _matches.KeyDown += async (_, e) =>
        {
            if (e.KeyData != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await SelectMatchAsync(_matches.CurrentCell?.RowIndex ?? -1);
        };

        var identity = Stack();
        identity.Dock = DockStyle.Fill;
        identity.Controls.AddRange([_customer, _phone, _address]);
        _selectedCustomer = ListControls.Row(3 * Theme.Space.Xl + Theme.Space.Sm, identity, _change);
        _selectedCustomer.BackColor = Theme.Colors.BrownTint;
        _selectedCustomer.Padding = new Padding(Theme.Space.Sm, 0, Theme.Space.Sm, 0);
        _change.Anchor = AnchorStyles.None;

        _lookup.Controls.AddRange([
            TextLabel(Strings.ReportCustomerActivity, Theme.Type.SectionTitle, Theme.Space.Xxl),
            TextLabel(Strings.CustomerActivitySubtitle, Theme.Type.Caption),
            _searchInput, _searchMessage, _matches, _selectedCustomer,
        ]);
        _sections.Controls.Add(Wrap(_lookup));

        _summary = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = Theme.Sizes.KpiCardHeight, ColumnCount = 3, RightToLeft = RightToLeft.Yes,
        };
        _summary.Controls.AddRange([
            MetricCard.Create(Strings.CustomerActivityInvoiceCount, Strings.CustomerActivityInvoiceCountCaption, _invoiceCount, OutlineIcons.File,
                Theme.Colors.Brown, Theme.Colors.BrownTint),
            MetricCard.Create(Strings.PaidLabel, Strings.CustomerActivityPaidCaption, _paid, OutlineIcons.Money,
                Theme.Colors.Success, Theme.Colors.SuccessTint),
            MetricCard.Create(Strings.RemainingLabel, Strings.CustomerActivityOutstandingCaption, _outstanding, OutlineIcons.Warning,
                Theme.Colors.Warning, Theme.Colors.WarningTint),
        ]);
        for (var i = 0; i < 3; i++)
            _summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));

        _invoiceMessage.TextAlign = ContentAlignment.MiddleCenter;
        var feedback = Stack();
        feedback.Controls.AddRange([_invoiceMessage, _retry]);
        var feedbackCard = Wrap(feedback);
        _invoiceMessage.TextChanged += (_, _) => feedbackCard.Visible = _invoiceMessage.Text.Length != 0;
        _retry.Click += async (_, _) =>
        {
            if (_selectedCustomerId is int id) await LoadInvoicesAsync(id);
        };
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        actions.Controls.AddRange([_selectAll, _selectionCount, _printSelected, _printAll, _exportSelected, _exportAll]);
        _actions = Wrap(actions);
        _selectAll.Click += (_, _) => ToggleAll();
        _printSelected.Click += async (_, _) => await OutputInvoicesAsync(all: false, export: false);
        _printAll.Click += async (_, _) => await OutputInvoicesAsync(all: true, export: false);
        _exportSelected.Click += async (_, _) => await OutputInvoicesAsync(all: false, export: true);
        _exportAll.Click += async (_, _) => await OutputInvoicesAsync(all: true, export: true);
        _sections.Controls.AddRange([_summary, feedbackCard, _actions, _invoices]);

        _search.TextChanged += async (_, _) => await SearchAsync(debounce: true);
        _change.Click += (_, _) =>
        {
            Reset();
            _search.Clear();
            _search.Focus();
        };
        Reset();
        feedbackCard.Hide();
    }

    private async Task SearchAsync(bool debounce)
    {
        CancelRequest();
        _matches.Hide();
        _matches.Rows.Clear();
        var term = _search.Text;
        ShowSearchMessage(string.IsNullOrWhiteSpace(term) ? "" : Strings.Loading);
        if (string.IsNullOrWhiteSpace(term)) return;

        using var request = _request = new CancellationTokenSource();
        IReadOnlyList<CustomerActivityMatch> matches = [];
        var error = "";
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            if (debounce) await Task.Delay(Theme.Sizes.LoadingDelay, request.Token);
            matches = await _reports.SearchCustomerActivityAsync(term, request.Token);
        }, message => error = message);
        if (!Complete(request)) return;

        if (outcome != ActionOutcome.Succeeded || matches.Count == 0)
        {
            ShowSearchMessage(outcome == ActionOutcome.Succeeded ? Strings.CustomerActivityNoMatches : error);
            return;
        }

        ShowSearchMessage("");
        foreach (var match in matches)
            _matches.Rows[_matches.Rows.Add(match.CustomerName, match.Phone, match.InvoiceCount)].Tag = match;
        _matches.Height = Theme.Scale(_matches, Theme.Sizes.GridHeader + Math.Min(matches.Count, 4) * Theme.Sizes.GridRow);
        _matches.Show();
    }

    private async Task SelectMatchAsync(int row)
    {
        if (!_matches.Visible || row < 0 || _matches.Rows[row].Tag is not CustomerActivityMatch match) return;

        _customer.Text = match.CustomerName;
        _phone.Text = match.Phone;
        _address.Text = match.Address ?? "—";
        _selectedCustomer.Show();
        _change.Focus();
        _searchInput.Hide();
        _matches.Hide();
        _selectedCustomerId = match.CustomerId;
        await LoadInvoicesAsync(match.CustomerId);
    }

    private async Task LoadInvoicesAsync(int customerId)
    {
        CancelRequest();
        _retry.Hide();
        _invoiceMessage.Text = Strings.Loading;
        using var request = _request = new CancellationTokenSource();
        CustomerActivityReport? report = null;
        var error = "";
        var outcome = await Dialogs.RunAsync(this, async () =>
            report = await _reports.CustomerActivityAsync(customerId, request.Token), message => error = message);
        if (!Complete(request)) return;

        if (outcome != ActionOutcome.Succeeded || report is null)
        {
            _invoiceMessage.Text = error;
            _retry.Show();
            return;
        }

        _invoiceCount.Text = report.InvoiceCount.ToString();
        _paid.Text = Format.Total(report.PaidAmount);
        _outstanding.Text = Format.Total(report.Outstanding);
        _summary.Show();
        _invoiceMessage.Text = report.InvoiceCount == 0 ? Strings.CustomerActivityNoInvoices : "";
        _selection = new CustomerInvoiceSelection(report.Invoices);
        _invoices.SuspendLayout();
        foreach (var invoice in report.Invoices)
            _invoices.Controls.Add(BuildInvoice(invoice));
        _invoices.ResumeLayout();
        UpdateActions();
        _actions.Visible = report.InvoiceCount != 0;
    }

    private void ToggleAll()
    {
        if (_selection is not { } selection) return;

        var selected = _selectAll.CheckState != CheckState.Checked;
        selection.SetAll(selected);
        foreach (var check in _invoiceChecks)
            check.Checked = selected;
        UpdateActions();
    }

    private void UpdateActions()
    {
        var count = _selection?.Count ?? 0;
        var total = _selection?.Invoices.Count ?? 0;
        _selectionCount.Text = string.Format(Strings.CustomerActivitySelectionCount, count, total);
        _selectAll.CheckState = count == 0 ? CheckState.Unchecked
            : count == total ? CheckState.Checked : CheckState.Indeterminate;
        _printSelected.Enabled = _exportSelected.Enabled = count > 0 && !_outputting;
        _printAll.Enabled = _exportAll.Enabled = total > 0 && !_outputting;
    }

    private async Task OutputInvoicesAsync(bool all, bool export)
    {
        if (_outputting || _selection is not { } selection) return;

        var invoices = all ? selection.Invoices : selection.GetSelected();
        if (invoices.Count == 0) return;

        _outputting = true;
        UpdateActions();
        try
        {
            var document = RepairInvoiceLayout.Create(invoices);
            if (export)
            {
                await ReportPreview.SavePdfAsync(this, document);
                return;
            }

            using var preview = new ReportPreview(document);
            await preview.PrepareAsync();
            if (Visible && !IsDisposed && _selection == selection && preview.ShowDialog(this) == DialogResult.Abort)
                Dialogs.Error(this, Strings.CustomerActivityPreviewFailed);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("customer invoices output", ex);
            if (Visible && !IsDisposed && _selection == selection)
                Dialogs.Error(this, export ? Strings.ReportExportFailed : Strings.CustomerActivityPreviewFailed);
        }
        finally
        {
            _outputting = false;
            if (!IsDisposed) UpdateActions();
        }
    }

    private Card BuildInvoice(RepairInvoiceReport invoice)
    {
        var body = Stack();
        var badge = StatusBadge.Payment(invoice.PaymentStatus);
        var status = TextLabel(badge.Text, Theme.Type.Emphasis);
        status.ForeColor = badge.Ink;
        status.BackColor = badge.Tint;
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.Dock = DockStyle.None;
        status.Anchor = AnchorStyles.None;
        status.Width = Theme.Sizes.BadgeWidth;

        var heading = TextLabel($"{Strings.InvoiceNumberLabel}  {invoice.InvoiceNumber}", Theme.Type.SectionTitle);
        heading.Dock = DockStyle.None;
        heading.Anchor = AnchorStyles.None;
        heading.AutoSize = true;
        var date = TextLabel(Format.Date(ReportingCalendar.LocalDate(invoice.IssuedAtUtc)), Theme.Type.Caption);
        date.TextAlign = ContentAlignment.MiddleRight;
        var check = new CheckBox
        {
            AutoSize = true, Anchor = AnchorStyles.None,
            AccessibleName = string.Format(Strings.CustomerActivitySelectInvoice, invoice.InvoiceNumber),
        };
        var headerRow = Columns(Theme.Sizes.FilterButtonHeight, check, heading, status, date);
        headerRow.BackColor = Theme.Colors.TableHeader;
        _invoiceChecks.Add(check);
        check.CheckedChanged += (_, _) =>
        {
            headerRow.BackColor = check.Checked ? Theme.Colors.BrownTint : Theme.Colors.TableHeader;
            if (_selection?.SetSelected(invoice.InvoiceId, check.Checked) == true) UpdateActions();
        };
        body.Controls.Add(headerRow);
        body.Controls.Add(Columns(Theme.Space.Xxxl,
            Fact(Strings.Customer, invoice.CustomerName),
            Fact(Strings.CustomerActivityDevice, invoice.DeviceName),
            Fact(Strings.CustomerActivityTechnician, invoice.TechnicianName ?? Strings.NoTechnicianAssigned)));

        var parts = Stack();
        TableLayoutPanel PartRow(string name, string quantity, string price, string cost, Font font) =>
            Columns(Theme.Sizes.FilterButtonHeight, TextLabel(name, font), TextLabel(quantity, font),
                TextLabel(price, font), TextLabel(cost, font));
        var header = PartRow(Strings.PartName, Strings.Quantity,
            Strings.UnitPrice, Format.MoneyHeader(Strings.TotalLabel), Theme.Type.TableHeader);
        header.BackColor = Theme.Colors.TableHeader;
        parts.Controls.Add(header);
        foreach (var line in invoice.Lines)
            parts.Controls.Add(PartRow(line.PartName, line.Quantity.ToString(), Format.Money(line.UnitPrice),
                Format.Money(line.LineTotal), Theme.Type.TableCell));
        parts.Controls.Add(PartRow(Strings.LaborLine, "1", Format.Money(invoice.LaborAmount),
            Format.Money(invoice.LaborAmount), Theme.Type.TableCell));
        body.Controls.Add(parts);

        var amounts = Stack();
        amounts.Dock = DockStyle.Fill;
        amounts.Controls.AddRange([
            Amount(Strings.PartsTotal, invoice.PartsTotal),
            Amount(Strings.LaborLabel, invoice.LaborAmount),
            Amount(Strings.DiscountLabel, invoice.Discount),
            Amount(Strings.TotalLabel, invoice.Total, Theme.Colors.BrownTint),
            Amount(Strings.PaidLabel, invoice.PaidAmount, Theme.Colors.SuccessTint),
            Amount(Strings.RemainingLabel, invoice.Outstanding, invoice.Outstanding == 0 ? Theme.Colors.SuccessTint : Theme.Colors.WarningTint),
        ]);
        var amountsRow = Stack();
        amountsRow.ColumnCount = 2;
        amountsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        amountsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        amountsRow.Controls.Add(amounts, 1, 0);
        body.Controls.Add(amountsRow);
        return Wrap(body);
    }

    private static Control Fact(string name, string value)
    {
        var field = Stack();
        field.Dock = DockStyle.Fill;
        field.Controls.AddRange([TextLabel(name, Theme.Type.Caption), TextLabel(value, Theme.Type.Emphasis)]);
        return field;
    }

    private static Control Amount(string label, decimal amount, Color? tint = null)
    {
        var font = tint.HasValue ? Theme.Type.Emphasis : Theme.Type.Body;
        var value = TextLabel(Format.Total(amount), font);
        value.TextAlign = ContentAlignment.MiddleRight;
        var row = Columns(Theme.Space.Xxl, TextLabel(label, font), value);
        if (tint is { } color) row.BackColor = color;
        return row;
    }

    private static TableLayoutPanel Columns(int height, params Control[] cells)
    {
        var row = ListControls.Row(height, cells);
        row.Margin = new Padding(0, Theme.Space.Xs, 0, Theme.Space.Xs);
        return row;
    }

    private static TableLayoutPanel Stack() => new()
    {
        Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes, ColumnCount = 1,
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty,
    };

    private static Card Wrap(Control content)
    {
        var card = new Card
        {
            Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, Theme.Space.Md),
        };
        card.Controls.Add(content);
        return card;
    }

    private static Label TextLabel(string text, Font font, int height = Theme.Space.Xl) => new()
    {
        Dock = DockStyle.Fill, Height = height, Text = text, Font = font,
        TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true,
        Margin = new Padding(Theme.Space.Sm, 0, Theme.Space.Sm, 0),
    };

    private void ShowSearchMessage(string message)
    {
        _searchMessage.Text = message;
        _searchMessage.Visible = message.Length != 0;
    }

    private void Reset()
    {
        CancelRequest();
        _selectedCustomerId = null;
        _summary.Hide();
        _actions.Hide();
        _selection = null;
        _invoiceChecks.Clear();
        UpdateActions();
        _invoiceMessage.Text = "";
        _retry.Hide();
        while (_invoices.Controls.Count != 0) _invoices.Controls[0].Dispose();
        _selectedCustomer.Hide();
        _matches.Hide();
        _searchInput.Show();
        ShowSearchMessage("");
        _scroll.AutoScrollPosition = Point.Empty;
    }

    private void CancelRequest()
    {
        _request?.Cancel();
        _request = null;
    }

    private bool Complete(CancellationTokenSource request)
    {
        if (_request != request) return false;
        _request = null;
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) CancelRequest();
        base.Dispose(disposing);
    }
}
