---
title: Periods
tags: [quick-start]
---
A period refers to a continuous time span with a well-defined start and end. It represents a range rather than a single event and serves as a frame of reference by providing structure.

Examples:

- `Q1 2025`: January 1 – March 31, 2025
- `FY2025`: April 1, 2024 – March 31, 2025
- `Week 5 of 2025`: January 29 – February 4, 2025

In Chrononuensis, a period is represented by the interface `IPeriod`. Its canonical
date-domain representation is a non-empty half-open range:

```text
[StartDate, EndDateExclusive)
```

The start belongs to the period and the exclusive end does not. Empty periods are
not valid, so `EndDateExclusive` must be after `StartDate`. This representation does
not require a time zone or a conversion to `DateTime`.

Use [Calendar period conversion]({{ '/docs/calendar-period-conversion/' | relative_url }}) to resolve any period to canonical date bounds or to instant bounds in an explicit time zone.

## Types implementing IPeriod

The following types implement the `IPeriod` interface:

- Century
- Decade
- Olympiad
- Year
- YearSemester
- YearQuarter
- YearMonth
- YearWeek
- YearDay
- CustomPeriod

Each of these types provides a structured way to represent specific time intervals.

`MonthDay` and its parser are supported, but `MonthDay` does not implement `IPeriod` because a month and day without a year do not identify a continuous time span. See [Structures](structures.md) for the complete structure and parser inventory.

## Properties

All types implementing `IPeriod` expose the following properties:

### Days

Returns the total number of days within the period.

```csharp
var yearQuarter = YearQuarter.Parse("2025-Q1");
Assert.That(yearQuarter.Days, Is.EqualTo(31 + 28 + 31));
```

In this example, the first quarter of 2025 spans 31 days in January, 28 days in February, and 31 days in March (equal to 90 days).

### StartDate

Returns the inclusive start date of the period.

```csharp
var yearQuarter = YearQuarter.Parse("2025-Q1");
Assert.That(yearQuarter.StartDate, Is.EqualTo(new DateOnly(2025, 1, 1)));
```

The first date of Q1 2025 is January 1, 2025.

### EndDateExclusive

Returns the first date after the period.

```csharp
var yearQuarter = YearQuarter.Parse("2025-Q1");
Assert.That(yearQuarter.EndDateExclusive, Is.EqualTo(new DateOnly(2025, 4, 1)));
```

Q1 2025 includes dates up to March 31 and excludes April 1.

## Custom periods

`CustomPeriod` uses the same canonical constructor contract:

```csharp
var january = new CustomPeriod(
    new DateOnly(2025, 1, 1),
    new DateOnly(2025, 2, 1));
```

The constructor rejects equal or reversed bounds. To migrate code that supplies an
inclusive final date, use `CustomPeriod.FromInclusiveDates(firstDate, lastDate)`.
An inclusive `DateOnly.MaxValue` cannot be converted because `DateOnly` has no value
for the following exclusive date. A canonical period may use `DateOnly.MaxValue` as
its exclusive end, making `DateOnly.MaxValue.AddDays(-1)` its latest included date.

## Compatibility properties

`FirstDate` and `LastDate` remain available as inclusive display values derived from
the canonical bounds. `LowerBound` and `UpperBound` also remain available as derived
midnight `DateTime` values. New date-only code should use `StartDate` and
`EndDateExclusive` directly.

### LowerBound

Represents the lower bound of the period, defined as a close/open interval, typically at the start of `FirstDate`

```csharp
var yearQuarter = YearQuarter.Parse("2025-Q1");
Assert.That(yearQuarter.LowerBound, Is.EqualTo(new DateTime(2025, 1, 1, 0, 0, 0)));
```

The lower bound of Q1 2025 starts on January 1, 2025, at midnight.

### UpperBound

Represents the upper bound of the period, defined as a close/open interval, typically at the start of the day following `LastDate`.

```csharp
var yearQuarter = YearQuarter.Parse("2025-Q1");
Assert.That(yearQuarter.UpperBound, Is.EqualTo(new DateTime(2025, 4, 1, 0, 0, 0)));
```

The upper bound of Q1 2025 is April 1, 2025, at midnight, meaning the period runs from January 1, 2025 (inclusive) to April 1, 2025 (exclusive).

## Equality

All supported `IPeriod` implementations compare by their resolved canonical bounds.
For example, a `YearMonth` and a `CustomPeriod` representing the same half-open range
are equal and have the same hash code, regardless of their concrete types.

## Instant periods

`InstantPeriod` represents a non-empty half-open range of instants, including
sub-day ranges. It has inclusive `Start` and exclusive `EndExclusive` bounds,
both exposed as UTC-normalized `DateTimeOffset` values.

```csharp
var period = new InstantPeriod(
    new DateTimeOffset(2025, 1, 15, 8, 30, 0, TimeSpan.Zero),
    new DateTimeOffset(2025, 1, 15, 10, 0, 0, TimeSpan.Zero));

Assert.That(period.Duration, Is.EqualTo(TimeSpan.FromMinutes(90)));
```

Equal or reversed instants are rejected with `ArgumentOutOfRangeException`.
Bounds retain the tick precision and UTC instant range of `DateTimeOffset`,
including `DateTimeOffset.MinValue` and `DateTimeOffset.MaxValue` as endpoints.
`Duration` is elapsed time, so it accounts for offset changes without assuming a
fixed duration for calendar days.

