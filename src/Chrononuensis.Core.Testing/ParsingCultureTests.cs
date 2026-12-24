using System.Globalization;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class ParsingCultureTests
{
    [TestCase("2025-Jan", "yyyy-MMM", "", 1)]
    [TestCase("2025-January", "yyyy-MMMM", "en-US", 1)]
    [TestCase("2025-janv.", "yyyy-MMM", "fr-FR", 1)]
    [TestCase("2025-janvier", "yyyy-MMMM", "fr-FR", 1)]
    public void Parse_MonthName_UsesProvider(string input, string format, string cultureName, int expectedMonth)
    {
        var culture = string.IsNullOrEmpty(cultureName)
            ? CultureInfo.InvariantCulture
            : CultureInfo.GetCultureInfo(cultureName);

        Assert.That(YearMonth.Parse(input, format, culture), Is.EqualTo(new YearMonth(2025, expectedMonth)));
    }

    [TestCase("5 январь 2026", "d MMMM yyyy", "ru-RU")]
    [TestCase("5 января 2026", "d MMMM yyyy", "ru-RU")]
    [TestCase("январь 05 2026", "MMMM dd yyyy", "ru-RU")]
    [TestCase("января 05 2026", "MMMM dd yyyy", "ru-RU")]
    [TestCase("5 tammikuu 2026", "d MMMM yyyy", "fi-FI")]
    [TestCase("5 tammikuuta 2026", "d MMMM yyyy", "fi-FI")]
    [TestCase("5 tammi 2026", "d MMM yyyy", "fi-FI")]
    [TestCase("5 tammik. 2026", "d MMM yyyy", "fi-FI")]
    [TestCase("5 January 2026", "d MMMM yyyy", "en-US")]
    public void Parse_MonthDay_AcceptsBothMonthForms(string input, string format, string cultureName)
        => Assert.That(MonthDay.Parse(input, format, CultureInfo.GetCultureInfo(cultureName)),
            Is.EqualTo(new MonthDay(1, 5)));

    [TestCase("январь", "ru-RU", 1)]
    [TestCase("января", "ru-RU", 1)]
    [TestCase("červenec", "cs-CZ", 7)]
    [TestCase("července", "cs-CZ", 7)]
    public void Parse_WithoutDay_AcceptsBothMonthForms(string name, string cultureName, int month)
        => Assert.That(YearMonth.Parse($"{name} 2026", "MMMM yyyy", CultureInfo.GetCultureInfo(cultureName)),
            Is.EqualTo(new YearMonth(2026, month)));

    [Test]
    public void TryParse_CustomMonthNames_PreservesPositionsAcrossEmptyEntries()
    {
        var provider = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        var names = provider.MonthNames;
        names[0] = "";
        provider.MonthNames = names;
        var genitives = provider.MonthGenitiveNames;
        genitives[1] = "Second";
        provider.MonthGenitiveNames = genitives;

        Assert.That(YearMonth.TryParse("February 2026", "MMMM yyyy", provider, out var ordinary), Is.True);
        Assert.That(ordinary, Is.EqualTo(new YearMonth(2026, 2)));
        Assert.That(YearMonth.TryParse("Second 2026", "MMMM yyyy", provider, out var genitive), Is.True);
        Assert.That(genitive, Is.EqualTo(ordinary));
        Assert.That(YearMonth.TryParse("Unknown 2026", "MMMM yyyy", provider, out _), Is.False);
    }

    [Test]
    public void Parse_StringAndSpanOverloads_UseSameProvider()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(YearMonth.Parse("2025-janvier", "yyyy-MMMM", culture),
                Is.EqualTo(new YearMonth(2025, 1)));
            Assert.That(YearMonth.Parse("2025-janvier".AsSpan(), "yyyy-MMMM", culture),
                Is.EqualTo(new YearMonth(2025, 1)));
            Assert.That(YearMonth.TryParse("2025-janv.", "yyyy-MMM", culture, out var fromString), Is.True);
            Assert.That(fromString, Is.EqualTo(new YearMonth(2025, 1)));
            Assert.That(YearMonth.TryParse("2025-janv.".AsSpan(), "yyyy-MMM", culture, out var fromSpan), Is.True);
            Assert.That(fromSpan, Is.EqualTo(new YearMonth(2025, 1)));
        }
    }

    [Test]
    public void Parse_LocalizedToken_UsesProvider()
        => Assert.That(Olympiad.Parse("I Olympiade", "{o:RN} {#Olympiad}", CultureInfo.GetCultureInfo("fr-FR")),
            Is.EqualTo(new Olympiad(1)));

    [Test]
    public void Parse_NullProvider_UsesCurrentUiCulture()
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.That(YearMonth.Parse("2025-janv.", "yyyy-MMM", null),
                Is.EqualTo(new YearMonth(2025, 1)));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Test]
    public async Task Parse_ParallelCultures_AreIsolated()
    {
        var english = CultureInfo.GetCultureInfo("en-US");
        var french = CultureInfo.GetCultureInfo("fr-FR");

        var englishTask = Task.Run(() => Enumerable.Range(0, 100)
            .Select(_ => YearMonth.Parse("2025-January", "yyyy-MMMM", english))
            .ToArray());
        var frenchTask = Task.Run(() => Enumerable.Range(0, 100)
            .Select(_ => YearMonth.Parse("2025-janvier", "yyyy-MMMM", french))
            .ToArray());

        await Task.WhenAll(englishTask, frenchTask);

        Assert.That(englishTask.Result, Has.All.EqualTo(new YearMonth(2025, 1)));
        Assert.That(frenchTask.Result, Has.All.EqualTo(new YearMonth(2025, 1)));
    }
}
