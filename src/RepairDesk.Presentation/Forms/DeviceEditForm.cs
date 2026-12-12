using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Add a device to a customer or edit one. Closes with OK on success, Retry when the data went stale.</summary>
internal sealed class DeviceEditForm : AppForm
{
    private readonly DeviceService _service;
    private readonly int _customerId;
    private readonly DeviceSummary? _existing;
    private readonly CancellationTokenSource _cts = new();
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
    private readonly TextBox _brand = FormBuilder.TextInput(Device.MaxBrandLength);
    private readonly TextBox _model = FormBuilder.TextInput(Device.MaxModelLength);
    private readonly TextBox _serial = FormBuilder.TextInput(Device.MaxSerialNumberLength);
    private readonly TextBox _notes = FormBuilder.TextInput(Device.MaxNotesLength, multiline: true);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    public DeviceEditForm(DeviceService service, int customerId, DeviceSummary? existing = null)
    {
        _service = service;
        _customerId = customerId;
        _existing = existing;

        Text = existing is null ? Strings.DeviceNew : Strings.DeviceEdit;
        ClientSize = new Size(480, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _type.DisplayMember = nameof(TypeItem.Name);
        _type.ValueMember = nameof(TypeItem.Value);
        _type.DataSource = Enum.GetValues<DeviceType>().Select(t => new TypeItem(t, Strings.DeviceTypeName(t))).ToList();

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.DeviceTypeLabel, _type);
        FormBuilder.AddRow(table, Strings.Brand, _brand);
        FormBuilder.AddRow(table, Strings.Model, _model);
        FormBuilder.AddRow(table, Strings.SerialNumber, _serial);
        FormBuilder.AddRow(table, Strings.Notes, _notes);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        if (existing is not null)
        {
            _type.SelectedValue = existing.Type;
            _brand.Text = existing.Brand;
            _model.Text = existing.Model;
            _serial.Text = existing.SerialNumber;
            _notes.Text = existing.Notes;
        }

        AcceptButton = _save;
        CancelButton = _cancel;
        _save.Click += async (_, _) => await SaveAsync();
        _cancel.Click += (_, _) => Close();
    }

    private sealed record TypeItem(DeviceType Value, string Name);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true;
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

        var input = new DeviceInput((DeviceType)_type.SelectedValue!, _brand.Text, _model.Text, _serial.Text, _notes.Text);
        SetBusy(true);
        var outcome = await Dialogs.RunAsync(this, () => _existing is null
            ? _service.AddAsync(_customerId, input, _cts.Token)
            : _service.UpdateAsync(_existing.Id, input, _existing.Version, _cts.Token));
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
        foreach (Control control in new Control[] { _type, _brand, _model, _serial, _notes })
        {
            control.Enabled = !busy;
        }

        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
