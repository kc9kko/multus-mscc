# cmd-135 report — MSCC-AV rename

Shack. Commit only. No push, no pull.

## Pre-check

- `git status` was clean. HEAD was `0e8cb6f cmd-135: MSCC-AV rename brief`. Branch `main`, ahead of `origin/main` by that one commit. The brief allowed `9e57640 updated aip rule` or a later commit. `0e8cb6f` is that later commit.
- `git grep cmd-135` under `.mscc-coord` showed only this order. `.mscc-coord/cmd-135-report.md` did not exist.
- SDKs present: 9.0.314 and 10.0.401. `source\client\build\publish-win-x64.ps1` and `deploy-to-working-folder.ps1` existed. `C:\mscc-av` did not exist. No `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, `MSCC.Avalonia`, or `MSCC-AV` process.
- `C:\mscc-avalonia\MSCC.Avalonia.exe` LastWriteTime `2026-12-03T14:24:17.4509339-05:00`, length 222720. File count 331 (files only).
- `source/client/kit-versions.md`: `kit=R12-02-0`, `gui=1.8.0`. Left as they are. `kit=` still says R12-02-0 while R12-03-0 is already on GitHub (cmd-134 was never run on this tree). Not fixed here.
- `source/client/Avalonia.aip` was not modified. It was not staged.

The Release build of `source\client\MSCC.Avalonia.sln` (before the content commits) passed. The later publish compiled the same tree again. Both showed the same 9 existing warnings and 0 errors. No new warning from the rename.

- `UdpRadioService.cs` 386 and 445, CS8602
- `UdpRadioTransport.cs` 292, CS8625
- `UdpRadioService.cs` 1789, 1845, 2387, CS0162
- `UdpRadioService.cs` 144 and 145, CS0067
- `MainViewModel.cs` 75, CS0414 (`_suppressAlcCommand`)

## Commits

`df401cf` `cmd-135: MSCC-AV client names, settings folder copy, exe name` (Parts A and B)

- `source/client/src/MSCC.Avalonia/App.axaml`
- `source/client/src/MSCC.Avalonia/App.axaml.cs`
- `source/client/src/MSCC.Avalonia/MSCC.Avalonia.csproj`
- `source/client/src/MSCC.Avalonia/Program.cs`
- `source/client/src/MSCC.Avalonia/Services/AppDataMigration.cs` (new)
- `source/client/src/MSCC.Avalonia/Services/BandLastUsedStore.cs`
- `source/client/src/MSCC.Avalonia/Services/BandPlanService.cs`
- `source/client/src/MSCC.Avalonia/Services/ClientSettingsStore.cs`
- `source/client/src/MSCC.Avalonia/Services/FavoritesStore.cs`
- `source/client/src/MSCC.Avalonia/Services/LocalServerLauncher.cs`
- `source/client/src/MSCC.Avalonia/Services/WindowsAudioConfig.cs`
- `source/client/src/MSCC.Avalonia/Services/WindowsCommPortConfig.cs`
- `source/client/src/MSCC.Avalonia/Services/WindowsConfigSeeder.cs`
- `source/client/src/MSCC.Avalonia/Services/WindowsSettingsMigration.cs`
- `source/client/src/MSCC.Avalonia/Skins/SkinFile.cs`
- `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`
- `source/client/src/MSCC.Avalonia/ViewModels/WindowsHostSettingsViewModel.cs`
- `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`
- `source/client/src/MSCC.Core/Logging/DebugMonitor.cs`
- `source/client/installer/README.md`
- `source/client/installer/settings-note.rtf`
- `source/client/make_checklist_docx.py`
- `source/client/tools/Add-MsccFirewall.ps1`
- `source/client/tools/Import-FromMsccNet9.ps1`
- `source/client/windows-host/Start-MsccServers-README.txt`
- `source/client/windows-host/Start-MsccServers.bat`

`09d5368` `cmd-135: Windows servers use MSCC-AV server folder (source only, not rebuilt)` (Part C)

- `source/servers-windows/ms-sdr-MKII/source/main.c`
- `source/servers-windows/SDRcore-recv/sources/main.c`
- `source/servers-windows/SDRcore-trans/sources/main.c`

`7861202` `cmd-135: build scripts and Linux packaging renamed to MSCC-AV` (Parts D, E, F)

- `source/client/.gitignore`
- `source/client/build/README.md`
- `source/client/build/build-mscc-avalonia-deb.ps1` renamed to `source/client/build/build-mscc-av-deb.ps1`
- `source/client/build/deploy-to-working-folder.ps1`
- `source/client/build/publish-linux-arm64.ps1`
- `source/client/build/publish-linux-x64.ps1`
- `source/client/build/publish-win-x64.ps1`
- `source/client/build/stage-avalonia-installer.ps1` renamed to `source/client/build/stage-mscc-av-installer.ps1`
- `source/client/packaging/mscc-avalonia/` renamed to `source/client/packaging/mscc-av/` (control, postinst, postrm, both icons, `usr/bin/mscc-av`, `mscc-av-remote-audio.sh`)
- `mscc-avalonia-remote-audio.service` and `mscc-avalonia.desktop` were `git mv`'d with the folder. After the text rewrite, git stored those two as a delete plus an add (similarity fell below rename detection).
- `source/servers-linux/helpers/mscc-status-report`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-status-report`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-status-report`
- `source/servers-rpi/mscc-deb/INSTALL-FOR-PI.md`

`db53130` `cmd-135: releases folder and docs renamed to MSCC-AV` (Part G)

- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`
- `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md`
- `AGENTS.md`
- `CLAUDE.md`
- `INSTALL-UBUNTU.md`
- `README.md`
- `releases/README.md`
- `releases/pi-arm64/INSTALL.md`
- `releases/pi-arm64/README.md`
- `releases/ubuntu-amd64/INSTALL.md`
- `releases/ubuntu-amd64/README.md`
- `releases/windows-avalonia/README.md` moved with `git mv` to `releases/windows-mscc-av/README.md`, then rewritten. Git stored that one as a delete plus an add.
- `source/client/INSTALL-MSCC-UI.md`
- `source/client/README.md`
- `source/client/TEST-ON-PI.md`
- `source/client/TESTING.md`
- `testing/README.md`

