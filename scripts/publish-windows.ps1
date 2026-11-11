# Build a Windows folder that runs without Visual Studio.
# Needs the .NET 9 SDK once, to publish. The output is self-contained.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "BravoWeb\BravoWeb.csproj"
$out = Join-Path $root "publish\win-x64"

if (-not (Test-Path (Join-Path $root "BravoWeb\appsettings.json"))) {
    Copy-Item (Join-Path $root "BravoWeb\appsettings.Example.json") (Join-Path $root "BravoWeb\appsettings.json")
    Write-Host "Created BravoWeb\appsettings.json from Example. Edit the Postgres password before running."
}

New-Item -ItemType Directory -Force -Path $out | Out-Null
dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o $out `
    /p:PublishReadyToRun=true

Write-Host ""
Write-Host "Published to: $out"
Write-Host "Start with:   .\scripts\run-windows.ps1"
