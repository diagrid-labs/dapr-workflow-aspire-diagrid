# Packs the Diagrid Aspire integration from a local clone into ./local-packages.
# Usage: scripts/pack-integration.ps1 [-Path <path-to-diagrid-aspire-clone>]
# Path falls back to $env:DIAGRID_ASPIRE_PATH, then ../diagrid-aspire.
param([string]$Path)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not $Path) { $Path = $env:DIAGRID_ASPIRE_PATH }
if (-not $Path) { $Path = '../diagrid-aspire' }

$project = Join-Path $Path 'Hosting.Diagrid/Hosting.Diagrid.csproj'
if (-not (Test-Path $project)) {
    Write-Error "No Hosting.Diagrid/Hosting.Diagrid.csproj under '$Path'. Pass -Path, or set DIAGRID_ASPIRE_PATH."
    exit 1
}

Write-Host "Integration clone: $Path"
Write-Host "Branch: $(git -C $Path rev-parse --abbrev-ref HEAD)"
Write-Host "Commit: $(git -C $Path rev-parse --short HEAD)"

$suffix = "local.$(Get-Date -Format 'yyyyMMddHHmm')"
dotnet pack $project -c Release -o ./local-packages "-p:VersionSuffix=$suffix"
if ($LASTEXITCODE -ne 0) { Write-Error 'dotnet pack failed.'; exit $LASTEXITCODE }

$pkg = Get-ChildItem ./local-packages -Filter "Diagrid.Aspire.Hosting.*-$suffix.nupkg" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
$version = $pkg.BaseName -replace '^Diagrid\.Aspire\.Hosting\.', ''
Write-Host "Version: $version"
