namespace Chrononuensis;

/// <summary>Represents a non-empty period with inclusive start and exclusive end boundaries.</summary>
/// <remarks>Use the typed period interface to access boundaries in their own temporal domain.</remarks>
public interface IPeriod
{
}

/// <summary>Represents a non-empty half-open range of comparable temporal values.</summary>
/// <typeparam name="T">The type of either boundary and of values within the period.</typeparam>
public interface IPeriod<T> : IPeriod where T : IComparable<T>
{
    /// <summary>Gets the inclusive start boundary.</summary>
    T Start { get; }

    /// <summary>Gets the exclusive end boundary.</summary>
    T EndExclusive { get; }

    /// <summary>Determines whether the value is within the half-open boundaries.</summary>
    bool Contains(T value);
}
