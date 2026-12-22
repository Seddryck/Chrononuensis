namespace Chrononuensis;

/// <summary>Represents a non-empty, half-open range of instants.</summary>
/// <remarks>Equality and elapsed time are based on the instants represented by the boundaries.</remarks>
public interface IInstantPeriod : IPeriod<DateTimeOffset>, IEquatable<IInstantPeriod>
{
    IPeriod<DateTimeOffset> IPeriod<DateTimeOffset>.CreatePeriod(DateTimeOffset start, DateTimeOffset endExclusive)
        => new InstantPeriod(start, endExclusive);

    bool IEquatable<IInstantPeriod>.Equals(IInstantPeriod? other)
        => ((IPeriod<DateTimeOffset>)this).Equals(other);

    /// <summary>Gets the elapsed time between the two instants.</summary>
    TimeSpan Duration => EndExclusive - Start;

    /// <summary>Returns the shared instants, or null when the periods do not overlap.</summary>
    IInstantPeriod? Intersect(IInstantPeriod other)
        => (IInstantPeriod?)((IPeriod<DateTimeOffset>)this).Intersect(other);

    /// <summary>Returns the smallest instant period enclosing both operands.</summary>
    IInstantPeriod Span(IInstantPeriod other)
        => (IInstantPeriod)((IPeriod<DateTimeOffset>)this).Span(other);

    /// <summary>Returns the portion of this period before the other starts, or null if absent.</summary>
    IInstantPeriod? LeftDifference(IInstantPeriod other)
        => (IInstantPeriod?)((IPeriod<DateTimeOffset>)this).LeftDifference(other);

    /// <summary>Returns the portion of this period after the other ends, or null if absent.</summary>
    IInstantPeriod? RightDifference(IInstantPeriod other)
        => (IInstantPeriod?)((IPeriod<DateTimeOffset>)this).RightDifference(other);

    /// <summary>Returns the elapsed time between periods, or zero when adjacent or overlapping.</summary>
    TimeSpan Gap(IInstantPeriod other)
    {
        var bounds = new PeriodBounds<DateTimeOffset>(Start, EndExclusive);
        var otherBounds = new PeriodBounds<DateTimeOffset>(other.Start, other.EndExclusive);
        return bounds.Gap(otherBounds) is { } gap ? gap.EndExclusive - gap.Start : TimeSpan.Zero;
    }
}
