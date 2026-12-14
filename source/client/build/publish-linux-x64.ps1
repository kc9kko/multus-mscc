# Publish MSCC-AV for Ubuntu / Debian amd64 (linux-x64).
# Run from anywhere. Scratch output stays under source/client/publish/.
# This is not a kit by itself. A test .deb is made by build-mscc-av-deb.ps1.

$ErrorActionPreference = "Stop"
$Build = Split-Path -Parent $MyInvocation.MyCommand.Path
$Client = Split-Path -Parent $Build
Set-Location $Client

Write-Host "Building framework-dependent linux-x64 → publish\linux-x64" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r linux-x64 --self-contained false `
  -o "$Client\publish\linux-x64"

Write-Host "Building self-contained linux-x64 → publish\linux-x64-sc" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r linux-x64 --self-contained true `
  -o "$Client\publish\linux-x64-sc"

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "  Framework-dependent: $Client\publish\linux-x64"
Write-Host "  Self-contained:      $Client\publish\linux-x64-sc"
Write-Host "Next: powershell -ExecutionPolicy Bypass -File .\build\build-mscc-av-deb.ps1 -Arch amd64"
