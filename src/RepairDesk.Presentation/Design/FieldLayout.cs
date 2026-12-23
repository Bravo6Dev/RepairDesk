namespace RepairDesk.Presentation.Design;

internal abstract class FieldLayout : TableLayoutPanel
{
    private readonly Label _label;
    private readonly TableLayoutPanel _header = new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
        Margin = new Padding(0, 0, 0, Theme.Sizes.LabelGap), ColumnCount = 1,
    };
    private readonly Label _error = new()
    {
        AutoSize = true, ForeColor = Theme.Colors.Error, Font = Theme.Type.Caption,
        Margin = new Padding(0, Theme.Space.Xs, 0, 0), Visible = false,
    };

    protected Panel Frame { get; } = new()
    {
        Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Theme.Colors.Surface,
        Padding = new Padding(Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Xs),
    };

    protected FieldLayout(string label, bool required = false, bool multiline = false)
    {
        Dock = DockStyle.Fill;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        RightToLeft = RightToLeft.Yes;
        Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap);
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowCount = 3;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.Sizes.ControlHeight * (multiline ? 2 : 1)));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _label = new Label
        {
            AutoSize = true, Text = required ? label + " *" : label, Font = Theme.Type.Emphasis,
            Margin = Padding.Empty, UseMnemonic = false,
        };
        _header.Controls.Add(_label);
        Controls.Add(_header, 0, 0);
        Controls.Add(Frame, 0, 1);
        Controls.Add(_error, 0, 2);
        Frame.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, Frame.ClientRectangle,
            _error.Text.Length > 0 ? Theme.Colors.Error : HasFieldFocus ? Theme.Colors.Focus : Theme.Colors.Border,
            ButtonBorderStyle.Solid);
        Frame.Enter += (_, _) => Frame.Invalidate();
        Frame.Leave += (_, _) => Frame.Invalidate();
    }

    protected virtual bool HasFieldFocus => Frame.ContainsFocus;

    protected void UseOptionalLabel(CheckBox toggle, bool optional)
    {
        if (toggle.Parent == null) _header.Controls.Add(toggle);
        _label.Visible = !optional;
        toggle.Visible = optional;
    }

    public void SetError(string? message)
    {
        _error.Text = message ?? "";
        _error.Visible = message != null;
        Frame.Invalidate();
    }
}
