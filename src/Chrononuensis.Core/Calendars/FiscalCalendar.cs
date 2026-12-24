namespace Chrononuensis;

/// <summary>An immutable, month-based fiscal calendar with configurable whole-week numbering.</summary>
/// <remarks>Month subdivisions are anchored to the fiscal-year start date. Shorter months use
/// their last day when the anchor day is absent. Whole fiscal weeks may cross fiscal-year boundaries.</remarks>
public sealed class FiscalCalendar
{
    private static readonly PeriodComponent<FiscalPeriodComponents> YearComponent = PeriodComponent<FiscalPeriodComponents>.Create(
        nameof(FiscalPeriodComponents.Year), static value => value.Year,
        [new("fiscalYear", ParseYear, static (value, provider) => value.Year.ToString("D4", provider))],
        static value => value is >= 1 and <= 9999 ? null : "Fiscal year must be between 1 and 9999.");

    private static readonly PeriodComponent<FiscalPeriodComponents> NumberComponent = PeriodComponent<FiscalPeriodComponents>.Create(
        nameof(FiscalPeriodComponents.Number), static value => value.Number,
        [new("fiscalNumber", ParseNumber, static (value, provider) => value.Number!.Value.ToString(provider)),
         new("fiscalNumberPadded", ParsePaddedNumber, static (value, provider) => value.Number!.Value.ToString("D2", provider))],
        static value => value is > 0 ? null : "Fiscal subdivision must be positive.");

    private readonly PeriodDefinition<FiscalPeriodComponents> yearDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> semesterDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> quarterDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> monthDefinition;
    private readonly PeriodDefinition<FiscalPeriodComponents> weekDefinition;

    public int StartMonth { get; }
    public int StartDay { get; }
    public FiscalYearLabel YearLabel { get; }
    public DayOfWeek FirstDayOfWeek { get; }
    public FiscalWeekRule WeekRule { get; }

    private int LabelOffset => YearLabel == FiscalYearLabel.EndYear && (StartMonth != 1 || StartDay != 1) ? 1 : 0;

    public FiscalCalendar(int startMonth = 1, int startDay = 1, FiscalYearLabel yearLabel = FiscalYearLabel.StartYear,
        DayOfWeek firstDayOfWeek = DayOfWeek.Monday, FiscalWeekRule weekRule = FiscalWeekRule.FirstFourDayWeek)
    {
        if (startMonth is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(startMonth));
        if (startDay < 1 || startDay > DateTime.DaysInMonth(2001, startMonth))
            throw new ArgumentOutOfRangeException(nameof(startDay), "The start date must exist in every Gregorian year.");
        if (!Enum.IsDefined(yearLabel))
            throw new ArgumentOutOfRangeException(nameof(yearLabel));
        if (!Enum.IsDefined(firstDayOfWeek))
            throw new ArgumentOutOfRangeException(nameof(firstDayOfWeek));
        if (!Enum.IsDefined(weekRule))
            throw new ArgumentOutOfRangeException(nameof(weekRule));
        StartMonth = startMonth;
        StartDay = startDay;
        YearLabel = yearLabel;
        FirstDayOfWeek = firstDayOfWeek;
        WeekRule = weekRule;

        yearDefinition = CreateDefinition(FiscalPeriodKind.Year, "FY{fiscalYear}");
        semesterDefinition = CreateDefinition(FiscalPeriodKind.Semester, "FY{fiscalYear}-S{fiscalNumber}");
        quarterDefinition = CreateDefinition(FiscalPeriodKind.Quarter, "FY{fiscalYear}-Q{fiscalNumber}");
        monthDefinition = CreateDefinition(FiscalPeriodKind.Month, "FY{fiscalYear}-P{fiscalNumberPadded}");
        weekDefinition = CreateDefinition(FiscalPeriodKind.Week, "FY{fiscalYear}-W{fiscalNumberPadded}");
    }

