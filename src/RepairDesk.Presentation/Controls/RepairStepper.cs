using System.Drawing.Drawing2D;
using System.Globalization;
using RepairDesk.Presentation.Infrastructure;
using static RepairDesk.Presentation.Design.Theme.Colors;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairStepper : Control
{
    private static readonly Color DoneOutline = Color.FromArgb(0x67, 0x9B, 0x7D);
    private RepairStepState[] _states = [];

    public RepairStepper()
    {
        Dock = DockStyle.Top;
        Height = 110;
        TabStop = false;
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = Strings.TrackRepairStatus;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public void Display(RepairStepState[] states)
    {
        _states = states;
        AccessibleDescription = string.Join("، ", states.Select((state, i) =>
            $"{Strings.RepairSteps[i]}: {Strings.RepairStepStatus(state)}"));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_states.Length == 0 || Width < _states.Length) return;

        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var diameter = Math.Min(Theme.Scale(this, 40), Width / _states.Length);
        var top = Theme.Scale(this, 21);
        var centerY = top + diameter / 2;
        int Edge(int i) => Width - i * Width / _states.Length;
        int Center(int i) => (Edge(i) + Edge(i + 1)) / 2;

        using var doneLine = new Pen(DoneOutline, Theme.Scale(this, 3));
        using var mutedLine = new Pen(Border, Theme.Scale(this, 3));
        for (var i = 0; i < _states.Length - 1; i++)
            graphics.DrawLine(_states[i] == RepairStepState.Done ? doneLine : mutedLine,
                Center(i), centerY, Center(i + 1), centerY);

        var labelTop = top + diameter + Theme.Scale(this, 10);
        for (var i = 0; i < _states.Length; i++)
        {
            var (fill, border, ink, labelInk, marker) = _states[i] switch
            {
                RepairStepState.Done => (SuccessTint, DoneOutline, Success, Success, "✓"),
                RepairStepState.Current => (Primary, Primary, Surface, Primary, Number(i)),
                RepairStepState.Cancelled => (ErrorTint, Error, Error, Error, "×"),
                _ => (NeutralTint, Border, Neutral, Neutral, Number(i)),
            };
            var circle = new Rectangle(Center(i) - diameter / 2, top, diameter, diameter);
            if (_states[i] == RepairStepState.Current)
            {
                var halo = Theme.Scale(this, 4);
                using var tint = new SolidBrush(Selected);
                graphics.FillEllipse(tint, Rectangle.Inflate(circle, halo, halo));
            }
            using var brush = new SolidBrush(fill);
            using var outline = new Pen(border, Theme.Scale(this, 2));
            graphics.FillEllipse(brush, circle);
            graphics.DrawEllipse(outline, circle);
            TextRenderer.DrawText(graphics, marker, Theme.Type.Emphasis, circle, ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var label = new Rectangle(Edge(i + 1), labelTop, Edge(i) - Edge(i + 1), Height - labelTop);
            TextRenderer.DrawText(graphics, Strings.RepairSteps[i], Theme.Type.CaptionEmphasis, label, labelInk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
        using var sectionLine = new Pen(Divider);
        graphics.DrawLine(sectionLine, 0, Height - 1, Width, Height - 1);
    }

    private static string Number(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
}
