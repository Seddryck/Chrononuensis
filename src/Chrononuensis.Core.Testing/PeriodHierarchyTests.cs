using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodHierarchyTests
{
    [Test]
    public void CalendarPeriods_ExposeTypedDateBoundaries()
    {
        ICalendarPeriod[] periods =
        [
            new Year(2025), new YearMonth(2025, 1), new YearQuarter(2025, 1),
            new YearSemester(2025, 1), new YearWeek(2025, 1), new YearDay(2025, 1),
            new Decade(2020), new Century(21), new Olympiad(1),
            new CustomPeriod(new DateOnly(2025, 1, 1), new DateOnly(2025, 2, 1))
        ];

        foreach (var period in periods)
        {
            IPeriod<DateOnly> typed = period;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(typed, Is.InstanceOf<IPeriod>());
                Assert.That(typed, Is.Not.InstanceOf<IPeriod<DateTimeOffset>>());
            Assert.That(typed, Is.Not.InstanceOf<IInstantPeriod>());
                Assert.That(typed.Start, Is.EqualTo(period.StartDate));
                Assert.That(typed.EndExclusive, Is.EqualTo(period.EndDateExclusive));
                Assert.That(typed.Contains(typed.Start), Is.True);
                Assert.That(typed.Contains(typed.EndExclusive), Is.False);
            }
        }
        Assert.That(typeof(MonthDay).IsAssignableTo(typeof(IPeriod)), Is.False);
    }

    [Test]
    public void InstantPeriod_ExposesTypedInstantBoundaries()
    {
        var start = new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.FromHours(2));
        var period = new InstantPeriod(start, start.AddTicks(1));
        IPeriod<DateTimeOffset> typed = period;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(typed, Is.InstanceOf<IPeriod>());
            Assert.That(typed, Is.Not.InstanceOf<ICalendarPeriod>());
            Assert.That(typed, Is.InstanceOf<IInstantPeriod>());
            Assert.That(typed.Start, Is.EqualTo(start.ToUniversalTime()));
            Assert.That(typed.EndExclusive, Is.EqualTo(start.ToUniversalTime().AddTicks(1)));
            Assert.That(typed.Contains(start), Is.True);
            Assert.That(typed.Contains(start.AddTicks(1)), Is.False);
        }
    }

    [Test]
    public void CommonPeriods_KeepDomainSpecificEquality()
    {
        IPeriod calendar = new YearMonth(2025, 1);
        IPeriod sameCalendar = new CustomPeriod(new DateOnly(2025, 1, 1), new DateOnly(2025, 2, 1));
        IPeriod instant = new InstantPeriod(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2025, 2, 1, 0, 0, 0, TimeSpan.Zero));
        using (Assert.EnterMultipleScope())
        {
            IPeriod<DateOnly> typedCalendar = (ICalendarPeriod)calendar;
            IPeriod<DateOnly> typedSameCalendar = (ICalendarPeriod)sameCalendar;
            IPeriod<DateTimeOffset> typedInstant = (InstantPeriod)instant;
            IPeriod<DateTimeOffset> offsetInstant = new InstantPeriod(
                typedInstant.Start.ToOffset(TimeSpan.FromHours(2)), typedInstant.EndExclusive.ToOffset(TimeSpan.FromHours(2)));
            Assert.That(typedCalendar.Equals(typedSameCalendar), Is.True);
            Assert.That(typedSameCalendar.Equals(typedCalendar), Is.True);
            Assert.That(typedInstant.Equals(offsetInstant), Is.True);
            Assert.That(typedCalendar.Equals(null), Is.False);
            Assert.That(typedInstant.Equals(null), Is.False);
            Assert.That(calendar.Equals(sameCalendar), Is.True);
            Assert.That(sameCalendar.Equals(calendar), Is.True);
            Assert.That(calendar.Equals(instant), Is.False);
            Assert.That(instant.Equals(calendar), Is.False);
        }
    }

    [Test]
    public void InstantInterface_ProvidesDomainSpecificOperationsForAlternativeImplementations()
    {
        var start = new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.FromHours(2));
        IInstantPeriod first = new AlternateInstantPeriod(start, start.AddHours(4));
        IInstantPeriod second = new InstantPeriod(start.AddHours(1), start.AddHours(3));
        IInstantPeriod later = new InstantPeriod(start.AddHours(5), start.AddHours(6));
        IInstantPeriod equivalent = new InstantPeriod(start.ToUniversalTime(), start.AddHours(4).ToUniversalTime());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Duration, Is.EqualTo(TimeSpan.FromHours(4)));
            Assert.That(first.Equals(equivalent), Is.True);
            Assert.That(equivalent.Equals(first), Is.True);
            Assert.That(first.Contains(second), Is.True);
            Assert.That(first.Overlaps(second), Is.True);
            Assert.That(first.Intersect(second), Is.EqualTo(second));
            Assert.That(first.Intersect(later), Is.Null);
            Assert.That(first.Span(later), Is.EqualTo(new InstantPeriod(start, later.EndExclusive)));
            Assert.That(first.LeftDifference(second), Is.EqualTo(new InstantPeriod(start, second.Start)));
            Assert.That(first.RightDifference(second), Is.EqualTo(new InstantPeriod(second.EndExclusive, first.EndExclusive)));
            Assert.That(first.Gap(later), Is.EqualTo(TimeSpan.FromHours(1)));
            Assert.That(later.Gap(first), Is.EqualTo(TimeSpan.FromHours(1)));
            Assert.That(first.Gap(second), Is.EqualTo(TimeSpan.Zero));
            Assert.That(first.Equals(null), Is.False);
        }
    }

    private sealed record AlternateInstantPeriod(DateTimeOffset Start, DateTimeOffset EndExclusive) : IInstantPeriod;
}
