namespace RepairDesk.Presentation.Design;

internal sealed class FieldEntry : TextBox
{
    internal Func<Keys, bool>? Command;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        Command?.Invoke(keyData) == true || base.ProcessCmdKey(ref msg, keyData);
}
