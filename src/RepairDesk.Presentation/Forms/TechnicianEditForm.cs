using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Add or edit a technician. Closes with OK on success, Retry when the data went stale (caller reloads).</summary>
internal sealed class TechnicianEditForm : AppForm
{
    private readonly TechnicianService _service;
    private readonly TechnicianDetail? _existing;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _name = FormBuilder.TextInput(Technician.MaxFullNameLength);
    private readonly TextBox _phone = FormBuilder.TextInput(Technician.MaxPhoneLength);
    private readonly TextBox _specialization = FormBuilder.TextInput(Technician.MaxSpecializationLength);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    public TechnicianEditForm(TechnicianService service, TechnicianDetail? existing = null)
    {
        _service = service;
        _existing = existing;

        Text = existing is null ? Strings.TechnicianNew : Strings.TechnicianEdit;
        ClientSize = new Size(480, 220);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.FullName, _name);
        FormBuilder.AddRow(table, Strings.Phone, _phone);
        FormBuilder.AddRow(table, Strings.Specialization, _specialization);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        if (existing is not null)
        {
            _name.Text = existing.FullName;
            _phone.Text = existing.Phone;
            _specialization.Text = existing.Specialization;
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

        var input = new TechnicianInput(_name.Text, _phone.Text, _specialization.Text);
        SetBusy(true);
        var outcome = await Dialogs.RunAsync(this, () => _existing is null
            ? _service.CreateAsync(input, _cts.Token)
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
        foreach (var box in new[] { _name, _phone, _specialization })
        {
            box.Enabled = !busy;
        }

        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
