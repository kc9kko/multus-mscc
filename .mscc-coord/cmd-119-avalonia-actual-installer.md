# cmd-119 -- Actual Installer package for MSCC Avalonia (Avalonia.aip, stage script, installer exe)

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Allowed: new `Avalonia.aip` at the repo root, `Avalonia/stage-avalonia-installer.ps1`, new `Avalonia/installer/` (README + settings note), `Avalonia/.gitignore`, the Avalonia icon asset and `ApplicationIcon` in `Avalonia/src/MSCC.Avalonia/` (section 1), and the repo-ignored staging folder and installer exe. **Do not edit or move** the existing `MSCC.aip` files (root `MSCC.aip`, `mscc-ui/MSCC.aip`, `mscc-ui/installer/windows/MSCC.aip`), `mscc-ui/installer/` (read-only source for firmware, init-files and redists), `mscc-ui/Release/windows-wpf/`, the WPF client, the server sources, `installers/` tracked files (the built exe lands in the ignored `installers/windows/`), `rpi/`, `Solidus/`, `linux/`. **Do not edit `Controls/UiChromeTheme.cs`.** No new protocol commands.
>
> **Hard limits (Shack is the radio PC).** **Never run the installer you build** (`mscc-avalonia-*-install.exe`), never run `Uninstall.exe`, any server exe, `MSCC.Avalonia.exe`, `Initialize.bat` or `Add-MsccFirewall.ps1`; no Connect, no COM/audio. **Never touch `C:\mscc-net9`, `mscc-ui/Release/windows-wpf`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, `%LocalAppData%\MSCC-Avalonia`.** The only programs you may start besides `dotnet`/`git`/PowerShell are the Actual Installer compiler `actinst.exe` (section 5, with a time limit) and the standing deploy script. The staging folder is `Avalonia/installer-stage/` inside the repo; never stage into `C:\mscc-avalonia`. Never commit staging output, publish output, bin/obj, pdb, `.tlog`, the installer exe, or `.mscc-coord/status/*`. `git add` specific paths only.
>
> **Gate (check first, stop and report if any fails).** (1) `git log` shows cmd-118b Build `c156c1ce` ("Windows servers create the logs folder ...") and the tree is clean except Stew's `.mscc-coord/NOTE-FOR-STEW-MAXIMUS-DISPLAY-2026-11-28.md`. (2) Nothing runs from `C:\mscc-avalonia` (no ms-sdr-MKII, mscc-recv, Mscc-trans, MSCC.Avalonia). (3) The three exes in `mscc-ui/Release/windows-avalonia/` are byte-identical to the ones in `C:\mscc-avalonia` (118b was deployed). If (3) fails, 118b is not deployed yet: stop.
>
> **Stop and report (do not work around):** `actinst.exe` is not where section 5 says; the staging audit finds a forbidden name or a `MSCC-NET9` string in a server exe; the build or publish fails outside the files named here; the deploy refuses a guard.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so. Run scripts with `powershell -ExecutionPolicy Bypass -File ...`.

## Why / what Stew asked for (2026-11-29)

The Avalonia client and the cmd-117 servers are standalone from WPF and pass the live test. Stew wants a real installer so the two other Windows test PCs (and later users) get exactly what is in `C:\mscc-avalonia`, with Avalonia folders only. Specs from Stew: Actual Installer Free 10.10 (`C:\Users\n8vet\AppData\Roaming\Actual Installer`); **`Avalonia.aip` at the repo root next to `MSCC.aip`**; the **same icon as WPF** with **MSCC Avalonia** in the name; install dir `C:\mscc-avalonia`; output folder `installers\windows`; setup name like `mscc-avalonia-1.8.0-install`; the uninstaller removes only the files in `C:\mscc-avalonia`, never `%LocalAppData%\MSCC-Avalonia` and never anything MSCC-NET9; prerequisites handled the way WPF handles them.

## Facts Build must rely on (checked on Shack, 2026-11-29)

