# Chrononuensis

![Logo](https://raw.githubusercontent.com/Seddryck/Chrononuensis/main/assets/chrononuensis-icon-128.png)

Chrononuensis is a library for parsing complex time periods like year-month, year-quarter, month-week, and year-week. Effortlessly decode and validate non-standard formats, handle fiscal calendars, ordinal days, and custom cycles. Lightweight, flexible, and precise, it structures time data with ease.

[About][] | [Installing][] | [Quickstart][]

[About]: #about (About)
[Installing]: #installing (Installing)
[Quickstart]: #quick-start (Quickstart)

## About

**Social media:** [![website](https://img.shields.io/badge/website-seddryck.github.io/Chrononuensis-fe762d.svg)](https://seddryck.github.io/Chrononuensis)
[![twitter badge](https://img.shields.io/badge/twitter%20Chrononuensis-@Seddryck-blue.svg?style=flat&logo=twitter)](https://twitter.com/Seddryck)

**Releases:** [![GitHub releases](https://img.shields.io/github/v/release/seddryck/chrononuensis?label=GitHub%20releases)](https://github.com/seddryck/chrononuensis/releases/latest) 
[![nuget](https://img.shields.io/nuget/v/Chrononuensis.svg)](https://www.nuget.org/packages/Chrononuensis/) [![GitHub Release Date](https://img.shields.io/github/release-date/seddryck/Chrononuensis.svg)](https://github.com/Seddryck/Chrononuensis/releases/latest) [![licence badge](https://img.shields.io/badge/License-Apache%202.0-yellow.svg)](https://github.com/Seddryck/Chrononuensis/blob/master/LICENSE) 

**Dev. activity:** [![GitHub last commit](https://img.shields.io/github/last-commit/Seddryck/Chrononuensis.svg)](https://github.com/Seddryck/Chrononuensis/commits)
![Still maintained](https://img.shields.io/maintenance/yes/2026.svg)
![GitHub commit activity](https://img.shields.io/github/commit-activity/y/Seddryck/Chrononuensis)

**Continuous integration builds:** [![Build status](https://ci.appveyor.com/api/projects/status/omt58fj96enn9p34?svg=true)](https://ci.appveyor.com/project/Seddryck/Chrononuensis/)
[![Tests](https://img.shields.io/appveyor/tests/seddryck/Chrononuensis.svg)](https://ci.appveyor.com/project/Seddryck/Chrononuensis/build/tests)
[![CodeFactor](https://www.codefactor.io/repository/github/seddryck/Chrononuensis/badge)](https://www.codefactor.io/repository/github/seddryck/Chrononuensis)
[![codecov](https://codecov.io/github/Seddryck/Chrononuensis/branch/main/graph/badge.svg?token=ZXR5A0QJXF)](https://codecov.io/github/Seddryck/Chrononuensis)
<!-- [![FOSSA Status](https://app.fossa.com/api/projects/git%2Bgithub.com%2FSeddryck%2FChrononuensis.svg?type=shield)](https://app.fossa.com/projects/git%2Bgithub.com%2FSeddryck%2FChrononuensis?ref=badge_shield) -->

**Status:** [![stars badge](https://img.shields.io/github/stars/Seddryck/Chrononuensis.svg)](https://github.com/Seddryck/Chrononuensis/stargazers)
[![Bugs badge](https://img.shields.io/github/issues/Seddryck/Chrononuensis/bug.svg?color=red&label=Bugs)](https://github.com/Seddryck/Chrononuensis/issues?utf8=%E2%9C%93&q=is:issue+is:open+label:bug+)
[![Top language](https://img.shields.io/github/languages/top/seddryck/Chrononuensis.svg)](https://github.com/Seddryck/Chrononuensis/search?l=C%23)

## Installing

### Using .NET CLI

Creating a new reference using .NET CLI
If you’re using the .NET command-line interface (CLI), open a terminal in your project’s root directory and run:

```sh
dotnet add package Chrononuensis
```
This will:

- Add the Chrononuensis package to your project.
- Update the csproj file to include it as a dependency.

### Package selection

Use `Chrononuensis` for named calendar types and parsing, or install `Chrononuensis.Periods` for the BCL-only period domain (date/instant values, relations, set operations and time-zone conversion). Both support .NET 8, 9 and 10 and are versioned together. The full package automatically restores the domain package. Public namespaces stay unchanged; moved types are forwarded for binary compatibility.

```sh
dotnet add package Chrononuensis.Periods
```

For custom named calendar periods, install the optional `Chrononuensis.Generators` analyzer alongside `Chrononuensis` at the same release version. Annotate a static `PeriodDefinition<T>` property with `[GeneratePeriod("AcademicTerm")]` to generate a strongly typed calendar value. See the [custom period generation guide](https://seddryck.github.io/Chrononuensis/docs/custom-period-generation/) and [working sample](https://github.com/Seddryck/Chrononuensis/tree/main/samples/AcademicTerm).

[More info and migration guidance](https://seddryck.github.io/Chrononuensis/docs/installation/)

## Quick-start

### Use the structures
Structs in Chrononuensis are lightweight data structures designed to hold parsed data. They are optimized for performance and memory efficiency. They are immutable where possible, ensuring data integrity.

#### Manually create a struct by passing values

You can create a struct directly by passing its required values to the constructor.

Chrononuensis follows a consistent parameter ordering for struct constructors and parsers. This order follows a decreasing specificity pattern, similar to how DateTime works in .NET. i.e. for the YearMonth struct, Year comes before Month, following a logical decreasing order.

```csharp
// Create a Year-Month period for July 2025
var yearMonth = new YearMonth(2025, 7);
```

#### Parsing from a string

The static `YearMonth.Parse` method reads the year and month from a formatted string and constructs a `YearMonth`.

```csharp
YearMonth other = YearMonth.Parse("2025-08", "yyyy-MM");
```

In this example,

- `2025-08` is the input string.
- `yyyy-MM` is the format that defines how the input should be interpreted.

### Low-level parsers

For most uses, call `Parse` on the struct you want, such as `YearMonth.Parse`. Parser classes are low-level APIs intended mainly for extensibility and for cases where you need the individual components, such as constructing your own type.

`YearMonthParser.Parse` returns an `(int Year, int Month)` tuple.

```csharp
using Chrononuensis.Parsers;

var parser = new YearMonthParser();
(int year, int month) = parser.Parse("2025-08", "yyyy-MM", provider: null);
```

[More info](https://seddryck.github.io/Chrononuensis/docs/quick-start/)

### List of supported structures and parsers

Chrononuensis provides generated structures and matching parsers for the following date-based information:

| Structure and parser | Implements `ICalendarPeriod` |
|---|---|
| `Century` / `CenturyParser` | Yes |
| `Decade` / `DecadeParser` | Yes |
| `Olympiad` / `OlympiadParser` | Yes |
| `Year` / `YearParser` | Yes |
| `YearSemester` / `YearSemesterParser` | Yes |
| `YearQuarter` / `YearQuarterParser` | Yes |
| `YearMonth` / `YearMonthParser` | Yes |
| `YearWeek` / `YearWeekParser` | Yes |
| `YearDay` / `YearDayParser` | Yes |
| `MonthDay` / `MonthDayParser` | No; without a year it does not identify a continuous time span |

`CustomPeriod` is a hand-written `ICalendarPeriod` implementation for an arbitrary half-open date range. `InstantPeriod` implements `IInstantPeriod` for half-open ranges of instants with sub-day precision. Both implement the common `IPeriod` abstraction through `IPeriod<DateOnly>` and `IPeriod<DateTimeOffset>`, respectively. Neither has a matching parser.

[Structure and parser details](https://seddryck.github.io/Chrononuensis/docs/structures/) · [Date periods](https://seddryck.github.io/Chrononuensis/docs/period/) · [Instant periods](https://seddryck.github.io/Chrononuensis/docs/instant-period/) · [Period relations and set operations](https://seddryck.github.io/Chrononuensis/docs/period-algebra/)

### List of supported format specifiers

- Century: `c`, `cc`, `{c:RN}`, `{cc:RN}`
- Decade: `tt`, `tttt`
- Olympiad: `o`, `{o:RN}`
- Year: `yy`, `yyyy`, `{yy:RN}`, `{yyyy:RN}`
- Semester: `S`
- Quarter: `q`
- Month: `M`, `MM`, `MMM`, `MMMM`, `{M:RN}`, `{MM:RN}`
- Week: `w`, `ww`
- Day of year: `j`, `jjj`
- Day: `d`, `dd`, `{d:RN}`, `{dd:RN}`

`MMM` and `MMMM` accept both ordinary and genitive month names from the supplied culture, with or without a day. For example, `YearMonth.Parse` accepts both `январь 2026` and `января 2026` with `MMMM yyyy` and `ru-RU`.

[More info](https://seddryck.github.io/Chrononuensis/docs/format-specifier/)

### Optional NodaTime integration

Install `Chrononuensis.NodaTime` to shift calendar ranges by NodaTime periods.
The core `Chrononuensis` package has no NodaTime dependency.

```csharp
using Chrononuensis;
using Chrononuensis.Extensions;
using NodaTime;

ICalendarPeriod quarter = new YearQuarter(2025, 1);
ICalendarPeriod shifted = quarter.Shift(Period.FromMonths(1));
// [2025-02-01, 2025-05-01)
```
