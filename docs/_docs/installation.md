---
title: Installation
tags: [quick-start]
---

This guide explains how to install Chrononuensis using **NuGet** and the **.NET CLI**.

### Choose the package that matches your needs

| Package | Contents | Runtime dependencies |
|---|---|---|
| `Chrononuensis.Periods` | `CustomPeriod`, `InstantPeriod`, typed period interfaces, shared algebra and explicit time-zone conversion | .NET base class library only |
| `Chrononuensis` | Named periods, parsing, formatting, localization and the period domain | `Chrononuensis.Periods` and Pidgin |
| `Chrononuensis.NodaTime` | Optional calendar shifting using NodaTime | `Chrononuensis` and NodaTime |
| `Chrononuensis.Generators` | Optional consumer-facing source generator for named custom periods | Compiler-only analyzer (.NET Standard 2.0); no runtime dependency |

The three runtime packages target .NET 8, 9 and 10. All packages are released at the same version. The opt-in `Chrononuensis.Generators` analyzer targets .NET Standard 2.0 and uses the Roslyn 4.8 API compatible with .NET 8 and later SDKs. The built-in schema generator remains an implementation detail of the full package.

If you only construct or manipulate periods, install:

```sh
dotnet add package Chrononuensis.Periods
```

```csharp
using Chrononuensis;
using Chrononuensis.Extensions;

var dates = new CustomPeriod(new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 1));
var instants = dates.ToInstantPeriod(TimeZoneInfo.Utc);
```

Existing `Chrononuensis` consumers continue to install the full package as before. The domain package is restored automatically. No namespace or source API changes are required: the full assembly forwards the moved public types to `Chrononuensis.Periods.dll`, including the existing conversion extensions and recognition interface. The compatibility target is to allow already compiled consumers of version 0.37.0 to use the new package and its transitive dependency without recompilation. Applications that load DLLs manually must deploy both assemblies. Reflection code that depends on the defining assembly name (such as `typeof(CustomPeriod).Assembly`) will now observe the domain assembly rather than the convenience assembly.

For maintainers, `./package.ps1 -Version 0.38.0-local` builds and packs the three runtime packages and the consumer analyzer. It validates the dependency graph and runs isolated NuGet consumers targeting .NET 8, 9 and 10; the compatibility probe is compiled against the published 0.37.0 package and run unchanged against the newly packed version. The analyzer package is checked for its compiler-only layout, and the generated academic-term sample is compiled and executed from isolated NuGet consumers.

To generate named custom calendar types, install `Chrononuensis` and `Chrononuensis.Generators` at the same version. See [Generating custom period types]({{ '/docs/custom-period-generation/' | relative_url }}) for details.

## Add Chrononuensis to a .NET Project

You can install Chrononuensis in an existing .NET project using:

### Using .NET CLI

#### Creating a new reference using .NET CLI

If you're using the .NET command-line interface (CLI), open a terminal in your project's root directory and run:

```sh
dotnet add package Chrononuensis
```

This will:

* Add the Chrononuensis package to your project.
* Update the csproj file to include it as a dependency.

#### Updating an existing reference using .NET CLI

Before updating, check the currently installed version by running:

```sh
dotnet list package Chrononuensis
```

This will output something like:

```plaintext
Package Reference      Resolved Version    Latest Version
-------------------    ----------------    --------------
Chrononuensis         1.2.0               1.3.0
```

If a newer version is available, proceed with the update.

update the package by running:

```sh
dotnet add package Chrononuensis --prerelease
```

or specify a version explicitly:

```sh
dotnet add package Chrononuensis --version 1.3.0
```

This updates Chrononuensis in your .csproj file.

### Using NuGet Package Manager

#### Creating a new reference using NuGet Package Manager

Open your .NET project in Visual Studio.

Open the Package Manager Console (Tools > NuGet Package Manager > Package Manager Console).

Run the following command:

```powershell
Install-Package Chrononuensis
```

#### Updating an existing reference using NuGet Package Manager

1. Open Visual Studio.
1. Go to Tools > NuGet Package Manager > Manage NuGet Packages for Solution.
1. Find Chrononuensis in the Installed tab.
1. Click Update to install the latest version.

Alternatively, use the Package Manager Console and run:

```powershell
Update-Package Chrononuensis
```

This will update Chrononuensis to the latest available version.

## Verify Installation

After installing, check that the package was added correctly:

```sh
dotnet list package
```

You should see Chrononuensis in the list of installed packages.
