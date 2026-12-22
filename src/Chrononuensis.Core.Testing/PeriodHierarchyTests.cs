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
}
