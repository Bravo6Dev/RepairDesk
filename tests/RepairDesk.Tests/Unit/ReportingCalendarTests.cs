using RepairDesk.Business;

namespace RepairDesk.Tests.Unit;

public class ReportingCalendarTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0, int s = 0) => new(y, m, d, h, min, s, DateTimeKind.Utc);

    [Fact]
    public void MonthRange_IsHalfOpenInTripoliTime_WhichIsTwoHoursAheadOfUtc()
    {
        // Tripoli is UTC+2 all year: December 2026 local starts at 22:00 UTC on 30 November.
        var (start, end) = ReportingCalendar.MonthRange(2026, 12);

        Assert.Equal(Utc(2026, 11, 30, 22), start);
        Assert.Equal(Utc(2026, 12, 31, 22), end);
        Assert.Equal(DateTimeKind.Utc, start.Kind);
        Assert.Equal(DateTimeKind.Utc, end.Kind);
    }

    [Fact]
    public void MonthRange_OfAnInstant_UsesTheLocalMonth_AtTheMidnightBoundary()
    {
        // 23:59:59 UTC on 30 Nov is already 01:59:59 on 1 Dec in Tripoli; 21:59:59 UTC is still November.
        Assert.Equal(ReportingCalendar.MonthRange(2026, 12), ReportingCalendar.MonthRange(Utc(2026, 11, 30, 22)));
        Assert.Equal(ReportingCalendar.MonthRange(2026, 12), ReportingCalendar.MonthRange(Utc(2026, 11, 30, 23, 59, 59)));
        Assert.Equal(ReportingCalendar.MonthRange(2026, 11), ReportingCalendar.MonthRange(Utc(2026, 11, 30, 21, 59, 59)));
    }

    [Fact]
    public void MonthRange_RollsOverTheYear()
    {
        var (start, end) = ReportingCalendar.MonthRange(2026, 12);
        var (nextStart, _) = ReportingCalendar.MonthRange(2027, 1);

        Assert.Equal(end, nextStart);
        Assert.Equal(Utc(2026, 12, 31, 22), start.AddDays(31));
    }

    [Fact]
    public void DateRange_CoversWholeLocalDaysInclusive_AsAHalfOpenUtcRange()
    {
        var (start, end) = ReportingCalendar.DateRange(new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 11));

        Assert.Equal(Utc(2026, 3, 9, 22), start);
        Assert.Equal(Utc(2026, 3, 11, 22), end);
    }

    [Fact]
    public void DateRange_RejectsAnEndBeforeTheStart()
    {
        Assert.Throws<ArgumentException>(() => ReportingCalendar.DateRange(new DateOnly(2026, 3, 11), new DateOnly(2026, 3, 10)));
    }

    [Fact]
    public void LocalDate_ConvertsUtcInstantsToTripoliCalendarDates()
    {
        Assert.Equal(new DateOnly(2026, 12, 1), ReportingCalendar.LocalDate(Utc(2026, 11, 30, 22)));
        Assert.Equal(new DateOnly(2026, 11, 30), ReportingCalendar.LocalDate(Utc(2026, 11, 30, 21, 59, 59)));
    }

    [Fact]
    public void OpenRange_UsesUtcKindedExtremesForMissingBounds_WhateverTheMachineTimeZone()
    {
        var (start, end) = ReportingCalendar.OpenRange(null, null);

        Assert.Equal(DateTimeKind.Utc, start.Kind);
        Assert.Equal(DateTimeKind.Utc, end.Kind);
        Assert.Equal(DateTime.MinValue.Ticks, start.Ticks);
        Assert.Equal(DateTime.MaxValue.Ticks, end.Ticks);
    }

    [Fact]
    public void OpenRange_ConvertsGivenBoundsLikeDateRange()
    {
        var (start, end) = ReportingCalendar.OpenRange(new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 11));

        Assert.Equal(Utc(2026, 3, 9, 22), start);
        Assert.Equal(Utc(2026, 3, 11, 22), end);
    }

    [Fact]
    public void CurrentMonthDates_AreTheFirstAndLastTripoliDaysOfTheMonthContainingTheInstant()
    {
        // 2026-11-30 22:30 UTC is already 1 December in Tripoli (UTC+2).
        var (first, last) = ReportingCalendar.CurrentMonthDates(Utc(2026, 11, 30, 22, 30));

        Assert.Equal(new DateOnly(2026, 12, 1), first);
        Assert.Equal(new DateOnly(2026, 12, 31), last);
    }
}
