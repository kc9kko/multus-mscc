# Not in git — copy list for NEW-HP

Measured on Shack on 2026-12-02 in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Sizes are file bytes from that run. Rounded MiB figures are those byte counts divided by 1024 twice. Do not treat an older survey as newer than this table.

Git already has the source, the factory tables, the shipping firmware, and the meter `.bin` files in `releases/swr-meter-hf/` and `releases/swr-meter-lf/`. Those meter images are tracked, so they are not in this list. NEW-HP does not need build leftovers in order to compile. Copy a row only when the NEW-HP column says to.

This run saw **6,354** ignored or untracked files, **5,465,815,370** bytes (5.09 GiB). That total includes `archive/Avalonia-Migration/publish/` after it was removed from the index.

## Refresh

From the repo root:

```
git status --ignored --porcelain=v1 -uall
```

Paste the script below in Windows PowerShell 5.1 from the repo root. It reads the same ignored and untracked list, skips directories, and prints each group with a file count and a byte count.

```powershell
Set-Location "C:\Users\n8vet\OneDrive\Documents\github\multus-mscc"
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "git"
$psi.Arguments = "status --ignored --porcelain=v1 -uall -z"
$psi.WorkingDirectory = (Get-Location).Path
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$proc = New-Object System.Diagnostics.Process
$proc.StartInfo = $psi
[void]$proc.Start()
$ms = New-Object System.IO.MemoryStream
$proc.StandardOutput.BaseStream.CopyTo($ms)
[void]$proc.StandardError.ReadToEnd()
$proc.WaitForExit()
$raw = $ms.ToArray()
$enc = [System.Text.Encoding]::UTF8
$root = (Get-Location).Path
$counts = @{}
$sizes = @{}
function Bucket([string]$n) {
  if ($n -like 'releases/_old/*') { return 'releases/_old/' }
  if ($n -like 'releases/windows-avalonia/*') { return 'releases/windows-avalonia/' }
  if ($n -like 'releases/windows-legacy-wpf/*') { return 'releases/windows-legacy-wpf/' }
  if ($n -like 'releases/ubuntu-amd64/*') { return 'releases/ubuntu-amd64/' }
  if ($n -like 'archive/linux-old-debs/*') { return 'archive/linux-old-debs/' }
  if ($n -like 'archive/Avalonia-Migration/publish/*') { return 'archive/Avalonia-Migration/publish/' }
  if ($n -like 'archive/Avalonia-Migration/*.deb') { return 'archive/Avalonia-Migration deb files' }
  if ($n -like 'archive/wpf/Release/*') { return 'archive/wpf/Release/' }
  if ($n -like 'archive/wpf/installer/windows/payload/*') { return 'archive/wpf/installer/windows/payload/' }
  if ($n -like 'archive/wpf/windows-work-tree/*') { return 'archive/wpf/windows-work-tree/ ignored' }
  if ($n -like 'archive/swr-meter-HF_SWR_R4_1/build/*') { return 'archive/swr-meter-HF_SWR_R4_1/build/' }
  if ($n -like 'source/firmware/utilities/vc_redist*' -or $n -like 'source/firmware/utilities/vcredist*') { return 'source/firmware/utilities/ VC++ redistributables' }
  if ($n -like 'tools/scripts/Windows/dist/*') { return 'tools/scripts/Windows/dist/' }
  if ($n -like 'source/servers-windows/output/*') { return 'source/servers-windows/output/' }
  if ($n -like 'source/servers-windows/*') { return 'source/servers-windows/ other ignored' }
  if ($n -like 'source/client/publish/*') { return 'source/client/publish/' }
  if ($n -like 'source/client/installer-stage/*') { return 'source/client/installer-stage/' }
  if ($n -like 'source/client/src/*') { return 'source/client/src bin and obj' }
  if ($n -like 'source/firmware/radio-psoc/*') { return 'source/firmware/radio-psoc/ ignored' }
  if ($n -like 'source/firmware/keyer/*') { return 'source/firmware/keyer/ ignored' }
  if ($n -like 'testing/*') { return 'testing/' }
  if ($n -like 'swr-meter/*') { return 'swr-meter/ ignored' }
  if ($n -like 'source/servers-rpi/mscc-deb/*') { return 'source/servers-rpi/mscc-deb/' }
  $parts = $n.Split('/')
  if ($parts.Length -ge 2) { return ($parts[0] + '/' + $parts[1]) }
  return $n
}
$start = 0
for ($i = 0; $i -le $raw.Length; $i++) {
  if ($i -lt $raw.Length -and $raw[$i] -ne 0) { continue }
  if ($i -gt $start) {
    $rec = $enc.GetString($raw, $start, $i - $start)
    if ($rec.Length -ge 4) {
      $flag = $rec.Substring(0, 2)
      if ($flag -eq '!!' -or $flag -eq '??') {
        $rel = ($rec.Substring(3) -replace '\\', '/')
        $full = Join-Path $root ($rel -replace '/', '\')
        if (Test-Path -LiteralPath $full) {
          $item = Get-Item -LiteralPath $full -Force
          if (-not $item.PSIsContainer) {
            $b = Bucket $rel
            if (-not $counts.ContainsKey($b)) { $counts[$b] = 0; $sizes[$b] = [int64]0 }
            $counts[$b]++
            $sizes[$b] += [int64]$item.Length
          }
        }
      }
    }
  }
  $start = $i + 1
}
$counts.Keys | Sort-Object | ForEach-Object {
  '{0}  {1} files  {2} bytes' -f $_, $counts[$_], $sizes[$_]
}
```

