using Pidgin;

namespace Chrononuensis.Parsers.Internals;
internal class SemesterParser
{
    public static Parser<char, int> Digit { get; } = Primitives.OneDigitParser(1,2);
}

