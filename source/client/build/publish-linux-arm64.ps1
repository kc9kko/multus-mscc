# Publish MSCC-AV for Raspberry Pi OS 64-bit (linux-arm64).
# Run from anywhere. Scratch output stays under source/client/publish/.

$ErrorActionPreference = "Stop"
$Build = Split-Path -Parent $MyInvocation.MyCommand.Path
$Client = Split-Path -Parent $Build
Set-Location $Client

Write-Host "Building framework-dependent linux-arm64 → publish\linux-arm64" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r linux-arm64 --self-contained false `
  -o "$Client\publish\linux-arm64"

Write-Host "Building self-contained linux-arm64 → publish\linux-arm64-sc" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r linux-arm64 --self-contained true `
  -o "$Client\publish\linux-arm64-sc"

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "  Framework-dependent: $Client\publish\linux-arm64   (needs .NET 9 on Pi)"
Write-Host "  Self-contained:      $Client\publish\linux-arm64-sc (larger; copy whole folder)"
Write-Host "Next: powershell -ExecutionPolicy Bypass -File .\build\build-mscc-av-deb.ps1 -Arch arm64"
