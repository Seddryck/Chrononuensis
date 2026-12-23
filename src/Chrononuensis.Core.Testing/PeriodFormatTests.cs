using System.Globalization;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodFormatTests
{
    private readonly record struct AcademicTerm(int AcademicYear, int Term);

    private static readonly PeriodFormatToken<AcademicTerm> AcademicYear = new("academicYear",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
        {
            consumed = 4;
            result = default;
            if (input.Length < consumed || !int.TryParse(input[..consumed], NumberStyles.None, provider, out var year) || year < 1)
                return false;
            result = value with { AcademicYear = year };
            return true;
        },
        static (value, provider) => value.AcademicYear.ToString("D4", provider));

    private static readonly PeriodFormatToken<AcademicTerm> Term = new("term",
        static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
        {
            consumed = 1;
            result = default;
            if (input.IsEmpty || input[0] is < '1' or > '3')
                return false;
            result = value with { Term = input[0] - '0' };
            return true;
        },
        static (value, provider) => value.Term.ToString(provider));

    [Test]
    public void ParseAndFormat_CustomTokens_RoundTrip()
    {
        var format = new PeriodFormat<AcademicTerm>("{academicYear}-'T'{term}", [AcademicYear, Term]);
        var value = new AcademicTerm(2025, 2);

        Assert.Multiple(() =>
        {
            Assert.That(format.Format(value), Is.EqualTo("2025-T2"));
            Assert.That(format.Parse("2025-T2"), Is.EqualTo(value));
            Assert.That(format.Parse("2025-T2"u8), Is.EqualTo(value));
            Assert.That(format.TryParse("2025-T2"u8, null, out var parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(value));
        });
    }

    [Test]
    public void AlternativeFormat_UsesSameTokensAndQuotedLiterals()
    {
        var format = new PeriodFormat<AcademicTerm>("'{T}'{term}/{academicYear}", [Term, AcademicYear]);
        var value = new AcademicTerm(2025, 3);
        Assert.That(format.Format(value), Is.EqualTo("{T}3/2025"));
        Assert.That(format.Parse("{T}3/2025"), Is.EqualTo(value));
    }

    [TestCase("2025-T9")]
    [TestCase("2025-T2extra")]
    [TestCase("2025-X2")]
    [TestCase("2025-T")]
    [TestCase("")]
    public void InvalidInput_FailsWithoutPartialValue(string input)
    {
        var format = new PeriodFormat<AcademicTerm>("{academicYear}-T{term}", [AcademicYear, Term]);
        Assert.That(format.TryParse(input, null, out var value), Is.False);
        Assert.That(value, Is.EqualTo(default(AcademicTerm)));
        Assert.Throws<FormatException>(() => format.Parse(input));
    }

    [TestCase("{missing}")]
    [TestCase("{term")]
    [TestCase("term}")]
    [TestCase("'{term}")]
    [TestCase("literal")]
    public void InvalidFormat_Throws(string pattern)
        => Assert.Throws<ArgumentException>(() => new PeriodFormat<AcademicTerm>(pattern, [AcademicYear, Term]));

    [Test]
    public void Registration_RejectsDuplicateAndReservedNames()
    {
        var reserved = new PeriodFormatToken<AcademicTerm>("yyyy", AcademicYear.Parser, AcademicYear.Formatter);
        Assert.Throws<ArgumentException>(() => new PeriodFormat<AcademicTerm>("{term}", [Term, Term]));
        Assert.Throws<ArgumentException>(() => new PeriodFormat<AcademicTerm>("{yyyy}", [reserved]));
    }

    [Test]
    public void InvalidConsumedCount_Throws()
    {
        var broken = new PeriodFormatToken<AcademicTerm>("broken",
            static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
            {
                result = value;
                consumed = input.Length + 1;
                return true;
            }, Term.Formatter);
        var format = new PeriodFormat<AcademicTerm>("{broken}", [broken]);
        Assert.Throws<InvalidOperationException>(() => format.TryParse("x", null, out _));
    }

    [Test]
    public void FormatsWithSameTokenName_HaveIndependentCallbacks()
    {
        var alternate = new PeriodFormatToken<AcademicTerm>("term", Term.Parser, static (value, _) => $"T{value.Term}");
        var standard = new PeriodFormat<AcademicTerm>("{term}", [Term]);
        var custom = new PeriodFormat<AcademicTerm>("{term}", [alternate]);
        Assert.That(standard.Format(new AcademicTerm(2025, 2)), Is.EqualTo("2"));
        Assert.That(custom.Format(new AcademicTerm(2025, 2)), Is.EqualTo("T2"));
    }

    [Test]
    public void InvalidUtf8_FailsWithoutPartialValue()
    {
        var format = new PeriodFormat<AcademicTerm>("{term}", [Term]);
        byte[] invalid = [0xff];
        Assert.That(format.TryParse(invalid, null, out var value), Is.False);
        Assert.That(value, Is.EqualTo(default(AcademicTerm)));
        Assert.Throws<FormatException>(() => format.Parse(invalid));
    }

    [Test]
    public void ExplicitProvider_ReachesBothCallbacks()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var token = new PeriodFormatToken<AcademicTerm>("localizedTerm",
            static (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm value, out AcademicTerm result, out int consumed) =>
            {
                var name = DateTimeFormatInfo.GetInstance(provider).GetMonthName(2);
                result = value with { Term = 2 };
                consumed = name.Length;
                return input.StartsWith(name, StringComparison.Ordinal);
            }, static (_, provider) => DateTimeFormatInfo.GetInstance(provider).GetMonthName(2));
        var format = new PeriodFormat<AcademicTerm>("{localizedTerm}", [token]);
        var value = new AcademicTerm(0, 2);
        Assert.That(format.Format(value, culture), Is.EqualTo("février"));
        Assert.That(format.Parse("février", culture), Is.EqualTo(value));
        Assert.That(format.Parse("février"u8, culture), Is.EqualTo(value));
    }

    [Test]
    public void InvalidTokenName_Throws()
        => Assert.Throws<ArgumentException>(() => new PeriodFormatToken<AcademicTerm>("with space", Term.Parser, Term.Formatter));
}
