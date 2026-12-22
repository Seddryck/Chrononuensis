using NodaTime;

namespace Chrononuensis.Extensions;

/// <summary>Applies NodaTime calendar displacements to Chrononuensis date periods.</summary>
public static class CalendarPeriodShiftExtensions
{
    /// <summary>Shifts both date boundaries independently using ISO calendar arithmetic.</summary>
    /// <exception cref="ArgumentNullException">The period or offset is null.</exception>
    /// <exception cref="ArgumentException">The offset contains time-based components.</exception>
    /// <exception cref="InvalidOperationException">The shifted bounds do not form a representable non-empty date period.</exception>
    public static ICalendarPeriod Shift(this ICalendarPeriod period, Period offset)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(offset);
        if (offset.HasTimeComponent)
            throw new ArgumentException("Calendar shifts require date-based offsets.", nameof(offset));

        try
        {
            var start = LocalDate.FromDateOnly(period.StartDate).Plus(offset).ToDateOnly();
            var end = LocalDate.FromDateOnly(period.EndDateExclusive).Plus(offset).ToDateOnly();
            if (start >= end)
                throw new InvalidOperationException("The calendar shift produced an invalid period.");

            return new CustomPeriod(start, end);
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or OverflowException)
        {
            throw new InvalidOperationException("The shifted period is outside the representable date range.", exception);
        }
    }
}
