namespace Chrononuensis;

/// <summary>Represents a structured calendar period with adjacent periods of the same type.</summary>
public interface INavigablePeriod<TSelf> : ICalendarPeriod
    where TSelf : struct, INavigablePeriod<TSelf>
{
    /// <summary>Returns the immediately following period of the same type.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The adjacent period is outside the representable range.</exception>
    TSelf Next();

    /// <summary>Returns the immediately preceding period of the same type.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The adjacent period is outside the representable range.</exception>
    TSelf Previous();

    /// <summary>Returns the period a signed number of adjacent periods away.</summary>
    /// <param name="count">Positive to move forward, negative to move backward, or zero to return the same period.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resulting period is outside the representable range.</exception>
    TSelf Navigate(int count);
}
