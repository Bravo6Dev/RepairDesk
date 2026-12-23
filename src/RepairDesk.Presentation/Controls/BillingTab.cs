using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

/// <summary>
/// Invoice and Payment tab body. Before the Invoice exists it previews the bill with a Discount; afterwards it shows the
/// summary, Invoice lines and Payments. It owns no writes: the repair page runs them and calls <see cref="Show"/> again.
/// </summary>
internal sealed class BillingTab : Panel
{
    private readonly TextField _discount = TextField.Number(Strings.Discount, "0.000");
    private readonly Label _subtotal = Figure();
    private readonly Label _labor = Figure();
    private readonly Label _parts = Figure();
    private readonly Label _total = new() { AutoSize = true, Font = Theme.Type.Kpi, UseMnemonic = false };
    private readonly InlineAlert _warning = new(AlertKind.Warning);
    private readonly Button _reapprove = Buttons.Default(Strings.RecordReapproval, Theme.Sizes.ButtonLong);
    private readonly DataGridView _previewLines = Grids.Create();
    private readonly Control _preview;

    private readonly Label _number = new() { AutoSize = true, Font = Theme.Type.PageTitle, UseMnemonic = false };
    private readonly Panel _badge = new() { Width = Theme.Sizes.BadgeWidth, Height = Theme.Sizes.ControlHeight };
    private readonly Button _print = Buttons.Primary(Strings.PrintInvoice, OutlineIcons.Print);
    private readonly Button _export = Buttons.Default(Strings.ReportExportPdf, Theme.Sizes.ButtonLong);
    private readonly Label _invoiceTotal = Figure();
    private readonly Label _paid = Figure();
    private readonly Label _outstanding = new() { AutoSize = true, Font = Theme.Type.Kpi, UseMnemonic = false };
    private readonly Label _issuedLabor = Figure();
    private readonly Label _issuedParts = Figure();
    private readonly Label _issuedDiscount = Figure();
    private readonly DataGridView _lines = Grids.Create();
    private readonly DataGridView _payments = Grids.Create();
    private readonly Label _noPayments = new() { Text = Strings.NoPaymentsYet, AutoSize = true, ForeColor = Theme.Colors.TextSecondary };
    private readonly TextField _paymentAmount = TextField.Number(Strings.PaymentAmount, null);
    private readonly PaymentDraft _paymentDraft = new();
    private readonly Button _pay = Buttons.Primary(Strings.RecordPayment);
    private readonly TableLayoutPanel _payment;
    private readonly Label _deliverHint = new() { Text = Strings.DeliverBlocked, AutoSize = true, ForeColor = Theme.Colors.Warning };
    private readonly Button _deliver = Buttons.Primary(Strings.DeliverDevice);
    private readonly Control _issued;
    private readonly Control _unavailable;

    private InvoicePreview? _data;
    private InvoiceDetail? _invoice;

    public BillingTab()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = Theme.Colors.Surface;
        RightToLeft = RightToLeft.Yes;

        _previewLines.Columns.AddRange(Grids.Column("name", Strings.PartName, 2f), Grids.Column("sku", Strings.Sku, priority: 1),
            Grids.Number("qty", Strings.Quantity), Grids.Number("price", Strings.UnitPrice), Grids.Number("total", Strings.LineTotal));
        _lines.Columns.AddRange(Grids.Column("name", Strings.PartName, 2f), Grids.Column("sku", Strings.Sku, priority: 1),
            Grids.Number("qty", Strings.Quantity), Grids.Number("price", Strings.UnitPrice), Grids.Number("total", Strings.LineTotal));
        _payments.Columns.AddRange(Grids.Column("at", Strings.ChangedAt, 1.6f),
            Grids.Number("amount", Format.MoneyHeader(Strings.Amount)), Grids.Column("by", Strings.ByStaff));
        _previewLines.Dock = _lines.Dock = _payments.Dock = DockStyle.Top;

        _badge.Paint += (_, e) =>
        {
            if (_invoice != null) StatusBadge.Payment(_invoice.PaymentStatus).Paint(_badge, e.Graphics, _badge.ClientRectangle);
        };
        _discount.Input.TextChanged += (_, _) =>
        {
            ShowTotals();
            DiscountChanged?.Invoke();
        };
        _reapprove.Click += (_, _) => ReapproveRequested?.Invoke();
        _deliver.Click += (_, _) => DeliverRequested?.Invoke();
        _paymentAmount.Input.TextChanged += (_, _) => _paymentDraft.Text = _paymentAmount.Value;
        _pay.Click += (_, _) => RequestPayment();
        _print.Click += (_, _) => PrintRequested?.Invoke();
        _export.Click += (_, _) => ExportRequested?.Invoke();
        _paymentAmount.Input.KeyDown += (_, e) =>
        {
            if (e.KeyData != Keys.Enter) return;
            e.SuppressKeyPress = true;
            RequestPayment();
        };

