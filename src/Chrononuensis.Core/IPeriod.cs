namespace Chrononuensis;

/// <summary>Represents a non-empty period with inclusive start and exclusive end boundaries.</summary>
/// <remarks>Use the typed period interface to access boundaries in their own temporal domain.</remarks>
public interface IPeriod
{
}

/// <summary>Represents a non-empty half-open range of comparable temporal values.</summary>
/// <typeparam name="T">The type of either boundary and of values within the period.</typeparam>
public interface IPeriod<T> : IPeriod, IEquatable<IPeriod<T>> where T : IComparable<T>
{
    /// <summary>Gets the inclusive start boundary.</summary>
    T Start { get; }

    /// <summary>Gets the exclusive end boundary.</summary>
    T EndExclusive { get; }

    private PeriodBounds<T> Bounds => new(Start, EndExclusive);

    /// <summary>Creates a period in the same temporal domain using the supplied canonical bounds.</summary>
    protected IPeriod<T> CreatePeriod(T start, T endExclusive);

    /// <inheritdoc/>
    bool IEquatable<IPeriod<T>>.Equals(IPeriod<T>? other)
        => other is not null && Start.CompareTo(other.Start) == 0 && EndExclusive.CompareTo(other.EndExclusive) == 0;

    /// <summary>Determines whether the value is within the half-open boundaries.</summary>
    bool Contains(T value) => Bounds.Contains(value);

    /// <summary>Determines whether this period fully contains the other period.</summary>
    bool Contains(IPeriod<T> other) => Bounds.Contains(other.Bounds);

    /// <summary>Determines whether this period contains the other and their bounds differ.</summary>
    bool StrictlyContains(IPeriod<T> other) => Bounds.StrictlyContains(other.Bounds);

    /// <summary>Determines whether the other period contains this period.</summary>
    bool ContainedBy(IPeriod<T> other) => other.Bounds.Contains(Bounds);

    /// <summary>Determines whether the other period properly contains this period.</summary>
    bool StrictlyContainedBy(IPeriod<T> other) => other.Bounds.StrictlyContains(Bounds);

    /// <summary>Determines whether the periods share any values.</summary>
    bool Overlaps(IPeriod<T> other) => Bounds.Overlaps(other.Bounds);

    /// <summary>Determines whether the periods overlap and neither contains the other.</summary>
    bool StrictlyOverlaps(IPeriod<T> other) => Bounds.StrictlyOverlaps(other.Bounds);

    /// <summary>Determines whether the periods are adjacent.</summary>
    bool Meets(IPeriod<T> other) => Bounds.Meets(other.Bounds);

    /// <summary>Determines whether this period ends on or before the other's start.</summary>
    bool Precedes(IPeriod<T> other) => Bounds.Precedes(other.Bounds);

    /// <summary>Determines whether this period starts on or after the other's end.</summary>
    bool Succeeds(IPeriod<T> other) => Bounds.Succeeds(other.Bounds);

    /// <summary>Determines whether this period's exclusive end equals the other's start.</summary>
    bool ImmediatelyPrecedes(IPeriod<T> other) => Bounds.ImmediatelyPrecedes(other.Bounds);

    /// <summary>Determines whether this period's start equals the other's exclusive end.</summary>
    bool ImmediatelySucceeds(IPeriod<T> other) => Bounds.ImmediatelySucceeds(other.Bounds);

    /// <summary>Determines whether the periods have the same inclusive start.</summary>
    bool StartsTogether(IPeriod<T> other) => Bounds.StartsTogether(other.Bounds);

    /// <summary>Determines whether the periods have the same exclusive end.</summary>
    bool EndsTogether(IPeriod<T> other) => Bounds.EndsTogether(other.Bounds);

    /// <summary>Returns the shared values, or null when the periods do not overlap.</summary>
    IPeriod<T>? Intersect(IPeriod<T> other) => ToPeriod(Bounds.Intersect(other.Bounds));

    /// <summary>Returns the smallest period enclosing both operands.</summary>
    IPeriod<T> Span(IPeriod<T> other)
    {
        var span = Bounds.Span(other.Bounds);
        return CreatePeriod(span.Start, span.EndExclusive);
    }

    /// <summary>Returns the portion of this period before the other starts, or null if absent.</summary>
    IPeriod<T>? LeftDifference(IPeriod<T> other) => ToPeriod(Bounds.LeftDifference(other.Bounds));

    /// <summary>Returns the portion of this period after the other ends, or null if absent.</summary>
    IPeriod<T>? RightDifference(IPeriod<T> other) => ToPeriod(Bounds.RightDifference(other.Bounds));

    private IPeriod<T>? ToPeriod(PeriodBounds<T>? bounds)
        => bounds is { } range ? CreatePeriod(range.Start, range.EndExclusive) : null;
}
