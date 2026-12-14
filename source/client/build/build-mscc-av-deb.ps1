# Build mscc-av_*.deb: Raspberry Pi OS 64-bit (arm64, default) or Ubuntu / Debian PC (amd64).
# Self-contained MSCC-AV + desktop menu entry (X-MSCC, same menu as Start/Stop/Init).
# Requires: .NET SDK 9 or later, Python 3. No WSL/dpkg-deb required.
# Runs under Windows PowerShell / pwsh on Windows, and under pwsh on Linux.
#
# Usage (from any cwd):
#   powershell -NoProfile -ExecutionPolicy Bypass -File source\client\build\build-mscc-av-deb.ps1
#   pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64
# The .deb is copied to testing/arm64 or testing/amd64. It is not written next to the source.

param(
  [ValidateSet("arm64", "amd64")]
  [string]$Arch = "arm64"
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
$Repo = Get-RepoRoot $Client
$Root = $Client
Set-Location $Root

# Debian architecture -> .NET runtime identifier, and the OS named in the package text
$Rid = @{ "arm64" = "linux-arm64"; "amd64" = "linux-x64" }[$Arch]
$OsName = @{ "arm64" = "Raspberry Pi OS 64-bit"; "amd64" = "Ubuntu / Debian (amd64)" }[$Arch]

$PkgTemplate = Join-Path $Root "packaging/mscc-av"
$ControlFile = Join-Path $PkgTemplate "DEBIAN/control"
if (-not (Test-Path $ControlFile)) { throw "Missing $ControlFile" }

$Version = (Select-String -Path $ControlFile -Pattern '^Version:\s*(.+)$').Matches[0].Groups[1].Value.Trim()
if ([string]::IsNullOrWhiteSpace($Version)) { throw "No Version in control" }

$testLeaf = @{ "arm64" = "arm64"; "amd64" = "amd64" }[$Arch]
$testDir = Join-Path $Repo (Join-Path "testing" $testLeaf)
if (-not (Test-Path -LiteralPath $testDir)) {
  New-Item -ItemType Directory -Force -Path $testDir | Out-Null
}
$OutDeb = Join-Path $testDir "mscc-av_${Version}_${Arch}.deb"
$PublishDir = Join-Path $Root "publish/$Rid-sc"
$Stage = Join-Path $Root (Join-Path "_build" ("deb-" + $Arch))
$Pkg = Join-Path $Stage "pkg"

Write-Host "=== mscc-av deb builder ===" -ForegroundColor Cyan
Write-Host "  version: $Version"
Write-Host "  arch:    $Arch ($Rid)"
Write-Host "  out:     $OutDeb"
Write-Host "  stage:   $Stage"

# 1) Self-contained publish (no .NET install on the target)
Write-Host "Publishing self-contained $Rid..." -ForegroundColor Cyan
dotnet publish (Join-Path $Root "src/MSCC.Avalonia/MSCC.Avalonia.csproj") `
  -c Release -r $Rid --self-contained true `
  -p:PublishSingleFile=false `
  -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$AppBin = Join-Path $PublishDir "MSCC-AV"
if (-not (Test-Path $AppBin)) {
  # Windows publish may name without extension still as MSCC-AV for linux
  $alt = Get-ChildItem $PublishDir -Filter "MSCC-AV*" | Select-Object -First 1
  if ($null -eq $alt) { throw "Publish output missing MSCC-AV in $PublishDir" }
}

# 2) Stage package tree
if (Test-Path $Stage) { Remove-Item -Recurse -Force $Stage }
New-Item -ItemType Directory -Force -Path $Pkg | Out-Null
Copy-Item -Recurse -Force (Join-Path $PkgTemplate "*") $Pkg

# App payload
$Opt = Join-Path $Pkg "opt/mscc-av"
New-Item -ItemType Directory -Force -Path $Opt | Out-Null
Copy-Item -Recurse -Force (Join-Path $PublishDir "*") $Opt

# Icons (hicolor + pixmaps fallback)
$IconSrc256 = Join-Path $PkgTemplate "icons/mscc-av-256.png"
$IconSrc48 = Join-Path $PkgTemplate "icons/mscc-av-48.png"
$Icon256Dir = Join-Path $Pkg "usr/share/icons/hicolor/256x256/apps"
$Icon48Dir = Join-Path $Pkg "usr/share/icons/hicolor/48x48/apps"
$Pixmaps = Join-Path $Pkg "usr/share/pixmaps"
New-Item -ItemType Directory -Force -Path $Icon256Dir, $Icon48Dir, $Pixmaps | Out-Null
if (Test-Path $IconSrc256) {
  Copy-Item $IconSrc256 (Join-Path $Icon256Dir "mscc-av.png") -Force
  Copy-Item $IconSrc256 (Join-Path $Pixmaps "mscc-av.png") -Force
}
if (Test-Path $IconSrc48) {
  Copy-Item $IconSrc48 (Join-Path $Icon48Dir "mscc-av.png") -Force
}

# Docs
$Doc = Join-Path $Pkg "usr/share/doc/mscc-av"
New-Item -ItemType Directory -Force -Path $Doc | Out-Null
@"
mscc-av $Version
================
MSCC-AV connect-only client for Multus / Proficio on $OsName.

Install:
  sudo apt install -y ./mscc-av_${Version}_${Arch}.deb

Run:
  MSCC Start   (servers)
  MSCC-AV      (this client)  — or: mscc-av

Settings (sticky):
  ~/.config/MSCC-AV/mscc-av.ini
  ~/.config/MSCC/mscc-favorites.ini

Does not start or stop ms-sdr; use MSCC Start / MSCC Stop.
"@ | Set-Content -Encoding utf8 (Join-Path $Doc "README.txt")

# Permissions notes for deb: executables
# tar will store mode; we set Unix modes when creating tar entries via --mode if supported
# bsdtar on Windows may not set +x; use a postinst chmod (already there)

# 3) Installed-Size (kB)
$sizeKb = [int]((Get-ChildItem -Recurse $Pkg -File | Measure-Object -Property Length -Sum).Sum / 1KB)
$ctrl = Get-Content (Join-Path $Pkg "DEBIAN/control") -Raw
if ($ctrl -match 'Installed-Size:') {
  $ctrl = $ctrl -replace 'Installed-Size:\s*\d+', "Installed-Size: $sizeKb"
} else {
  $ctrl = $ctrl.TrimEnd() + "`nInstalled-Size: $sizeKb`n"
}
# Architecture and OS name for this build (the template in git says arm64 / Raspberry Pi OS)
$ctrl = $ctrl -replace '(?m)^Architecture:\s*\S+', "Architecture: $Arch"
$ctrl = $ctrl -replace 'Raspberry Pi OS 64-bit \(linux-arm64\)', "$OsName ($Rid)"
# Unix line endings for control
$ctrl = $ctrl -replace "`r`n", "`n"
if (-not $ctrl.EndsWith("`n")) { $ctrl += "`n" }
[System.IO.File]::WriteAllText((Join-Path $Pkg "DEBIAN/control"), $ctrl, [System.Text.UTF8Encoding]::new($false))

# Ensure scripts use LF and no BOM
foreach ($script in @("postinst", "postrm")) {
  $p = Join-Path $Pkg "DEBIAN/$script"
  if (Test-Path $p) {
    $t = [System.IO.File]::ReadAllText($p) -replace "`r`n", "`n" -replace "`r", "`n"
    [System.IO.File]::WriteAllText($p, $t, [System.Text.UTF8Encoding]::new($false))
  }
}
foreach ($rel in @("usr/bin/mscc-av",
                   "usr/share/mscc-av/bin/mscc-av-remote-audio.sh",
                   "usr/lib/systemd/user/mscc-av-remote-audio.service",
                   "usr/share/applications/mscc-av.desktop")) {
  $p = Join-Path $Pkg $rel
  if (-not (Test-Path $p)) { throw "Missing package file $rel" }
  $lt = [System.IO.File]::ReadAllText($p) -replace "`r`n", "`n" -replace "`r", "`n"
  [System.IO.File]::WriteAllText($p, $lt, [System.Text.UTF8Encoding]::new($false))
}

# 4) Build control.tar.gz and data.tar.gz
$ControlTar = Join-Path $Stage "control.tar.gz"
$DataTar = Join-Path $Stage "data.tar.gz"
$DebianBinary = Join-Path $Stage "debian-binary"
[System.IO.File]::WriteAllText($DebianBinary, "2.0`n", [System.Text.UTF8Encoding]::new($false))

# control + data tarballs with Unix modes (required so dpkg can run postinst)
$packPy = Join-Path $Stage "pack_tar.py"
@"
import tarfile, os, sys
pkg = sys.argv[1]
control_out = sys.argv[2]
data_out = sys.argv[3]
debian = os.path.join(pkg, 'DEBIAN')

with tarfile.open(control_out, 'w:gz', format=tarfile.GNU_FORMAT) as tar:
    for name, mode in [('control', 0o644), ('postinst', 0o755), ('postrm', 0o755)]:
        path = os.path.join(debian, name)
        info = tar.gettarinfo(path, arcname=name)
        info.uid = 0; info.gid = 0; info.uname = 'root'; info.gname = 'root'
        info.mode = mode
        with open(path, 'rb') as f:
            tar.addfile(info, f)

def add_tree(tar, root, rel=''):
    base = os.path.join(root, rel) if rel else root
    for entry in sorted(os.listdir(base)):
        full = os.path.join(base, entry)
        arc = os.path.join(rel, entry).replace('\\', '/') if rel else entry
        arc = arc.replace('\\', '/')
        if os.path.isdir(full):
            info = tar.gettarinfo(full, arcname=arc)
            info.uid = 0; info.gid = 0; info.uname = 'root'; info.gname = 'root'
            info.mode = 0o755
            tar.addfile(info)
            add_tree(tar, root, arc)
        else:
            info = tar.gettarinfo(full, arcname=arc)
            info.uid = 0; info.gid = 0; info.uname = 'root'; info.gname = 'root'
            if (arc.endswith('usr/bin/mscc-av') or arc.endswith('opt/mscc-av/MSCC-AV')
                    or arc.endswith('.so') or arc.endswith('.sh') or os.path.basename(arc) == 'createdump'):
                info.mode = 0o755
            else:
                info.mode = 0o644
            with open(full, 'rb') as f:
                tar.addfile(info, f)

with tarfile.open(data_out, 'w:gz', format=tarfile.GNU_FORMAT) as tar:
    for top in ('usr', 'opt'):
        p = os.path.join(pkg, top)
        if os.path.isdir(p):
            add_tree(tar, pkg, top)
print('tarballs ok')
"@ | Set-Content -Encoding utf8 $packPy
$Python = if (Get-Command python3 -ErrorAction SilentlyContinue) { "python3" } else { "python" }
& $Python $packPy $Pkg $ControlTar $DataTar
if ($LASTEXITCODE -ne 0) { throw "pack_tar.py failed" }
if (-not (Test-Path $ControlTar)) { throw "Failed to create control.tar.gz" }
if (-not (Test-Path $DataTar)) { throw "Failed to create data.tar.gz" }

# 5) Assemble .deb (GNU ar format: debian-binary + control.tar.gz + data.tar.gz)
function New-DebFile {
  param([string]$DebPath, [string]$DebianBinaryPath, [string]$ControlTarPath, [string]$DataTarPath)
  $fs = [System.IO.File]::Create($DebPath)
  try {
    $bw = New-Object System.IO.BinaryWriter $fs
    # global magic: !&lt;arch&gt;\n
    $bw.Write([byte[]](0x21, 0x3C, 0x61, 0x72, 0x63, 0x68, 0x3E, 0x0A))

    function Emit-Member([string]$name, [byte[]]$bytes) {
      $nameField = $name.PadRight(16)
      if ($nameField.Length -gt 16) { $nameField = $nameField.Substring(0, 16) }
      $mtime = ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()).ToString().PadRight(12)
      if ($mtime.Length -gt 12) { $mtime = $mtime.Substring(0, 12) }
      $uid = "0".PadRight(6)
      $gid = "0".PadRight(6)
      $mode = "100644".PadRight(8)
      $size = $bytes.Length.ToString().PadRight(10)
      if ($size.Length -gt 10) { throw "member too large: $name" }
      $hdr = $nameField + $mtime + $uid + $gid + $mode + $size
      $bw.Write([System.Text.Encoding]::ASCII.GetBytes($hdr))
      $bw.Write([byte]0x60) # `
      $bw.Write([byte]0x0A) # \n
      $bw.Write($bytes)
      if (($bytes.Length % 2) -eq 1) { $bw.Write([byte]0x0A) }
    }

    Emit-Member "debian-binary" ([System.IO.File]::ReadAllBytes($DebianBinaryPath))
    Emit-Member "control.tar.gz" ([System.IO.File]::ReadAllBytes($ControlTarPath))
    Emit-Member "data.tar.gz" ([System.IO.File]::ReadAllBytes($DataTarPath))
    $bw.Flush()
  }
  finally {
    $fs.Dispose()
  }
}

if (Test-Path $OutDeb) { Remove-Item -Force $OutDeb }
New-DebFile -DebPath $OutDeb -DebianBinaryPath $DebianBinary -ControlTarPath $ControlTar -DataTarPath $DataTar

# Cleanup stage
Remove-Item -Recurse -Force $Stage -ErrorAction SilentlyContinue

$len = (Get-Item $OutDeb).Length
Write-Host ""
Write-Host "OK: $OutDeb" -ForegroundColor Green
Write-Host ("  size: {0:N1} MB" -f ($len / 1MB))
Write-Host ""
Write-Host "On the $OsName computer (copy the .deb first):" -ForegroundColor Cyan
Write-Host "  sudo apt install -y ./mscc-av_${Version}_${Arch}.deb"
Write-Host "  # Menu: MSCC -> MSCC-AV   or run:  mscc-av"
Write-Host "  # Start servers first: MSCC Start"
Write-Host ""
Write-Host "Note: first install may need X11/OpenGL libs (Depends). If missing icons, log out/in once."
