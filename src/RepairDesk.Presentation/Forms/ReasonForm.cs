using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Asks for a mandatory free-text reason (revision or cancellation). The service validates it; this only collects it.</summary>
internal sealed class ReasonForm : AppForm
{
    private readonly TextBox _reason = FormBuilder.TextInput(RepairOrder.MaxReasonLength, multiline: true);
    private readonly AntdUI.Button _ok = FormBuilder.ActionButton(Strings.Ok, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);

    public ReasonForm(string title)
    {
        Text = title;
        ClientSize = new Size(460, 220);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.ReasonRequired, _reason);
        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_ok);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        CancelButton = _cancel;
        _ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_reason.Text))
            {
                Dialogs.Error(this, Strings.FieldsRequired);
                return;
            }

            DialogResult = DialogResult.OK;
        };
        _cancel.Click += (_, _) => Close();
    }

    public string Reason => _reason.Text.Trim();
}
