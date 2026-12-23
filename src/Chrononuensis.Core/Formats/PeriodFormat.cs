using System.Globalization;
using System.Text;
using Chrononuensis.Formats.Tokens;
using Chrononuensis.Parsers;

namespace Chrononuensis;

/// <summary>Compiles a format using a scoped collection of user-defined period tokens.</summary>
/// <remarks>Use {name} to reference a registered token. Other text is literal. Single or double
/// quotes enclose literal text containing braces or quotes of the other kind. Tokens are case-sensitive.
/// Instances can be reused concurrently when their callbacks and format providers are thread-safe.</remarks>
public sealed class PeriodFormat<T> where T : struct
{
    private readonly Part[] parts;

    internal IEnumerable<string> TokenNames => parts.Where(part => part.Token is not null).Select(part => part.Token!.Name);

    private readonly record struct Part(string? Literal, PeriodFormatToken<T>? Token);

    public PeriodFormat(string format, IEnumerable<PeriodFormatToken<T>> tokens)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(tokens);

        var registered = new Dictionary<string, PeriodFormatToken<T>>(StringComparer.Ordinal);
        var builtIn = new TokenMapper();
        foreach (var token in tokens)
        {
            ArgumentNullException.ThrowIfNull(token);
            if (builtIn.ContainsToken(token.Name))
                throw new ArgumentException($"Token '{token.Name}' is reserved for a built-in token.", nameof(tokens));
            if (!registered.TryAdd(token.Name, token))
                throw new ArgumentException($"Token '{token.Name}' is registered more than once.", nameof(tokens));
        }

        parts = Compile(format, registered);
    }

    /// <summary>Parses the entire input using the supplied format provider.</summary>
    public T Parse(string input, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        return Parse(input.AsSpan(), provider);
    }

    public T Parse(ReadOnlySpan<char> input, IFormatProvider? provider = null)
        => TryParseCore(input, provider, out var value, out var position)
            ? value
            : throw new FormatException($"Input does not match the period format at character {position}.");

    public T Parse(ReadOnlySpan<byte> utf8Input, IFormatProvider? provider = null)
        => Utf8PeriodInput.Parse(utf8Input, (Format: this, provider), throwOnInvalidUtf8: true,
            static (text, state) => state.Format.Parse(text, state.provider));

    public bool TryParse(string? input, IFormatProvider? provider, out T value)
        => TryParse(input.AsSpan(), provider, out value);

    public bool TryParse(ReadOnlySpan<char> input, IFormatProvider? provider, out T value)
        => TryParseCore(input, provider, out value, out _);

    public bool TryParse(ReadOnlySpan<byte> utf8Input, IFormatProvider? provider, out T value)
    {
        var result = Utf8PeriodInput.Parse(utf8Input, (Format: this, provider), throwOnInvalidUtf8: false,
            static (text, state) =>
            {
                var success = state.Format.TryParse(text, state.provider, out var parsed);
                return (Success: success, Value: parsed);
            });
        value = result.Value;
        return result.Success;
    }

    /// <summary>Formats the value using the same tokens and literals used for parsing.</summary>
    public string Format(T value, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentUICulture;
        var result = new StringBuilder();
        foreach (var part in parts)
        {
            if (part.Token is null)
                result.Append(part.Literal);
            else
            {
                var text = part.Token.Formatter(value, provider);
                if (string.IsNullOrEmpty(text))
                    throw new InvalidOperationException($"Formatter for token '{part.Token.Name}' returned no text.");
                result.Append(text);
            }
        }
        return result.ToString();
    }

    private bool TryParseCore(ReadOnlySpan<char> input, IFormatProvider? provider, out T value, out int position)
    {
        provider ??= CultureInfo.CurrentUICulture;
        value = default;
        position = 0;
        T current = default;
        foreach (var part in parts)
        {
            var remaining = input[position..];
            if (part.Token is null)
            {
                if (!remaining.StartsWith(part.Literal.AsSpan(), StringComparison.Ordinal))
                    return false;
                position += part.Literal!.Length;
                continue;
            }

            if (!part.Token.Parser(remaining, provider, current, out var parsed, out var consumed))
                return false;
            if (consumed <= 0 || consumed > remaining.Length)
                throw new InvalidOperationException($"Parser for token '{part.Token.Name}' returned an invalid character count ({consumed}).");
            current = parsed;
            position += consumed;
        }

        if (position != input.Length)
            return false;
        value = current;
        return true;
    }

    private static Part[] Compile(string format, Dictionary<string, PeriodFormatToken<T>> registered)
    {
        var parts = new List<Part>();
        var literal = new StringBuilder();
        for (var index = 0; index < format.Length; index++)
        {
            var character = format[index];
            if (character is '\'' or '"')
                index = AppendQuotedLiteral(format, index, literal);
            else if (character == '{')
            {
                FlushLiteral(literal, parts);
                parts.Add(new(null, ReadToken(format, ref index, registered)));
            }
            else if (character == '}')
                throw new ArgumentException($"Unexpected closing brace at character {index}.", nameof(format));
            else
                literal.Append(character);
        }

        if (!parts.Any(part => part.Token is not null))
            throw new ArgumentException("The format must contain at least one registered token.", nameof(format));
        FlushLiteral(literal, parts);
        return [.. parts];
    }

    private static int AppendQuotedLiteral(string format, int index, StringBuilder literal)
    {
        var end = format.IndexOf(format[index], index + 1);
        if (end < 0)
            throw new ArgumentException($"Unclosed quote at character {index}.", nameof(format));
        literal.Append(format, index + 1, end - index - 1);
        return end;
    }

    private static PeriodFormatToken<T> ReadToken(string format, ref int index, Dictionary<string, PeriodFormatToken<T>> registered)
    {
        var end = format.IndexOf('}', index + 1);
        if (end < 0)
            throw new ArgumentException($"Unclosed token at character {index}.", nameof(format));
        var name = format[(index + 1)..end];
        if (!registered.TryGetValue(name, out var token))
            throw new ArgumentException($"Token '{name}' is not registered.", nameof(format));
        index = end;
        return token;
    }

    private static void FlushLiteral(StringBuilder literal, List<Part> parts)
    {
        if (literal.Length == 0)
            return;
        parts.Add(new(literal.ToString(), null));
        literal.Clear();
    }
}
