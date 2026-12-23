using Chrononuensis;
using Chrononuensis.Extensions;

// Compiled against the pre-split 0.37.0 NuGet package.
// The resulting DLL is reused unchanged by the new convenience consumer.
public static class LegacyProbe
{
    public static void Run()
    {
        var named = YearMonth.Parse("2024-02", "yyyy-MM");
        ICalendarPeriod calendar = named;
        IPeriod marker = calendar;
        IPeriod<DateOnly> typed = calendar;
        IRecognizablePeriod<YearMonth> recognizable = named;
        var dates = new CustomPeriod(new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 1));
        var instant = PeriodConversionExtensions.ToInstantPeriod(calendar, TimeZoneInfo.Utc);
        IInstantPeriod instantContract = instant;
        var copy = new InstantPeriod(instant.Start, instant.EndExclusive);

        if (marker is not ICalendarPeriod || recognizable.StartDate != dates.StartDate
            || !typed.Contains(dates.StartDate) || !calendar.Equals(dates)
            || calendar.GetHashCode() != dates.GetHashCode()
            || !calendar.Span(dates).Equals(dates)
            || !PeriodConversionExtensions.To<YearMonth>(dates).Equals(named)
            || instant != copy || instantContract.Duration != TimeSpan.FromDays(29))
            throw new InvalidOperationException("The pre-split binary consumer no longer works.");
    }
}
