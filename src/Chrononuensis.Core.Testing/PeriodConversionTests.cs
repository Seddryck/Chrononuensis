using Chrononuensis.Extensions;
using Moq;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodConversionTests
{
    public static IEnumerable<TestCaseData> NamedPeriods()
    {
        yield return new TestCaseData(new Century(20), new DateOnly(1901, 1, 1), new DateOnly(2001, 1, 1));
        yield return new TestCaseData(new Decade(2020), new DateOnly(2020, 1, 1), new DateOnly(2030, 1, 1));
        yield return new TestCaseData(new Olympiad(1), new DateOnly(1896, 1, 1), new DateOnly(1900, 1, 1));
        yield return new TestCaseData(new Year(2024), new DateOnly(2024, 1, 1), new DateOnly(2025, 1, 1));
        yield return new TestCaseData(new YearSemester(2024, 1), new DateOnly(2024, 1, 1), new DateOnly(2024, 7, 1));
        yield return new TestCaseData(new YearQuarter(2024, 2), new DateOnly(2024, 4, 1), new DateOnly(2024, 7, 1));
        yield return new TestCaseData(new YearMonth(2024, 2), new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 1));
        yield return new TestCaseData(new YearWeek(2020, 53), new DateOnly(2020, 12, 28), new DateOnly(2021, 1, 4));
        yield return new TestCaseData(new YearDay(2024, 60), new DateOnly(2024, 2, 29), new DateOnly(2024, 3, 1));
    }

    [TestCaseSource(nameof(NamedPeriods))]
    [SetCulture("ar-SA")]
    public void NamedPeriod_ResolvesToCanonicalDatesAndUtcInstants(ICalendarPeriod period, DateOnly start, DateOnly end)
    {
        var dates = period.ToDatePeriod();
        var instants = period.ToInstantPeriod(TimeZoneInfo.Utc);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dates.StartDate, Is.EqualTo(start));
            Assert.That(dates.EndDateExclusive, Is.EqualTo(end));
            Assert.That(dates.Equals(period), Is.True);
            Assert.That(dates.GetHashCode(), Is.EqualTo(period.GetHashCode()));
            Assert.That(instants.Start, Is.EqualTo(new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));
            Assert.That(instants.EndExclusive, Is.EqualTo(new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));
            Assert.That(instants.Duration, Is.EqualTo(TimeSpan.FromDays(dates.Days)));
        }
    }

    [TestCase(345, 28, 18, 15, 2, 29)]
    [TestCase(-210, 29, 3, 30, 3, 1)]
    public void ToInstantPeriod_FixedOffsets_ResolvesBothLocalMidnights(
        int offsetMinutes, int startDay, int hour, int minute, int endMonth, int endDay)
    {
        var day = new YearDay(2024, 60);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Fixed offset", TimeSpan.FromMinutes(offsetMinutes), "Fixed offset", "Fixed offset");
        var period = day.ToInstantPeriod(zone);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Start, Is.EqualTo(new DateTimeOffset(2024, 2, startDay, hour, minute, 0, TimeSpan.Zero)));
            Assert.That(period.EndExclusive, Is.EqualTo(new DateTimeOffset(2024, endMonth, endDay, hour, minute, 0, TimeSpan.Zero)));
            Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromDays(1)));
            Assert.That(day.Days, Is.EqualTo(1));
        }
    }

    [TestCase(3, 10, 5, 4, 23)]
    [TestCase(11, 3, 4, 5, 25)]
    public void ToInstantPeriod_DaylightSavingTransition_UsesElapsedHours(int month, int day, int startUtcHour, int endUtcHour, int hours)
    {
        var date = new DateOnly(2024, month, day);
        var next = date.AddDays(1);
        var calendarPeriod = new YearDay(2024, date.DayOfYear);
        var nextPeriod = new YearDay(2024, next.DayOfYear);
        var zone = DaylightSavingZone(startHour: 2, endHour: 2);
        var instants = calendarPeriod.ToInstantPeriod(zone);
        var nextInstants = nextPeriod.ToInstantPeriod(zone);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(calendarPeriod.Days, Is.EqualTo(1));
            Assert.That(instants.Start, Is.EqualTo(new DateTimeOffset(2024, month, day, startUtcHour, 0, 0, TimeSpan.Zero)));
            Assert.That(instants.EndExclusive, Is.EqualTo(new DateTimeOffset(next.Year, next.Month, next.Day, endUtcHour, 0, 0, TimeSpan.Zero)));
            Assert.That(instants.Duration, Is.EqualTo(TimeSpan.FromHours(hours)));
            Assert.That(instants.EndExclusive, Is.EqualTo(nextInstants.Start));
            Assert.That(instants.ImmediatelyPrecedes(nextInstants), Is.True);
        }
    }

    [TestCase(3, 10, "invalid", true)]
    [TestCase(3, 10, "invalid", false)]
    [TestCase(11, 3, "ambiguous", true)]
    [TestCase(11, 3, "ambiguous", false)]
    [SetCulture("ar-SA")]
    public void ToInstantPeriod_InvalidOrAmbiguousMidnight_RejectsEitherBoundary(int month, int day, string reason, bool startBoundary)
    {
        var date = new DateOnly(2024, month, day);
        var start = startBoundary ? date : date.AddDays(-1);
        var period = new CustomPeriod(start, start.AddDays(1));
        var zone = DaylightSavingZone(startHour: 0, endHour: 1);
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var boundary = startBoundary ? "start" : "exclusive end";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(zone.IsInvalidTime(localMidnight), Is.EqualTo(reason == "invalid"));
            Assert.That(zone.IsAmbiguousTime(localMidnight), Is.EqualTo(reason == "ambiguous"));
            Assert.That(() => period.ToInstantPeriod(zone),
                Throws.TypeOf<InvalidOperationException>()
                    .With.Message.Contains(FormattableString.Invariant($"{boundary} midnight ({date:yyyy-MM-dd}) is {reason}")));
        }
    }

    [Test]
    public void ToDateAndInstantPeriod_CustomCalendar_UsesOnlyCanonicalBounds()
    {
        var fiscalStart = new DateOnly(2024, 4, 1);
        var fiscalEnd = new DateOnly(2025, 4, 1);
        var fiscalPeriod = new Mock<ICalendarPeriod>(MockBehavior.Strict);
        fiscalPeriod.SetupGet(x => x.StartDate).Returns(fiscalStart);
        fiscalPeriod.SetupGet(x => x.EndDateExclusive).Returns(fiscalEnd);
        var custom = new CustomPeriod(fiscalStart, fiscalEnd);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fiscalPeriod.Object.ToDatePeriod(), Is.EqualTo(custom));
            Assert.That(fiscalPeriod.Object.ToInstantPeriod(TimeZoneInfo.Utc), Is.EqualTo(custom.ToInstantPeriod(TimeZoneInfo.Utc)));
            Assert.That(custom.ToInstantPeriod(TimeZoneInfo.Utc).Duration, Is.EqualTo(TimeSpan.FromDays(365)));
        }
    }

    [Test]
    public void ToInstantPeriod_RepresentableDateRange_UsesExactUtcBoundaries()
    {
        var dates = new CustomPeriod(DateOnly.MinValue, DateOnly.MaxValue);
        var instants = dates.ToInstantPeriod(TimeZoneInfo.Utc);
        var positiveZone = TimeZoneInfo.CreateCustomTimeZone("East", TimeSpan.FromHours(1), "East", "East");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dates.ToDatePeriod(), Is.EqualTo(dates));
            Assert.That(instants.Start, Is.EqualTo(DateTimeOffset.MinValue));
            Assert.That(instants.EndExclusive, Is.EqualTo(new DateTimeOffset(9999, 12, 31, 0, 0, 0, TimeSpan.Zero)));
            Assert.That(instants.Duration, Is.EqualTo(TimeSpan.FromDays(dates.Days)));
            Assert.That(() => dates.ToInstantPeriod(positiveZone), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }

    [Test]
    public void ToDateAndInstantPeriod_NullOrEmptyInputs_Throws()
    {
        ICalendarPeriod missing = null!;
        ICalendarPeriod empty = default(CustomPeriod);
        var valid = new YearMonth(2024, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => missing.ToDatePeriod(), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("period"));
            Assert.That(() => missing.ToInstantPeriod(TimeZoneInfo.Utc), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("period"));
            Assert.That(() => valid.ToInstantPeriod(null!), Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("timeZone"));
            Assert.That(() => empty.ToDatePeriod(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => empty.ToInstantPeriod(TimeZoneInfo.Utc), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }

    private static TimeZoneInfo DaylightSavingZone(int startHour, int endHour)
    {
        var start = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, startHour, 0, 0), 3, 10);
        var end = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, endHour, 0, 0), 11, 3);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), TimeSpan.FromHours(1), start, end);
        return TimeZoneInfo.CreateCustomTimeZone("Test DST", TimeSpan.FromHours(-5), "Test DST", "Standard", "Daylight", [rule]);
    }
}
