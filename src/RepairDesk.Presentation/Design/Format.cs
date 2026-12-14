using System.Globalization;

namespace RepairDesk.Presentation.Design;

internal static class Format
{
    public static string Money(decimal value) => value.ToString("N3", CultureInfo.InvariantCulture);

    public static string Total(decimal value) => Money(value) + " د.ل";

    public static string MoneyHeader(string label) => label + " (د.ل)";

    public static string Date(DateOnly date) => date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);

    public static string Date(DateTime local, bool includeTime = false) =>
        local.ToString(includeTime ? "yyyy/MM/dd  HH:mm" : "yyyy/MM/dd", CultureInfo.InvariantCulture);

    public static string Month(DateOnly date) => date.ToString("yyyy/MM", CultureInfo.InvariantCulture);
}
