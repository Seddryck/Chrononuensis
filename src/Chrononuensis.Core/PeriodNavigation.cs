using System.Globalization;
using Chrononuensis.Extensions;

namespace Chrononuensis;

public readonly partial struct Year : INavigablePeriod<Year>
{
    public Year Next() => PeriodNavigation.Validate(this.AddYear(1));
    public Year Previous() => PeriodNavigation.Validate(this.AddYear(-1));
}

public readonly partial struct YearMonth : INavigablePeriod<YearMonth>
{
    public YearMonth Next() => PeriodNavigation.Validate(this.AddMonth(1));
    public YearMonth Previous() => PeriodNavigation.Validate(this.AddMonth(-1));
}

public readonly partial struct YearQuarter : INavigablePeriod<YearQuarter>
{
    public YearQuarter Next() => PeriodNavigation.Validate(this.AddQuarter(1));
    public YearQuarter Previous() => PeriodNavigation.Validate(this.AddQuarter(-1));
}

public readonly partial struct YearSemester : INavigablePeriod<YearSemester>
{
    public YearSemester Next() => PeriodNavigation.Validate(this.AddSemester(1));
    public YearSemester Previous() => PeriodNavigation.Validate(this.AddSemester(-1));
}

public readonly partial struct YearDay : INavigablePeriod<YearDay>
{
    public YearDay Next() => FromDate(StartDate.AddDays(1));
    public YearDay Previous() => FromDate(StartDate.AddDays(-1));

    private static YearDay FromDate(DateOnly date)
        => PeriodNavigation.Validate(new YearDay(date.Year, date.DayOfYear));
}

public readonly partial struct YearWeek : INavigablePeriod<YearWeek>
{
    public YearWeek Next() => FromDate(StartDate.AddDays(7));
    public YearWeek Previous() => FromDate(StartDate.AddDays(-7));

    private static YearWeek FromDate(DateOnly date)
    {
        var dateTime = date.ToDateTime(TimeOnly.MinValue);
        return PeriodNavigation.Validate(new YearWeek(ISOWeek.GetYear(dateTime), ISOWeek.GetWeekOfYear(dateTime)));
    }
}

public readonly partial struct Decade : INavigablePeriod<Decade>
{
    public Decade Next() => PeriodNavigation.Validate(this.AddDecade(1));
    public Decade Previous() => PeriodNavigation.Validate(this.AddDecade(-1));
}

public readonly partial struct Century : INavigablePeriod<Century>
{
    public Century Next() => PeriodNavigation.Validate(this.AddCentury(1));
    public Century Previous() => PeriodNavigation.Validate(this.AddCentury(-1));
}

public readonly partial struct Olympiad : INavigablePeriod<Olympiad>
{
    public Olympiad Next() => new(Value + 1);
    public Olympiad Previous() => new(Value - 1);
}

internal static class PeriodNavigation
{
    // Both canonical bounds must be representable, including the exclusive end.
    internal static T Validate<T>(T period) where T : struct, INavigablePeriod<T>
    {
        _ = period.StartDate;
        _ = period.EndDateExclusive;
        return period;
    }
}