    /// <summary>Gets the scoped period definition used for the requested kind.</summary>
    public PeriodDefinition<FiscalPeriodComponents> GetDefinition(FiscalPeriodKind kind) => kind switch
    {
        FiscalPeriodKind.Year => yearDefinition,
        FiscalPeriodKind.Semester => semesterDefinition,
        FiscalPeriodKind.Quarter => quarterDefinition,
        FiscalPeriodKind.Month => monthDefinition,
        FiscalPeriodKind.Week => weekDefinition,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public FiscalPeriod GetYear(int year) => Create(FiscalPeriodKind.Year, year);
    public FiscalPeriod GetSemester(int year, int semester) => Create(FiscalPeriodKind.Semester, year, semester);
    public FiscalPeriod GetQuarter(int year, int quarter) => Create(FiscalPeriodKind.Quarter, year, quarter);
    public FiscalPeriod GetMonth(int year, int month) => Create(FiscalPeriodKind.Month, year, month);
    public FiscalPeriod GetWeek(int year, int week) => Create(FiscalPeriodKind.Week, year, week);

    public FiscalPeriod GetYear(DateOnly date) => GetPeriod(FiscalPeriodKind.Year, date);
    public FiscalPeriod GetSemester(DateOnly date) => GetPeriod(FiscalPeriodKind.Semester, date);
    public FiscalPeriod GetQuarter(DateOnly date) => GetPeriod(FiscalPeriodKind.Quarter, date);
    public FiscalPeriod GetMonth(DateOnly date) => GetPeriod(FiscalPeriodKind.Month, date);
    public FiscalPeriod GetWeek(DateOnly date) => GetPeriod(FiscalPeriodKind.Week, date);

    /// <summary>Creates a fiscal period from its labelled year and subdivision.</summary>
    public FiscalPeriod Create(FiscalPeriodKind kind, int year, int? number = null)
        => new(this, kind, GetDefinition(kind).Create(new(year, number)));

    public bool TryCreate(FiscalPeriodKind kind, int year, int? number, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryCreate(new(year, number), out var value), value, out period);

    /// <summary>Finds the fiscal period of the specified kind containing the supplied date.</summary>
    public FiscalPeriod GetPeriod(FiscalPeriodKind kind, DateOnly date)
    {
        _ = GetDefinition(kind);
        if (kind == FiscalPeriodKind.Week)
            return FindWeek(date);
        var startYear = date < new DateOnly(date.Year, StartMonth, StartDay) ? date.Year - 1 : date.Year;
        var year = startYear + LabelOffset;
        if (kind == FiscalPeriodKind.Year)
            return GetYear(year);
        var start = GetYearStart(year);
        var month = ((date.Year - start.Year) * 12) + (date.Month - start.Month);
        if (date < start.AddMonths(month))
            month--;
        return Create(kind, year, (month / MonthsPerPeriod(kind)) + 1);
    }

    /// <summary>Gets the number of whole weeks in the labelled fiscal week-year.</summary>
    public int GetWeekCount(int year)
    {
        var (start, end) = GetWeekYearBounds(year);
        return (end - start) / 7;
    }

    internal (int StartDayNumber, int EndDayNumberExclusive) GetWeekYearBounds(int year)
    {
        var start = GetYearStart(year);
        return (GetWeekYearStart(start.DayNumber), GetNextWeekYearStart(start));
    }

    public FiscalPeriod Parse(FiscalPeriodKind kind, string input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(input, provider));

    public FiscalPeriod Parse(FiscalPeriodKind kind, ReadOnlySpan<char> input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(input, provider));

    public FiscalPeriod Parse(FiscalPeriodKind kind, ReadOnlySpan<byte> utf8Input, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).Parse(utf8Input, provider));

    public FiscalPeriod ParseExact(FiscalPeriodKind kind, string input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(input, format, provider));

    public FiscalPeriod ParseExact(FiscalPeriodKind kind, ReadOnlySpan<char> input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(input, format, provider));

    public FiscalPeriod ParseExact(FiscalPeriodKind kind, ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider = null)
        => new(this, kind, GetDefinition(kind).ParseExact(utf8Input, format, provider));

    public bool TryParse(FiscalPeriodKind kind, string? input, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(input, provider, out var value), value, out period);

    public bool TryParse(FiscalPeriodKind kind, ReadOnlySpan<char> input, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(input, provider, out var value), value, out period);

    public bool TryParse(FiscalPeriodKind kind, ReadOnlySpan<byte> utf8Input, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParse(utf8Input, provider, out var value), value, out period);

    public bool TryParseExact(FiscalPeriodKind kind, string? input, string format, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(input, format, provider, out var value), value, out period);

    public bool TryParseExact(FiscalPeriodKind kind, ReadOnlySpan<char> input, string format, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(input, format, provider, out var value), value, out period);

    public bool TryParseExact(FiscalPeriodKind kind, ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider, out FiscalPeriod period)
        => Wrap(kind, GetDefinition(kind).TryParseExact(utf8Input, format, provider, out var value), value, out period);

    private bool Wrap(FiscalPeriodKind kind, bool success, DefinedPeriod<FiscalPeriodComponents>? value, out FiscalPeriod period)
    {
        period = success ? new(this, kind, value!) : default;
        return success;
    }

    private PeriodDefinition<FiscalPeriodComponents> CreateDefinition(FiscalPeriodKind kind, string format)
        => new($"Fiscal{kind}", kind == FiscalPeriodKind.Year ? [YearComponent] : [YearComponent, NumberComponent],
            format, value => ResolveBounds(kind, value), value => Validate(kind, value));

    private string? Validate(FiscalPeriodKind kind, FiscalPeriodComponents value)
    {
        if (kind == FiscalPeriodKind.Year)
            return value.Number is null ? null : "A fiscal year has no subdivision number.";
        // Week maximum depends on the year and is verified while resolving the date bounds.
        var maximum = kind == FiscalPeriodKind.Week ? 53 : 12 / MonthsPerPeriod(kind);
        return value.Number is > 0 && value.Number <= maximum ? null : $"Fiscal {kind} must be between 1 and {maximum}.";
    }