- **Actual Installer:** `C:\Users\n8vet\AppData\Roaming\Actual Installer\actinst.exe` (10.10.0.0, "Actual Installer Free", Softeza). Its binary has a `/S` switch and `CommandLineW`, and the string "Pro Edition", so **whether Free allows command-line builds is not proven**. Ron's `mscc-ui/installer/windows/README.md` documents `actinst.exe /S MSCC.aip` and warns that a hidden "subscribe to our newsletter?" box can stall the build at 0 % CPU (answer No). So: try `/S` once with a time limit (section 5); if it does not produce the exe, Stew builds in the GUI (steps below).
- **Existing project format** (root `MSCC.aip`, 4,505 bytes): UTF-8 **with BOM**, CRLF, `[Setup]`, `[GUI]`, `[Shortcuts]`, `[FileOptions]`; `PackageType=0` (Setup EXE, data inside); `AIVersion=10.10`, `AIEdition=1`; absolute Shack paths (`SetupFolder=...\installers\windows`, `SourceDir=C:\mscc-net9`); `GetVerFromExe=1`; `Uninstall=0`/`ShowAddRemove=0` (the Ron copy in `mscc-ui/installer/windows/MSCC.aip` has `Uninstall=1`, `ShowAddRemove=1`, `IfInstalled=2`, `DialogReadme=1` with a settings-note rtf). Its GUID `{39A967A1-3F24-48CB-B447-E9F82C0B5EC1}` is shared by all three WPF copies: **Avalonia.aip needs a NEW GUID** or the two products would be treated as one install.
- **Shortcuts in the WPF project** (field 5 empty = the exe's own embedded icon is used): Programs menu `<ProgramsMenu>*?<AppName>*?<MainExecutable>*?*?*?<InstallDir>*?*?0*?Normal*?No`, Desktop (same line with `<Desktop>`), plus two `MSCC-NET9-Release-Package` folder shortcuts and (Ron's copy) `Keyer Firmware Update`.
- **WPF icon:** `MSCC.Wpf.exe` embeds `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/mscc-icon-1.ico` (65,474 bytes, same bytes as `mscc-remote.ico`). The Avalonia exe has **no** `ApplicationIcon` today, so a blank shortcut icon would show the generic icon. Decision below.
- **Prerequisites as WPF does them:** WPF only ships the redistributables in `utilities\` (`vcredist_x86.exe` = VC++ 2010 x86, `vc_redist.x86.exe` = 2015-2022 x86, plus x64 copies) and does not run them; the aip has no prerequisite sections. The Windows servers are x86 and need the two x86 runtimes. `dotNET=1` (needs .NET 9) in the WPF project does **not** apply: the Avalonia publish is self-contained (`publish\win-x64-sc`).
- **Payload sources** (what `C:\mscc-avalonia` holds, but cleaner): the working folder has stale extras from Stew's old net9 copy (old Black Pill 3.16/3.17 bins, extra PSoC folders, CRLF variants of six init-files). The WPF payload `mscc-ui/installer/windows/payload/` is the maintained copy (Ron keeps firmware current with his `stage.ps1`; init-files differ only by line endings). `factory` is identical in the repo root `factory\`, the payload and the working folder (19 files).
- **Git:** `.gitignore` already ignores `installers/windows/*.exe` (so the old `mscc-net9-R*-install.exe` files on disk and the new exe are not tracked); `Avalonia/.gitignore` ignores `publish/`, `bin/`, `obj/` but **not** a staging folder.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Project file | New `Avalonia.aip` at the repo root, made from root `MSCC.aip` (same format) by changing only the keys below. Written UTF-8 with BOM, CRLF, absolute Shack paths like the existing root `MSCC.aip` (note in the README that paths must be fixed on another PC). No existing `.aip` is touched. |
| GUID | New random GUID (`[guid]::NewGuid()`, braces, upper case). Never reuse `{39A967A1-...}`. |
| Names | `AppName=MSCC Avalonia`, `AppDescription=MSCC Avalonia`, `AppVersion=1.8.0` with `GetVerFromExe=1` (file version of `MSCC.Avalonia.exe` is 1.8.0), `CompanyName`/`WebSite`/`SupportLink` unchanged, `SetupFileName=mscc-avalonia-1.8.0-install`, `SetupFolder=<repo>\installers\windows`, `ProgramGroup=<AppName>`. |
| Install location | `InstallDir=<SystemDrive>\mscc-avalonia`, `MainExe=<InstallDir>\MSCC.Avalonia.exe`, `SourceDir=<repo>\Avalonia\installer-stage`. |
| Uninstaller | `Uninstall=1`, `ShowAddRemove=1`, `IfInstalled=2` (update in place, as Ron's WPF copy), keep `[FileOptions]` `Uninstall.exe?D`, `Uninstall.ini?D`, all `UninstallSettings*`/`UninstallCommand` keys at their defaults (nothing extra is deleted). The AI uninstaller only removes the files it installed, so `%LocalAppData%\MSCC-Avalonia` and every MSCC-NET9 folder stay. The project must contain **no** registry, INI, delete or run entries pointing at `%LocalAppData%`, `MSCC-NET9`, `MSCC` or `C:\mscc-net9`. |
| .NET | `dotNET=0` (self-contained build). `LinkDN` left as is. |
| Prerequisites | Same as WPF: ship `utilities\vcredist_x86.exe` and `utilities\vc_redist.x86.exe` (and the x64 pair, as WPF does) in the payload; no automatic run. Stew may add one finish-page action in the GUI (section "Stew in Actual Installer"). |
| Icon | Add the WPF icon as `Avalonia/src/MSCC.Avalonia/Assets/mscc-avalonia.ico` (byte copy of `mscc-icon-1.ico`; do not touch the WPF file) and set `<ApplicationIcon>Assets\mscc-avalonia.ico</ApplicationIcon>` in `MSCC.Avalonia.csproj`. Then the exe (and the blank-icon shortcuts, exactly like WPF) show the WPF icon. The stage script also puts `mscc-avalonia.ico` in the payload root; `IconFile=<repo>\Avalonia\installer-stage\mscc-avalonia.ico` makes the Setup exe use it too. The window title icon is not changed. |
| Shortcuts | `0` Programs menu "MSCC Avalonia" and `1` Desktop "MSCC Avalonia", both target `<MainExecutable>` with working dir `<InstallDir>` (same lines as WPF; the name comes from `<AppName>`), plus `2` `<ProgramGroup>` "Keyer Firmware Update" (copy of Ron's line). Drop the two `MSCC-NET9-Release-Package` shortcuts. |
| Readme page | `DialogReadme=1`, `Readme=<repo>\Avalonia\installer\settings-note.rtf` (new, short): "Your settings are kept. Installing, updating or uninstalling MSCC Avalonia does not touch your settings. They are stored in %LOCALAPPDATA%\MSCC-Avalonia. Coming from MSCC-NET9 (WPF)? Run Import-FromMsccNet9.ps1 once, before the first launch." |
| Payload source | Staged by a script into the ignored `Avalonia/installer-stage/` (never from `C:\mscc-avalonia`, which has stale extras and is Stew's working copy). |
| Firmware, init-files, redists | Copied read-only from `mscc-ui/installer/windows/payload/` (`init-files`, `PSoC Firmware`, `Black Pill Firmware`, `Keyer Firmware`, `utilities`) so the installer ships the maintained set. Follow-up when WPF is retired: move these into an Avalonia-owned folder (not now). `factory` from repo-root `factory\`. |
| Output | `installers\windows\mscc-avalonia-1.8.0-install.exe` (ignored, never committed). |
| Release | No GitHub Release (Ron's process, later). |

## Do this

### 1. Icon

Copy `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/mscc-icon-1.ico` to `Avalonia/src/MSCC.Avalonia/Assets/mscc-avalonia.ico`; confirm the two hashes are equal. Add `<ApplicationIcon>Assets\mscc-avalonia.ico</ApplicationIcon>` in the csproj's main `PropertyGroup`. `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors. Linux-path build `-p:MsccWindowsAudio=false`: 0 errors.

### 2. `Avalonia/stage-avalonia-installer.ps1` (new)

Params: `-OutDir` (default `<Avalonia>\installer-stage`), `-SyncAip` (rewrite `AppVersion`/`SetupFileName` in `Avalonia.aip` from the csproj `<Version>`), `-DryRun` (print the plan, write nothing). Style like `deploy-to-working-folder.ps1` (guards first, plain messages, ASCII).
- **Guards:** `-OutDir` must be inside `<Avalonia>` and its leaf name must be `installer-stage` (it is wiped and rebuilt each run, only that folder); refuse any path equal to or under `C:\mscc-avalonia` or `C:\mscc-net9`; refuse if `publish\win-x64-sc\MSCC.Avalonia.exe` is missing or older than the newest `*.cs`/`*.axaml`/`*.csproj` under `src\` (tell the user to run `publish-for-windows.ps1`); refuse if the six server files are missing in `mscc-ui\Release\windows-avalonia` or an exe lacks `MSCC-Avalonia/server` or contains `MSCC-NET9` (same byte check as the deploy script); refuse if the WPF payload folders it copies from are missing; refuse if a process runs from `OutDir`.
- **Copy plan into the stage root:** everything in `publish\win-x64-sc` except `*.pdb`; the six server files; `Avalonia\windows-host\*` (4 files); `Import-FromMsccNet9.ps1` and `Add-MsccFirewall.ps1`; `Assets\mscc-avalonia.ico` as `mscc-avalonia.ico`; folders `init-files`, `PSoC Firmware`, `Black Pill Firmware`, `Keyer Firmware`, `utilities` from `mscc-ui\installer\windows\payload\`; `factory` from the repo-root `factory\`.
- **Never staged:** `mscc-init.exe`, `Initialize.bat`, `MSCC-Remote.*`, `mscc-remote.ico`, `MSCC.Wpf.*`, `MsccRemotePhones.*`, `EXTERNAL-KEYER-LOCAL-REMOTE.md`, `power.ini`, `power_cal-restore-NEW-HP.ini`, `Uninstall.*`, any `.pdb`, `.tlog`, `bin`, `obj`.
- **Audit at the end (fails the script):** no forbidden name above in the stage; no `.pdb`; the three exes still pass the byte check; `Start-MsccServers.bat` has no `MSCC-NET9`. **Warns only:** a text file in `init-files` that contains `MSCC-NET9`/`mscc-net9`.
- **Report:** file count and MB, the csproj version, whether `Avalonia.aip` `AppVersion` and `SetupFileName` match it, whether `Avalonia.aip` `SourceDir` equals the stage path (warn if not).

### 3. `Avalonia.aip` (repo root)

Create it from the bytes of root `MSCC.aip` (read as UTF-8, change **only** the lines for the keys in Decisions, write UTF-8 with BOM and CRLF; do not reformat anything else). Replace `[Shortcuts]` with the three lines above and keep `[FileOptions]`. Leave `SourceDirFiles`/`SourceDirSize` as they are (Actual Installer recomputes them). Then `Compare-Object` against root `MSCC.aip` and paste the changed lines in the report; confirm the GUID differs from `{39A967A1-3F24-48CB-B447-E9F82C0B5EC1}` and that none of the keys `Registry`, `INI`, `Delete`, `RunAfter`, `UninstallCommand` (non-empty) appear. The existing three `.aip` files must show **no** change in `git status`.

### 4. Docs and ignore

- `Avalonia/.gitignore`: add `installer-stage/`.
- `Avalonia/installer/settings-note.rtf` (the text in Decisions, same simple RTF as Ron's `settings-note.rtf`, ASCII).
- `Avalonia/installer/README.md` (short, ASCII): what the installer ships; release steps (publish, stage, build); the absolute-path warning for `Avalonia.aip`; the "Stew in Actual Installer" steps below; that uninstall keeps `%LocalAppData%\MSCC-Avalonia`; that WPF stays untouched; firmware/init-files/redists come from the WPF payload until WPF is retired.

### 5. Build the installer (only if the CLI works)

Order: standing publish, then stage, then try the compiler.

```
powershell -ExecutionPolicy Bypass -File .\Avalonia\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\Avalonia\stage-avalonia-installer.ps1 -DryRun
powershell -ExecutionPolicy Bypass -File .\Avalonia\stage-avalonia-installer.ps1
```

Paste the dry-run plan and the stage summary. Then, from the repo root:

```
$ai = 'C:\Users\n8vet\AppData\Roaming\Actual Installer\actinst.exe'
$p  = Start-Process $ai -ArgumentList '/S','Avalonia.aip' -PassThru
if (-not $p.WaitForExit(180000)) { Stop-Process -Id $p.Id -Force }   # stalled: newsletter box or Free edition
```

Success = `installers\windows\mscc-avalonia-1.8.0-install.exe` exists with a fresh timestamp (report size and hash). If it stalls or no exe appears, kill only that `actinst` process, report "CLI build not available/stalled", and leave the installer to Stew's GUI build. **Never run the exe you built.** Check `git status`: the exe must be ignored; if actinst rewrote `Avalonia.aip`, show `git diff` and keep it only if the change is the file counts/size lines (revert anything else).

### 6. Verify (no program of ours is run)

- Stage audit output as above; spot check that `C:\mscc-avalonia` is untouched (file count and `MSCC.Avalonia.exe` timestamp unchanged by this cmd until the deploy step).
- The new exe's embedded icon: confirm `publish\win-x64-sc\MSCC.Avalonia.exe` has an icon resource (for example `[System.Drawing.Icon]::ExtractAssociatedIcon` on the published exe, no run) and report its size.
- `git status --short` shows only the intended paths, no staging, no exe.

### 7. Commit, then the standing end step

Commit only, no push. `git add` specific paths: `Avalonia.aip`, `Avalonia/stage-avalonia-installer.ps1`, `Avalonia/installer/`, `Avalonia/.gitignore`, `Avalonia/src/MSCC.Avalonia/Assets/mscc-avalonia.ico`, `Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj`. Message: `Avalonia: Actual Installer project (Avalonia.aip), stage script, WPF icon for the exe`. Then, from `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

(The working folder gets the new exe icon. If the deploy refuses because a program is running, stop, report it, and do not kill it.)

## Report back to Stew

Commit hash; the gate results; the `Avalonia.aip` line diff against `MSCC.aip`; the stage dry-run plan and summary (files, MB, audit result); whether `actinst /S` produced the exe (path, size, hash) or stalled; the git-ignore confirmation for the exe and the stage folder; the deploy summary; confirmation that no installer, server or Avalonia exe was run and that `C:\mscc-net9` and every `%LocalAppData%` folder were untouched.

## Stew in Actual Installer (GUI steps; only needed if the CLI did not build it, plus the checks)

1. Close MSCC. Open `Avalonia.aip` (repo root) in Actual Installer (File, Open).
2. **Files:** check the source folder is `...\Avalonia\installer-stage` and the file list matches the staged folder (the program recounts on open).
3. **General:** App Name `MSCC Avalonia`, version 1.8.0, GUID is not the WPF one, Setup file `mscc-avalonia-1.8.0-install` in `...\installers\windows`.
4. **Installation:** install folder `<System Drive>\mscc-avalonia`; main exe `MSCC.Avalonia.exe`.
5. **Shortcuts:** Desktop and Start menu "MSCC Avalonia" with the red MSCC icon (the one WPF uses); Keyer Firmware Update in the program group.
6. **Uninstall:** uninstaller on; "Add/Remove Programs" on; nothing selected under settings/registry cleanup.
7. **System requirements:** if there is a "64-bit only" option, tick it (the build is win-x64). .NET prerequisite off.
8. **Optional:** if you want the VC++ runtimes installed automatically, use the one finish-page action (Custom action / Launch) for `<InstallDir>\utilities\vc_redist.x86.exe` with `/install /passive /norestart`. Default is the same as WPF: the files are in `utilities\` and nothing runs. The 2010 runtime (`vcredist_x86.exe`) stays manual.
9. Build (Compile). If a small "subscribe to our newsletter?" box appears, answer No.
10. Save the project, tell Build/the coordinator if the saved `Avalonia.aip` changed (the counts only is fine).

## Stew's check (printable; do on another Windows PC, not on Shack)

- [ ] Copy `installers\windows\mscc-avalonia-1.8.0-install.exe` to the test PC.
- [ ] Run it. The title and Start menu say **MSCC Avalonia**, the icon is the WPF icon, the readme page shows the settings note, the install folder is `C:\mscc-avalonia`.
- [ ] After install: only `C:\mscc-avalonia` exists. There is **no** `C:\mscc-net9`, **no** `%LocalAppData%\MSCC-NET9`, **no** `%LocalAppData%\MSCC`.
- [ ] Install the VC++ runtimes from `C:\mscc-avalonia\utilities\` if the PC lacks them (`vcredist_x86.exe`, `vc_redist.x86.exe`).
- [ ] Launch from the desktop icon. `%LocalAppData%\MSCC-Avalonia` appears with `server\` (inis, `logs\`) and the seed flag. No "init-files not found" warning.
- [ ] Run `C:\mscc-avalonia\Add-MsccFirewall.ps1` as administrator (or answer the firewall prompt); connect to the radio or stew-HP.
- [ ] Servers launch from `C:\mscc-avalonia` with no "Log file open failed" popup.
- [ ] Uninstall (Settings, Apps, MSCC Avalonia). The program files and shortcuts go; `%LocalAppData%\MSCC-Avalonia` stays; nothing MSCC-NET9 is touched.
- [ ] Reinstall over it: works; your settings are kept.
- [ ] On a PC that also has WPF: both run side by side (one at a time on the same UDP ports), each with its own settings.