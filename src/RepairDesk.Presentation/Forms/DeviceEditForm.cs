using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class DeviceEditForm : AppDialog
{
    private readonly DeviceService _service;
    private readonly int _customerId;
    private readonly DeviceSummary? _existing;
    private readonly ComboBox _type = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, Font = Theme.Type.Input,
        AccessibleName = Strings.DeviceTypeLabel, Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap),
    };
    private readonly TextField _brand;
    private readonly TextField _model;
    private readonly TextField _serial;
    private readonly TextField _notes;

    public int? SavedId { get; private set; }

    public DeviceEditForm(DeviceService service, int customerId, DeviceSummary? existing = null)
        : base(existing == null ? Strings.DeviceNew : Strings.DeviceEdit, Strings.Save, Theme.Sizes.DialogSmall)
    {
        _service = service;
        _customerId = customerId;
        _existing = existing;

        AddContent(new Label
        {
            Text = Strings.DeviceTypeLabel + " *", AutoSize = true, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Sizes.LabelGap),
        });
        _type.Format += (_, e) => e.Value = Strings.DeviceTypeName((DeviceType)e.ListItem!);
        _type.FormattingEnabled = true;
        _type.Items.AddRange(Enum.GetValues<DeviceType>().Cast<object>().ToArray());
        _type.SelectedItem = existing?.Type ?? DeviceType.Desktop;
        AddContent(_type);
        AddContent(_brand = new TextField(Strings.Brand, existing?.Brand, Device.MaxBrandLength));
        AddContent(_model = new TextField(Strings.Model, existing?.Model, Device.MaxModelLength));
        AddContent(_serial = new TextField(Strings.SerialNumber, existing?.SerialNumber,
            Device.MaxSerialNumberLength, required: false));
        AddContent(_notes = new TextField(Strings.Notes, existing?.Notes,
            Device.MaxNotesLength, required: false, multiline: true));
    }

    protected override bool ValidateInput() => _brand.ValidateRequired() & _model.ValidateRequired();

    protected override async Task ExecuteAsync()
    {
        var input = new DeviceInput((DeviceType)_type.SelectedItem!, _brand.Value, _model.Value, _serial.Value, _notes.Value);
        if (_existing == null)
            SavedId = await _service.AddAsync(_customerId, input);
        else
        {
            await _service.UpdateAsync(_existing.Id, input, _existing.Version);
            SavedId = _existing.Id;
        }
    }
}
