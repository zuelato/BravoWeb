# Build a Linux x64 folder for a server that has no Docker.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "BravoWeb\BravoWeb.csproj"
$out = Join-Path $root "publish\linux-x64"

New-Item -ItemType Directory -Force -Path $out | Out-Null
dotnet publish $project `
    -c Release `
    -r linux-x64 `
    --self-contained true `
    -o $out `
    /p:PublishReadyToRun=true

Write-Host "Published to: $out"
Write-Host "On the server: chmod +x BravoWeb && DatabaseProvider=PostgreSQL ASPNETCORE_URLS=http://0.0.0.0:8088 ./BravoWeb"
