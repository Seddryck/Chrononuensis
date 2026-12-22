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

    IPeriod<DateOnly> IPeriod<DateOnly>.CreatePeriod(DateOnly start, DateOnly endExclusive)
        => new CustomPeriod(start, endExclusive);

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
