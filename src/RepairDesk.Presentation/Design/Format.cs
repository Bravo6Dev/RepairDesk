using System.Globalization;
using RepairDesk.Business;

namespace RepairDesk.Presentation.Design;

internal static class Format
{
    private static readonly CultureInfo ShellDateCulture = new("ar-LY", useUserOverride: false);

    public static string ShellDate(DateTime utc) =>
        ReportingCalendar.LocalDate(utc).ToString("dddd، d MMMM yyyy", ShellDateCulture);

    /// <summary>Editable money text: three decimals, a point, no grouping.</summary>
    public static string Input(decimal value) => value.ToString("F3", CultureInfo.InvariantCulture);

    /// <summary>Parses typed money: a non-negative amount below 1,000,000,000 with at most three decimals.</summary>
    public static bool TryParseMoney(string? text, out decimal amount) =>
        decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
        && amount < 1_000_000_000m && decimal.Round(amount, 3) == amount;

    public static string Money(decimal value) => value.ToString("N3", CultureInfo.InvariantCulture);

    public static string Total(decimal value) => Money(value) + " د.ل";

    public static string MoneyHeader(string label) => label + " (د.ل)";

    /// <summary>The same pattern as <see cref="Date(DateOnly)"/>, escaped for DateTimePicker.CustomFormat.</summary>
    public const string DatePickerFormat = "yyyy'/'MM'/'dd";

    public static string Date(DateOnly date) => date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);

    public static string Date(DateTime local, bool includeTime = false) =>
        local.ToString(includeTime ? "yyyy/MM/dd  HH:mm" : "yyyy/MM/dd", CultureInfo.InvariantCulture);

    public static string Time(DateTime local) => local.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string Month(DateOnly date) => date.ToString("yyyy/MM", CultureInfo.InvariantCulture);
}
