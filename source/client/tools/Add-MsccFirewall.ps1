# Inbound Allow rules for MSCC-AV and the three Windows servers.
# Developer-only. Not shipped. Pass -Folder C:\mscc-av when the servers are not beside this script.
# Run as Administrator. Does not self-elevate. Refuses before any rule change when not admin.
# Default folder is the folder this script is in.

param(
    [string]$Folder = "",
    [string]$Profile = "Private,Domain",
    [switch]$Remove
)

$ErrorActionPreference = "Stop"

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Add-MsccFirewall.ps1 must be run as Administrator. No firewall rule was changed."
    exit 1
}

if ([string]::IsNullOrWhiteSpace($Folder)) {
    $Folder = Split-Path -Parent $MyInvocation.MyCommand.Path
}
$Folder = [System.IO.Path]::GetFullPath($Folder)

$profileNames = @()
foreach ($part in ($Profile -split ",")) {
    $name = $part.Trim()
    if ($name.Length -gt 0) { $profileNames += $name }
}
if ($profileNames.Count -eq 0) {
    throw "Profile is empty."
}

$programs = @(
    "MSCC-AV.exe",
    "ms-sdr-MKII.exe",
    "mscc-recv.exe",
    "Mscc-trans.exe"
)

foreach ($exeName in $programs) {
    $display = "MSCC-AV $exeName ($Folder)"
    $existing = @(Get-NetFirewallRule -DisplayName $display -ErrorAction SilentlyContinue)
    foreach ($rule in $existing) {
        Remove-NetFirewallRule -InputObject $rule
        Write-Host "Removed rule: $display"
    }

    if ($Remove) {
        if ($existing.Count -eq 0) {
            Write-Host "No rule to remove: $display"
        }
        continue
    }

    $program = Join-Path $Folder $exeName
    New-NetFirewallRule `
        -DisplayName $display `
        -Direction Inbound `
        -Action Allow `
        -Program $program `
        -Protocol Any `
        -Profile $profileNames | Out-Null
    Write-Host "Added rule: $display -> $program (profile $($profileNames -join ','))"
}
