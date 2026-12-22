using System.Globalization;

namespace Chrononuensis;

public readonly partial struct Year : IRecognizablePeriod<Year>
{
    public static bool TryRecognize(ICalendarPeriod period, out Year result)
        => PeriodRecognition.TryMatch(period, static date => new Year(date.Year), out result);
}

public readonly partial struct YearMonth : IRecognizablePeriod<YearMonth>
{
    public static bool TryRecognize(ICalendarPeriod period, out YearMonth result)
        => PeriodRecognition.TryMatch(period, static date => new YearMonth(date.Year, date.Month), out result);
}

public readonly partial struct YearQuarter : IRecognizablePeriod<YearQuarter>
{
    public static bool TryRecognize(ICalendarPeriod period, out YearQuarter result)
        => PeriodRecognition.TryMatch(period, static date => new YearQuarter(date.Year, ((date.Month - 1) / 3) + 1), out result);
}

public readonly partial struct YearSemester : IRecognizablePeriod<YearSemester>
{
    public static bool TryRecognize(ICalendarPeriod period, out YearSemester result)
        => PeriodRecognition.TryMatch(period, static date => new YearSemester(date.Year, ((date.Month - 1) / 6) + 1), out result);
}

public readonly partial struct YearDay : IRecognizablePeriod<YearDay>
{
    public static bool TryRecognize(ICalendarPeriod period, out YearDay result)
        => PeriodRecognition.TryMatch(period, static date => new YearDay(date.Year, date.DayOfYear), out result);
}

public readonly partial struct YearWeek : IRecognizablePeriod<YearWeek>
{
    public static bool TryRecognize(ICalendarPeriod period, out YearWeek result)
        => PeriodRecognition.TryMatch(period, static date =>
        {
            var dateTime = date.ToDateTime(TimeOnly.MinValue);
            return new YearWeek(ISOWeek.GetYear(dateTime), ISOWeek.GetWeekOfYear(dateTime));
        }, out result);
}

public readonly partial struct Decade : IRecognizablePeriod<Decade>
{
    public static bool TryRecognize(ICalendarPeriod period, out Decade result)
        => PeriodRecognition.TryMatch(period, static date => new Decade(date.Year / 10 * 10), out result);
}

public readonly partial struct Century : IRecognizablePeriod<Century>
{
    public static bool TryRecognize(ICalendarPeriod period, out Century result)
        => PeriodRecognition.TryMatch(period, static date => new Century(((date.Year - 1) / 100) + 1), out result);
}

public readonly partial struct Olympiad : IRecognizablePeriod<Olympiad>
{
    public static bool TryRecognize(ICalendarPeriod period, out Olympiad result)
        => PeriodRecognition.TryMatch(period, static date => new Olympiad(((date.Year - 1896) / 4) + 1), out result);
}

internal static class PeriodRecognition
{
    internal static bool TryMatch<T>(ICalendarPeriod period, Func<DateOnly, T> createCandidate, out T result)
        where T : struct, IRecognizablePeriod<T>
    {
        ArgumentNullException.ThrowIfNull(period);
        var start = period.StartDate;
        var end = period.EndDateExclusive;

        try
        {
            var candidate = createCandidate(start);
            if (candidate.StartDate == start && candidate.EndDateExclusive == end)
            {
                result = candidate;
                return true;
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            // Some dates fall outside the target calendar or its representable bounds.
        }

        result = default;
        return false;
    }
}
