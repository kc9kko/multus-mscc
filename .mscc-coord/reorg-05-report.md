# reorg-05 report

Date: 2026-12-02. Host: Shack. Repo: `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. No pull, no merge, no rebase, no push. No program was run. WPF `stage.ps1` was not run. `Initialize.bat`, Connect, and the servers were not run. Windows ms-sdr `VERSION_MINOR` stayed 219. Ubuntu stayed 216. Pi stayed 227. Avalonia app stayed 1.8.0. Kit stayed R12-02-0. Owned Ubuntu control stayed 1.0.114.

## Pre-check

- Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`
- Branch: `main` at `f90fd3d` (`Reorg 04: report`). Tracking said `origin/main: gone`.
- `git log -3 --oneline` before this order's commit:
  - `f90fd3d` Reorg 04: report
  - `5b8358f` Reorg 04: Linux and Pi servers to source/
  - `f4fb959` Reorg 03: report
- HEAD at the start: `f90fd3dab0cb6d9e4abda4b04def2aaf62de8cc9`
- Status at the start: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md` and untracked `.mscc-coord/reorg-05-windows-servers-firmware.md`. Both are in the first commit. The proposal was not rewritten.
- Required sources were present. Windows `mscc-ui\windows-work-tree\ms-sdr-MKII\source\version.h` was `VERSION_MINOR 219`. The four `MFC|Win32` projects had `OutDir` `..\..\Release\windows-wpf\`. MSBuild was `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`.

Pre-check passed. No STOP.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written. Directory mtimes were the same before and after PathCheck:

- `C:\mscc-avalonia` `2026-11-29T13:12:34.7126470-05:00`
- `C:\mscc-net9` `2026-11-28T11:54:56.4860841-05:00`
- `%LocalAppData%` `2026-11-28T16:42:45.6574272-05:00`
- `testing\windows` stayed 0 files, mtime `2026-12-02T11:02:36.9219613-05:00`

## What moved

Windows servers, inner names unchanged, under `source/servers-windows/`:

| From | To |
|---|---|
| `mscc-ui/windows-work-tree/ms-sdr-MKII/` | `source/servers-windows/ms-sdr-MKII/` |
| `mscc-ui/windows-work-tree/SDRcore-recv/` | `source/servers-windows/SDRcore-recv/` |
| `mscc-ui/windows-work-tree/SDRcore-trans/` | `source/servers-windows/SDRcore-trans/` |
| `mscc-ui/windows-work-tree/mscc-init/` | `source/servers-windows/mscc-init/` |
| `mscc-remote-audio/` | `source/servers-windows/mscc-remote-audio/` |
| `windows-work-tree` `README.md`, `CLAUDE.md`, `PHASE-A-WINDOWS-SERVER-RECONCILE.md` | `source/servers-windows/` |
| payload `init-files/` | `source/servers-windows/init-files/` |

The WPF client stayed at `mscc-ui/windows-work-tree/mscc-mscc/`. `mscc-ui/installer/` and `mscc-ui/Release/` stayed on disk.

Firmware:

| From | To |
|---|---|
| `radio-psoc-firmware/` | `source/firmware/radio-psoc/` |
| `keyer-buffer/` | `source/firmware/keyer/` |
| `firmware-programmers/` | `source/firmware/programmers/` |
| three Black Pill bins in the WPF payload | `source/firmware/black-pill/` |
| payload `utilities/` | `source/firmware/utilities/` |

`source/firmware/black-pill/README.md` says the flash tools live in `source/firmware/programmers/windows/stm32-flash/`. The payload copies of the Black Pill tools were removed from the index and left on disk. They are untracked. The master tools stayed in `source/firmware/programmers/windows/stm32-flash/`.

48 tracked `.tlog` / `.recipe` / `.lastbuildstate` files under the four server projects were removed from the index and left on disk. `.gitignore` ignores `source/servers-windows/output/` and those leftovers under `source/servers-windows/` only. The same leftovers under the WPF client stay tracked. `git ls-files -ci --exclude-standard` is empty.

`factory/` stayed at the repo root. The ms-sdr post-build xcopy is still `$(ProjectDir)..\..\..\factory`. From `source/servers-windows/ms-sdr-MKII/` that is still the repo-root `factory/`.

## OutDir

On the `MFC|Win32` group only, `OutDir` is `..\output\` in:

- `source/servers-windows/ms-sdr-MKII/ms-sdr.vcxproj`
- `source/servers-windows/SDRcore-recv/SDRcore.vcxproj`
- `source/servers-windows/SDRcore-trans/SDRcore.vcxproj`
- `source/servers-windows/mscc-init/SDRcore.vcxproj`

That folder is `source/servers-windows/output/` and is git-ignored. No x64 `OutDir` was added. IntDir, the DLL post-build copies, and the factory xcopy were not changed. The PreBuildEvent in the vcxproj was not edited. `increment-version.ps1` was not edited.

## Kit file sets

Before, the Avalonia server drop `mscc-ui\Release\windows-avalonia\` held these eight names (plus pdb files, a README, and `factory\`, which were not seeded):

- `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`
- `libusb-1.0.dll`, `portaudio_x86.dll`, `pthreadVC2.dll`
- `msvcr100.dll`, `vcruntime140.dll`

After PathCheck, the planned server names are the same eight, from `source/servers-windows/output/`. The three programs were rebuilt there. Times: `ms-sdr-MKII.exe` 2026-12-02 14:56:44, `mscc-recv.exe` 2026-12-02 14:59:16, `Mscc-trans.exe` 2026-12-02 14:59:25. Each contains `MSCC-Avalonia/server` and does not contain `MSCC-NET9`. `output\` also has `mscc-init.exe` and pdb files. Those are git-ignored and were not committed.

Black Pill shipped names, before and after (the `.ps1` is skipped, and the new folder README is not copied into the kit):

- `BlackPill-25MHz-3.29-app.bin`, `BlackPill-25MHz-3.29-boot-app.bin`, `bootload-PA8.bin`
- `dfu-util.exe`, `libusb-1.0.dll`, `stm32-app-flash.exe`, `stm32-app-flash.dll`, `stm32-app-flash.deps.json`, `stm32-app-flash.runtimeconfig.json`, `stm32-bootloader-flash.cmd`

Utilities shipped: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`. Not shipped: `vcredist_x64.exe`, `vcredist_x86.exe`, `vc_redist.x64.exe`, `vc_redist.x86.exe`.

