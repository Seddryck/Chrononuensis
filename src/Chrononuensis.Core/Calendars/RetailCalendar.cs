namespace Chrononuensis;

/// <summary>An immutable, week-based retail calendar with twelve periods following a repeating quarter pattern.</summary>
/// <remarks>The year is aligned by the fiscal week rule. A 53rd week is added to the configured retail
/// period and all subsequent period boundaries are shifted by one week.</remarks>
public sealed class RetailCalendar
{
    private readonly FiscalCalendar weekCalendar;
    private readonly int fiveWeekPeriodIndex;
    private readonly PeriodDefinition<FiscalPeriodComponents> yearDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> semesterDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> quarterDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> periodDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> weekDefinition;

    public RetailCalendarPattern Pattern { get; }
    public int LeapWeekPeriod { get; }
    public int StartMonth => weekCalendar.StartMonth;
    public int StartDay => weekCalendar.StartDay;
    public FiscalYearLabel YearLabel => weekCalendar.YearLabel;
    public DayOfWeek FirstDayOfWeek => weekCalendar.FirstDayOfWeek;
    public FiscalWeekRule WeekRule => weekCalendar.WeekRule;

    /// <summary>Creates a retail profile aligned to a configurable annual anchor date.</summary>
    /// <param name="pattern">The repeating three-period pattern of each regular 13-week quarter.</param>
    /// <param name="startMonth">Month of the nominal fiscal year start.</param>
    /// <param name="startDay">Day of the nominal fiscal year start, which must exist every year.</param>
    /// <param name="yearLabel">The labelling convention of the nominal fiscal year.</param>
    /// <param name="firstDayOfWeek">The first day of each whole retail week.</param>
    /// <param name="weekRule">The rule aligning the first week to the nominal fiscal year start.</param>
    /// <param name="leapWeekPeriod">The one-based period receiving the extra week in a 53-week year.</param>
    public RetailCalendar(RetailCalendarPattern pattern = RetailCalendarPattern.FourFourFive,
        int startMonth = 2, int startDay = 1, FiscalYearLabel yearLabel = FiscalYearLabel.StartYear,
        DayOfWeek firstDayOfWeek = DayOfWeek.Sunday, FiscalWeekRule weekRule = FiscalWeekRule.FirstFourDayWeek,
        int leapWeekPeriod = 12)
    {
        fiveWeekPeriodIndex = pattern switch
        {
            RetailCalendarPattern.FourFourFive => 2,
            RetailCalendarPattern.FourFiveFour => 1,
            RetailCalendarPattern.FiveFourFour => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(pattern))
        };
        if (leapWeekPeriod is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(leapWeekPeriod));

