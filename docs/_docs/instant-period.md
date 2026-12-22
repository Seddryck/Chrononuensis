---
title: Instant periods
tags: [quick-start]
---

`InstantPeriod` represents a non-empty half-open range of instants, including
sub-day ranges. It has inclusive `Start` and exclusive `EndExclusive` bounds,
both exposed as UTC-normalized `DateTimeOffset` values.

```csharp
var period = new InstantPeriod(
    new DateTimeOffset(2025, 1, 15, 8, 30, 0, TimeSpan.Zero),
    new DateTimeOffset(2025, 1, 15, 10, 0, 0, TimeSpan.Zero));

Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromMinutes(90)));
```

## Bounds and duration

Equal or reversed instants are rejected with `ArgumentOutOfRangeException`.
Bounds retain the tick precision and UTC instant range of `DateTimeOffset`,
including `DateTimeOffset.MinValue` and `DateTimeOffset.MaxValue` as endpoints.
`Duration` is elapsed time, so it accounts for offset changes without assuming a
fixed duration for calendar days.

## Equality and ordering

Offsets explicitly identify instants. Two periods with the same UTC bounds are
equal and have equal hash codes, even when constructed using different offsets.
`CompareTo` orders by UTC start and then UTC exclusive end. `Contains`, `Overlaps`,
`Meets`, `Precedes` and `Succeeds` use those same instant bounds.

## Date-time inputs and time zones

`DateTime` endpoints and containment inputs must have `DateTimeKind.Utc`.
Local and unspecified values throw `ArgumentException`, including when paired with
an explicitly offset endpoint. A caller resolving a local clock time must supply
an offset explicitly and handle any ambiguous or invalid time according to their
chosen time zone. A `DateTimeOffset` identifies an instant with its explicit offset
and does not carry a time-zone identifier or apply regional daylight-saving rules.

`InstantPeriod` implements `IInstantPeriod`, which extends `IPeriod<DateTimeOffset>`. The instant interface exposes `Duration`, `Gap` and set operations returning `IInstantPeriod`, while the shared generic interface provides same-domain equality and relations. It has no implicit conversion from a
calendar period. Converting calendar dates to instants requires an explicit time
zone and its associated conversion policy.

## Related guides

- [Periods]({{ '/docs/period/' | relative_url }}) for whole-day calendar ranges.
- [Period relations and set operations]({{ '/docs/period-algebra/' | relative_url }}) for the algebra shared by date and instant periods.
