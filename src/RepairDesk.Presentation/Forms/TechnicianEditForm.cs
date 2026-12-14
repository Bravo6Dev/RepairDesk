using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class TechnicianEditForm : AppDialog
{
    private readonly TechnicianService _service;
    private readonly TechnicianListItem? _existing;
    private readonly TextField _name;
    private readonly TextField _phone;
    private readonly TextField _specialization;

    public TechnicianEditForm(TechnicianService service, TechnicianListItem? existing)
        : base(existing == null ? Strings.TechnicianNew : Strings.TechnicianEdit, Strings.Save)
    {
        _service = service;
        _existing = existing;
        AddContent(_name = new TextField(Strings.FullName, existing?.FullName, 150));
        AddContent(_phone = new TextField(Strings.Phone, existing?.Phone, 30));
        AddContent(_specialization = new TextField(Strings.Specialization, existing?.Specialization, 150));
    }

    protected override bool ValidateInput() =>
        _name.ValidateRequired() & _phone.ValidateRequired() & _specialization.ValidateRequired();

    protected override Task ExecuteAsync()
    {
        var input = new TechnicianInput(_name.Value, _phone.Value, _specialization.Value);
        return _existing == null
            ? _service.CreateAsync(input)
            : _service.UpdateAsync(_existing.Id, input, _existing.Version);
    }
}
