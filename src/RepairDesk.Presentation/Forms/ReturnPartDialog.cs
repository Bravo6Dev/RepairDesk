using System.Globalization;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Returns unused quantity of a part the repair already consumed.</summary>
internal sealed class ReturnPartDialog : AppDialog
{
    private readonly RepairService _repairs;
    private readonly RepairDetail _repair;
    private readonly RepairPartItem _part;
    private readonly int _staff;
    private readonly TextField _quantity = new(Strings.Quantity, "1", 9);
    private int _amount;

    public ReturnPartDialog(RepairService repairs, RepairDetail repair, RepairPartItem part, int staff)
        : base(Strings.ReturnPartTitle, Strings.ReturnPart, Theme.Sizes.DialogSmall)
    {
        _repairs = repairs;
        _repair = repair;
        _part = part;
        _staff = staff;
        AddContent(new Label
        {
            Text = $"{part.Name} ({part.Sku})\n{Strings.ReturnableQuantity}: {part.NetQuantity}",
            UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        _quantity.Input.RightToLeft = RightToLeft.No;
        _quantity.Input.TextAlign = HorizontalAlignment.Right;
        AddContent(_quantity);
    }

    protected override TextField? ErrorField(BusinessRuleCode code) =>
        code is BusinessRuleCode.ReturnExceedsConsumed or BusinessRuleCode.PartNotUsed ? _quantity : null;

    protected override bool ValidateInput()
    {
        var valid = int.TryParse(_quantity.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out _amount)
            && _amount >= 1 && _amount <= _part.NetQuantity;
        _quantity.SetError(valid ? null : string.Format(Strings.InvalidPartQuantity, _part.NetQuantity));
        return valid;
    }

    protected override Task ExecuteAsync() =>
        _repairs.ReturnPartAsync(_repair.Id, _part.SparePartId, _amount, _staff, _repair.Version);
}
