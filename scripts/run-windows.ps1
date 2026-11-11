# Run the published Windows build. PostgreSQL must already be running.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$appDir = Join-Path $root "publish\win-x64"
$exe = Join-Path $appDir "BravoWeb.exe"

if (-not (Test-Path $exe)) {
    Write-Host "Chua co ban publish. Chay truoc: .\scripts\publish-windows.ps1"
    exit 1
}

$env:ASPNETCORE_ENVIRONMENT = if ($env:ASPNETCORE_ENVIRONMENT) { $env:ASPNETCORE_ENVIRONMENT } else { "Production" }
$env:ASPNETCORE_URLS = if ($env:ASPNETCORE_URLS) { $env:ASPNETCORE_URLS } else { "http://localhost:5058" }
$env:DatabaseProvider = if ($env:DatabaseProvider) { $env:DatabaseProvider } else { "PostgreSQL" }

Write-Host "Opening $($env:ASPNETCORE_URLS)"
Write-Host "Admin: $($env:ASPNETCORE_URLS.TrimEnd('/'))/admin"
Set-Location $appDir
& $exe
