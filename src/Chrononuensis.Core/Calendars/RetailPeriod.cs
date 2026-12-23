namespace Chrononuensis;

/// <summary>A retail period whose labelled components, calendar and canonical date bounds are retained.</summary>
/// <remarks>Equality and comparison use canonical date bounds, consistently with other calendar periods.</remarks>
public readonly struct RetailPeriod : INavigablePeriod<RetailPeriod>, IEquatable<RetailPeriod>, IComparable<RetailPeriod>, IFormattable
{
    private readonly RetailCalendar? calendar;
    private readonly DefinedPeriod<FiscalPeriodComponents>? period;

    public RetailCalendar Calendar => calendar ?? throw new InvalidOperationException("The retail period is uninitialized.");
    public RetailPeriodKind Kind { get; }
    public FiscalPeriodComponents Value => Period.Value;
    public int Year => Value.Year;
    public int? Number => Value.Number;
    public PeriodDefinition<FiscalPeriodComponents> Definition => Period.Definition;

    private DefinedPeriod<FiscalPeriodComponents> Period => period ?? throw new InvalidOperationException("The retail period is uninitialized.");

    internal RetailPeriod(RetailCalendar calendar, RetailPeriodKind kind, DefinedPeriod<FiscalPeriodComponents> period)
    {
        this.calendar = calendar;
        Kind = kind;
        this.period = period;
    }

    public DateOnly StartDate => Period.StartDate;
    public DateOnly EndDateExclusive => Period.EndDateExclusive;
    public int Days => Period.Days;
    public DateOnly FirstDate => Period.FirstDate;
    public DateOnly LastDate => Period.LastDate;
    public DateTime LowerBound => Period.LowerBound;
    public DateTime UpperBound => Period.UpperBound;

    public bool Contains(DateOnly date) => Period.Contains(date);
    public bool Contains(ICalendarPeriod other) => Period.Contains(other);
    public bool StrictlyContains(ICalendarPeriod other) => Period.StrictlyContains(other);
    public bool ContainedBy(ICalendarPeriod other) => Period.ContainedBy(other);
    public bool StrictlyContainedBy(ICalendarPeriod other) => Period.StrictlyContainedBy(other);
    public bool Overlaps(ICalendarPeriod other) => Period.Overlaps(other);
    public bool StrictlyOverlaps(ICalendarPeriod other) => Period.StrictlyOverlaps(other);
    public bool Meets(ICalendarPeriod other) => Period.Meets(other);
    public bool Precedes(ICalendarPeriod other) => Period.Precedes(other);
    public bool Succeeds(ICalendarPeriod other) => Period.Succeeds(other);
    public bool ImmediatelyPrecedes(ICalendarPeriod other) => Period.ImmediatelyPrecedes(other);
    public bool ImmediatelySucceeds(ICalendarPeriod other) => Period.ImmediatelySucceeds(other);
    public bool StartsTogether(ICalendarPeriod other) => Period.StartsTogether(other);
    public bool EndsTogether(ICalendarPeriod other) => Period.EndsTogether(other);
    public ICalendarPeriod? Intersect(ICalendarPeriod other) => Period.Intersect(other);
    public ICalendarPeriod Span(ICalendarPeriod other) => Period.Span(other);
    public ICalendarPeriod? LeftDifference(ICalendarPeriod other) => Period.LeftDifference(other);
    public ICalendarPeriod? RightDifference(ICalendarPeriod other) => Period.RightDifference(other);
    public int Gap(ICalendarPeriod other) => Period.Gap(other);

    public RetailPeriod Next() => Navigate(1);
    public RetailPeriod Previous() => Navigate(-1);

    public RetailPeriod Navigate(int count)
    {
        if (count == 0)
        {
            _ = Period;
            return this;
        }
        try
        {
            if (Kind == RetailPeriodKind.Week)
                return Calendar.GetWeek(PeriodNavigation.NavigateWeeks(StartDate, count));
            var subdivisions = 12 / RetailCalendar.PeriodsPerSubdivision(Kind);
            var target = PeriodNavigation.NavigateSubdivisions(Value, subdivisions, count);
            return Calendar.Create(Kind, target.Year, target.Number);
        }
        catch (ArgumentException exception)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, exception.Message);
        }
    }

    public bool Equals(RetailPeriod other)
        => period is null ? other.period is null : other.period is not null && period.Equals(other.period);

    public bool Equals(ICalendarPeriod? other)
        => other is RetailPeriod retail ? Equals(retail) : period is not null && period.Equals(other);

    public override bool Equals(object? obj) => obj is ICalendarPeriod other && Equals(other);
    public override int GetHashCode() => period?.GetHashCode() ?? 0;

    public int CompareTo(RetailPeriod other)
        => period is null ? (other.period is null ? 0 : -1) : period.CompareTo(other.period);

    public static bool operator ==(RetailPeriod left, RetailPeriod right) => left.Equals(right);
    public static bool operator !=(RetailPeriod left, RetailPeriod right) => !left.Equals(right);
    public static bool operator <(RetailPeriod left, RetailPeriod right) => left.CompareTo(right) < 0;
    public static bool operator >(RetailPeriod left, RetailPeriod right) => left.CompareTo(right) > 0;
    public static bool operator <=(RetailPeriod left, RetailPeriod right) => left.CompareTo(right) <= 0;
    public static bool operator >=(RetailPeriod left, RetailPeriod right) => left.CompareTo(right) >= 0;

    public override string ToString() => Period.ToString();
    public string ToString(string? format, IFormatProvider? formatProvider = null) => Period.ToString(format, formatProvider);
}
