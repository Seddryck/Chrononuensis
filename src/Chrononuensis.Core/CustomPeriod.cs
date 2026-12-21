namespace Chrononuensis;

/// <summary>
/// Represents a custom, non-empty date period using canonical half-open bounds.
/// </summary>
public readonly struct CustomPeriod : IPeriod
{
    public DateOnly StartDate { get; }

    public DateOnly EndDateExclusive { get; }

    /// <summary>Creates the period <c>[startDate, endDateExclusive)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="endDateExclusive"/> is on or before <paramref name="startDate"/>.
    /// Empty and reversed periods are not supported.
    /// </exception>
    public CustomPeriod(DateOnly startDate, DateOnly endDateExclusive)
    {
        if (endDateExclusive <= startDate)
            throw new ArgumentOutOfRangeException(nameof(endDateExclusive), endDateExclusive,
                $"Invalid period: exclusive end date ({endDateExclusive}) must be after start date ({startDate}).");

        StartDate = startDate;
        EndDateExclusive = endDateExclusive;
    }

    /// <summary>Creates a period from inclusive display dates.</summary>
    /// <remarks>
    /// Prefer the constructor when half-open bounds are already available. An inclusive final date of
    /// <see cref="DateOnly.MaxValue"/> cannot be represented by a <see cref="DateOnly"/> exclusive end.
    /// </remarks>
    public static CustomPeriod FromInclusiveDates(DateOnly firstDate, DateOnly lastDate)
    {
        if (lastDate < firstDate)
            throw new ArgumentOutOfRangeException(nameof(lastDate), lastDate,
                $"Invalid period: last date ({lastDate}) must be on or after first date ({firstDate}).");
        if (lastDate == DateOnly.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(lastDate), lastDate,
                "An inclusive final date of DateOnly.MaxValue has no representable exclusive end date.");

        return new CustomPeriod(firstDate, lastDate.AddDays(1));
    }

    public int Days => EndDateExclusive.DayNumber - StartDate.DayNumber;
    public DateOnly FirstDate => StartDate;
    public DateOnly LastDate => EndDateExclusive.AddDays(-1);
    public DateTime LowerBound => StartDate.ToDateTime(TimeOnly.MinValue);
    public DateTime UpperBound => EndDateExclusive.ToDateTime(TimeOnly.MinValue);

    private PeriodBounds<DateOnly> Bounds => new(StartDate, EndDateExclusive);

    /// <inheritdoc/>
    public bool Contains(DateOnly date) => Bounds.Contains(date);
    /// <inheritdoc/>
    public bool Contains(IPeriod other) => Bounds.Contains(other.GetBounds());
    /// <inheritdoc/>
    public bool StrictlyContains(IPeriod other) => Bounds.StrictlyContains(other.GetBounds());
    /// <inheritdoc/>
    public bool ContainedBy(IPeriod other) => other.GetBounds().Contains(Bounds);
    /// <inheritdoc/>
    public bool StrictlyContainedBy(IPeriod other) => other.GetBounds().StrictlyContains(Bounds);
    /// <inheritdoc/>
    public bool Overlaps(IPeriod other) => Bounds.Overlaps(other.GetBounds());
    /// <inheritdoc/>
    public bool StrictlyOverlaps(IPeriod other) => Bounds.StrictlyOverlaps(other.GetBounds());
    /// <inheritdoc/>
    public bool Meets(IPeriod other) => Bounds.Meets(other.GetBounds());
    /// <inheritdoc/>
    public bool Precedes(IPeriod other) => Bounds.Precedes(other.GetBounds());
    /// <inheritdoc/>
    public bool Succeeds(IPeriod other) => Bounds.Succeeds(other.GetBounds());
    /// <inheritdoc/>
    public bool ImmediatelyPrecedes(IPeriod other) => Bounds.ImmediatelyPrecedes(other.GetBounds());
    /// <inheritdoc/>
    public bool ImmediatelySucceeds(IPeriod other) => Bounds.ImmediatelySucceeds(other.GetBounds());
    /// <inheritdoc/>
    public bool StartsTogether(IPeriod other) => Bounds.StartsTogether(other.GetBounds());
    /// <inheritdoc/>
    public bool EndsTogether(IPeriod other) => Bounds.EndsTogether(other.GetBounds());

    /// <inheritdoc/>
    public IPeriod? Intersect(IPeriod other) => Bounds.Intersect(other.GetBounds()).ToPeriod();
    /// <inheritdoc/>
    public IPeriod Span(IPeriod other) => Bounds.Span(other.GetBounds()).ToPeriod();
    /// <inheritdoc/>
    public IPeriod? LeftDifference(IPeriod other) => Bounds.LeftDifference(other.GetBounds()).ToPeriod();
    /// <inheritdoc/>
    public IPeriod? RightDifference(IPeriod other) => Bounds.RightDifference(other.GetBounds()).ToPeriod();
    /// <inheritdoc/>
    public int Gap(IPeriod other) => Bounds.Gap(other.GetBounds()).Days();

    public override string ToString() => $"Custom period: [{StartDate}, {EndDateExclusive})";

    public bool Equals(IPeriod? other)
        => other is not null
            && StartDate == other.StartDate
            && EndDateExclusive == other.EndDateExclusive;

    public override bool Equals(object? obj) => obj is IPeriod other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(StartDate, EndDateExclusive);

    public static bool operator <(CustomPeriod left, CustomPeriod right) => left.Precedes(right);
    public static bool operator >(CustomPeriod left, CustomPeriod right) => left.Succeeds(right);
    public static bool operator <(CustomPeriod left, IPeriod right) => left.Precedes(right);
    public static bool operator >(CustomPeriod left, IPeriod right) => left.Succeeds(right);
    public static bool operator <(IPeriod left, CustomPeriod right) => left.Precedes(right);
    public static bool operator >(IPeriod left, CustomPeriod right) => left.Succeeds(right);

    private static bool IsLessThanOrEqual(IPeriod left, IPeriod right)
        => left.StartDate <= right.StartDate && left.EndDateExclusive <= right.EndDateExclusive;

    private static bool IsGreaterThanOrEqual(IPeriod left, IPeriod right)
        => left.StartDate >= right.StartDate && left.EndDateExclusive >= right.EndDateExclusive;

    public static bool operator <=(CustomPeriod left, CustomPeriod right) => IsLessThanOrEqual(left, right);
    public static bool operator >=(CustomPeriod left, CustomPeriod right) => IsGreaterThanOrEqual(left, right);
    public static bool operator <=(CustomPeriod left, IPeriod right) => IsLessThanOrEqual(left, right);
    public static bool operator >=(CustomPeriod left, IPeriod right) => IsGreaterThanOrEqual(left, right);
    public static bool operator <=(IPeriod left, CustomPeriod right) => IsLessThanOrEqual(left, right);
    public static bool operator >=(IPeriod left, CustomPeriod right) => IsGreaterThanOrEqual(left, right);

    public static bool operator ==(CustomPeriod left, CustomPeriod right) => left.Equals(right);
    public static bool operator !=(CustomPeriod left, CustomPeriod right) => !left.Equals(right);
    public static bool operator ==(CustomPeriod left, IPeriod right) => left.Equals(right);
    public static bool operator !=(CustomPeriod left, IPeriod right) => !left.Equals(right);
    public static bool operator ==(IPeriod left, CustomPeriod right) => right.Equals(left);
    public static bool operator !=(IPeriod left, CustomPeriod right) => !right.Equals(left);
}
