using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Collects the cancellation reason and, per used part, the quantity physically returned to stock. This only
/// gathers input; the service validates it and applies everything atomically.
/// </summary>
internal sealed class CancelRepairForm : AppForm
{
    private readonly IReadOnlyList<RepairPartItem> _parts;
    private readonly TextBox _reason = FormBuilder.TextInput(RepairOrder.MaxReasonLength, multiline: true);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly AntdUI.Button _ok = FormBuilder.ActionButton(Strings.Ok, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);

    public CancelRepairForm(IReadOnlyList<RepairPartItem> parts)
    {
        _parts = parts.Where(p => p.NetQuantity > 0).ToList();

        Text = Strings.CancelWithReturnsTitle;
        ClientSize = new Size(620, 440);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.ReasonRequired, _reason);

        _grid.ReadOnly = false;
        _grid.Columns.AddRange(
            FormBuilder.Column("name", Strings.PartName, 2f),
            FormBuilder.Column("sku", Strings.Sku),
            FormBuilder.Column("max", Strings.ReturnableQuantity),
            FormBuilder.Column("return", Strings.ReturnQuantityColumn));
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            column.ReadOnly = column.Name != "return";
        }

        foreach (var part in _parts)
        {
            _grid.Rows.Add(part.Name, part.Sku, part.NetQuantity, 0);
        }

        var hint = new Label
        {
            Text = Strings.CancelReturnsHint, Dock = DockStyle.Top, Height = 44, ForeColor = Theme.Colors.TextSecondary,
            RightToLeft = RightToLeft.Yes, Padding = new Padding(Theme.Space.Md, 0, Theme.Space.Md, 0),
        };

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_ok);
        bar.Controls.Add(_cancel);
        Controls.Add(_grid);
        Controls.Add(hint);
        Controls.Add(table);
        Controls.Add(bar);

        CancelButton = _cancel;
        _ok.Click += (_, _) => Confirm();
        _cancel.Click += (_, _) => Close();
    }

    public string Reason => _reason.Text.Trim();

    public IReadOnlyList<PartReturnInput> Returns { get; private set; } = [];

    private void Confirm()
    {
        _grid.EndEdit();
        if (string.IsNullOrWhiteSpace(_reason.Text))
        {
            Dialogs.Error(this, Strings.FieldsRequired);
            return;
        }

        var returns = new List<PartReturnInput>();
        for (var i = 0; i < _parts.Count; i++)
        {
            var text = Convert.ToString(_grid.Rows[i].Cells["return"].Value)?.Trim();
            if (!int.TryParse(text, out var quantity) || quantity < 0 || quantity > _parts[i].NetQuantity)
            {
                Dialogs.Error(this, Strings.ReturnQuantityInvalid);
                return;
            }

            if (quantity > 0)
            {
                returns.Add(new PartReturnInput(_parts[i].SparePartId, quantity));
            }
        }

        Returns = returns;
        DialogResult = DialogResult.OK;
    }
}
