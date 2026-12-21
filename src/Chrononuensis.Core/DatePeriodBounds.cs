namespace Chrononuensis;

internal static class DatePeriodBounds
{
    public static PeriodBounds<DateOnly> GetBounds(this IPeriod period) =>
        new(period.StartDate, period.EndDateExclusive);

    public static IPeriod ToPeriod(this PeriodBounds<DateOnly> bounds) =>
        new CustomPeriod(bounds.Start, bounds.EndExclusive);

    public static IPeriod? ToPeriod(this PeriodBounds<DateOnly>? bounds) =>
        bounds?.ToPeriod();

    public static int Days(this PeriodBounds<DateOnly>? bounds) =>
        bounds is { } gap ? gap.EndExclusive.DayNumber - gap.Start.DayNumber : 0;
}
