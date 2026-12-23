using System.Diagnostics.CodeAnalysis;

namespace Chrononuensis;

/// <summary>Defines a reusable, consumer-defined calendar period from typed components.</summary>
/// <remarks>Each valid format must contain exactly one token for each component. Validation rules
/// return null for valid values, or a diagnostic message. The date resolver returns inclusive start
/// and exclusive end dates and may throw <see cref="ArgumentOutOfRangeException"/> for unrepresentable dates.
/// Keep values and the state captured by callbacks immutable when sharing a definition.</remarks>
public sealed class PeriodDefinition<T> where T : struct
{
    private readonly PeriodFormatToken<T>[] tokens;
    private readonly Dictionary<string, string> componentByToken = new(StringComparer.Ordinal);
    private readonly PeriodFormat<T> defaultFormat;
    private readonly Func<T, (DateOnly StartDate, DateOnly EndDateExclusive)> resolveBounds;
    private readonly Func<T, string?>? validate;
    private readonly IComparer<T>? componentComparer;

    public string Name { get; }
    public string DefaultFormat { get; }
    public IReadOnlyList<PeriodComponent<T>> Components { get; }

    /// <summary>Creates an immutable period definition and validates its default format.</summary>
    public PeriodDefinition(string name, IEnumerable<PeriodComponent<T>> components, string defaultFormat,
        Func<T, (DateOnly StartDate, DateOnly EndDateExclusive)> resolveBounds,
        Func<T, string?>? validate = null, IComparer<T>? componentComparer = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(components);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFormat);
        ArgumentNullException.ThrowIfNull(resolveBounds);
        Name = name;
        DefaultFormat = defaultFormat;
        this.resolveBounds = resolveBounds;
        this.validate = validate;
        this.componentComparer = componentComparer;

        var registered = components.ToArray();
        if (registered.Length == 0)
            throw new ArgumentException("A period definition must have at least one component.", nameof(components));
        var componentNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var component in registered)
        {
            ArgumentNullException.ThrowIfNull(component);
            if (!componentNames.Add(component.Name))
                throw new ArgumentException($"Component '{component.Name}' is defined more than once.", nameof(components));
            foreach (var token in component.Tokens)
                if (!componentByToken.TryAdd(token.Name, component.Name))
                    throw new ArgumentException($"Token '{token.Name}' is assigned more than once.", nameof(components));
        }
        Components = Array.AsReadOnly(registered);
        tokens = registered.SelectMany(component => component.Tokens).ToArray();
        this.defaultFormat = Compile(defaultFormat);
    }

    /// <summary>Creates a period after validating all components and resolving its non-empty date bounds.</summary>
    public DefinedPeriod<T> Create(T value)
        => TryResolve(value, out var period, out var error) ? period : throw new ArgumentException(error, nameof(value));

    /// <summary>Attempts to create a period, returning null when validation or date range resolution fails.</summary>
    public bool TryCreate(T value, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryResolve(value, out period, out _);

    public DefinedPeriod<T> Parse(string input, IFormatProvider? provider = null)
        => CreateParsed(defaultFormat.Parse(input, provider));

    public DefinedPeriod<T> Parse(ReadOnlySpan<char> input, IFormatProvider? provider = null)
        => CreateParsed(defaultFormat.Parse(input, provider));

    public DefinedPeriod<T> Parse(ReadOnlySpan<byte> utf8Input, IFormatProvider? provider = null)
        => CreateParsed(defaultFormat.Parse(utf8Input, provider));

    public DefinedPeriod<T> ParseExact(string input, string format, IFormatProvider? provider = null)
        => CreateParsed(Compile(format).Parse(input, provider));

    public DefinedPeriod<T> ParseExact(ReadOnlySpan<char> input, string format, IFormatProvider? provider = null)
        => CreateParsed(Compile(format).Parse(input, provider));

    public DefinedPeriod<T> ParseExact(ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider = null)
        => CreateParsed(Compile(format).Parse(utf8Input, provider));

    public bool TryParse(string? input, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(defaultFormat.TryParse(input, provider, out var value), value, out period);

    public bool TryParse(ReadOnlySpan<char> input, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(defaultFormat.TryParse(input, provider, out var value), value, out period);

    public bool TryParse(ReadOnlySpan<byte> utf8Input, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(defaultFormat.TryParse(utf8Input, provider, out var value), value, out period);

    public bool TryParseExact(string? input, string format, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(Compile(format).TryParse(input, provider, out var value), value, out period);

    public bool TryParseExact(ReadOnlySpan<char> input, string format, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(Compile(format).TryParse(input, provider, out var value), value, out period);

    public bool TryParseExact(ReadOnlySpan<byte> utf8Input, string format, IFormatProvider? provider, [NotNullWhen(true)] out DefinedPeriod<T>? period)
        => TryCreateParsed(Compile(format).TryParse(utf8Input, provider, out var value), value, out period);

    /// <summary>Compares valid component values using the optional definition-specific ordering.</summary>
    /// <remarks>When no comparer is supplied, chronological ordering by canonical date bounds is used.</remarks>
    public int CompareComponents(T left, T right)
    {
        var leftPeriod = Create(left);
        var rightPeriod = Create(right);
        return componentComparer?.Compare(left, right) ?? leftPeriod.CompareTo(rightPeriod);
    }

    internal string Format(T value, string? format, IFormatProvider? provider)
        => (format is null ? defaultFormat : Compile(format)).Format(value, provider);

    private PeriodFormat<T> Compile(string format)
    {
        var compiled = new PeriodFormat<T>(format, tokens);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var token in compiled.TokenNames)
        {
            var component = componentByToken[token];
            if (!seen.Add(component))
                throw new ArgumentException($"Format specifies component '{component}' more than once.", nameof(format));
        }
        foreach (var component in Components)
            if (!seen.Contains(component.Name))
                throw new ArgumentException($"Format does not specify component '{component.Name}'.", nameof(format));
        return compiled;
    }

    private DefinedPeriod<T> CreateParsed(T value)
        => TryResolve(value, out var period, out var error) ? period : throw new FormatException(error);

    private bool TryCreateParsed(bool parsed, T value, [NotNullWhen(true)] out DefinedPeriod<T>? period)
    {
        if (parsed)
            return TryCreate(value, out period);
        period = null;
        return false;
    }

    private bool TryResolve(T value, [NotNullWhen(true)] out DefinedPeriod<T>? period, out string? error)
    {
        period = null;
        foreach (var component in Components)
        {
            var message = component.Validate(value);
            if (message is not null)
            {
                error = $"Component '{component.Name}' is invalid: {message}";
                return false;
            }
        }

        error = validate?.Invoke(value);
        if (error is not null)
            return false;

        try
        {
            var (start, end) = resolveBounds(value);
            period = new DefinedPeriod<T>(this, value, new CustomPeriod(start, end));
            return true;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            error = $"Definition '{Name}' could not resolve valid date bounds: {exception.Message}";
            return false;
        }
    }
}
