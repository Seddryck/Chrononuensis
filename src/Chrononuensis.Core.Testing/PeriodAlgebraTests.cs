using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodAlgebraTests
{
    private static readonly DateOnly DateOrigin = new(2024, 2, 27);
    private static readonly DateTimeOffset InstantOrigin = new(2025, 1, 15, 8, 30, 0, TimeSpan.Zero);

    public static IEnumerable<TestCaseData> NonEmptyRangePairs()
    {
        for (var startA = 0; startA < 5; startA++)
        for (var endA = startA + 1; endA <= 5; endA++)
        for (var startB = 0; startB < 5; startB++)
        for (var endB = startB + 1; endB <= 5; endB++)
            yield return new TestCaseData(startA, endA, startB, endB);
    }

    [TestCaseSource(nameof(NonEmptyRangePairs))]
    public void Relations_DateAndInstantPeriods_AgreeWithTruthTable(int startA, int endA, int startB, int endB)
    {
        ICalendarPeriod a = Dates(startA, endA);
        ICalendarPeriod b = Dates(startB, endB);
        var x = Instants(startA, endA);
        var y = Instants(startB, endB);

        var pointsA = Enumerable.Range(startA, endA - startA).ToHashSet();
        var pointsB = Enumerable.Range(startB, endB - startB).ToHashSet();
        var expected = new Dictionary<string, bool>
        {
            ["Equal"] = pointsA.SetEquals(pointsB),
            ["Contains"] = pointsA.IsSupersetOf(pointsB),
            ["StrictlyContains"] = pointsA.IsProperSupersetOf(pointsB),
            ["ContainedBy"] = pointsA.IsSubsetOf(pointsB),
            ["StrictlyContainedBy"] = pointsA.IsProperSubsetOf(pointsB),
            ["Overlaps"] = pointsA.Overlaps(pointsB),
            ["StrictlyOverlaps"] = pointsA.Overlaps(pointsB) && !pointsA.IsSubsetOf(pointsB) && !pointsA.IsSupersetOf(pointsB),
            ["Precedes"] = endA <= startB,
            ["Succeeds"] = startA >= endB,
            ["ImmediatelyPrecedes"] = endA == startB,
            ["ImmediatelySucceeds"] = startA == endB,
            ["Meets"] = endA == startB || startA == endB,
            ["StartsTogether"] = startA == startB,
            ["EndsTogether"] = endA == endB
        };
        var dates = new Dictionary<string, bool>
        {
            ["Equal"] = a.Equals(b),
            ["Contains"] = a.Contains(b),
            ["StrictlyContains"] = a.StrictlyContains(b),
            ["ContainedBy"] = a.ContainedBy(b),
            ["StrictlyContainedBy"] = a.StrictlyContainedBy(b),
            ["Overlaps"] = a.Overlaps(b),
            ["StrictlyOverlaps"] = a.StrictlyOverlaps(b),
            ["Precedes"] = a.Precedes(b),
            ["Succeeds"] = a.Succeeds(b),
            ["ImmediatelyPrecedes"] = a.ImmediatelyPrecedes(b),
            ["ImmediatelySucceeds"] = a.ImmediatelySucceeds(b),
            ["Meets"] = a.Meets(b),
            ["StartsTogether"] = a.StartsTogether(b),
            ["EndsTogether"] = a.EndsTogether(b)
        };
        var instants = new Dictionary<string, bool>
        {
            ["Equal"] = x.Equals(y),
            ["Contains"] = x.Contains(y),
            ["StrictlyContains"] = x.StrictlyContains(y),
            ["ContainedBy"] = x.ContainedBy(y),
            ["StrictlyContainedBy"] = x.StrictlyContainedBy(y),
            ["Overlaps"] = x.Overlaps(y),
            ["StrictlyOverlaps"] = x.StrictlyOverlaps(y),
            ["Precedes"] = x.Precedes(y),
            ["Succeeds"] = x.Succeeds(y),
            ["ImmediatelyPrecedes"] = x.ImmediatelyPrecedes(y),
            ["ImmediatelySucceeds"] = x.ImmediatelySucceeds(y),
            ["Meets"] = x.Meets(y),
            ["StartsTogether"] = x.StartsTogether(y),
            ["EndsTogether"] = x.EndsTogether(y)
        };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dates, Is.EqualTo(expected));
            Assert.That(instants, Is.EqualTo(expected));
            Assert.That(GenericRelations<DateOnly>(a, b), Is.EqualTo(expected));
            Assert.That(GenericRelations<DateTimeOffset>(x, y), Is.EqualTo(expected));
            Assert.That(a.Equals(b), Is.EqualTo(b.Equals(a)));
            Assert.That(a.Contains(b), Is.EqualTo(b.ContainedBy(a)));
            Assert.That(a.StrictlyContains(b), Is.EqualTo(b.StrictlyContainedBy(a)));
            Assert.That(a.Precedes(b), Is.EqualTo(b.Succeeds(a)));
            Assert.That(a.ImmediatelyPrecedes(b), Is.EqualTo(b.ImmediatelySucceeds(a)));
            Assert.That(a.Overlaps(b), Is.EqualTo(b.Overlaps(a)));
            Assert.That(a.StrictlyOverlaps(b), Is.EqualTo(b.StrictlyOverlaps(a)));
            Assert.That(a.Meets(b), Is.EqualTo(b.Meets(a)));
            Assert.That(a.StartsTogether(b), Is.EqualTo(b.StartsTogether(a)));
            Assert.That(a.EndsTogether(b), Is.EqualTo(b.EndsTogether(a)));
            Assert.That(x.Equals(y), Is.EqualTo(y.Equals(x)));
            Assert.That(x.Contains(y), Is.EqualTo(y.ContainedBy(x)));
            Assert.That(x.StrictlyContains(y), Is.EqualTo(y.StrictlyContainedBy(x)));
            Assert.That(x.Precedes(y), Is.EqualTo(y.Succeeds(x)));
            Assert.That(x.ImmediatelyPrecedes(y), Is.EqualTo(y.ImmediatelySucceeds(x)));
            Assert.That(x.Overlaps(y), Is.EqualTo(y.Overlaps(x)));
            Assert.That(x.StrictlyOverlaps(y), Is.EqualTo(y.StrictlyOverlaps(x)));
            Assert.That(x.Meets(y), Is.EqualTo(y.Meets(x)));
            Assert.That(x.StartsTogether(y), Is.EqualTo(y.StartsTogether(x)));
            Assert.That(x.EndsTogether(y), Is.EqualTo(y.EndsTogether(x)));
        }
    }

    private static Dictionary<string, bool> GenericRelations<T>(IPeriod<T> a, IPeriod<T> b)
        where T : IComparable<T>
        => new()
        {
            ["Equal"] = a.Equals(b),
            ["Contains"] = a.Contains(b),
            ["StrictlyContains"] = a.StrictlyContains(b),
            ["ContainedBy"] = a.ContainedBy(b),
            ["StrictlyContainedBy"] = a.StrictlyContainedBy(b),
            ["Overlaps"] = a.Overlaps(b),
            ["StrictlyOverlaps"] = a.StrictlyOverlaps(b),
            ["Precedes"] = a.Precedes(b),
            ["Succeeds"] = a.Succeeds(b),
            ["ImmediatelyPrecedes"] = a.ImmediatelyPrecedes(b),
            ["ImmediatelySucceeds"] = a.ImmediatelySucceeds(b),
            ["Meets"] = a.Meets(b),
            ["StartsTogether"] = a.StartsTogether(b),
            ["EndsTogether"] = a.EndsTogether(b)
        };

    [TestCaseSource(nameof(NonEmptyRangePairs))]
    public void SetOperations_DateAndInstantPeriods_PreserveSetAlgebra(int startA, int endA, int startB, int endB)
    {
        ICalendarPeriod a = Dates(startA, endA);
        ICalendarPeriod b = Dates(startB, endB);
        var x = Instants(startA, endA);
        var y = Instants(startB, endB);
        var pointsA = Enumerable.Range(startA, endA - startA).ToArray();
        var pointsB = Enumerable.Range(startB, endB - startB).ToArray();
        var shared = pointsA.Intersect(pointsB).ToArray();
        var left = pointsA.Except(pointsB).Where(point => point < startB).ToArray();
        var right = pointsA.Except(pointsB).Where(point => point >= endB).ToArray();
        var span = Enumerable.Range(Math.Min(startA, startB), Math.Max(endA, endB) - Math.Min(startA, startB)).ToArray();
        var gap = span.Except(pointsA.Union(pointsB)).Count();

        var dateIntersection = a.Intersect(b);
        var dateLeft = a.LeftDifference(b);
        var dateRight = a.RightDifference(b);
        var dateSpan = a.Span(b);
        var instantIntersection = x.Intersect(y);
        var instantLeft = x.LeftDifference(y);
        var instantRight = x.RightDifference(y);
        var instantSpan = x.Span(y);

        using (Assert.EnterMultipleScope())
        {
            IPeriod<DateOnly> genericDates = a;
            IPeriod<DateTimeOffset> genericInstants = x;
            Assert.That(genericDates.Intersect(b), Is.EqualTo(ExpectedDates(shared)));
            Assert.That(genericDates.LeftDifference(b), Is.EqualTo(ExpectedDates(left)));
            Assert.That(genericDates.RightDifference(b), Is.EqualTo(ExpectedDates(right)));
            Assert.That(genericDates.Span(b), Is.EqualTo(ExpectedDates(span)).And.TypeOf<CustomPeriod>());
            Assert.That(genericInstants.Intersect(y), Is.EqualTo(ExpectedInstants(shared)));
            Assert.That(genericInstants.LeftDifference(y), Is.EqualTo(ExpectedInstants(left)));
            Assert.That(genericInstants.RightDifference(y), Is.EqualTo(ExpectedInstants(right)));
            Assert.That(genericInstants.Span(y), Is.EqualTo(ExpectedInstants(span)).And.TypeOf<InstantPeriod>());
            IInstantPeriod instantDomain = x;
            Assert.That(instantDomain.Intersect(y), Is.EqualTo(ExpectedInstants(shared)));
            Assert.That(instantDomain.LeftDifference(y), Is.EqualTo(ExpectedInstants(left)));
            Assert.That(instantDomain.RightDifference(y), Is.EqualTo(ExpectedInstants(right)));
            Assert.That(instantDomain.Span(y), Is.EqualTo(ExpectedInstants(span)).And.TypeOf<InstantPeriod>());
            Assert.That(instantDomain.Gap(y), Is.EqualTo(TimeSpan.FromTicks(gap)));

            Assert.That(dateIntersection, Is.EqualTo(ExpectedDates(shared)));
            Assert.That(dateLeft, Is.EqualTo(ExpectedDates(left)));
            Assert.That(dateRight, Is.EqualTo(ExpectedDates(right)));
            Assert.That(dateSpan, Is.EqualTo(ExpectedDates(span)));
            Assert.That(dateIntersection, Is.EqualTo(b.Intersect(a)));
            Assert.That(dateSpan, Is.EqualTo(b.Span(a)));
            Assert.That(dateSpan.Contains(a) && dateSpan.Contains(b), Is.True);
            Assert.That(a.Gap(b), Is.EqualTo(gap));
            Assert.That(a.Gap(b), Is.EqualTo(b.Gap(a)));
            Assert.That(new[] { dateLeft, dateIntersection, dateRight }.SelectMany(DatePoints), Is.EqualTo(pointsA));

            Assert.That(instantIntersection, Is.EqualTo(ExpectedInstants(shared)));
            Assert.That(instantLeft, Is.EqualTo(ExpectedInstants(left)));
            Assert.That(instantRight, Is.EqualTo(ExpectedInstants(right)));
            Assert.That(instantSpan, Is.EqualTo(ExpectedInstants(span)));
            Assert.That(instantIntersection, Is.EqualTo(y.Intersect(x)));
            Assert.That(instantSpan, Is.EqualTo(y.Span(x)));
            Assert.That(instantSpan.Contains(x) && instantSpan.Contains(y), Is.True);
            Assert.That(x.Gap(y), Is.EqualTo(TimeSpan.FromTicks(gap)));
            Assert.That(x.Gap(y), Is.EqualTo(y.Gap(x)));
            Assert.That(new[] { instantLeft, instantIntersection, instantRight }.SelectMany(InstantPoints), Is.EqualTo(pointsA));
        }
    }

    [Test]
    public void NamedDatePeriods_UseSameRelationsAndReturnDatePeriods()
    {
        var quarter = new YearQuarter(2024, 1);
        var month = new YearMonth(2024, 2);
        var day = new YearDay(2024, 60);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(quarter.StrictlyContains(month), Is.True);
            Assert.That(month.StrictlyContainedBy(quarter), Is.True);
            Assert.That(month.Contains(day.StartDate), Is.True);
            Assert.That(month.Contains(month.EndDateExclusive), Is.False);
            Assert.That(month.Intersect(day), Is.EqualTo(day));
            Assert.That(quarter.LeftDifference(month), Is.EqualTo(new YearMonth(2024, 1)));
            Assert.That(quarter.RightDifference(month), Is.EqualTo(new YearMonth(2024, 3)));
            Assert.That(new YearMonth(2024, 1).ImmediatelyPrecedes(month), Is.True);
            Assert.That(month.ImmediatelySucceeds(new YearMonth(2024, 1)), Is.True);
            Assert.That(quarter.LeftDifference(month), Is.TypeOf<CustomPeriod>());
            Assert.That(month.Span(day), Is.TypeOf<CustomPeriod>());
        }
    }

    [Test]
    public void Operations_AtRepresentableBounds_UseExclusiveEndsDirectly()
    {
        var dates = new CustomPeriod(DateOnly.MinValue, DateOnly.MaxValue);
        var lastDay = new CustomPeriod(DateOnly.MaxValue.AddDays(-1), DateOnly.MaxValue);
        var instants = new InstantPeriod(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
        var lastTick = new InstantPeriod(DateTimeOffset.MaxValue.AddTicks(-1), DateTimeOffset.MaxValue);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dates.Intersect(lastDay), Is.EqualTo(lastDay));
            Assert.That(dates.LeftDifference(lastDay), Is.EqualTo(new CustomPeriod(DateOnly.MinValue, lastDay.StartDate)));
            Assert.That(dates.RightDifference(lastDay), Is.Null);
            Assert.That(lastDay.Span(dates), Is.EqualTo(dates));
            Assert.That(instants.Intersect(lastTick), Is.EqualTo(lastTick));
            Assert.That(instants.LeftDifference(lastTick), Is.EqualTo(new InstantPeriod(DateTimeOffset.MinValue, lastTick.Start)));
            Assert.That(instants.RightDifference(lastTick), Is.Null);
            Assert.That(lastTick.Span(instants), Is.EqualTo(instants));
        }
    }

    [Test]
    public void Operations_DefaultCustomPeriod_RejectsEmptyBounds()
    {
        var valid = Dates(0, 1);
        var empty = default(CustomPeriod);

        Assert.That(() => valid.Intersect(empty), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => empty.LeftDifference(valid), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => valid.Span(empty), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    private static CustomPeriod Dates(int start, int end) => new(DateOrigin.AddDays(start), DateOrigin.AddDays(end));
    private static InstantPeriod Instants(int start, int end) => new(InstantOrigin.AddTicks(start), InstantOrigin.AddTicks(end));
    private static ICalendarPeriod? ExpectedDates(int[] points) => points.Length == 0 ? null : Dates(points.Min(), points.Max() + 1);
    private static InstantPeriod? ExpectedInstants(int[] points) => points.Length == 0 ? null : Instants(points.Min(), points.Max() + 1);

    private static IEnumerable<int> DatePoints(ICalendarPeriod? period) => period is null
        ? [] : Enumerable.Range(period.StartDate.DayNumber - DateOrigin.DayNumber, period.Days);

    private static IEnumerable<int> InstantPoints(InstantPeriod? period) => period is null
        ? [] : Enumerable.Range((int)(period.Start - InstantOrigin).Ticks, (int)period.Duration.Ticks);
}
