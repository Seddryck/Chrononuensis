namespace Chrononuensis;

/// <summary>
/// Represents a non-empty, half-open range of instants at tick precision.
/// Both bounds are normalized to UTC, and equality is based on those bounds.
/// </summary>
public sealed record InstantPeriod : IComparable<InstantPeriod>
{
    /// <summary>Gets the inclusive start instant in UTC.</summary>
    public DateTimeOffset Start { get; }

    /// <summary>Gets the exclusive end instant in UTC.</summary>
    public DateTimeOffset EndExclusive { get; }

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

    /// <summary>Determines whether an instant is within the half-open bounds.</summary>
    public bool Contains(DateTimeOffset instant) => Start <= instant && instant < EndExclusive;

    /// <summary>Determines whether a UTC date-time is within the half-open bounds.</summary>
    public bool Contains(DateTime instant) => Contains(RequireUtc(instant, nameof(instant)));

    /// <summary>Determines whether this period fully contains another period.</summary>
    public bool Contains(InstantPeriod other) => Start <= other.Start && EndExclusive >= other.EndExclusive;

    /// <summary>Determines whether two periods share any instants.</summary>
    public bool Overlaps(InstantPeriod other) => Start < other.EndExclusive && EndExclusive > other.Start;

    /// <summary>Determines whether two periods are adjacent without overlapping.</summary>
    public bool Meets(InstantPeriod other) => EndExclusive == other.Start || other.EndExclusive == Start;

    /// <summary>Determines whether this period ends on or before the other period starts.</summary>
    public bool Precedes(InstantPeriod other) => EndExclusive <= other.Start;

    /// <summary>Determines whether this period starts on or after the other period ends.</summary>
    public bool Succeeds(InstantPeriod other) => Start >= other.EndExclusive;

    /// <summary>Orders periods by their start instant, then by their exclusive end instant.</summary>
    public int CompareTo(InstantPeriod? other)
    {
        if (other is null)
            return 1;

        var startComparison = Start.CompareTo(other.Start);
        return startComparison != 0 ? startComparison : EndExclusive.CompareTo(other.EndExclusive);
    }
}