    private (DateOnly StartDate, DateOnly EndDateExclusive) ResolveBounds(FiscalPeriodKind kind, FiscalPeriodComponents value)
    {
        if (kind == FiscalPeriodKind.Week)
            return ResolveWeekBounds(value);
        var start = GetYearStart(value.Year);
        var months = MonthsPerPeriod(kind);
        var offset = ((value.Number ?? 1) - 1) * months;
        return (start.AddMonths(offset), start.AddMonths(offset + months));
    }

    internal (DateOnly StartDate, DateOnly EndDateExclusive) ResolveWeekBounds(FiscalPeriodComponents value)
    {
        var (weekStart, weekEnd) = GetWeekYearBounds(value.Year);
        var first = weekStart + ((value.Number!.Value - 1) * 7);
        if (first >= weekEnd)
            throw new ArgumentOutOfRangeException(nameof(value), $"Fiscal week-year {value.Year} has only {(weekEnd - weekStart) / 7} weeks.");
        return (DateOnly.FromDayNumber(first), DateOnly.FromDayNumber(first + 7));
    }

    private DateOnly GetYearStart(int label)
    {
        if (label is < 1 or > 9999 || label - LabelOffset < 1)
            throw new ArgumentOutOfRangeException(nameof(label), "The fiscal year start must be representable.");
        return new DateOnly(label - LabelOffset, StartMonth, StartDay);
    }

    internal static int MonthsPerPeriod(FiscalPeriodKind kind) => kind switch
    {
        FiscalPeriodKind.Year => 12,
        FiscalPeriodKind.Semester => 6,
        FiscalPeriodKind.Quarter => 3,
        FiscalPeriodKind.Month => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private FiscalPeriod FindWeek(DateOnly date)
    {
        var (year, week) = GetWeekComponents(date);
        return GetWeek(year, week);
    }

    internal (int Year, int Week) GetWeekComponents(DateOnly date)
    {
        var anchor = new DateOnly(date.Year, StartMonth, StartDay);
        var start = GetWeekYearStart(anchor.DayNumber);
        var next = GetNextWeekYearStart(anchor);
        var year = date.Year;
        if (date.DayNumber < start)
        {
            year--;
            start = GetWeekYearStart(GetYearStart(year + LabelOffset).DayNumber);
        }
        else if (date.DayNumber >= next)
        {
            year++;
            start = next;
        }
        return (year + LabelOffset, ((date.DayNumber - start) / 7) + 1);
    }

    private int GetWeekYearStart(int fiscalStartDayNumber)
    {
        // Day number zero is Monday. Work with day numbers so an aligned week boundary
        // just outside the DateOnly domain can still be used to calculate the week count.
        var dayOfWeek = (fiscalStartDayNumber + 1) % 7;
        var elapsed = (dayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        var offset = WeekRule switch
        {
            FiscalWeekRule.ContainsFirstDay => -elapsed,
            FiscalWeekRule.FirstFullWeek => (7 - elapsed) % 7,
            FiscalWeekRule.FirstFourDayWeek => elapsed <= 3 ? -elapsed : 7 - elapsed,
            _ => throw new InvalidOperationException("Unknown fiscal week rule.")
        };
        return fiscalStartDayNumber + offset;
    }

    private int GetNextWeekYearStart(DateOnly start)
    {
        var leapYear = start.Month <= 2 ? start.Year : start.Year + 1;
        var leap = leapYear % 4 == 0 && (leapYear % 100 != 0 || leapYear % 400 == 0);
        return GetWeekYearStart(start.DayNumber + (leap ? 366 : 365));
    }

    private static bool ParseYear(ReadOnlySpan<char> input, IFormatProvider provider, FiscalPeriodComponents value,
        out FiscalPeriodComponents result, out int consumed)
    {
        consumed = 4;
        result = default;
        if (!TryParseDigits(input, consumed, out var year))
            return false;
        result = value with { Year = year };
        return true;
    }

    private static bool ParseNumber(ReadOnlySpan<char> input, IFormatProvider provider, FiscalPeriodComponents value,
        out FiscalPeriodComponents result, out int consumed)
    {
        consumed = input.Length >= 2 && char.IsAsciiDigit(input[1]) ? 2 : 1;
        return ParseNumber(input, value, consumed, out result);
    }

    private static bool ParsePaddedNumber(ReadOnlySpan<char> input, IFormatProvider provider, FiscalPeriodComponents value,
        out FiscalPeriodComponents result, out int consumed)
    {
        consumed = 2;
        return ParseNumber(input, value, consumed, out result);
    }

    private static bool ParseNumber(ReadOnlySpan<char> input, FiscalPeriodComponents value,
        int consumed, out FiscalPeriodComponents result)
    {
        result = default;
        if (!TryParseDigits(input, consumed, out var number))
            return false;
        result = value with { Number = number };
        return true;
    }

    private static bool TryParseDigits(ReadOnlySpan<char> input, int length, out int number)
    {
        number = 0;
        if (input.Length < length)
            return false;
        foreach (var character in input[..length])
        {
            if (!char.IsAsciiDigit(character))
                return false;
            number = (number * 10) + (character - '0');
        }
        return true;
    }
}
