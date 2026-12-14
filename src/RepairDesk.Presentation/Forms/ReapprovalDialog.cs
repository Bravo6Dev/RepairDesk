using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Records a new Approval for exactly the Invoice total after the entered Discount, shown read-only, plus an optional note.</summary>
internal sealed class ReapprovalDialog : AppDialog
{
    private readonly RepairService _repairs;
    private readonly int _repairId;
    private readonly decimal _total;
    private readonly int _staff;
    private readonly uint _version;
    private readonly TextField _note = new(Strings.ApprovalNote, null, RepairApproval.MaxNoteLength, required: false);

    public ReapprovalDialog(RepairService repairs, int repairId, decimal total, int staff, uint version)
        : base(Strings.ReapprovalTitle, Strings.RecordReapproval, Theme.Sizes.DialogSmall)
    {
        _repairs = repairs;
        _repairId = repairId;
        _total = total;
        _staff = staff;
        _version = version;
        AddContent(new Label
        {
            Text = $"{Strings.ReapprovalTotalLabel}\n{Format.Total(total)}", UseMnemonic = false, AutoSize = true,
            Dock = DockStyle.Fill, Font = Theme.Type.SectionTitle, Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        AddContent(_note);
    }

    protected override Task ExecuteAsync() => _repairs.ReapproveAsync(_repairId, _total, _note.Value, _staff, _version);
}
