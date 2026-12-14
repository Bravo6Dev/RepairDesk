using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Add or edit a customer. Closes with OK on success, Retry when the data went stale (caller reloads).</summary>
internal sealed class CustomerEditForm : AppDialog
{
    public static ConfirmDialog ConfirmDelete(CustomerService service, int id, string name, uint version) =>
        new(Strings.CustomerDelete, string.Format(Strings.CustomerDeleteConfirm, name), Strings.Delete,
            () => service.DeleteAsync(id, version), danger: true);

    private readonly CustomerService _service;
    private readonly CustomerDetail? _existing;
    private readonly TextField _name;
    private readonly TextField _phone;
    private readonly TextField _email;
    private readonly TextField _address;
    private readonly TextField _notes;

    public int? CreatedId { get; private set; }

    public CustomerEditForm(CustomerService service, CustomerDetail? existing = null)
        : base(existing == null ? Strings.CustomerNew : Strings.CustomerEdit, Strings.Save)
    {
        _service = service;
        _existing = existing;
        _name = new(Strings.FullName, existing?.FullName, Customer.MaxFullNameLength);
        _phone = new(Strings.Phone, existing?.Phone, Customer.MaxPhoneLength);
        _email = new(Strings.Email, existing?.Email, Customer.MaxEmailLength, required: false);
        _address = new(Strings.Address, existing?.Address, Customer.MaxAddressLength, required: false);
        _notes = new(Strings.Notes, existing?.Notes, Customer.MaxNotesLength, required: false, multiline: true);

        var fields = new TableLayoutPanel
        {
            AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 3,
            ColumnStyles =
            {
                new ColumnStyle(SizeType.Percent, 50),
                new ColumnStyle(SizeType.Absolute, Theme.Sizes.FieldGap),
                new ColumnStyle(SizeType.Percent, 50),
            },
        };
        fields.Controls.Add(_name, 0, 0);
        fields.Controls.Add(_phone, 2, 0);
        fields.Controls.Add(_email, 0, 1);
        fields.Controls.Add(_address, 2, 1);
        AddContent(fields);
        AddContent(_notes);
    }

    protected override bool ValidateInput()
    {
        var valid = _name.ValidateRequired() & _phone.ValidateRequired();
        var email = _email.Value.Trim();
        if (email.Length == 0 || (System.Net.Mail.MailAddress.TryCreate(email, out var parsed) && parsed.Address == email))
            return valid;

        _email.SetError(Strings.InvalidEmail);
        return false;
    }

    protected override async Task ExecuteAsync()
    {
        var input = new CustomerInput(_name.Value, _phone.Value, _email.Value, _address.Value, _notes.Value);
        if (_existing == null)
            CreatedId = await _service.CreateAsync(input);
        else
            await _service.UpdateAsync(_existing.Id, input, _existing.Version);
    }
}
