namespace RepairDesk.Presentation.Design;

internal sealed class FieldPopup : Form
{
    public FieldPopup(Control content)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Theme.Colors.Border;
        Padding = new Padding(Theme.Sizes.Border);
        AutoScaleMode = AutoScaleMode.None;
        content.Dock = DockStyle.Fill;
        Controls.Add(content);
    }

    public void ShowAt(Control field, int width, int height)
    {
        if (field.FindForm() is not { } owner) return;
        var anchor = field.RectangleToScreen(field.ClientRectangle);
        var area = Screen.FromRectangle(anchor).WorkingArea;
        width = Math.Min(width, area.Width);
        height = Math.Min(height, area.Height);
        var y = anchor.Bottom + height <= area.Bottom ? anchor.Bottom : Math.Max(area.Top, anchor.Top - height);
        Bounds = new Rectangle(Math.Clamp(anchor.Right - width, area.Left, area.Right - width), y, width, height);
        if (!Visible) Show(owner);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int noActivate = 0x08000000;
            var parameters = base.CreateParams;
            parameters.ExStyle |= noActivate;
            return parameters;
        }
    }
}