The two untracked installers `mscc-avalonia-R12-02-0-install.exe` and `mscc-avalonia-R12-03-0-install.exe` were moved with `Move-Item`. Their names stayed. They are ignored by `releases/**/*.exe`. They were not `git add`ed. The empty `releases/windows-avalonia` folder was removed. `git grep windows-avalonia` on `.gitignore` and `source/client/.gitignore` had no hit, so `.gitignore` was not changed for that name.

## Renames

| Old | New |
|---|---|
| `source/client/build/stage-avalonia-installer.ps1` | `source/client/build/stage-mscc-av-installer.ps1` |
| `source/client/build/build-mscc-avalonia-deb.ps1` | `source/client/build/build-mscc-av-deb.ps1` |
| `source/client/packaging/mscc-avalonia/` | `source/client/packaging/mscc-av/` |

`git ls-files -s` on the launcher, `mscc-av-remote-audio.sh`, `postinst`, and `postrm` is `100644`. The same four paths were `100644` in the commit before the rename. The brief asked the check to show `100755`. The tree had `100644`, and the rename left that mode unchanged.

## Migration

File: `source/client/src/MSCC.Avalonia/Services/AppDataMigration.cs`.

Called first in `App.OnFrameworkInitializationCompleted` and first in `ClientSettingsStore.Load`. A static `Interlocked` guard makes the second call a no-op.

A5:

