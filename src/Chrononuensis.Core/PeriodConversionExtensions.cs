using System.Globalization;

namespace Chrononuensis.Extensions;

/// <summary>Recognizes and converts date periods using their canonical bounds and explicit time-zone rules.</summary>
public static class PeriodConversionExtensions
{
    /// <summary>Determines whether the source exactly matches the specified calendar period type.</summary>
    /// <exception cref="ArgumentNullException">The source period is null.</exception>
    public static bool Is<TPeriod>(this ICalendarPeriod period)
        where TPeriod : struct, IRecognizablePeriod<TPeriod>
        => period.TryTo<TPeriod>(out _);

    /// <summary>Attempts to convert the source into the specified calendar period type.</summary>
    /// <exception cref="ArgumentNullException">The source period is null.</exception>
    public static bool TryTo<TPeriod>(this ICalendarPeriod period, out TPeriod result)
        where TPeriod : struct, IRecognizablePeriod<TPeriod>
    {
        ArgumentNullException.ThrowIfNull(period);
        return TPeriod.TryRecognize(period, out result);
    }

    /// <summary>Converts the source into the specified calendar period type when both boundaries match.</summary>
    /// <exception cref="ArgumentNullException">The source period is null.</exception>
    /// <exception cref="InvalidCastException">The source period does not exactly match the target type.</exception>
    public static TPeriod To<TPeriod>(this ICalendarPeriod period)
        where TPeriod : struct, IRecognizablePeriod<TPeriod>
    {
        if (period.TryTo<TPeriod>(out var result))
            return result;

        throw new InvalidCastException(string.Create(CultureInfo.InvariantCulture,
            $"The period [{period.StartDate:yyyy-MM-dd}, {period.EndDateExclusive:yyyy-MM-dd}[ does not represent a {typeof(TPeriod).Name}."));
    }

    /// <summary>Returns a custom date period with the same inclusive start and exclusive end.</summary>
    /// <remarks>No time zone is required to resolve the date bounds.</remarks>
    /// <exception cref="ArgumentNullException">The period is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The date bounds do not form a non-empty period.</exception>
    public static CustomPeriod ToDatePeriod(this ICalendarPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return new CustomPeriod(period.StartDate, period.EndDateExclusive);
    }

    /// <summary>Resolves the start and exclusive-end dates at local midnight in the supplied time zone.</summary>
    /// <remarks>Each boundary must identify exactly one instant. Invalid and ambiguous local midnights are rejected.</remarks>
    /// <exception cref="ArgumentNullException">The period or time zone is null.</exception>
    /// <exception cref="InvalidOperationException">Either local midnight is invalid or ambiguous in the time zone.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The resolved bounds are outside the representable range or do not form a non-empty period.</exception>
    public static InstantPeriod ToInstantPeriod(this ICalendarPeriod period, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        var datePeriod = period.ToDatePeriod();
        var start = ResolveMidnight(datePeriod.StartDate, timeZone, "start");
        var endExclusive = ResolveMidnight(datePeriod.EndDateExclusive, timeZone, "exclusive end");
        return new InstantPeriod(start, endExclusive);
    }

    private static DateTimeOffset ResolveMidnight(DateOnly date, TimeZoneInfo timeZone, string boundary)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        if (timeZone.IsInvalidTime(localMidnight))
            throw new InvalidOperationException(FormattableString.Invariant($"The {boundary} midnight ({date:yyyy-MM-dd}) is invalid in time zone '{timeZone.Id}'."));

        if (timeZone.IsAmbiguousTime(localMidnight))
            throw new InvalidOperationException(FormattableString.Invariant($"The {boundary} midnight ({date:yyyy-MM-dd}) is ambiguous in time zone '{timeZone.Id}'."));

        return new DateTimeOffset(localMidnight, timeZone.GetUtcOffset(localMidnight));
    }
}
