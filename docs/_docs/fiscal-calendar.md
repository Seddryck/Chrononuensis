---
title: Fiscal calendars
tags: [quick-start]
---

Use `FiscalCalendar` to define a reusable fiscal calendar with a fixed annual start date, start-year or end-year labels, and configurable week numbering. The calendar exposes fiscal years, semesters, quarters, month-based periods and whole weeks as `FiscalPeriod` values.

## Fiscal year and subdivisions

An end-labelled fiscal year starting April 1 identifies `FY2025` as April 1, 2024 through March 31, 2025.

```csharp
using Chrononuensis;

var calendar = new FiscalCalendar(
    startMonth: 4, startDay: 1, yearLabel: FiscalYearLabel.EndYear);
var year = calendar.GetYear(2025);
var quarter = calendar.GetQuarter(2025, 1);
var semester = calendar.GetSemester(2025, 2);
var period = calendar.GetMonth(2025, 11);

Console.WriteLine(year);             // FY2025
Console.WriteLine(year.StartDate);   // April 1, 2024
Console.WriteLine(year.LastDate);    // March 31, 2025
Console.WriteLine(quarter);          // FY2025-Q1 (April through June 2024)
Console.WriteLine(semester);         // FY2025-S2 (October 2024 through March 2025)
Console.WriteLine(period);           // FY2025-P11 (February 2025)
```

The `StartYear` convention labels this same fiscal year `FY2024`. For a calendar starting January 1, both conventions identify the same Gregorian year. A year begins on the configured month and day and ends at the next annual start. Quarters and semesters contain three and six fiscal months, respectively. All month subdivisions are calculated from the original start, with shorter months using their last day when the anchor day is absent. A January 31 start therefore has February 28 (or February 29 in a leap year) and March 31 as its next two month boundaries.

The configured start date must exist in every Gregorian year, so February 29 and dates such as April 31 are rejected. The calendar and its settings are immutable. Periods must have representable, non-empty canonical half-open bounds and a label between 1 and 9999.

## Find and navigate periods

The same factories accept a `DateOnly` to find the containing fiscal period.

```csharp
var leapDay = new DateOnly(2024, 2, 29);
var fourthQuarter = calendar.GetQuarter(leapDay); // FY2024-Q4
var firstQuarter = fourthQuarter.Next();         // FY2025-Q1
var previousYear = calendar.GetYear(2025).Previous(); // FY2024
var futureMonth = calendar.GetMonth(2025, 12).Navigate(2); // FY2026-P02
```

A period retains its `Calendar`, `Kind`, `Year`, nullable `Number`, and typed `Value`. `Next()`, `Previous()` and `Navigate(count)` retain the calendar and period kind and follow fiscal boundaries. `Navigate(0)` returns the original period, and requests outside the representable date range throw `ArgumentOutOfRangeException`.

`FiscalPeriod` implements `ICalendarPeriod` and `INavigablePeriod<FiscalPeriod>`. Equality and hashing use the inclusive start and exclusive end dates, including equality with equivalent periods from other calendars and with Gregorian periods or `CustomPeriod`. Chronological comparison orders fiscal periods by start and then exclusive end. The period provides the usual date properties, interval algebra and calendar-to-instant conversions.

## Fiscal weeks

Fiscal weeks are seven-day intervals beginning on the configured `FirstDayOfWeek`. Select the rule for the first week of a fiscal week-year:

| `FiscalWeekRule` | Week 1 |
| --- | --- |
| `ContainsFirstDay` | The week containing the fiscal year's first date |
| `FirstFullWeek` | The first whole week starting on or after the fiscal-year start |
| `FirstFourDayWeek` | The first week containing at least four dates of the fiscal year |

```csharp
var weekly = new FiscalCalendar(4, 1, FiscalYearLabel.EndYear,
    DayOfWeek.Sunday, FiscalWeekRule.FirstFullWeek);
var firstWeek = weekly.GetWeek(2025, 1);
Console.WriteLine(firstWeek);           // FY2025-W01
Console.WriteLine(firstWeek.StartDate); // April 7, 2024
Console.WriteLine(weekly.GetWeekCount(2025));
```

