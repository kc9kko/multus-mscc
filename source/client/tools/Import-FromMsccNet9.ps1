# Copy calibration and host settings into the MSCC-AV folders.
# Developer-only. Not shipped. The in-app copy is
# Avalonia/src/MSCC.Avalonia/Services/WindowsSettingsMigration.cs.
# Keep $iniNames and $legacyNames in step with that class.
# Copy only. Never moves and never overwrites, except -ReplaceSeededDefaults
# when the destination file is still the seeded init-files template.
# Does not change -Source.

[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$Source = $(Join-Path $env:LOCALAPPDATA "MSCC-NET9"),
    [string]$Dest = $(Join-Path $env:LOCALAPPDATA "MSCC-AV\server"),
    [string]$LegacyAvaloniaDir = $(Join-Path $env:LOCALAPPDATA "MSCC"),
    [string]$DestAvaloniaDir = $(Join-Path $env:LOCALAPPDATA "MSCC-AV"),
    [switch]$ReplaceSeededDefaults
)

$ErrorActionPreference = "Stop"

$blocked = @("ms-sdr-MKII", "mscc-recv", "Mscc-trans", "MSCC.Avalonia", "MSCC-AV", "MSCC.Wpf")
$running = @(Get-Process -Name $blocked -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
    $names = ($running | ForEach-Object { "$($_.ProcessName) (pid $($_.Id))" }) -join ", "
    throw "Refusing: $names is running. Close it before importing."
}

$iniNames = @(
    "amp-cal-status.ini",
    "amplifier.ini",
    "amplifier_cal.ini",
    "comm-port.ini",
    "cw.ini",
    "digital-microphone.ini",
    "digital-speaker.ini",
    "freq_cal.ini",
    "i2c.ini",
    "iq.ini",
    "Last_used.ini",
    "log_file_dir.ini",
    "mfc_controller.ini",
    "mscc-rpi.ini",
    "mscc.ini",
    "Multus_mscc.ini",
    "operator-microphone.ini",
    "operator-speaker.ini",
    "power.ini",
    "power_cal.ini",
    "recv-iq.ini",
    "sdrcore_recv.ini",
    "startup.ini",
    "user_controls.ini",
    "remote-phones.ini",
    "remote-mic.ini"
)

$legacyNames = @(
    "mscc-favorites.ini",
    "mscc-lastused.ini",
    "mscc-lastused-vfob.ini"
)

# Templates for -ReplaceSeededDefaults. Canonical init-files first, else a staged tree.
$payloadInit = Join-Path $PSScriptRoot "..\..\..\source\servers-windows\init-files"
$stageInit = Join-Path $PSScriptRoot "..\installer-stage\init-files"
if (Test-Path -LiteralPath $payloadInit -PathType Container) {
    $initFiles = [System.IO.Path]::GetFullPath($payloadInit)
} elseif (Test-Path -LiteralPath $stageInit -PathType Container) {
    $initFiles = [System.IO.Path]::GetFullPath($stageInit)
} else {
    $initFiles = [System.IO.Path]::GetFullPath($payloadInit)
}
$script:copied = New-Object System.Collections.Generic.List[string]
$script:skipped = New-Object System.Collections.Generic.List[string]
$script:missing = New-Object System.Collections.Generic.List[string]
$script:replaced = New-Object System.Collections.Generic.List[string]

function Test-SameBytes([string]$left, [string]$right) {
    if (-not (Test-Path -LiteralPath $left) -or -not (Test-Path -LiteralPath $right)) { return $false }
    $a = [System.IO.File]::ReadAllBytes($left)
    $b = [System.IO.File]::ReadAllBytes($right)
    if ($a.Length -ne $b.Length) { return $false }
    return [System.Linq.Enumerable]::SequenceEqual($a, $b)
}

function Copy-ListedFile {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [string]$SrcFile,
        [string]$DstFile,
        [string]$RelativeName
    )

    if (-not (Test-Path -LiteralPath $SrcFile -PathType Leaf)) {
        $script:missing.Add($RelativeName)
        return
    }

    $doReplace = $false
    if (Test-Path -LiteralPath $DstFile -PathType Leaf) {
        $template = Join-Path $initFiles $RelativeName
        if ($ReplaceSeededDefaults -and (Test-SameBytes $DstFile $template)) {
            $doReplace = $true
        } else {
            Write-Host "Skip (exists): $RelativeName"
            $script:skipped.Add($RelativeName)
            return
        }
    }

    $action = "Copy"
    if ($doReplace) { $action = "Replace" }
    Write-Host "${action}: $RelativeName"
    if ($PSCmdlet.ShouldProcess($DstFile, $action)) {
        $dir = Split-Path -Parent $DstFile
        if (-not [string]::IsNullOrEmpty($dir) -and -not (Test-Path -LiteralPath $dir)) {
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
        }
        Copy-Item -LiteralPath $SrcFile -Destination $DstFile -Force
    }
    if ($doReplace) {
        $script:replaced.Add($RelativeName)
    } else {
        $script:copied.Add($RelativeName)
    }
}

foreach ($name in $iniNames) {
    Copy-ListedFile -SrcFile (Join-Path $Source $name) -DstFile (Join-Path $Dest $name) -RelativeName $name
}

$calSrc = Join-Path $Source "cal"
if (Test-Path -LiteralPath $calSrc -PathType Container) {
    Get-ChildItem -LiteralPath $calSrc -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($calSrc.Length).TrimStart('\')
        $relativeName = "cal\$rel"
        Copy-ListedFile -SrcFile $_.FullName -DstFile (Join-Path $Dest $relativeName) -RelativeName $relativeName
    }
} else {
    $script:missing.Add("cal\")
}

foreach ($name in $legacyNames) {
    Copy-ListedFile -SrcFile (Join-Path $LegacyAvaloniaDir $name) -DstFile (Join-Path $DestAvaloniaDir $name) -RelativeName $name
}

$logsDir = Join-Path $Dest "logs"
if (-not (Test-Path -LiteralPath $logsDir)) {
    if ($PSCmdlet.ShouldProcess($logsDir, "Create logs")) {
        New-Item -ItemType Directory -Path $logsDir | Out-Null
    }
}

Write-Host ""
Write-Host "Summary"
Write-Host "Copied: $($script:copied.Count)"
foreach ($item in $script:copied) { Write-Host "  $item" }
Write-Host "Skipped (exists): $($script:skipped.Count)"
foreach ($item in $script:skipped) { Write-Host "  $item" }
Write-Host "Missing in source: $($script:missing.Count)"
foreach ($item in $script:missing) { Write-Host "  $item" }
Write-Host "Replaced: $($script:replaced.Count)"
foreach ($item in $script:replaced) { Write-Host "  $item" }
