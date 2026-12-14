# Reorg 05b report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed.

## Pre-check

Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`.

```
2465694 Reorg 05: report
d11d24b Reorg 05: Windows servers and firmware to source/
f90fd3d Reorg 04: report
```

`main` was at `2465694e9945bd112366ee59c61b5142c941182a`, tracking `origin/main` (gone). The tree was clean except the expected dirty files: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`, untracked `.mscc-coord/reorg-05b-mscc-ui-cleanup.md`, and untracked `mscc-ui/installer/windows/payload/Black Pill Firmware/`.

Every required path was present. `source/servers-windows/init-files/src-a` was an empty directory. Tracked files under `mscc-ui/` : 348.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written. Directory mtimes were the same before and after PathCheck:

- `C:\mscc-avalonia` 2026-11-29 1:12:34 PM ET (`2026-11-29T13:12:34.7126470-05:00`), 329 files
- `C:\mscc-net9` 2026-11-28 11:54:56 AM ET (`2026-11-28T11:54:56.4860841-05:00`), 167 files
- `%LocalAppData%` directory timestamp `2026-11-28T16:42:45.6574272-05:00`
- `testing\windows` `2026-12-02T11:02:36.9219613-05:00`, 0 files

## What moved

Untracked and ignored files under `mscc-ui/` were moved on disk first (373 files). `git mv` does not carry those. Lengths were checked at the destination before the source path was gone. Nothing in that set was deleted.

| Kind | Count |
|---|---|
| Black Pill tool copies (already untracked) | 8 |
| `Release/avalonia/**/*.deb` | 44 |
| `Release` `*.pdb` | 13 |
| `Release/windows-wpf/*-install.exe` | 7 |
| Other ignored build leftovers (`.vs`, `obj`, `bin`, `.iobj`, `.ipdb`) | 301 |

