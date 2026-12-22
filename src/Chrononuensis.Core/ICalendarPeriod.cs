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
public interface ICalendarPeriod : IPeriod<DateOnly>, IEquatable<ICalendarPeriod>
{
    /// <summary>Gets the inclusive start date of the period.</summary>
    DateOnly StartDate { get; }

    /// <summary>Gets the exclusive end date of the period.</summary>
    DateOnly EndDateExclusive { get; }

    DateOnly IPeriod<DateOnly>.Start => StartDate;
    DateOnly IPeriod<DateOnly>.EndExclusive => EndDateExclusive;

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
    bool IPeriod<DateOnly>.Contains(DateOnly date) => this.GetBounds().Contains(date);

    /// <summary>Determines whether this period includes every date of the other period.</summary>
    bool Contains(ICalendarPeriod other);

    /// <summary>Determines whether this period contains the other and their bounds differ.</summary>
    bool StrictlyContains(ICalendarPeriod other) => this.GetBounds().StrictlyContains(other.GetBounds());

    /// <summary>Determines whether the other period contains this period.</summary>
    bool ContainedBy(ICalendarPeriod other) => other.GetBounds().Contains(this.GetBounds());

    /// <summary>Determines whether the other period properly contains this period.</summary>
    bool StrictlyContainedBy(ICalendarPeriod other) => other.GetBounds().StrictlyContains(this.GetBounds());

    /// <summary>Determines whether the periods share any dates.</summary>
    bool Overlaps(ICalendarPeriod other);

    /// <summary>Determines whether the periods overlap and neither contains the other.</summary>
    bool StrictlyOverlaps(ICalendarPeriod other) => this.GetBounds().StrictlyOverlaps(other.GetBounds());

    /// <summary>Determines whether either period immediately precedes the other.</summary>
    bool Meets(ICalendarPeriod other);

    /// <summary>Determines whether this period ends on or before the other's start.</summary>
    bool Precedes(ICalendarPeriod other);

    /// <summary>Determines whether this period starts on or after the other's end.</summary>
    bool Succeeds(ICalendarPeriod other);

    /// <summary>Determines whether this period's exclusive end equals the other's start.</summary>
    bool ImmediatelyPrecedes(ICalendarPeriod other) => this.GetBounds().ImmediatelyPrecedes(other.GetBounds());

    /// <summary>Determines whether this period's start equals the other's exclusive end.</summary>
    bool ImmediatelySucceeds(ICalendarPeriod other) => this.GetBounds().ImmediatelySucceeds(other.GetBounds());

    /// <summary>Determines whether the periods have the same inclusive start.</summary>
    bool StartsTogether(ICalendarPeriod other) => this.GetBounds().StartsTogether(other.GetBounds());

    /// <summary>Determines whether the periods have the same exclusive end.</summary>
    bool EndsTogether(ICalendarPeriod other) => this.GetBounds().EndsTogether(other.GetBounds());

    /// <summary>Returns the shared dates, or null when the periods do not overlap.</summary>
    ICalendarPeriod? Intersect(ICalendarPeriod other);

    /// <summary>Returns the smallest period enclosing both operands.</summary>
    ICalendarPeriod Span(ICalendarPeriod other);

    /// <summary>Returns the portion of this period before the other starts, or null if absent.</summary>
    ICalendarPeriod? LeftDifference(ICalendarPeriod other) => this.GetBounds().LeftDifference(other.GetBounds()).ToPeriod();

    /// <summary>Returns the portion of this period after the other ends, or null if absent.</summary>
    ICalendarPeriod? RightDifference(ICalendarPeriod other) => this.GetBounds().RightDifference(other.GetBounds()).ToPeriod();

    /// <summary>Returns the number of dates between the periods, or zero when adjacent or overlapping.</summary>
    int Gap(ICalendarPeriod other);
}