init-files, 23 names, before and after: `amplifier.ini`, `amplifier_cal.ini`, `comm-port.ini`, `cw.ini`, `digital-microphone.ini`, `digital-speaker.ini`, `freq_cal.ini`, `i2c.ini`, `iq.ini`, `Last_used.ini`, `log_file_dir.ini`, `mfc_controller.ini`, `mscc-rpi.ini`, `mscc.ini`, `Multus_mscc.ini`, `operator-microphone.ini`, `operator-speaker.ini`, `power.ini`, `power_cal.ini`, `recv-iq.ini`, `sdrcore_recv.ini`, `startup.ini`, `user_controls.ini`.

PSoC, 16 files, before and after:

- Geminus-Legacy 5.154 hex and cyacd
- Geminus-MKII 2.156 hex and cyacd
- Proficio-Legacy 1.237 hex and cyacd
- Proficio-MKII-ATU 4.247 hex and cyacd
- Proficio-MKII-PTT 3.246 hex and cyacd
- Ultimus-Legacy 6.237 hex and cyacd
- Ultimus-MKII-ATU 7.247 hex and cyacd
- Ultimus-MKII-PTT 8.246 hex and cyacd

Keyer, before and after: `Keyer-MCU-app-20261126.hex`, `Keyer-MCU-full-20261126.hex`, `keyer-flash.exe`, `keyer-flash-gui.exe`.

`kit-versions.md` still says `kit=R12-02-0` and `gui=1.8.0`. The `windows-servers=` line now names `source/servers-windows/output/` and the three new times above.

## MSBuild

Configuration was MFC, not Release. Not x64.

- `ms-sdr-MKII.sln` with `/p:Configuration=MFC /p:Platform=Win32 /p:PreBuildEvent= /p:PreBuildEventUseInBuild=false`. The empty `PreBuildEvent` property does not clear the vcxproj command. `PreBuildEventUseInBuild=false` is what `Microsoft.CppCommon.targets` honors. The vcxproj still contains the PreBuildEvent.
- recv, trans, and init solution platforms are named `MFC|x86`, and that name maps to project `MFC|Win32`. Passing `Platform=Win32` to those three solutions failed with MSB4126. They were then built from the `.vcxproj` with `/p:Configuration=MFC /p:Platform=Win32`. That is the group whose `OutDir` was changed. The unused `MFC|x64` group was not built and was not given an `OutDir`.

Immediately after ms-sdr, and again after the other three, `source/servers-windows/ms-sdr-MKII/source/version.h` was `#define VERSION_MINOR 219`.

`pwsh` is not installed. It was not installed for this order. PathCheck ran under Windows PowerShell 5.1:

- `deploy-to-working-folder.ps1 -PathCheck -NoShortcut -Target` the multus-mscc `testing\windows` folder. `PathCheck: PASS`. It did not write that folder and did not write `C:\mscc-avalonia`.
- `stage-avalonia-installer.ps1 -PathCheck`. `PathCheck: PASS`. It did not write `testing\windows` or `C:\mscc-avalonia`.

