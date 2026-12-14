using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Add a part (with an opening quantity, recorded as a movement) or edit its descriptive and pricing data.
/// Quantity is never editable here. Closes with OK on success, Retry when the data went stale.
/// </summary>
internal sealed class SparePartEditForm : AppForm
{
    private const decimal MaxPrice = 999_999_999.999m;

    private readonly InventoryService _service;
    private readonly int _staffAccountId;
    private readonly SparePartDetail? _existing;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _name = FormBuilder.TextInput(SparePart.MaxNameLength);
    private readonly TextBox _sku = FormBuilder.TextInput(SparePart.MaxSkuLength);
    private readonly TextBox _category = FormBuilder.TextInput(SparePart.MaxCategoryLength);
    private readonly NumericUpDown _purchase = FormBuilder.MoneyInput(MaxPrice);
    private readonly NumericUpDown _selling = FormBuilder.MoneyInput(MaxPrice);
    private readonly NumericUpDown _minStock = FormBuilder.WholeNumberInput(0, SparePart.MaxQuantity);
    private readonly NumericUpDown _opening = FormBuilder.WholeNumberInput(0, SparePart.MaxQuantity);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    public SparePartEditForm(InventoryService service, int staffAccountId, SparePartDetail? existing = null)
    {
        _service = service;
        _staffAccountId = staffAccountId;
        _existing = existing;

        Text = existing is null ? Strings.SparePartNew : Strings.SparePartEdit;
        ClientSize = new Size(500, existing is null ? 400 : 370);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.PartName, _name);
        FormBuilder.AddRow(table, Strings.Sku, _sku);
        FormBuilder.AddRow(table, Strings.Category, _category);
        FormBuilder.AddRow(table, Strings.PurchasePrice, _purchase);
        FormBuilder.AddRow(table, Strings.SellingPrice, _selling);
        FormBuilder.AddRow(table, Strings.MinStock, _minStock);
        if (existing is null)
        {
            FormBuilder.AddRow(table, Strings.OpeningQuantity, _opening);
        }

        var note = new Label
        {
            Text = existing is null ? Strings.OpeningQuantityNote : Strings.QuantityNote,
            Dock = DockStyle.Bottom,
            Height = 40,
            ForeColor = Theme.Colors.TextSecondary,
            RightToLeft = RightToLeft.Yes,
            Padding = new Padding(Theme.Space.Md, 0, Theme.Space.Md, 0),
        };

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(note);
        Controls.Add(bar);

        if (existing is not null)
        {
            _name.Text = existing.Name;
            _sku.Text = existing.Sku;
            _category.Text = existing.Category;
            _purchase.Value = existing.PurchasePrice;
            _selling.Value = existing.SellingPrice;
            _minStock.Value = existing.MinStock;
        }

        AcceptButton = _save;
        CancelButton = _cancel;
        _save.Click += async (_, _) => await SaveAsync();
        _cancel.Click += (_, _) => Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true; // never abandon a write in flight
            return;
        }

        _cts.Cancel();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        var input = new SparePartInput(
            _name.Text, _sku.Text, _category.Text, _purchase.Value, _selling.Value, (int)_minStock.Value);
        SetBusy(true);
        var outcome = await Dialogs.RunAsync(this, () => _existing is null
            ? _service.CreateAsync(input, (int)_opening.Value, _staffAccountId, _cts.Token)
            : _service.UpdateDetailsAsync(_existing.Id, input, _existing.Version, _cts.Token));
        if (IsDisposed)
        {
            return;
        }

        SetBusy(false);
        switch (outcome)
        {
            case ActionOutcome.Succeeded:
                DialogResult = DialogResult.OK;
                break;
            case ActionOutcome.Stale:
                DialogResult = DialogResult.Retry;
                break;
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ControlBox = !busy;
        foreach (var box in new Control[] { _name, _sku, _category, _purchase, _selling, _minStock, _opening })
        {
            box.Enabled = !busy;
        }

        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
