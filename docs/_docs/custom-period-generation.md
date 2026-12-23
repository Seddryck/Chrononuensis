---
title: Generating custom period types
tags: [quick-start]
---

`Chrononuensis.Generators` is an opt-in Roslyn analyzer package. It generates strongly typed calendar periods from the runtime definitions provided by `Chrononuensis`. The analyzer uses the C# compiler's generated source mechanism and adds no runtime assembly dependency.

## Install the packages

Add the runtime library and the analyzer at the same release version to a .NET 8, 9 or 10 C# project. The analyzer uses the Roslyn 4.8 API and targets .NET Standard 2.0 so it can load in the .NET 8 SDK and newer compiler hosts. Consumers need C# 12 or later for the examples below.

```sh
dotnet add package Chrononuensis
dotnet add package Chrononuensis.Generators
```

In a project file, a typical reference configuration is:

```xml
<ItemGroup>
  <PackageReference Include="Chrononuensis" Version="$(ChrononuensisVersion)" />
  <PackageReference Include="Chrononuensis.Generators" Version="$(ChrononuensisVersion)" PrivateAssets="all" />
</ItemGroup>
```

Set `ChrononuensisVersion` to a released version containing the generator. `PrivateAssets="all"` keeps the analyzer from flowing transitively to consumers of your own library.

## Define a period in C#

Start with a component value type and a [runtime period definition]({{ '/docs/format-specifier/' | relative_url }}#user-defined-period-definitions). Annotate a static get-only property of type `PeriodDefinition<T>` with `[GeneratePeriod("Name")]`. The generator emits the named period in the property's namespace. This means the same component struct can be used with several different definitions and generated period names.

```csharp
using System;
using Chrononuensis;
using System.Globalization;

namespace AcademicPeriods;

public readonly record struct AcademicTermComponents(int AcademicYear, int Term);

public static class AcademicSchema
{
    private static readonly PeriodFormatToken<AcademicTermComponents> YearToken = new("academicYear",
        (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTermComponents value,
            out AcademicTermComponents result, out int consumed) =>
        {
            result = default;
            consumed = 4;
            if (input.Length < consumed ||
                !int.TryParse(input[..consumed], NumberStyles.None, provider, out var year))
                return false;
            result = value with { AcademicYear = year };
            return true;
        },
        (value, provider) => value.AcademicYear.ToString("D4", provider));

    private static readonly PeriodFormatToken<AcademicTermComponents> TermToken = new("term",
        (ReadOnlySpan<char> input, IFormatProvider provider, AcademicTermComponents value,
            out AcademicTermComponents result, out int consumed) =>
        {
            result = default;
            consumed = 1;
            if (input.IsEmpty || input[0] is < '0' or > '9')
                return false;
            result = value with { Term = input[0] - '0' };
            return true;
        },
        (value, provider) => value.Term.ToString(provider));

    [GeneratePeriod("AcademicTerm")]
    public static PeriodDefinition<AcademicTermComponents> Term { get; } = new(
        name: "AcademicTerm",
        components:
        [
            PeriodComponent<AcademicTermComponents>.Create(
                nameof(AcademicTermComponents.AcademicYear), value => value.AcademicYear, [YearToken],
                year => year is >= 1 and <= 9998 ? null : "Invalid academic year."),
            PeriodComponent<AcademicTermComponents>.Create(
                nameof(AcademicTermComponents.Term), value => value.Term, [TermToken],
                term => term is >= 1 and <= 3 ? null : "Term must be between 1 and 3.")
        ],
        defaultFormat: "{academicYear}-T{term}",
        resolveBounds: value =>
        {
            var start = new DateOnly(value.AcademicYear, 9, 1).AddMonths((value.Term - 1) * 4);
            return (start, start.AddMonths(4));
        },
        validate: value => value is { AcademicYear: 2020, Term: 3 } ? "The term was cancelled." : null);
}
```

The generated `AcademicTerm` is a readonly struct. Use it through its normal constructor or the parsing contracts:

```csharp
using AcademicPeriods;

var spring = AcademicTerm.Parse("2023-T2");
var summer = new AcademicTerm(new(2023, 3));
var alternate = AcademicTerm.ParseExact("T2/2023", "T{term}/{academicYear}");

Console.WriteLine(spring.Value.AcademicYear);        // 2023
Console.WriteLine(spring.Value.Term);                // 2
Console.WriteLine(spring.Days);                      // 121
Console.WriteLine(spring == alternate);              // True
Console.WriteLine(spring.Meets(summer));             // True
Console.WriteLine(spring.ToString());                // 2023-T2
Console.WriteLine(spring.ToString("T{term}/{academicYear}")); // T2/2023
```

`Value` exposes the original strongly typed components, and the static `Definition` exposes the same runtime definition used for construction and parsing. The definition provider should consistently return an immutable definition instance. The generated type implements `ICalendarPeriod`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `IComparable<T>`, `IComparable`, `IEquatable<T>` and `IFormattable`. It offers `Create`, `TryCreate`, `Parse`, `TryParse`, `ParseExact`, and `TryParseExact` for strings and UTF-16 or UTF-8 spans. A default-initialized generated value is uninitialized; the `Try` methods return this default value on failure.

Chronological comparison and equality are based on canonical date bounds, consistent with `DefinedPeriod<T>` and other calendar periods. Use `Definition.CompareComponents` for custom component ordering supplied by a schema. Custom format tokens, alternative formats, validation and boundary rules are supplied by the existing runtime definition API.

## Diagnostics and supported declarations

The attributed property must be static, accessible, get-only, and have a non-nullable `PeriodDefinition<T>` return type. Its containing class or struct must be top-level, non-generic and accessible from generated code in the same assembly. The component type can be any accessible struct; immutable component values are recommended. The generated type is public when its component type is publicly accessible and internal otherwise. Each generated name must be unique in the namespace.

| Diagnostic | Cause |
| --- | --- |
| CHRONO100 | Invalid or reserved generated type name (such as a name matching an emitted API member) |
| CHRONO101 | The definition property is not static, accessible and get-only, or has the wrong type |
| CHRONO102 | The provider or component type is inaccessible or unsupported |
| CHRONO103 | The requested type already exists or two definitions request the same name |

These diagnostics appear during compilation at the annotated declaration. Component-specific and cross-component validation callbacks, token registrations, and boundary calculations run through `PeriodDefinition<T>` at runtime. Duplicate or reserved tokens and invalid formats produce the runtime definition's actionable `ArgumentException`; invalid component values produce `ArgumentException` from construction and `FormatException` from parsing. `TryCreate` and `TryParse` return `false` for invalid values. A static definition initializer that fails exposes its underlying validation exception as the inner exception of `TypeInitializationException`.

The analyzer only generates complete date-bounded calendar periods from runtime definitions. Existing built-in schemas continue to be generated by the library's internal build process.

## Run the sample

The repository includes a complete [AcademicTerm sample project](https://github.com/Seddryck/Chrononuensis/tree/main/samples/AcademicTerm), including custom tokens, cross-component validation, generated type usage and executable assertions. From a repository checkout:

```sh
dotnet run --project samples/AcademicTerm/AcademicTerm.csproj -f net8.0
```

The sample can also consume released NuGet packages by supplying the `ChrononuensisVersion` MSBuild property with the matching package version. Package validation builds and runs this same sample from the packed analyzer and runtime packages on .NET 8, 9 and 10.
