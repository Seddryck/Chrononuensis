namespace Chrononuensis;

/// <summary>Shared half-open interval algebra for ordered, non-empty ranges.</summary>
internal readonly struct PeriodBounds<T> where T : IComparable<T>
{
    public T Start { get; }
    public T EndExclusive { get; }

    public PeriodBounds(T start, T endExclusive)
    {
        if (start.CompareTo(endExclusive) >= 0)
            throw new ArgumentOutOfRangeException(nameof(endExclusive), "Period bounds must describe a non-empty range.");

        Start = start;
        EndExclusive = endExclusive;
    }

    public bool Contains(T point) => Start.CompareTo(point) <= 0 && point.CompareTo(EndExclusive) < 0;

    public bool Contains(PeriodBounds<T> other) =>
        Start.CompareTo(other.Start) <= 0 && EndExclusive.CompareTo(other.EndExclusive) >= 0;

    public bool StrictlyContains(PeriodBounds<T> other) =>
        Contains(other) && !(StartsTogether(other) && EndsTogether(other));

    public bool Overlaps(PeriodBounds<T> other) =>
        Start.CompareTo(other.EndExclusive) < 0 && EndExclusive.CompareTo(other.Start) > 0;

    public bool StrictlyOverlaps(PeriodBounds<T> other) =>
        Overlaps(other) && !Contains(other) && !other.Contains(this);

    public bool Precedes(PeriodBounds<T> other) => EndExclusive.CompareTo(other.Start) <= 0;
    public bool Succeeds(PeriodBounds<T> other) => other.Precedes(this);
    public bool ImmediatelyPrecedes(PeriodBounds<T> other) => EndExclusive.CompareTo(other.Start) == 0;
    public bool ImmediatelySucceeds(PeriodBounds<T> other) => other.ImmediatelyPrecedes(this);
    public bool Meets(PeriodBounds<T> other) => ImmediatelyPrecedes(other) || ImmediatelySucceeds(other);
    public bool StartsTogether(PeriodBounds<T> other) => Start.CompareTo(other.Start) == 0;
    public bool EndsTogether(PeriodBounds<T> other) => EndExclusive.CompareTo(other.EndExclusive) == 0;

    public PeriodBounds<T>? Intersect(PeriodBounds<T> other) =>
        NonEmpty(Max(Start, other.Start), Min(EndExclusive, other.EndExclusive));

    public PeriodBounds<T> Span(PeriodBounds<T> other) =>
        new(Min(Start, other.Start), Max(EndExclusive, other.EndExclusive));

    public PeriodBounds<T>? LeftDifference(PeriodBounds<T> other) =>
        NonEmpty(Start, Min(EndExclusive, other.Start));

    public PeriodBounds<T>? RightDifference(PeriodBounds<T> other) =>
        NonEmpty(Max(Start, other.EndExclusive), EndExclusive);

    public PeriodBounds<T>? Gap(PeriodBounds<T> other) =>
        Precedes(other) ? NonEmpty(EndExclusive, other.Start) : NonEmpty(other.EndExclusive, Start);

    private static PeriodBounds<T>? NonEmpty(T start, T endExclusive) =>
        start.CompareTo(endExclusive) < 0 ? new PeriodBounds<T>(start, endExclusive) : null;

    private static T Min(T left, T right) => left.CompareTo(right) <= 0 ? left : right;
    private static T Max(T left, T right) => left.CompareTo(right) >= 0 ? left : right;
}
