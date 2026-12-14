# cmd-128 -- Put the cmd-125 Windows servers into `mscc-ui/Release/windows-wpf/`

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`.
> - **Do not pull, merge, rebase, or push.**
> - **Never edit** `rpi/`, `Solidus/`, `installers/rpi/`, WPF, or `UiChromeTheme.cs`.
> - No protocol changes. No GitHub release. Do not cut a release and do not build the Windows installer (no `stage.ps1`, no Actual Installer).
> - **Never run `Initialize.bat`.** Never touch `C:\mscc-net9` or any real `%LocalAppData%` folder (including `%LocalAppData%\MSCC-NET9` and `%LocalAppData%\MSCC-Avalonia`).
> - **Do not start or run** the server exes, Avalonia, WPF, or Connect. Shack is the radio PC.
> - Do not commit `mscc-ui/Release/windows-avalonia/*.exe`. Leave those three files as uncommitted dirt. Leave the untracked folder `mscc-ui/Release/windows-avalonia/factory/` untouched and uncommitted.

## What this is

Ron's notes `.mscc-coord/NOTE-FOR-STEW-BUILD-AND-PUSH-WINDOWS-SERVERS-2026-11-30.md` and `.mscc-coord/NOTE-FOR-STEW-TEST-LIST-REPLY-2026-11-30.md` ask Stew to put the cmd-125 Windows servers where the installer actually reads them: `mscc-ui/Release/windows-wpf/`.

cmd-125 already ported the Pi catch-up into the Windows source (ms-sdr **3.218**, recv **3.158**, trans **3.162**). The official cmd-125 build overrode OutDir and wrote the exes to `mscc-ui/Release/windows-avalonia/`. Those files are still uncommitted dirt on this machine. `mscc-ui/Release/windows-wpf/` still has the mid-November programs (ms-sdr dated 2026-11-16, recv 2026-11-15, trans 2026-11-13).

This command gets `ms-sdr-MKII.exe`, `mscc-recv.exe`, and `Mscc-trans.exe` from the cmd-125 source into `mscc-ui/Release/windows-wpf/`, and commits the matching ms-sdr `version.h`.

## OutDir -- do not change the vcxproj

All three project files already have:

`
<OutDir>..\..\Release\windows-wpf\</OutDir>
`

in `mscc-ui/windows-work-tree/ms-sdr-MKII/ms-sdr.vcxproj`, `SDRcore-recv/SDRcore.vcxproj`, and `SDRcore-trans/SDRcore.vcxproj`. That is not a cmd-125 change. cmd-125 did not move OutDir to `windows-avalonia`; the cmd-125 Build passed an OutDir override (and used `%TEMP%\mscc-125-test\int-*` for IntDir). **Do not edit the vcxproj OutDir.** Do not pass `/p:OutDir=...windows-avalonia...`. A rebuild with the project default goes to `windows-wpf`, which is what Ron asked for.

## Prefer a rebuild into windows-wpf

VS 2022 MSBuild, Configuration **MFC**. ms-sdr Platform **Win32** (`mscc-ui/windows-work-tree/ms-sdr-MKII/ms-sdr-MKII.sln`). recv and trans Platform **x86** (`SDRcore-recv/sdrcore-recv.sln`, `SDRcore-trans/sdrcore-trans.sln`). 0 errors.

You may use a temp IntDir so object files stay out of the tree. Do **not** override OutDir. Do not copy anything to `C:\mscc-net9`.

### version.h

`linux` is out of scope. Windows ms-sdr `VERSION_MINOR` auto-increments on every MSBuild (`ms-sdr-MKII/increment-version.ps1` PreBuildEvent).

When this brief was written:

- HEAD `version.h` is **216**.
- The work tree `mscc-ui/windows-work-tree/ms-sdr-MKII/source/version.h` is already **218** (uncommitted, from cmd-125). The cmd-125 report said another official ms-sdr build on this tree will prebuild 218 to **219**.
- recv `VERSION_MINOR` is **158** and trans is **162** in the committed source. They do not auto-increment. Do not bump them unless a rebuild actually changes those headers.

One official Release build of each server. Do not burn extra ms-sdr minors on intermediate compiles. If the official ms-sdr build lands on **3.219**, that is acceptable. Report the actual number. Do not hand-edit `version.h` backward to force 3.218.

The committed `version.h` **must match** the version embedded in the `windows-wpf` `ms-sdr-MKII.exe`. After the build, read the tags with `findstr` / `strings` (do not run the exes):

`
MSCC-VERSION ms-sdr 3.xxx
MSCC-VERSION sdrcore-recv 3.158
MSCC-VERSION sdrcore-trans 3.162
`

If recv or trans `version.h` / `extern.h` actually changed, commit those too and report it.

### If you copy instead of rebuilding

Copy is allowed only if you first prove the uncommitted `windows-avalonia` exes are that exact cmd-125 build:

- `mscc-ui/Release/windows-avalonia/ms-sdr-MKII.exe` — tag `MSCC-VERSION ms-sdr 3.218` (397312 bytes in the cmd-125 report)
- `mscc-ui/Release/windows-avalonia/mscc-recv.exe` — tag `MSCC-VERSION sdrcore-recv 3.158` (258048 bytes)
- `mscc-ui/Release/windows-avalonia/Mscc-trans.exe` — tag `MSCC-VERSION sdrcore-trans 3.162` (270336 bytes)

Copy those three files into `mscc-ui/Release/windows-wpf/` (overwrite the old programs). Commit `version.h` at **218** so it matches the 3.218 exe. Do not copy `factory/` or the DLLs from `windows-avalonia`. Prefer the rebuild path above unless a rebuild cannot be done.

## What to commit (and what to leave)

Commit, with no push:

- `mscc-ui/Release/windows-wpf/ms-sdr-MKII.exe`
- `mscc-ui/Release/windows-wpf/mscc-recv.exe`
- `mscc-ui/Release/windows-wpf/Mscc-trans.exe`
- `mscc-ui/windows-work-tree/ms-sdr-MKII/source/version.h` (the value that matches the new ms-sdr exe)
- recv/trans version headers only if they actually changed
- a `.vcxproj` only if you had to fix something other than OutDir, and only if you can say why. OutDir itself is already correct; do not "fix" it.

If the ms-sdr post-build xcopy updates tracked DLLs or tracked files under `mscc-ui/Release/windows-wpf/factory/`, include them only if the content changed, and say so in the report. Do not add new untracked files. Do not commit the old installer `.exe` files that already live in `windows-wpf/`.

Leave uncommitted:

- `mscc-ui/Release/windows-avalonia/ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`
- `mscc-ui/Release/windows-avalonia/factory/`

This brief is already committed. Do not amend it.

Do not do any board-SWR / `meter.c` work. Ron's test-list reply says to drop that idea: with no Wi-Fi meter, CAT `RM` reporting 1.0 is the right answer. `CW_CARRIER` stays off by default.

## Report and reply

Write the full report to `.mscc-coord/cmd-128-report.md` and commit that file only (message: `cmd-128 report`), no push. Include: whether you rebuilt or copied; the three `windows-wpf` exe paths, sizes, and `MSCC-VERSION` tags; the committed `version.h` number and that it matches the ms-sdr exe; confirmation that OutDir in the vcxproj was left as `windows-wpf`; confirmation that the `windows-avalonia` exes and `factory/` folder were not committed; "not started, not Connected, `C:\mscc-net9` not touched." Reply in chat with **only** the report commit hash and the path `.mscc-coord/cmd-128-report.md`.

## Stew's check (not executed by Build)

Mask IPs in any log you paste (LF meter x.x.x.96, HF x.x.x.99). Do not start this list until the report is in and the `windows-wpf` tags match the committed `version.h`.

- [ ] Close MSCC and the servers before Build runs. This brief does not install to `C:\mscc-net9`.
- [ ] After Stew pushes, `mscc-ui/Release/windows-wpf/` has `ms-sdr-MKII.exe`, `mscc-recv.exe`, and `Mscc-trans.exe` with `MSCC-VERSION` tags 3.218 / 3.158 / 3.162, or the actual numbers in the report if ms-sdr landed on 3.219.
- [ ] Ron can pick these up for the next Windows installer. Stew does not build an installer.
- [ ] Ron will test FM mode, session release, and calibration writes on Windows once the exes are in git.
- [ ] Ubuntu FM, session release, and calibration writes stay Stew's (stew-HP). That is not this command.
