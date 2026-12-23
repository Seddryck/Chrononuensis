using System.Globalization;
using Chrononuensis.Extensions;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class FiscalCalendarTests
{
    private static readonly FiscalCalendar April = new(4, 1, FiscalYearLabel.EndYear);

    [Test]
    public void EndLabelledYear_PreservesCalendarAndUsesCanonicalBounds()
    {
        var period = April.GetYear(2025);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Calendar, Is.SameAs(April));
            Assert.That(period.Definition, Is.SameAs(April.GetDefinition(FiscalPeriodKind.Year)));
            Assert.That(period.Kind, Is.EqualTo(FiscalPeriodKind.Year));
            Assert.That(period.Year, Is.EqualTo(2025));
            Assert.That(period.Number, Is.Null);
            Assert.That(period.FirstDate, Is.EqualTo(new DateOnly(2024, 4, 1)));
            Assert.That(period.LastDate, Is.EqualTo(new DateOnly(2025, 3, 31)));
            Assert.That(period.StartDate, Is.EqualTo(period.FirstDate));
            Assert.That(period.EndDateExclusive, Is.EqualTo(new DateOnly(2025, 4, 1)));
            Assert.That(period.LowerBound, Is.EqualTo(new DateTime(2024, 4, 1)));
            Assert.That(period.UpperBound, Is.EqualTo(new DateTime(2025, 4, 1)));
            Assert.That(period.Days, Is.EqualTo(365));
            Assert.That(period.ToString(), Is.EqualTo("FY2025"));
            Assert.That(April.GetYear(period.FirstDate), Is.EqualTo(period));
            Assert.That(April.GetYear(period.LastDate), Is.EqualTo(period));
            Assert.That(April.GetYear(period.EndDateExclusive).Year, Is.EqualTo(2026));
        }
    }

    [Test]
    public void Subdivisions_RespectLeapYearAndFiscalYearRollover()
    {
        var fiscalYear = April.GetYear(2024);
        var secondSemester = April.GetSemester(2024, 2);
        var fourthQuarter = April.GetQuarter(2024, 4);
        var february = April.GetMonth(2024, 11);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fiscalYear.Days, Is.EqualTo(366));
            Assert.That(secondSemester.FirstDate, Is.EqualTo(new DateOnly(2023, 10, 1)));
            Assert.That(secondSemester.LastDate, Is.EqualTo(new DateOnly(2024, 3, 31)));
            Assert.That(secondSemester.Days, Is.EqualTo(183));
            Assert.That(fourthQuarter.FirstDate, Is.EqualTo(new DateOnly(2024, 1, 1)));
            Assert.That(fourthQuarter.LastDate, Is.EqualTo(new DateOnly(2024, 3, 31)));
            Assert.That(fourthQuarter.Days, Is.EqualTo(91));
            Assert.That(february.Days, Is.EqualTo(29));
            Assert.That(April.GetQuarter(new DateOnly(2024, 2, 29)), Is.EqualTo(fourthQuarter));
            Assert.That(April.GetSemester(new DateOnly(2024, 2, 29)), Is.EqualTo(secondSemester));
            Assert.That(April.GetMonth(new DateOnly(2024, 2, 29)), Is.EqualTo(february));
            Assert.That(April.GetMonth(new DateOnly(2024, 3, 1)).Number, Is.EqualTo(12));
            Assert.That(April.GetMonth(new DateOnly(2024, 4, 1)).Number, Is.EqualTo(1));
        }
    }

    [Test]
    public void YearLabels_StartAndEndConventionForJanuaryAndNonJanuaryAnchors()
    {
        var startLabelled = new FiscalCalendar(4, 1, FiscalYearLabel.StartYear);
        var endLabelledJanuary = new FiscalCalendar(1, 1, FiscalYearLabel.EndYear);
        var endLabelledJanuarySecond = new FiscalCalendar(1, 2, FiscalYearLabel.EndYear);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(startLabelled.GetYear(2024), Is.EqualTo(April.GetYear(2025)));
            Assert.That(startLabelled.GetYear(new DateOnly(2025, 3, 31)).Year, Is.EqualTo(2024));
            Assert.That(endLabelledJanuary.GetYear(2025).FirstDate, Is.EqualTo(new DateOnly(2025, 1, 1)));
            Assert.That(endLabelledJanuary.GetYear(2025).LastDate, Is.EqualTo(new DateOnly(2025, 12, 31)));
            Assert.That(endLabelledJanuarySecond.GetYear(2025).FirstDate, Is.EqualTo(new DateOnly(2024, 1, 2)));
            Assert.That(endLabelledJanuarySecond.GetYear(2025).LastDate, Is.EqualTo(new DateOnly(2025, 1, 1)));
        }
    }

    [Test]
    public void NonFirstDayAnchor_ClampsShortMonthsWithoutDrifting()
    {
        var calendar = new FiscalCalendar(1, 31);
        var january = calendar.GetMonth(2024, 1);
        var february = january.Next();
        var march = february.Next();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(january.StartDate, Is.EqualTo(new DateOnly(2024, 1, 31)));
            Assert.That(january.EndDateExclusive, Is.EqualTo(new DateOnly(2024, 2, 29)));
            Assert.That(february.StartDate, Is.EqualTo(new DateOnly(2024, 2, 29)));
            Assert.That(march.StartDate, Is.EqualTo(new DateOnly(2024, 3, 31)));
            Assert.That(calendar.GetMonth(new DateOnly(2024, 3, 30)), Is.EqualTo(february));
            Assert.That(calendar.GetMonth(new DateOnly(2024, 3, 31)), Is.EqualTo(march));
            Assert.That(calendar.GetMonth(new DateOnly(2024, 1, 30)).Year, Is.EqualTo(2023));
            Assert.That(calendar.GetQuarter(2024, 1).EndDateExclusive, Is.EqualTo(new DateOnly(2024, 4, 30)));
        }
    }

    [TestCase(FiscalWeekRule.ContainsFirstDay, 2024, 3, 31)]
    [TestCase(FiscalWeekRule.FirstFullWeek, 2024, 4, 7)]
    [TestCase(FiscalWeekRule.FirstFourDayWeek, 2024, 3, 31)]
    public void WeekRules_AlignWholeWeeksToConfiguredFirstDay(FiscalWeekRule rule, int year, int month, int day)
    {
        var calendar = new FiscalCalendar(4, 1, FiscalYearLabel.EndYear, DayOfWeek.Sunday, rule);
        var first = calendar.GetWeek(2025, 1);
        var start = new DateOnly(year, month, day);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.StartDate, Is.EqualTo(start));
            Assert.That(first.Days, Is.EqualTo(7));
            Assert.That(first.StartDate.DayOfWeek, Is.EqualTo(DayOfWeek.Sunday));
            Assert.That(calendar.GetWeek(start), Is.EqualTo(first));
            Assert.That(calendar.GetWeek(start.AddDays(6)), Is.EqualTo(first));
            Assert.That(calendar.GetWeek(start.AddDays(-1)).Year, Is.EqualTo(2024));
            Assert.That(first.Previous().EndDateExclusive, Is.EqualTo(first.StartDate));
            Assert.That(first.Previous().Next(), Is.EqualTo(first));
        }
    }

    [Test]
    public void FourDayWeekRule_CanStartAfterFiscalYearAnchor()
    {
        // April 1, 2022 was Friday. Monday March 28 contained only three fiscal dates.
        var calendar = new FiscalCalendar(4, 1, FiscalYearLabel.StartYear, DayOfWeek.Monday, FiscalWeekRule.FirstFourDayWeek);
        Assert.That(calendar.GetWeek(2022, 1).StartDate, Is.EqualTo(new DateOnly(2022, 4, 4)));
        Assert.That(calendar.GetWeek(new DateOnly(2022, 4, 1)).Year, Is.EqualTo(2021));
        Assert.That(calendar.GetYear(new DateOnly(2022, 4, 1)).Year, Is.EqualTo(2022));
    }

    [Test]
    public void DefaultWeekProfile_MatchesExistingIsoWeekRules()
    {
        var calendar = new FiscalCalendar();
        for (var date = new DateOnly(2019, 12, 25); date < new DateOnly(2022, 1, 8); date = date.AddDays(1))
        {
            var fiscal = calendar.GetWeek(date);
            var timestamp = date.ToDateTime(TimeOnly.MinValue);
            var iso = new YearWeek(ISOWeek.GetYear(timestamp), ISOWeek.GetWeekOfYear(timestamp));
            Assert.That(fiscal.Year, Is.EqualTo(iso.Year));
            Assert.That(fiscal.Number, Is.EqualTo(iso.Week));
            Assert.That(fiscal.Equals(iso), Is.True);
        }
        Assert.That(calendar.GetWeekCount(2020), Is.EqualTo(53));
        Assert.That(calendar.GetWeekCount(2021), Is.EqualTo(52));
        Assert.That(calendar.TryCreate(FiscalPeriodKind.Week, 2021, 53, out _), Is.False);
    }

    [Test]
    public void DateMapping_ReturnsContainingPeriodForEveryDateAcrossMultipleCalendars()
    {
        FiscalCalendar[] calendars =
        [new(4, 1, FiscalYearLabel.EndYear), new(10, 15, FiscalYearLabel.StartYear, DayOfWeek.Saturday, FiscalWeekRule.FirstFullWeek),
         new(1, 31, FiscalYearLabel.EndYear, DayOfWeek.Sunday, FiscalWeekRule.ContainsFirstDay),
         new(2, 28, FiscalYearLabel.StartYear, DayOfWeek.Wednesday, FiscalWeekRule.FirstFourDayWeek)];
        foreach (var calendar in calendars)
            foreach (var kind in Enum.GetValues<FiscalPeriodKind>())
                for (var date = new DateOnly(2023, 1, 1); date < new DateOnly(2025, 1, 1); date = date.AddDays(1))
                {
                    var period = calendar.GetPeriod(kind, date);
                    Assert.That(period.Contains(date), Is.True, $"{kind} containing {date}");
                    Assert.That(period.Calendar, Is.SameAs(calendar));
                    Assert.That(calendar.Create(kind, period.Year, period.Number), Is.EqualTo(period));
                    Assert.That(period.Next().StartDate, Is.EqualTo(period.EndDateExclusive));
                    Assert.That(period.Previous().EndDateExclusive, Is.EqualTo(period.StartDate));
                }
    }

    [TestCase(FiscalPeriodKind.Year, 2025, null, "FY2025")]
    [TestCase(FiscalPeriodKind.Semester, 2025, 2, "FY2025-S2")]
    [TestCase(FiscalPeriodKind.Quarter, 2025, 3, "FY2025-Q3")]
    [TestCase(FiscalPeriodKind.Month, 2025, 5, "FY2025-P05")]
    [TestCase(FiscalPeriodKind.Week, 2025, 9, "FY2025-W09")]
    public void DefaultFormats_RoundTripThroughExtensibleDefinitions(FiscalPeriodKind kind, int year, int? number, string text)
    {
        var value = April.Create(kind, year, number);
        var definition = April.GetDefinition(kind);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.ToString(), Is.EqualTo(text));
            Assert.That(April.Parse(kind, text).Value, Is.EqualTo(value.Value));
            Assert.That(April.Parse(kind, text.AsSpan()).Value, Is.EqualTo(value.Value));
            Assert.That(April.Parse(kind, System.Text.Encoding.UTF8.GetBytes(text)).Value, Is.EqualTo(value.Value));
            Assert.That(April.TryParse(kind, text, null, out var parsed), Is.True);
            Assert.That(parsed.Calendar, Is.SameAs(April));
            Assert.That(parsed.Definition, Is.SameAs(definition));
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(definition.Parse(text).Value, Is.EqualTo(value.Value));
            Assert.That(definition.Create(value.Value).StartDate, Is.EqualTo(value.StartDate));
        }
    }

    [Test]
    public void ExplicitFormat_UsesScopedTokensAndRetainsProfile()
    {
        const string pattern = "P{fiscalNumberPadded}/{fiscalYear}";
        var value = April.GetMonth(2025, 3);
        var text = value.ToString(pattern, CultureInfo.InvariantCulture);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Is.EqualTo("P03/2025"));
            Assert.That(April.ParseExact(FiscalPeriodKind.Month, text, pattern).Value, Is.EqualTo(value.Value));
            Assert.That(April.ParseExact(FiscalPeriodKind.Month, text.AsSpan(), pattern).Value, Is.EqualTo(value.Value));
            Assert.That(April.ParseExact(FiscalPeriodKind.Month, "P03/2025"u8, pattern).Value, Is.EqualTo(value.Value));
            Assert.That(April.TryParseExact(FiscalPeriodKind.Month, "P03/2025"u8, pattern, null, out var parsed), Is.True);
            Assert.That(parsed.Calendar, Is.SameAs(April));
            Assert.That(parsed, Is.EqualTo(value));
            Assert.That(() => April.ParseExact(FiscalPeriodKind.Month, "2025", "{fiscalYear}"), Throws.TypeOf<ArgumentException>());
        }
    }

    [Test]
    public void Navigation_UsesFiscalComponentsAndPreservesProfile()
    {
        INavigablePeriod<FiscalPeriod> quarter = April.GetQuarter(2025, 4);
        var next = quarter.Next();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(next.Calendar, Is.SameAs(April));
            Assert.That(next.Kind, Is.EqualTo(FiscalPeriodKind.Quarter));
            Assert.That(next.Value, Is.EqualTo(new FiscalPeriodComponents(2026, 1)));
            Assert.That(next.Previous(), Is.EqualTo(quarter));
            Assert.That(next.Navigate(-5), Is.EqualTo(April.GetQuarter(2024, 4)));
            Assert.That(April.GetMonth(2025, 12).Navigate(2).Value, Is.EqualTo(new FiscalPeriodComponents(2026, 2)));
            Assert.That(April.GetSemester(2025, 2).Next().Value, Is.EqualTo(new FiscalPeriodComponents(2026, 1)));
            Assert.That(April.GetYear(2025).Navigate(2).Year, Is.EqualTo(2027));
            Assert.That(April.GetWeek(2025, 1).Navigate(60).StartDate, Is.EqualTo(April.GetWeek(2025, 1).StartDate.AddDays(420)));
            Assert.That(next.Navigate(0).Calendar, Is.SameAs(April));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => next.Navigate(int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => April.GetWeek(2025, 1).Navigate(int.MinValue));
    }

    [Test]
    public void EqualityAndComparison_UseCanonicalBoundsAcrossCalendarsAndKinds()
    {
        var startLabelled = new FiscalCalendar(4, 1);
        var year = April.GetYear(2025);
        var same = startLabelled.GetYear(2024);
        var differentYear = startLabelled.GetYear(2025);
        var quarter = April.GetQuarter(2025, 1);
        ICalendarPeriod equivalent = new CustomPeriod(year.StartDate, year.EndDateExclusive);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(year == same, Is.True);
            Assert.That(year != differentYear, Is.True);
            Assert.That(year.CompareTo(same), Is.Zero);
            Assert.That(year < differentYear, Is.True);
            Assert.That(year > quarter, Is.True);
            Assert.That(year.Equals(equivalent), Is.True);
            Assert.That(equivalent.Equals(year), Is.True);
            Assert.That(year.GetHashCode(), Is.EqualTo(equivalent.GetHashCode()));
            Assert.That(year.Contains(quarter), Is.True);
            Assert.That(year.Intersect(quarter), Is.EqualTo(quarter));
            Assert.That(year.ToDatePeriod(), Is.EqualTo(equivalent));
        }
    }

    [TestCase(0, 1)]
    [TestCase(13, 1)]
    [TestCase(4, 31)]
    [TestCase(2, 29)]
    [TestCase(1, 0)]
    public void InvalidStartDates_AreRejected(int month, int day)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new FiscalCalendar(month, day));

    [Test]
    public void InvalidCalendarOptions_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FiscalCalendar(yearLabel: (FiscalYearLabel)10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FiscalCalendar(firstDayOfWeek: (DayOfWeek)10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FiscalCalendar(weekRule: (FiscalWeekRule)10));
    }

    [TestCase(FiscalPeriodKind.Year, 2025, 1, "FY0000")]
    [TestCase(FiscalPeriodKind.Semester, 2025, 3, "FY2025-S3")]
    [TestCase(FiscalPeriodKind.Quarter, 2025, 5, "FY2025-Q5")]
    [TestCase(FiscalPeriodKind.Month, 2025, 13, "FY2025-P13")]
    [TestCase(FiscalPeriodKind.Week, 2025, 54, "FY2025-W54")]
    public void InvalidComponents_ProducePredictableErrors(FiscalPeriodKind kind, int year, int number, string input)
    {
        Assert.That(April.TryCreate(kind, year, number, out _), Is.False);
        Assert.That(() => April.Create(kind, year, number), Throws.TypeOf<ArgumentException>());
        Assert.That(April.TryParse(kind, input, null, out _), Is.False);
        Assert.Throws<FormatException>(() => April.Parse(kind, input));
    }

    [Test]
    public void UnrepresentableBounds_AreRejectedAndRepresentableSubdivisionsRemainAvailable()
    {
        var calendar = new FiscalCalendar();
        Assert.That(calendar.GetMonth(9999, 11).LastDate, Is.EqualTo(new DateOnly(9999, 11, 30)));
        Assert.That(calendar.TryCreate(FiscalPeriodKind.Year, 9999, null, out _), Is.False);
        Assert.That(calendar.TryCreate(FiscalPeriodKind.Month, 9999, 12, out _), Is.False);
        Assert.That(April.TryCreate(FiscalPeriodKind.Year, 1, null, out _), Is.False);
        Assert.That(calendar.GetWeek(1, 1).StartDate, Is.EqualTo(DateOnly.MinValue));
        Assert.That(() => calendar.GetWeek(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(calendar.GetWeek(new DateOnly(9999, 1, 4)).Contains(new DateOnly(9999, 1, 4)), Is.True);
    }

    [TestCase(4, 4, 5)]
    [TestCase(4, 5, 4)]
    [TestCase(5, 4, 4)]
    public void ExtensibleComponents_CanDescribeRetailPeriodsAndLeapWeeks(int first, int second, int third)
    {
        var weeks = new FiscalCalendar(2, 1, FiscalYearLabel.StartYear, DayOfWeek.Sunday, FiscalWeekRule.FirstFourDayWeek);
        int[] pattern = [first, second, third];
        var retail = new PeriodDefinition<FiscalPeriodComponents>("RetailPeriod",
            weeks.GetDefinition(FiscalPeriodKind.Month).Components, "FY{fiscalYear}-P{fiscalNumberPadded}",
            value =>
            {
                var number = value.Number!.Value;
                var position = (number - 1) % 3;
                var offset = (((number - 1) / 3) * 13) + pattern.Take(position).Sum();
                var length = pattern[position] + (number == 12 ? weeks.GetWeekCount(value.Year) - 52 : 0);
                var start = weeks.GetWeek(value.Year, offset + 1);
                var end = start.Navigate(length - 1);
                return (start.StartDate, end.EndDateExclusive);
            }, validate: value => value.Number is >= 1 and <= 12 ? null : "Invalid retail period.");

        foreach (var year in new[] { 2023, 2024 })
        {
            var periods = Enumerable.Range(1, 12).Select(number => retail.Create(new(year, number))).ToArray();
            Assert.That(periods[0].StartDate, Is.EqualTo(weeks.GetWeek(year, 1).StartDate));
            Assert.That(periods[^1].EndDateExclusive, Is.EqualTo(weeks.GetWeek(year + 1, 1).StartDate));
            Assert.That(periods.Sum(period => period.Days), Is.EqualTo(weeks.GetWeekCount(year) * 7));
            Assert.That(periods[0].Days, Is.EqualTo(first * 7));
            Assert.That(periods[1].Days, Is.EqualTo(second * 7));
            Assert.That(periods[2].Days, Is.EqualTo(third * 7));
            Assert.That(periods[^1].Days, Is.EqualTo((third + (year == 2023 ? 1 : 0)) * 7));
            for (var index = 1; index < periods.Length; index++)
                Assert.That(periods[index - 1].Meets(periods[index]), Is.True);
        }
        Assert.That(retail.Parse("FY2023-P12").Days, Is.EqualTo((third + 1) * 7));
        Assert.That(retail.TryParse("FY2023-P13", null, out _), Is.False);
    }

    [TestCase(FiscalPeriodKind.Year, "FY20\0\0")]
    [TestCase(FiscalPeriodKind.Year, "FY2025extra")]
    [TestCase(FiscalPeriodKind.Month, "FY2025-P1")]
    [TestCase(FiscalPeriodKind.Week, "FY2025-W1\0")]
    public void MalformedNumericTokens_AreRejected(FiscalPeriodKind kind, string input)
    {
        Assert.That(April.TryParse(kind, input, null, out _), Is.False);
        Assert.Throws<FormatException>(() => April.Parse(kind, input));
    }
}
