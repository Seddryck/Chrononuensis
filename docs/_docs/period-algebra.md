---
title: Period relations and set operations
tags: [quick-start]
---

[Date periods]({{ '/docs/period/' | relative_url }}) (`ICalendarPeriod`) and [instant periods]({{ '/docs/instant-period/' | relative_url }}) (`IInstantPeriod`) use the same
half-open algebra exposed on `IPeriod<T>`. Generic equality, containment, relations, intersection, span, and differences are available for both `IPeriod<DateOnly>` and `IPeriod<DateTimeOffset>`. The following definitions apply to non-empty periods
`A = [a, b)` and `B = [c, d)`, where `a < b` and `c < d`. All comparisons
are between dates or between UTC instants in the respective domain.

## Relations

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

## Operations

| Operation on A with B | Result |
| --- | --- |
| `Intersect` | `[max(a, c), min(b, d))` if non-empty, otherwise `null` |
| `Span` | `[min(a, c), max(b, d))` |
| `LeftDifference` | `[a, min(b, c))` if non-empty, otherwise `null` |
| `RightDifference` | `[max(a, d), b)` if non-empty, otherwise `null` |
| `Gap` | `max(0, c - b, a - d)` in whole days for date periods or elapsed `TimeSpan` for instant periods |

Generic set operations return `IPeriod<T>`, implemented by `CustomPeriod` for dates or `InstantPeriod` for instants. Date-valued calendar-specific overloads return `ICalendarPeriod` values implemented by `CustomPeriod`.
Instant-specific overloads return `IInstantPeriod` values implemented by `InstantPeriod`. Intersection and span are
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

## Date-period example

```csharp
var quarter = new YearQuarter(2024, 1);
var february = new YearMonth(2024, 2);

var january = quarter.LeftDifference(february);
var march = quarter.RightDifference(february);
Assert.That(january, Is.EqualTo(new YearMonth(2024, 1)));
Assert.That(march, Is.EqualTo(new YearMonth(2024, 3)));
```

## Instant-period example

Two overlapping instant periods share a 30-minute intersection, even when their endpoints have different offsets.

```csharp
var first = new InstantPeriod(
    new DateTimeOffset(2025, 1, 15, 8, 30, 0, TimeSpan.Zero),
    new DateTimeOffset(2025, 1, 15, 10, 0, 0, TimeSpan.Zero));
var second = new InstantPeriod(
    new DateTimeOffset(2025, 1, 15, 11, 30, 0, TimeSpan.FromHours(2)),
    new DateTimeOffset(2025, 1, 15, 12, 30, 0, TimeSpan.FromHours(2)));

Assert.That(first.StrictlyOverlaps(second), Is.True);
Assert.That(first.Intersect(second)!.Duration, Is.EqualTo(TimeSpan.FromMinutes(30)));
Assert.That(first.Gap(second), Is.EqualTo(TimeSpan.Zero));
```
