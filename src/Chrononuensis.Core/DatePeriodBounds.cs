namespace Chrononuensis;

internal static class DatePeriodBounds
{
    public static PeriodBounds<DateOnly> GetBounds(this ICalendarPeriod period) =>
        new(period.StartDate, period.EndDateExclusive);

    public static ICalendarPeriod ToPeriod(this PeriodBounds<DateOnly> bounds) =>
        new CustomPeriod(bounds.Start, bounds.EndExclusive);

    public static ICalendarPeriod? ToPeriod(this PeriodBounds<DateOnly>? bounds) =>
        bounds?.ToPeriod();

    public static int Days(this PeriodBounds<DateOnly>? bounds) =>
        bounds is { } gap ? gap.EndExclusive.DayNumber - gap.Start.DayNumber : 0;
}
