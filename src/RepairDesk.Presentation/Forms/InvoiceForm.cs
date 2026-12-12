using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// The bill of one repair: preview with a discount and invoice creation, then payments and delivery. Every action sends the
/// version it was shown with; a conflict or refusal reloads what is on screen (never a blind retry).
/// </summary>
internal sealed class InvoiceForm : AppForm
{
    private readonly BillingService _billing;
    private readonly int _repairId;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly Label _title = new() { AutoSize = true, Font = Ui.Heading };
    private readonly Label _repairStatus = new() { AutoSize = true };
    private readonly Label _labor = new() { AutoSize = true };
    private readonly Label _parts = new() { AutoSize = true };
    private readonly Label _subtotal = new() { AutoSize = true };
    private readonly Label _approved = new() { AutoSize = true };
    private readonly NumericUpDown _discount = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly Label _total = new() { AutoSize = true, Font = Ui.Heading };
    private readonly Label _paid = new() { AutoSize = true };
    private readonly Label _outstanding = new() { AutoSize = true };
    private readonly Label _paymentStatus = new() { AutoSize = true };
    private readonly Label _warning = new() { AutoSize = false, Height = 40, ForeColor = Ui.Danger, RightToLeft = RightToLeft.Yes };
    private readonly NumericUpDown _payment = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly AntdUI.Button _pay = FormBuilder.ActionButton(Strings.RecordPayment, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _create = FormBuilder.ActionButton(Strings.CreateInvoice, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _deliver = FormBuilder.ActionButton(Strings.DeliverDevice, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _close = FormBuilder.ActionButton(Strings.Close);
    private readonly DataGridView _lines = FormBuilder.ReadOnlyGrid();
    private readonly DataGridView _payments = FormBuilder.ReadOnlyGrid();
    private readonly TableLayoutPanel _paymentRow = new()
    {
        ColumnCount = 2, Height = 40, RightToLeft = RightToLeft.Yes,
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 140) },
    };

    private InvoicePreview? _preview;
    private InvoiceDetail? _invoice;
    private bool _busy;

    public InvoiceForm(BillingService billing, int repairId, int staffAccountId)
    {
        _billing = billing;
        _repairId = repairId;
        _staffAccountId = staffAccountId;

        Text = Strings.InvoiceTitle;
        ClientSize = new Size(860, 800);
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _paymentRow.Controls.Add(_payment, 0, 0);
        _paymentRow.Controls.Add(_pay, 1, 0);

        var info = FormBuilder.FieldTable();
        FormBuilder.AddRow(info, Strings.InvoiceNumber, _title);
        FormBuilder.AddRow(info, Strings.RepairNumber + " / " + Strings.Status, _repairStatus);
        FormBuilder.AddRow(info, Strings.LaborCost, _labor);
        FormBuilder.AddRow(info, Strings.PartsTotal, _parts);
        FormBuilder.AddRow(info, Strings.Subtotal, _subtotal);
        FormBuilder.AddRow(info, Strings.LatestApproved, _approved);
        FormBuilder.AddRow(info, Strings.Discount, _discount);
        FormBuilder.AddRow(info, Strings.InvoiceTotal, _total);
        FormBuilder.AddRow(info, Strings.PaidAmount, _paid);
        FormBuilder.AddRow(info, Strings.OutstandingAmount, _outstanding);
        FormBuilder.AddRow(info, Strings.PaymentStatusLabel, _paymentStatus);
        FormBuilder.AddRow(info, Strings.PaymentAmount, _paymentRow);
        FormBuilder.AddRow(info, string.Empty, _warning);

        _lines.Columns.AddRange(
            FormBuilder.Column("name", Strings.PartName, 2f),
            FormBuilder.Column("sku", Strings.Sku),
            FormBuilder.Column("qty", Strings.Quantity),
            FormBuilder.Column("price", Strings.UnitPrice),
            FormBuilder.Column("total", Strings.LineTotal));
        _payments.Columns.AddRange(
            FormBuilder.Column("at", Strings.ChangedAt, 1.3f),
            FormBuilder.Column("amount", Strings.Amount),
            FormBuilder.Column("by", Strings.ByStaff));
        _lines.Height = 110;
        _lines.Dock = DockStyle.Top;
        _payments.Height = 110;
        _payments.Dock = DockStyle.Top;

        var actions = FormBuilder.ButtonBar();
        actions.Controls.AddRange([_create, _deliver, _close]);

        var lower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Ui.Gap) };
        lower.Controls.Add(_payments);
        lower.Controls.Add(new Label { Text = Strings.PaymentsTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });
        lower.Controls.Add(_lines);
        lower.Controls.Add(new Label { Text = Strings.InvoiceLinesTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });

        Controls.Add(lower);
        Controls.Add(actions);
        Controls.Add(info);