The fiscal week-year begins at its first aligned week and ends at the first aligned week of the next fiscal year. It has 52 or 53 whole weeks. A date near an annual boundary can belong to a different labelled week-year than its month-based fiscal year. `GetWeek(date)` follows the week-year rule, and `GetYear(date)` follows the exact annual start date.

The default calendar starts January 1, uses start-year labels, starts weeks on Monday and selects `FirstFourDayWeek`. These week settings agree with ISO week numbering.

## Parse and format

Every fiscal kind is backed by a scoped `PeriodDefinition<FiscalPeriodComponents>` and the normal custom token contracts. The default formats are:

| Kind | Format | Example |
| --- | --- | --- |
| Year | `FY{fiscalYear}` | FY2025 |
| Semester | `FY{fiscalYear}-S{fiscalNumber}` | FY2025-S2 |
| Quarter | `FY{fiscalYear}-Q{fiscalNumber}` | FY2025-Q4 |
| Month | `FY{fiscalYear}-P{fiscalNumberPadded}` | FY2025-P11 |
| Week | `FY{fiscalYear}-W{fiscalNumberPadded}` | FY2025-W09 |

```csharp
var parsed = calendar.Parse(FiscalPeriodKind.Quarter, "FY2025-Q4");
var alternate = calendar.ParseExact(FiscalPeriodKind.Quarter,
    "Q4/2025", "Q{fiscalNumber}/{fiscalYear}");
Console.WriteLine(alternate.ToString("{fiscalYear}-Q{fiscalNumber}")); // 2025-Q4
```

`fiscalYear` parses and formats four digits, `fiscalNumber` accepts one or two digits, and `fiscalNumberPadded` accepts and formats two digits. Explicit formats must include exactly one token per component. `GetDefinition(kind)` exposes the immutable runtime definition, including its component registrations. `Parse`, `ParseExact`, `TryParse` and `TryParseExact` accept strings and UTF-16 or UTF-8 spans. Invalid values or out-of-range date bounds fail validation, and `TryCreate` and the `TryParse` methods return `false` with a default fiscal value.

## Retail calendar example using extensible definitions

A retail calendar can divide its week-year into twelve periods with repeating 4-4-5, 4-5-4 or 5-4-4 week lengths. The week-year's alignment controls its start, and a 53-week year must assign the extra week to a period. This example creates a custom 4-4-5 period definition, assigning the extra week to period 12. It reuses the fiscal component contracts and whole fiscal weeks.

```csharp
var weeks = new FiscalCalendar(2, 1, FiscalYearLabel.StartYear,
    DayOfWeek.Sunday, FiscalWeekRule.FirstFourDayWeek);
int[] pattern = [4, 4, 5];
var retail = new PeriodDefinition<FiscalPeriodComponents>(
    "RetailPeriod",
    weeks.GetDefinition(FiscalPeriodKind.Month).Components,
    "FY{fiscalYear}-P{fiscalNumberPadded}",
    value =>
    {
        int number = value.Number!.Value;
        int position = (number - 1) % 3;
        int offset = (((number - 1) / 3) * 13) + pattern.Take(position).Sum();
        int length = pattern[position] + (number == 12 ? weeks.GetWeekCount(value.Year) - 52 : 0);
        var first = weeks.GetWeek(value.Year, offset + 1);
        var last = first.Navigate(length - 1);
        return (first.StartDate, last.EndDateExclusive);
    },
    validate: value => value.Number is >= 1 and <= 12 ? null : "Invalid retail period.");

var retailEnd = retail.Parse("FY2023-P12");
Console.WriteLine(retailEnd.Days); // 42 (six weeks in this 53-week year)
```

Choose `[4, 5, 4]` or `[5, 4, 4]` for the other common patterns. This custom definition provides validated `DefinedPeriod<FiscalPeriodComponents>` values. For these standard patterns, use the dedicated [RetailCalendar profile]({{ '/docs/retail-calendar/' | relative_url }}) with configurable leap-week allocation and built-in retail subdivision navigation.
