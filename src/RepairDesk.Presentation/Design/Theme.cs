namespace RepairDesk.Presentation.Design;

internal static class Theme
{
    public static void Initialize()
    {
        // AntdUI 2.4.24 inherits the WinForms default font.
        Application.SetDefaultFont(Type.Body);
        AntdUI.Style.SetPrimary(Colors.Primary);
        AntdUI.Style.Set(AntdUI.Colour.PrimaryHover, Colors.PrimaryHover);
        AntdUI.Style.Set(AntdUI.Colour.PrimaryActive, Colors.PrimaryHover);
        AntdUI.Style.Set(AntdUI.Colour.DefaultBg, Colors.Surface);
        AntdUI.Style.Set(AntdUI.Colour.DefaultColor, Colors.Primary);
        AntdUI.Style.Set(AntdUI.Colour.DefaultBorder, Colors.Border);
        AntdUI.Style.Set(AntdUI.Colour.Error, Colors.ErrorTint);
        AntdUI.Style.Set(AntdUI.Colour.ErrorColor, Colors.Error);
        AntdUI.Style.Set(AntdUI.Colour.ErrorHover, Colors.ErrorHover);
        AntdUI.Style.Set(AntdUI.Colour.ErrorActive, Colors.ErrorHover);
    }

    public static class Type
    {
        private static readonly (FontFamily Regular, FontFamily Bold, FontFamily ExtraBold)? Faces = AppFonts.Load();

        public static readonly Font PageTitle = ExtraBold(16);
        public static readonly Font SectionTitle = Bold(12);
        public static readonly Font Body = Regular(10);
        public static readonly Font Input = Body;
        public static readonly Font TableCell = Body;
        public static readonly Font Emphasis = Bold(10);
        public static readonly Font Button = Emphasis;
        public static readonly Font TableHeader = Emphasis;
        public static readonly Font Caption = Regular(9);
        public static readonly Font CaptionEmphasis = Bold(9);
        public static readonly Font Kpi = ExtraBold(22);
        public static readonly Font BrandMark = ExtraBold(18);

        private static Font Regular(float size) => Faces is { } f ? new(f.Regular, size) : new("Segoe UI", size);
        private static Font Bold(float size) => Faces is { } f ? new(f.Bold, size) : new("Segoe UI", size, FontStyle.Bold);
        private static Font ExtraBold(float size) => Faces is { } f ? new(f.ExtraBold, size) : Bold(size);
    }

    public static class Colors
    {
        public static readonly Color Primary = Hex(0x765341);
        public static readonly Color PrimaryHover = Hex(0x704F3E);
        public static readonly Color Selected = Hex(0xF3E9E1);
        public static readonly Color AppBackground = Hex(0xF7F5F2);
        public static readonly Color Surface = Color.White;
        public static readonly Color Sidebar = Hex(0x30231E);
        public static readonly Color SidebarHover = Hex(0x49372F);
        public static readonly Color SidebarText = Hex(0xE7DBD3);
        public static readonly Color SidebarCaption = Hex(0xB29A8B);
        public static readonly Color SidebarDivider = Hex(0x55443A);
        public static readonly Color SidebarLogo = Hex(0xBD8E6D);
        public static readonly Color Avatar = Hex(0xEEDED0);
        public static readonly Color TextPrimary = Hex(0x352B26);
        public static readonly Color TextSecondary = Hex(0x8B7C72);
        public static readonly Color Border = Hex(0xE7DFD9);
        public static readonly Color Divider = Hex(0xEFE9E5);
        public static readonly Color Focus = Hex(0xAC8368);
        public static readonly Color TableHeader = Hex(0xFAF8F6);
        public static readonly Color TableHeaderText = Hex(0x86776D);
        public static readonly Color Success = Hex(0x28734F);
        public static readonly Color SuccessTint = Hex(0xE5F3E9);
        public static readonly Color Warning = Hex(0x946111);
        public static readonly Color WarningTint = Hex(0xFFF1D9);
        public static readonly Color Error = Hex(0xB1473B);
        public static readonly Color ErrorTint = Hex(0xFCE8E5);
        public static readonly Color ErrorHover = Hex(0xEFDEDA);
        public static readonly Color Info = Hex(0x3B6E8F);
        public static readonly Color InfoTint = Hex(0xE5EFF5);
        public static readonly Color Brown = Hex(0x79533E);
        public static readonly Color BrownTint = Hex(0xF2E7DF);
        public static readonly Color Neutral = Hex(0x736B65);
        public static readonly Color NeutralTint = Hex(0xEFEDEA);

        private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
    }

    public static class Space
    {
        public const int Xs = 4, Sm = 8, Md = 12, Lg = 16, Xl = 24, Xxl = 32, Xxxl = 48;
    }

    public static class Sizes
    {
        public const int PagePadding = Space.Xl, NarrowPagePadding = Space.Lg, NarrowWidth = 800;
        public const int CardPadding = 18, SectionGap = Space.Xl, FieldGap = Space.Lg, LabelGap = Space.Xs;
        public const int ControlHeight = 46, CompactButtonHeight = 32, FilterButtonHeight = 38;
        public const int GridRow = 59, GridHeader = 49, GridInset = 17;
        public const int BadgeHeight = 28, BadgeInset = 10, BadgeGap = 6, BadgeDot = 6;
        public const int Sidebar = 204, Rail = 64, NavItem = 44, ShellHeader = 64, PageHeader = 56;
        public const int BadgeWidth = 132, MenuWidth = 164, ListBoxHeight = 160;
        public const int ButtonCompact = 116, ButtonWide = 140, ButtonAction = 144, ButtonLong = 160;
        public const int ButtonShort = 76, ButtonFilterSmall = 112, ButtonFilterMedium = 128, ButtonFilterLarge = 156, TabWidth = 164, ChipWidth = 184;
        public const int KpiCardHeight = 149, ChartHeight = 320, ChartLabelWidth = 132;
        public const int DialogSmall = 440, DialogMedium = 600;
        public const int Border = 1, CardRadius = 12, ButtonRadius = 8, BadgeRadius = 6, LoadingDelay = 300;
    }

    public static Size ScaleCornerDiameter(Control control, int radius) =>
        control.LogicalToDeviceUnits(new Size(2 * radius, 2 * radius));

    public static int Scale(Control control, int logicalPixels) => control.LogicalToDeviceUnits(logicalPixels);
}
