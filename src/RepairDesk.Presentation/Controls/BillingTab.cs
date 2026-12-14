using System.Globalization;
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
    private readonly Label _warning = new()
    {
        Dock = DockStyle.Fill, AutoSize = true, UseMnemonic = false, ForeColor = Theme.Colors.Warning,
        BackColor = Theme.Colors.WarningTint, Padding = new Padding(Theme.Space.Md),
    };
    private readonly Button _reapprove = Buttons.Default(Strings.RecordReapproval, 160);
    private readonly DataGridView _previewLines = Grids.Create();
    private readonly Control _preview;

    private readonly Label _number = new() { AutoSize = true, Font = Theme.Type.PageTitle, UseMnemonic = false };
    private readonly Panel _badge = new() { Width = 132, Height = Theme.Sizes.ControlHeight };
    private readonly Label _invoiceTotal = Figure();
    private readonly Label _paid = Figure();
    private readonly Label _outstanding = new() { AutoSize = true, Font = Theme.Type.Kpi, UseMnemonic = false };
    private readonly DataGridView _lines = Grids.Create();
    private readonly DataGridView _payments = Grids.Create();
    private readonly Label _noPayments = new() { Text = Strings.NoPaymentsYet, AutoSize = true, ForeColor = Theme.Colors.TextSecondary };
    private readonly Button _deliver = Buttons.Primary(Strings.DeliverDevice);
    private readonly Label _deliverHint = new() { Text = Strings.DeliverBlocked, AutoSize = true, ForeColor = Theme.Colors.Warning };
    private readonly Control _issued;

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
            ShowDiscountProblem();
            ShowTotals();
            DiscountChanged?.Invoke();
        };
        _reapprove.Click += (_, _) => ReapproveRequested?.Invoke();
        _deliver.Click += (_, _) => DeliverRequested?.Invoke();

        var figures = ListControls.Row(Theme.Sizes.NavItem * 2, Labeled(Strings.LaborLine, _labor),
            Labeled(Strings.PartsTotal, _parts), Labeled(Strings.PreDiscountTotal, _subtotal));
        var alert = ListControls.Row(Theme.Sizes.NavItem * 2, _warning, _reapprove);
        _preview = Stack(Title(Strings.InvoicePreviewTitle), figures, _previewLines, _discount,
            Labeled(Strings.InvoiceTotal, _total), alert);

        var summary = ListControls.Row(Theme.Sizes.NavItem * 2, Labeled(Strings.InvoiceNumber, _number),
            Wrap(_badge), Labeled(Strings.InvoiceTotal, _invoiceTotal), Labeled(Strings.PaidAmount, _paid),
            Labeled(Strings.OutstandingAmount, _outstanding));
        var delivery = ListControls.Row(Theme.Sizes.NavItem, _deliver, _deliverHint);
        _issued = Stack(summary, delivery, Title(Strings.InvoiceLinesTitle), _lines,
            Title(Strings.PaymentsTitle), _payments, _noPayments);
        Controls.AddRange([_issued, _preview]);
    }

    /// <summary>Discount text changed (already validated); the page refreshes the header action.</summary>
    public event Action? DiscountChanged;
    public event Action? ReapproveRequested;
    public event Action? DeliverRequested;

    public InvoicePreview? Preview => _data;
    public InvoiceDetail? Invoice => _invoice;

    /// <summary>The Discount to invoice, or null while the field is invalid or above the subtotal.</summary>
    public decimal? Discount => DiscountProblem() is null ? ParsedDiscount : null;

    private decimal ParsedDiscount =>
        decimal.TryParse(_discount.Value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? v : 0m;

    /// <summary>True when the Discount is valid and still leaves the total above the latest approved amount.</summary>
    public bool NeedsReapproval => _invoice is null && _data is { } d && Discount is { } discount && d.NeedsReapproval(discount);

    public void Show(InvoicePreview preview, InvoiceDetail? invoice)
    {
        _data = preview;
        _invoice = invoice;
        _preview.Visible = invoice is null;
        _issued.Visible = invoice is not null;
        if (invoice is null) ShowPreview(preview);
        else ShowInvoice(invoice);
    }

    private void ShowPreview(InvoicePreview p)
    {
        _previewLines.Rows.Clear();
        foreach (var l in p.Lines) _previewLines.Rows.Add(l.PartName, l.Sku, l.Quantity, Format.Money(l.UnitPrice), Format.Money(l.LineTotal));
        _previewLines.ClearSelection();
        _previewLines.Height = GridHeight(_previewLines, p.Lines.Count);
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

    private void ShowInvoice(InvoiceDetail i)
    {
        _number.Text = i.InvoiceNumber;
        _badge.Invalidate();
        _invoiceTotal.Text = Format.Total(i.Total);
        _paid.Text = Format.Total(i.PaidAmount);
        _outstanding.Text = Format.Total(i.Outstanding);
        _outstanding.ForeColor = i.PaymentStatus switch
        {
            InvoicePaymentStatus.Unpaid => Theme.Colors.Error,
            InvoicePaymentStatus.PartiallyPaid => Theme.Colors.Warning,
            _ => Theme.Colors.Success,
        };
        _lines.Rows.Clear();
        foreach (var l in i.Lines) _lines.Rows.Add(l.PartName, l.Sku, l.Quantity, Format.Money(l.UnitPrice), Format.Money(l.LineTotal));
        _lines.ClearSelection();
        _lines.Height = GridHeight(_lines, i.Lines.Count);
        _payments.Rows.Clear();
        foreach (var p in i.Payments)
            _payments.Rows.Add(Format.Date(p.PaidAtUtc.ToLocalTime(), true), Format.Money(p.Amount), p.StaffUsername);
        _payments.ClearSelection();
        _payments.Visible = i.Payments.Count > 0;
        _noPayments.Visible = i.Payments.Count == 0;
        _payments.Height = GridHeight(_payments, i.Payments.Count);
        var delivered = _data?.Status == RepairStatus.Delivered;
        _deliver.Parent!.Visible = !delivered;
        _deliver.Enabled = i.Outstanding == 0;
        _deliverHint.Visible = i.Outstanding > 0;
    }

    /// <summary>The message under the Discount field for the current text, or null when it is acceptable.</summary>
    private string? DiscountProblem()
    {
        if (_data is not { } p) return null;
        var parsed = decimal.TryParse(_discount.Value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value >= 0 && value < 1_000_000_000m && decimal.Round(value, 3) == value;
        return !parsed ? Strings.InvalidPrice : value > p.Subtotal ? Strings.DiscountTooHigh : null;
    }

    private void ShowDiscountProblem() => _discount.SetError(DiscountProblem());

    private int GridHeight(Control grid, int rows) =>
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
