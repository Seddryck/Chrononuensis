using System.Globalization;
using Chrononuensis.Extensions;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class RetailCalendarTests
{
    private static readonly RetailCalendar Default = new();

    [Test]
    public void DefaultProfile_AlignsRetailYearsToWholeSundayWeeks()
    {
        var leap = Default.GetYear(2023);
        var regular = Default.GetYear(2024);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Default.Pattern, Is.EqualTo(RetailCalendarPattern.FourFourFive));
            Assert.That(Default.LeapWeekPeriod, Is.EqualTo(12));
            Assert.That(Default.StartMonth, Is.EqualTo(2));
            Assert.That(Default.StartDay, Is.EqualTo(1));
            Assert.That(Default.FirstDayOfWeek, Is.EqualTo(DayOfWeek.Sunday));
            Assert.That(Default.WeekRule, Is.EqualTo(FiscalWeekRule.FirstFourDayWeek));
            Assert.That(leap.Calendar, Is.SameAs(Default));
            Assert.That(leap.Definition, Is.SameAs(Default.GetDefinition(RetailPeriodKind.Year)));
            Assert.That(leap.Kind, Is.EqualTo(RetailPeriodKind.Year));
            Assert.That(leap.Value, Is.EqualTo(new FiscalPeriodComponents(2023)));
            Assert.That(leap.StartDate, Is.EqualTo(new DateOnly(2023, 1, 29)));
            Assert.That(leap.FirstDate, Is.EqualTo(leap.StartDate));
            Assert.That(leap.EndDateExclusive, Is.EqualTo(new DateOnly(2024, 2, 4)));
            Assert.That(leap.LastDate, Is.EqualTo(new DateOnly(2024, 2, 3)));
            Assert.That(leap.LowerBound, Is.EqualTo(new DateTime(2023, 1, 29)));
            Assert.That(leap.UpperBound, Is.EqualTo(new DateTime(2024, 2, 4)));
            Assert.That(leap.Days, Is.EqualTo(371));
            Assert.That(regular.StartDate, Is.EqualTo(leap.EndDateExclusive));
            Assert.That(regular.EndDateExclusive, Is.EqualTo(new DateOnly(2025, 2, 2)));
            Assert.That(regular.Days, Is.EqualTo(364));
            Assert.That(Default.GetWeekCount(2023), Is.EqualTo(53));
            Assert.That(Default.GetWeekCount(2024), Is.EqualTo(52));
            Assert.That(Default.HasLeapWeek(2023), Is.True);
            Assert.That(Default.HasLeapWeek(2024), Is.False);
            Assert.That(Default.GetYear(leap.FirstDate), Is.EqualTo(leap));
            Assert.That(Default.GetYear(leap.LastDate), Is.EqualTo(leap));
            Assert.That(Default.GetYear(leap.EndDateExclusive), Is.EqualTo(regular));
            Assert.That(leap.Next().Calendar, Is.SameAs(Default));
            Assert.That(leap.Next(), Is.EqualTo(regular));
        }
    }

    [TestCase(RetailCalendarPattern.FourFourFive, 4, 4, 5)]
    [TestCase(RetailCalendarPattern.FourFiveFour, 4, 5, 4)]
    [TestCase(RetailCalendarPattern.FiveFourFour, 5, 4, 4)]
    public void RegularYears_RepeatThePatternContiguously(RetailCalendarPattern pattern, int first, int second, int third)
    {
        var calendar = new RetailCalendar(pattern);
        int[] lengths = [first, second, third];
        var year = calendar.GetYear(2024);
        var start = year.StartDate;
        for (var number = 1; number <= 12; number++)
        {
            var period = calendar.GetPeriod(2024, number);
            var weeks = lengths[(number - 1) % 3];
            Assert.That(period.StartDate, Is.EqualTo(start));
            Assert.That(period.Days, Is.EqualTo(weeks * 7));
            Assert.That(calendar.GetPeriodWeekCount(2024, number), Is.EqualTo(weeks));
            Assert.That(period.StartDate.DayOfWeek, Is.EqualTo(calendar.FirstDayOfWeek));
            Assert.That(period.Number, Is.EqualTo(number));
            start = period.EndDateExclusive;
        }
        Assert.That(start, Is.EqualTo(year.EndDateExclusive));
        for (var number = 1; number <= 4; number++)
            Assert.That(calendar.GetQuarter(2024, number).Days, Is.EqualTo(13 * 7));
        for (var number = 1; number <= 2; number++)
            Assert.That(calendar.GetSemester(2024, number).Days, Is.EqualTo(26 * 7));
    }

    [TestCase(RetailCalendarPattern.FourFourFive, 4, 4, 5)]
    [TestCase(RetailCalendarPattern.FourFiveFour, 4, 5, 4)]
    [TestCase(RetailCalendarPattern.FiveFourFour, 5, 4, 4)]
    public void LeapYear_AllocatesTheExtraWeekToEveryConfiguredPlacement(RetailCalendarPattern pattern, int first, int second, int third)
    {
        int[] lengths = [first, second, third];
        for (var leapPeriod = 1; leapPeriod <= 12; leapPeriod++)
        {
            var calendar = new RetailCalendar(pattern, leapWeekPeriod: leapPeriod);
            var year = calendar.GetYear(2023);
            var periods = Enumerable.Range(1, 12).Select(number => calendar.GetPeriod(2023, number)).ToArray();
            Assert.That(periods[0].StartDate, Is.EqualTo(year.StartDate));
            Assert.That(periods[^1].EndDateExclusive, Is.EqualTo(year.EndDateExclusive));
            Assert.That(periods.Sum(period => period.Days), Is.EqualTo(53 * 7));
            for (var index = 0; index < periods.Length; index++)
            {
                var expectedWeeks = lengths[index % 3] + (index + 1 == leapPeriod ? 1 : 0);
                var period = periods[index];
                Assert.That(calendar.GetPeriodWeekCount(2023, index + 1), Is.EqualTo(expectedWeeks));
                Assert.That(period.Days, Is.EqualTo(expectedWeeks * 7));
                if (index > 0)
                    Assert.That(period.StartDate, Is.EqualTo(periods[index - 1].EndDateExclusive));
                Assert.That(calendar.GetPeriod(period.StartDate), Is.EqualTo(period));
                Assert.That(calendar.GetPeriod(period.LastDate), Is.EqualTo(period));
            }
            for (var quarter = 1; quarter <= 4; quarter++)
            {
                var periodIndex = (quarter - 1) * 3;
                var subdivision = calendar.GetQuarter(2023, quarter);
                var expectedWeeks = 13 + ((leapPeriod - 1) / 3 == quarter - 1 ? 1 : 0);
                Assert.That(subdivision.Days, Is.EqualTo(expectedWeeks * 7));
                Assert.That(subdivision.StartDate, Is.EqualTo(periods[periodIndex].StartDate));
                Assert.That(subdivision.EndDateExclusive, Is.EqualTo(periods[periodIndex + 2].EndDateExclusive));
            }
            for (var semester = 1; semester <= 2; semester++)
            {
                var periodIndex = (semester - 1) * 6;
                var subdivision = calendar.GetSemester(2023, semester);
                var expectedWeeks = 26 + ((leapPeriod - 1) / 6 == semester - 1 ? 1 : 0);
                Assert.That(subdivision.Days, Is.EqualTo(expectedWeeks * 7));
                Assert.That(subdivision.StartDate, Is.EqualTo(periods[periodIndex].StartDate));
                Assert.That(subdivision.EndDateExclusive, Is.EqualTo(periods[periodIndex + 5].EndDateExclusive));
            }
            Assert.That(calendar.GetPeriodWeekCount(2024, leapPeriod), Is.EqualTo(lengths[(leapPeriod - 1) % 3]));
        }
    }

    [Test]
    public void LeapWeekPlacement_ShiftsLaterBoundariesAndWeek53BelongsToLastPeriod()
    {
        var early = new RetailCalendar(leapWeekPeriod: 2);
        var late = new RetailCalendar(leapWeekPeriod: 12);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(early.GetPeriod(2023, 1), Is.EqualTo(late.GetPeriod(2023, 1)));
            Assert.That(early.GetPeriod(2023, 2).Days, Is.EqualTo(35));
            Assert.That(early.GetPeriod(2023, 3).StartDate, Is.EqualTo(late.GetPeriod(2023, 3).StartDate.AddDays(7)));
            Assert.That(early.GetPeriod(2023, 12).Days, Is.EqualTo(35));
            Assert.That(late.GetPeriod(2023, 12).Days, Is.EqualTo(42));
            Assert.That(early.GetYear(2023), Is.EqualTo(late.GetYear(2023)));
            Assert.That(early.GetPeriod(2023, 12).Contains(early.GetWeek(2023, 53)), Is.True);
            Assert.That(late.GetPeriod(2023, 12).Contains(late.GetWeek(2023, 53)), Is.True);
            Assert.That(early.GetWeek(2023, 53).EndDateExclusive, Is.EqualTo(early.GetYear(2024).StartDate));
            Assert.That(early.GetWeek(2023, 53).Next().Value, Is.EqualTo(new FiscalPeriodComponents(2024, 1)));
            Assert.That(early.GetWeek(2024, 1).Previous().Value, Is.EqualTo(new FiscalPeriodComponents(2023, 53)));
        }
    }

    [TestCase(FiscalWeekRule.ContainsFirstDay, 2024, 3, 31)]
    [TestCase(FiscalWeekRule.FirstFullWeek, 2024, 4, 7)]
    [TestCase(FiscalWeekRule.FirstFourDayWeek, 2024, 3, 31)]
    public void RetailYear_UsesTheSameNominalFiscalWeekYearRules(FiscalWeekRule rule, int year, int month, int day)
    {
        var calendar = new RetailCalendar(startMonth: 4, startDay: 1, yearLabel: FiscalYearLabel.EndYear,
            firstDayOfWeek: DayOfWeek.Sunday, weekRule: rule);
        var fiscal = new FiscalCalendar(4, 1, FiscalYearLabel.EndYear, DayOfWeek.Sunday, rule);
        var start = new DateOnly(year, month, day);
        var retail = calendar.GetYear(2025);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(retail.StartDate, Is.EqualTo(start));
            Assert.That(retail.Days, Is.EqualTo(fiscal.GetWeekCount(2025) * 7));
            Assert.That(retail.StartDate, Is.EqualTo(fiscal.GetWeek(2025, 1).StartDate));
            Assert.That(retail.EndDateExclusive, Is.EqualTo(fiscal.GetWeek(2026, 1).StartDate));
            Assert.That(calendar.GetYear(start), Is.EqualTo(retail));
            Assert.That(calendar.GetYear(start.AddDays(-1)).Year, Is.EqualTo(2024));
            Assert.That(calendar.GetWeek(2025, 1).Equals(fiscal.GetWeek(2025, 1)), Is.True);
        }
    }

    [Test]
    public void Labels_UseNominalAnchorYearRatherThanAlignedBoundaryYear()
    {
        var endLabelled = new RetailCalendar(yearLabel: FiscalYearLabel.EndYear);
        var january = new RetailCalendar(startMonth: 1, startDay: 1, yearLabel: FiscalYearLabel.EndYear,
            firstDayOfWeek: DayOfWeek.Monday, weekRule: FiscalWeekRule.FirstFourDayWeek);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endLabelled.GetYear(2024), Is.EqualTo(Default.GetYear(2023)));
            Assert.That(endLabelled.GetYear(new DateOnly(2023, 1, 29)).Year, Is.EqualTo(2024));
            Assert.That(endLabelled.GetYear(2024).ToString(), Is.EqualTo("FY2024"));
            Assert.That(january.GetYear(2020).StartDate, Is.EqualTo(new DateOnly(2019, 12, 30)));
            Assert.That(january.GetYear(new DateOnly(2019, 12, 30)).Year, Is.EqualTo(2020));
            Assert.That(january.GetWeekCount(2020), Is.EqualTo(53));
        }
    }

    [Test]
    public void DateMapping_AndNavigationAgreeAcrossAllKindsAndPatterns()
    {
        RetailCalendar[] calendars =
        [new(RetailCalendarPattern.FourFourFive, leapWeekPeriod: 1),
         new(RetailCalendarPattern.FourFiveFour, startMonth: 4, startDay: 15, yearLabel: FiscalYearLabel.EndYear,
            firstDayOfWeek: DayOfWeek.Monday, weekRule: FiscalWeekRule.FirstFullWeek, leapWeekPeriod: 6),
         new(RetailCalendarPattern.FiveFourFour, startMonth: 1, startDay: 31,
            firstDayOfWeek: DayOfWeek.Saturday, weekRule: FiscalWeekRule.ContainsFirstDay)];
        foreach (var calendar in calendars)
            foreach (var kind in Enum.GetValues<RetailPeriodKind>())
                for (var date = new DateOnly(2023, 1, 1); date < new DateOnly(2025, 3, 1); date = date.AddDays(1))
                {
                    var period = calendar.GetPeriod(kind, date);
                    Assert.That(period.Contains(date), Is.True, $"{kind} containing {date}");
                    Assert.That(period.Calendar, Is.SameAs(calendar));
                    Assert.That(calendar.Create(kind, period.Year, period.Number), Is.EqualTo(period));
                    Assert.That(period.Next().StartDate, Is.EqualTo(period.EndDateExclusive));
                    Assert.That(period.Previous().EndDateExclusive, Is.EqualTo(period.StartDate));
                }
    }

    [TestCase(RetailPeriodKind.Year, 2023, null, "FY2023")]
    [TestCase(RetailPeriodKind.Semester, 2023, 2, "FY2023-S2")]
    [TestCase(RetailPeriodKind.Quarter, 2023, 4, "FY2023-Q4")]
    [TestCase(RetailPeriodKind.Period, 2023, 12, "FY2023-P12")]
    [TestCase(RetailPeriodKind.Week, 2023, 53, "FY2023-W53")]
    public void DefaultFormats_RoundTripThroughExtensibleDefinitions(RetailPeriodKind kind, int year, int? number, string text)
    {
        var value = Default.Create(kind, year, number);
        var definition = Default.GetDefinition(kind);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.ToString(), Is.EqualTo(text));
            Assert.That(Default.Parse(kind, text).Value, Is.EqualTo(value.Value));
            Assert.That(Default.Parse(kind, text.AsSpan()).Value, Is.EqualTo(value.Value));
            Assert.That(Default.Parse(kind, System.Text.Encoding.UTF8.GetBytes(text)).Value, Is.EqualTo(value.Value));
            Assert.That(Default.TryParse(kind, text, null, out var parsed), Is.True);
            Assert.That(parsed.Calendar, Is.SameAs(Default));
            Assert.That(parsed.Definition, Is.SameAs(definition));
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(Default.TryParse(kind, text.AsSpan(), null, out parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(Default.TryParse(kind, System.Text.Encoding.UTF8.GetBytes(text), null, out parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(definition.Parse(text).Value, Is.EqualTo(value.Value));
            Assert.That(definition.Create(value.Value).StartDate, Is.EqualTo(value.StartDate));
        }
    }

    [Test]
    public void AlternativeFormat_UsesTheSharedScopedTokens()
    {
        const string pattern = "P{fiscalNumberPadded}/{fiscalYear}";
        var value = Default.GetPeriod(2023, 12);
        var text = value.ToString(pattern, CultureInfo.InvariantCulture);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Is.EqualTo("P12/2023"));
            Assert.That(Default.ParseExact(RetailPeriodKind.Period, text, pattern).Value, Is.EqualTo(value.Value));
            Assert.That(Default.ParseExact(RetailPeriodKind.Period, text.AsSpan(), pattern).Value, Is.EqualTo(value.Value));
            Assert.That(Default.ParseExact(RetailPeriodKind.Period, "P12/2023"u8, pattern).Value, Is.EqualTo(value.Value));
            Assert.That(Default.TryParseExact(RetailPeriodKind.Period, text, pattern, null, out var parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(Default.TryParseExact(RetailPeriodKind.Period, text.AsSpan(), pattern, null, out parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(Default.TryParseExact(RetailPeriodKind.Period, "P12/2023"u8, pattern, null, out parsed), Is.True);
            Assert.That(parsed.Calendar, Is.SameAs(Default));
            Assert.That(parsed, Is.EqualTo(value));
            Assert.Throws<ArgumentException>(() => Default.ParseExact(RetailPeriodKind.Period, "2023", "{fiscalYear}"));
        }
    }

    [Test]
    public void NavigationPreservesKindAndProfileAcrossLeapYearTransitions()
    {
        INavigablePeriod<RetailPeriod> last = Default.GetPeriod(2023, 12);
        var next = last.Next();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(next.Kind, Is.EqualTo(RetailPeriodKind.Period));
            Assert.That(next.Calendar, Is.SameAs(Default));
            Assert.That(next.Value, Is.EqualTo(new FiscalPeriodComponents(2024, 1)));
            Assert.That(next.Previous(), Is.EqualTo(last));
            Assert.That(next.Navigate(-13), Is.EqualTo(Default.GetPeriod(2022, 12)));
            Assert.That(next.Navigate(0), Is.EqualTo(next));
            Assert.That(Default.GetQuarter(2023, 4).Next().Value, Is.EqualTo(new FiscalPeriodComponents(2024, 1)));
            Assert.That(Default.GetSemester(2023, 2).Next().Value, Is.EqualTo(new FiscalPeriodComponents(2024, 1)));
            Assert.That(Default.GetYear(2023).Navigate(2).Year, Is.EqualTo(2025));
            Assert.That(Default.GetWeek(2023, 1).Navigate(53), Is.EqualTo(Default.GetWeek(2024, 1)));
            Assert.That(Default.GetWeek(2024, 1).Navigate(-53), Is.EqualTo(Default.GetWeek(2023, 1)));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => next.Navigate(int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => Default.GetWeek(2023, 1).Navigate(int.MinValue));
    }

    [Test]
    public void EqualityAndAlgebra_AreBasedOnCanonicalDateBoundsAcrossCalendars()
    {
        var year = Default.GetYear(2023);
        var another = new RetailCalendar(RetailCalendarPattern.FiveFourFour, leapWeekPeriod: 6).GetYear(2023);
        var quarter = Default.GetQuarter(2023, 1);
        var fiscal = new FiscalCalendar(2, 1, FiscalYearLabel.StartYear, DayOfWeek.Sunday).GetWeek(2023, 1);
        var week = Default.GetWeek(2023, 1);
        ICalendarPeriod equivalent = new CustomPeriod(year.StartDate, year.EndDateExclusive);
        IPeriod<DateOnly> dates = year;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(year == another, Is.True);
            Assert.That(year.GetHashCode(), Is.EqualTo(another.GetHashCode()));
            Assert.That(year.CompareTo(another), Is.Zero);
            Assert.That(year > quarter, Is.True);
            Assert.That(year.Equals(equivalent), Is.True);
            Assert.That(equivalent.Equals(year), Is.True);
            Assert.That(year.GetHashCode(), Is.EqualTo(equivalent.GetHashCode()));
            Assert.That(week.Equals(fiscal), Is.True);
            Assert.That(fiscal.Equals(week), Is.True);
            Assert.That(year.Contains(quarter), Is.True);
            Assert.That(year.Intersect(quarter), Is.EqualTo(quarter));
            Assert.That(dates.Intersect(quarter), Is.EqualTo(quarter));
            Assert.That(year.ToDatePeriod(), Is.EqualTo(equivalent));
            Assert.That(year.ToInstantPeriod(TimeZoneInfo.Utc).Duration, Is.EqualTo(TimeSpan.FromDays(year.Days)));
        }
    }

    [Test]
    public void InvalidProfileOptions_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar((RetailCalendarPattern)42));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(leapWeekPeriod: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(leapWeekPeriod: 13));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(startMonth: 2, startDay: 29));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(firstDayOfWeek: (DayOfWeek)10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(weekRule: (FiscalWeekRule)10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetailCalendar(yearLabel: (FiscalYearLabel)10));
    }

    [TestCase(RetailPeriodKind.Year, 2023, 1, "FY0000")]
    [TestCase(RetailPeriodKind.Period, 2023, 0, "FY2023-P00")]
    [TestCase(RetailPeriodKind.Period, 2023, 13, "FY2023-P13")]
    [TestCase(RetailPeriodKind.Semester, 2023, 3, "FY2023-S3")]
    [TestCase(RetailPeriodKind.Quarter, 2023, 5, "FY2023-Q5")]
    [TestCase(RetailPeriodKind.Week, 2023, 54, "FY2023-W54")]
    [TestCase(RetailPeriodKind.Week, 2024, 53, "FY2024-W53")]
    public void InvalidComponents_ProducePredictableErrors(RetailPeriodKind kind, int year, int number, string input)
    {
        Assert.That(Default.TryCreate(kind, year, number, out _), Is.False);
        Assert.That(() => Default.Create(kind, year, number), Throws.TypeOf<ArgumentException>());
        Assert.That(Default.TryParse(kind, input, null, out _), Is.False);
        Assert.Throws<FormatException>(() => Default.Parse(kind, input));
    }

    [Test]
    public void UnrepresentableYearsDoNotPreventValidSubdivisions()
    {
        var calendar = new RetailCalendar(startMonth: 1, startDay: 1, firstDayOfWeek: DayOfWeek.Monday);
        Assert.That(calendar.GetYear(1).StartDate, Is.EqualTo(DateOnly.MinValue));
        Assert.That(calendar.GetWeek(1, 1).StartDate, Is.EqualTo(DateOnly.MinValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.GetYear(1).Previous());
        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.GetWeek(1, 1).Previous());
        Assert.That(calendar.GetPeriod(9999, 1).StartDate.Year, Is.EqualTo(9999));
        Assert.That(calendar.TryCreate(RetailPeriodKind.Year, 9999, null, out _), Is.False);
        Assert.That(calendar.GetWeek(new DateOnly(9999, 1, 10)).Contains(new DateOnly(9999, 1, 10)), Is.True);
        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.GetPeriodWeekCount(2023, 13));
    }
}
