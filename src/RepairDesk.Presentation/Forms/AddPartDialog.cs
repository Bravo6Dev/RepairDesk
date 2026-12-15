using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Consumes an in-stock Spare Part for a repair: searchable list plus quantity. Stock errors show on the quantity field.</summary>
internal sealed class AddPartDialog : AppDialog
{
    private sealed record Choice(SparePartListItem Part)
    {
        public override string ToString() => string.Format(Strings.PartChoice, Part.Name, Part.Sku, Part.Quantity);
    }

    private readonly RepairService _repairs;
    private readonly RepairDetail _repair;
    private readonly int _staff;
    private readonly IReadOnlyList<SparePartListItem> _stock;
    private readonly TextField _search = new(Strings.SearchParts, null, 100, required: false);
    private readonly ListBox _list = new()
    {
        Dock = DockStyle.Top, Height = Theme.Sizes.ListBoxHeight, Font = Theme.Type.Input, RightToLeft = RightToLeft.Yes,
        IntegralHeight = false, AccessibleName = Strings.PickPart, Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap),
    };
    private readonly TextField _quantity = new(Strings.Quantity, "1", 9);
    private int _amount;

    public AddPartDialog(RepairService repairs, RepairDetail repair, int staff, IReadOnlyList<SparePartListItem> stock)
        : base(Strings.AddPartTitle, Strings.AddPart, Theme.Sizes.DialogSmall)
    {
        _repairs = repairs;
        _repair = repair;
        _staff = staff;
        _stock = stock;
        _quantity.Input.RightToLeft = RightToLeft.No;
        _quantity.Input.TextAlign = HorizontalAlignment.Right;
        AddContent(_search);
        AddContent(_list);
        AddContent(_quantity);
        _search.Input.TextChanged += (_, _) => Filter();
        _list.SelectedIndexChanged += (_, _) => _search.SetError(null);
        Filter();
    }

    private void Filter()
    {
        var text = _search.Value.Trim();
        var selected = (_list.SelectedItem as Choice)?.Part.Id;
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var part in _stock.Where(p => text.Length == 0
                     || p.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
                     || p.Sku.Contains(text, StringComparison.CurrentCultureIgnoreCase)))
        {
            var index = _list.Items.Add(new Choice(part));
            if (part.Id == selected) _list.SelectedIndex = index;
        }
        _list.EndUpdate();
        if (_list.SelectedIndex < 0 && _list.Items.Count > 0) _list.SelectedIndex = 0;
    }

    protected override TextField? ErrorField(BusinessRuleCode code) =>
        code == BusinessRuleCode.InsufficientStock ? _quantity : null;

    protected override bool ValidateInput()
    {
        var picked = _list.SelectedItem is Choice;
        _search.SetError(picked ? null : _list.Items.Count == 0 ? Strings.NoMatchingParts : Strings.PickPartFirst);
        var valid = int.TryParse(_quantity.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out _amount)
            && _amount is >= 1 and <= SparePart.MaxQuantity;
        _quantity.SetError(valid ? null : string.Format(Strings.InvalidPartQuantity, SparePart.MaxQuantity));
        return picked && valid;
    }

    protected override Task ExecuteAsync() =>
        _repairs.ConsumePartAsync(_repair.Id, ((Choice)_list.SelectedItem!).Part.Id, _amount, _staff, _repair.Version);
}
