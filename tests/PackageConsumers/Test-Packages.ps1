param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$PackageDirectory
)

$ErrorActionPreference = 'Stop'
$baseline = '0.37.0'
if ($Version -eq $baseline) {
    throw "Validation requires a version different from the pre-split baseline ($baseline)."
}

function Invoke-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed ($LASTEXITCODE)." }
}

function New-Consumer($Folder, $Framework, $Package, $PackageVersion, $OutputType, $Source, $Reference = '') {
    New-Item -ItemType Directory -Force -Path $Folder | Out-Null
    $project = Join-Path $Folder 'Consumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$Framework</TargetFramework>
    <OutputType>$OutputType</OutputType>
    <AssemblyName>$(Split-Path $Folder -Leaf)</AssemblyName>
    <LangVersion>12.0</LangVersion>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="$Package" Version="[$PackageVersion]" />
    $Reference
  </ItemGroup>
</Project>
"@ | Set-Content -Encoding utf8 -Path $project
    Copy-Item (Join-Path $PSScriptRoot $Source) (Join-Path $Folder 'Program.cs')
    return $project
}

function Assert-PackageGraph($Project, $Expected, [switch]$Exact) {
    $assetsPath = Join-Path (Split-Path $Project) 'obj/project.assets.json'
    $assets = Get-Content -Raw $assetsPath | ConvertFrom-Json -AsHashtable
    $actual = @($assets.libraries.Keys | Where-Object { $assets.libraries[$_].type -eq 'package' })
    foreach ($package in $Expected) {
        if ($package -notin $actual) { throw "Missing $package in $Project. Actual packages: $actual" }
    }
    if ($Exact -and $actual.Count -ne $Expected.Count) {
        throw "Unexpected dependencies in project $Project; packages: $actual"
    }
}

$PackageDirectory = (Resolve-Path $PackageDirectory).Path
$escapedFeed = [System.Security.SecurityElement]::Escape($PackageDirectory)
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ('chrononuensis-packages-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $temp | Out-Null

try {
    # Current packages must come from the newly packed artifacts, not
    # from NuGet.org or a pre-existing global package cache.
    $localConfig = Join-Path $temp 'local.config'
    @"
<configuration>
  <packageSources>
    <clear />
    <add key="built" value="$escapedFeed" />
    <add key="public" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="built">
      <package pattern="Chrononuensis" />
      <package pattern="Chrononuensis.Periods" />
      <package pattern="Chrononuensis.NodaTime" />
    </packageSource>
    <packageSource key="public"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -Encoding utf8 -Path $localConfig

    $legacyConfig = Join-Path $temp 'legacy.config'
    @'
<configuration>
  <packageSources>
    <clear />
    <add key="public" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
'@ | Set-Content -Encoding utf8 -Path $legacyConfig

    $localCache = Join-Path $temp 'local-cache'
    $legacyCache = Join-Path $temp 'legacy-cache'

    foreach ($framework in @('net8.0', 'net9.0', 'net10.0')) {
        $root = Join-Path $temp $framework

        $periods = New-Consumer (Join-Path $root 'PeriodsConsumer') $framework 'Chrononuensis.Periods' $Version 'Exe' 'PeriodsConsumer.cs'
        Invoke-DotNet restore $periods --configfile $localConfig --packages $localCache
        Assert-PackageGraph $periods @("Chrononuensis.Periods/$Version") -Exact
        Invoke-DotNet run --project $periods --no-restore -c Release

        $legacy = New-Consumer (Join-Path $root 'LegacyProbe') $framework 'Chrononuensis' $baseline 'Library' 'LegacyProbe.cs'
        Invoke-DotNet restore $legacy --configfile $legacyConfig --packages $legacyCache
        Assert-PackageGraph $legacy @("Chrononuensis/$baseline")
        Invoke-DotNet build $legacy --no-restore -c Release --nologo

        $fullFolder = Join-Path $root 'FullConsumer'
        $full = New-Consumer $fullFolder $framework 'Chrononuensis' $Version 'Exe' 'FullConsumer.cs' '<Reference Include="LegacyProbe"><HintPath>LegacyProbe.dll</HintPath></Reference>'
        # Copy only the old consumer, never the old Chrononuensis assembly.
        Copy-Item (Join-Path (Split-Path $legacy) "bin/Release/$framework/LegacyProbe.dll") $fullFolder
        Invoke-DotNet restore $full --configfile $localConfig --packages $localCache
        Assert-PackageGraph $full @("Chrononuensis/$Version", "Chrononuensis.Periods/$Version")
        Invoke-DotNet run --project $full --no-restore -c Release

        $nodaTime = New-Consumer (Join-Path $root 'NodaTimeConsumer') $framework 'Chrononuensis.NodaTime' $Version 'Exe' 'NodaTimeConsumer.cs'
        Invoke-DotNet restore $nodaTime --configfile $localConfig --packages $localCache
        Assert-PackageGraph $nodaTime @("Chrononuensis.NodaTime/$Version", "Chrononuensis/$Version", "Chrononuensis.Periods/$Version")
        Invoke-DotNet run --project $nodaTime --no-restore -c Release
    }
}
finally {
    # Windows can briefly retain handles to files in the restored package cache.
    # Retry cleanup without changing the outcome of the consumer validation.
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            if (Test-Path -LiteralPath $temp) {
                Remove-Item -Recurse -Force -LiteralPath $temp -ErrorAction Stop
            }
            break
        }
        catch {
            if ($attempt -eq 5) {
                Write-Warning "Could not remove temporary package consumer directory '$temp': $_"
            }
            else {
                Start-Sleep -Seconds 2
            }
        }
    }
}