1. Trigger. `RunOnce` runs before settings are read. Windows base is `%LocalAppData%`. Linux base is `ClientSettingsStore.ConfigBase`.
2. Condition. Copies only when `<base>/MSCC-Avalonia` exists, and `<base>/MSCC-AV/migrated-from-MSCC-Avalonia.txt` is absent, and `<base>/MSCC-AV/mscc-av.ini` is absent. The marker name is built from `LegacyAppFolderName`, so the literal lives in `ClientSettingsStore`.
3. Copy, never move. Every subfolder is created. Every file is copied. A file that already exists in the new folder is skipped and is not an error. The root `mscc-avalonia.ini` is copied last, as `mscc-av.ini`. Other names stay.
4. The old folder is never deleted or changed. A failure returns before the marker is written, and it does not copy the root ini, so a later start can retry.
5. Never throws. A failure is added to `SetupWarnings`. `WindowsHostSettingsViewModel.EvaluateLocalSetup` appends that list. The same text is buffered for the on-screen log.
6. Success log, after `AppendLog($"MSCC-AV {AppVersion}")` in `MainViewModel`: `Copied N files from MSCC-Avalonia to MSCC-AV (old folder left in place).` The pending lines are taken once. The marker line is UTC `o` format, then ` files=N path=<old folder>`.

## Static checks

`git grep avares://` under `source/client/src` shows only `MSCC-AV` hosts:

- `App.axaml`: `avares://MSCC-AV/Assets/face-brushed.png`
- `BandPlanService.cs`: `avares://MSCC-AV/Assets/bandplan-us.csv`

`git status --short` after the four commits showed no `Avalonia.aip` line, and nothing under `publish/`, `bin/`, `obj/`, `testing/`, or `releases/**/*.exe`.

Residual hits, and why each stays:

- `ClientSettingsStore.cs`: `LegacyAppFolderName`, `LegacySettingsFileName`, and `SharedStorePath` (`MSCC/mscc-avalonia.ini`). A1 says these literals stay.
- `WindowsConfigSeeder.cs`: `MSCC_AVALONIA_SEED_COMPLETE.flag`. The seed flag name stays.
- `LocalServerLauncher.cs`: `/opt/mscc-avalonia` stays in the drop set. `/opt/mscc-av` was added beside it.
- `MSCC.Avalonia.csproj`, `stage-mscc-av-installer.ps1`, `installer/README.md`: `Assets\mscc-avalonia.ico`. The icon file name stays.
- `deploy-to-working-folder.ps1` and `stage-mscc-av-installer.ps1`: `C:\mscc-avalonia` is a banned path, and `MSCC-Avalonia/server` is the pre-rename exe test. Both are required by Part D.
- `packaging/mscc-av/DEBIAN/control`: `Conflicts`, `Replaces`, `Provides` `mscc-avalonia`.
- `postinst` and `postrm`: disable `mscc-avalonia-remote-audio.service` and remove `99-mscc-avalonia-remote.conf`.
- The three `mscc-status-report` files: `("mscc", "mscc-av", "mscc-avalonia")`.
- `CLAUDE.md`, `AGENTS.md`, `MSCC-WHERE-THINGS-LIVE.md`, `source/client/README.md`, `source/client/build/README.md`: the retired `C:\mscc-avalonia` sentence the order required.
- `releases/windows-mscc-av/README.md`: earlier kits named `mscc-avalonia-R12-0x-0-install.exe`. That sentence is the G1 text.
- `INSTALL-FOR-PI.md`: `Kits up to R12-03-0 ship this client as mscc-avalonia; installing mscc-av replaces it.`
- `INSTALL-MSCC-UI.md`: an older package may still be named `mscc-avalonia`, and `~/.config/MSCC/mscc-avalonia.ini` is the old shared file. A1 says that shared path keeps its name.
- Published file names, kept, with `(renamed mscc-av from the next kit)` once in each edited doc: `INSTALL-UBUNTU.md` (`mscc-avalonia_1.7.08_amd64.deb`), `releases/ubuntu-amd64/README.md` and `INSTALL.md` (`mscc-avalonia_1.8.0-3_amd64.deb`), `releases/pi-arm64/README.md` and `INSTALL.md` (`mscc-avalonia_1.8.0-3_arm64.deb`).
- `source/client/kit-versions.md` lines 7 and 8 still say `mscc-avalonia 1.8.0-3`. The order says do not edit that file.
- `source/client/Avalonia.aip`: not edited. Stew edits it by hand. The file still has `MSCC Avalonia`, `C:\mscc-avalonia`, `mscc-avalonia-R12-03-0-install`, and `MSCC.Avalonia.exe`.
- `releases/ubuntu-amd64/CHANGELOG.md` and `releases/windows-legacy-wpf/CHANGELOG.md`: changelogs stay.
- Leave for the later docs pass, not edited: `source/client/KEYER-MEMORY-GUI-GUIDE.md`, `source/client/KEYER-MEMORY-HANDOFF.md`, `source/servers-windows/mscc-remote-audio/REMOTE-AUDIO-WHAT-WE-KNOW.md`, `source/servers-windows/mscc-remote-audio/STEW-REMOTE-AUDIO.md`, `source/servers-linux/README.md`. The other leave-list files had no hit on this grep.
- `releases/R12-03-0-NOTES.md`: not in the Part G edit list. It names the files and the `C:\mscc-avalonia` folder that kit R12-03-0 shipped. Left as-is. Its link still says `releases/windows-avalonia/README.md`.

