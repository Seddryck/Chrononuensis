using System.Globalization;
using Pidgin;

namespace Chrononuensis.Parsers.Internals;
internal class MonthParser
{
    public static Parser<char, int> Digit { get; } = Primitives.OneOrTwoDigitParser(1, 12);
    public static Parser<char, int> PaddedDigit { get; } = Primitives.TwoDigitParser(1, 12);

    public static Parser<char, int> Abbreviation { get; }
        = CreateAbbreviation(CultureInfo.InvariantCulture.DateTimeFormat);
    public static Parser<char, int> Label { get; }
        = CreateLabel(CultureInfo.InvariantCulture.DateTimeFormat);

    public static Parser<char, int> RomanNumeral { get; }
        = Primitives.RomanNumeral(1, 12);

    public static Parser<char, int> CreateAbbreviation(DateTimeFormatInfo dateTimeFormat)
        => CreateNameParser(dateTimeFormat.AbbreviatedMonthNames, dateTimeFormat.AbbreviatedMonthGenitiveNames);

    public static Parser<char, int> CreateLabel(DateTimeFormatInfo dateTimeFormat)
        => CreateNameParser(dateTimeFormat.MonthNames, dateTimeFormat.MonthGenitiveNames);

    private static Parser<char, int> CreateNameParser(string[] names, string[] genitiveNames)
    {
        static IEnumerable<(string Name, int Month)> NumberMonths(string[] values)
            => values.Select((name, index) => (name, index + 1));

        // Pidgin commits to the first match, so try Finnish "tammikuuta" before "tammikuu".
        var alternatives = NumberMonths(names)
            .Union(NumberMonths(genitiveNames))
            .Where(entry => !string.IsNullOrEmpty(entry.Name))
            .OrderByDescending(entry => entry.Name.Length)
            .Select(entry => Parser.Try(Parser.String(entry.Name)).ThenReturn(entry.Month));

        return Parser.OneOf(alternatives);
    }
}
