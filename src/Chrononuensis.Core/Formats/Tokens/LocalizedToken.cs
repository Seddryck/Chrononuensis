namespace Chrononuensis.Formats.Tokens;
internal class LocalizedToken : FormatToken
{
    public string Key { get; }

    public LocalizedToken(string key)
        => Key = key;
}
