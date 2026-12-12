using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Add or edit a customer. Closes with OK on success, Retry when the data went stale (caller reloads).</summary>
internal sealed class CustomerEditForm : AppForm
{
    private readonly CustomerService _service;
    private readonly CustomerDetail? _existing;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _name = FormBuilder.TextInput(Customer.MaxFullNameLength);
    private readonly TextBox _phone = FormBuilder.TextInput(Customer.MaxPhoneLength);
    private readonly TextBox _email = FormBuilder.TextInput(Customer.MaxEmailLength);
    private readonly TextBox _address = FormBuilder.TextInput(Customer.MaxAddressLength);
    private readonly TextBox _notes = FormBuilder.TextInput(Customer.MaxNotesLength, multiline: true);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;

    public CustomerEditForm(CustomerService service, CustomerDetail? existing = null)
    {
        _service = service;
        _existing = existing;

        Text = existing is null ? Strings.CustomerNew : Strings.CustomerEdit;
        ClientSize = new Size(480, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.FullName, _name);
        FormBuilder.AddRow(table, Strings.Phone, _phone);
        FormBuilder.AddRow(table, Strings.Email, _email);
        FormBuilder.AddRow(table, Strings.Address, _address);
        FormBuilder.AddRow(table, Strings.Notes, _notes);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        if (existing is not null)
        {
            _name.Text = existing.FullName;
            _phone.Text = existing.Phone;
            _email.Text = existing.Email;
            _address.Text = existing.Address;
            _notes.Text = existing.Notes;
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

        var input = new CustomerInput(_name.Text, _phone.Text, _email.Text, _address.Text, _notes.Text);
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
        foreach (var box in new[] { _name, _phone, _email, _address, _notes })
        {
            box.Enabled = !busy;
        }

        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }
}
