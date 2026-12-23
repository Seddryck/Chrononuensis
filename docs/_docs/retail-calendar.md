---
title: Retail calendars
tags: [quick-start]
---

Use `RetailCalendar` for week-based financial reporting calendars. A retail year consists of four equal quarters of thirteen weeks in a regular year, subdivided into twelve retail periods. Each quarter follows a repeating pattern of weeks.

| `RetailCalendarPattern` | First period | Second period | Third period |
| --- | ---: | ---: | ---: |
| `FourFourFive` | 4 | 4 | 5 |
| `FourFiveFour` | 4 | 5 | 4 |
| `FiveFourFour` | 5 | 4 | 4 |

A 53-week year adds one week to a configurable retail period. Every period remains contiguous and aligned to the configured weekday.

## Define a retail calendar

The default profile uses a February 1 nominal fiscal start, a Sunday first day of week, the first-four-day-week rule, start-year labels, and the 4-4-5 pattern. The extra week goes to period 12 by default.

```csharp
using Chrononuensis;

var calendar = new RetailCalendar(RetailCalendarPattern.FourFourFive);
var year = calendar.GetYear(2023);
var firstPeriod = calendar.GetPeriod(2023, 1);
var thirdPeriod = calendar.GetPeriod(2023, 3);
var lastPeriod = calendar.GetPeriod(2023, 12);

Console.WriteLine(year);              // FY2023
Console.WriteLine(year.StartDate);    // January 29, 2023
Console.WriteLine(year.LastDate);     // February 3, 2024
Console.WriteLine(year.Days);         // 371
Console.WriteLine(firstPeriod.Days);  // 28
Console.WriteLine(thirdPeriod.Days);  // 35
Console.WriteLine(lastPeriod.Days);   // 42
```

The retail year begins at the first whole week aligned according to the nominal fiscal anchor and `FiscalWeekRule`. The default alignment selects the Sunday nearest February 1. The next aligned fiscal week-year start is the exclusive end of the retail year. In the example, FY2023 starts on Sunday, January 29, 2023, and FY2024 starts on Sunday, February 4, 2024. The following retail year has 364 days (52 weeks).

The settings are configurable using the same options as a [fiscal calendar]({{ '/docs/fiscal-calendar/' | relative_url }}#fiscal-weeks):

```csharp
var custom = new RetailCalendar(
    pattern: RetailCalendarPattern.FourFiveFour,
    startMonth: 2,
    startDay: 1,
    yearLabel: FiscalYearLabel.EndYear,
    firstDayOfWeek: DayOfWeek.Sunday,
    weekRule: FiscalWeekRule.FirstFourDayWeek,
    leapWeekPeriod: 6);

var year2024 = custom.GetYear(2024);   // January 29, 2023 to February 3, 2024
```

Year labels use the nominal fiscal anchor and the selected start-year or end-year convention, just like fiscal week-year labels. Aligned weeks may begin before or after their nominal anchor date. For a January 1 nominal anchor, both year-labelling conventions use the same Gregorian year of that anchor. All settings are immutable, and the nominal start date must exist in every Gregorian year.

## Leap-week allocation

`HasLeapWeek(year)` and `GetWeekCount(year)` report whether the aligned year contains 52 or 53 whole weeks. `GetPeriodWeekCount(year, period)` reports the number of weeks in a one-based retail period. The extra week is appended to the configured `LeapWeekPeriod`, which must be between 1 and 12. All later period boundaries shift by seven days in a 53-week year. The quarter and semester containing the selected period gain one week as well.

```csharp
var calendar = new RetailCalendar(RetailCalendarPattern.FourFourFive, leapWeekPeriod: 2);

Console.WriteLine(calendar.HasLeapWeek(2023));            // True
Console.WriteLine(calendar.GetWeekCount(2023));           // 53
Console.WriteLine(calendar.GetPeriodWeekCount(2023, 2));  // 5
Console.WriteLine(calendar.GetPeriodWeekCount(2024, 2));  // 4
Console.WriteLine(calendar.GetQuarter(2023, 1).Days);     // 98 (14 weeks)
Console.WriteLine(calendar.GetSemester(2023, 1).Days);    // 189 (27 weeks)
```

The leap-week allocation affects the retail subdivisions only. Weeks are still numbered chronologically from 1 through 52 or 53. In both profiles above, FY2023 ends after week 53.

## Find, compare and navigate retail periods

Factories accept either labelled components or a date. `GetYear`, `GetSemester`, `GetQuarter`, `GetPeriod` and `GetWeek` return `RetailPeriod` values. Retail period numbers run from 1 to 12, quarter numbers from 1 to 4, semester numbers from 1 to 2, and week numbers from 1 to the calculated week count.

```csharp
var calendar = new RetailCalendar(RetailCalendarPattern.FiveFourFour);
var lastWeek = calendar.GetWeek(2023, 53);
var nextWeek = lastWeek.Next();           // FY2024-W01
var containing = calendar.GetPeriod(lastWeek.LastDate); // FY2023-P12
var nextPeriod = containing.Next();      // FY2024-P01
var date = new DateOnly(2024, 2, 4);
Console.WriteLine(calendar.GetYear(date)); // FY2024
Console.WriteLine(calendar.GetQuarter(date)); // FY2024-Q1
```

The value retains its `Calendar`, `Kind`, labelled `Year`, nullable `Number`, and typed `Value` (`FiscalPeriodComponents`). Navigation through `Next()`, `Previous()` and `Navigate(count)` retains the same retail profile and kind, taking the pattern and leap-year transitions into account. `Navigate(0)` returns the original value. Requests outside the representable date range throw `ArgumentOutOfRangeException`.

`RetailPeriod` implements `ICalendarPeriod` and `INavigablePeriod<RetailPeriod>`. Its equality, hashing and chronological ordering follow the canonical date boundaries, consistently with fiscal and Gregorian periods. Use the existing period relations, set operations and time-zone conversions with retail periods.

## Parse and format

Retail profiles expose a scoped `PeriodDefinition<FiscalPeriodComponents>` for each kind through `GetDefinition(kind)`. They reuse the fiscal custom token registrations. By default, retail values use the following patterns.

| Kind | Format | Example |
| --- | --- | --- |
| Year | `FY{fiscalYear}` | FY2023 |
| Semester | `FY{fiscalYear}-S{fiscalNumber}` | FY2023-S2 |
| Quarter | `FY{fiscalYear}-Q{fiscalNumber}` | FY2023-Q4 |
| Period | `FY{fiscalYear}-P{fiscalNumberPadded}` | FY2023-P12 |
| Week | `FY{fiscalYear}-W{fiscalNumberPadded}` | FY2023-W53 |

```csharp
var calendar = new RetailCalendar();
var parsed = calendar.Parse(RetailPeriodKind.Period, "FY2023-P12");
var alternative = calendar.ParseExact(RetailPeriodKind.Period,
    "P12/2023", "P{fiscalNumberPadded}/{fiscalYear}");
Console.WriteLine(alternative.ToString("{fiscalYear}-P{fiscalNumberPadded}")); // 2023-P12
Console.WriteLine(parsed == alternative); // True
```

The profile supports string, UTF-16 span and UTF-8 span input through `Parse`, `ParseExact`, `TryParse` and `TryParseExact`. `TryCreate` and the `TryParse` methods return `false` with a default value when the components or dates are invalid. The same formats and validation contracts as for [user-defined period definitions]({{ '/docs/format-specifier/' | relative_url }}#user-defined-period-definitions) apply. A valid retail period must have representable, non-empty canonical half-open bounds and a label between 1 and 9999.
