using System.Collections.Frozen;
using Chrononuensis.Formats.Tokens;

namespace Chrononuensis.Parsers;

internal partial class ParserFactory
{
    private static partial FrozenDictionary<FormatToken, Mapping> CreateMappings()
    {
        var mappings = new Dictionary<FormatToken, Mapping>();
        mappings.TryAdd(Formats.Tokens.Day.DigitDayToken.Instance, new Mapping(Internals.DayParser.Digit));
        mappings.TryAdd(Formats.Tokens.Day.PaddedDigitDayToken.Instance, new Mapping(Internals.DayParser.PaddedDigit));

        mappings.TryAdd(Formats.Tokens.DayOfYear.DigitDayOfYearToken.Instance, new Mapping(Internals.DayOfYearParser.Digit));
        mappings.TryAdd(Formats.Tokens.DayOfYear.PaddedDigitDayOfYearToken.Instance, new Mapping(Internals.DayOfYearParser.PaddedDigit));

        return mappings.ToFrozenDictionary();
    }
}
