namespace Chrononuensis;

/// <summary>Parses one token at the start of the remaining text and updates the accumulated value.</summary>
/// <remarks>On success, charactersConsumed must be positive and no greater than input.Length.
/// The parser is responsible for determining where its token ends and validating its component.
/// Return false for invalid input. The supplied value starts at default and is updated in format order.</remarks>
public delegate bool PeriodTokenParser<T>(ReadOnlySpan<char> input, IFormatProvider provider,
    T value, out T result, out int charactersConsumed) where T : struct;

/// <summary>Defines the parsing and formatting behavior of a named token for a period value.</summary>
/// <remarks>Tokens are immutable. Callbacks should be safe to reuse and must not mutate shared state.</remarks>
public sealed class PeriodFormatToken<T> where T : struct
{
    public string Name { get; }
    public PeriodTokenParser<T> Parser { get; }
    public Func<T, IFormatProvider, string> Formatter { get; }

    public PeriodFormatToken(string name, PeriodTokenParser<T> parser, Func<T, IFormatProvider, string> formatter)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (!char.IsAsciiLetter(name[0]) || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
            throw new ArgumentException("A token name must start with an ASCII letter and contain only ASCII letters, digits or underscores.", nameof(name));
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(formatter);

        Name = name;
        Parser = parser;
        Formatter = formatter;
    }
}
