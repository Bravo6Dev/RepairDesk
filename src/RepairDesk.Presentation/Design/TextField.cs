using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Design;

internal sealed class TextField : FieldLayout
{
    private readonly TextBox _input = new()
    {
        BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, Font = Theme.Type.Input,
        RightToLeft = RightToLeft.Yes, AutoSize = false,
    };
    private readonly bool _required;

    public TextField(string label, string? value, int maxLength, bool required = true, bool multiline = false)
        : base(label, required, multiline)
    {
        _required = required;
        _input.AccessibleName = label;
        _input.Multiline = multiline;
        if (multiline) _input.ScrollBars = ScrollBars.Vertical;
        _input.MaxLength = maxLength;
        _input.Text = value;
        Frame.Controls.Add(_input);
        _input.ReadOnlyChanged += (_, _) => UpdateBackground();
        _input.EnabledChanged += (_, _) => UpdateBackground();
        UpdateBackground();
        _input.TextChanged += (_, _) => SetError(null);
    }

    private void UpdateBackground() =>
        _input.BackColor = Frame.BackColor = _input.ReadOnly || !_input.Enabled
            ? Theme.Colors.NeutralTint : Theme.Colors.Surface;

    public TextBox Input => _input;

    public string Value => _input.Text;

    public static TextField Number(string label, string? value)
    {
        var field = new TextField(label, value, int.MaxValue);
        field._input.RightToLeft = RightToLeft.No;
        field._input.TextAlign = HorizontalAlignment.Right;
        return field;
    }

    public bool ValidateMoney(out decimal amount)
    {
        var valid = Format.TryParseMoney(Value, out amount);
        SetError(valid ? null : Strings.InvalidPrice);
        return valid;
    }

    public bool ValidateRequired(bool allowWhitespace = false)
    {
        var missing = _required && (allowWhitespace ? Value.Length == 0 : string.IsNullOrWhiteSpace(Value));
        SetError(missing ? Strings.FieldRequired : null);
        return !missing;
    }
}