`MSCC-WHERE-THINGS-LIVE.md` still quotes the old Ubuntu line as `mscc-av 1.7.08`. Only the package name in that stale sentence was changed. The number was left. `kit-versions.md` today says Ubuntu `mscc 1.0.117` and `mscc-avalonia 1.8.0-3`, and Pi `mscc 1.0.116` and `mscc-avalonia 1.8.0-3`.

## Publish

From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

`publish\win-x64-sc\MSCC-AV.exe` and `MSCC-AV.dll` exist (2026-12-11 16:09:53). `MSCC.Avalonia.exe` and `MSCC.Avalonia.dll` do not exist in that folder.

PowerShell used on `publish\win-x64-sc\MSCC-AV.dll`, from `source\client`:

```powershell
$bytes = [System.IO.File]::ReadAllBytes((Resolve-Path "publish\win-x64-sc\MSCC-AV.dll"))
function Find-Utf16([byte[]]$hay, [string]$text) {
  $needle = [System.Text.Encoding]::Unicode.GetBytes($text)
  $limit = $hay.Length - $needle.Length
  for ($i = 0; $i -le $limit; $i++) {
    $ok = $true
    for ($j = 0; $j -lt $needle.Length; $j++) {
      if ($hay[$i + $j] -ne $needle[$j]) { $ok = $false; break }
    }
    if ($ok) { return $true }
  }
  return $false
}
Find-Utf16 $bytes "avares://MSCC-AV/Assets/bandplan-us.csv"
Find-Utf16 $bytes "avares://MSCC.Avalonia/"
```

Result: the `MSCC-AV` band-plan string was found. `avares://MSCC.Avalonia/` was not found.

## Deploy

From `source\client`. No `-Target`.

```
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut -AllowPreRenameServers
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut -AllowPreRenameServers
```

PathCheck last lines (it stops before the server-exe test, so it has no pre-rename warning):

```
WARNING: Avalonia.aip still has C:\mscc-avalonia; Stew edits it by hand
WARNING: Avalonia.aip still has mscc-avalonia-R12-03-0-install; Stew edits it by hand
target=C:\mscc-av (not written)
shortcut=skipped
PathCheck: PASS
```

The copy printed the three pre-rename warnings and then the summary:

```
WARNING: Mscc-trans.exe server exe is the pre-rename build: rebuild it in Visual Studio
WARNING: mscc-recv.exe server exe is the pre-rename build: rebuild it in Visual Studio
WARNING: ms-sdr-MKII.exe server exe is the pre-rename build: rebuild it in Visual Studio
...
Deploy summary
Files copied: 311
Files removed: 0
Bytes freed: 0
Kit: R12-02-0
GUI: 1.8.0
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-av
```

No other refusal.

Verify, nothing was run:

