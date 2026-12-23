namespace Chrononuensis;

/// <summary>Requests a strongly typed calendar period from a static period definition property.</summary>
/// <remarks>Install the Chrononuensis.Generators analyzer package to generate the named period
/// in the same namespace as the property. The property must expose a non-null, immutable
/// <see cref="PeriodDefinition{T}"/> instance.</remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class GeneratePeriodAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
