using System.Globalization;
using System.Text;
using Chrononuensis.Extensions;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodInvariantTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Test]
    public void GeneratedPeriods_RespectOrderingEqualityAndPeriodAlgebra(
        [Random(1900, 2099, 50)] int year)
    {
        var date = new DateOnly(year, 1, 1).AddDays(year % 365);
        var month = date.Month;
        var quarter = ((month - 1) / 3) + 1;
        var semester = ((month - 1) / 6) + 1;
        var isoYear = ISOWeek.GetYear(date.ToDateTime(TimeOnly.MinValue));
        var week = ISOWeek.GetWeekOfYear(date.ToDateTime(TimeOnly.MinValue));
        var decade = year / 10 * 10;
        var century = ((year - 1) / 100) + 1;
        var olympiad = (year % 9) + 1;
        var roman = new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" }[olympiad - 1];

        Check(new Year(year), new Year(year).AddYear(1), year.ToString("D4", Culture));
        Check(new YearMonth(year, month), new YearMonth(year, month).AddMonth(1), $"{year:D4}-{month:D2}");
        Check(new YearQuarter(year, quarter), new YearQuarter(year, quarter).AddQuarter(1), $"{year:D4}-Q{quarter}");
        Check(new YearSemester(year, semester), new YearSemester(year, semester).AddSemester(1), $"{year:D4}-H{semester}");
        Check(new YearDay(year, date.DayOfYear), new YearDay(date.AddDays(1).Year, date.AddDays(1).DayOfYear), $"{year:D4}-{date.DayOfYear:D3}");
        var nextWeek = date.AddDays(7).ToDateTime(TimeOnly.MinValue);
        Check(new YearWeek(isoYear, week), new YearWeek(ISOWeek.GetYear(nextWeek), ISOWeek.GetWeekOfYear(nextWeek)), $"{isoYear:D4}-W{week:D2}");
        Check(new Decade(decade), new Decade(decade).AddDecade(1), $"{decade:D4}s");
        Check(new Century(century), new Century(century).AddCentury(1), century.ToString(Culture));
        Check(new Olympiad(olympiad), new Olympiad(olympiad).AddOlympiad(1), roman + " Olympiad");
    }

    private static void Check<T>(T value, T next, string input)
        where T : struct, ICalendarPeriod, IComparable<T>, IParsable<T>, IUtf8SpanParsable<T>
    {
        var parsed = T.Parse(input, Culture);
        var parsedUtf8 = T.Parse(Encoding.UTF8.GetBytes(input), Culture);
        var sameBounds = new CustomPeriod(value.StartDate, value.EndDateExclusive);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(parsedUtf8, Is.EqualTo(value));
            Assert.That(parsed.GetHashCode(), Is.EqualTo(value.GetHashCode()));
            Assert.That(value.Equals((ICalendarPeriod)sameBounds), Is.True);
            Assert.That(sameBounds.Equals((ICalendarPeriod)value), Is.True);
            Assert.That(value.GetHashCode(), Is.EqualTo(sameBounds.GetHashCode()));
            Assert.That(value.CompareTo(next), Is.LessThan(0));
            Assert.That(next.CompareTo(value), Is.GreaterThan(0));
            Assert.That(value.Days, Is.Positive);
            Assert.That(value.Contains(sameBounds), Is.True);
            Assert.That(value.Intersect(sameBounds), Is.EqualTo(sameBounds));
            Assert.That(value.Meets(next), Is.True);
            Assert.That(next.Meets(value), Is.True);
            Assert.That(value.Overlaps(next), Is.False);
            Assert.That(value.Intersect(next), Is.Null);
            Assert.That(value.Precedes(next), Is.True);
            Assert.That(next.Succeeds(value), Is.True);
            Assert.That(value.Gap(next), Is.Zero);
            Assert.That(value.Span(next).Days, Is.EqualTo(value.Days + next.Days));
        }
    }

    [Test]
    public void FixedCycles_AdditionAgreesWithCalendar(
        [Random(1900, 2099, 20)] int year,
        [Random(-120, 120, 20)] int delta)
    {
        var january = new DateOnly(year, 1, 1);
        var month = new YearMonth(year, 1);
        var quarter = new YearQuarter(year, 1);
        var semester = new YearSemester(year, 1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(month.AddMonth(delta).StartDate, Is.EqualTo(january.AddMonths(delta)));
            Assert.That(quarter.AddQuarter(delta).StartDate, Is.EqualTo(january.AddMonths(delta * 3)));
            Assert.That(semester.AddSemester(delta).StartDate, Is.EqualTo(january.AddMonths(delta * 6)));
            Assert.That(month.AddMonth(delta).AddMonth(-delta), Is.EqualTo(month));
            Assert.That(quarter.AddQuarter(delta).AddQuarter(-delta), Is.EqualTo(quarter));
            Assert.That(semester.AddSemester(delta).AddSemester(-delta), Is.EqualTo(semester));
        }
    }

    [Test]
    public void CalendarBoundaries_RespectLeapYearsAndIsoWeekLimits()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new YearDay(2000, 366).StartDate, Is.EqualTo(new DateOnly(2000, 12, 31)));
            Assert.That(() => new YearDay(1900, 366), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearDay(2000, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(new YearWeek(2020, 53).EndDateExclusive, Is.EqualTo(new YearWeek(2021, 1).StartDate));
            Assert.That(() => new YearWeek(2021, 53), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearMonth(2020, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearMonth(2020, 13), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearQuarter(2020, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearQuarter(2020, 5), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearSemester(2020, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearSemester(2020, 3), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Olympiad(0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Olympiad(41), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(new Olympiad(1).AddOlympiad(-1).Value, Is.EqualTo(40));
            Assert.That(new Olympiad(40).AddOlympiad(1).Value, Is.EqualTo(1));
            Assert.That(new MonthDay(2, 29).Day, Is.EqualTo(29));
            Assert.That(() => new MonthDay(2, 30), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(new YearMonth(1, 1).StartDate, Is.EqualTo(DateOnly.MinValue));
            Assert.That(new YearMonth(9999, 11).LastDate, Is.EqualTo(new DateOnly(9999, 11, 30)));
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(-12)]
    [TestCase(-13)]
    [TestCase(12)]
    [TestCase(13)]
    public void MonthAddition_CrossesYearBoundary(int delta)
    {
        var month = new YearMonth(2020, 1);
        Assert.That(month.AddMonth(delta).StartDate, Is.EqualTo(new DateOnly(2020, 1, 1).AddMonths(delta)));
    }

    [Test]
    public void MonthDay_ParsesAndOrdersAllLeapYearDates()
    {
        var first = new DateOnly(2000, 1, 1);
        for (var day = 0; day < 366; day++)
        {
            var date = first.AddDays(day);
            var expected = new MonthDay(date.Month, date.Day);
            var input = date.ToString("MM-dd", Culture);
            Assert.That(MonthDay.Parse(input, Culture), Is.EqualTo(expected));
            Assert.That(MonthDay.Parse(Encoding.UTF8.GetBytes(input), Culture), Is.EqualTo(expected));
            if (day < 365)
            {
                var tomorrow = date.AddDays(1);
                Assert.That(expected.CompareTo(new MonthDay(tomorrow.Month, tomorrow.Day)), Is.LessThan(0));
            }
        }
    }

    [Test]
    public void FailedParse_ReturnsZeroInitializedComponents()
    {
        Assert.That(YearMonth.TryParse("invalid", Culture, out var month), Is.False);
        Assert.That(month.Year, Is.Zero);
        Assert.That(month.Month, Is.Zero);
        Assert.That(default(MonthDay).Month, Is.Zero);
        Assert.That(default(MonthDay).Day, Is.Zero);
        Assert.That(default(YearDay).DayOfYear, Is.Zero);
        Assert.That(default(YearWeek).Week, Is.Zero);
        Assert.That(default(YearQuarter).Quarter, Is.Zero);
        Assert.That(default(YearSemester).Semester, Is.Zero);
        Assert.That(default(Year).Value, Is.Zero);
        Assert.That(default(Decade).Value, Is.Zero);
        Assert.That(default(Century).Value, Is.Zero);
        Assert.That(default(Olympiad).Value, Is.Zero);
    }
}
