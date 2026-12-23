using Chrononuensis;
using Chrononuensis.Extensions;

var origin = new DateOnly(2024, 2, 1);
var dates = new CustomPeriod(origin, origin.AddDays(10));
var same = new CustomPeriod(origin, origin.AddDays(10));
var other = new CustomPeriod(origin.AddDays(5), origin.AddDays(15));
IPeriod<DateOnly> typed = dates;
ICalendarPeriod calendar = dates;

Require(typeof(CustomPeriod).Assembly.GetName().Name == "Chrononuensis.Periods", "domain assembly");
Require(dates.Equals(same) && dates.GetHashCode() == same.GetHashCode(), "date equality and hash");
Require(typed.Contains(origin) && !typed.Contains(dates.EndDateExclusive), "half-open bounds");
Require(typed.Overlaps(other) && dates.StrictlyOverlaps(other), "date relations");
Require(calendar.Intersect(other)?.Days == 5 && calendar.Span(other).Days == 15, "date intersection and span");
Require(calendar.LeftDifference(other)?.Days == 5 && calendar.RightDifference(other) is null, "date difference");
Require(calendar.ToDatePeriod() == dates, "canonical date conversion");

var zone = TimeZoneInfo.CreateCustomTimeZone("Fixed", TimeSpan.FromHours(2), "Fixed", "Fixed");
var instants = calendar.ToInstantPeriod(zone);
var sameInstants = new InstantPeriod(instants.Start.ToOffset(TimeSpan.FromHours(2)), instants.EndExclusive);
IInstantPeriod instant = instants;
var otherInstants = new InstantPeriod(instants.Start.AddDays(5), instants.EndExclusive.AddDays(5));
Require(instants == sameInstants && instants.GetHashCode() == sameInstants.GetHashCode(), "instant equality and hash");
Require(instants.Start == new DateTimeOffset(2024, 1, 31, 22, 0, 0, TimeSpan.Zero), "explicit time-zone conversion");
Require(instant.Duration == TimeSpan.FromDays(10) && instants.Overlaps(otherInstants), "instant relations");
Require(instant.Intersect(otherInstants)?.Duration == TimeSpan.FromDays(5), "instant intersection");
Require(instant.Span(otherInstants).Duration == TimeSpan.FromDays(15), "instant span");
Require(instant.LeftDifference(otherInstants)?.Duration == TimeSpan.FromDays(5), "instant difference");
Require(((IPeriod<DateTimeOffset>)instant).Contains(instants.Start), "typed instant contract");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
