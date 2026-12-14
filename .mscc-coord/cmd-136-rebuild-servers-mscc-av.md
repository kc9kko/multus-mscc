# cmd-136 -- Rebuild the three Windows servers for MSCC-AV, bump their versions, deploy to C:\mscc-av (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Never edit, stage, or commit `source/client/Avalonia.aip`.** It is Stew's local file. Stew edits it by hand in Actual Installer. Never pass `-SyncAip`. Never run `stage-mscc-av-installer.ps1` or Actual Installer.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Shack is the radio PC.** Do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `mscc-init.exe`, `MSCC-AV.exe`, `MSCC.Avalonia.exe`, WPF, or Connect. Building with MSBuild, copying files, and deploying are allowed. Running is not. Every check of an exe is a static check of its bytes.
> - **Do not touch the real `%LocalAppData%`**, `C:\mscc-net9`, or the retired `C:\mscc-avalonia`. The only folder this order writes outside the repo is `C:\mscc-av`, and only through `deploy-to-working-folder.ps1 -NoShortcut`.
> - **Do not touch `w4mmp-ron/mscc-station`** or any folder of Ron's. Do not edit `archive/`.
> - **No new protocol commands.** The client app version stays **1.8.0**. **Do not change the `kit=` line** of `source/client/kit-versions.md`. Do not bump firmware or Linux server versions. Do not build `mscc-init`. Do not build any `.deb`.
> - **Build configuration is `MFC`, platform `Win32`.** Not Release, not x64, not Debug. Do not edit any `.vcxproj`, `.sln`, or `increment-version.ps1`.
> - **ms-sdr auto-increments `VERSION_MINOR` on every MSBuild** (`ms-sdr-MKII/increment-version.ps1` is a PreBuildEvent). Build it with `/p:PreBuildEventUseInBuild=false` and set the number by hand (step 1). This keeps it at exactly one bump.
> - Never commit `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, the `Release/` build folders, `.pdb`, exes, `.deb` files, or kits. `source/servers-windows/output/` is git-ignored (`.gitignore` line 81).
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **If MSBuild has an error, a script refuses, a program is running from `C:\mscc-av`, or a check fails, STOP.** Report the exact message. Do not work around it. Do not kill any process.
> - Stop after the report step. Write the report, commit it, and reply in chat with only the commit hash and the report path.

## What this is

cmd-135 renamed the client to MSCC-AV and changed the Windows server data folder from `%LocalAppData%\MSCC-Avalonia\server` to `%LocalAppData%\MSCC-AV\server` in the source of the three servers (commit `09d5368`). The servers were not rebuilt. The exes in `source\servers-windows\output\` and in `C:\mscc-av` are still the old build, and the cmd-135 deploy needed `-AllowPreRenameServers`.

This order builds the three servers so they use the new folder, bumps each version by one, updates the recorded Windows server versions, and deploys to `C:\mscc-av` **without** `-AllowPreRenameServers`. After it, `C:\mscc-av` holds the new servers and is ready for Stew to compile `Avalonia.aip`.

## Versions (exact)

| Server | Version is stored in | Old | New |
|---|---|---|---|
| ms-sdr-MKII | `source/servers-windows/ms-sdr-MKII/source/version.h` line 9, `#define VERSION_MINOR 220` | 3.220 | **3.221** |
| SDRcore-recv | `source/servers-windows/SDRcore-recv/sources/extern.h` line 40, `#define VERSION_MINOR 158` | 3.158 | **3.159** |
| SDRcore-trans | `source/servers-windows/SDRcore-trans/sources/extern.h` line 37, `#define VERSION_MINOR 162` | 3.162 | **3.163** |

`VERSION_MAJOR` stays 3 in all three. The exe carries the version as the ASCII text `MSCC-VERSION <name> <major>.<minor>`.

## Build facts (from the tree and from past orders)

