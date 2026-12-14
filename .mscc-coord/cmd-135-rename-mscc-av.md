# cmd-135 -- Rename the Avalonia client to MSCC-AV (every user-facing name) (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release. No upload to GitHub.
> - **Never edit, stage, or commit `source/client/Avalonia.aip`.** It is Stew's local file (it is in `.gitignore`). Stew edits it by hand in Actual Installer. The list of fields is at the end of this brief. You may read it. You never write it. Never pass `-SyncAip` to any script. Never run `stage-avalonia-installer.ps1`.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Shack is the radio PC.** Do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `MSCC.Avalonia.exe`, `MSCC-AV.exe`, WPF, or Connect. Building, publishing, and copying files are allowed. Running is not.
> - **Do not touch the real `%LocalAppData%`.** Do not run any script or exe that writes it (`Import-FromMsccNet9.ps1`, `Add-MsccFirewall.ps1`, `Initialize.bat`, or the client). Do not write or delete anything under `%LocalAppData%\MSCC-Avalonia`, `%LocalAppData%\MSCC-AV`, or `%LocalAppData%\MSCC-NET9`.
> - **Do not touch `C:\mscc-net9`.** **Do not touch `C:\mscc-avalonia`** (the old working folder). It stays in place, unchanged. The only folder this order writes outside the repo is `C:\mscc-av`, and only through `deploy-to-working-folder.ps1 -NoShortcut`.
> - **Do not touch `w4mmp-ron/mscc-station`** or any folder of Ron's. Do not edit `archive/`.
> - **No new protocol commands.** The app version stays **1.8.0** (`<Version>` in the csproj). **Do not bump the kit number** (`kit-versions.md` stays as it is). Do not bump any server, firmware, or package version. Do not edit the `Version:` line of the Linux control file.
> - **Do not rebuild the Windows servers.** This order edits their C source (three strings each) and stops there. Stew rebuilds them in Visual Studio. Do not rebuild or edit anything under `source/firmware/`.
> - **Do not build any `.deb`.** This order edits the Linux packaging source on Shack. Linux builds happen later on stew-HP and the Pi.
> - Never commit `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, exes, `.deb` files, or kits.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are. Version numbers that look like IPs are not IPs.
> - Do not touch history: `archive/`, `.mscc-coord/cmd-*.md` and `.mscc-coord/reorg-*`, past reports and notes, `releases/R12-03-0-NOTES.md`, `releases/*/CHANGELOG.md`, `source/servers-rpi/CLAUDE-history.md`, `docs/RON-*.md`.
> - **If a script refuses, a program is running from `C:\mscc-av`, or a step fails, STOP.** Report the exact message. Do not work around it. Do not kill any process.
> - Stop after the report step. Write the report, commit it, and reply in chat with only the commit hash and the report path.

## What this is

"Avalonia" is a trade name Multus does not own. The client is renamed **MSCC-AV**. The Avalonia UI framework stays as the dependency (NuGet packages, `using Avalonia...`, `AvaloniaProperty`, and so on). Internal code names stay: namespace `MSCC.Avalonia`, project folder `src/MSCC.Avalonia/`, `MSCC.Avalonia.csproj`, `MSCC.Avalonia.sln`, and the file name `Avalonia.aip`. Nobody sees those.

Everything the operator sees changes: the title bar, dialogs, the exe file name, the install folder, the installer file name, the shortcut names, the settings folder, the Linux package, menu entry, and launcher.

The Windows servers write `%LocalAppData%\MSCC-Avalonia\server`. The folder name is hardcoded in the three server C files. The client and the servers must use the same folder, so this order changes both and tells Stew to rebuild the servers (see Part C and the end checklist).

## Decisions already made (do not change)

| Item | Decision |
|---|---|
| Product name | `MSCC-AV` (with the hyphen, capital letters). |
| Windows exe | **Rename.** `<AssemblyName>` in the csproj becomes `MSCC-AV`. The exe is `MSCC-AV.exe`, the dll is `MSCC-AV.dll`. It is low risk: the only code that depends on the assembly name is two `avares://MSCC.Avalonia/...` resource URIs (the brushed-metal face texture and the band plan csv). Both are changed in this order. `RootNamespace`, namespaces, csproj name, and folder names stay `MSCC.Avalonia`. `app.manifest` `assemblyIdentity` stays as it is. |
| Windows install folder | `C:\mscc-av`. The old `C:\mscc-avalonia` stays on disk, untouched. |
| Windows installer name | `mscc-av-<kit>-install.exe`, for example `mscc-av-R12-04-0-install.exe`. The kit number is decided at release, not here. |
| Settings folder (Windows) | `%LocalAppData%\MSCC-AV` (client files), `%LocalAppData%\MSCC-AV\server` (server files). |
| Settings folder (Linux) | `~/.config/MSCC-AV/`. Client file `mscc-av.ini` (was `mscc-avalonia.ini`). Host ini copy `~/.config/MSCC-AV/host/`. |
| Linux package | `mscc-av`. Install `/opt/mscc-av`, launcher `/usr/bin/mscc-av`, binary `/opt/mscc-av/MSCC-AV`, menu name `MSCC-AV`. `Replaces`, `Conflicts`, `Provides` on `mscc-avalonia`. |
| Remote audio device names | `MSCC_Remote_RX` and `MSCC_Remote_TX` do **not** change. WSJT-X setups keep working. |
| Windows icon files | `Assets/mscc-avalonia.ico` keeps its file name (internal; the `.aip` points at it). Do not rename it. |
| Title bar | `MSCC-AV   ·   MSCC: {ClientVersionText}   Core: ...   FW: ...`. The `MSCC: 1.8.0` part (the app version, not the kit) stays. |
| `Avalonia.aip` file name | Stays. Renaming it is Stew's call later. |
| Seed flag file | `MSCC_AVALONIA_SEED_COMPLETE.flag` keeps its name (internal; the migration copies it, so a seeded folder stays seeded). |
| Kit number | Not bumped. `kit-versions.md` is not edited. |
| `releases/windows-avalonia/` | Renamed to `releases/windows-mscc-av/` (Part G). |

## Name map (use this for code, scripts, and docs)

| Old | New |
|---|---|
| `MSCC Avalonia` (product name) | `MSCC-AV` |
| `MSCC-Avalonia` (settings folder) | `MSCC-AV` |
| `mscc-avalonia` (package, launcher, paths, ini, WM class, service) | `mscc-av` |
| `MSCC.Avalonia.exe`, `MSCC.Avalonia.dll`, Linux binary `MSCC.Avalonia` | `MSCC-AV.exe`, `MSCC-AV.dll`, `MSCC-AV` |
| `C:\mscc-avalonia` | `C:\mscc-av` |
| `mscc-avalonia-<kit>-install` | `mscc-av-<kit>-install` |
| `MSCC Avalonia.lnk`, `MSCC Avalonia Folder` | `MSCC-AV.lnk`, `MSCC-AV Folder` |
| prose "the Avalonia client / GUI / UI / app" meaning our product | "MSCC-AV" |
| prose "built with Avalonia", "Avalonia UI framework", NuGet, `using Avalonia` | unchanged |

## Part A -- Client code (`source/client/src/`)

### A1. One place for the folder names

In `MSCC.Avalonia/Services/ClientSettingsStore.cs` add two public constants and use them everywhere below:

- `AppFolderName = "MSCC-AV"`
- `LegacyAppFolderName = "MSCC-Avalonia"`
- `SettingsFileName = "mscc-av.ini"`, `LegacySettingsFileName = "mscc-avalonia.ini"`

`StorePath` becomes `ConfigBase/MSCC-AV/mscc-av.ini`. `HostIniCopyDir` becomes `ConfigBase/MSCC-AV/host`. `SharedStorePath` (`ConfigBase/MSCC/mscc-avalonia.ini`) is the old mscc-ui file and keeps its literal name: it is a legacy source, not our name. Update the doc comments at lines 9-10, 224-225, 231, 241 to the new names.

### A2. Replace every folder literal (file : line)

All of these say `"MSCC-Avalonia"` and become the constant (`ClientSettingsStore.AppFolderName`):

- `Services/BandLastUsedStore.cs` : 8, 30; ini header text line 169 (`# MSCC Avalonia per-band last-used` -> `# MSCC-AV per-band last-used`)
- `Services/FavoritesStore.cs` : 8, 23; header text line 94
- `Services/ClientSettingsStore.cs` : 227, 233; header text line 339
- `Services/WindowsAudioConfig.cs` : 20, 32
- `Services/WindowsCommPortConfig.cs` : 19, 31
- `Skins/SkinFile.cs` : 14; header text line 503 (`# MSCC Avalonia skin`)
- `ViewModels/MainViewModel.cs` : 185, 2220 (the `%LocalAppData%\\MSCC-Avalonia\\server\\logs` message), 2508
- `ViewModels/WindowsHostSettingsViewModel.cs` : 26 (`FailedStatus` text)
- `Views/MainWindow.axaml` : 1724 (the TextBlock that names `%LocalAppData%\MSCC-Avalonia\server`)
- `MSCC.Core/Logging/DebugMonitor.cs` : 8 (comment), 38 (`"MSCC-Avalonia", "logs"`). `MSCC.Core` is shared, so use the literal `"MSCC-AV"` there (it cannot see the constant in the other project).

Windows server path, final form everywhere: `%LocalAppData%\MSCC-AV\server`.

### A3. Product name in text the operator sees

- `App.axaml.cs` : 31 (`Title = "MSCC Avalonia"`), 118-119 (dialog text and title), 135-136 (dialog text and title). Text becomes `MSCC-AV`.
- `ViewModels/MainViewModel.cs` : 206 (`AppendLog($"MSCC Avalonia {AppVersion}")`), 1287 (`WindowTitle`), 2123 (`Reinstall MSCC Avalonia.`).
- `MainViewModel.cs` : 2110, `Services/WindowsConfigSeeder.cs` : 43 and 149, `ViewModels/WindowsHostSettingsViewModel.cs` : 56 say `beside MSCC.Avalonia.exe`. They become `beside MSCC-AV.exe`.
- `Program.cs` : 19 `WmClass = "mscc-avalonia"` becomes `"mscc-av"` (the Linux `.desktop` file uses the same value).
- `Services/LocalServerLauncher.cs` : 155. Keep `"/opt/mscc-avalonia"` in the drop set and add `"/opt/mscc-av"` beside it.
- `MSCC.Avalonia.csproj` : 9 `<Description>` becomes `MSCC-AV -- CQ memory, Remote Audio, legacy external keyer`.

### A4. Exe and dll name

In `MSCC.Avalonia/MSCC.Avalonia.csproj` change `<AssemblyName>MSCC.Avalonia</AssemblyName>` to `<AssemblyName>MSCC-AV</AssemblyName>`. Leave `<RootNamespace>`, `<Version>1.8.0</Version>`, and `<ApplicationIcon>Assets\mscc-avalonia.ico</ApplicationIcon>` as they are.

Update the two resource URIs (the host part of an `avares://` URI is the assembly name):

- `MSCC.Avalonia/App.axaml` : 123 -> `avares://MSCC-AV/Assets/face-brushed.png`
- `MSCC.Avalonia/Services/BandPlanService.cs` : 14 -> `avares://MSCC-AV/Assets/bandplan-us.csv`

`git grep -n "avares://" -- source/client/src` must then show only `MSCC-AV` hosts. Window `Icon="/Assets/mscc-ui.png"` entries have no host and stay.

### A5. First-start copy of the old settings (the migration)

Add `Services/AppDataMigration.cs` (namespace `MSCC.Avalonia.Services`). Rules, all definite:

1. **Trigger.** It runs once per start, before anything reads or writes the new folders. Call it first in `ClientSettingsStore.Load()` and first in `App.OnFrameworkInitializationCompleted` (a static guard makes the second call a no-op). Windows base is `%LocalAppData%`. Linux base is `ClientSettingsStore.ConfigBase` (`$XDG_CONFIG_HOME` or `~/.config`).
2. **Condition.** It copies when the old folder `<base>/MSCC-Avalonia` exists, **and** the marker file `<base>/MSCC-AV/migrated-from-MSCC-Avalonia.txt` does not exist, **and** `<base>/MSCC-AV/mscc-av.ini` does not exist. (The Linux launcher creates `~/.config/MSCC-AV/host` before the app starts, so the test is the marker and the ini, not "the folder does not exist".)
3. **Copy, never move.** Copy the whole old tree into `<base>/MSCC-AV`, every subfolder included (`server`, `server\cal`, `skins`, `host`, `logs`). A file that already exists in the new folder is not overwritten. The old file `mscc-avalonia.ini` is written to the new folder as `mscc-av.ini`. All other file names stay as they are.
4. **Never delete or change the old folder.** Not on success, not on failure, not ever.
5. **On a copy error:** collect the file names, continue with the rest, and do not write the marker. The client starts normally. No dialog and no lockout. A warning goes into the setup warnings list (same place as the existing `WindowsHostSettingsViewModel` setup warnings) and into the log. The next start tries again.
6. **On success:** write the marker file with one line: the UTC time, the file count, and the old path. Log one line: `Copied N files from MSCC-Avalonia to MSCC-AV (old folder left in place).`
7. **Logging.** The log folder is inside the new folder, so keep results in a static pending list (the way `WindowsConfigSeeder.PendingLog` does) and append them to the log in `MainViewModel` startup, after `AppendLog($"MSCC-AV {AppVersion}")`.
8. It never throws. All I/O is in try/catch.

`Services/WindowsSettingsMigration.cs` (the MSCC-NET9 -> Avalonia copy) keeps working: its destination is now `%LocalAppData%\MSCC-AV`. Change its doc comments (`into the Avalonia folders`, `Avalonia/tools/Import-FromMsccNet9.ps1`) to MSCC-AV wording. The legacy folder names `MSCC-NET9` and `MSCC` stay (they name the previous install).

## Part B -- Windows host files and tools

- `windows-host/Start-MsccServers.bat` : 6, 23, 40, 283, 285. `C:\mscc-avalonia` -> `C:\mscc-av`, `%LOCALAPPDATA%\MSCC-Avalonia\server` -> `%LOCALAPPDATA%\MSCC-AV\server`.
- `windows-host/Start-MsccServers-README.txt` : 1, 4, 5, 25. Product name, `C:\mscc-av`, new server folder.
- `tools/Add-MsccFirewall.ps1` : 1, 2, 36, 43. Exe `MSCC-AV.exe`, display name `MSCC-AV <exe> (<folder>)`, `-Folder C:\mscc-av`. Do not run it.
- `tools/Import-FromMsccNet9.ps1` : 12, 13, 14, 20. Defaults point at `MSCC-AV\server` and `MSCC-AV`. In the `$blocked` process list add `MSCC-AV` and keep `MSCC.Avalonia`. Do not run it.
- `installer/settings-note.rtf` : 4, 5. `MSCC-AV` and `%LOCALAPPDATA%\\MSCC-AV`. Actual Installer shows this text, so keep the RTF structure exactly and change only the words.
- `installer/README.md` (16 hits). Rewrite the field names and example values to the new ones (they are the same values as the `.aip` list at the end). This file documents the `.aip`; it does not change the `.aip`.
- `make_checklist_docx.py` : 6 strings. Change the product name in the strings. Do not run it and do not touch `MSCC-Avalonia-Control-Checklist.docx`.

## Part C -- Windows servers (C source, no rebuild)

Only the folder string changes. Do not change `version.h`, any version string, or any logic. Do not touch `Release/bin` copies.

- `source/servers-windows/ms-sdr-MKII/source/main.c` : 204 (comment), 246 (`strcat(G_l_path, "/MSCC-Avalonia/server")` -> `"/MSCC-AV/server"`)
- `source/servers-windows/SDRcore-recv/sources/main.c` : 81 (comment), 123 (strcat), 311 (message text `MSCC-Avalonia server folder` -> `MSCC-AV server folder`)
- `source/servers-windows/SDRcore-trans/sources/main.c` : 446 (comment), 488 (strcat), 778 (message text)

After the edit `git grep -n "MSCC-Avalonia" -- source/servers-windows` shows no hit in these three files. Do not build them. Stew rebuilds them (end checklist). The exes in `source/servers-windows/output/` stay the old build until then.

## Part D -- Build scripts (`source/client/build/`)

### D1. `deploy-to-working-folder.ps1`

- Lines 2, 5, 9, 44: `C:\mscc-avalonia` -> `C:\mscc-av` (default `-Target`, live folder).
- Lines 43-54: add `C:\mscc-avalonia` to the banned list next to `C:\mscc-net9`. The script refuses any target equal to or under it, with the same kind of message.
- Lines 167, 278-283, 301, 505: `MSCC.Avalonia.exe` -> `MSCC-AV.exe`, `MSCC.Avalonia.dll` -> `MSCC-AV.dll`. Line 89 (`src\MSCC.Avalonia\MSCC.Avalonia.csproj`) stays.
- Lines 199-200 (the `.aip` checks): expected values become `SourceDir = C:\mscc-av` and `SetupFileName = mscc-av-<kit>-install` with `<kit>` read from `kit-versions.md`. A mismatch is a **warning** (`WARNING: Avalonia.aip still has <value>; Stew edits it by hand`), not a refusal, and not a `$missing` entry. The `mscc-station` check on line 187 stays a refusal.
- Line 272: replace the hardcoded `-ne "R12-02-0"` guard with a format check (`^R\d{2}-\d{2}-\d$`). Refuse only when the format is wrong. Do not change the kit number. Keep the `Version is not 1.8.0` guard.
- Lines 229-242 (`Test-AvaloniaServerExe`): accept an exe that contains `MSCC-AV/server`. An exe that contains only `MSCC-Avalonia/server` is refused with `server exe is the pre-rename build: rebuild it in Visual Studio`, unless the new switch `-AllowPreRenameServers` is given (then print a bold WARNING and continue). The `MSCC-NET9` refusal stays.
- Lines 486-487 (kit README and notes text): `MSCC-AV kit <kit>`, `Install this kit to C:\mscc-av.`
- Line 504: shortcut file `MSCC-AV.lnk`. (You pass `-NoShortcut`, so none is made.)

### D2. `stage-avalonia-installer.ps1` (edit only; never run it)

- Lines 43-44: this script never writes a live folder. Replace `C:\mscc-avalonia` on line 43 with `C:\mscc-av`, and add `C:\mscc-avalonia` as an extra banned entry.
- Lines 86-94 (`Test-AvaloniaServerExe`): same rule as D1.
- Lines 98, 101, 118: `MSCC.Avalonia.exe` -> `MSCC-AV.exe`. Line 425 (`src\MSCC.Avalonia\MSCC.Avalonia.csproj`) stays. Lines 193-195 and 333 (`mscc-avalonia.ico`) stay.
- Lines 258-259 and 490-494: `.aip` expected values become `C:\mscc-av` and `mscc-av-<kit>-install`. A mismatch is a warning, same as D1.
- Lines 439-440: kit guard becomes the format check. `$expectedSetup = "mscc-av-$kit-install"`.
- The `-SyncAip` code (lines 453-466) stays as written. Nobody runs it with that switch.
- Rename this script to `stage-mscc-av-installer.ps1` with `git mv`, and fix every reference to it (docs, `source/client/.gitignore` comment, `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`).

### D3. Linux deb builder

`git mv source/client/build/build-mscc-avalonia-deb.ps1 source/client/build/build-mscc-av-deb.ps1`, then edit it (31 hits):

- Lines 1, 2, 7, 8, 57, 107-119, 272-273: names and text (`mscc-av`, `MSCC-AV`, `~/.config/MSCC-AV/mscc-av.ini`).
- Line 40: `packaging/mscc-av`.
- Line 52 and 112 and 272: output `mscc-av_${Version}_${Arch}.deb`.
- Lines 65, 71-75: publish output binary is now `MSCC-AV` (csproj path stays `src/MSCC.Avalonia/MSCC.Avalonia.csproj`).
- Line 84: `opt/mscc-av`.
- Lines 89-100: icon sources `icons/mscc-av-256.png` and `icons/mscc-av-48.png`; installed icon name `mscc-av.png`.
- Line 104: `usr/share/doc/mscc-av`.
- Lines 153-156: the four executable entries use the new paths.
- Line 202: the tar mode fix-up list uses `usr/bin/mscc-av` and `opt/mscc-av/MSCC-AV`.

### D4. Publish scripts

`publish-win-x64.ps1` (lines 1, 10, 15), `publish-linux-x64.ps1` (1, 3, 11, 16, 24), `publish-linux-arm64.ps1` (1, 10, 15, 23). The `dotnet publish` project path stays. Change the comment text to `MSCC-AV` and the "Next:" hints to `build-mscc-av-deb.ps1`. The Windows publish output now holds `MSCC-AV.exe`.

### D5. `build/README.md`

Lines 5, 11, 12, 18 area: new script names, `C:\mscc-av`, "the old `C:\mscc-avalonia` stays on disk and is not used." Leave the sentence about the kit number as it is.

## Part E -- Linux packaging source (`source/client/packaging/`)

Use `git mv` for every rename so history follows.

| Old | New |
|---|---|
| `packaging/mscc-avalonia/` | `packaging/mscc-av/` |
| `usr/bin/mscc-avalonia` | `usr/bin/mscc-av` |
| `usr/lib/systemd/user/mscc-avalonia-remote-audio.service` | `usr/lib/systemd/user/mscc-av-remote-audio.service` |
| `usr/share/applications/mscc-avalonia.desktop` | `usr/share/applications/mscc-av.desktop` |
| `usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` | `usr/share/mscc-av/bin/mscc-av-remote-audio.sh` |
| `icons/mscc-avalonia-256.png`, `-48.png` | `icons/mscc-av-256.png`, `-48.png` |

Check `git ls-files -s` before and after: the executable mode (100755) of the launcher, the `.sh`, `postinst`, and `postrm` is unchanged.

Content edits:

- `DEBIAN/control`: `Package: mscc-av`. Add `Conflicts: mscc-avalonia`, `Replaces: mscc-avalonia`, `Provides: mscc-avalonia`. Keep `Version: 1.8.0-3` unchanged. Keep `Depends` and `Recommends: mscc`. Description lines: `MSCC-AV connect-only client for Multus / Proficio`, `Menu: MSCC-AV`, `Installs under /opt/mscc-av; launcher /usr/bin/mscc-av.`, `Client sticky settings: ~/.config/MSCC-AV/mscc-av.ini`.
- `DEBIAN/postinst`: every `mscc-avalonia` path and name becomes `mscc-av`; the binary is `/opt/mscc-av/MSCC-AV`; the `find` name list uses `MSCC-AV`. Before it enables the new unit it runs `systemctl --global disable mscc-avalonia-remote-audio.service >/dev/null 2>&1 || true` and removes `/etc/alsa/conf.d/99-mscc-avalonia-remote.conf` (clean-up of the old package). Echo lines say `mscc-av installed. Menu: MSCC -> MSCC-AV (or run: mscc-av)` and `... then open MSCC-AV.`
- `DEBIAN/postrm`: unit name `mscc-av-remote-audio.service`; also run the old-unit disable line. Keep the ALSA file removal for both names.
- `usr/bin/mscc-av`: `APPDIR=/opt/mscc-av`, `BIN=$APPDIR/MSCC-AV`, messages say `mscc-av` and `package mscc-av`, `DST="${XDG_CONFIG_HOME:-$HOME/.config}/MSCC-AV/host"`.
- `.service` file: `Description=MSCC-AV Remote Digital audio pair ...`, `Documentation` and `ExecStart` point at `/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`.
- `.desktop`: `Name=MSCC-AV`, `Comment=MSCC-AV client ...`, `Icon=mscc-av`, `Keywords=MSCC;SDR;Proficio;Multus;AV;radio;` (drop `Avalonia`), `StartupWMClass=mscc-av`.
- `mscc-av-remote-audio.sh`: header comments and `log`/`warn` prefixes say `mscc-av-remote-audio` and `MSCC-AV`. **The sink names `MSCC_Remote_RX` and `MSCC_Remote_TX` do not change.** Keep the line-ending style of the file as it is (LF).
- `source/client/.gitignore` lines 7-10: the three `!packaging/...` un-ignore lines use the new folder names, and the comment names `stage-mscc-av-installer.ps1`.

Do not build a deb.

## Part F -- Other source files that name the client package

- `source/servers-linux/helpers/mscc-status-report` : 582, `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-status-report` : line with `_V_PACKAGES`, `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-status-report` : same line. Change `("mscc", "mscc-avalonia")` to `("mscc", "mscc-av", "mscc-avalonia")` so both the new package and an old install report. Script text only. Do not rebuild or re-version the `mscc` server debs.
- `source/servers-rpi/mscc-deb/INSTALL-FOR-PI.md` : lines 15, 145, 150, 153, 386. Client package `mscc-av_<version>_arm64.deb`, menu `MSCC-AV`. Add one sentence: `Kits up to R12-03-0 ship this client as mscc-avalonia; installing mscc-av replaces it.`

## Part G -- Releases folder and docs

### G1. Folder rename

`git mv releases/windows-avalonia/README.md releases/windows-mscc-av/README.md` (create the folder). Then, with plain `Move-Item` (these files are untracked and ignored), move every other file in `releases\windows-avalonia\` into `releases\windows-mscc-av\`, then remove the empty old folder. The two installers there (`mscc-avalonia-R12-02-0-install.exe`, `mscc-avalonia-R12-03-0-install.exe`) keep their names. Do not `git add` any exe. Update `.gitignore` only if a pattern names `windows-avalonia` (`git grep -n "windows-avalonia" -- .gitignore source/client/.gitignore` first; today there is none). New README text: `Stew's current MSCC-AV Windows installer goes here. ... Current file: mscc-av-<kit>-install.exe (decided at release). Earlier kits in this folder are named mscc-avalonia-R12-0x-0-install.exe.`

### G2. Docs that name the client (rename only; other fixes are a later docs pass)

Apply the Name map. Where a doc names a published file that still has the old name (`mscc-avalonia_1.8.0-3_amd64.deb`, `mscc-avalonia-R12-03-0-install.exe`), keep that exact file name and add `(renamed mscc-av from the next kit)` once.

- `README.md` (root) : 3, 23, 56. Path `releases/windows-mscc-av/`.
- `CLAUDE.md` and `AGENTS.md` : product name in "Who owns what", Layout, Versions, and the rule `Avalonia Windows briefs end with ...` -> `MSCC-AV Windows briefs end with publish, then deploy, then Stew compiles Avalonia.aip.` Rule line `Never touch C:\mscc-net9, C:\mscc-avalonia, or the real %LocalAppData%` becomes `Never touch C:\mscc-net9, the retired C:\mscc-avalonia, or the real %LocalAppData%. C:\mscc-av is written only by deploy-to-working-folder.ps1 when an order says so.` Keep both files in step. Do not change the Versions numbers.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` : all 12 hits (section title, publish/deploy/stage/deb script names, `releases/windows-mscc-av/`, live folder table: `C:\mscc-av` is the working copy; `C:\mscc-avalonia` is the retired old folder). Do not rewrite the stale tables beyond the name.
- `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md` : product-name mentions only.
- `INSTALL-UBUNTU.md` : 4 hits (client package, build script name).
- `releases/README.md`, `releases/ubuntu-amd64/INSTALL.md`, `releases/ubuntu-amd64/README.md`, `releases/pi-arm64/INSTALL.md`, `releases/pi-arm64/README.md`, `testing/README.md`.
- `source/client/README.md` lines 1-85 and 118-129 (the product name, package, paths, settings path, script names). The old "Avalonia-Migration" section (line 87 on) is history: change only the product name where it names our client as a product; leave framework mentions.
- `source/client/TESTING.md`, `TEST-ON-PI.md`, `INSTALL-MSCC-UI.md`.

Leave for the later docs pass (list them in the report, do not edit): `source/client/KEYER-MEMORY-*.md`, `source/servers-windows/mscc-remote-audio/*.md`, `source/servers-windows/CLAUDE.md`, `source/servers-windows/PHASE-A-WINDOWS-SERVER-RECONCILE.md`, `source/servers-rpi/CLAUDE.md`, `source/servers-rpi/PI-LOCAL-WSJTX-2026-09-16.md`, `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md`, `source/servers-linux/README.md`, `MSCC-POLISH-AND-FACTORY-PLAN.md`, `factory/README.md`, `docs/NOT-IN-GIT-COPY-LIST.md`, `.mscc-coord/BACKLOG.md`, `.mscc-coord/COMMANDS.yaml*`, `.mscc-coord/briefs/`, `.mscc-coord/NOTE-FOR-*`, `releases/windows-legacy-wpf/*`.

## Pre-check

1. `git status` is clean. `git log -1 --oneline` is `9e57640 updated aip rule` or a later commit that Stew pushed. Record both. **STOP** if the tree has any other change. (`source/client/Avalonia.aip` is tracked and also in `.gitignore`. If it shows as modified, leave it and do not stage it. That is not a STOP.)
2. `git grep -n "cmd-135" -- .mscc-coord` shows only this brief. `.mscc-coord/cmd-135-report.md` does not exist yet.
3. `dotnet --list-sdks` lists a 9.x SDK. `source\client\build\publish-win-x64.ps1` and `deploy-to-working-folder.ps1` exist. `C:\mscc-av` does not exist yet (or is a previous `deploy` target with no program running from it). **STOP** if a 9.x SDK is missing.
4. `Get-Process` shows no `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, `MSCC.Avalonia`, or `MSCC-AV`. **STOP** if any runs.
5. Record `(Get-Item C:\mscc-avalonia\MSCC.Avalonia.exe).LastWriteTime` and the file count of `C:\mscc-avalonia`. You compare them at the end to prove the old folder did not change.
6. Record `kit=` and `gui=` from `source/client/kit-versions.md`. They stay as they are. Note in the report that `kit=` says R12-02-0 while R12-03-0 is already on GitHub (the cmd-134 brief was never run on this tree). Do not fix it here.

## Steps

1. Part A (code), then `dotnet build source\client\MSCC.Avalonia.sln -c Release`. The build must pass with no new warnings. **STOP** if it fails.
2. Part B, Part C, Part D, Part E, Part F, Part G, in that order.
3. Static checks (nothing is run). Write each result into the report:
   - `git grep -n -i -E "MSCC Avalonia|MSCC-Avalonia|mscc-avalonia|MSCC\.Avalonia\.exe|MSCC_AVALONIA" -- source/client source/servers-windows source/servers-linux source/servers-rpi/mscc-deb .mscc-coord/MSCC-WHERE-THINGS-LIVE.md README.md CLAUDE.md AGENTS.md releases testing INSTALL-UBUNTU.md` . Every remaining hit must be in this allowed list: the legacy-name constants in `AppDataMigration.cs` and `ClientSettingsStore.cs`, the `MSCC_AVALONIA_SEED_COMPLETE.flag` name, the `("mscc", "mscc-av", "mscc-avalonia")` tuples, the `Replaces/Conflicts/Provides/disable/rm` lines in the Linux packaging, the file names of already-published kits named in docs, `releases/*/CHANGELOG.md`, the files listed under "Leave for the later docs pass", and `source/client/Avalonia.aip` references by file name. List every hit that is not on the list and fix it.
   - `git grep -n "avares://" -- source/client/src` shows only `MSCC-AV` hosts.
   - `git ls-files -s source/client/packaging` shows modes `100755` on the launcher, `.sh`, `postinst`, `postrm`.
   - `git status --short` shows no `Avalonia.aip` line that you caused, and nothing under `publish/`, `bin/`, `obj/`, `testing/`, `releases/**/*.exe`.
4. Commit in these commits (stage by explicit path; one `git add -- <paths>` per commit):
   - `cmd-135: MSCC-AV client names, settings folder copy, exe name` (Part A and B)
   - `cmd-135: Windows servers use MSCC-AV server folder (source only, not rebuilt)` (Part C)
   - `cmd-135: build scripts and Linux packaging renamed to MSCC-AV` (Part D, E, F)
   - `cmd-135: releases folder and docs renamed to MSCC-AV` (Part G)
5. Publish, from `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

   **STOP** if it fails. Then check, without running anything:
   - `publish\win-x64-sc\MSCC-AV.exe` and `MSCC-AV.dll` exist. `MSCC.Avalonia.exe` and `MSCC.Avalonia.dll` do not exist in that folder.
   - In `publish\win-x64-sc\MSCC-AV.dll`, search the bytes for the UTF-16 text `avares://MSCC-AV/Assets/bandplan-us.csv` (found) and `avares://MSCC.Avalonia/` (not found). Print the PowerShell you used.
