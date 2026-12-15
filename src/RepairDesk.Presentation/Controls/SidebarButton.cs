namespace RepairDesk.Presentation.Controls;

/// <summary>Native focus, keyboard and accessibility semantics with a custom RTL face.</summary>
internal sealed class SidebarButton : Button
{
    private Bitmap? _icon;
    private bool _selected;

    public SidebarButton(string text, string icon)
    {
        Text = text;
        IconName = icon;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        ForeColor = Theme.Colors.Surface;
        Dock = DockStyle.Top;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public string IconName { get; }

    public void SetSelected(bool selected)
    {
        _selected = selected;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var compact = Width <= Theme.Scale(this, Theme.Sizes.Rail);
        var hovered = ClientRectangle.Contains(PointToClient(MousePosition));
        e.Graphics.Clear(_selected ? Theme.Colors.SidebarSelected :
            hovered ? Theme.Colors.Brown800 : Theme.Colors.Sidebar);
        var size = Theme.Scale(this, 20);
        var gap = Theme.Scale(this, Theme.Space.Md);
        var x = compact ? (Width - size) / 2 : Width - Theme.Scale(this, Theme.Space.Lg) - size;
        if (_icon?.Width != size)
        {
            _icon?.Dispose();
            _icon = AntdUI.SvgExtend.SvgToBmp(IconName, size, size, ForeColor);
        }

        if (_icon != null)
        {
            e.Graphics.DrawImageUnscaled(_icon, x, (Height - size) / 2);
        }

        if (!compact)
        {
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(gap, 0, x - 2 * gap, Height),
                ForeColor, TextFormatFlags.RightToLeft | TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (_selected)
        {
            using var accent = new SolidBrush(Theme.Colors.SidebarAccent);
            var width = Theme.Scale(this, Theme.Space.Xs);
            e.Graphics.FillRectangle(accent, Width - width, 0, width, Height);
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -2, -2), ForeColor, BackColor);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _icon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
