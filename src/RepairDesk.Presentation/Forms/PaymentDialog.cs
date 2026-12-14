using System.Globalization;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Collects one Payment, pre-filled with the Outstanding Balance; an excess amount is shown on the amount field.</summary>
internal sealed class PaymentDialog : AppDialog
{
    private readonly BillingService _billing;
    private readonly InvoiceDetail _invoice;
    private readonly int _staff;
    private readonly TextField _amount;
    private decimal _value;

    public PaymentDialog(BillingService billing, InvoiceDetail invoice, int staff)
        : base(Strings.PaymentTitle, Strings.RecordPayment, Theme.Sizes.DialogSmall)
    {
        _billing = billing;
        _invoice = invoice;
        _staff = staff;
        _amount = TextField.Number(Strings.PaymentAmount, invoice.Outstanding.ToString("F3", CultureInfo.InvariantCulture));
        AddContent(new Label
        {
            Text = $"{Strings.OutstandingAmount}: {Format.Total(invoice.Outstanding)}",
            UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        AddContent(_amount);
    }

    protected override TextField? ErrorField(BusinessRuleCode code) =>
        code == BusinessRuleCode.PaymentExceedsOutstanding ? _amount : null;

    protected override bool ValidateInput()
    {
        var valid = _amount.ValidateMoney(out _value);
        if (valid && _value <= 0)
        {
            _amount.SetError(Strings.InvalidPrice);
            return false;
        }
        return valid;
    }

    protected override Task ExecuteAsync() => _billing.RecordPaymentAsync(_invoice.Id, _value, _staff, _invoice.Version);
}
