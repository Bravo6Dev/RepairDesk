namespace RepairDesk.Business;

/// <summary>Helpers shared by the business services.</summary>
public static class ServiceSupport
{
    /// <summary>PostgreSQL system column used as the optimistic-concurrency token of every versioned row.</summary>
    public const string VersionColumn = "xmin";

    /// <summary>Escapes <c>\</c>, <c>%</c> and <c>_</c> so user text is matched literally by <c>ILIKE ... ESCAPE '\'</c>.</summary>
    public static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>The current instant as a UTC-kinded <see cref="DateTime"/>.</summary>
    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Money as shown to the user: three decimals (LYD), invariant culture.</summary>
    public static string Money(decimal value) => value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
}
