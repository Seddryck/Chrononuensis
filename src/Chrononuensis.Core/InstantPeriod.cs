namespace Chrononuensis;

/// <summary>
/// Represents a non-empty, half-open range of instants at tick precision.
/// Both bounds are normalized to UTC, and equality is based on those bounds.
/// </summary>
public sealed record InstantPeriod : IPeriod<DateTimeOffset>, IComparable<InstantPeriod>
{
    /// <summary>Gets the inclusive start instant in UTC.</summary>
    public DateTimeOffset Start { get; }

    /// <summary>Gets the exclusive end instant in UTC.</summary>
    public DateTimeOffset EndExclusive { get; }

    IPeriod<DateTimeOffset> IPeriod<DateTimeOffset>.CreatePeriod(DateTimeOffset start, DateTimeOffset endExclusive)
        => new InstantPeriod(start, endExclusive);

    /// <summary>Gets the elapsed time between the two instants.</summary>
    public TimeSpan Duration => EndExclusive - Start;

    /// <summary>Creates a period from endpoints with explicit offsets.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The end instant is on or before the start instant.</exception>
    public InstantPeriod(DateTimeOffset start, DateTimeOffset endExclusive)
    {
        if (endExclusive <= start)
            throw new ArgumentOutOfRangeException(nameof(endExclusive), endExclusive,
                "The exclusive end instant must be after the start instant.");

        Start = start.ToUniversalTime();
        EndExclusive = endExclusive.ToUniversalTime();
    }

    /// <summary>Creates a period from UTC date-times. Local and unspecified date-times are rejected.</summary>
    public InstantPeriod(DateTime start, DateTime endExclusive)
        : this(RequireUtc(start, nameof(start)), RequireUtc(endExclusive, nameof(endExclusive))) { }

    /// <summary>Creates a period with a UTC start date-time and an explicitly offset end.</summary>
    public InstantPeriod(DateTime start, DateTimeOffset endExclusive)
        : this(RequireUtc(start, nameof(start)), endExclusive) { }

    /// <summary>Creates a period with an explicitly offset start and a UTC end date-time.</summary>
    public InstantPeriod(DateTimeOffset start, DateTime endExclusive)
        : this(start, RequireUtc(endExclusive, nameof(endExclusive))) { }

    private static DateTimeOffset RequireUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("DateTime values must have UTC kind. Use DateTimeOffset to specify an offset.", parameterName);

        return new DateTimeOffset(value);
    }

    private PeriodBounds<DateTimeOffset> Bounds => new(Start, EndExclusive);

    /// <summary>Determines whether an instant is within the half-open bounds.</summary>
    public bool Contains(DateTimeOffset instant) => Bounds.Contains(instant);

    /// <summary>Determines whether a UTC date-time is within the half-open bounds.</summary>
    public bool Contains(DateTime instant) => Contains(RequireUtc(instant, nameof(instant)));

    /// <summary>Determines whether this period fully contains another period.</summary>
    public bool Contains(InstantPeriod other) => Bounds.Contains(other.Bounds);

    /// <summary>Determines whether this period contains another with different bounds.</summary>
    public bool StrictlyContains(InstantPeriod other) => Bounds.StrictlyContains(other.Bounds);

    /// <summary>Determines whether the other period contains this period.</summary>
    public bool ContainedBy(InstantPeriod other) => other.Bounds.Contains(Bounds);

    /// <summary>Determines whether the other period properly contains this period.</summary>
    public bool StrictlyContainedBy(InstantPeriod other) => other.Bounds.StrictlyContains(Bounds);

    /// <summary>Determines whether two periods share any instants.</summary>
    public bool Overlaps(InstantPeriod other) => Bounds.Overlaps(other.Bounds);

    /// <summary>Determines whether the periods overlap and neither contains the other.</summary>
    public bool StrictlyOverlaps(InstantPeriod other) => Bounds.StrictlyOverlaps(other.Bounds);

    /// <summary>Determines whether two periods are adjacent without overlapping.</summary>
    public bool Meets(InstantPeriod other) => Bounds.Meets(other.Bounds);

    /// <summary>Determines whether this period ends on or before the other period starts.</summary>
    public bool Precedes(InstantPeriod other) => Bounds.Precedes(other.Bounds);

    /// <summary>Determines whether this period starts on or after the other period ends.</summary>
    public bool Succeeds(InstantPeriod other) => Bounds.Succeeds(other.Bounds);

    /// <summary>Determines whether this period's exclusive end equals the other's start.</summary>
    public bool ImmediatelyPrecedes(InstantPeriod other) => Bounds.ImmediatelyPrecedes(other.Bounds);

    /// <summary>Determines whether this period's start equals the other's exclusive end.</summary>
    public bool ImmediatelySucceeds(InstantPeriod other) => Bounds.ImmediatelySucceeds(other.Bounds);

    /// <summary>Determines whether the periods have the same inclusive start.</summary>
    public bool StartsTogether(InstantPeriod other) => Bounds.StartsTogether(other.Bounds);

    /// <summary>Determines whether the periods have the same exclusive end.</summary>
    public bool EndsTogether(InstantPeriod other) => Bounds.EndsTogether(other.Bounds);

    /// <summary>Returns the shared instants, or null when the periods do not overlap.</summary>
    public InstantPeriod? Intersect(InstantPeriod other) => ToPeriod(Bounds.Intersect(other.Bounds));

    /// <summary>Returns the smallest period enclosing both operands.</summary>
    public InstantPeriod Span(InstantPeriod other)
    {
        var span = Bounds.Span(other.Bounds);
        return new InstantPeriod(span.Start, span.EndExclusive);
    }

    /// <summary>Returns the portion of this period before the other starts, or null if absent.</summary>
    public InstantPeriod? LeftDifference(InstantPeriod other) => ToPeriod(Bounds.LeftDifference(other.Bounds));

    /// <summary>Returns the portion of this period after the other ends, or null if absent.</summary>
    public InstantPeriod? RightDifference(InstantPeriod other) => ToPeriod(Bounds.RightDifference(other.Bounds));

    /// <summary>Returns the elapsed time between periods, or zero when adjacent or overlapping.</summary>
    public TimeSpan Gap(InstantPeriod other) =>
        Bounds.Gap(other.Bounds) is { } gap ? gap.EndExclusive - gap.Start : TimeSpan.Zero;

    private static InstantPeriod? ToPeriod(PeriodBounds<DateTimeOffset>? bounds) =>
        bounds is { } range ? new InstantPeriod(range.Start, range.EndExclusive) : null;

    /// <summary>Orders periods by their start instant, then by their exclusive end instant.</summary>
    public int CompareTo(InstantPeriod? other)
    {
        if (other is null)
            return 1;

        var startComparison = Start.CompareTo(other.Start);
        return startComparison != 0 ? startComparison : EndExclusive.CompareTo(other.EndExclusive);
    }
}
