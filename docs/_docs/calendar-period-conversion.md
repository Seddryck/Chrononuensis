---
title: Calendar period conversion
tags: [quick-start]
---

Calendar periods have date boundaries, while instant periods have UTC-normalized
instant boundaries. Use the conversion extensions in `Chrononuensis.Extensions`
to resolve a calendar period in either domain.

## Resolve date boundaries

`ToDatePeriod()` accepts any `ICalendarPeriod`, including a named Gregorian or ISO-week
period and a custom whole-day range. It returns a `CustomPeriod` with the same
inclusive start and exclusive end. This conversion requires no time zone.

```csharp
using Chrononuensis;
using Chrononuensis.Extensions;

var february = new YearMonth(2024, 2);
var dates = february.ToDatePeriod();

Assert.That(dates.StartDate, Is.EqualTo(new DateOnly(2024, 2, 1)));
Assert.That(dates.EndDateExclusive, Is.EqualTo(new DateOnly(2024, 3, 1)));
Assert.That(dates.Days, Is.EqualTo(29));
```

## Resolve instants in a time zone

`ToInstantPeriod(TimeZoneInfo timeZone)` requires an explicit time zone. It resolves
the inclusive start and exclusive end independently at local midnight in that
zone and returns an `InstantPeriod`. Each endpoint uses the offset applicable to
its own date. UTC is available through `TimeZoneInfo.Utc`.

```csharp
var leapDay = new YearDay(2024, 60);
var utc = leapDay.ToInstantPeriod(TimeZoneInfo.Utc);

Assert.That(utc.Start, Is.EqualTo(new DateTimeOffset(2024, 2, 29, 0, 0, 0, TimeSpan.Zero)));
Assert.That(utc.EndExclusive, Is.EqualTo(new DateTimeOffset(2024, 3, 1, 0, 0, 0, TimeSpan.Zero)));
Assert.That(utc.Duration, Is.EqualTo(TimeSpan.FromHours(24)));
```

The conversion uses the supplied `TimeZoneInfo` rules throughout. It never
implicitly uses the machine's local time zone or the current culture. The time
zone may be a system time zone selected by the caller or a custom time zone with
explicit adjustment rules.

## Calendar days and elapsed duration

A whole calendar day can cover 23 or 25 elapsed hours when the time-zone offset
changes between its two midnights. For example, with the New York time-zone rules
for 2024, the spring transition on March 10 advances the clock by an hour and the
autumn transition on November 3 repeats an hour.

```csharp
var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
var spring = new YearDay(2024, 70);   // March 10
var autumn = new YearDay(2024, 308);  // November 3

Assert.That(spring.Days, Is.EqualTo(1));
Assert.That(spring.ToInstantPeriod(zone).Duration, Is.EqualTo(TimeSpan.FromHours(23)));
Assert.That(autumn.Days, Is.EqualTo(1));
Assert.That(autumn.ToInstantPeriod(zone).Duration, Is.EqualTo(TimeSpan.FromHours(25)));
```

The example requires the New York time-zone definition to be available on the
system. A conversion of a month or ISO week spanning an offset change works in
the same way, by resolving its two calendar boundaries.

## Invalid or ambiguous midnight boundaries

Both local midnights must resolve to exactly one instant. The conversion uses this
strict policy for both the start and the exclusive end.

| Local midnight | Conversion policy |
| --- | --- |
| Unambiguous | Use the applicable offset in the supplied time zone |
| Invalid (clock moved forward past midnight) | Throw `InvalidOperationException` |
| Ambiguous (midnight occurs twice) | Throw `InvalidOperationException` |

The exception identifies the problematic date, boundary, and time zone. A caller
who needs a different treatment for these exceptional boundaries can resolve them
using a separate policy and construct an `InstantPeriod` with explicit
`DateTimeOffset` endpoints. Unrepresentable UTC bounds and empty or reversed
periods are rejected with `ArgumentOutOfRangeException`.

## Custom and fiscal calendar periods

Any calendar whose period implements `ICalendarPeriod` uses the same conversion path. For
example, an end-labelled fiscal year starting April 1 can be represented using
its resolved date boundaries.

```csharp
var fiscalYear2025 = new CustomPeriod(
    new DateOnly(2024, 4, 1), new DateOnly(2025, 4, 1));
var fiscalInstants = fiscalYear2025.ToInstantPeriod(TimeZoneInfo.Utc);
```

See [Periods]({{ '/docs/period/' | relative_url }}) for date-period bounds and equality.

## Recognizing structured calendar periods

Use `ICalendarPeriod.Is<T>()`, `TryTo<T>()`, or `To<T>()` (extension methods in
`Chrononuensis.Extensions`) to recognize a predefined calendar period by its exact dates.
The target must implement `IRecognizablePeriod<T>`. All nine named calendar periods,
including Olympiad, support exact recognition.

```csharp
ICalendarPeriod dates = new CustomPeriod(new DateOnly(2025, 2, 1), new DateOnly(2025, 3, 1));
YearMonth month = dates.To<YearMonth>();
```

`TryTo<T>()` returns false for a mismatch, and `To<T>()` throws `InvalidCastException`.

## Shifting calendar periods with NodaTime

Install the optional `Chrononuensis.NodaTime` NuGet package and import
`Chrononuensis.Extensions` and `NodaTime` to shift both calendar boundaries by a
relative displacement.

```csharp
ICalendarPeriod quarter = new YearQuarter(2025, 1);
ICalendarPeriod shifted = quarter.Shift(Period.FromMonths(1));
// [2025-02-01, 2025-05-01)
```

`Shift` returns a `CustomPeriod`. It applies NodaTime ISO calendar arithmetic to both
boundaries independently, allowing month-end adjustment, positive or negative offsets,
and compound date offsets. It rejects time components with `ArgumentException` and
throws `InvalidOperationException` if the shifted range is empty or unrepresentable.
`TryTo<T>()` can recognize the resulting period if it aligns with a calendar structure.