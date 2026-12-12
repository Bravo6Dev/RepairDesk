namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Tiny shared look: typography, colors and spacing.</summary>
internal static class Ui
{
    public const string FontFamily = "Segoe UI";
    public const int Gap = 12;

    public static readonly Color Surface = Color.FromArgb(245, 247, 250);
    public static readonly Color Card = Color.White;
    public static readonly Color Primary = Color.FromArgb(22, 119, 255);
    public static readonly Color Danger = Color.FromArgb(207, 19, 34);
    public static readonly Color Muted = Color.FromArgb(110, 118, 130);
    public static readonly Color NavBack = Color.FromArgb(31, 41, 55);
    public static readonly Color NavSelected = Color.FromArgb(55, 65, 81);

    public static Font Body { get; } = new(FontFamily, 10f);
    public static Font Heading { get; } = new(FontFamily, 16f, FontStyle.Bold);
    public static Font Small { get; } = new(FontFamily, 9f);
}
