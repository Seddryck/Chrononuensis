namespace Chrononuensis;

/// <summary>Describes a named, typed component of a user-defined period.</summary>
/// <remarks>A component can have multiple alternative format tokens. Each token must read and write
/// the same component of the immutable value type.</remarks>
public sealed class PeriodComponent<T> where T : struct
{
    private readonly Func<T, string?> validate;

    public string Name { get; }
    public Type ValueType { get; }
    public IReadOnlyList<PeriodFormatToken<T>> Tokens { get; }

    private PeriodComponent(string name, Type valueType, PeriodFormatToken<T>[] tokens, Func<T, string?> validate)
    {
        Name = name;
        ValueType = valueType;
        Tokens = Array.AsReadOnly(tokens);
        this.validate = validate;
    }

    /// <summary>Defines a component using a typed selector, its alternative tokens and an optional validation rule.</summary>
    /// <param name="name">The name of the component, unique within its definition.</param>
    /// <param name="selectValue">Selects the component from the accumulated period value.</param>
    /// <param name="tokens">The tokens that can represent this component.</param>
    /// <param name="validate">Returns null for a valid component or an explanatory error message.</param>
    public static PeriodComponent<T> Create<TValue>(string name, Func<T, TValue> selectValue,
        IEnumerable<PeriodFormatToken<T>> tokens, Func<TValue, string?>? validate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(selectValue);
        ArgumentNullException.ThrowIfNull(tokens);
        var registered = tokens.ToArray();
        if (registered.Length == 0)
            throw new ArgumentException($"Component '{name}' must have at least one token.", nameof(tokens));
        foreach (var token in registered)
            ArgumentNullException.ThrowIfNull(token);

        return new(name, typeof(TValue), registered, value => validate?.Invoke(selectValue(value)));
    }

    internal string? Validate(T value) => validate(value);
}