## Needed to build

| Path | Measured | What it is | NEW-HP |
|---|---|---|---|
| `source/servers-windows/output/` | 23,047,607 bytes (22.0 MiB), 32 files | Official MFC\|Win32 server drop. Avalonia deploy reads this folder. | **needed to build** a Windows kit, unless NEW-HP rebuilds the servers with MSBuild (`MFC\|Win32`) |
| `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` | 1,982 bytes, 1 file | Shell script the Avalonia `.deb` build copies into the package. It is in git, 1,982 bytes. `source/client/.gitignore` ignores `bin/`, and a negation re-includes this `share/.../bin/` script. | **not needed** as a hand copy to NEW-HP. A fresh clone already has it. Not needed for a Windows kit. |

## Kits on disk

| Path | Measured | What it is | NEW-HP |
|---|---|---|---|
| `releases/windows-avalonia/mscc-avalonia-1.8.0-install.exe` | 99,220,238 bytes (94.6 MiB), 1 file | Current Windows Avalonia kit | **useful as reference** |
| `releases/windows-legacy-wpf/mscc-net9-R11-19-2-install.exe` | 77,005,785 bytes (73.4 MiB), 1 file | Last WPF kit kept here | **useful as reference** |
| `releases/ubuntu-amd64/mscc-avalonia_1.7.08_amd64.deb` | 44,770,360 bytes (42.7 MiB), 1 file | Current Ubuntu Avalonia kit | **useful as reference** |
| `releases/ubuntu-amd64/mscc_1.0.102_amd64.deb` | 1,238,904 bytes (1.2 MiB), 1 file | Current Ubuntu servers kit | **useful as reference** |
| `releases/_old/` | 240,932,981 bytes (229.8 MiB), 3 files | Superseded WPF installers (`R11-16-0`, `R11-16-2`, `R11-18-4`) | **not needed** |

`testing/windows`, `testing/amd64`, and `testing/arm64` had 0 files. Create them when a test kit is copied there. **not needed**.

## Archive leftovers

