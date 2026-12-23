namespace RepairDesk.Presentation.Design;

internal static class OutlineIcons
{
    public const string Dashboard = "M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z";
    public const string Repair = "M14 6a5 5 0 0 0-6 6L3 17a2.8 2.8 0 0 0 4 4l5-5a5 5 0 0 0 6-6l-3 3-4-4z";
    public const string Customers = "M16 21v-2a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v2M9.5 3a4 4 0 1 0 .01 0M17 4a4 4 0 0 1 0 7M21 21v-2a4 4 0 0 0-3-4";
    public const string Stock = "M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5M12 12v10M7.5 4.5l9 5";
    public const string Person = "M12 3a4 4 0 1 0 .01 0M4 21v-2a5 5 0 0 1 5-5h6a5 5 0 0 1 5 5v2";
    public const string Reports = "M4 3v18h17M8 16v-5M13 16V5M18 16V9";
    public const string Money = "M3 5h18v14H3zM12 9a3 3 0 1 0 .01 0M6 12h1M17 12h1";
    public const string File = "M5 3h10l4 4v14H5zM14 3v5h5M8 12h8M8 16h6";
    public const string Warning = "M12 3L2 21h20zM12 9v5M12 17v1";
    public const string Print = "M6 9V3h12v6M6 17H3V9h18v8h-3M6 14h12v7H6zM17 12h1";
    public const string Add = "M12 5v14M5 12h14";
    public const string Search = "M10 3a7 7 0 1 0 .01 0M15 15l6 6";
    public const string Edit = "M4 20l4.5-1 12-12a2.1 2.1 0 0 0-3-3l-12 12zM15 6l3 3";
    public const string Delete = "M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5";
    public const string Menu = "M4 6h16M4 12h16M4 18h16";
    public const string Calendar = "M3 5h18v16H3zM7 3v4M17 3v4M3 10h18";
    public const string Refresh = "M20 7a8 8 0 1 0 0 10M20 3v5h-5";
    public const string Logout = "M10 4H4v16h6M9 12h12m-4-4 4 4-4 4";
    public const string Settings = "M4 6h16M4 12h16M4 18h16M8 4v4m8 2v4m-6 2v4";

    public const string Check = "M5 12l4 4L19 6";
    public const string InventoryValue = "M3 6h18v12H3zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6";
    public const string StockWarning = "M12 3 2 20h20zM12 9v4m0 3v.1";
    public const string Completed = "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20m-4-10 3 3 5-6";
    public const string Clock = "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20m0-15v5l3 2";

    public static Bitmap? Render(string path, int size, Color ink) =>
        AntdUI.SvgExtend.SvgToBmp(Svg(path, ink), size, size, null);

    public static string Svg(string path, Color ink) =>
        $"""<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24"><path d="{path}" fill="none" stroke="#{ink.R:X2}{ink.G:X2}{ink.B:X2}" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>""";
}
