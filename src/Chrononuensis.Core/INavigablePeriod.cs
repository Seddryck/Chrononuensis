namespace Chrononuensis;

/// <summary>Represents a structured calendar period with adjacent periods of the same type.</summary>
public interface INavigablePeriod<TSelf> : IPeriod
    where TSelf : struct, INavigablePeriod<TSelf>
{
    /// <summary>Returns the immediately following period of the same type.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The adjacent period is outside the representable range.</exception>
    TSelf Next();

    /// <summary>Returns the immediately preceding period of the same type.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The adjacent period is outside the representable range.</exception>
    TSelf Previous();
}
