using System.Globalization;
using Chrononuensis.Extensions;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodDefinitionTests
{
    private readonly record struct AcademicTerm(int Year, int Term);

    private static readonly PeriodFormatToken<AcademicTerm> YearToken = new("academicYear",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
        {
            result = default;
            consumed = 4;
            if (input.Length < consumed || !int.TryParse(input[..consumed], NumberStyles.None, provider, out var year))
                return false;
            result = value with { Year = year };
            return true;
        }, static (value, provider) => value.Year.ToString("D4", provider));

    private static readonly PeriodFormatToken<AcademicTerm> NumericTerm = new("term",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
        {
            result = default;
            consumed = 1;
            if (input.IsEmpty || input[0] is < '0' or > '9')
                return false;
            result = value with { Term = input[0] - '0' };
            return true;
        }, static (value, provider) => value.Term.ToString(provider));

    private static readonly string[] TermNames = ["Autumn", "Spring", "Summer"];

    private static readonly PeriodFormatToken<AcademicTerm> NamedTerm = new("termName",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
        {
            for (var index = 0; index < TermNames.Length; index++)
                if (input.StartsWith(TermNames[index], StringComparison.Ordinal))
                {
                    result = value with { Term = index + 1 };
                    consumed = TermNames[index].Length;
                    return true;
                }
            result = default;
            consumed = 0;
            return false;
        }, static (value, _) => TermNames[value.Term - 1]);

    private static readonly PeriodComponent<AcademicTerm> YearComponent = PeriodComponent<AcademicTerm>.Create(
        nameof(AcademicTerm.Year), static value => value.Year, [YearToken],
        static year => year is >= 1 and <= 9999 ? null : "Year must be between 1 and 9999.");

    private static readonly PeriodComponent<AcademicTerm> TermComponent = PeriodComponent<AcademicTerm>.Create(
        nameof(AcademicTerm.Term), static value => value.Term, [NumericTerm, NamedTerm],
        static term => term is >= 1 and <= 3 ? null : "Term must be between 1 and 3.");

    private static readonly PeriodDefinition<AcademicTerm> Definition = new("AcademicTerm", [YearComponent, TermComponent],
        "{academicYear}-T{term}", ResolveBounds,
        validate: static value => value is { Year: 2020, Term: 3 } ? "The summer 2020 term was cancelled." : null);

    private static (DateOnly StartDate, DateOnly EndDateExclusive) ResolveBounds(AcademicTerm value)
    {
        var start = new DateOnly(value.Year, 9, 1).AddMonths((value.Term - 1) * 4);
        return (start, start.AddMonths(4));
    }

    [Test]
    public void CreateAndParse_PreserveDefinitionAndComponents()
    {
        var value = new AcademicTerm(2023, 2);
        var period = Definition.Create(value);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Definition, Is.SameAs(Definition));
            Assert.That(period.Value, Is.EqualTo(value));
            Assert.That(Definition.Name, Is.EqualTo("AcademicTerm"));
            Assert.That(Definition.DefaultFormat, Is.EqualTo("{academicYear}-T{term}"));
            Assert.That(Definition.Components.Select(component => component.Name), Is.EqualTo(new[] { "Year", "Term" }));
            Assert.That(Definition.Components.Select(component => component.ValueType), Is.All.EqualTo(typeof(int)));
            Assert.That(period.ToString(), Is.EqualTo("2023-T2"));
            Assert.That(Definition.Parse("2023-T2").Value, Is.EqualTo(value));
            Assert.That(Definition.Parse("2023-T2".AsSpan()).Value, Is.EqualTo(value));
            Assert.That(Definition.Parse("2023-T2"u8).Value, Is.EqualTo(value));
            Assert.That(Definition.TryParse("2023-T2", null, out var parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
            Assert.That(Definition.TryParse("2023-T2".AsSpan(), null, out parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
            Assert.That(Definition.TryParse("2023-T2"u8, null, out parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
        }
    }

    [Test]
    public void AlternativeFormat_UsesDifferentTokensAndComponentOrder()
    {
        const string pattern = "{termName}/{academicYear}";
        var value = new AcademicTerm(2025, 3);
        var period = Definition.Create(value);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.ToString(pattern), Is.EqualTo("Summer/2025"));
            Assert.That(Definition.ParseExact("Summer/2025", pattern).Value, Is.EqualTo(value));
            Assert.That(Definition.ParseExact("Summer/2025".AsSpan(), pattern).Value, Is.EqualTo(value));
            Assert.That(Definition.ParseExact("Summer/2025"u8, pattern).Value, Is.EqualTo(value));
            Assert.That(Definition.TryParseExact("Summer/2025", pattern, null, out var parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
            Assert.That(Definition.TryParseExact("Summer/2025".AsSpan(), pattern, null, out parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
            Assert.That(Definition.TryParseExact("Summer/2025"u8, pattern, null, out parsed), Is.True);
            Assert.That(parsed!.Value, Is.EqualTo(value));
        }
    }

    [Test]
    public void CalendarBounds_RespectLeapYearAndPeriodAlgebra()
    {
        var period = Definition.Parse("2023-T2");
        var next = Definition.Parse("2023-T3");
        ICalendarPeriod month = new YearMonth(2024, 2);
        ICalendarPeriod calendar = period;
        IPeriod<DateOnly> dates = period;
        var equivalent = new CustomPeriod(new DateOnly(2024, 1, 1), new DateOnly(2024, 5, 1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.StartDate, Is.EqualTo(new DateOnly(2024, 1, 1)));
            Assert.That(period.EndDateExclusive, Is.EqualTo(new DateOnly(2024, 5, 1)));
            Assert.That(period.FirstDate, Is.EqualTo(period.StartDate));
            Assert.That(period.LastDate, Is.EqualTo(new DateOnly(2024, 4, 30)));
            Assert.That(period.LowerBound, Is.EqualTo(new DateTime(2024, 1, 1)));
            Assert.That(period.UpperBound, Is.EqualTo(new DateTime(2024, 5, 1)));
            Assert.That(period.Days, Is.EqualTo(121));
            Assert.That(period.Contains(month), Is.True);
            Assert.That(period.Contains(period.EndDateExclusive), Is.False);
            Assert.That(calendar.Intersect(month), Is.EqualTo(month));
            Assert.That(dates.Intersect(month), Is.EqualTo(month));
            Assert.That(dates.Contains(new DateOnly(2024, 2, 29)), Is.True);
            Assert.That(period.Meets(next), Is.True);
            Assert.That(period.Gap(next), Is.Zero);
            Assert.That(period.Span(next).Days, Is.EqualTo(period.Days + next.Days));
            Assert.That(period.ToDatePeriod(), Is.EqualTo(equivalent));
        }
    }

    [Test]
    public void EqualityAndComparison_UseCanonicalBoundsAcrossDefinitions()
    {
        var period = Definition.Create(new AcademicTerm(2023, 2));
        var otherDefinition = new PeriodDefinition<AcademicTerm>("Other", [YearComponent, TermComponent],
            "{academicYear}/{term}", ResolveBounds, componentComparer: Comparer<AcademicTerm>.Create((left, right) => right.Term.CompareTo(left.Term)));
        var same = otherDefinition.Create(period.Value);
        var later = otherDefinition.Create(new AcademicTerm(2023, 3));
        var equivalent = new CustomPeriod(period.StartDate, period.EndDateExclusive);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period == same, Is.True);
            Assert.That(period != later, Is.True);
            Assert.That(period.Equals(equivalent), Is.True);
            Assert.That(equivalent.Equals(period), Is.True);
            Assert.That(period.GetHashCode(), Is.EqualTo(equivalent.GetHashCode()));
            Assert.That(period.CompareTo(same), Is.Zero);
            Assert.That(period.CompareTo(later), Is.LessThan(0));
            Assert.That(later.CompareTo(period), Is.GreaterThan(0));
            Assert.That(Definition.CompareComponents(period.Value, later.Value), Is.LessThan(0));
            Assert.That(otherDefinition.CompareComponents(period.Value, later.Value), Is.GreaterThan(0));
            Assert.That(period == null, Is.False);
        }
    }

    [TestCase("0000-T1", "Year")]
    [TestCase("2025-T0", "Term")]
    [TestCase("2025-T4", "Term")]
    [TestCase("2020-T3", "cancelled")]
    [TestCase("9999-T1", "date bounds")]
    public void InvalidComponentsOrBounds_ProduceValidationErrors(string input, string message)
    {
        Assert.That(() => Definition.Parse(input), Throws.TypeOf<FormatException>().With.Message.Contains(message));
        Assert.That(Definition.TryParse(input, null, out var period), Is.False);
        Assert.That(period, Is.Null);
    }

    [TestCase("2025-T4")]
    [TestCase("2020-T3")]
    [TestCase("2025-T2extra")]
    public void Utf8TryParse_InvalidInputReturnsNull(string input)
    {
        Assert.That(Definition.TryParse(System.Text.Encoding.UTF8.GetBytes(input), null, out var period), Is.False);
        Assert.That(period, Is.Null);
    }

    [Test]
    public void CreateAndExactParsing_ValidateAllComponentsAndConstraints()
    {
        var invalid = new AcademicTerm(2020, 3);
        Assert.That(() => Definition.Create(invalid), Throws.TypeOf<ArgumentException>().With.Message.Contains("cancelled"));
        Assert.That(Definition.TryCreate(invalid, out var period), Is.False);
        Assert.That(period, Is.Null);
        Assert.That(() => Definition.ParseExact("Summer/2020", "{termName}/{academicYear}"), Throws.TypeOf<FormatException>().With.Message.Contains("cancelled"));
        Assert.That(Definition.TryParseExact("Summer/2020"u8, "{termName}/{academicYear}", null, out period), Is.False);
        Assert.That(period, Is.Null);
    }

    [Test]
    public void EmptyAndReversedDateBounds_AreRejected()
    {
        var date = new DateOnly(2025, 1, 1);
        var empty = new PeriodDefinition<AcademicTerm>("Empty", [YearComponent, TermComponent], "{academicYear}-{term}", _ => (date, date));
        var reversed = new PeriodDefinition<AcademicTerm>("Reversed", [YearComponent, TermComponent], "{academicYear}-{term}", _ => (date, date.AddDays(-1)));
        Assert.That(() => empty.Create(new(2025, 1)), Throws.TypeOf<ArgumentException>().With.Message.Contains("date bounds"));
        Assert.That(reversed.TryCreate(new(2025, 1), out var period), Is.False);
        Assert.That(period, Is.Null);
    }

    [TestCase("{academicYear}", "Term")]
    [TestCase("{term}/{termName}/{academicYear}", "Term")]
    [TestCase("{academicYear}/{unknown}", "unknown")]
    public void InvalidFormats_AreRejectedAtDefinitionAndUsage(string pattern, string message)
    {
        Assert.That(() => new PeriodDefinition<AcademicTerm>("Invalid", [YearComponent, TermComponent], pattern, ResolveBounds),
            Throws.TypeOf<ArgumentException>().With.Message.Contains(message));
        Assert.That(() => Definition.TryParseExact("2025-T2", pattern, null, out _), Throws.TypeOf<ArgumentException>().With.Message.Contains(message));
        Assert.That(() => Definition.Create(new(2025, 2)).ToString(pattern), Throws.TypeOf<ArgumentException>().With.Message.Contains(message));
    }

    [Test]
    public void InvalidSchema_RejectsEmptyComponentsAndCollisions()
    {
        Assert.That(() => PeriodComponent<AcademicTerm>.Create("Empty", term => term.Term, []), Throws.TypeOf<ArgumentException>());
        Assert.That(() => new PeriodDefinition<AcademicTerm>("Empty", [], "{term}", ResolveBounds), Throws.TypeOf<ArgumentException>());
        var duplicateComponent = PeriodComponent<AcademicTerm>.Create("Term", term => term.Term, [NamedTerm]);
        Assert.That(() => new PeriodDefinition<AcademicTerm>("Duplicate", [TermComponent, duplicateComponent], "{term}", ResolveBounds),
            Throws.TypeOf<ArgumentException>().With.Message.Contains("Component 'Term'"));
        var duplicateToken = PeriodComponent<AcademicTerm>.Create("other", term => term.Term, [NumericTerm]);
        Assert.That(() => new PeriodDefinition<AcademicTerm>("Duplicate", [TermComponent, duplicateToken], "{term}", ResolveBounds),
            Throws.TypeOf<ArgumentException>().With.Message.Contains("Token 'term'"));
    }

    [Test]
    public void Definitions_SnapshotComponentAndTokenCollections()
    {
        PeriodFormatToken<AcademicTerm>[] tokens = [NumericTerm];
        var component = PeriodComponent<AcademicTerm>.Create("Term", value => value.Term, tokens);
        PeriodComponent<AcademicTerm>[] components = [YearComponent, component];
        var definition = new PeriodDefinition<AcademicTerm>("AcademicTerm", components, "{academicYear}-{term}", ResolveBounds);
        tokens[0] = NamedTerm;
        components[1] = YearComponent;
        Assert.That(definition.ParseExact("T2/2025", "T{term}/{academicYear}").Value, Is.EqualTo(new AcademicTerm(2025, 2)));
        Assert.That(definition.Components[1], Is.SameAs(component));
        Assert.That(component.Tokens[0], Is.SameAs(NumericTerm));
    }

    [Test]
    public void SameComponentsWithDifferentDateDefinitions_RetainTheirOwnBounds()
    {
        var shifted = new PeriodDefinition<AcademicTerm>("Shifted", [YearComponent, TermComponent], Definition.DefaultFormat,
            value =>
            {
                var (start, end) = ResolveBounds(value);
                return (start, end.AddDays(1));
            });
        var standard = Definition.Parse("2023-T2");
        var extended = shifted.Parse("2023-T2");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(extended.Definition, Is.SameAs(shifted));
            Assert.That(standard.Definition, Is.SameAs(Definition));
            Assert.That(extended.Value, Is.EqualTo(standard.Value));
            Assert.That(extended.StartDate, Is.EqualTo(standard.StartDate));
            Assert.That(extended.EndDateExclusive, Is.EqualTo(standard.EndDateExclusive.AddDays(1)));
            Assert.That(extended.Equals(standard), Is.False);
            Assert.That(extended.CompareTo(standard), Is.GreaterThan(0));
        }
    }

    private readonly record struct ReportingCycle(int Year, DayOfWeek StartDay);

    [Test]
    public void TypedComponents_CanHaveDifferentValueTypes()
    {
        var year = new PeriodFormatToken<ReportingCycle>("yearNumber",
            static (ReadOnlySpan<char> input, IFormatProvider provider, ReportingCycle value, out ReportingCycle result, out int consumed) =>
            {
                consumed = 4;
                result = default;
                if (input.Length < consumed || !int.TryParse(input[..consumed], NumberStyles.None, provider, out var number))
                    return false;
                result = value with { Year = number };
                return true;
            }, static (value, provider) => value.Year.ToString("D4", provider));
        var day = new PeriodFormatToken<ReportingCycle>("startDay",
            static (ReadOnlySpan<char> input, IFormatProvider provider, ReportingCycle value, out ReportingCycle result, out int consumed) =>
            {
                consumed = input.Length;
                result = default;
                if (!Enum.TryParse<DayOfWeek>(input, out var parsed))
                    return false;
                result = value with { StartDay = parsed };
                return true;
            }, static (value, _) => value.StartDay.ToString());
        var definition = new PeriodDefinition<ReportingCycle>("ReportingCycle",
            [PeriodComponent<ReportingCycle>.Create("Year", value => value.Year, [year]),
             PeriodComponent<ReportingCycle>.Create("StartDay", value => value.StartDay, [day],
                value => Enum.IsDefined(value) ? null : "Invalid day of week.")],
            "{yearNumber}-{startDay}", value =>
            {
                var start = new DateOnly(value.Year, 1, 1);
                start = start.AddDays(((int)value.StartDay - (int)start.DayOfWeek + 7) % 7);
                return (start, start.AddDays(7));
            });
        var period = definition.Parse("2025-Monday");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(definition.Components[0].ValueType, Is.EqualTo(typeof(int)));
            Assert.That(definition.Components[1].ValueType, Is.EqualTo(typeof(DayOfWeek)));
            Assert.That(period.Value, Is.EqualTo(new ReportingCycle(2025, DayOfWeek.Monday)));
            Assert.That(period.StartDate, Is.EqualTo(new DateOnly(2025, 1, 6)));
            Assert.That(period.Days, Is.EqualTo(7));
            Assert.That(period.ToString(), Is.EqualTo("2025-Monday"));
            Assert.That(definition.TryParse("2025-9", null, out _), Is.False);
        }
    }
}
