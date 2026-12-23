using Chrononuensis;
using Chrononuensis.Extensions;

var month = YearMonth.Parse("2024-02", "yyyy-MM");
var dates = month.ToDatePeriod();
ICalendarPeriod named = month;
if (dates.Days != 29 || !dates.Equals(named) || dates.GetHashCode() != named.GetHashCode()
    || !named.Contains(new DateOnly(2024, 2, 29))
    || named.ToInstantPeriod(TimeZoneInfo.Utc).Duration != TimeSpan.FromDays(29))
    throw new InvalidOperationException("Named periods and parsing must remain available.");

var forwarded = typeof(YearMonth).Assembly.GetForwardedTypes();
Type[] domainTypes = [
    typeof(IPeriod), typeof(IPeriod<>), typeof(ICalendarPeriod), typeof(IInstantPeriod),
    typeof(IRecognizablePeriod<>), typeof(CustomPeriod), typeof(InstantPeriod),
    typeof(PeriodConversionExtensions)
];
foreach (var type in domainTypes)
{
    if (type.Assembly.GetName().Name != "Chrononuensis.Periods" || !forwarded.Contains(type))
        throw new InvalidOperationException($"Missing type forwarder for {type}.");
}

// Execute an existing binary, not a recompilation of the old source.
LegacyProbe.Run();
