using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class SparePartEditForm : AppDialog
{
    private readonly InventoryService _service;
    private readonly int _staffAccountId;
    private readonly SparePartDetail? _existing;
    private readonly TextField _name, _sku, _category, _purchase, _selling, _minimum;
    private readonly TextField? _opening;
    private decimal _purchasePrice, _sellingPrice;
    private int _minStock, _openingQuantity;

    public SparePartEditForm(InventoryService service, int staffAccountId, SparePartDetail? existing = null)
        : base(existing == null ? Strings.SparePartNew : Strings.SparePartEdit, Strings.Save)
    {
        _service = service;
        _staffAccountId = staffAccountId;
        _existing = existing;
        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty,
            ColumnStyles = { new(SizeType.Percent, 50), new(SizeType.Percent, 50) },
        };
        _name = new(Strings.PartName, existing?.Name, SparePart.MaxNameLength);
        _sku = new(Strings.Sku, existing?.Sku, SparePart.MaxSkuLength);
        _category = new(Strings.Category, existing?.Category, SparePart.MaxCategoryLength);
        _minimum = TextField.Number(Strings.MinStock, (existing?.MinStock ?? 0).ToString());
        _purchase = TextField.Number(Strings.PurchasePrice, (existing?.PurchasePrice ?? 0).ToString("F3", CultureInfo.InvariantCulture));
        _selling = TextField.Number(Strings.SellingPrice, (existing?.SellingPrice ?? 0).ToString("F3", CultureInfo.InvariantCulture));
        fields.Controls.AddRange([_name, _sku, _category, _minimum, _purchase, _selling]);
        if (existing == null)
        {
            _opening = TextField.Number(Strings.OpeningQuantity, "0");
            fields.Controls.Add(_opening);
        }
        foreach (Control field in fields.Controls)
            field.Margin = new Padding(Theme.Space.Sm, 0, Theme.Space.Sm, Theme.Sizes.FieldGap);

        AddContent(fields);
        AddContent(new Label
        {
            AutoSize = true, Dock = DockStyle.Fill, ForeColor = Theme.Colors.TextSecondary,
            Text = existing == null ? Strings.OpeningQuantityNote : Strings.QuantityNote,
        });
    }

    protected override TextField? ErrorField(BusinessRuleCode code)
        => code == BusinessRuleCode.SkuAlreadyExists ? _sku : null;

    protected override bool ValidateInput() =>
        _name.ValidateRequired() & _sku.ValidateRequired() & _category.ValidateRequired()
        & ValidateQuantity(_minimum, out _minStock)
        & ValidatePrice(_purchase, out _purchasePrice) & ValidatePrice(_selling, out _sellingPrice)
        & (_opening == null || ValidateQuantity(_opening, out _openingQuantity));

    private static bool ValidateQuantity(TextField field, out int quantity)
    {
        var valid = int.TryParse(field.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out quantity)
            && quantity <= SparePart.MaxQuantity;
        field.SetError(valid ? null : string.Format(Strings.InvalidQuantity, SparePart.MaxQuantity));
        return valid;
    }

    private static bool ValidatePrice(TextField field, out decimal price)
    {
        var valid = decimal.TryParse(field.Value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price)
            && price < 1_000_000_000m && decimal.Round(price, 3) == price;
        field.SetError(valid ? null : Strings.InvalidPrice);
        return valid;
    }

    protected override Task ExecuteAsync()
    {
        var input = new SparePartInput(_name.Value, _sku.Value, _category.Value, _purchasePrice, _sellingPrice, _minStock);
        return _existing == null
            ? _service.CreateAsync(input, _openingQuantity, _staffAccountId)
            : _service.UpdateDetailsAsync(_existing.Id, input, _existing.Version);
    }
}
