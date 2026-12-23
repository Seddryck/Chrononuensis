using System.Globalization;

namespace Chrononuensis;

public readonly partial struct Year : INavigablePeriod<Year>
{
    public Year Next() => Navigate(1);
    public Year Previous() => Navigate(-1);

    public Year Navigate(int count)
        => PeriodNavigation.Validate(new Year(StartDate.AddYears(count).Year));
}

public readonly partial struct YearMonth : INavigablePeriod<YearMonth>
{
    public YearMonth Next() => Navigate(1);
    public YearMonth Previous() => Navigate(-1);

    public YearMonth Navigate(int count)
    {
        var date = StartDate.AddMonths(count);
        return PeriodNavigation.Validate(new YearMonth(date.Year, date.Month));
    }
}

public readonly partial struct YearQuarter : INavigablePeriod<YearQuarter>
{
    public YearQuarter Next() => Navigate(1);
    public YearQuarter Previous() => Navigate(-1);

    public YearQuarter Navigate(int count)
    {
        var date = StartDate.AddMonths(PeriodNavigation.Scale(count, 3));
        return PeriodNavigation.Validate(new YearQuarter(date.Year, ((date.Month - 1) / 3) + 1));
    }
}

public readonly partial struct YearSemester : INavigablePeriod<YearSemester>
{
    public YearSemester Next() => Navigate(1);
    public YearSemester Previous() => Navigate(-1);

    public YearSemester Navigate(int count)
    {
        var date = StartDate.AddMonths(PeriodNavigation.Scale(count, 6));
        return PeriodNavigation.Validate(new YearSemester(date.Year, ((date.Month - 1) / 6) + 1));
    }
}

public readonly partial struct YearDay : INavigablePeriod<YearDay>
{
    public YearDay Next() => Navigate(1);
    public YearDay Previous() => Navigate(-1);

    public YearDay Navigate(int count)
    {
        var date = StartDate.AddDays(count);
        return PeriodNavigation.Validate(new YearDay(date.Year, date.DayOfYear));
    }
}

public readonly partial struct YearWeek : INavigablePeriod<YearWeek>
{
    public YearWeek Next() => Navigate(1);
    public YearWeek Previous() => Navigate(-1);

    public YearWeek Navigate(int count)
    {
        var date = StartDate.AddDays(PeriodNavigation.Scale(count, 7));
        var dateTime = date.ToDateTime(TimeOnly.MinValue);
        return PeriodNavigation.Validate(new YearWeek(ISOWeek.GetYear(dateTime), ISOWeek.GetWeekOfYear(dateTime)));
    }
}

public readonly partial struct Decade : INavigablePeriod<Decade>
{
    public Decade Next() => Navigate(1);
    public Decade Previous() => Navigate(-1);

    public Decade Navigate(int count)
        => PeriodNavigation.Validate(new Decade(StartDate.AddYears(PeriodNavigation.Scale(count, 10)).Year));
}

public readonly partial struct Century : INavigablePeriod<Century>
{
    public Century Next() => Navigate(1);
    public Century Previous() => Navigate(-1);

    public Century Navigate(int count)
    {
        var date = StartDate.AddYears(PeriodNavigation.Scale(count, 100));
        return PeriodNavigation.Validate(new Century(((date.Year - 1) / 100) + 1));
    }
}

public readonly partial struct Olympiad : INavigablePeriod<Olympiad>
{
    public Olympiad Next() => Navigate(1);
    public Olympiad Previous() => Navigate(-1);

    public Olympiad Navigate(int count)
    {
        var value = (long)Value + count;
        if (value is < int.MinValue or > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(count));
        return new Olympiad((int)value);
    }
}

internal static class PeriodNavigation
{
    internal static int Scale(int count, int unitsPerPeriod)
    {
        var units = (long)count * unitsPerPeriod;
        if (units is < int.MinValue or > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(count));
        return (int)units;
    }

    internal static DateOnly NavigateWeeks(DateOnly start, int count)
    {
        var day = start.DayNumber + ((long)count * 7);
        if (day < 0 || day > DateOnly.MaxValue.DayNumber)
            throw new ArgumentOutOfRangeException(nameof(count));
        return DateOnly.FromDayNumber((int)day);
    }

    internal static FiscalPeriodComponents NavigateSubdivisions(FiscalPeriodComponents value, int subdivisions, int count)
    {
        var index = ((long)(value.Year - 1) * subdivisions) + ((value.Number ?? 1) - 1) + count;
        if (index < 0 || index >= 9999L * subdivisions)
            throw new ArgumentOutOfRangeException(nameof(count));
        var year = (int)(index / subdivisions) + 1;
        int? number = value.Number is null ? null : (int)(index % subdivisions) + 1;
        return new(year, number);
    }

    // Both canonical bounds must be representable, including the exclusive end.
    internal static T Validate<T>(T period) where T : struct, INavigablePeriod<T>
    {
        _ = period.StartDate;
        _ = period.EndDateExclusive;
        return period;
    }
}