        var figures = ListControls.Row(Theme.Sizes.NavItem * 2, Labeled(Strings.LaborLine, _labor),
            Labeled(Strings.PartsTotal, _parts), Labeled(Strings.PreDiscountTotal, _subtotal));
        var alert = ListControls.Row(Theme.Sizes.NavItem * 2, _warning, _reapprove);
        _preview = Stack(Title(Strings.InvoicePreviewTitle), figures, _previewLines, _discount,
            Labeled(Strings.InvoiceTotal, _total), alert);

        var invoiceHeading = ListControls.Row(Theme.Sizes.PageHeader,
            Labeled(Strings.InvoiceNumber, _number), Wrap(_badge), _print, _export);
        var charges = ListControls.Row(Theme.Sizes.NavItem + Theme.Space.Sm,
            Labeled(Strings.PartsTotal, _issuedParts), Labeled(Strings.LaborLine, _issuedLabor), Labeled(Strings.Discount, _issuedDiscount));
        var summary = ListControls.Row(Theme.Sizes.NavItem + Theme.Space.Xl,
            Labeled(Strings.InvoiceTotal, _invoiceTotal), Labeled(Strings.PaidAmount, _paid), Labeled(Strings.OutstandingAmount, _outstanding));
        _paymentAmount.Margin = new Padding(0, 0, Theme.Space.Sm, 0);
        _pay.Anchor = AnchorStyles.Top;
        _pay.Margin = new Padding(0, Theme.Space.Xl, 0, 0);
        _payment = ListControls.Row(Theme.Sizes.ControlHeight, _paymentAmount, _pay,
            new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty });
        _payment.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, Theme.Sizes.ButtonLong + Theme.Space.Xxxl);
        _payment.AutoSize = true;
        _payment.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _payment.RowStyles[0] = new RowStyle(SizeType.AutoSize);
        var delivery = ListControls.Row(Theme.Sizes.ControlHeight, _deliver);
        _issued = Stack(invoiceHeading, charges, summary, _payment, _deliverHint, delivery, Title(Strings.InvoiceLinesTitle), _lines,
            Title(Strings.PaymentsTitle), _payments, _noPayments);
        _unavailable = Stack(new Label
        {
            Text = Strings.ReportNoInvoice, Dock = DockStyle.Top, Height = Theme.Sizes.ControlHeight,
            TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary,
        });
        Controls.AddRange([_issued, _preview, _unavailable]);
    }

    /// <summary>Discount text changed (already validated); the page refreshes the header action.</summary>
    public event Action? DiscountChanged;
    public event Action? ReapproveRequested;
    public event Action<decimal>? PaymentRequested;
    public event Action? DeliverRequested;
    public event Action? PrintRequested;
    public event Action? ExportRequested;

    /// <summary>The Discount to invoice, or null while the field is invalid or above the subtotal.</summary>
    public decimal? Discount => DiscountProblem() is null ? ParsedDiscount : null;

    private decimal ParsedDiscount =>
        Format.TryParseMoney(_discount.Value, out var v) ? v : 0m;

    /// <summary>True when the Discount is valid and still leaves the total above the latest approved amount.</summary>
    public bool NeedsReapproval => _invoice is null && _data is { } d && Discount is { } discount && d.NeedsReapproval(discount);

    public void Show(RepairStatus status, InvoicePreview? preview, InvoiceDetail? invoice)
    {
        _data = preview;
        _invoice = invoice;
        _preview.Visible = preview is not null && invoice is null;
        _issued.Visible = invoice is not null;
        _unavailable.Visible = preview is null && invoice is null;
        var next = BillingFlow.Next(status, invoice);
        _paymentDraft.Refresh(next == BillingAction.RecordPayment ? invoice!.Outstanding : null);
        if (_paymentAmount.Value != _paymentDraft.Text) _paymentAmount.Input.Text = _paymentDraft.Text;
        _paymentAmount.SetError(null);
        if (invoice is not null) ShowInvoice(invoice, next);
        else if (preview is not null) ShowPreview(preview);
    }

    public void FocusPayment()
    {
        ScrollControlIntoView(_payment);
        _paymentAmount.Input.Focus();
        _paymentAmount.Input.SelectAll();
    }

    public void ShowPaymentError(string message)
    {
        _paymentAmount.SetError(message);
        _paymentAmount.Input.Focus();
        ScrollControlIntoView(_payment);
    }

    public bool HasPaymentDraft => _paymentDraft.HasChanges;

    public void ResetPaymentDraft()
    {
        _paymentDraft.Reset();
        if (_paymentAmount.Value != _paymentDraft.Text) _paymentAmount.Input.Text = _paymentDraft.Text;
        _paymentAmount.SetError(null);
    }

    private void RequestPayment()
    {
        if (!_payment.Enabled || !_payment.Visible) return;
        if (!Format.TryParseMoney(_paymentAmount.Value, out var amount) || amount <= 0)
        {
            ShowPaymentError(Strings.InvalidPaymentAmount);
            return;
        }
        PaymentRequested?.Invoke(amount);
    }

    private void ShowPreview(InvoicePreview p)
    {
        _previewLines.Rows.Clear();
        foreach (var l in p.Lines) _previewLines.Rows.Add(l.PartName, l.Sku, l.Quantity, Format.Money(l.UnitPrice), Format.Money(l.LineTotal));
        _previewLines.ClearSelection();
        _previewLines.Height = GridHeight(p.Lines.Count);
        _labor.Text = Format.Total(p.LaborAmount);
        _parts.Text = Format.Total(p.PartsTotal);
        _subtotal.Text = Format.Total(p.Subtotal);
        _discount.Input.ReadOnly = p.Status != RepairStatus.Completed;
        ShowTotals();
    }

    private void ShowTotals()
    {
        if (_invoice is not null || _data is not { } p) return;
        ShowDiscountProblem();
        var valid = DiscountProblem() is null;
        _total.Text = Format.Total(p.TotalAfter(valid ? ParsedDiscount : 0m));
        var reapproval = valid && p.NeedsReapproval(ParsedDiscount);
        _warning.Parent!.Visible = reapproval;
        if (reapproval) _warning.Text = string.Format(Strings.ReapprovalNeeded, Format.Total(p.LatestApprovedAmount!.Value));
    }

    private void ShowInvoice(InvoiceDetail i, BillingAction next)
    {
        _number.Text = i.InvoiceNumber;
        _badge.AccessibleName = Strings.PaymentStatusName(i.PaymentStatus);
        _badge.Invalidate();
        _issuedLabor.Text = Format.Total(i.LaborAmount);
        _issuedParts.Text = Format.Total(i.Subtotal - i.LaborAmount);
        _issuedDiscount.Text = Format.Total(i.Discount);
        _invoiceTotal.Text = Format.Total(i.Total);
        _paid.Text = Format.Total(i.PaidAmount);
        _outstanding.Text = Format.Total(i.Outstanding);
        _outstanding.ForeColor = StatusBadge.Payment(i.PaymentStatus).Ink;
        _lines.Rows.Clear();
        foreach (var l in i.Lines) _lines.Rows.Add(l.PartName, l.Sku, l.Quantity, Format.Money(l.UnitPrice), Format.Money(l.LineTotal));
        _lines.ClearSelection();
        _lines.Height = GridHeight(i.Lines.Count);
        _payments.Rows.Clear();
        foreach (var p in i.Payments)
            _payments.Rows.Add(Format.Date(p.PaidAtUtc.ToLocalTime(), true), Format.Money(p.Amount), p.StaffDisplayName);
        _payments.ClearSelection();
        _payments.Visible = i.Payments.Count > 0;
        _noPayments.Visible = i.Payments.Count == 0;
        _payments.Height = GridHeight(i.Payments.Count);
        _payment.Visible = next == BillingAction.RecordPayment;
        _deliverHint.Visible = next == BillingAction.RecordPayment;
        _deliver.Parent!.Visible = next == BillingAction.Deliver;
    }

    /// <summary>The message under the Discount field for the current text, or null when it is acceptable.</summary>
    private string? DiscountProblem()
    {
        if (_data is not { } p) return null;
        var parsed = Format.TryParseMoney(_discount.Value, out var value);
        return !parsed ? Strings.InvalidPrice : value > p.Subtotal ? Strings.DiscountTooHigh : null;
    }

    private void ShowDiscountProblem() => _discount.SetError(DiscountProblem());

    private int GridHeight(int rows) =>
        Theme.Scale(this, Theme.Sizes.GridHeader + Math.Max(1, Math.Min(rows, 8)) * Theme.Sizes.GridRow + 2);

    private static Label Figure() => new() { AutoSize = true, Font = Theme.Type.SectionTitle, UseMnemonic = false };

    private static Label Title(string text) => new()
    {
        Text = text, Dock = DockStyle.Top, Height = Theme.Sizes.ControlHeight,
        Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
    };

    private static Control Wrap(Control control)
    {
        var panel = new Panel { Width = control.Width + Theme.Space.Lg, Dock = DockStyle.None };
        panel.Controls.Add(control);
        control.Location = new Point(0, Theme.Space.Sm);
        return panel;
    }

    private static Control Labeled(string caption, Control value)
    {
        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 0, Theme.Space.Xl, 0) };
        table.Controls.Add(new Label { Text = caption, AutoSize = true, ForeColor = Theme.Colors.TextSecondary, UseMnemonic = false });
        table.Controls.Add(value);
        return table;
    }

    private static TableLayoutPanel Stack(params Control[] controls)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
            Padding = new Padding(Theme.Space.Lg),
        };
        foreach (var control in controls)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(control, 0, table.RowCount++);
        }
        return table;
    }
}
