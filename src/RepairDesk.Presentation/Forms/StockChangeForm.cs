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
    private readonly bool _isAdjustment;
    private readonly TextField _amount;
    private readonly TextField _reason;
    private int _delta;

    public StockChangeForm(InventoryService service, int staffAccountId, SparePartDetail part, bool isAdjustment)
        : base(isAdjustment ? Strings.StockAdjustTitle : Strings.StockInTitle, Strings.Save, Theme.Sizes.DialogSmall)
    {
        _service = service;
        _staffAccountId = staffAccountId;
        _partId = part.Id;
        _isAdjustment = isAdjustment;
        AddContent(new Label
        {
            Text = $"{part.Name} ({part.Sku})\n{Strings.CurrentQuantity}: {part.Quantity}",
            UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        _amount = TextField.Number(isAdjustment ? Strings.AdjustDelta : Strings.QuantityToAdd, isAdjustment ? null : "1");
        _reason = new(isAdjustment ? Strings.Reason : Strings.ReasonOptional, null, StockMovement.MaxReasonLength, isAdjustment);
        AddContent(_amount);
        AddContent(_reason);
        if (isAdjustment)
            AddContent(new Label
            {
                AutoSize = true, Dock = DockStyle.Fill, Text = Strings.AdjustHint, ForeColor = Theme.Colors.TextSecondary,
            });
    }

    protected override TextField? ErrorField(BusinessRuleCode code)
        => code == BusinessRuleCode.InsufficientStock ? _amount : null;

    protected override bool ValidateInput()
    {
        var valid = int.TryParse(_amount.Value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _delta)
            && _delta is >= -SparePart.MaxQuantity and <= SparePart.MaxQuantity
            && (_isAdjustment ? _delta != 0 : _delta > 0);
        _amount.SetError(valid ? null : string.Format(
            _isAdjustment ? Strings.InvalidAdjustment : Strings.InvalidStockIn, SparePart.MaxQuantity));
        return _reason.ValidateRequired() && valid;
    }

    protected override Task ExecuteAsync() => _isAdjustment
        ? _service.AdjustAsync(_partId, _delta, _reason.Value, _staffAccountId)
        : _service.StockInAsync(_partId, _delta, _reason.Value, _staffAccountId);
}
