using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Collects the new approved amount (and an optional note) when the actual cost exceeds the latest approval.</summary>
internal sealed class ReapprovalForm : AppForm
{
    private readonly NumericUpDown _amount = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly TextBox _note = FormBuilder.TextInput(RepairApproval.MaxNoteLength);
    private readonly AntdUI.Button _ok = FormBuilder.ActionButton(Strings.Ok, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);

    public ReapprovalForm(decimal suggestedAmount)
    {
        Text = Strings.ReapprovalTitle;
        ClientSize = new Size(460, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _amount.Value = Math.Min(suggestedAmount, _amount.Maximum);
        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.ApprovedAmount, _amount);
        FormBuilder.AddRow(table, Strings.ApprovalNote, _note);
        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_ok);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        CancelButton = _cancel;
        _ok.Click += (_, _) => DialogResult = DialogResult.OK;
        _cancel.Click += (_, _) => Close();
    }

    public decimal Amount => _amount.Value;

    public string Note => _note.Text.Trim();
}
