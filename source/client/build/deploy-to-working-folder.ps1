# Copy publish\win-x64-sc plus servers, factory, and firmware into a working folder.
# Default target is C:\mscc-av. The retired C:\mscc-avalonia is refused.
# -PathCheck prints resolved paths and writes nothing.
# -DryRun prints the plan and writes nothing.
# A Desktop shortcut is created only when the target is C:\mscc-av
# and -NoShortcut was not passed. Pass -NoShortcut.
# -AllowPreRenameServers continues when a server exe still has the old folder string.
# MSCC-Remote.exe and mscc-remote.ico are copied from publish\win-x64-remote (-RemoteSource).
# The kit also ships utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.

param(
    [string]$Target = "C:\mscc-av",
    [string]$Source = "",
    [string]$RemoteSource = "",
    [string]$ServerSource = "",
    [switch]$DryRun,
    [switch]$NoShortcut,
    [switch]$PathCheck,
    [switch]$AllowPreRenameServers
)

$ErrorActionPreference = "Stop"
$Build = Split-Path -Parent $MyInvocation.MyCommand.Path
$Client = Split-Path -Parent $Build

function Get-RepoRoot([string]$start) {
    $dir = [System.IO.Path]::GetFullPath($start)
    while ($true) {
        if ((Test-Path -LiteralPath (Join-Path $dir ".git")) -and (Test-Path -LiteralPath (Join-Path $dir "factory"))) {
            return $dir
        }
        $parent = Split-Path -Parent $dir
        if ([string]::IsNullOrWhiteSpace($parent) -or $parent -eq $dir) {
            throw "Repo root not found from $start"
        }
        $dir = $parent
    }
}

