using System;
using System.Globalization;
using Chrononuensis;

namespace AcademicPeriods;

public readonly record struct AcademicTermComponents(int AcademicYear, int Term);

public static class AcademicSchema
{
    private static readonly PeriodFormatToken<AcademicTermComponents> YearToken = new("academicYear",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTermComponents value,
            out AcademicTermComponents result, out int consumed) =>
        {
            result = default;
            consumed = 4;
            if (input.Length < consumed || !int.TryParse(input[..consumed], NumberStyles.None, provider, out var year))
                return false;
            result = value with { AcademicYear = year };
            return true;
        }, static (value, provider) => value.AcademicYear.ToString("D4", provider));

    private static readonly PeriodFormatToken<AcademicTermComponents> TermToken = new("term",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTermComponents value,
            out AcademicTermComponents result, out int consumed) =>
        {
            result = default;
            consumed = 1;
            if (input.IsEmpty || input[0] is < '0' or > '9')
                return false;
            result = value with { Term = input[0] - '0' };
            return true;
        }, static (value, provider) => value.Term.ToString(provider));

    [GeneratePeriod("AcademicTerm")]
    public static PeriodDefinition<AcademicTermComponents> Term { get; } = new(
        "AcademicTerm",
        [PeriodComponent<AcademicTermComponents>.Create(nameof(AcademicTermComponents.AcademicYear), value => value.AcademicYear, [YearToken],
            year => year is >= 1 and <= 9998 ? null : "Academic year must be between 1 and 9998."),
         PeriodComponent<AcademicTermComponents>.Create(nameof(AcademicTermComponents.Term), value => value.Term, [TermToken],
            term => term is >= 1 and <= 3 ? null : "Term must be between 1 and 3.")],
        "{academicYear}-T{term}",
        static value =>
        {
            var start = new DateOnly(value.AcademicYear, 9, 1).AddMonths((value.Term - 1) * 4);
            return (start, start.AddMonths(4));
        },
        validate: static value => value is { AcademicYear: 2020, Term: 3 } ? "The summer 2020 term was cancelled." : null);
}

public static class Program
{
    public static void Main()
    {
        var spring = AcademicTerm.Parse("2023-T2");
        var summer = new AcademicTerm(new(2023, 3));
        var alternate = AcademicTerm.ParseExact("T2/2023", "T{term}/{academicYear}");
        ICalendarPeriod calendar = spring;
        Console.WriteLine($"{spring}: {spring.StartDate:yyyy-MM-dd} to {spring.LastDate:yyyy-MM-dd} ({spring.Days} days)");
        Console.WriteLine(spring.ToString("T{term}/{academicYear}"));

        Require(spring.Value == new AcademicTermComponents(2023, 2), "Typed components");
        Require(spring == alternate && spring.Equals(new CustomPeriod(spring.StartDate, spring.EndDateExclusive)), "Canonical equality");
        Require(spring.CompareTo(summer) < 0 && calendar.ImmediatelyPrecedes(summer), "Comparison and period algebra");
        Require(spring.Days == 121 && spring.StartDate == new DateOnly(2024, 1, 1) && spring.EndDateExclusive == new DateOnly(2024, 5, 1), "Leap-year bounds");
        Require(AcademicTerm.Parse("2023-T2"u8) == spring && AcademicTerm.Parse("2023-T2".AsSpan()) == spring, "Span parsing");
        Require(ParseFromContract<AcademicTerm>("2023-T2") == spring, "IParsable contract");
        Require(AcademicTerm.TryParseExact("T2/2023"u8, "T{term}/{academicYear}", null, out var parsed) && parsed == spring, "Explicit UTF-8 parsing");
        Require(!AcademicTerm.TryParse("2023-T4", null, out _), "Component validation");
        Require(!AcademicTerm.TryCreate(new(2020, 3), out _), "Cross-component validation");
        Require(AcademicTerm.Definition == AcademicSchema.Term, "Shared runtime definition");
    }

    private static T ParseFromContract<T>(string input) where T : IParsable<T> => T.Parse(input, CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