        CancelButton = _close;
        _close.Click += (_, _) => Close();
        _discount.ValueChanged += OnDiscountChanged;
        _create.Click += async (_, _) => await CreateAsync();
        _pay.Click += async (_, _) => await PayAsync();
        _deliver.Click += async (_, _) => await DeliverAsync();
        UpdateButtons();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true; // never abandon a write in flight
            return;
        }

        _cts.Cancel();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task LoadAsync()
    {
        InvoicePreview? preview = null;
        InvoiceDetail? invoice = null;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            preview = await _billing.PreviewAsync(_repairId, _cts.Token);
            invoice = await _billing.GetByRepairAsync(_repairId, _cts.Token);
        });
        if (IsDisposed)
        {
            return;
        }

        if (outcome != ActionOutcome.Succeeded || preview is null)
        {
            DialogResult = DialogResult.Retry; // repair vanished or database failed: let the caller reload
            return;
        }

        _preview = preview;
        _invoice = invoice;
        _repairStatus.Text = $"{preview.RepairNumber} / {Strings.RepairStatusName(preview.Status)}";
        _title.Text = invoice?.InvoiceNumber ?? Strings.InvoiceNotIssued;
        _approved.Text = preview.LatestApprovedAmount is { } latest ? ServiceSupport.Money(latest) : "-";

        _lines.Rows.Clear();
        var lines = invoice?.Lines ?? preview.Lines;
        foreach (var line in lines)
        {
            _lines.Rows.Add(line.PartName, line.Sku, line.Quantity, ServiceSupport.Money(line.UnitPrice), ServiceSupport.Money(line.LineTotal));
        }

        _lines.ClearSelection();

        _payments.Rows.Clear();
        foreach (var payment in invoice?.Payments ?? [])
        {
            _payments.Rows.Add(payment.PaidAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), ServiceSupport.Money(payment.Amount), payment.StaffUsername);
        }

        _payments.ClearSelection();

        _discount.ValueChanged -= OnDiscountChanged;
        _discount.Maximum = invoice is null ? Math.Max(0m, preview.Subtotal) : 999_999_999.999m;
        _discount.Value = invoice?.Discount ?? 0m;
        _discount.ValueChanged += OnDiscountChanged;
        _payment.Value = 0m;
        ShowTotals();
        UpdateButtons();
    }

    private void OnDiscountChanged(object? sender, EventArgs e)
    {
        ShowTotals();
        UpdateButtons();
    }

    /// <summary>Totals shown from the invoice when it exists, otherwise from the preview and the discount typed so far.</summary>
    private void ShowTotals()
    {
        if (_preview is not { } preview)
        {
            return;
        }

        if (_invoice is { } invoice)
        {
            _labor.Text = ServiceSupport.Money(invoice.LaborAmount);
            _parts.Text = ServiceSupport.Money(invoice.Subtotal - invoice.LaborAmount);
            _subtotal.Text = ServiceSupport.Money(invoice.Subtotal);
            _total.Text = ServiceSupport.Money(invoice.Total);
            _paid.Text = ServiceSupport.Money(invoice.PaidAmount);
            _outstanding.Text = ServiceSupport.Money(invoice.Outstanding);
            _paymentStatus.Text = Strings.PaymentStatusName(invoice.PaymentStatus);
            _warning.Text = string.Empty;
            return;
        }

        _labor.Text = ServiceSupport.Money(preview.LaborAmount);
        _parts.Text = ServiceSupport.Money(preview.PartsTotal);
        _subtotal.Text = ServiceSupport.Money(preview.Subtotal);
        _total.Text = ServiceSupport.Money(preview.Subtotal - _discount.Value);
        _paid.Text = ServiceSupport.Money(0m);
        _outstanding.Text = ServiceSupport.Money(preview.Subtotal - _discount.Value);
        _paymentStatus.Text = "-";
        _warning.Text = preview.Status != RepairStatus.Completed
            ? Strings.InvoiceNeedsCompleted
            : _discount.Value < preview.MinimumDiscount
                ? Strings.ReapprovalNeededForInvoice
                : string.Empty;
    }

    private void UpdateButtons()
    {
        var idle = !_busy && _preview is not null;
        var completed = _preview?.Status == RepairStatus.Completed;
        var hasInvoice = _invoice is not null;
        _create.Visible = !hasInvoice;
        _create.Enabled = idle && completed && _discount.Value >= (_preview?.MinimumDiscount ?? 0m);
        _discount.Enabled = idle && !hasInvoice && completed;
        var canPay = hasInvoice && _invoice!.Outstanding > 0 && completed;
        _paymentRow.Visible = canPay;
        _pay.Enabled = idle && canPay;
        _payment.Enabled = idle && canPay;
        _deliver.Visible = hasInvoice && completed;
        _deliver.Enabled = idle && hasInvoice && completed && _invoice!.Outstanding == 0;
        _close.Enabled = !_busy;
    }

    private async Task RunAsync(Func<InvoicePreview, InvoiceDetail?, Task> action)
    {
        if (_busy || _preview is not { } preview)
        {
            return;
        }

        var invoice = _invoice;
        _busy = true;
        ControlBox = false;
        UpdateButtons();
        await Dialogs.RunAsync(this, () => action(preview, invoice));
        if (IsDisposed)
        {
            return;
        }

        _busy = false;
        ControlBox = true;
        await LoadAsync(); // success, refusal and conflict alike: show the current truth
    }

    private async Task CreateAsync()
    {
        var discount = _discount.Value;
        if (!Dialogs.Confirm(this, Strings.CreateInvoiceConfirm))
        {
            return;
        }

        await RunAsync((p, _) => _billing.CreateInvoiceAsync(_repairId, discount, p.RepairVersion, _cts.Token));
    }

    private async Task PayAsync()
    {
        var amount = _payment.Value;
        await RunAsync((_, invoice) => _billing.RecordPaymentAsync(invoice!.Id, amount, _staffAccountId, invoice.Version, _cts.Token));
    }

    private async Task DeliverAsync()
    {
        if (!Dialogs.Confirm(this, Strings.DeliverConfirm))
        {
            return;
        }

        await RunAsync((p, _) => _billing.DeliverAsync(_repairId, _staffAccountId, p.RepairVersion, _cts.Token));
    }

}
