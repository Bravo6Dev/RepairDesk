using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class DeviceEditForm : AppDialog
{
    private readonly DeviceService _service;
    private readonly int _customerId;
    private readonly DeviceSummary? _existing;
    private readonly SelectField<DeviceType> _type = new(Strings.DeviceTypeLabel, Strings.DeviceTypeName, required: true);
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

        _type.SetItems(Enum.GetValues<DeviceType>());
        _type.SelectItem(existing?.Type ?? DeviceType.Desktop);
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
        var input = new DeviceInput(_type.SelectedItem, _brand.Value, _model.Value, _serial.Value, _notes.Value);
        if (_existing == null)
            SavedId = await _service.AddAsync(_customerId, input);
        else
        {
            await _service.UpdateAsync(_existing.Id, input, _existing.Version);
            SavedId = _existing.Id;
        }
    }
}