- Solutions: `source\servers-windows\ms-sdr-MKII\ms-sdr-MKII.sln`, `source\servers-windows\SDRcore-recv\sdrcore-recv.sln`, `source\servers-windows\SDRcore-trans\sdrcore-trans.sln`.
- Configuration `MFC`, platform `Win32` in all three. Each project writes straight into `source\servers-windows\output\` (`OutDir` is `..\output\`). **No copy step is needed.** The post-build step also copies `pthreadVC2.dll`, `libusb-1.0.dll`, `portaudio_x86.dll`, and (ms-sdr) the `factory\` folder into `output\`. That is normal and stays.
- Output names: `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`.
- MSBuild that worked in cmd-131 and reorg-05: `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`. If that path is missing, find it with `& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`.
- Old warnings are expected: conversion warnings and `main-controller.c` C4101 `band` unreferenced. Errors are not.

## Pre-check

1. `git status` is clean apart from `source/client/Avalonia.aip` (if it shows as modified, leave it and never stage it). Record `git status -sb` and `git log -1 --oneline`. HEAD is `35c2c71 cmd-135: report` or a later commit on `main`. **STOP** if any other change exists.
2. `.mscc-coord/cmd-136-report.md` does not exist.
3. MSBuild exists at the path above (or vswhere finds one). **STOP** if not. Do not install Visual Studio.
4. `Get-Process` shows no `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, `MSCC-AV`, or `MSCC.Avalonia`. **STOP** if any runs.
5. The three version sources say `VERSION_MINOR 220`, `158`, `162`. The three `main.c` files contain `"/MSCC-AV/server"` and do not contain `MSCC-Avalonia`. **STOP** if any differs.
6. Record size and last-write time of the three exes in `source\servers-windows\output\` and in `C:\mscc-av` (they are the old build). Record `(Get-FileHash -Algorithm SHA256)` of `C:\mscc-avalonia\MSCC.Avalonia.exe` and the file count of `C:\mscc-avalonia`.
7. Record `kit=` and `gui=` from `source/client/kit-versions.md`. `kit=` is not changed by this order.

## Steps

### 1. Bump the versions (by hand, before any build)

- `source/servers-windows/ms-sdr-MKII/source/version.h`: `VERSION_MINOR 220` becomes `VERSION_MINOR 221`.
- `source/servers-windows/SDRcore-recv/sources/extern.h`: `VERSION_MINOR 158` becomes `VERSION_MINOR 159`. Add to the end of that line's comment: ` 3.159 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename).`
- `source/servers-windows/SDRcore-trans/sources/extern.h`: `VERSION_MINOR 162` becomes `VERSION_MINOR 163`. Add to the end of that line's comment: ` 3.163 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename).`
- Change nothing else in these files.

### 2. Build each server once

From the repo root:

```
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild source\servers-windows\ms-sdr-MKII\ms-sdr-MKII.sln /p:Configuration=MFC /p:Platform=Win32 /p:PreBuildEventUseInBuild=false /m
& $msbuild source\servers-windows\SDRcore-recv\sdrcore-recv.sln /p:Configuration=MFC /p:Platform=Win32 /m
& $msbuild source\servers-windows\SDRcore-trans\sdrcore-trans.sln /p:Configuration=MFC /p:Platform=Win32 /m
```

Build each once. **STOP** if any build reports an error. Record the error and warning counts.

If a build fails for a reason outside the version lines and you fix it, note that ms-sdr is built with the pre-build increment off, so a rebuild does not move its number. Do not run any other MSBuild. Do not rebuild to "clean up" warnings.

Then confirm `source/servers-windows/ms-sdr-MKII/source/version.h` still says `VERSION_MINOR 221`. If the pre-build ran and it says 222, set it back to 221, and **STOP** and report, because the exe would then carry 222.

### 3. Static checks of the built exes (never run them)

For each of `source\servers-windows\output\ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`:

- Last-write time is today, after this order started. Record size and time.
- The bytes contain `/MSCC-AV/server` and do **not** contain `MSCC-Avalonia`.
- The version tag is found:
  - `findstr /C:"MSCC-VERSION ms-sdr 3.221" source\servers-windows\output\ms-sdr-MKII.exe`
  - `findstr /C:"MSCC-VERSION sdrcore-recv 3.159" source\servers-windows\output\mscc-recv.exe`
  - `findstr /C:"MSCC-VERSION sdrcore-trans 3.163" source\servers-windows\output\Mscc-trans.exe`
- The bytes do not contain `MSCC-NET9`.

Use a byte search for the folder strings (read the file as bytes, decode as ASCII, test with `IndexOf`). Record the PowerShell you used. **STOP** if any check fails.

The exes are already in `output\`. Do not copy them anywhere else. `git status --short` shows nothing under `source/servers-windows/output/` (ignored).

### 4. Update the recorded Windows server versions

Past server bumps (cmd-131) updated `kit-versions.md` and the current version lines in the rules and map. Do the same. Do not touch `kit=`.

- `source/client/kit-versions.md`, the `windows-servers=` line only: `ms-sdr 3.220` becomes `ms-sdr 3.221`. Append the recv and trans versions at the end: `; recv 3.159, trans 3.163`. Set the three exe times to the new last-write times from step 3, in the same `yyyy-MM-dd HH:mm:ss` form. Change nothing else in the file (`kit=`, `gui=`, the Linux lines, firmware lines stay).
- `CLAUDE.md` line 47: `**220**` becomes `**221**`.
- `AGENTS.md` line 23: `Windows ms-sdr **3.220**` becomes `**3.221**`.
- `README.md` line 24: `ms-sdr **3.220**` becomes `**3.221**`.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 7 and the "ms-sdr `VERSION_MINOR` is 220" text in the Windows servers table: `220` becomes `221`.

### 5. Deploy to C:\mscc-av

The client did not change since the cmd-135 publish. Publish again anyway so the publish output matches the committed client. From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

**Do not pass `-AllowPreRenameServers`.** Do not pass `-Target` or a servers path. The target is the script default, `C:\mscc-av`.

The deploy prints two `.aip` warnings (`Avalonia.aip still has C:\mscc-avalonia` and `... mscc-avalonia-R12-03-0-install`). Those are expected, because Stew edits the `.aip` by hand later. It must print **no** `pre-rename build` warning and no refusal. If it refuses or prints a pre-rename warning, **STOP** and report the exact lines.

### 6. Verify (nothing is run)

- For each of `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`: `Get-FileHash -Algorithm SHA256` of `C:\mscc-av\<exe>` equals the hash of `source\servers-windows\output\<exe>`.
- Each of the three exes in `C:\mscc-av` contains `/MSCC-AV/server`, does not contain `MSCC-Avalonia`, and carries its new `MSCC-VERSION` tag (step 3).
- `C:\mscc-av\MSCC-AV.exe` exists. `C:\mscc-av\MSCC.Avalonia.exe` does not exist.
- `C:\mscc-avalonia` is unchanged (same hash and file count as the pre-check).
- `git status --short` shows no exe, `.pdb`, `output/`, `publish/`, or `Release/` file, and no `Avalonia.aip` change caused by you.

### 7. Commit and report

Commit (stage by explicit path):
- `cmd-136: Windows servers 3.221 / 3.159 / 3.163 for MSCC-AV server folder` -- the three version sources and the version-recording files from step 4.

Write `.mscc-coord/cmd-136-report.md` with:
- pre-check results
- the version changes (old and new) and the exact `git diff` of the three version sources
- the three MSBuild commands, and error and warning counts
- the static check results for each exe (folder strings, version tag, size, time)
- the `kit-versions.md` and docs lines as edited
- the publish and deploy last lines, including every warning line (no IP except 192.168.x.x)
- the hash comparison of step 6
- confirmation that `Avalonia.aip`, `kit=`, the app version, and `.vcxproj` files were not changed, and that no exe was run
- anything you did not do, and why
- the checklist below, copied in

Commit the report: `cmd-136: report`. Reply in chat with only the final commit hash and the report path.

## Stew's steps after this order (printable)

- [ ] Close MSCC and the three servers before Build starts.
- [ ] Build runs this brief (cmd-136). Commit only. No push.
- [ ] Review the report. Push the cmd-135 and cmd-136 commits.
- [ ] Edit `source\client\Avalonia.aip` by hand in Actual Installer (the field table is at the end of `.mscc-coord/cmd-135-rename-mscc-av.md`): `AppName` and `AppDescription` `MSCC-AV`, `SetupFileName` `mscc-av-<kit>-install`, `SourceDir` `C:\mscc-av`, `InstallDir` `<SystemDrive>\mscc-av`, `MainExe` `<InstallDir>\MSCC-AV.exe`, the two `MSCC Avalonia Folder` shortcuts `MSCC-AV Folder`.
- [ ] Compile `Avalonia.aip`. Output goes to `testing\windows\mscc-av-<kit>-install.exe`.
- [ ] Test the installer on NEW-HP or another PC, not Shack:
      - [ ] Installs to `C:\mscc-av`. Shortcuts say MSCC-AV. The exe is `MSCC-AV.exe`.
      - [ ] Title bar reads `MSCC-AV   ·   MSCC: 1.8.0 ...`.
      - [ ] With an old `%LocalAppData%\MSCC-Avalonia` present, the first start copies it to `%LocalAppData%\MSCC-AV`, and the old folder is still there.
      - [ ] The servers write into `%LocalAppData%\MSCC-AV\server`. The server versions shown are ms-sdr 3.221, recv 3.159, trans 3.163.
      - [ ] The brushed-metal face and the band plan still show.
- [ ] Kit number is decided at the next release (`kit=` still says R12-02-0).
---

## RESUME FIX (added 2026-12-11 after first run stopped at recv)

STOP rules above still apply. Keep the uncommitted version edits (221 / 159 / 163); do not redo or revert them.

The first run stopped at step 2 because `sdrcore-recv.sln` and `sdrcore-trans.sln` name their solution platform `x86`, not `Win32` (the project inside maps to `MFC|Win32`). This is the brief's error, not Build's. The corrected commands for recv and trans are:

```
& $msbuild source\servers-windows\SDRcore-recv\sdrcore-recv.sln /p:Configuration=MFC /p:Platform=x86 /m
& $msbuild source\servers-windows\SDRcore-trans\sdrcore-trans.sln /p:Configuration=MFC /p:Platform=x86 /m
```

ms-sdr already built successfully (output exe 2026-12-11 16:18:37, version.h still 221). Do not rebuild ms-sdr.

Resume at step 2 with the two corrected commands, then continue steps 3-6 exactly as written. Overwrite `.mscc-coord/cmd-136-report.md` with a new full report covering both runs (keep the first run's recv error text in a short "First run" section). If either corrected build fails, STOP and report the exact error again.
