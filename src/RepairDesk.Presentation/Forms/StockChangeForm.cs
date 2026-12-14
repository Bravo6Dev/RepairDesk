using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Stock In (positive quantity, optional reason) or Adjustment (signed delta, mandatory reason) for one part.
/// Closes with OK on success, Retry when the data went stale (caller reloads).
/// </summary>
internal sealed class StockChangeForm : AppForm
{
    private readonly InventoryService _service;
    private readonly int _staffAccountId;
    private readonly SparePartDetail _part;
    private readonly bool _isAdjustment;
    private readonly CancellationTokenSource _cts = new();
    private readonly NumericUpDown _amount;
    private readonly TextBox _reason = FormBuilder.TextInput(StockMovement.MaxReasonLength, multiline: true);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    public StockChangeForm(InventoryService service, int staffAccountId, SparePartDetail part, bool isAdjustment)
    {
        _service = service;
        _staffAccountId = staffAccountId;
        _part = part;
        _isAdjustment = isAdjustment;
        _amount = isAdjustment
            ? FormBuilder.WholeNumberInput(-SparePart.MaxQuantity, SparePart.MaxQuantity)
            : FormBuilder.WholeNumberInput(1, SparePart.MaxQuantity);

        Text = isAdjustment ? Strings.StockAdjustTitle : Strings.StockInTitle;
        ClientSize = new Size(480, isAdjustment ? 330 : 310);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var current = new Label { Text = $"{part.Name} ({part.Sku})", AutoSize = true };
        var currentQuantity = new Label { Text = part.Quantity.ToString(), AutoSize = true };

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.PartName, current);
        FormBuilder.AddRow(table, Strings.CurrentQuantity, currentQuantity);
        FormBuilder.AddRow(table, isAdjustment ? Strings.AdjustDelta : Strings.QuantityToAdd, _amount);
        FormBuilder.AddRow(table, isAdjustment ? Strings.Reason : Strings.ReasonOptional, _reason);

        var hint = new Label
        {
            Text = isAdjustment ? Strings.AdjustHint : string.Empty,
            Dock = DockStyle.Bottom,
            Height = 30,
            ForeColor = Theme.Colors.TextSecondary,
            RightToLeft = RightToLeft.Yes,
            Padding = new Padding(Theme.Space.Md, 0, Theme.Space.Md, 0),
        };

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(hint);
        Controls.Add(bar);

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

        var amount = (int)_amount.Value;
        var reason = _reason.Text;
        SetBusy(true);
        var outcome = await Dialogs.RunAsync(this, () => _isAdjustment
            ? _service.AdjustAsync(_part.Id, amount, reason, _staffAccountId, _cts.Token)
            : _service.StockInAsync(_part.Id, amount, reason, _staffAccountId, _cts.Token));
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
        _amount.Enabled = !busy;
        _reason.Enabled = !busy;
        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