- `C:\mscc-av\MSCC-AV.exe` exists. LastWriteTime `2026-12-11T16:09:53.2217649-05:00`, length 222720. `C:\mscc-av\MSCC.Avalonia.exe` does not exist.
- `C:\mscc-av` holds `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `init-files`, `factory`, `PSoC Firmware`, `Keyer Firmware`, and `Black Pill Firmware`.
- `kit-versions.md` is not a file in `C:\mscc-av`. The deploy script reads it from `source\client` and writes the table into `C:\mscc-av\README.md` (`# MSCC-AV kit R12-02-0`) and `RELEASE-NOTES.md`. It does not copy the file. That was already how the script worked.
- `C:\mscc-avalonia\MSCC.Avalonia.exe` is still `2026-12-03T14:24:17.4509339-05:00`, length 222720. File count is still 331.
- `%LocalAppData%\MSCC-AV` does not exist. The newest file under `%LocalAppData%\MSCC-Avalonia` is `server\logs\ms-sdr.log` at `2026-12-09T12:48:13`. This order did not run the client, so it did not write that folder.

## Not changed

- `source/client/Avalonia.aip` was not edited, staged, or committed.
- `source/client/kit-versions.md` was not edited. `kit=R12-02-0` and `gui=1.8.0` are unchanged. `<Version>` in the csproj is still 1.8.0. Debian `Version:` is still `1.8.0-3`. No server `version.h` was edited.
- No Windows server was rebuilt. No `.deb` was built. `stage-mscc-av-installer.ps1` was not run. `-SyncAip` was not passed.
- `Add-MsccFirewall.ps1`, `Import-FromMsccNet9.ps1`, and `make_checklist_docx.py` were not run. The script's output path string now says `MSCC-AV-Control-Checklist.docx`. The docx on disk was not moved. The `Avalonia Migration` folder in that path was left.
- No push, pull, merge, or rebase. No GitHub release.

## Left for later

Not edited, as the order said: `source/client/KEYER-MEMORY-*.md`, `source/servers-windows/mscc-remote-audio/*.md`, `source/servers-windows/CLAUDE.md`, `source/servers-windows/PHASE-A-WINDOWS-SERVER-RECONCILE.md`, `source/servers-rpi/CLAUDE.md`, `source/servers-rpi/PI-LOCAL-WSJTX-2026-09-16.md`, `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md`, `source/servers-linux/README.md`, `MSCC-POLISH-AND-FACTORY-PLAN.md`, `factory/README.md`, `docs/NOT-IN-GIT-COPY-LIST.md`, `.mscc-coord/BACKLOG.md`, `.mscc-coord/COMMANDS.yaml*`, `.mscc-coord/briefs/`, `.mscc-coord/NOTE-FOR-*`, `releases/windows-legacy-wpf/*`.

`releases/R12-03-0-NOTES.md` was not edited. It is the note for a kit that already shipped.

## Stew's steps after this order (printable)

Work one machine at a time. Build does none of these.

- [ ] Close MSCC and the three servers before Build starts (the deploy refuses while a program runs from `C:\mscc-av`).
- [ ] Build runs this brief. Commit only. No push.
- [ ] Review the report. Push the cmd-135 commits.
- [ ] Rebuild the three Windows servers in Visual Studio (configuration MFC, platform Win32): `ms-sdr-MKII`, `SDRcore-recv`, `SDRcore-trans`. Copy the exes to `source\servers-windows\output\`. Decide the server version numbers yourself (this order changed none).
- [ ] Tell Build Commander the servers are rebuilt. A short order re-runs `deploy-to-working-folder.ps1 -NoShortcut` without the pre-rename switch, so `C:\mscc-av` gets the new servers.
- [ ] Edit `Avalonia.aip` by hand (table in the brief). Compile it. Output goes to `testing\windows\mscc-av-<kit>-install.exe`.
- [ ] Test the installer on NEW-HP or another PC, not Shack:
      - [ ] Installs to `C:\mscc-av`. Desktop and Start Menu shortcuts say MSCC-AV. The exe is `MSCC-AV.exe`.
      - [ ] Title bar reads `MSCC-AV   ·   MSCC: 1.8.0 ...`.
      - [ ] With an old `%LocalAppData%\MSCC-Avalonia` present, the first start copies it to `%LocalAppData%\MSCC-AV` and the old folder is still there. The log line says how many files.
      - [ ] The servers write into `%LocalAppData%\MSCC-AV\server`.