No program was started. `stage.ps1` was not run. Edited shell scripts passed `bash -n`. They were not run.

## Leftover old-path mentions

Allowed leftovers, not used as a current source by a live build, deploy, stage, or packager script:

- Untracked payload copies under `mscc-ui/installer/windows/payload/Black Pill Firmware/` (the tools left on disk, including a stale `stm32-bootloader-flash.ps1`). Not edited. Not committed.
- `CLAUDE.md` cut-release lines that still say `installers/windows` and the GitHub blob URL `installers/rpi/INSTALL.md`. The `mscc-ui/Avalonia-Migration` sentence was left.
- `AGENTS.md` cmd-121b paragraph. The WPF client path there is still correct. Canonical GitHub URL stays `w4mmp-ron/mscc-station`.
- `handoff.md` dated 2026-10-07 table. `source/servers-rpi/CLAUDE-history.md`. `source/servers-windows/PHASE-A-WINDOWS-SERVER-RECONCILE.md`.
- `source/servers-rpi/CLAUDE.md` still names `mscc-ui/windows-work-tree` in older working notes.
- Inner firmware READMEs (`source/firmware/radio-psoc/README.md`, `source/firmware/programmers/README.md`, keyer notes) still use the old root names in historical sentences.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` intro and the 2026-11-30 "what was there" column still mention `installers/` and the old live-PC facts. Current server and firmware tables were updated.
- `mscc-ui/installer/windows/README.md` historical `gh` example with `installers/rpi`.
- `archive/` and comments that describe the old `mscc-ui/` layout.

`INSTALL-UBUNTU.md` did not name the old firmware roots. It was not edited.

## Commits

- Layout: `d11d24bd9397c4c7f55122ec629b10d10bd0b8c0` — `Reorg 05: Windows servers and firmware to source/`
- Report: this commit — `Reorg 05: report`

## Skipped

No STOP.

Not run: any server exe, `mscc-init.exe`, Connect, `Initialize.bat`, WPF `stage.ps1`, `deploy` without `-PathCheck`, Ubuntu or Pi package scripts, `make`, `dpkg-deb`, `dotnet`. Nothing was written to `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`. `output\` was not committed.

`stage.ps1` paths now point at `source/servers-windows/output`, `source/firmware/black-pill`, `source/firmware/radio-psoc`, `source/firmware/keyer/Release`, and `source/firmware/programmers`. `$wtRoot` is set before it is used. The script also copies `init-files` and `utilities` from the new homes so a later run can refill the payload. That script was not run.

Deploy and stage skip `README.md` in the assembled kit folders so the new black-pill README does not add a destination name. The shipped names match the previous kit.

Later work, not this order: a firmware-only utilities kit, Ubuntu 3.216 versus Pi 3.227, and archiving the leftover `mscc-ui/` WPF tree.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, or `Initialize.bat`
- [x] Did not run WPF `stage.ps1`
- [x] Did not change program source logic; Windows ms-sdr is still 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0
- [x] `git mv` of the four server projects and `mscc-remote-audio` into `source/servers-windows/`
- [x] `OutDir` on all four `MFC|Win32` projects is `..\output\`; `output/` is git-ignored
- [x] `git mv` of `radio-psoc-firmware`, `keyer-buffer`, and `firmware-programmers` under `source/firmware/`
- [x] Black Pill images live in `source/firmware/black-pill/`; utilities in `source/firmware/utilities/`; Windows init-files in `source/servers-windows/init-files/`
- [x] Avalonia deploy and stage default `ServerSource` is `source/servers-windows/output`
- [x] Avalonia deploy/stage, Ubuntu packager, and Pi packager no longer read the WPF payload for firmware, Black Pill, utilities, or init-files
- [x] WPF `stage.ps1` paths updated but the script was not run; WPF client source still in `mscc-ui/`
- [x] MSBuild was `MFC|Win32`, not Release x64; PreBuildEvent was disabled for ms-sdr; `version.h` is still 3.219
- [x] The three new programs contain `MSCC-Avalonia/server` and do not contain `MSCC-NET9`
- [x] `deploy-to-working-folder.ps1 -PathCheck -NoShortcut` was not aimed at `C:\mscc-avalonia` and wrote nothing
- [x] `git ls-files -ci --exclude-standard` is empty
- [x] No kit binaries, no `output/`, no `.pdb` committed; no tracked file over 100 MiB
- [x] Commit 1: `Reorg 05: Windows servers and firmware to source/`
- [x] Commit 2: `Reorg 05: report`
- [x] Chat reply is only the report hash and `.mscc-coord/reorg-05-report.md`
