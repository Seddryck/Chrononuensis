using Chrononuensis;
using Chrononuensis.Extensions;
using Period = NodaTime.Period;

ICalendarPeriod original = new YearMonth(2024, 2);
var shifted = original.Shift(Period.FromMonths(1));

if (shifted is not CustomPeriod
    || shifted.StartDate != new DateOnly(2024, 3, 1)
    || shifted.EndDateExclusive != new DateOnly(2024, 4, 1)
    || shifted.ToInstantPeriod(TimeZoneInfo.Utc).Duration != TimeSpan.FromDays(31))
    throw new InvalidOperationException("The NodaTime package must support calendar shifts through the shared period domain.");
