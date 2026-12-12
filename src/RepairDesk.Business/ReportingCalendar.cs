namespace RepairDesk.Business;

/// <summary>
/// Reporting boundaries. Timestamps are stored in UTC; the business day and month are those of Africa/Tripoli.
/// Every range is half-open (<c>start &lt;= t &lt; end</c>) so an instant belongs to exactly one period.
/// </summary>
public static class ReportingCalendar
{
    private static readonly TimeZoneInfo Zone = FindZone();

    private static TimeZoneInfo FindZone()
    {
        foreach (var id in new[] { "Africa/Tripoli", "Libya Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
        }

        throw new InvalidOperationException("The Africa/Tripoli time zone is not available on this machine.");
    }

    public static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc));

    /// <summary>The local calendar month containing the instant, as a half-open UTC range.</summary>
    public static (DateTime StartUtc, DateTime EndUtc) MonthRange(DateTime utc)
    {
        var local = ToLocal(utc);
        return MonthRange(local.Year, local.Month);
    }

    public static (DateTime StartUtc, DateTime EndUtc) MonthRange(int year, int month)
    {
        var first = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return (ToUtc(first), ToUtc(first.AddMonths(1)));
    }

    /// <summary>The local days <paramref name="from"/> to <paramref name="toInclusive"/> as a half-open UTC range.</summary>
    public static (DateTime StartUtc, DateTime EndUtc) DateRange(DateOnly from, DateOnly toInclusive)
    {
        if (toInclusive < from)
        {
            throw new ArgumentException("The end date cannot be before the start date.", nameof(toInclusive));
        }

        return (ToUtc(from.ToDateTime(TimeOnly.MinValue)), ToUtc(toInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue)));
    }

    /// <summary>
    /// Like <see cref="DateRange"/> but either bound may be missing: a missing start is the earliest and a missing end the latest
    /// representable UTC instant (built with <see cref="DateTimeKind.Utc"/>, never converted through the machine time zone).
    /// </summary>
    public static (DateTime StartUtc, DateTime EndUtc) OpenRange(DateOnly? from, DateOnly? toInclusive)
    {
        var start = from is { } a ? DateRange(a, a).StartUtc : DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        var end = toInclusive is { } b ? DateRange(b, b).EndUtc : DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
        return (start, end);
    }

    /// <summary>First and last Tripoli calendar day of the month containing the UTC instant.</summary>
    public static (DateOnly First, DateOnly Last) CurrentMonthDates(DateTime utc)
    {
        var local = LocalDate(utc);
        var first = new DateOnly(local.Year, local.Month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    private static DateTime ToLocal(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(utc));
        }

        return TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);
    }

    private static DateTime ToUtc(DateTime localUnspecified) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(localUnspecified, Zone), DateTimeKind.Utc);
}