        Pattern = pattern;
        LeapWeekPeriod = leapWeekPeriod;
        weekCalendar = new FiscalCalendar(startMonth, startDay, yearLabel, firstDayOfWeek, weekRule);
        yearDefinition = CreateDefinition(RetailPeriodKind.Year, "FY{fiscalYear}");
        semesterDefinition = CreateDefinition(RetailPeriodKind.Semester, "FY{fiscalYear}-S{fiscalNumber}");
        quarterDefinition = CreateDefinition(RetailPeriodKind.Quarter, "FY{fiscalYear}-Q{fiscalNumber}");
        periodDefinition = CreateDefinition(RetailPeriodKind.Period, "FY{fiscalYear}-P{fiscalNumberPadded}");
        weekDefinition = CreateDefinition(RetailPeriodKind.Week, "FY{fiscalYear}-W{fiscalNumberPadded}");
    }

    /// <summary>Gets the scoped period definition used for the requested retail kind.</summary>
    public PeriodDefinition<FiscalPeriodComponents> GetDefinition(RetailPeriodKind kind) => kind switch
    {
        RetailPeriodKind.Year => yearDefinition,
        RetailPeriodKind.Semester => semesterDefinition,
        RetailPeriodKind.Quarter => quarterDefinition,
        RetailPeriodKind.Period => periodDefinition,
        RetailPeriodKind.Week => weekDefinition,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public RetailPeriod GetYear(int year) => Create(RetailPeriodKind.Year, year);
    public RetailPeriod GetSemester(int year, int semester) => Create(RetailPeriodKind.Semester, year, semester);
    public RetailPeriod GetQuarter(int year, int quarter) => Create(RetailPeriodKind.Quarter, year, quarter);
    public RetailPeriod GetPeriod(int year, int period) => Create(RetailPeriodKind.Period, year, period);
    public RetailPeriod GetWeek(int year, int week) => Create(RetailPeriodKind.Week, year, week);

    public RetailPeriod GetYear(DateOnly date) => GetPeriod(RetailPeriodKind.Year, date);
    public RetailPeriod GetSemester(DateOnly date) => GetPeriod(RetailPeriodKind.Semester, date);
    public RetailPeriod GetQuarter(DateOnly date) => GetPeriod(RetailPeriodKind.Quarter, date);
    public RetailPeriod GetPeriod(DateOnly date) => GetPeriod(RetailPeriodKind.Period, date);
    public RetailPeriod GetWeek(DateOnly date) => GetPeriod(RetailPeriodKind.Week, date);

    /// <summary>Creates a retail period from its labelled year and optional subdivision number.</summary>
    public RetailPeriod Create(RetailPeriodKind kind, int year, int? number = null)
        => new(this, kind, GetDefinition(kind).Create(new(year, number)));

    public bool TryCreate(RetailPeriodKind kind, int year, int? number, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryCreate(new(year, number), out var value), value, out period);

    /// <summary>Finds the retail period of the specified kind containing the supplied date.</summary>
    public RetailPeriod GetPeriod(RetailPeriodKind kind, DateOnly date)
    {
        _ = GetDefinition(kind);
        var (year, week) = weekCalendar.GetWeekComponents(date);
        if (kind == RetailPeriodKind.Year)
            return GetYear(year);
        if (kind == RetailPeriodKind.Week)
            return GetWeek(year, week);

        var leapYear = HasLeapWeek(year);
        var period = 1;
        while (week > WeeksBeforePeriod(period, leapYear))
            period++;
        var subdivision = ((period - 1) / PeriodsPerSubdivision(kind)) + 1;
        return Create(kind, year, subdivision);
    }

    /// <summary>Gets the number of whole weeks in the labelled retail year.</summary>
    public int GetWeekCount(int year) => weekCalendar.GetWeekCount(year);

    /// <summary>Determines whether the labelled retail year contains 53 whole weeks.</summary>
    public bool HasLeapWeek(int year) => GetWeekCount(year) == 53;

    /// <summary>Gets the number of whole weeks in the specified one-based retail period.</summary>
    public int GetPeriodWeekCount(int year, int period)
    {
        if (period is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(period));
        var leapYear = HasLeapWeek(year);
        return WeeksBeforePeriod(period, leapYear) - WeeksBeforePeriod(period - 1, leapYear);
    }

    public RetailPeriod Parse(RetailPeriodKind kind, string input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(input, provider));

    public RetailPeriod Parse(RetailPeriodKind kind, ReadOnlySpan<char> input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(input, provider));

    public RetailPeriod Parse(RetailPeriodKind kind, ReadOnlySpan<byte> utf8Input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(utf8Input, provider));

    public RetailPeriod ParseExact(RetailPeriodKind kind, string input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(input, format, provider));

    public RetailPeriod ParseExact(RetailPeriodKind kind, ReadOnlySpan<char> input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(input, format, provider));

    public RetailPeriod ParseExact(RetailPeriodKind kind, ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(utf8Input, format, provider));

    public bool TryParse(RetailPeriodKind kind, string? input, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(input, provider, out var value), value, out period);

    public bool TryParse(RetailPeriodKind kind, ReadOnlySpan<char> input, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(input, provider, out var value), value, out period);

    public bool TryParse(RetailPeriodKind kind, ReadOnlySpan<byte> utf8Input, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(utf8Input, provider, out var value), value, out period);

    public bool TryParseExact(RetailPeriodKind kind, string? input, string format, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(input, format, provider, out var value), value, out period);

    public bool TryParseExact(RetailPeriodKind kind, ReadOnlySpan<char> input, string format, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(input, format, provider, out var value), value, out period);

    public bool TryParseExact(RetailPeriodKind kind, ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider, out RetailPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(utf8Input, format, provider, out var value), value, out period);

    private bool Wrap(RetailPeriodKind kind, bool success, DefinedPeriod<FiscalPeriodComponents>? value, out RetailPeriod period)
    {
        period = success ? new(this, kind, value!) : default;
        return success;
    }

    private PeriodDefinition<FiscalPeriodComponents> CreateDefinition(RetailPeriodKind kind, string format)
    {
        var componentKind = kind == RetailPeriodKind.Year ? FiscalPeriodKind.Year : FiscalPeriodKind.Month;
        return new($"Retail{kind}", weekCalendar.GetDefinition(componentKind).Components, format,
            value => ResolveBounds(kind, value), value => Validate(kind, value));
    }

    private static string? Validate(RetailPeriodKind kind, FiscalPeriodComponents value)
    {
        if (kind == RetailPeriodKind.Year)
            return value.Number is null ? null : "A retail year has no subdivision number.";
        // Week maximum depends on the year and is verified while resolving the date bounds.
        var maximum = kind == RetailPeriodKind.Week ? 53 : 12 / PeriodsPerSubdivision(kind);
        return value.Number is > 0 && value.Number <= maximum ? null : $"Retail {kind} must be between 1 and {maximum}.";
    }

    private (DateOnly StartDate, DateOnly EndDateExclusive) ResolveBounds(RetailPeriodKind kind, FiscalPeriodComponents value)
    {
        if (kind == RetailPeriodKind.Week)
            return weekCalendar.ResolveWeekBounds(value);

        var (yearStart, yearEnd) = weekCalendar.GetWeekYearBounds(value.Year);
        var weeksInYear = (yearEnd - yearStart) / 7;
        var subdivisions = PeriodsPerSubdivision(kind);
        var precedingPeriods = ((value.Number ?? 1) - 1) * subdivisions;
        var leapYear = weeksInYear == 53;
        var start = yearStart + (WeeksBeforePeriod(precedingPeriods, leapYear) * 7);
        var end = yearStart + (WeeksBeforePeriod(precedingPeriods + subdivisions, leapYear) * 7);
        return (DateOnly.FromDayNumber(start), DateOnly.FromDayNumber(end));
    }

    internal static int PeriodsPerSubdivision(RetailPeriodKind kind) => kind switch
    {
        RetailPeriodKind.Year => 12,
        RetailPeriodKind.Semester => 6,
        RetailPeriodKind.Quarter => 3,
        RetailPeriodKind.Period => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private int WeeksBeforePeriod(int completedPeriods, bool leapYear)
    {
        var completeQuarters = completedPeriods / 3;
        var remainingPeriods = completedPeriods % 3;
        var weeks = (completeQuarters * 13) + (remainingPeriods * 4);
        if (remainingPeriods > fiveWeekPeriodIndex)
            weeks++;
        if (leapYear && completedPeriods >= LeapWeekPeriod)
            weeks++;
        return weeks;
    }
}
