using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class StockChangeForm : AppDialog
{
    private readonly InventoryService _service;
    private readonly int _staffAccountId;
    private readonly int _partId;
    private readonly TextField _amount;
    private readonly TextField _reason;
    private int _delta;

    public StockChangeForm(InventoryService service, int staffAccountId, SparePartDetail part)
        : base(Strings.StockInTitle, Strings.Save, Theme.Sizes.DialogSmall)
    {
        _service = service;
        _staffAccountId = staffAccountId;
        _partId = part.Id;
        AddContent(new Label
        {
            Text = $"{part.Name} ({part.Sku})\n{Strings.CurrentQuantity}: {part.Quantity}",
            UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        _amount = TextField.Number(Strings.QuantityToAdd, "1");
        _reason = new(Strings.ReasonOptional, null, StockMovement.MaxReasonLength, required: false);
        AddContent(_amount);
        AddContent(_reason);
    }

    protected override TextField? ErrorField(BusinessRuleCode code)
        => code == BusinessRuleCode.InsufficientStock ? _amount : null;

    protected override bool ValidateInput()
    {
        var valid = int.TryParse(_amount.Value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _delta)
            && _delta is > 0 and <= SparePart.MaxQuantity;
        _amount.SetError(valid ? null : string.Format(Strings.InvalidStockIn, SparePart.MaxQuantity));
        return _reason.ValidateRequired() && valid;
    }

    protected override Task ExecuteAsync() => _service.StockInAsync(_partId, _delta, _reason.Value, _staffAccountId);
}
