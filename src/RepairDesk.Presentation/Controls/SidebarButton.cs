using System.Drawing.Drawing2D;

namespace RepairDesk.Presentation.Controls;

/// <summary>Native focus, keyboard and accessibility semantics with a custom RTL face.</summary>
internal sealed class SidebarButton : Button
{
    private Bitmap? _icon;
    private readonly string _iconPath;
    private Color _iconColor;
    private bool _selected;

    public SidebarButton(string text, string iconPath)
    {
        Text = text;
        _iconPath = iconPath;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        ForeColor = Theme.Colors.SidebarText;
        Dock = DockStyle.Top;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void SetSelected(bool selected)
    {
        _selected = selected;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var compact = Width <= Theme.Scale(this, Theme.Sizes.Rail);
        var hovered = ClientRectangle.Contains(PointToClient(MousePosition));
        var ink = _selected ? Theme.Colors.Surface : ForeColor;
        e.Graphics.Clear(Theme.Colors.Sidebar);
        var face = Rectangle.Inflate(ClientRectangle, -Theme.Scale(this, Dock == DockStyle.None ? 2 : 14), -Theme.Scale(this, 2));
        if ((_selected || hovered) && face.Width > 0 && face.Height > 0)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(_selected ? Theme.Colors.Primary : Theme.Colors.SidebarHover);
            e.Graphics.FillRoundedRectangle(fill, face, Theme.ScaleCornerDiameter(this, Theme.Sizes.ButtonRadius));
        }
        var size = Theme.Scale(this, 20);
        var gap = Theme.Scale(this, Theme.Space.Md);
        var x = compact ? (Width - size) / 2 : Width - Theme.Scale(this, 26) - size;
        if (_icon?.Width != size || _iconColor != ink)
        {
            _icon?.Dispose();
            _icon = OutlineIcons.Render(_iconPath, size, ink);
            _iconColor = ink;
        }

        if (_icon != null)
        {
            e.Graphics.DrawImageUnscaled(_icon, x, (Height - size) / 2);
        }

        if (!compact)
        {
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(gap, 0, x - 2 * gap, Height),
                ink, TextFormatFlags.RightToLeft | TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(face, -2, -2), ink, Theme.Colors.Sidebar);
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
