using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class AssignTechnicianDialog : AppDialog
{
    private readonly SelectField<TechnicianListItem> _choices = new(Strings.Technician, item => item.FullName);
    private readonly RepairService _repairs;
    private readonly RepairDetail _repair;

    public AssignTechnicianDialog(RepairService repairs, RepairDetail repair, IReadOnlyList<TechnicianListItem> choices)
        : base(Strings.AssignTechnician, Strings.Change, Theme.Sizes.DialogSmall)
    {
        _repairs = repairs;
        _repair = repair;
        _choices.SetItems(choices);
        _choices.SelectItem(choices.FirstOrDefault(t => t.Id == repair.TechnicianId) ?? choices[0]);
        AddContent(_choices);
    }

    protected override Task ExecuteAsync() =>
        _repairs.AssignTechnicianAsync(_repair.Id, _choices.SelectedItem!.Id, _repair.Version);
}
