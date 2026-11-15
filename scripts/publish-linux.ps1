# Build a Linux x64 folder and tarball for a temporary SSH host. Docs are not included.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "BravoWeb\BravoWeb.csproj"
$out = Join-Path $root "publish\linux-x64"
$archive = Join-Path $root "publish\atria-linux-x64.tar.gz"

if (Test-Path $out) {
    Remove-Item -Recurse -Force $out
}
New-Item -ItemType Directory -Force -Path $out | Out-Null

dotnet publish $project `
    -c Release `
    -r linux-x64 `
    --self-contained true `
    -o $out `
    /p:PublishReadyToRun=true `
    /p:DebugType=None `
    /p:DebugSymbols=false

Get-ChildItem -Path $out -Recurse -Directory -Filter Docs | Remove-Item -Recurse -Force
Get-ChildItem -Path $out -Recurse -Include *.md,*.pdb -File | Remove-Item -Force

$settings = Join-Path $out "appsettings.json"
if (-not (Test-Path $settings)) {
    Copy-Item (Join-Path $root "BravoWeb\appsettings.Example.json") $settings
}

Copy-Item (Join-Path $PSScriptRoot "run-linux.sh") (Join-Path $out "run.sh") -Force

if (Test-Path $archive) {
    Remove-Item -Force $archive
}
tar -C (Join-Path $root "publish") -czf $archive linux-x64

Write-Host "Folder:  $out"
Write-Host "Package: $archive"
Write-Host "On the server: tar -xzf atria-linux-x64.tar.gz && cd linux-x64 && edit appsettings.json Password && ./run.sh"