Then `git mv mscc-ui archive/wpf`. The one-step rename ran after those extras were set aside inside `archive/` so the destination directory could be created by git, and the extras were moved back onto the same relative paths. Renames of tracked source are 100%. There is no `mscc-ui\` folder at the repo root.

`archive/wpf/` now holds:

- `installer/windows/` (`MSCC.aip`, `stage.ps1`, `README.md`, `settings-note.rtf`, and `payload/` on disk)
- `Release/` (`windows-avalonia/`, `windows-wpf/`, `avalonia/`) on disk
- `windows-work-tree/mscc-mscc/` (WPF source, still tracked)
- loose notes: `README.md`, `STEW-NR-AN-PUNCHLIST.md`, `FM-FROM-GSDR.md`, `SWR-METER-MSCC-SUMMARY.txt`, `INSTALL-FOR-PI.docx`, `MSCC Modifications .docx`, `main tab.png`

`utility-scripts/` moved with `git mv` to `tools/scripts/`. The folder README heading now says `tools/scripts`.

Empty `source/servers-windows/init-files/src-a` was removed. The 23 init-files were not touched.

## Untracked and left on disk

`git rm --cached` only. Every untracked file is still on disk.

| Set | Files removed from the index |
|---|---|
| `archive/wpf/Release/` | 59 |
| `archive/wpf/installer/windows/payload/` | 91 |
| Archived WPF `*.tlog`, `*.recipe`, `*.lastbuildstate`, `Release/bin/*`, `*FileListAbsolute.txt` | 11 |
| `source/servers-windows` `Release/bin` programs and `*FileListAbsolute.txt` | 11 |
| `vc_redist.x64.exe`, `vc_redist.x86.exe`, `vcredist_x64.exe`, `vcredist_x86.exe` | 4 |
| `tools/scripts/Windows/dist/pill-diag.exe` | 1 (25,951,253 bytes) |

The two trans `FileListAbsolute` files under `SDRcore-trans/MFC/` and `SDRcore-trans/sdrcore-trans/MFC/` were included because the ignore rule covers every `*FileListAbsolute.txt` under `source/servers-windows/`. They are MSVC bookkeeping, not shipping programs.

Still tracked: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`, and the programmer tools `keyer-flash.exe`, `keyer-flash-gui.exe`, `dfu-util.exe`, and `stm32-app-flash.exe`. A second `dfu-util.exe` under `source/firmware/programmers/windows/stm32-app-flash-src/tools/` was already tracked and was left tracked. WPF source (`.cs`, `.xaml`, `.sln`) and the installer text files stayed tracked.

`!/archive/**` re-includes the archive tree, so ignore rules for `.vs`, `obj`, `bin`, `.pdb`, `.iobj`, and `.ipdb` were repeated under `archive/wpf/` after that line. The FileList pattern is `*FileListAbsolute.txt` because the on-disk names are `*.vcxproj.FileListAbsolute.txt`. Old `mscc-ui/Release` and `mscc-ui/Avalonia-Migration` ignore lines were dropped. `git ls-files -ci --exclude-standard` is empty.

Git paired a few identical payload blobs with the WPF copies that stay tracked (`deploy/Start-MsccServers.bat`, `deploy/runhidden.vbs`, `mscc-remote.ico`, and `libs/pthreadVC2.dll`). Those source copies are still tracked and still on disk. The payload and `Release/` copies are untracked and still on disk.

## Kit file names

Before, from `.mscc-coord/reorg-05-report.md`. After PathCheck, the planned names are the same.

Eight server names from `source/servers-windows/output/`: `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `libusb-1.0.dll`, `portaudio_x86.dll`, `pthreadVC2.dll`, `msvcr100.dll`, `vcruntime140.dll`.

Black Pill (`.ps1` and `README.md` skipped): `BlackPill-25MHz-3.29-app.bin`, `BlackPill-25MHz-3.29-boot-app.bin`, `bootload-PA8.bin`, `dfu-util.exe`, `libusb-1.0.dll`, `stm32-app-flash.deps.json`, `stm32-app-flash.dll`, `stm32-app-flash.exe`, `stm32-app-flash.runtimeconfig.json`, `stm32-bootloader-flash.cmd`.

Utilities shipped: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`. Not shipped: the four Visual C++ redistributables.

init-files, 23 names: `amplifier.ini`, `amplifier_cal.ini`, `comm-port.ini`, `cw.ini`, `digital-microphone.ini`, `digital-speaker.ini`, `freq_cal.ini`, `i2c.ini`, `iq.ini`, `Last_used.ini`, `log_file_dir.ini`, `mfc_controller.ini`, `mscc-rpi.ini`, `mscc.ini`, `Multus_mscc.ini`, `operator-microphone.ini`, `operator-speaker.ini`, `power.ini`, `power_cal.ini`, `recv-iq.ini`, `sdrcore_recv.ini`, `startup.ini`, `user_controls.ini`.

PSoC, 16 files: Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246, each hex and cyacd.

Keyer: `Keyer-MCU-app-20261126.hex`, `Keyer-MCU-full-20261126.hex`, `keyer-flash.exe`, `keyer-flash-gui.exe`.

## PathCheck

`pwsh` is not installed. PathCheck ran under Windows PowerShell 5.1. No compile.

- `deploy-to-working-folder.ps1 -PathCheck -NoShortcut -Target` the multus-mscc `testing\windows` folder. `PathCheck: PASS`. Target line says it was not written. `testing\windows` stayed at 0 files and the same mtime. `C:\mscc-avalonia` was not written.
- `stage-avalonia-installer.ps1 -PathCheck`. `PathCheck: PASS`. It prints that `aip:SourceDir` is not written. `source\client\installer-stage` already existed. The script returns before it creates or copies anything.

No `exists=False` and no `MISSING` line in either log. `bash -n source/servers-rpi/build/cross-arm64.sh` passed. That script was not executed. The third `mscc-ui/Release/avalonia/...deb` fallback is gone. The two `source/servers-rpi/` paths remain.

`KEYER-MEMORY-GUI-GUIDE.md` no longer names `keyer-buffer`. The Linux host line points at `source/servers-linux/ms-sdr/RESUME.md` because that file is in the tree. The same path replaced the later `ms-sdr-linux/RESUME.md` mention. The guide was not rewritten.

Versions, read from the files, not from a build: Windows ms-sdr `VERSION_MINOR` 219, Ubuntu 216, Pi 227, app `gui=1.8.0`, kit `R12-02-0`. `increment-version.ps1` was not edited. No `.c`, `.h`, or `.cs` content change. The archived copies moved with the tree at 100%.

Live build, deploy, stage, and packager scripts under `source/` do not use `mscc-ui/` as a current path. Living docs that were updated do not name a repo-root `utility-scripts/` path.

## Not touched

No server exe, no `mscc-init.exe`, no Connect, no `Initialize.bat`, no `stage.ps1` (including the archived copy). No deploy without `-PathCheck`. `output\` was not committed. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not written. `mscc-station` was not edited.

## Leftover old-path mentions

Left on purpose. They are historical notes, not current build paths.

- `AGENTS.md` cmd-121b paragraph still names `mscc-ui/Release/windows-wpf`.
- `handoff.md` (2026-10-07) still names `mscc-ui/`.
- `source/servers-rpi/CLAUDE.md` and `source/servers-rpi/CLAUDE-history.md` still name `mscc-ui/` and `utility-scripts/` in old session notes.
- `archive/linux-build-stale/` scripts still name `mscc-ui/`.
- Notes that moved with `archive/wpf/` still describe the old layout.
- `releases/windows-legacy-wpf/INSTALL.md` still links the old installer README path.
- `source/client/INSTALL-MSCC-UI.md` still has the old `rpi\pi-install` build commands and the package name `mscc-ui`.
- `source/firmware/keyer/RESUME.md` mentions the utility-scripts README in a sentence about `~/utilities`.
- `CLAUDE.md` GitHub blob URLs that still say `installers/rpi` and `installers/windows`.

## Tracked size

Before this commit the tree had 5598 tracked files. After the untrack it has 5421 tracked files, 355,259,001 bytes (338.8 MiB). The drop is 177 files: the 176 index removals above plus `pill-diag.exe`. No tracked file is over 100 MiB. Largest tracked file is 16,294,224 bytes, `archive/Avalonia-Migration/publish/linux-arm64-sc/System.Private.CoreLib.dll`. `git ls-files` does not list `source/servers-windows/output/`, `archive/wpf/Release/`, `archive/wpf/installer/windows/payload/`, the four redistributables, or `pill-diag.exe`.

## Commits

- Layout: `ddad71720a6c975de0b011df6ae779363c651599` — `Reorg 05b: archive leftover mscc-ui`
- Report: this commit — `Reorg 05b: report`

## Skipped

No STOP. No compile. No version bump. Binaries were not deleted. The updated proposal was committed as it already stood; it was not rewritten. The Black Pill tool copies were not added.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [x] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [x] `git mv` of leftover `mscc-ui/` to `archive/wpf/`; untracked and ignored leftovers moved on disk, not deleted
- [x] Root `mscc-ui/` folder is gone
- [x] `git mv utility-scripts tools/scripts`
- [x] Canonical `source/firmware/programmers/` tools still tracked; `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll` still tracked
- [x] Four VC++ redistributables, archived Release/payload binaries, `pill-diag.exe`, and leftover `servers-windows/*/Release/bin/` programs untracked, ignored, and still on disk
- [x] Empty `source/servers-windows/init-files/src-a` removed
- [x] `KEYER-MEMORY-GUI-GUIDE.md` no longer names `keyer-buffer`
- [x] `cross-arm64.sh` no longer names `mscc-ui/`
- [x] Living docs updated; historical cmd notes left alone
- [x] `deploy-to-working-folder.ps1 -PathCheck -NoShortcut` passed, was not aimed at `C:\mscc-avalonia`, and wrote nothing; kit file names match
- [x] Live-script grep for `mscc-ui/` is clean; `git ls-files -ci --exclude-standard` is empty
- [x] No kit binaries, no `output/`, no archived Release/payload binaries, no `.pdb` committed; no tracked file over 100 MiB; tracked size recorded
- [x] Commit 1: `Reorg 05b: archive leftover mscc-ui`
- [x] Commit 2: `Reorg 05b: report`
