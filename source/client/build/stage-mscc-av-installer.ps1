# Stage the MSCC-AV Actual Installer payload into source\client\installer-stage.
# Wipes and rebuilds only that folder. Never writes a live folder.
# Refuses C:\mscc-av, the retired C:\mscc-avalonia, and C:\mscc-net9.
# -DryRun prints the plan and writes nothing.
# -AllowPreRenameServers continues when a server exe still has the old folder string.
# The stage includes utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.

[CmdletBinding()]
param(
    [string]$OutDir = "",
    [switch]$SyncAip,
    [switch]$DryRun,
    [switch]$PathCheck,
    [switch]$AllowPreRenameServers
)

$ErrorActionPreference = "Stop"
$Build = Split-Path -Parent $MyInvocation.MyCommand.Path
$Avalonia = Split-Path -Parent $Build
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
$Repo = Get-RepoRoot $Avalonia
Set-Location $Avalonia

if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $Avalonia "installer-stage"
}

function Normalize-Dir([string]$path) {
    return [System.IO.Path]::GetFullPath($path).TrimEnd('\')
}

$outFull = Normalize-Dir $OutDir
$avaloniaFull = Normalize-Dir $Avalonia
$bannedRoots = @(
    (Normalize-Dir "C:\mscc-av"),
    (Normalize-Dir "C:\mscc-avalonia"),
    (Normalize-Dir "C:\mscc-net9")
)
foreach ($banned in $bannedRoots) {
    if ($outFull.Equals($banned, [StringComparison]::OrdinalIgnoreCase) -or
        $outFull.StartsWith($banned + "\", [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing: OutDir is $banned or under it ($outFull)."
    }
}
if ([System.IO.Path]::GetFileName($outFull) -ne "installer-stage") {
    throw "Refusing: OutDir leaf must be installer-stage ($outFull)."
}
if (-not $outFull.StartsWith($avaloniaFull + "\", [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing: OutDir must be inside $avaloniaFull ($outFull)."
}

function Test-ForbiddenName([string]$name) {
    if ($name -eq "bin" -or $name -eq "obj") { return $true }
    if ($name -like "*.pdb" -or $name -like "*.tlog") { return $true }
    if ($name -eq "mscc-init.exe") { return $true }
    if ($name -eq "Initialize.bat") { return $true }
    if ($name -like "MSCC-Remote.*") { return $true }
    if ($name -eq "mscc-remote.ico") { return $true }
    if ($name -like "MSCC.Wpf.*") { return $true }
    if ($name -like "MsccRemotePhones.*") { return $true }
    if ($name -eq "EXTERNAL-KEYER-LOCAL-REMOTE.md") { return $true }
    if ($name -like "*.ps1" -and $name -ne "stm32-bootloader-flash.ps1") { return $true }
    if ($name -eq "README.md") { return $true }
    if ($name -eq "Import-FromMsccNet9.ps1") { return $true }
    if ($name -eq "Add-MsccFirewall.ps1") { return $true }
    if ($name -eq "vcredist_x64.exe") { return $true }
    if ($name -eq "vc_redist.x64.exe") { return $true }
    if ($name -like "Uninstall.*") { return $true }
    return $false
}

function Test-RootOnlyForbidden([string]$rel) {
    $leaf = [System.IO.Path]::GetFileName($rel)
    if ($leaf -ne "power.ini" -and $leaf -ne "power_cal-restore-NEW-HP.ini") { return $false }
    return -not ($rel.Contains("\") -or $rel.Contains("/"))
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

$publishExe = Join-Path $Avalonia "publish\win-x64-sc\MSCC-AV.exe"
if (-not $PathCheck) {
    if (-not (Test-Path -LiteralPath $publishExe)) {
        throw "publish is stale: run build\publish-win-x64.ps1 (MSCC-AV.exe is missing)."
    }
    $srcTree = Join-Path $Avalonia "src"
    $newestUtc = [datetime]::MinValue
    $newestName = ""
    Get-ChildItem -LiteralPath $srcTree -Recurse -File -Force | ForEach-Object {
        $ext = $_.Extension.ToLowerInvariant()
        if ($ext -ne ".cs" -and $ext -ne ".axaml" -and $ext -ne ".csproj") { return }
        if ($_.FullName -match '\\(bin|obj)\\') { return }
        if ($_.LastWriteTimeUtc -gt $newestUtc) {
            $newestUtc = $_.LastWriteTimeUtc
            $newestName = $_.FullName
        }
    }
    $exeUtc = (Get-Item -LiteralPath $publishExe).LastWriteTimeUtc
    if ($exeUtc -lt $newestUtc) {
        $leaf = [System.IO.Path]::GetFileName($newestName)
        throw "publish is stale: run build\publish-win-x64.ps1 ($leaf is newer than MSCC-AV.exe)."
    }
}

$serverSource = Join-Path $Repo "source\servers-windows\output"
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
$serverExes = @("ms-sdr-MKII.exe", "mscc-recv.exe", "Mscc-trans.exe")
foreach ($name in $serverFiles) {
    $serverPath = Join-Path $serverSource $name
    if (-not (Test-Path -LiteralPath $serverPath)) {
        throw "Refusing: server source is missing $name ($serverSource)."
    }
}
foreach ($name in $serverExes) {
    Test-AvaloniaServerExe (Join-Path $serverSource $name)
}

$blackPillBins = Join-Path $Repo "source\firmware\black-pill"
$blackPillTools = Join-Path $Repo "source\firmware\programmers\windows\stm32-flash"
$utilitiesSrc = Join-Path $Repo "source\firmware\utilities"
$initSrc = Join-Path $Repo "source\servers-windows\init-files"
$kitFolders = @(
    @{ Dest = "init-files"; Roots = @($initSrc) },
    @{ Dest = "Black Pill Firmware"; Roots = @($blackPillBins, $blackPillTools) },
    @{ Dest = "utilities"; Roots = @($utilitiesSrc) }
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
foreach ($folder in $kitFolders) {
    foreach ($root in $folder.Roots) {
        if (-not (Test-Path -LiteralPath $root -PathType Container)) {
            throw "Refusing: kit source folder is missing $($folder.Dest) ($root)."
        }
    }
}
$factory = Join-Path $Repo "factory"
if (-not (Test-Path -LiteralPath $factory -PathType Container)) {
    throw "Refusing: repo factory folder is missing ($factory)."
}

$hostDir = Join-Path $Avalonia "windows-host"
$hostNames = @(
    "Start-MsccServers.bat",
    "runhidden.vbs",
    "Install-MsccServers-AtBoot.bat",
    "Start-MsccServers-README.txt"
)
foreach ($name in $hostNames) {
    if (-not (Test-Path -LiteralPath (Join-Path $hostDir $name))) {
        throw "Refusing: windows-host is missing $name ($hostDir)."
    }
}
$iconSrc = Join-Path $Avalonia "src\MSCC.Avalonia\Assets\mscc-avalonia.ico"
if (-not (Test-Path -LiteralPath $iconSrc)) {
    throw "Refusing: mscc-avalonia.ico is missing ($iconSrc)."
}

$batSrc = Join-Path $hostDir "Start-MsccServers.bat"
if (-not $PathCheck) {
    $batText = [System.IO.File]::ReadAllText($batSrc)
    if ($batText -match "MSCC-NET9") {
        throw "Audit failed: Start-MsccServers.bat contains MSCC-NET9."
    }
}

if ($PathCheck) {
    $missing = New-Object System.Collections.Generic.List[string]
    function Show-Path([string]$label, [string]$path, [bool]$mustExist) {
        $exists = $false
        if (-not [string]::IsNullOrWhiteSpace($path)) { $exists = Test-Path -LiteralPath $path }
        Write-Host ("{0}={1} exists={2}" -f $label, $path, $exists)
        if ($mustExist -and -not $exists) { $script:missing.Add($label) }
    }
    Show-Path "repo" $Repo $true
    Show-Path "client" $Avalonia $true
    Show-Path "publish-source" (Join-Path $Avalonia "publish\win-x64-sc") $true
    Show-Path "publish-exe" $publishExe $true
    Show-Path "ServerSource" $serverSource $true
    foreach ($name in $serverFiles) { Show-Path "server:$name" (Join-Path $serverSource $name) $true }
    Show-Path "factory" $factory $true
    foreach ($item in $psocItems) {
        foreach ($file in $item.Files) {
            Show-Path ("psoc:" + $item.Product + ":" + $file) (Join-Path $Repo (Join-Path $item.Rel $file)) $true
        }
    }
    foreach ($item in $keyerItems) { Show-Path ("keyer:" + $item.Dest) (Join-Path $Repo $item.Rel) $true }
    foreach ($folder in $kitFolders) {
        foreach ($root in $folder.Roots) { Show-Path ("payload:" + $folder.Dest) $root $true }
    }
    Show-Path "kit-versions.md" (Join-Path $Avalonia "kit-versions.md") $true
    $aipCheck = Join-Path $Avalonia "Avalonia.aip"
    Show-Path "Avalonia.aip" $aipCheck $true
    if (Test-Path -LiteralPath $aipCheck) {
        $aipBody = [System.IO.File]::ReadAllText($aipCheck)
        if ($aipBody -match "mscc-station") { $missing.Add("Avalonia.aip contains mscc-station") }
        function Read-CheckValue([string]$text, [string]$key) {
            $m = [regex]::Match($text, "(?m)^" + [regex]::Escape($key) + "=(.*)$")
            if (-not $m.Success) { return $null }
            return $m.Groups[1].Value.Trim()
        }
        $aipDir = Split-Path -Parent $aipCheck
        foreach ($key in @("SetupFolder", "IconFile", "Readme")) {
            $raw = Read-CheckValue $aipBody $key
            if ([string]::IsNullOrWhiteSpace($raw)) {
                Write-Host "aip:$key=(missing)"
                $missing.Add("aip:$key")
            } elseif ([System.IO.Path]::IsPathRooted($raw)) {
                Show-Path "aip:$key" (Normalize-Dir $raw) $true
            } else {
                Show-Path "aip:$key" (Normalize-Dir (Join-Path $aipDir $raw)) $true
            }
        }
        $sourceDirValue = Read-CheckValue $aipBody "SourceDir"
        $setupNameValue = Read-CheckValue $aipBody "SetupFileName"
        Show-Path "aip:SourceDir" $sourceDirValue $true
        Write-Host "aip:SetupFileName=$setupNameValue"
        Write-Host "aip:SourceDir is not written by -PathCheck"
        $kitForAip = ""
        $kitFile = Join-Path $Avalonia "kit-versions.md"
        if (Test-Path -LiteralPath $kitFile) {
            foreach ($kitLine in [System.IO.File]::ReadAllLines($kitFile)) {
                if ($kitLine.Trim().StartsWith("kit=")) { $kitForAip = $kitLine.Trim().Substring(4); break }
            }
        }
        $expectedSource = "C:\mscc-av"
        $expectedSetupCheck = "mscc-av-$kitForAip-install"
        if ($sourceDirValue -ne $expectedSource) {
            Write-Host "WARNING: Avalonia.aip still has $sourceDirValue; Stew edits it by hand"
        }
        if ($setupNameValue -ne $expectedSetupCheck) {
            Write-Host "WARNING: Avalonia.aip still has $setupNameValue; Stew edits it by hand"
        }
    }
    Show-Path "stage-out" $outFull $false
    Write-Host "shortcut=skipped"
    if ($missing.Count -gt 0) {
        Write-Host "MISSING:"
        foreach ($item in $missing) { Write-Host "  $item" }
        exit 1
    }
    Write-Host "PathCheck: PASS"
    exit 0
}

if (Test-Path -LiteralPath $outFull) {
    $prefix = $outFull + "\"
    Get-CimInstance Win32_Process | ForEach-Object {
        $exePath = $_.ExecutablePath
        if ([string]::IsNullOrWhiteSpace($exePath)) { return }
        $fullExe = [System.IO.Path]::GetFullPath($exePath)
        if ($fullExe.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing: $($_.Name) (pid $($_.ProcessId)) is running from $outFull. Close it. This script does not kill it."
        }
    }
}

$script:plan = @{}
$script:skipped = New-Object System.Collections.Generic.List[string]
$script:bytes = [int64]0

function Add-Planned([string]$src, [string]$rel) {
    $rel = ($rel -replace "/", "\").TrimStart("\")
    $parts = $rel -split "\\"
    if ($rel -ne "factory\README.md") {
        foreach ($part in $parts) {
            if (Test-ForbiddenName $part) {
                $script:skipped.Add($rel)
                return
            }
        }
    }
    if (Test-RootOnlyForbidden $rel) {
        $script:skipped.Add($rel)
        return
    }
    $len = [int64](Get-Item -LiteralPath $src).Length
    if ($script:plan.ContainsKey($rel)) {
        $script:bytes -= [int64]$script:plan[$rel].Length
    }
    $script:plan[$rel] = [pscustomobject]@{ Src = $src; Length = $len }
    $script:bytes += $len
}

function Add-Tree([string]$srcRoot, [string]$destRel) {
    $rootFull = Normalize-Dir $srcRoot
    Get-ChildItem -LiteralPath $rootFull -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($rootFull.Length).TrimStart("\")
        if ([string]::IsNullOrWhiteSpace($destRel)) {
            Add-Planned $_.FullName $rel
        } else {
            Add-Planned $_.FullName (Join-Path $destRel $rel)
        }
    }
}

$publishRoot = Join-Path $Avalonia "publish\win-x64-sc"
Add-Tree $publishRoot ""
foreach ($name in $serverFiles) {
    Add-Planned (Join-Path $serverSource $name) $name
}
foreach ($name in $hostNames) {
    Add-Planned (Join-Path $hostDir $name) $name
}
Add-Planned $iconSrc "mscc-avalonia.ico"
foreach ($folder in $kitFolders) {
    foreach ($root in $folder.Roots) { Add-Tree $root $folder.Dest }
}
Add-Tree $factory "factory"
foreach ($item in $psocItems) {
    foreach ($file in $item.Files) {
        $src = Join-Path $Repo (Join-Path $item.Rel $file)
        Add-Planned $src (Join-Path (Join-Path "PSoC Firmware" $item.Product) $file)
    }
}
foreach ($item in $keyerItems) {
    Add-Planned (Join-Path $Repo $item.Rel) $item.Dest
}

foreach ($rel in @($script:plan.Keys)) {
    if ($rel -like "*.ps1" -and $rel -ne "Black Pill Firmware\stm32-bootloader-flash.ps1") {
        throw "Audit failed: plan contains a PowerShell script ($rel)."
    }
    $leaf = [System.IO.Path]::GetFileName($rel)
    if ($rel -ne "factory\README.md" -and (Test-ForbiddenName $leaf)) {
        throw "Audit failed: plan contains forbidden name $rel."
    }
    if (Test-RootOnlyForbidden $rel) {
        throw "Audit failed: plan contains forbidden root name $rel."
    }
    if ($rel -like "*.pdb") {
        throw "Audit failed: plan contains a pdb ($rel)."
    }
}
foreach ($name in $serverExes) {
    if (-not $script:plan.ContainsKey($name)) {
        throw "Audit failed: plan is missing $name."
    }
    Test-AvaloniaServerExe $script:plan[$name].Src
}
foreach ($name in @("msvcr100.dll", "vcruntime140.dll")) {
    if (-not $script:plan.ContainsKey($name)) {
        throw "Audit failed: plan is missing $name."
    }
}

$warnExt = @(".txt", ".md", ".rtf", ".bat", ".vbs", ".ini")
foreach ($rel in ($script:plan.Keys | Sort-Object)) {
    $ext = [System.IO.Path]::GetExtension($rel).ToLowerInvariant()
    if ($warnExt -notcontains $ext) { continue }
    $body = [System.IO.File]::ReadAllText($script:plan[$rel].Src)
    if ($body -match "WPF|MSCC-NET9|mscc-net9|MSCC\.Wpf|MSCC-Remote") {
        Write-Host "Warning: $rel matches WPF|MSCC-NET9|mscc-net9|MSCC.Wpf|MSCC-Remote."
    }
}

if ($DryRun) {
    Write-Host "Would wipe and rebuild: $outFull"
} else {
    if ([System.IO.Path]::GetFileName($outFull) -ne "installer-stage") {
        throw "Refusing: wipe leaf is not installer-stage."
    }
    if (Test-Path -LiteralPath $outFull) {
        Remove-Item -LiteralPath $outFull -Recurse -Force
    }
    New-Item -ItemType Directory -Path $outFull | Out-Null
    foreach ($rel in $script:plan.Keys) {
        $dest = Join-Path $outFull $rel
        $destDir = Split-Path -Parent $dest
        if (-not (Test-Path -LiteralPath $destDir)) {
            New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        }
        Copy-Item -LiteralPath $script:plan[$rel].Src -Destination $dest -Force
    }
    Get-ChildItem -LiteralPath $outFull -Recurse -Force | ForEach-Object {
        $rel = $_.FullName.Substring($outFull.Length).TrimStart("\")
        if ($rel -ne "factory\README.md" -and (Test-ForbiddenName $_.Name)) {
            throw "Audit failed: forbidden name $($_.FullName)."
        }
        if (-not $_.PSIsContainer -and (Test-RootOnlyForbidden $rel)) {
            throw "Audit failed: forbidden root name $($_.FullName)."
        }
    }
    $stagedBat = Join-Path $outFull "Start-MsccServers.bat"
    $stagedBatText = [System.IO.File]::ReadAllText($stagedBat)
    if ($stagedBatText -match "MSCC-NET9") {
        throw "Audit failed: staged Start-MsccServers.bat contains MSCC-NET9."
    }
    foreach ($name in $serverExes) {
        Test-AvaloniaServerExe (Join-Path $outFull $name)
    }
}

$csprojPath = Join-Path $Avalonia "src\MSCC.Avalonia\MSCC.Avalonia.csproj"
$csprojText = [System.IO.File]::ReadAllText($csprojPath)
if ($csprojText -notmatch "<Version>([^<]+)</Version>") {
    throw "Refusing: MSCC.Avalonia.csproj has no Version."
}
$version = $Matches[1].Trim()
if ($version -ne "1.8.0") {
    throw "Refusing: MSCC.Avalonia.csproj Version is not 1.8.0."
}
$kitPath = Join-Path $Avalonia "kit-versions.md"
$kit = $null
foreach ($line in [System.IO.File]::ReadAllLines($kitPath)) {
    if ($line.Trim().StartsWith("kit=")) { $kit = $line.Trim().Substring(4); break }
}
if ($kit -notmatch '^R\d{2}-\d{2}-\d$') { throw "Refusing: kit-versions kit format is not Rdd-dd-d ($kit)." }
$expectedSetup = "mscc-av-$kit-install"
$aipPath = Join-Path $Avalonia "Avalonia.aip"

function Read-AipValue([string]$text, [string]$key) {
    $m = [regex]::Match($text, "(?m)^" + [regex]::Escape($key) + "=(.*)$")
    if (-not $m.Success) { return $null }
    return $m.Groups[1].Value.Trim()
}

$aipText = $null
if (Test-Path -LiteralPath $aipPath) {
    $aipText = [System.IO.File]::ReadAllText($aipPath)
}
if ($SyncAip) {
    if ($null -eq $aipText) {
        throw "Refusing: -SyncAip and Avalonia.aip is missing ($aipPath)."
    }
    $updated = [regex]::Replace($aipText, "(?m)^SetupFileName=.*$", "SetupFileName=$expectedSetup")
    if ($DryRun) {
        Write-Host "Would set Avalonia.aip SetupFileName=$expectedSetup"
        Write-Host "Avalonia.aip AppVersion left unchanged"
    } else {
        $utf8bom = New-Object System.Text.UTF8Encoding $true
        if (-not $updated.EndsWith("`r`n")) { $updated += "`r`n" }
        [System.IO.File]::WriteAllText($aipPath, $updated, $utf8bom)
        $aipText = $updated
        Write-Host "Updated Avalonia.aip SetupFileName=$expectedSetup (AppVersion unchanged)"
    }
}

Write-Host ""
Write-Host $(if ($DryRun) { "Dry run summary" } else { "Stage summary" })
$initCount = @($script:plan.Keys | Where-Object { $_.StartsWith("init-files\") }).Count
Write-Host "Files: $($script:plan.Count)"
Write-Host "init-files: $initCount"
$mb = "{0:N1}" -f ($script:bytes / 1MB)
Write-Host "Size: $mb MB"
Write-Host "Skipped forbidden: $($script:skipped.Count)"
foreach ($item in ($script:skipped | Sort-Object)) { Write-Host "  $item" }
Write-Host "csproj Version: $version"
if ($null -eq $aipText) {
    Write-Host "Avalonia.aip: missing"
} else {
    $appVersion = Read-AipValue $aipText "AppVersion"
    $setupName = Read-AipValue $aipText "SetupFileName"
    $sourceDir = Read-AipValue $aipText "SourceDir"
    $setupMatch = $setupName -eq $expectedSetup
    Write-Host "Avalonia.aip AppVersion left unchanged: $appVersion"
    Write-Host "Avalonia.aip SetupFileName match: $setupMatch ($setupName)"
    if ($sourceDir -ne "C:\mscc-av") {
        Write-Host "WARNING: Avalonia.aip still has $sourceDir; Stew edits it by hand"
    } else {
        Write-Host "Avalonia.aip SourceDir: $sourceDir"
    }
    if ($setupName -ne $expectedSetup) {
        Write-Host "WARNING: Avalonia.aip still has $setupName; Stew edits it by hand"
    }
}
Write-Host "Audit: PASS"
Write-Host "Stage: $outFull"