| Path | Measured | What it is | NEW-HP |
|---|---|---|---|
| `archive/wpf/Release/` | 1,809,353,844 bytes (1.69 GiB), 116 files | Old Linux debs, old WPF installers, old Windows server drops | **not needed** |
| `archive/wpf/installer/windows/payload/` | 32,146,748 bytes (30.7 MiB), 99 files | Archived WPF installer payload | **not needed** |
| `archive/wpf/windows-work-tree/` ignored files | 10,757,986 bytes (10.3 MiB), 319 files | `.vs`, `bin`, `obj`, and MSVC bookkeeping left in the WPF snapshot | **not needed** |
| `archive/Avalonia-Migration/publish/` | 137,297,442 bytes (130.9 MiB), 256 files | Old Avalonia publish tree. Removed from the index in this order. Still on disk. | **not needed** |
| `archive/Avalonia-Migration/*.deb` | 923,141,772 bytes (880.4 MiB), 24 files | Old Pi UI packages, `mscc-ui_0.6.*_arm64.deb` | **not needed** |
| `archive/linux-old-debs/` | 8,156,492 bytes (7.8 MiB), 14 files | Old Ubuntu debs | **not needed** |
| `archive/swr-meter-HF_SWR_R4_1/build/` | 43,286,369 bytes (41.3 MiB), 11 files | Old meter build | **not needed** |

## Source build leftovers

| Path | Measured | What it is | NEW-HP |
|---|---|---|---|
| `source/client/publish/` | 353,372,326 bytes (337.0 MiB), 268 files | Avalonia publish output | **not needed** |
| `source/client/installer-stage/` | 140,346,554 bytes (133.8 MiB), 310 files | Avalonia installer stage tree | **not needed** |
| `source/client/src/` `bin/` and `obj/` | 815,611,047 bytes (777.8 MiB), 387 files | .NET build leftovers | **not needed** |
| `source/servers-windows/` ignored files outside `output/` | 237,079,400 bytes (226.1 MiB), 198 files | In-tree `obj`, `tlog`, `pdb`, and `Release/bin` copies. `output/` is the official drop. | **not needed** |
| `source/firmware/radio-psoc/` ignored files | 361,028,850 bytes (344.3 MiB), 4,150 files | PSoC Creator scratch (Archive, Backup, codegentemp, logs, and the ignored build dirs). Shipping hex and cyacd stay in git. | **not needed** |
| `source/firmware/keyer/.ca/build/` | 12,973,723 bytes (12.4 MiB), 115 files | MPLAB leftovers. Shipping hex stays in git. Every ignored keyer file in this run was under `.ca/build/`. | **not needed** |
| `source/firmware/utilities/` `vc_redist.x64.exe`, `vc_redist.x86.exe`, `vcredist_x64.exe`, `vcredist_x86.exe` | 47,610,848 bytes (45.4 MiB), 4 files | Visual C++ redistributables. Not in the Avalonia kit. `bootloader.exe`, `Bootloader_Utils.dll`, and `CyUSB.dll` are tracked. | **useful as reference** |
| `tools/scripts/Windows/dist/pill-diag.exe` | 25,951,253 bytes (24.8 MiB), 1 file | Built helper | **not needed** |
| `source/servers-rpi/mscc-deb/*.deb` | 19,647,474 bytes (18.7 MiB), 34 files | Old Pi server debs `mscc_1.0.42` through `mscc_1.0.77` (1.0.69 and 1.0.70 are not in the folder) | **not needed** |
| `swr-meter/ron/build/HF_SWR_R4_2.ino.bin` | 1,509,584 bytes (1.4 MiB), 1 file | Meter build leftover. Current source and the `releases/` `.bin` are in git. | **not needed** |

## Under 1 MiB

Left out of the tables above. Still ignored or untracked on this run:

- `source/servers-rpi/mscc-portaudio/` two `mscc-portaudio_19.8.*_arm64.deb` files, 234,408 bytes. **not needed**.
- `source/servers-rpi/mscc-init-gui/` one file, 17,000 bytes. **not needed**.
- `source/servers-rpi/mscc-volume/` two files, 10,048 bytes. **not needed**.
- `tools/scripts/Windows/__pycache__/audio-stats.cpython-311.pyc`, 40,620 bytes. **not needed**.