function Normalize-Dir([string]$path) {
    return [System.IO.Path]::GetFullPath($path).TrimEnd('\')
}

$Repo = Get-RepoRoot $Client
Set-Location $Client

$targetFull = Normalize-Dir $Target
$banned = Normalize-Dir "C:\mscc-net9"
$retired = Normalize-Dir "C:\mscc-avalonia"
$liveFolder = Normalize-Dir "C:\mscc-av"
if ($targetFull.Equals($banned, [StringComparison]::OrdinalIgnoreCase) -or
    $targetFull.StartsWith($banned + "\", [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing target ${targetFull}: it is C:\mscc-net9 or under it."
}
if ($targetFull.Equals($retired, [StringComparison]::OrdinalIgnoreCase) -or
    $targetFull.StartsWith($retired + "\", [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing target ${targetFull}: it is C:\mscc-avalonia or under it."
}

function Assert-NotNet9([string]$path) {
    $full = Normalize-Dir $path
    if ($full.Equals($banned, [StringComparison]::OrdinalIgnoreCase) -or
        $full.StartsWith($banned + "\", [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to touch C:\mscc-net9 ($full)."
    }
    if ($full.Equals($retired, [StringComparison]::OrdinalIgnoreCase) -or
        $full.StartsWith($retired + "\", [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to touch C:\mscc-avalonia ($full)."
    }
}

if ([string]::IsNullOrWhiteSpace($Source)) {
    $Source = Join-Path $Client "publish\win-x64-sc"
}
$sourceFull = Normalize-Dir $Source
if ([string]::IsNullOrWhiteSpace($RemoteSource)) {
    $RemoteSource = Join-Path $Client "publish\win-x64-remote"
}
$remoteSourceFull = Normalize-Dir $RemoteSource
$remoteFiles = @("MSCC-Remote.exe", "mscc-remote.ico")
if ([string]::IsNullOrWhiteSpace($ServerSource)) {
    $ServerSource = Join-Path $Repo "source\servers-windows\output"
}
$serverSourceFull = Normalize-Dir $ServerSource
Assert-NotNet9 $serverSourceFull

$serverExes = @("Mscc-trans.exe", "mscc-recv.exe", "ms-sdr-MKII.exe")
$serverFiles = @(
    "ms-sdr-MKII.exe",
    "mscc-recv.exe",
    "Mscc-trans.exe",
    "libusb-1.0.dll",
    "portaudio_x86.dll",
    "pthreadVC2.dll",
    "msvcr100.dll",
    "vcruntime140.dll"
)
$hostDir = Join-Path $Client "windows-host"
$hostNames = @(
    "Start-MsccServers.bat",
    "runhidden.vbs",
    "Install-MsccServers-AtBoot.bat",
    "Start-MsccServers-README.txt"
)
$factoryRoot = Join-Path $Repo "factory"
$kitPath = Join-Path $Client "kit-versions.md"
$aipPath = Join-Path $Client "Avalonia.aip"
$csprojPath = Join-Path $Client "src\MSCC.Avalonia\MSCC.Avalonia.csproj"
$blackPillBins = Join-Path $Repo "source\firmware\black-pill"
$blackPillTools = Join-Path $Repo "source\firmware\programmers\windows\stm32-flash"
$utilitiesSrc = Join-Path $Repo "source\firmware\utilities"
$initSrc = Join-Path $Repo "source\servers-windows\init-files"
$kitFolders = @(
    @{ Dest = "Black Pill Firmware"; Roots = @($blackPillBins, $blackPillTools) },
    @{ Dest = "utilities"; Roots = @($utilitiesSrc) },
    @{ Dest = "init-files"; Roots = @($initSrc) }
)

$psocItems = @(
    @{ Product = "Geminus-legacy"; Rel = "source\firmware\radio-psoc\Geminus-Legacy\release"; Files = @("Geminus-Legacy-5.154.hex", "Geminus-Legacy-5.154.cyacd") },
    @{ Product = "Geminus-MKII"; Rel = "source\firmware\radio-psoc\Geminus-MKII\release"; Files = @("Geminus-MKII-2.156.hex", "Geminus-MKII-2.156.cyacd") },
    @{ Product = "Proficio-legacy"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release"; Files = @("Proficio-Legacy-1.237.hex", "Proficio-Legacy-1.237.cyacd") },
    @{ Product = "Proficio-MKII-ATU"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release"; Files = @("Proficio-MKII-ATU-4.247.hex", "Proficio-MKII-ATU-4.247.cyacd") },
    @{ Product = "Proficio-MKII-PTT"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release"; Files = @("Proficio-MKII-PTT-3.246.hex", "Proficio-MKII-PTT-3.246.cyacd") },
    @{ Product = "Ultimus-Legacy"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release"; Files = @("Ultimus-Legacy-6.237.hex", "Ultimus-Legacy-6.237.cyacd") },
    @{ Product = "Ultimus-MKII-ATU"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release"; Files = @("Ultimus-MKII-ATU-7.247.hex", "Ultimus-MKII-ATU-7.247.cyacd") },
    @{ Product = "Ultimus-MKII-PTT"; Rel = "source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release"; Files = @("Ultimus-MKII-PTT-8.246.hex", "Ultimus-MKII-PTT-8.246.cyacd") }
)
$keyerItems = @(
    @{ Dest = "Keyer Firmware\Keyer-MCU-app-20261126.hex"; Rel = "source\firmware\keyer\Release\Keyer-MCU-app-20261126.hex" },
    @{ Dest = "Keyer Firmware\Keyer-MCU-full-20261126.hex"; Rel = "source\firmware\keyer\Release\Keyer-MCU-full-20261126.hex" },
    @{ Dest = "Keyer Firmware\keyer-flash.exe"; Rel = "source\firmware\programmers\windows\keyer-flash\keyer-flash.exe" },
    @{ Dest = "Keyer Firmware\keyer-flash-gui.exe"; Rel = "source\firmware\programmers\windows\keyer-flash\keyer-flash-gui.exe" }
)

function Read-AipValue([string]$text, [string]$key) {
    $m = [regex]::Match($text, "(?m)^" + [regex]::Escape($key) + "=(.*)$")
    if (-not $m.Success) { return $null }
    return $m.Groups[1].Value.Trim()
}

function Resolve-AipPath([string]$aipDir, [string]$value) {
    if ([string]::IsNullOrWhiteSpace($value)) { return $null }
    if ([System.IO.Path]::IsPathRooted($value)) { return Normalize-Dir $value }
    return Normalize-Dir (Join-Path $aipDir $value)
}

function Read-KitMap([string]$path) {
    $map = @{}
    foreach ($line in [System.IO.File]::ReadAllLines($path)) {
        $t = $line.Trim()
        if ($t.Length -eq 0 -or $t.StartsWith("#")) { continue }
        $i = $t.IndexOf("=")
        if ($i -lt 1) { continue }
        $map[$t.Substring(0, $i).Trim()] = $t.Substring($i + 1).Trim()
    }
    return $map
}

function Get-VersionTable([hashtable]$map) {
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("| Component | Version |")
    $lines.Add("|---|---|")
    $lines.Add("| GUI | $($map['gui']) |")
    $lines.Add("| Windows servers | $($map['windows-servers']) |")
    $lines.Add("| Pi servers | $($map['pi-servers']) |")
    $lines.Add("| Ubuntu servers | $($map['ubuntu-servers']) |")
    $lines.Add("| PSoC firmware | $($map['psoc-firmware']) |")
    $lines.Add("| Keyer firmware | $($map['keyer-firmware']) |")
    return ($lines -join "`r`n")
}

if ($PathCheck) {
    $missing = New-Object System.Collections.Generic.List[string]
    function Show-Path([string]$label, [string]$path, [bool]$mustExist) {
        $exists = $false
        if (-not [string]::IsNullOrWhiteSpace($path)) {
            $exists = Test-Path -LiteralPath $path
        }
        Write-Host ("{0}={1} exists={2}" -f $label, $path, $exists)
        if ($mustExist -and -not $exists) { $script:missing.Add($label) }
    }
    Show-Path "repo" $Repo $true
    Show-Path "client" $Client $true
    Show-Path "publish-source" $sourceFull $true
    Show-Path "publish-exe" (Join-Path $sourceFull "MSCC-AV.exe") $true
    Show-Path "remote-source" $remoteSourceFull $true
    foreach ($name in $remoteFiles) { Show-Path "remote:$name" (Join-Path $remoteSourceFull $name) $true }
    Show-Path "ServerSource" $serverSourceFull $true
    foreach ($name in $serverFiles) { Show-Path "server:$name" (Join-Path $serverSourceFull $name) $true }
    Show-Path "factory" $factoryRoot $true
    foreach ($item in $psocItems) {
        foreach ($file in $item.Files) {
            Show-Path ("psoc:" + $item.Product + ":" + $file) (Join-Path $Repo (Join-Path $item.Rel $file)) $true
        }
    }
    foreach ($item in $keyerItems) { Show-Path ("keyer:" + $item.Dest) (Join-Path $Repo $item.Rel) $true }
    foreach ($folder in $kitFolders) {
        foreach ($root in $folder.Roots) { Show-Path ("payload:" + $folder.Dest) $root $true }
    }
    foreach ($name in $hostNames) { Show-Path ("host:" + $name) (Join-Path $hostDir $name) $true }
    foreach ($name in @("vc_redist.x86.exe", "vcredist_x86.exe")) { Show-Path ("utility:" + $name) (Join-Path $utilitiesSrc $name) $true }
    Show-Path "blackpill-script" (Join-Path $blackPillTools "stm32-bootloader-flash.ps1") $true
    Show-Path "kit-versions.md" $kitPath $true
    Show-Path "csproj" $csprojPath $true
    Show-Path "Avalonia.aip" $aipPath $true
    if (Test-Path -LiteralPath $aipPath) {
        $aipText = [System.IO.File]::ReadAllText($aipPath)
        $aipDir = Split-Path -Parent $aipPath
        if ($aipText -match "mscc-station") { $missing.Add("Avalonia.aip contains mscc-station") }
        $setupFolder = Resolve-AipPath $aipDir (Read-AipValue $aipText "SetupFolder")
        $iconFile = Resolve-AipPath $aipDir (Read-AipValue $aipText "IconFile")
        $readme = Resolve-AipPath $aipDir (Read-AipValue $aipText "Readme")
        $sourceDir = Read-AipValue $aipText "SourceDir"
        $setupName = Read-AipValue $aipText "SetupFileName"
        Show-Path "aip:SetupFolder" $setupFolder $true
        Show-Path "aip:IconFile" $iconFile $true
        Show-Path "aip:Readme" $readme $true
        Show-Path "aip:SourceDir" $sourceDir $true
        Write-Host "aip:SetupFileName=$setupName"
        Write-Host "aip:SourceDir is not written by -PathCheck"
        $kitForAip = ""
        if (Test-Path -LiteralPath $kitPath) {
            $km = Read-KitMap $kitPath
            if ($km.ContainsKey("kit")) { $kitForAip = $km["kit"] }
        }
        $expectedSource = "C:\mscc-av"
        $expectedSetup = "mscc-av-$kitForAip-install"
        if ($sourceDir -ne $expectedSource) {
            Write-Host "WARNING: Avalonia.aip still has $sourceDir; Stew edits it by hand"
        }
        if ($setupName -ne $expectedSetup) {
            Write-Host "WARNING: Avalonia.aip still has $setupName; Stew edits it by hand"
        }
    }
    Write-Host "target=$targetFull (not written)"
    Write-Host "shortcut=skipped"
    if ($missing.Count -gt 0) {
        Write-Host "MISSING:"
        foreach ($item in $missing) { Write-Host "  $item" }
        exit 1
    }
    Write-Host "PathCheck: PASS"
    exit 0
}

if (-not (Test-Path -LiteralPath $targetFull)) {
    if ($DryRun) {
        Write-Host "Would create target: $targetFull"
    } else {
        New-Item -ItemType Directory -Path $targetFull -Force | Out-Null
        Write-Host "Created target: $targetFull"
    }
}

foreach ($name in $serverFiles) {
    $serverPath = Join-Path $serverSourceFull $name
    if (-not (Test-Path -LiteralPath $serverPath)) {
        throw "Refusing: server source is missing $name ($serverSourceFull)."
    }
}

function Test-AvaloniaServerExe([string]$path) {
    $bytes = [System.IO.File]::ReadAllBytes($path)
    $ascii = [System.Text.Encoding]::ASCII.GetString($bytes)
    $leaf = [System.IO.Path]::GetFileName($path)
    $hasNew = $ascii.IndexOf("MSCC-AV/server", [StringComparison]::Ordinal) -ge 0
    $hasOld = $ascii.IndexOf("MSCC-Avalonia/server", [StringComparison]::Ordinal) -ge 0
    if (-not $hasNew) {
        if ($hasOld) {
            if ($AllowPreRenameServers) {
                Write-Host "WARNING: $leaf server exe is the pre-rename build: rebuild it in Visual Studio" -ForegroundColor Yellow
            } else {
                throw "Refusing: $leaf server exe is the pre-rename build: rebuild it in Visual Studio"
            }
        } else {
            throw "Refusing: $leaf does not contain MSCC-AV/server ($path)."
        }
    }
    if ($ascii.IndexOf("MSCC-NET9", [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        throw "Refusing: $leaf contains MSCC-NET9 ($path)."
    }
}

foreach ($exe in $serverExes) {
    Test-AvaloniaServerExe (Join-Path $serverSourceFull $exe)
}

foreach ($name in $hostNames) {
    if (-not (Test-Path -LiteralPath (Join-Path $hostDir $name))) {
        throw "Refusing: windows-host is missing $name ($hostDir)."
    }
}
if (-not (Test-Path -LiteralPath $kitPath)) { throw "Refusing: kit-versions.md is missing ($kitPath)." }
if (-not (Test-Path -LiteralPath $factoryRoot)) { throw "Refusing: factory is missing ($factoryRoot)." }
foreach ($item in $psocItems) {
    foreach ($file in $item.Files) {
        $src = Join-Path $Repo (Join-Path $item.Rel $file)
        if (-not (Test-Path -LiteralPath $src)) { throw "Refusing: firmware source is missing $src" }
    }
}
foreach ($item in $keyerItems) {
    $src = Join-Path $Repo $item.Rel
    if (-not (Test-Path -LiteralPath $src)) { throw "Refusing: keyer source is missing $src" }
}
foreach ($folder in $kitFolders) {
    foreach ($root in $folder.Roots) {
        if (-not (Test-Path -LiteralPath $root -PathType Container)) {
            throw "Refusing: kit source folder is missing $($folder.Dest) ($root)."
        }
    }
}

foreach ($name in @("vc_redist.x86.exe", "vcredist_x86.exe")) {
    if (-not (Test-Path -LiteralPath (Join-Path $utilitiesSrc $name))) {
        throw "Refusing: $name is missing from $utilitiesSrc. It is not in git. Copy it from the old kit (see docs\NOT-IN-GIT-COPY-LIST.md)."
    }
}
$kitMap = Read-KitMap $kitPath
if ($kitMap["gui"] -ne "1.8.0") { throw "Refusing: kit-versions gui is not 1.8.0." }
if ($kitMap["kit"] -notmatch '^R\d{2}-\d{2}-\d$') { throw "Refusing: kit-versions kit format is not Rdd-dd-d ($($kitMap['kit']))." }
$csprojText = [System.IO.File]::ReadAllText($csprojPath)
if ($csprojText -notmatch "<Version>1\.8\.0</Version>") {
    throw "Refusing: MSCC.Avalonia.csproj Version is not 1.8.0."
}

$avaloniaExe = Join-Path $sourceFull "MSCC-AV.exe"
$avaloniaDll = Join-Path $sourceFull "MSCC-AV.dll"
if (-not (Test-Path -LiteralPath $avaloniaExe)) {
    throw "Refusing: source has no MSCC-AV.exe ($sourceFull)."
}
if (-not (Test-Path -LiteralPath $avaloniaDll)) {
    throw "publish is stale: run build\publish-win-x64.ps1"
}

$srcTree = Join-Path $Client "src"
$newestUtc = [datetime]::MinValue
$newestName = ""
Get-ChildItem -LiteralPath $srcTree -Recurse -File | ForEach-Object {
    $ext = $_.Extension.ToLowerInvariant()
    if ($ext -ne ".cs" -and $ext -ne ".axaml" -and $ext -ne ".csproj") { return }
    if ($_.FullName -match '\\(bin|obj)\\') { return }
    if ($_.FullName -match '\\src\\MSCC\.Remote\\') { return }
    if ($_.LastWriteTimeUtc -gt $newestUtc) {
        $newestUtc = $_.LastWriteTimeUtc
        $newestName = $_.FullName
    }
}
$dllUtc = (Get-Item -LiteralPath $avaloniaDll).LastWriteTimeUtc
if ($dllUtc -lt $newestUtc) {
    throw "publish is stale: run build\publish-win-x64.ps1 ($([System.IO.Path]::GetFileName($newestName)) is newer than MSCC-AV.dll)"
}

$remoteExe = Join-Path $remoteSourceFull "MSCC-Remote.exe"
if (-not (Test-Path -LiteralPath $remoteExe)) {
    throw "publish is stale: run build\publish-win-x64.ps1 (MSCC-Remote.exe is missing)"
}
$remoteNewestUtc = [datetime]::MinValue
$remoteNewestName = ""
Get-ChildItem -LiteralPath (Join-Path $srcTree "MSCC.Remote") -Recurse -File | ForEach-Object {
    $ext = $_.Extension.ToLowerInvariant()
    if ($ext -ne ".cs" -and $ext -ne ".csproj" -and $ext -ne ".ico") { return }
    if ($_.FullName -match '\\(bin|obj)\\') { return }
    if ($_.LastWriteTimeUtc -gt $remoteNewestUtc) {
        $remoteNewestUtc = $_.LastWriteTimeUtc
        $remoteNewestName = $_.FullName
    }
}
if ((Get-Item -LiteralPath $remoteExe).LastWriteTimeUtc -lt $remoteNewestUtc) {
    throw "publish is stale: run build\publish-win-x64.ps1 ($([System.IO.Path]::GetFileName($remoteNewestName)) is newer than MSCC-Remote.exe)"
}

if (Test-Path -LiteralPath $targetFull) {
    $targetPrefix = $targetFull + "\"
    Get-CimInstance Win32_Process | ForEach-Object {
        $exePath = $_.ExecutablePath
        if ([string]::IsNullOrWhiteSpace($exePath)) { return }
        $fullExe = [System.IO.Path]::GetFullPath($exePath)
        if ($fullExe.StartsWith($targetPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing: $($_.Name) (pid $($_.ProcessId)) is running from $targetFull. Close it. This script does not kill it."
        }
    }
}

$protectedFiles = @(
    "power.ini",
    "power_cal-restore-NEW-HP.ini"
)
$protectedDirs = @(
    "init-files",
    "factory",
    "Black Pill Firmware",
    "Keyer Firmware",
    "PSoC Firmware",
    "utilities"
)

function Test-ProtectedName([string]$name, [bool]$isDirectory) {
    if ($isDirectory) {
        foreach ($dir in $protectedDirs) {
            if ($name.Equals($dir, [StringComparison]::OrdinalIgnoreCase)) { return $true }
        }
        return $false
    }
    foreach ($file in $protectedFiles) {
        if ($name.Equals($file, [StringComparison]::OrdinalIgnoreCase)) { return $true }
    }
    return $false
}

if (Test-Path -LiteralPath $sourceFull) {
    Get-ChildItem -LiteralPath $sourceFull -Recurse -Force | ForEach-Object {
        if (Test-ProtectedName $_.Name $_.PSIsContainer) {
            throw "Refusing: source contains protected name '$($_.Name)' ($($_.FullName))."
        }
    }
}

$sourceHasRuntimes = Test-Path -LiteralPath (Join-Path $sourceFull "runtimes")
$sourceHasPorts = Test-Path -LiteralPath (Join-Path $sourceFull "System.IO.Ports.dll")
$removeRuntimes = $false
if (-not $sourceHasRuntimes) {
    if (-not $sourceHasPorts) {
        throw "Refusing to remove runtimes\: source has no runtimes\ and no System.IO.Ports.dll in the root."
    }
    $removeRuntimes = $true
}

$explicitNames = @(
    "MSCC.Wpf.exe", "MSCC.Wpf.dll", "MSCC.Wpf.deps.json", "MSCC.Wpf.runtimeconfig.json",
    "NAudio.dll", "NAudio.Asio.dll", "NAudio.Midi.dll", "NAudio.Wasapi.dll", "NAudio.WinForms.dll",
    "MsccRemotePhones.exe", "MsccRemotePhones.dll", "MsccRemotePhones.deps.json",
    "MsccRemotePhones.runtimeconfig.json", "MsccRemotePhones.pdb",
    "Uninstall.exe", "Uninstall.ini",
    "mscc-init.exe", "Initialize.bat",
    "EXTERNAL-KEYER-LOCAL-REMOTE.md", "Import-FromMsccNet9.ps1", "Add-MsccFirewall.ps1"
)

$removePaths = New-Object System.Collections.Generic.List[string]
function Add-Removal([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return }
    $full = [System.IO.Path]::GetFullPath($path)
    foreach ($have in $removePaths) {
        if ($have.Equals($full, [StringComparison]::OrdinalIgnoreCase)) { return }
    }
    $removePaths.Add($full)
}

if (Test-Path -LiteralPath $targetFull) {
    foreach ($name in $explicitNames) { Add-Removal (Join-Path $targetFull $name) }
    Get-ChildItem -LiteralPath $targetFull -File -Force | ForEach-Object {
        if ($_.Extension -eq ".pdb" -or $_.Name -like "*-backup.exe") { Add-Removal $_.FullName }
    }
    Add-Removal (Join-Path $targetFull "utilities\vcredist_x64.exe")
    Add-Removal (Join-Path $targetFull "utilities\vc_redist.x64.exe")
    if ($removeRuntimes) { Add-Removal (Join-Path $targetFull "runtimes") }
}

foreach ($path in $removePaths) {
    Assert-NotNet9 $path
    $leaf = Split-Path -Leaf $path
    $isDir = (Test-Path -LiteralPath $path -PathType Container)
    if (Test-ProtectedName $leaf $isDir) {
        throw "Refusing: removal list includes protected name '$leaf'."
    }
}

function Get-TreeBytes([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return [int64]0 }
    $item = Get-Item -LiteralPath $path -Force
    if (-not $item.PSIsContainer) { return [int64]$item.Length }
    $sum = [int64]0
    Get-ChildItem -LiteralPath $path -Recurse -File -Force | ForEach-Object { $sum += $_.Length }
    return $sum
}

$bytesFreed = [int64]0
$removedShown = New-Object System.Collections.Generic.List[string]
foreach ($path in $removePaths) {
    Assert-NotNet9 $path
    $bytesFreed += Get-TreeBytes $path
    $rel = $path.Substring($targetFull.Length).TrimStart('\')
    if ((Get-Item -LiteralPath $path -Force).PSIsContainer) { $rel = $rel.TrimEnd('\') + "\" }
    $removedShown.Add($rel)
    if ($DryRun) { Write-Host "Would remove: $rel" }
    else {
        Remove-Item -LiteralPath $path -Recurse -Force
        Write-Host "Removed: $rel"
    }
}

if ($removeRuntimes) {
    Write-Host "runtimes removed: source has no runtimes folder and System.IO.Ports.dll is in the source root."
} elseif ($sourceHasRuntimes) {
    Write-Host "runtimes kept: source has a runtimes folder."
}

$copied = 0
function Copy-One([string]$srcPath, [string]$destRel) {
    $dest = Join-Path $targetFull $destRel
    Assert-NotNet9 $dest
    if ($DryRun) { Write-Host "Would copy: $destRel" }
    else {
        $destDir = Split-Path -Parent $dest
        if (-not (Test-Path -LiteralPath $destDir)) {
            New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        }
        Copy-Item -LiteralPath $srcPath -Destination $dest -Force
        Write-Host "Copied: $destRel"
    }
    $script:copied++
}

Get-ChildItem -LiteralPath $sourceFull -Recurse -File -Force | ForEach-Object {
    if ($_.Extension -eq ".pdb") { return }
    $rel = $_.FullName.Substring($sourceFull.Length).TrimStart('\')
    Copy-One $_.FullName $rel
}

foreach ($name in $serverFiles) { Copy-One (Join-Path $serverSourceFull $name) $name }
foreach ($name in $hostNames) { Copy-One (Join-Path $hostDir $name) $name }
foreach ($name in $remoteFiles) { Copy-One (Join-Path $remoteSourceFull $name) $name }

Get-ChildItem -LiteralPath $factoryRoot -Recurse -File -Force | ForEach-Object {
    $rel = $_.FullName.Substring((Normalize-Dir $factoryRoot).Length).TrimStart('\')
    Copy-One $_.FullName (Join-Path "factory" $rel)
}
foreach ($item in $psocItems) {
    foreach ($file in $item.Files) {
        $src = Join-Path $Repo (Join-Path $item.Rel $file)
        Copy-One $src (Join-Path (Join-Path "PSoC Firmware" $item.Product) $file)
    }
}
foreach ($item in $keyerItems) { Copy-One (Join-Path $Repo $item.Rel) $item.Dest }

function Test-ForbiddenPayloadName([string]$name) {
    if ($name -eq "vcredist_x64.exe" -or $name -eq "vc_redist.x64.exe") { return $true }
    if ($name -like "*.ps1" -and $name -ne "stm32-bootloader-flash.ps1") { return $true }
    if ($name -like "*.pdb" -or $name -eq "README.md") { return $true }
    return $false
}
foreach ($folder in $kitFolders) {
    foreach ($root in $folder.Roots) {
        $rootFull = Normalize-Dir $root
        Get-ChildItem -LiteralPath $rootFull -Recurse -File -Force | ForEach-Object {
            if (Test-ForbiddenPayloadName $_.Name) { return }
            $rel = $_.FullName.Substring($rootFull.Length).TrimStart('\')
            Copy-One $_.FullName (Join-Path $folder.Dest $rel)
        }
    }
}

$table = Get-VersionTable $kitMap
$readme = "# MSCC-AV kit $($kitMap['kit'])`r`n`r`n$table`r`n`r`n## Install`r`n`r`nInstall this kit to C:\mscc-av.`r`nDo not touch %LocalAppData%. Settings already stored there are kept.`r`nThe program in the kit is MSCC-AV.exe. Its version stays 1.8.0.`r`nWindows servers in this folder are started with MSCC-Remote.exe (Start servers and Stop servers buttons) or with Start-MsccServers.bat.`r`n"
$notes = "# MSCC-AV kit $($kitMap['kit'])`r`n`r`n$table`r`n"
foreach ($pair in @(
    @{ Name = "README.md"; Body = $readme },
    @{ Name = "RELEASE-NOTES.md"; Body = $notes }
)) {
    $dest = Join-Path $targetFull $pair.Name
    Assert-NotNet9 $dest
    if ($DryRun) { Write-Host "Would write: $($pair.Name)" }
    else {
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [System.IO.File]::WriteAllText($dest, $pair.Body, $utf8)
        Write-Host "Wrote: $($pair.Name)"
    }
    $script:copied++
}

$desktop = [Environment]::GetFolderPath("Desktop")
$shortcut = Join-Path $desktop "MSCC-AV.lnk"
$deployedExe = Join-Path $targetFull "MSCC-AV.exe"
$isLive = $targetFull.Equals($liveFolder, [StringComparison]::OrdinalIgnoreCase)
if ($NoShortcut -or -not $isLive) {
    Write-Host "Shortcut: skipped."
} elseif ($DryRun) {
    Write-Host "Would create or update shortcut: $shortcut -> $deployedExe (working directory $targetFull)"
} else {
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($shortcut)
    $link.TargetPath = $deployedExe
    $link.WorkingDirectory = $targetFull
    $link.Save()
    Write-Host "Shortcut: $shortcut -> $deployedExe"
}

Write-Host ""
Write-Host $(if ($DryRun) { "Dry run summary" } else { "Deploy summary" })
Write-Host "Files copied: $copied"
Write-Host "Files removed: $($removedShown.Count)"
Write-Host "Bytes freed: $bytesFreed"
Write-Host "Kit: $($kitMap['kit'])"
Write-Host "GUI: $($kitMap['gui'])"
Write-Host "Host scripts copied: $($hostNames -join ', ')"
Write-Host "Remote launcher copied: $($remoteFiles -join ', ')"
Write-Host "Target: $targetFull"
