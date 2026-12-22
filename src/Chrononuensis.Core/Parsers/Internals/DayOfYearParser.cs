using Pidgin;

namespace Chrononuensis.Parsers.Internals;
internal class DayOfYearParser
{
    public static Parser<char, int> Digit { get; } = Primitives.OneToThreeDigitParser(1, 366);
    public static Parser<char, int> PaddedDigit { get; } = Primitives.ThreeDigitParser(1, 366);
}
