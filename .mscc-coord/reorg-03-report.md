# reorg-03 report

Date: 2026-12-02. Host: Shack. Repo: `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. No pull, no merge, no rebase, no push. No servers, no `MSCC.Avalonia.exe`, no Actual Installer, no `Initialize.bat`, no Connect. App version stayed 1.8.0. No protocol change.

## Pre-check

- Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`
- Branch: `main` at `a79456b` (`Reorg 02: report`). Tracking said `origin/main: gone`.
- `git log -3 --oneline` before this order's commit:
  - `a79456b` Reorg 02: report
  - `cd60575` Reorg 02: releases layout and SWR meter project
  - `4d0db3a` Reorg 01: report
- HEAD: `a79456b4468c1def7680b31be507c4b865a79714`
- Status at the start of the order: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md` and untracked `.mscc-coord/reorg-03-avalonia-client.md`. Both are in the first commit. The proposal was not rewritten.
- Required sources were present: `Avalonia\`, repo-root `Avalonia.aip`, `Avalonia\src\MSCC.Avalonia\MSCC.Avalonia.csproj` with `<Version>1.8.0</Version>`, `Assets\mscc-avalonia.ico`, `installer\settings-note.rtf`, `factory\`, `radio-psoc-firmware\`, `keyer-buffer\Release\`, and `mscc-ui\Release\windows-avalonia\` with `ms-sdr-MKII.exe`, `mscc-recv.exe`, and `Mscc-trans.exe`.

The first `git mv Avalonia source/client` failed because `source\` did not exist yet. Nothing was left half-moved. `source\` was created, the folder was put back at `Avalonia\`, and `git mv Avalonia source/client` then succeeded. `Avalonia.aip` and the script renames followed.

## What moved

One client tree. No separate amd64 or arm64 source tree.

- `Avalonia\` to `source/client\` (src, packaging, windows-host, tools, installer, docs, solution). Untracked `publish\` and `installer-stage\` moved with the directory and stayed untracked.
- Repo-root `Avalonia.aip` to `source/client/Avalonia.aip`.
- Scripts now live in `source/client/build\`:
  - `publish-for-windows.ps1` to `publish-win-x64.ps1`
  - `publish-for-pi.ps1` to `publish-linux-arm64.ps1`
  - `build-mscc-avalonia-deb.ps1` and `stage-avalonia-installer.ps1` moved in place
  - `deploy-to-working-folder.ps1` was rewritten. Git recorded a delete of `Avalonia/deploy-to-working-folder.ps1` and an add at `source/client/build/deploy-to-working-folder.ps1`.
  - New `publish-linux-x64.ps1` (linux-x64, same shape as the arm64 script)
  - New `source/client/build/README.md`
  - New `source/client/kit-versions.md`

`$Repo` walks upward until a folder contains both `.git` and `factory\`. `$Client` is `source/client`. ServerSource default stays `<repo>\mscc-ui\Release\windows-avalonia`.

`.gitignore` now ignores `source/client/publish/`, `source/client/installer-stage/`, `source/client/_build/`, and `source/client/**/*.deb`. The old `Avalonia/publish/`, `Avalonia/installer-stage/`, and `Avalonia/**/*.deb` lines are gone. `mscc-ui/Avalonia-Migration/**/*.deb`, `mscc-ui/Release/avalonia/**/*.deb`, and `archive/Avalonia-Migration/**/*.deb` were left. `testing/**` stays ignored except `testing/README.md`.

Linux pack output is `testing\amd64` or `testing\arm64`. The pack stage directory is `source/client\_build\deb-<arch>`. The control-file package version stays `1.8.0-1`. That script was not run.

Deploy and stage copy factory (except the factory root `README.md`), PSoC hex and cyacd from the canonical `release` or `Release` trees into `PSoC Firmware\<product>\`, and the two keyer hex files plus `keyer-flash.exe` and `keyer-flash-gui.exe` into `Keyer Firmware\`. This order still also copies payload folders `Black Pill Firmware`, `utilities`, and `init-files`. Payload PSoC and payload Keyer are not copied. VC redistributables, `*.ps1`, and `*.pdb` are skipped.

Deploy writes `README.md` and `RELEASE-NOTES.md` in the target from `kit-versions.md`. Stage does not write those two files into `installer-stage`. SyncAip sets `SetupFileName` from the kit number and does not change `AppVersion`. `-SyncAip` was not run.

`Avalonia.aip` path fields, BOM kept:

| Field | Value |
|---|---|
| AppVersion | `1.8.0+f8c41ae3440d826d9bb43d241490f6d36c6a2f3c` (unchanged) |
| SetupFolder | `..\..\testing\windows` |
| SetupFileName | `mscc-avalonia-R12-02-0-install` |
| IconFile | `src\MSCC.Avalonia\Assets\mscc-avalonia.ico` |
| SourceDir | `C:\mscc-avalonia` |
| Readme | `installer\settings-note.rtf` |

No `mscc-station` string remains in the aip. `SourceDirFiles` and `SourceDirSize` were left alone.

Living docs updated: `source/client/README.md`, `source/client/installer/README.md`, `source/client/INSTALL-MSCC-UI.md`, `source/client/TEST-ON-PI.md`, `source/client/TESTING.md`, `source/client/build/README.md`, repo-root `README.md`, `testing/README.md`, `releases/utilities/README.md`, `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`, and the standing-rule script paths in `AGENTS.md`. `INSTALL-UBUNTU.md` has no `Avalonia/` path, so it was not edited. The firmware-only utilities kit is noted in the client README and `releases/utilities/README.md` and was not built.

## kit-versions.md

```
kit=R12-02-0
gui=1.8.0
windows-servers=no VERSIONINFO; ms-sdr-MKII.exe 2026-11-30 13:45:50; mscc-recv.exe 2026-11-30 13:41:58; Mscc-trans.exe 2026-11-30 13:41:59
ubuntu-servers=mscc 1.0.102 and mscc-avalonia 1.7.08
pi-servers=none shipped yet
psoc-firmware=Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246
keyer-firmware=Keyer-MCU-app-20261126 / Keyer-MCU-full-20261126
```

The three Windows server exes have no VERSIONINFO. Dates are the file timestamps. Ubuntu lines are the debs on disk (`releases/ubuntu-amd64/mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb`). `releases/pi-arm64/` has no deb.

PSoC pairs copied by the scripts (hex and cyacd only):

- Geminus-legacy from `radio-psoc-firmware\Geminus-Legacy\release\` (5.154)
- Geminus-MKII from `Geminus-MKII\release\` (2.156)
- Proficio-legacy and Ultimus-Legacy from `Proficio-Ultimus-Legacy\Release\` (1.237 and 6.237)
- Proficio-MKII-ATU and Ultimus-MKII-ATU from `Proficio-Ultimus-MKII-ATU\Release\` (4.247 and 7.247)
- Proficio-MKII-PTT and Ultimus-MKII-PTT from `Proficio-Ultimus-MKII-PTT\Release\` (3.246 and 8.246)

Keyer from `keyer-buffer\Release\` (`Keyer-MCU-app-20261126.hex`, `Keyer-MCU-full-20261126.hex`) plus `firmware-programmers\windows\keyer-flash\keyer-flash.exe` and `keyer-flash-gui.exe`.

## Path check

Both `-PathCheck` runs exited 0 before any create, copy, wipe, shortcut, or process scan. Neither ran an exe.

Deploy `-PathCheck` printed repo, client, publish source, each server file, factory, each PSoC file, each keyer file, the three payload folders, the four host scripts, `kit-versions.md`, the csproj, and the aip fields. Every listed path existed. Resolved `SetupFolder` is this repo's `testing\windows`. `SetupFileName` is `mscc-avalonia-R12-02-0-install`. `SourceDir` is `C:\mscc-avalonia`. It printed `target=C:\mscc-avalonia (not written)` and `shortcut=skipped`, then `PathCheck: PASS`.

Stage `-PathCheck` printed the same set plus `stage-out` (the existing untracked `source\client\installer-stage` directory; it was not wiped) and `shortcut=skipped`, then `PathCheck: PASS`.

Optional dry run: `deploy-to-working-folder.ps1 -DryRun -NoShortcut -Target .\testing\windows` exited 0. Summary: 311 files would be copied, 0 removed, kit `R12-02-0`, GUI `1.8.0`, host scripts included, shortcut skipped, target `testing\windows`. `testing\windows` count was 0 before and after. The dry-run log under `source\client\_build` was deleted and that folder was removed.

All six scripts in `source/client/build\` parsed clean. `<Version>1.8.0</Version>` is unchanged. The csproj rename is 100 percent. The project reference is still `..\MSCC.Core\MSCC.Core.csproj`. A comment above it still says the shared protocol lives under `windows-work-tree`. The csproj was not edited.

## Not written

Checked again after commit 1.

- `C:\mscc-avalonia` directory time is still `2026-11-29T13:12:34.7126470-05:00`.
- Desktop shortcut `C:\Users\n8vet\OneDrive\Desktop\MSCC Avalonia.lnk` is still `2026-11-30T11:09:55.9316733-05:00`, 709 bytes. It was not created or updated. Deploy was only `-PathCheck` or `-DryRun -NoShortcut`, and never with `-Target C:\mscc-avalonia`.
- `testing\windows` is still empty.
- `C:\mscc-net9` and `%LocalAppData%` were not read or written.
- The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. One read-only `git status` ran there. That tree already had dirty windows-avalonia server exes and an untracked `mscc-ui/Release/windows-avalonia/factory/`. No file there was edited, staged, committed, or pushed.

## Verify

- `git ls-files -ci --exclude-standard` printed nothing.
- `git ls-files -- Avalonia Avalonia.aip` printed nothing. Tracked client is `source/client/`, including `source/client/Avalonia.aip`.
- No `bin/`, `obj/`, `publish/`, `installer-stage/`, `.exe`, or `.deb` was staged. `source/client/packaging/mscc-avalonia/usr/bin/mscc-avalonia` is the launcher script.
- `git check-ignore` matches `source/client/publish`, `source/client/installer-stage`, and `testing/windows`. Root `.gitignore` also has `source/client/_build/`.
- Tracked under `testing/` is only `testing/README.md`.
- No tracked file is larger than 100 MiB.
- First commit: 144 files (131 renames, 7 modifies, 5 adds, 1 delete).

## Leftover old-path mentions

Left on purpose. No `.cs` or `.axaml` edit. No `.sh` edit. No rewrite of history or of `rpi/`.

- `source/client/src/MSCC.Avalonia/Services/WindowsSettingsMigration.cs` lines 6, 16, and 47 still say `Avalonia/tools/Import-FromMsccNet9.ps1`.
- `source/client/tools/Import-FromMsccNet9.ps1` line 3 still says `Avalonia/src/MSCC.Avalonia/Services/WindowsSettingsMigration.cs`.
- `source/client/KEYER-MEMORY-GUI-UDP-BEHAVIOR.md` and `source/client/KEYER-MEMORY-HANDOFF.md` still name `Avalonia-Migration/` paths. Same names remain in `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/docs/KEYER-MEMORY-GUI-UDP-BEHAVIOR.md`.
- `source/client/README.md` still has the heading `Avalonia-Migration — Linux MSCC UI (Stew's notes)`.
- `AGENTS.md` cmd-121b paragraph still says `Avalonia/src/MSCC.Avalonia`. The standing-rule lines now use `source\client\build\`.
- `CLAUDE.md` line 45 still says Avalonia (`Avalonia/`).
- `handoff.md` line 76, `mscc-ui/README.md`, `mscc-ui/windows-work-tree/README.md`, and `linux-build/*.sh` (`mscc-ui-arm64.sh`, `mscc-ui-x64.sh`, `run-avalonia.sh`, `drop-installers.sh`, `build-mscc-ui-deb-amd64.sh`, `build-mscc-ui-deb-arm64.sh`) still point at `mscc-ui/Avalonia-Migration` or `Avalonia-Migration/`.
- `rpi/CLAUDE-history.md` lines 1720 and 2209 still say `Avalonia/build-mscc-avalonia-deb.ps1`. `rpi/PI-LOCAL-WSJTX-2026-09-16.md` and `rpi/CLAUDE.md` still mention `Avalonia-Migration`. History.
- `mscc-ui/windows-work-tree` `main.c` files still contain the runtime string `/MSCC-Avalonia/server`. That is not a repo path. The deploy and stage scripts check for the same string and do not run the exe.
- `PHASE-A-WINDOWS-SERVER-RECONCILE.md` says `Avalonia/WPF` as a client pair. `.mscc-coord/status/ubuntu-stew.md` says `No Avalonia/WPF/Core`. Those are not paths of this move.
- `archive/Avalonia-Migration/` is the parked old tree.
- The brief `.mscc-coord/reorg-03-avalonia-client.md` still names the old paths because it is the order text.
- A search for `Avalonia/` also hits the new `src/MSCC.Avalonia/` paths, `~/.config/MSCC-Avalonia/`, and `/usr/bin/mscc-avalonia`. Those are current.

## Commits

- Layout: `fbd409577314f9096f0e1bb0ac7b87dba98b55bd` — `Reorg 03: Avalonia to source/client and build scripts`
- Report: this commit — `Reorg 03: report`

## Skipped

No STOP.

Not run: `actinst.exe`, `build-mscc-avalonia-deb.ps1`, `dotnet publish`, `-SyncAip`, a real deploy, servers, `MSCC.Avalonia.exe`, any kit exe, Connect, and `Initialize.bat`. No kit was promoted into `releases/`. Stage does not emit `README.md` or `RELEASE-NOTES.md` into `installer-stage`. Deploy would write those two on a real run. The dry run only printed that it would write them.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station` beyond one read-only status. Did not touch `C:\mscc-net9` or `%LocalAppData%`
- [x] Did not write into `C:\mscc-avalonia`
- [x] Did not run servers, `MSCC.Avalonia.exe`, Actual Installer, Connect, or `Initialize.bat`
- [x] Did not create or update a Desktop shortcut
- [x] App version is still 1.8.0; no protocol changes
- [x] `git mv` of `Avalonia/` and `Avalonia.aip` into `source/client/`
- [x] `source/client/build/` scripts for win-x64, linux-x64, linux-arm64; `$Repo` is the repo root
- [x] ServerSource default is `<repo>\mscc-ui\Release\windows-avalonia`
- [x] `kit-versions.md` exists and is the source of the version table; kit `R12-02-0`
- [x] Deploy (and stage) always copy factory, PSoC firmware, and keyer firmware from the canonical trees
- [x] Kit `README.md` + `RELEASE-NOTES.md` planned/generated from that file
- [x] `Avalonia.aip` paths are in this repo; `SourceDir` is still `C:\mscc-avalonia`
- [x] Living docs updated; historical notes left alone
- [x] Firmware-only utilities kit noted, not built
- [x] Path-check ran; no kit binaries committed
- [x] `git ls-files -ci --exclude-standard` is empty
- [x] No tracked file over 100 MiB
- [x] Commit 1: `Reorg 03: Avalonia to source/client and build scripts`
- [x] Commit 2: `Reorg 03: report`
- [x] Chat reply is only the report hash and `.mscc-coord/reorg-03-report.md`
