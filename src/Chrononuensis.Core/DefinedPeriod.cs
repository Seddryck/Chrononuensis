namespace Chrononuensis;

/// <summary>A validated calendar period containing its typed components and the definition that created it.</summary>
/// <remarks>Equality and chronological ordering are based on the canonical date bounds, including
/// equality with other implementations of <see cref="ICalendarPeriod"/>.</remarks>
public sealed class DefinedPeriod<T> : ICalendarPeriod, IEquatable<DefinedPeriod<T>>, IComparable<DefinedPeriod<T>>, IFormattable
    where T : struct
{
    private readonly CustomPeriod bounds;

    public PeriodDefinition<T> Definition { get; }
    public T Value { get; }

    internal DefinedPeriod(PeriodDefinition<T> definition, T value, CustomPeriod bounds)
    {
        Definition = definition;
        Value = value;
        this.bounds = bounds;
    }

    public DateOnly StartDate => bounds.StartDate;
    public DateOnly EndDateExclusive => bounds.EndDateExclusive;
    public int Days => bounds.Days;
    public DateOnly FirstDate => bounds.FirstDate;
    public DateOnly LastDate => bounds.LastDate;
    public DateTime LowerBound => bounds.LowerBound;
    public DateTime UpperBound => bounds.UpperBound;

    public bool Contains(DateOnly date) => bounds.Contains(date);
    public bool Contains(ICalendarPeriod other) => bounds.Contains(other);
    public bool StrictlyContains(ICalendarPeriod other) => bounds.StrictlyContains(other);
    public bool ContainedBy(ICalendarPeriod other) => bounds.ContainedBy(other);
    public bool StrictlyContainedBy(ICalendarPeriod other) => bounds.StrictlyContainedBy(other);
    public bool Overlaps(ICalendarPeriod other) => bounds.Overlaps(other);
    public bool StrictlyOverlaps(ICalendarPeriod other) => bounds.StrictlyOverlaps(other);
    public bool Meets(ICalendarPeriod other) => bounds.Meets(other);
    public bool Precedes(ICalendarPeriod other) => bounds.Precedes(other);
    public bool Succeeds(ICalendarPeriod other) => bounds.Succeeds(other);
    public bool ImmediatelyPrecedes(ICalendarPeriod other) => bounds.ImmediatelyPrecedes(other);
    public bool ImmediatelySucceeds(ICalendarPeriod other) => bounds.ImmediatelySucceeds(other);
    public bool StartsTogether(ICalendarPeriod other) => bounds.StartsTogether(other);
    public bool EndsTogether(ICalendarPeriod other) => bounds.EndsTogether(other);

    public ICalendarPeriod? Intersect(ICalendarPeriod other) => bounds.Intersect(other);
    public ICalendarPeriod Span(ICalendarPeriod other) => bounds.Span(other);
    public ICalendarPeriod? LeftDifference(ICalendarPeriod other) => bounds.LeftDifference(other);
    public ICalendarPeriod? RightDifference(ICalendarPeriod other) => bounds.RightDifference(other);
    public int Gap(ICalendarPeriod other) => bounds.Gap(other);

    public bool Equals(DefinedPeriod<T>? other) => bounds.Equals(other);
    public bool Equals(ICalendarPeriod? other) => bounds.Equals(other);
    public override bool Equals(object? obj) => obj is ICalendarPeriod other && Equals(other);
    public override int GetHashCode() => bounds.GetHashCode();

    public static bool operator ==(DefinedPeriod<T>? left, DefinedPeriod<T>? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(DefinedPeriod<T>? left, DefinedPeriod<T>? right) => !(left == right);

    /// <summary>Compares periods by inclusive start date, then exclusive end date.</summary>
    public int CompareTo(DefinedPeriod<T>? other)
    {
        if (other is null)
            return 1;
        var startComparison = StartDate.CompareTo(other.StartDate);
        return startComparison != 0 ? startComparison : EndDateExclusive.CompareTo(other.EndDateExclusive);
    }

    public override string ToString() => ToString(null, null);

    /// <summary>Formats the period using its definition's default format or an explicit format.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider = null)
        => Definition.Format(Value, format, formatProvider);
}
