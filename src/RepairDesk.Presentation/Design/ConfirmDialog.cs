namespace RepairDesk.Presentation.Design;

internal sealed class ConfirmDialog : AppDialog
{
    private readonly Func<Task> _execute;

    public ConfirmDialog(string title, string message, string verb, Func<Task> execute, bool danger = false)
        : base(title, verb, Theme.Sizes.DialogSmall, confirm: true, danger: danger)
    {
        _execute = execute;
        AddContent(new Label
        {
            Text = message, UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty,
        });
    }

    protected override Task ExecuteAsync() => _execute();
}
