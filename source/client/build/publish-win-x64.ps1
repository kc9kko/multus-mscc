# Publish MSCC-AV for Windows x64. The self-contained folder holds MSCC-AV.exe.
# Run from anywhere (the script locates itself). No installer and no copy into C:\mscc-net9.
# It also publishes MSCC-Remote.exe (the server start/stop window) as a single file to publish\win-x64-remote.

$ErrorActionPreference = "Stop"
$Build = Split-Path -Parent $MyInvocation.MyCommand.Path
$Client = Split-Path -Parent $Build
Set-Location $Client

Write-Host "Building framework-dependent win-x64 → publish\win-x64" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r win-x64 --self-contained false `
  -o "$Client\publish\win-x64"

Write-Host "Building self-contained win-x64 → publish\win-x64-sc" -ForegroundColor Cyan
dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o "$Client\publish\win-x64-sc"

Write-Host "Building self-contained single-file MSCC-Remote -> publish\win-x64-remote" -ForegroundColor Cyan
dotnet publish src\MSCC.Remote\MSCC.Remote.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o "$Client\publish\win-x64-remote"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish of MSCC.Remote failed (exit $LASTEXITCODE)" }

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "  Framework-dependent: $Client\publish\win-x64      (needs .NET 9)"
Write-Host "  Self-contained:      $Client\publish\win-x64-sc   (larger; copy the whole folder)"
Write-Host "  MSCC-Remote:        $Client\publish\win-x64-remote   (single file; deploy copies it)"
Write-Host "Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut"