6. Deploy, from `source\client`. The servers in `source\servers-windows\output\` are the old build until Stew rebuilds them, so the deploy takes the pre-rename switch:

```
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut -AllowPreRenameServers
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut -AllowPreRenameServers
```

   The target is the script default, `C:\mscc-av`. Do not pass `-Target`. Expect the script to print the `.aip` warnings (Stew has not edited it yet) and the pre-rename server warning. If it refuses for any other reason, **STOP** and report the exact message.
   Verify and record, without running any exe:
   - `C:\mscc-av\MSCC-AV.exe` exists with today's timestamp. `C:\mscc-av\MSCC.Avalonia.exe` does not exist.
   - `C:\mscc-av` holds the three server exes, `init-files`, `factory`, the firmware folders, and `kit-versions.md`.
   - `C:\mscc-avalonia` is unchanged: same `MSCC.Avalonia.exe` `LastWriteTime` and same file count as in the pre-check.
   - `%LocalAppData%` was not written by anything you ran.
7. Report, commit, stop.

## Report

Write `.mscc-coord/cmd-135-report.md` with:

- the pre-check results (status, HEAD, kit and gui lines, the old-folder numbers)
- the list of files changed per commit, and the `git grep` residual list with the reason for each remaining hit
- the three renames of scripts and the packaging folder (old -> new)
- the migration: file name, where it is called, and how each rule in A5 is met
- the publish and deploy last lines (no IP except 192.168.x.x), and the verify results from steps 5 and 6
- confirmation that `Avalonia.aip`, `kit-versions.md`, every version number, and the control `Version:` line were not changed
- confirmation that no server was rebuilt and no deb was built
- anything you did not do, and why
- this brief's end checklist, copied in

Commit the report: `cmd-135: report`. Reply in chat with only the final commit hash and the report path.

## Stew's `Avalonia.aip` edits (by hand in Actual Installer -- Build never writes this file)

Open `source\client\Avalonia.aip` in Actual Installer and set these fields. The field names are the ones in the file today.

| Field (section [Setup]) | Today | New |
|---|---|---|
| `AppName` | `MSCC Avalonia` | `MSCC-AV` |
| `AppDescription` | `MSCC Avalonia` | `MSCC-AV` |
| `SetupFileName` | `mscc-avalonia-R12-03-0-install` | `mscc-av-<kit>-install` (kit decided at release) |
| `SourceDir` | `C:\mscc-avalonia` | `C:\mscc-av` |
| `InstallDir` | `<SystemDrive>\mscc-avalonia` | `<SystemDrive>\mscc-av` |
| `MainExe` | `<InstallDir>\MSCC.Avalonia.exe` | `<InstallDir>\MSCC-AV.exe` |
| `[Shortcuts]` entry 2 (Desktop) | `MSCC Avalonia Folder` | `MSCC-AV Folder` |
| `[Shortcuts]` entry 3 (Program group) | `MSCC Avalonia Folder` | `MSCC-AV Folder` |

Stays the same: `IconFile=src\MSCC.Avalonia\Assets\mscc-avalonia.ico` (repo path, unchanged), `Readme=installer\settings-note.rtf` (the text inside it is updated by this order), `GUID`, `ProgramGroup=<AppName>`, Start Menu and Desktop shortcut entries 0 and 1 (they follow `<AppName>`), `SourceDirFiles` and `SourceDirSize` (Actual Installer refreshes them), `AppVersion` (read from the exe).
Two things to decide: keep the `GUID` (the new installer then upgrades and replaces the old "MSCC Avalonia" entry in Add/Remove Programs) or give it a new GUID (both entries sit side by side). Renaming the file `Avalonia.aip` to something else is your call, not part of this order.

## Stew's steps after this order (printable)

Work one machine at a time. Build does none of these.

- [ ] Close MSCC and the three servers before Build starts (the deploy refuses while a program runs from `C:\mscc-av`).
- [ ] Build runs this brief. Commit only. No push.
- [ ] Review the report. Push the cmd-135 commits.
- [ ] Rebuild the three Windows servers in Visual Studio (configuration MFC, platform Win32): `ms-sdr-MKII`, `SDRcore-recv`, `SDRcore-trans`. Copy the exes to `source\servers-windows\output\`. Decide the server version numbers yourself (this order changed none).
- [ ] Tell Build Commander the servers are rebuilt. A short order re-runs `deploy-to-working-folder.ps1 -NoShortcut` without the pre-rename switch, so `C:\mscc-av` gets the new servers.
- [ ] Edit `Avalonia.aip` by hand (table above). Compile it. Output goes to `testing\windows\mscc-av-<kit>-install.exe`.
- [ ] Test the installer on NEW-HP or another PC, not Shack:
      - [ ] Installs to `C:\mscc-av`. Desktop and Start Menu shortcuts say MSCC-AV. The exe is `MSCC-AV.exe`.
      - [ ] Title bar reads `MSCC-AV   ·   MSCC: 1.8.0 ...`.
      - [ ] With an old `%LocalAppData%\MSCC-Avalonia` present, the first start copies it to `%LocalAppData%\MSCC-AV` and the old folder is still there. The log line says how many files.
      - [ ] The servers write into `%LocalAppData%\MSCC-AV\server`.
      - [ ] The brushed-metal face and the band plan still show (they load through the two `avares://` URIs).
- [ ] Linux, later, on stew-HP and the Pi: build the `mscc-av` debs (script `build-mscc-av-deb.ps1`), `pkexec apt install` on stew-HP, confirm `mscc-avalonia` is replaced and `~/.config/MSCC-AV` is filled from `~/.config/MSCC-Avalonia`.
- [ ] Kit number: `kit-versions.md` still says R12-02-0 while R12-03-0 is published. Set the next kit number at the next release.