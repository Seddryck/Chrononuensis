namespace Chrononuensis.Formats.Tokens;
internal partial class TokenMapper
{
    private readonly Dictionary<string, FormatToken> _tokenMap = new();

    partial void Initialize();

    public TokenMapper()
        => Initialize();

    internal bool ContainsToken(string token) => _tokenMap.ContainsKey(token);

    public FormatToken GetToken(string token)
    {
        if (_tokenMap.ContainsKey(token))
            return _tokenMap[token];
        throw new ArgumentException($"Token {token} not found");
    }
}
