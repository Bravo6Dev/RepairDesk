namespace RepairDesk.Presentation.Design;

internal sealed class ConfirmDialog : AppDialog
{
    private readonly Func<Task> _execute;

    private readonly TextField? _field;

    public ConfirmDialog(string title, string message, string verb, Func<Task> execute, bool danger = false,
        TextField? field = null)
        : base(title, verb, Theme.Sizes.DialogSmall, confirm: true, danger: danger)
    {
        _execute = execute;
        AddContent(new Label
        {
            Text = message, UseMnemonic = false, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty,
        });
        _field = field;
        if (field != null)
        {
            field.Margin = new Padding(0, Theme.Space.Lg, 0, 0);
            AddContent(field);
        }
    }

    protected override bool ValidateInput() => _field?.ValidateRequired() ?? true;

    protected override Task ExecuteAsync() => _execute();
}