Offsets explicitly identify instants. Two periods with the same UTC bounds are
equal and have equal hash codes, even when constructed using different offsets.
`CompareTo` orders by UTC start and then UTC exclusive end. `Contains`, `Overlaps`,
`Meets`, `Precedes` and `Succeeds` use those same instant bounds.

`DateTime` endpoints and containment inputs must have `DateTimeKind.Utc`.
Local and unspecified values throw `ArgumentException`, including when paired with
an explicitly offset endpoint. A caller resolving a local clock time must supply
an offset explicitly and handle any ambiguous or invalid time according to their
chosen time zone. A `DateTimeOffset` identifies an instant with its explicit offset
and does not carry a time-zone identifier or apply regional daylight-saving rules.

`InstantPeriod` is independent of `IPeriod` and has no implicit conversion from a
calendar period. Converting calendar dates to instants requires an explicit time
zone and its associated conversion policy.

## Period relations and set operations

Date periods (`IPeriod`) and instant periods (`InstantPeriod`) use the same
half-open algebra. The following definitions apply to non-empty periods
`A = [a, b)` and `B = [c, d)`, where `a < b` and `c < d`. All comparisons
are between dates or between UTC instants in the respective domain.

### Relations

| A's relation to B | True exactly when | Converse or symmetry |
| --- | --- | --- |
| `Equals` | `a = c` and `b = d` | Symmetric |
| `Contains` | `a <= c` and `d <= b` | `ContainedBy` |
| `StrictlyContains` | `a <= c` and `d <= b`, and (`a < c` or `d < b`) | `StrictlyContainedBy` |
| `ContainedBy` | `c <= a` and `b <= d` | `Contains` |
| `StrictlyContainedBy` | `c <= a` and `b <= d`, and (`c < a` or `b < d`) | `StrictlyContains` |
| `Overlaps` | `a < d` and `c < b` | Symmetric |
| `StrictlyOverlaps` | `a < c < b < d` or `c < a < d < b` | Symmetric |
| `Precedes` | `b <= c` | `Succeeds` |
| `Succeeds` | `d <= a` | `Precedes` |
| `ImmediatelyPrecedes` | `b = c` | `ImmediatelySucceeds` |
| `ImmediatelySucceeds` | `d = a` | `ImmediatelyPrecedes` |
| `Meets` | `b = c` or `d = a` | Symmetric |
| `StartsTogether` | `a = c` | Symmetric |
| `EndsTogether` | `b = d` | Symmetric |

`Contains(point)` is true exactly when `a <= point < b`. Strict containment
means proper inclusion, so a shared start or exclusive end is allowed when the
other bound differs. Strict overlap means crossing periods with neither period
containing the other. `Precedes` and `Succeeds` include adjacency, preserving the
existing date-period semantics. `Meets` is the symmetric adjacency relation.

`InstantPeriod.CompareTo` orders by start, then exclusive end. The existing
`CustomPeriod` comparison operators retain their historical definitions: `<`
means `Precedes`, `>` means `Succeeds`, `<=` means `a <= c` and `b <= d`, and
`>=` means `a >= c` and `b >= d`. Named calendar type comparison operators
retain their component ordering. Use the named relations for comparisons that
have the same interval meaning across the two domains.

### Operations

| Operation on A with B | Result |
| --- | --- |
| `Intersect` | `[max(a, c), min(b, d))` if non-empty, otherwise `null` |
| `Span` | `[min(a, c), max(b, d))` |
| `LeftDifference` | `[a, min(b, c))` if non-empty, otherwise `null` |
| `RightDifference` | `[max(a, d), b)` if non-empty, otherwise `null` |
| `Gap` | `max(0, c - b, a - d)` in whole days for date periods or elapsed `TimeSpan` for instant periods |

Date-valued operations return `IPeriod` values implemented by `CustomPeriod`.
Instant-valued operations return `InstantPeriod`. Intersection and span are
commutative, the span contains both operands, and gap is symmetric. The left
difference, intersection and right difference partition A into disjoint pieces.

| Relative position of A and B | Intersection | Left difference | Right difference |
| --- | --- | --- | --- |
| A entirely before B (including adjacent) | `null` | A | `null` |
| A entirely after B (including adjacent) | `null` | `null` | A |
| Coincident, or A contained by B | A | `null` | `null` |
| A properly contains B | B | `[a, c)` if `a < c` | `[d, b)` if `d < b` |
| A crosses B from the left | `[c, b)` | `[a, c)` | `null` |
| A crosses B from the right | `[a, d)` | `null` | `[d, b)` |

Missing difference pieces in the table are `null`. Both domains reject empty
periods on construction. Set operations never construct an empty period. The
default `CustomPeriod` struct value has invalid empty bounds and cannot be used
as an operand of the algebra. Other invalid/default calendar values are outside
the contract. Equality retains the existing canonical-bounds rule for periods.

```csharp
var quarter = new YearQuarter(2024, 1);
var february = new YearMonth(2024, 2);

var january = quarter.LeftDifference(february);
var march = quarter.RightDifference(february);
Assert.That(january, Is.EqualTo(new YearMonth(2024, 1)));
Assert.That(march, Is.EqualTo(new YearMonth(2024, 3)));
```
