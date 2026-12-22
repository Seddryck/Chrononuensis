namespace Chrononuensis.Formats.Tokens;
internal class MutuallyExclusiveToken : FormatToken
{
    public FormatToken[] Values { get; }

    public MutuallyExclusiveToken(FormatToken[] values)
        => Values = values;
}
