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
        public static readonly Font Kpi = ExtraBold(22);
        public static readonly Font BrandMark = ExtraBold(18);

        private static Font Regular(float size) => Faces is { } f ? new(f.Regular, size) : new("Segoe UI", size);
        private static Font Bold(float size) => Faces is { } f ? new(f.Bold, size) : new("Segoe UI", size, FontStyle.Bold);
        private static Font ExtraBold(float size) => Faces is { } f ? new(f.ExtraBold, size) : Bold(size);
    }

    public static class Colors
    {
        // Intermediate shades (800, 600, 400, 300) interpolate the specified palette anchors.
        public static readonly Color Brown900 = Hex(0x3D251E);
        public static readonly Color Brown800 = Hex(0x4C3228);
        public static readonly Color Brown700 = Hex(0x5B3E31);
        public static readonly Color Brown600 = Hex(0x694939);
        public static readonly Color Brown500 = Hex(0x765341);
        public static readonly Color Brown400 = Hex(0x8D6F60);
        public static readonly Color Brown300 = Hex(0xA58C80);
        public static readonly Color Brown200 = Hex(0xBCA89F);
        public static readonly Color Brown100 = Hex(0xD8CBC4);

        public static readonly Color Sidebar = Brown900;
        public static readonly Color SidebarSelected = Brown700;
        public static readonly Color SidebarAccent = Brown200;
        public static readonly Color Primary = Brown500;
        public static readonly Color PrimaryHover = Brown700;
        public static readonly Color Selected = Brown100;
        public static readonly Color AppBackground = Hex(0xF7F4F2);
        public static readonly Color Surface = Color.White;
        public static readonly Color TextPrimary = Hex(0x29201C);
        public static readonly Color TextSecondary = Hex(0x6B625E);
        public static readonly Color TextDisabled = Hex(0xA8A09C);
        public static readonly Color Border = Hex(0xE4DCD7);
        public static readonly Color Divider = Hex(0xEFE9E5);
        public static readonly Color Focus = Primary;
        public static readonly Color Success = Hex(0x15803D);
        public static readonly Color SuccessTint = Hex(0xDCFCE7);
        public static readonly Color Warning = Hex(0xB45309);
        public static readonly Color WarningTint = Hex(0xFEF3C7);
        public static readonly Color Error = Hex(0xB91C1C);
        public static readonly Color ErrorTint = Hex(0xFEE2E2);
        public static readonly Color Info = Hex(0x3B6E8F);
        public static readonly Color InfoTint = Hex(0xE3EEF4);

        private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
    }

    public static class Space
    {
        public const int Xs = 4, Sm = 8, Md = 12, Lg = 16, Xl = 24, Xxl = 32, Xxxl = 48;
    }

    public static class Sizes
    {
        public const int PagePadding = Space.Xl, NarrowPagePadding = Space.Lg, NarrowWidth = 800;
        public const int CardPadding = Space.Lg, SectionGap = Space.Xl, FieldGap = Space.Lg, LabelGap = Space.Xs;
        public const int ControlHeight = 36, CompactButtonHeight = 32;
        public const int GridRow = 40, GridHeader = 40;
        public const int Sidebar = 200, Rail = 64, NavItem = 44, PageHeader = 56;
        public const int BadgeWidth = 132, MenuWidth = 164, ListBoxHeight = 160;
        public const int ButtonCompact = 116, ButtonWide = 140, ButtonAction = 144, ButtonLong = 160;
        public const int ButtonShort = 76, ButtonFilterSmall = 112, ButtonFilterMedium = 128, ButtonFilterLarge = 156, TabWidth = 164, ChipWidth = 184;
        public const int KpiCardHeight = 120, ChartHeight = 320, ChartLabelWidth = 132;
        public const int DialogSmall = 440, DialogMedium = 600;
        public const int Border = 1, Radius = 6, LoadingDelay = 300;
    }

    public static Size ScaleRadius(Control control) =>
        control.LogicalToDeviceUnits(new Size(Sizes.Radius, Sizes.Radius));

    public static int Scale(Control control, int logicalPixels) => control.LogicalToDeviceUnits(logicalPixels);
}
