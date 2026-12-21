using NUnit.Framework;

namespace Chrononuensis.Testing;

public class InstantPeriodTests
{
    private static readonly DateTimeOffset Start = new(2025, 1, 15, 8, 30, 0, TimeSpan.Zero);

    [Test]
    public void Ctor_SubSecondBounds_PreservesTickPrecision()
    {
        var period = new InstantPeriod(Start.AddTicks(1), Start.AddTicks(12));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Start, Is.EqualTo(Start.AddTicks(1)));
            Assert.That(period.EndExclusive, Is.EqualTo(Start.AddTicks(12)));
            Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromTicks(11)));
            Assert.That(period.Contains(period.Start), Is.True);
            Assert.That(period.Contains(period.EndExclusive.AddTicks(-1)), Is.True);
            Assert.That(period.Contains(period.EndExclusive), Is.False);
            Assert.That(period.Contains(period.Start.AddTicks(-1)), Is.False);
        }
    }

    [Test]
    public void Ctor_EqualOrReversedInstants_Throws()
    {
        Assert.That(() => new InstantPeriod(Start, Start.ToOffset(TimeSpan.FromHours(2))),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("endExclusive"));
        Assert.That(() => new InstantPeriod(Start, Start.AddTicks(-1).ToOffset(TimeSpan.FromHours(2))),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("endExclusive"));
    }

    [Test]
    public void Equal_SameInstantsWithDifferentOffsets_AreEquivalent()
    {
        var first = new InstantPeriod(Start, Start.AddHours(1));
        var second = new InstantPeriod(Start.ToOffset(TimeSpan.FromHours(2)),
            Start.AddHours(1).ToOffset(TimeSpan.FromHours(-5)));
        var third = new InstantPeriod(Start.ToOffset(TimeSpan.FromMinutes(30)),
            Start.AddHours(1).ToOffset(TimeSpan.FromHours(8)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second.Start.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(second.EndExclusive.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(first.Equals(first), Is.True);
            Assert.That(first.Equals(second), Is.True);
            Assert.That(second.Equals(first), Is.True);
            Assert.That(second.Equals(third), Is.True);
            Assert.That(first.Equals(third), Is.True);
            Assert.That(first.Equals((object)second), Is.True);
            Assert.That(first == second, Is.True);
            Assert.That(first != second, Is.False);
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            Assert.That(second.GetHashCode(), Is.EqualTo(third.GetHashCode()));
            Assert.That(first.CompareTo(second), Is.Zero);
            Assert.That(second.CompareTo(first), Is.Zero);
        }
    }

    [Test]
    public void CompareTo_DifferentBounds_OrdersByStartThenEnd()
    {
        var shortPeriod = new InstantPeriod(Start, Start.AddMinutes(30));
        var longPeriod = new InstantPeriod(Start, Start.AddHours(1));
        var laterPeriod = new InstantPeriod(Start.AddMinutes(1), Start.AddMinutes(2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shortPeriod.CompareTo(longPeriod), Is.Negative);
            Assert.That(longPeriod.CompareTo(shortPeriod), Is.Positive);
            Assert.That(longPeriod.CompareTo(laterPeriod), Is.Negative);
            Assert.That(laterPeriod.CompareTo(longPeriod), Is.Positive);
            Assert.That(shortPeriod.Equals(longPeriod), Is.False);
            Assert.That(longPeriod.Equals(laterPeriod), Is.False);
            Assert.That(longPeriod.CompareTo(null), Is.Positive);
        }
    }

    [Test]
    public void AdjacentPeriods_MeetWithoutOverlap()
    {
        var first = new InstantPeriod(Start, Start.AddHours(1));
        var second = new InstantPeriod(first.EndExclusive.ToOffset(TimeSpan.FromHours(3)), Start.AddHours(2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Meets(second), Is.True);
            Assert.That(second.Meets(first), Is.True);
            Assert.That(first.Overlaps(second), Is.False);
            Assert.That(second.Overlaps(first), Is.False);
            Assert.That(first.Precedes(second), Is.True);
            Assert.That(second.Succeeds(first), Is.True);
            Assert.That(first.Contains(second.Start), Is.False);
            Assert.That(second.Contains(first.EndExclusive), Is.True);
            Assert.That(first.Contains(second), Is.False);
        }
    }

    [Test]
    public void NestedPeriods_ContainAndOverlap()
    {
        var outer = new InstantPeriod(Start, Start.AddHours(2));
        var inner = new InstantPeriod(Start.AddHours(1), outer.EndExclusive);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outer.Contains(inner), Is.True);
            Assert.That(inner.Contains(outer), Is.False);
            Assert.That(outer.Overlaps(inner), Is.True);
            Assert.That(inner.Overlaps(outer), Is.True);
            Assert.That(outer.Meets(inner), Is.False);
        }
    }

    [Test]
    public void Duration_AcrossSpringClockChange_UsesElapsedTime()
    {
        var period = new InstantPeriod(
            new DateTimeOffset(2025, 3, 9, 1, 30, 0, TimeSpan.FromHours(-5)),
            new DateTimeOffset(2025, 3, 9, 3, 30, 0, TimeSpan.FromHours(-4)));

        Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromHours(1)));
    }

    [Test]
    public void Duration_AcrossRepeatedLocalClockTime_UsesExplicitOffsets()
    {
        var period = new InstantPeriod(
            new DateTimeOffset(2025, 11, 2, 1, 30, 0, TimeSpan.FromHours(-4)),
            new DateTimeOffset(2025, 11, 2, 1, 30, 0, TimeSpan.FromHours(-5)));

        Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromHours(1)));
    }

    [Test]
    public void Ctor_UtcDateTimes_AcceptsMixedEndpointTypes()
    {
        var expected = new InstantPeriod(Start, Start.AddHours(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(new InstantPeriod(Start.UtcDateTime, expected.EndExclusive.UtcDateTime), Is.EqualTo(expected));
            Assert.That(new InstantPeriod(Start.UtcDateTime, expected.EndExclusive), Is.EqualTo(expected));
            Assert.That(new InstantPeriod(Start, expected.EndExclusive.UtcDateTime), Is.EqualTo(expected));
            Assert.That(expected.Contains(Start.UtcDateTime), Is.True);
        }
    }

    [TestCase(DateTimeKind.Local, 3, 9, 2)]
    [TestCase(DateTimeKind.Local, 11, 2, 1)]
    [TestCase(DateTimeKind.Unspecified, 3, 9, 2)]
    [TestCase(DateTimeKind.Unspecified, 11, 2, 1)]
    public void Ctor_NonUtcDateTimes_RejectsWallClockInputs(DateTimeKind kind, int month, int day, int hour)
    {
        var clockTime = new DateTime(2025, month, day, hour, 30, 0, kind);
        var period = new InstantPeriod(Start, Start.AddHours(1));

        Assert.That(() => new InstantPeriod(clockTime, clockTime.AddHours(1)),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("start"));
        Assert.That(() => new InstantPeriod(clockTime, period.EndExclusive),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("start"));
        Assert.That(() => new InstantPeriod(period.Start, clockTime),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("endExclusive"));
        Assert.That(() => period.Contains(clockTime),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("instant"));
    }

    [Test]
    public void Ctor_MinimumToMaximumInstant_PreservesBounds()
    {
        var period = new InstantPeriod(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Start, Is.EqualTo(DateTimeOffset.MinValue));
            Assert.That(period.EndExclusive, Is.EqualTo(DateTimeOffset.MaxValue));
            Assert.That(period.Duration, Is.EqualTo(DateTimeOffset.MaxValue - DateTimeOffset.MinValue));
            Assert.That(period.Contains(DateTimeOffset.MinValue), Is.True);
            Assert.That(period.Contains(DateTimeOffset.MaxValue), Is.False);
        }
    }
}
