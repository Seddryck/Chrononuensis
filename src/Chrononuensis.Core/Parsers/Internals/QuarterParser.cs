using Pidgin;

namespace Chrononuensis.Parsers.Internals;
internal class QuarterParser
{
    public static Parser<char, int> Digit { get; } = Primitives.OneDigitParser(1,4);
}

