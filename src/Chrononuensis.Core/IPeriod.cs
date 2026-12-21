namespace Chrononuensis;

/// <summary>
/// Represents a non-empty range of whole dates using canonical half-open bounds.
/// Equality is based on <see cref="StartDate"/> and <see cref="EndDateExclusive"/>,
/// regardless of the concrete implementation.
/// </summary>
/// <remarks>
/// A period contains every date <c>d</c> for which
/// <c>StartDate &lt;= d &lt; EndDateExclusive</c>. Empty periods are not supported.
/// </remarks>
public interface IPeriod : IEquatable<IPeriod>
{
    /// <summary>Gets the inclusive start date of the period.</summary>
    DateOnly StartDate { get; }

    /// <summary>Gets the exclusive end date of the period.</summary>
    DateOnly EndDateExclusive { get; }

    /// <summary>Gets the total number of dates within the period.</summary>
    int Days { get; }

    /// <summary>Gets the inclusive start date. This compatibility alias is equivalent to <see cref="StartDate"/>.</summary>
    DateOnly FirstDate { get; }

    /// <summary>Gets the inclusive final date. This compatibility value is the day before <see cref="EndDateExclusive"/>.</summary>
    DateOnly LastDate { get; }

    /// <summary>Gets the start date as a midnight <see cref="DateTime"/> compatibility value.</summary>
    DateTime LowerBound { get; }

    /// <summary>Gets the exclusive end date as a midnight <see cref="DateTime"/> compatibility value.</summary>
    DateTime UpperBound { get; }

    /// <summary>Determines whether the date belongs to the half-open period.</summary>
    bool Contains(DateOnly date) => this.GetBounds().Contains(date);

    /// <summary>Determines whether this period includes every date of the other period.</summary>
    bool Contains(IPeriod other);

    /// <summary>Determines whether this period contains the other and their bounds differ.</summary>
    bool StrictlyContains(IPeriod other) => this.GetBounds().StrictlyContains(other.GetBounds());

    /// <summary>Determines whether the other period contains this period.</summary>
    bool ContainedBy(IPeriod other) => other.GetBounds().Contains(this.GetBounds());

    /// <summary>Determines whether the other period properly contains this period.</summary>
    bool StrictlyContainedBy(IPeriod other) => other.GetBounds().StrictlyContains(this.GetBounds());

    /// <summary>Determines whether the periods share any dates.</summary>
    bool Overlaps(IPeriod other);

    /// <summary>Determines whether the periods overlap and neither contains the other.</summary>
    bool StrictlyOverlaps(IPeriod other) => this.GetBounds().StrictlyOverlaps(other.GetBounds());

    /// <summary>Determines whether either period immediately precedes the other.</summary>
    bool Meets(IPeriod other);

    /// <summary>Determines whether this period ends on or before the other's start.</summary>
    bool Precedes(IPeriod other);

    /// <summary>Determines whether this period starts on or after the other's end.</summary>
    bool Succeeds(IPeriod other);

    /// <summary>Determines whether this period's exclusive end equals the other's start.</summary>
    bool ImmediatelyPrecedes(IPeriod other) => this.GetBounds().ImmediatelyPrecedes(other.GetBounds());

    /// <summary>Determines whether this period's start equals the other's exclusive end.</summary>
    bool ImmediatelySucceeds(IPeriod other) => this.GetBounds().ImmediatelySucceeds(other.GetBounds());

    /// <summary>Determines whether the periods have the same inclusive start.</summary>
    bool StartsTogether(IPeriod other) => this.GetBounds().StartsTogether(other.GetBounds());

    /// <summary>Determines whether the periods have the same exclusive end.</summary>
    bool EndsTogether(IPeriod other) => this.GetBounds().EndsTogether(other.GetBounds());

    /// <summary>Returns the shared dates, or null when the periods do not overlap.</summary>
    IPeriod? Intersect(IPeriod other);

    /// <summary>Returns the smallest period enclosing both operands.</summary>
    IPeriod Span(IPeriod other);

    /// <summary>Returns the portion of this period before the other starts, or null if absent.</summary>
    IPeriod? LeftDifference(IPeriod other) => this.GetBounds().LeftDifference(other.GetBounds()).ToPeriod();

    /// <summary>Returns the portion of this period after the other ends, or null if absent.</summary>
    IPeriod? RightDifference(IPeriod other) => this.GetBounds().RightDifference(other.GetBounds()).ToPeriod();

    /// <summary>Returns the number of dates between the periods, or zero when adjacent or overlapping.</summary>
    int Gap(IPeriod other);
}
