using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class AssignTechnicianDialog : AppDialog
{
    private readonly ComboBox _choices = new()
    {
        Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Type.Input,
        AccessibleName = Strings.Technician, DisplayMember = nameof(TechnicianListItem.FullName),
    };
    private readonly RepairService _repairs;
    private readonly RepairDetail _repair;

    public AssignTechnicianDialog(RepairService repairs, RepairDetail repair, IReadOnlyList<TechnicianListItem> choices)
        : base(Strings.AssignTechnician, Strings.Change, Theme.Sizes.DialogSmall)
    {
        _repairs = repairs;
        _repair = repair;
        _choices.Items.AddRange(choices.ToArray());
        _choices.SelectedItem = choices.FirstOrDefault(t => t.Id == repair.TechnicianId) ?? choices[0];
        AddContent(new Label { Text = Strings.Technician, Font = Theme.Type.Emphasis, AutoSize = true });
        AddContent(_choices);
    }

    protected override Task ExecuteAsync() =>
        _repairs.AssignTechnicianAsync(_repair.Id, ((TechnicianListItem)_choices.SelectedItem!).Id, _repair.Version);
}
