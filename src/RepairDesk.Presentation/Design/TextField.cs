using System.Globalization;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Design;

internal sealed class TextField : TableLayoutPanel
{
    private readonly TextBox _input = new()
    {
        BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, Font = Theme.Type.Input,
        RightToLeft = RightToLeft.Yes, AutoSize = false,
    };
    private readonly Label _error = new()
    {
        AutoSize = true, ForeColor = Theme.Colors.Error, Font = Theme.Type.Caption,
        Margin = new Padding(0, Theme.Space.Xs, 0, 0), Visible = false,
    };
    private readonly Panel _frame = new()
    {
        Dock = DockStyle.Fill, Margin = Padding.Empty,
        Padding = new Padding(Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Xs),
    };
    private readonly bool _required;

    public TextField(string label, string? value, int maxLength, bool required = true, bool multiline = false)
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap);
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowCount = 3;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.Sizes.ControlHeight * (multiline ? 2 : 1)));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _required = required;
        _input.AccessibleName = label;
        _input.Multiline = multiline;
        if (multiline) _input.ScrollBars = ScrollBars.Vertical;
        _input.MaxLength = maxLength;
        _input.Text = value;
        _frame.Controls.Add(_input);
        _frame.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, _frame.ClientRectangle,
            _error.Visible ? Theme.Colors.Error : _input.Focused ? Theme.Colors.Focus : Theme.Colors.Border,
            ButtonBorderStyle.Solid);
        _input.GotFocus += (_, _) => _frame.Invalidate();
        _input.LostFocus += (_, _) => _frame.Invalidate();
        _input.TextChanged += (_, _) => SetError(null);
        Controls.Add(new Label
        {
            AutoSize = true, Text = required ? label + " *" : label, Font = Theme.Type.Emphasis,
            Margin = new Padding(0, 0, 0, Theme.Sizes.LabelGap),
        }, 0, 0);
        Controls.Add(_frame, 0, 1);
        Controls.Add(_error, 0, 2);
    }

    public TextBox Input => _input;

    public string Value => _input.Text;

    public static TextField Number(string label, string? value)
    {
        // Keep a leading sign on the left. Validate the full input instead of truncating pasted numbers.
        var field = new TextField(label, value, int.MaxValue);
        field._input.RightToLeft = RightToLeft.No;
        field._input.TextAlign = HorizontalAlignment.Right;
        return field;
    }

    public bool ValidateMoney(out decimal amount)
    {
        var valid = decimal.TryParse(Value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
            && amount < 1_000_000_000m && decimal.Round(amount, 3) == amount;
        SetError(valid ? null : Strings.InvalidPrice);
        return valid;
    }

    public void SetError(string? message)
    {
        _error.Text = message;
        _error.Visible = message != null;
        _frame.Invalidate();
    }

    public bool ValidateRequired(bool allowWhitespace = false)
    {
        var missing = _required && (allowWhitespace ? Value.Length == 0 : string.IsNullOrWhiteSpace(Value));
        SetError(missing ? "هذا الحقل مطلوب." : null);
        return !missing;
    }
}
