namespace Chrononuensis;

/// <summary>Represents a structured calendar period that can be recognized by its exact date bounds.</summary>
public interface IRecognizablePeriod<TSelf> : ICalendarPeriod
    where TSelf : struct, IRecognizablePeriod<TSelf>
{
    /// <summary>Attempts to recognize the source as an exact period of this type.</summary>
    /// <param name="period">The source date period.</param>
    /// <param name="result">The recognized period, or the default value if the bounds do not match.</param>
    /// <returns>Whether both canonical date boundaries match.</returns>
    /// <exception cref="ArgumentNullException">The source period is null.</exception>
    static abstract bool TryRecognize(ICalendarPeriod period, out TSelf result);
}
