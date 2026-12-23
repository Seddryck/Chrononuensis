---
title: Format Specifiers
tags: [quick-start]
---

Chrononuensis supports various **tokens** that allow parsing date and time components from formatted strings.

## Specifying a Format

By default, a character displayed in the format is interpreted as a format specifier unless it is not part of the list of format specifiers. This allows for intuitive formats such as `yyyy-MM`, which are easily readable.

If a character is part of the format specifiers but needs to be treated as a literal, enclose it in either single `'` or double quotes `"`. For example, in `'year:'yyyy`, the  `y` in *year* is interpreted as a literal since it is enclosed in quotes. If your format includes a single quote character, enclose the entire string in double quotes, and vice versa, to avoid ambiguity.

For complex format specifiers, such as [Roman numerals](roman-numeral.md), enclose the format specifiers in curly braces and separate different parts using colons (`:`).

### **Examples:**

The following formats specify a four-digit year and a two-digit, zero-padded month:

| Format | Simple | Quoted | Curly |
|--------|--------|--------|--------|
| Standard numeric representation | `yyyy-MM` | `yyyy'-'MM` | `{yyyy}'-'{MM}` |
| Roman numeral for month |  |  | `{yyyy}-{MM:RN}` |
| Roman numeral for year |  |  | `{yyyy:RN}-{MM}` |

## List of Tokens

Below is a list of all supported tokens, grouped by category.

{% for group in site.data.tokens %}

## {{ group.group }}

<table>
  <thead>
    <tr>
      <th>Token Name</th>
      <th>Pattern</th>
      <th>Description</th>
    </tr>
  </thead>
  <tbody>

  {% for member in group.members %}
    <tr>
      <td><strong>{{ member.name }}</strong></td>
      <td><code>{{ member.pattern }}</code></td>
      <td>Extracts the {{ group.group | downcase }} component.</td>
    </tr>
    {% endfor %}
  </tbody>
</table>
{% endfor %}

## **Usage Example**

You can use these tokens with a parser to extract specific date components:

```csharp
var parser = new YearMonthParser();
(int year, int month) = parser.Parse("2025-08", "yyyy-MM");

Console.WriteLine($"Year: {year}, Month: {month}");
```

Parsing a Day of Year Format

```csharp
var parser = new YearDayParser();
(int year, int dayOfYear) = parser.Parse("2025-256", "yyyy-jjj");

Console.WriteLine($"Year: {year}, Day of Year: {dayOfYear}");
```

## User-defined format tokens

`PeriodFormatToken<T>` binds a name to a parser and formatter for a consumer-defined value type. `PeriodFormat<T>` combines those tokens with literals into a reusable format. You can create several format instances with different patterns or token implementations.

For example, define an academic term and its two components:

```csharp
using Chrononuensis;
using System.Globalization;

var yearToken = new PeriodFormatToken<AcademicTerm>("academicYear",
    (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm current,
        out AcademicTerm result, out int consumed) =>
    {
        result = default;
        consumed = 4;
        if (input.Length < 4 ||
            !int.TryParse(input[..4], NumberStyles.None, provider, out var year) || year < 1)
            return false;
        result = current with { Year = year };
        return true;
    },
    (value, provider) => value.Year.ToString("D4", provider));

var termToken = new PeriodFormatToken<AcademicTerm>("term",
    (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTerm current,
        out AcademicTerm result, out int consumed) =>
    {
        result = default;
        consumed = 1;
        if (input.IsEmpty || input[0] is < '1' or > '3')
            return false;
        result = current with { Term = input[0] - '0' };
        return true;
    },
    (value, provider) => value.Term.ToString(provider));

var format = new PeriodFormat<AcademicTerm>("{academicYear}-T{term}", [yearToken, termToken]);
var term = format.Parse("2025-T2");
var text = format.Format(term); // 2025-T2
var alternate = new PeriodFormat<AcademicTerm>("T{term}/{academicYear}", [yearToken, termToken]);
var alternateText = alternate.Format(term); // T2/2025

record struct AcademicTerm(int Year, int Term);
```

A custom format references tokens by their case-sensitive names in braces. Text outside braces is literal. Use single or double quotes to include literal braces or quotes of the other kind. Token names must start with an ASCII letter and contain only ASCII letters, digits or underscores. Duplicate registrations, built-in token names, unknown tokens and malformed patterns are rejected when creating the format.

Each parser receives the remaining input, the effective format provider and the result accumulated from earlier tokens. It should validate its component, update the value and report the number of characters consumed. On invalid input return `false`. The initial value is `default(T)`. Every input character must be consumed by the format. `Parse` throws `FormatException` for invalid input, while `TryParse` returns `false` and the default value. Both methods accept UTF-16 and UTF-8 spans. A formatter receives the completed value and the same kind of format provider and should return the non-empty text for its token.

Token names are scoped to a format instance. The format is immutable, and the same token definitions can be reused in multiple format instances. Use callbacks and providers that are thread-safe if instances will be shared across threads. The default provider is `CultureInfo.CurrentUICulture` at the time of each operation.

This API is intended for custom value types. Existing calendar types continue to use their existing built-in format specifiers. Custom value types supply their own validation, comparison and period boundaries.
