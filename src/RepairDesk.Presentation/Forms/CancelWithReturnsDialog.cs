using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Cancels a repair that still has consumed parts: reason plus, per part, how much physically goes back to stock.
/// The service validates and applies everything atomically; what is not returned stays consumed.
/// </summary>
internal sealed class CancelWithReturnsDialog : AppDialog
{
    private readonly RepairService _repairs;
    private readonly RepairDetail _repair;
    private readonly int _staff;
    private readonly IReadOnlyList<RepairPartItem> _parts;
    private readonly TextField _reason = new(Strings.Reason, null, RepairOrder.MaxReasonLength, multiline: true);
    private readonly DataGridView _grid = Grids.Create();
    private readonly Label _gridError = new()
    {
        AutoSize = true, ForeColor = Theme.Colors.Error, Font = Theme.Type.Caption, Visible = false,
        Margin = new Padding(0, Theme.Space.Xs, 0, 0),
    };
    private IReadOnlyList<PartReturnInput> _returns = [];

    public CancelWithReturnsDialog(RepairService repairs, RepairDetail repair, int staff)
        : base(Strings.CancelWithReturnsTitle, Strings.CancelRepair, Theme.Sizes.DialogMedium, confirm: true, danger: true)
    {
        _repairs = repairs;
        _repair = repair;
        _staff = staff;
        _parts = repair.Parts.Where(p => p.NetQuantity > 0).ToList();
        AddContent(new Label
        {
            Text = Strings.CancelWithReturnsConfirm + "\n" + Strings.CancelReturnsHint,
            UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        AddContent(_reason);
        _grid.ReadOnly = false;
        _grid.Dock = DockStyle.Top;
        _grid.Columns.AddRange(Grids.Column("name", Strings.PartName, 2f), Grids.Column("sku", Strings.Sku, priority: 1),
            Grids.Number("max", Strings.ReturnableQuantity), Grids.Number("return", Strings.ReturnQuantityColumn));
        foreach (DataGridViewColumn column in _grid.Columns) column.ReadOnly = column.Name != "return";
        foreach (var part in _parts) _grid.Rows.Add(part.Name, part.Sku, part.NetQuantity, 0);
        _grid.AccessibleName = Strings.ReturnQuantityColumn;
        _grid.Height = Theme.Sizes.GridHeader + Math.Min(_parts.Count, 5) * Theme.Sizes.GridRow + 2;
        AddContent(_grid);
        AddContent(_gridError);
    }

    protected override bool ValidateInput()
    {
        _grid.EndEdit();
        var validReason = _reason.ValidateRequired();
        var returns = new List<PartReturnInput>();
        var valid = true;
        for (var i = 0; i < _parts.Count; i++)
        {
            var text = Convert.ToString(_grid.Rows[i].Cells["return"].Value, CultureInfo.InvariantCulture)?.Trim();
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) || quantity > _parts[i].NetQuantity)
            {
                valid = false;
                break;
            }
            if (quantity > 0) returns.Add(new PartReturnInput(_parts[i].SparePartId, quantity));
        }
        _gridError.Text = Strings.ReturnQuantityInvalid;
        _gridError.Visible = !valid;
        _returns = returns;
        return validReason && valid;
    }

    protected override Task ExecuteAsync() =>
        _repairs.CancelAsync(_repair.Id, _reason.Value, _returns, _staff, _repair.Version);
}
