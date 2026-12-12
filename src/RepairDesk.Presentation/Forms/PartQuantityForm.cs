using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Consumes a part from stock for a repair (pick part, quantity) or returns unused quantity of a part it already used.
/// Closes with OK on success and Retry when the repair or stock went stale (caller reloads).
/// </summary>
internal sealed class PartQuantityForm : AppForm
{
    private readonly RepairService _repairs;
    private readonly RepairDetail _detail;
    private readonly int _staffAccountId;
    private readonly RepairPartItem? _returning;
    private readonly CancellationTokenSource _cts = new();
    private readonly ComboBox _part = new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
    private readonly Label _available = new() { AutoSize = true };
    private readonly NumericUpDown _quantity = FormBuilder.WholeNumberInput(1, SparePart.MaxQuantity);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    /// <summary>Consume mode: <paramref name="returning"/> is null and <paramref name="parts"/> lists what can be picked.</summary>
    public PartQuantityForm(
        RepairService repairs, RepairDetail detail, int staffAccountId, IReadOnlyList<SparePartListItem> parts, RepairPartItem? returning)
    {
        _repairs = repairs;
        _detail = detail;
        _staffAccountId = staffAccountId;
        _returning = returning;

        Text = returning is null ? Strings.AddPartTitle : Strings.ReturnPartTitle;
        ClientSize = new Size(480, 270);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        if (returning is null)
        {
            _part.DisplayMember = nameof(SparePartListItem.Name);
            _part.DataSource = parts.Where(p => p.Quantity > 0).ToList();
            _part.SelectedIndexChanged += (_, _) => ShowAvailable();
            FormBuilder.AddRow(table, Strings.PickPart, _part);
            FormBuilder.AddRow(table, Strings.AvailableQuantity, _available);
            ShowAvailable();
        }
        else
        {
            FormBuilder.AddRow(table, Strings.PartName, new Label { Text = $"{returning.Name} ({returning.Sku})", AutoSize = true });
            FormBuilder.AddRow(table, Strings.ReturnableQuantity, new Label { Text = returning.NetQuantity.ToString(), AutoSize = true });
            _quantity.Maximum = returning.NetQuantity;
        }

        FormBuilder.AddRow(table, Strings.Quantity, _quantity);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        CancelButton = _cancel;
        _save.Click += async (_, _) => await SaveAsync();
        _cancel.Click += (_, _) => Close();
    }

    private void ShowAvailable() =>
        _available.Text = _part.SelectedItem is SparePartListItem item ? item.Quantity.ToString() : "-";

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

        var quantity = (int)_quantity.Value;
        int sparePartId;
        if (_returning is not null)
        {
            sparePartId = _returning.SparePartId;
        }
        else if (_part.SelectedItem is SparePartListItem picked)
        {
            sparePartId = picked.Id;
        }
        else
        {
            Dialogs.Error(this, Strings.PickPartFirst);
            return;
        }

        SetBusy(true);
        var outcome = await Dialogs.RunAsync(this, () => _returning is null
            ? _repairs.ConsumePartAsync(_detail.Id, sparePartId, quantity, _staffAccountId, _detail.Version, _cts.Token)
            : _repairs.ReturnPartAsync(_detail.Id, sparePartId, quantity, _staffAccountId, _detail.Version, _cts.Token));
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
        _part.Enabled = !busy;
        _quantity.Enabled = !busy;
        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
