param(
    [string]$Version = $env:GitVersion_SemVer,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '.packages'),
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Version)) {
    throw 'Specify -Version or set GitVersion_SemVer to a release-compatible version.'
}

function Invoke-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed ($LASTEXITCODE)." }
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$OutputDirectory = (Resolve-Path $OutputDirectory).Path

if (-not $NoBuild) {
    Invoke-DotNet build (Join-Path $PSScriptRoot 'Chrononuensis.sln') "-p:Version=$Version" -c Release --nologo
}

# These are portable managed packages. Pack the already built net8.0,
# net9.0 and net10.0 outputs once at the same version.
$projects = @(
    'src/Chrononuensis.Periods/Chrononuensis.Periods.csproj',
    'src/Chrononuensis.Core/Chrononuensis.csproj',
    'src/Chrononuensis.NodaTime/Chrononuensis.NodaTime.csproj'
)
foreach ($project in $projects) {
    Invoke-DotNet pack (Join-Path $PSScriptRoot $project) "-p:Version=$Version" -c Release --include-symbols --no-build --nologo --output $OutputDirectory
}

# The portable analyzer runs inside the compiler and embeds its debug symbols.
Invoke-DotNet pack (Join-Path $PSScriptRoot 'src/Chrononuensis.Generators/Chrononuensis.Generators.csproj') "-p:Version=$Version" -c Release --no-build --nologo --output $OutputDirectory

& (Join-Path $PSScriptRoot 'tests/PackageConsumers/Test-Packages.ps1') -Version $Version -PackageDirectory $OutputDirectory
