# cmd-113 -- Avalonia on Windows (win-x64): build and run, Windows config, Settings audio and COM, local server launch

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/`. **Do not edit** `rpi/`, `Solidus/`, `installers/rpi/`, the WPF client or its Core (`mscc-ui/windows-work-tree/...`, read-only reference), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`** (public API only). No new radio protocol commands. **No firmware.** Never commit bin/obj/publish, screenshots, test `.skin` files, or `.mscc-coord/status/*`. Do not rewrite whole files: this clone has `core.autocrlf=true`, so keep each file's existing line endings and touch only the lines you change. Stew pushes. Ask Stew before any destructive git step.
>
> **Hardware safety (Shack is the radio PC).** During Build's pass **do not click Connect with Launch Servers on, and do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, or `Mscc-trans.exe`**. **Do not change or Apply any audio or COM selection against the real files in `%LocalAppData%\MSCC-NET9`.** Test saving only with the `MSCC_HOST_CONFIG_DIR` override in section 3. Stew runs the launch and connect tests on the radio.
>
> **Stop and report (do not work around):** the build needs a package that will not restore; OneDrive locks `bin`/`obj` (this clone is under OneDrive; if a build or copy fails with access denied, report it, do not move the repo); origin moved (`git fetch` shows behind).
>
> **Time box.** One implementation pass, then **one screenshot pass** on Shack at 1024x600: main window, SETTINGS (Windows card, in Steel and in Classic), Create Skin editor, one Export dialog. Screenshots go in `%TEMP%` and are deleted afterward. Select Steel and delete any test `.skin` file before you finish. No test windows, test projects, or scratch files in the repo.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack at `2a1329dc` (Avalonia 1.8.0, origin/main, ahead 0 / behind 0). Follows cmd-112 (Build `9287507f`).

## What I found on Shack (read-only)

| Item | Finding |
|---|---|
| .NET | SDKs 9.0.314 and 10.0.401. Runtimes 8.0.27, 9.0.16, 10.0.12 (Microsoft.WindowsDesktop.App too). |
| Avalonia target | `Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj`: `OutputType WinExe`, `TargetFramework net9.0`, **no RuntimeIdentifier**, `Version 1.8.0`, Avalonia 12.1.6 + `Avalonia.Desktop` (includes the Windows backend), `System.IO.Ports 9.0.0`, `app.manifest` (Windows 10). `MSCC.Core` is `net9.0`. No `-windows` TFM is needed and none is added. |
| Platform checks already in code | `ClientSettingsStore.ConfigBase` (Windows = `%LocalAppData%`), `BandLastUsedStore`, `FavoritesStore`, `LocalServerLauncher.IsExecutable`, `RemotePhonesLauncher` (Windows-only), `PortAudioNative` (Linux-only: returns no library on Windows). |
| Server launch today | `MainViewModel.EnsureLocalServersAsync` logs `Launch: Linux only` on Windows and `StopLocalServersAsync` returns. `ConnectAsync` always calls `_radio.StartAsync(launchSubsystems: false)`. `LocalServerLauncher` uses `/usr/local/bin/mscc*` and `/bin/sh` (Linux only). |
| mscc-init | Linux-only in Avalonia: the SETTINGS card `Radio host (mscc-init)` reads the launcher's copy in `MSCC-Avalonia\host` through `RemoteAudio/LinuxDigitalIni.cs`. On Windows the WPF client replaces mscc-init with Settings panels. |
| How WPF picks devices | `AudioDeviceConfig` (NAudio MME names, key = text before the first `(`, hides `Multus`/`Proficio` devices) writes `operator-speaker.ini`, `operator-microphone.ini`, `digital-speaker.ini`, `digital-microphone.ini`; `CommPortConfig` (`SerialPort.GetPortNames`) writes `comm-port.ini`. Both live in **`%LocalAppData%\MSCC-NET9\`**, the folder the servers read. Panels: `Controls/AudioSettingsPanel`, `Controls/CommPortSettingsPanel`; gate: `ConfigBootstrap.EvaluateLocalSetup`. |
| How WPF launches servers | `UdpRadioService.LaunchSubsystems()` starts `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe` (adopting a running copy) from `AppContext.BaseDirectory` (WPF is installed in `C:\mscc-net9`). **Avalonia's own `Avalonia/src/MSCC.Core` has the same method**; Avalonia just never asks for it. Core's `Stop` already kills what it launched. `MSCC-Remote.exe` (`ServerManager`) is the separate Start/Stop/Restart tool. |
| On Shack now | `C:\mscc-net9` holds the three server exes, `MSCC.Wpf.exe`, `MSCC-Remote.exe`. `%LocalAppData%\MSCC-NET9` holds the ini files (operator-speaker `Speakers`, operator-microphone `CABLE-A Output`, digital-speaker `CABLE Input`, digital-microphone `CABLE Output`, comm-port `COM6`, PIN=0). COM ports: COM1 COM4 COM6 COM16 COM7 COM17. No MSCC process is running. `%LocalAppData%\MSCC-Avalonia` does not exist yet. |

## Where Avalonia keeps files on Windows (exact; mostly already coded)

| What | Path (Shack: `C:\Users\n8vet\AppData\Local\...`) |
|---|---|
| Settings ini | `%LocalAppData%\MSCC-Avalonia\mscc-avalonia.ini` (`ClientSettingsStore.StorePath`) |
| Custom skins | `%LocalAppData%\MSCC-Avalonia\skins\<name>.skin` (`SkinFile.Folder`) |
| Log | `%LocalAppData%\MSCC-Avalonia\logs\mscc.log` |
| Favorites, last used | `%LocalAppData%\MSCC\mscc-favorites.ini`, `mscc-lastused.ini`, `mscc-lastused-vfob.ini` (existing Windows branch; unchanged) |
| Host files the servers read (Phase B writes five of them) | `%LocalAppData%\MSCC-NET9\` (shared with WPF) |

This is `%LocalAppData%` (Local), **not** `%APPDATA%` (Roaming). Those paths need **no code change**; the screenshot pass confirms the folder and ini appear.

## Phase A -- build and run on win-x64, connect like Linux

1. `dotnet build Avalonia\src\MSCC.Avalonia\MSCC.Avalonia.csproj -c Release --no-incremental`: 0 errors, no new warnings. Do not change `TargetFramework` or add RuntimeIdentifiers unless the build forces it (then stop and report).
2. Run `Avalonia\src\MSCC.Avalonia\bin\Release\net9.0\MSCC.Avalonia.exe`. The window opens, fits 1024x600, tabs and SETTINGS draw, skins switch live, Create Skin opens, Export and Import show the standard Windows file dialogs.
3. Make startup Windows-safe (only these edits, nothing else):
   - `MainViewModel`: skip `RefreshHostAudio()` on Windows (the Linux files do not exist there).
   - `MainViewModel.IsRemoteAudioAllowed` (~625): return `false` on Windows. Remote audio uses Linux-only PortAudio and a Linux PTY CAT port today, so on Windows the **Remote** button stays disabled. Add a string property `RemoteAudioTip` and bind the Remote button tooltip to it (`MainWindow.axaml` ~127): on Windows `Remote audio is not in the Windows build yet.`, otherwise the existing tooltip text unchanged.
4. New `Avalonia\publish-for-windows.ps1`, modeled on `publish-for-pi.ps1`: `dotnet publish src\MSCC.Avalonia\MSCC.Avalonia.csproj -c Release -r win-x64 --self-contained false -o "$Root\publish\win-x64"`, and a second run with `--self-contained true` to `publish\win-x64-sc`. `publish/` is already git-ignored. **No installer, no copy into `C:\mscc-net9`, and no post-build copy target** (unlike the WPF csproj).
5. Connect uses the same UDP client path as Linux (`UdpRadioService`, host and ports from the ini). No code change. Stew tests it against running servers.

## Phase B -- Windows-only SETTINGS "Audio and CAT" (WPF-style selections)

Copy the WPF behavior into Avalonia's own code (no reference to the WPF tree). New files:
- `Services/WindowsAudioConfig.cs` -- `ConfigDirectory` = `%LocalAppData%\MSCC-NET9` (see the override below); file names as above; `DeviceChoice { DisplayName, MatchKey }`; `GetOutputDevices()` / `GetInputDevices()` through **winmm P/Invoke** (`waveOutGetNumDevs`, `waveOutGetDevCapsW`, `waveInGetNumDevs`, `waveInGetDevCapsW`; the 32-character product name is exactly what NAudio's `WaveOut.GetCapabilities` returns, so the stored key equals what WPF writes); no NAudio package, no csproj change. Hide devices whose name contains `Multus` or `Proficio`. `ToMatchKey` (text before the first `(`, `TrimEnd`), `Load`, `Save`, `ReadIni` (strip trailing CR/LF), `WriteIni` (short name only, **no newline, one trailing space**), `FindBestIndex`, `SavedKeyMatchesDevice`: same logic as WPF `AudioDeviceConfig`. Mark the class `[SupportedOSPlatform("windows")]` and call it only behind `OperatingSystem.IsWindows()`.
- `Services/WindowsCommPortConfig.cs` -- same logic as WPF `CommPortConfig`: `comm-port.ini` single line `COMM_PORT_NAME=COMx,COMM_PORT_INDEX=n,BAUD_RATE_INDEX=n,PARITY_INDEX=n,DATA_BITS_INDEX=n,STOP_BITS_INDEX=n,PIN=n;` plus a newline; `BaudRates` {1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200}; `GetAvailablePorts()` (`SerialPort.GetPortNames`, normalized, natural COM sort, never throws); `Load` keeps the index fields it reads and `Save` writes them back unchanged; `NormalizePortName`.
- `ViewModels/WindowsHostSettingsViewModel.cs` -- device and port lists, selections, status text, `Refresh`, `Apply`, `EvaluateLocalSetup()`.

Wiring:
- `MainViewModel`: `public WindowsHostSettingsViewModel? WindowsHost` (created only on Windows) and `public bool ShowMsccInitCard => !OperatingSystem.IsWindows();`.
- `Views/MainWindow.axaml` SETTINGS: the existing `Radio host (mscc-init)` card gets `IsVisible="{Binding ShowMsccInitCard}"` and **nothing else changes** (Linux keeps mscc-init and its table; its comment is updated to say the Windows card follows). Directly below it add the Windows card (`IsVisible="{Binding WindowsHost, Converter={x:Static ObjectConverters.IsNotNull}}"`, DataContext `{Binding WindowsHost}`).

Windows card (same card look as the SKINS card; no Linux "Digital app" column):
- Heading `AUDIO AND CAT (WINDOWS)` (`mscc-face-heading`), **Refresh** and **Apply** (`mscc-bar`, 72x24) on the right. Muted 10 pt note: `Writes the files the servers read in %LocalAppData%\MSCC-NET9. Disconnect, then Connect to apply.`
- Grid `Auto,*`, labels 11 pt muted, one `ComboBox` per row (stretch, MaxWidth 360, Height 24, 11 pt): **Phones Out**, **Phones Mic**, **Digital Out**, **Digital In**, **COM port**, **Baud**; then `CheckBox` `PTT via serial pin (PIN=1)`.
- Combo colors from the skin (`UiValueBoxBrush`, `UiValueBoxBorderBrush`, `UiFaceTextBrush`); set the drop-down colors through the card `Resources` (`ComboBoxDropDownBackground`, item foreground) so the list is readable in Steel, Classic, Dark, Olive, and a custom skin. If one is unreadable, report it.
- Behavior as WPF: lists load on open and on Refresh. **Phones Out** is required and stays blank until chosen. The other three audio rows have `(none)` first. A saved key picks its device through `FindBestIndex`, otherwise the row stays blank (or `(none)`). A saved COM port that is not present is listed as `COM6 (not detected)` (stripped when saved). With no saved port the first listed port is shown. Changing any dropdown or the PIN box auto-saves a real selection; **Apply** saves all five files. Status line (`UiFaceTextBrush`, 11 pt): `Saved. Disconnect, then Connect to apply.` or `Save failed. Check %LocalAppData%\MSCC-NET9 permissions.`
- Setup line (`UiFaceWarnTextBrush`, 10 pt, hidden when empty), same rules as WPF `EvaluateLocalSetup`: **missing** if Phones Out is blank or matches no listed device; **warnings** for no COM port or a port not found, Phones Mic not set (`TX voice off`), Digital not set, and `mscc.ini` missing (`run the WPF MSCC once; it seeds %LocalAppData%\MSCC-NET9`). Avalonia does **not** seed that folder (see Later).
- **Test-only override:** if the environment variable `MSCC_HOST_CONFIG_DIR` is set and non-empty, both new config classes use that folder instead of `%LocalAppData%\MSCC-NET9`. Build tests saving with it pointed at `%TEMP%\mscc-host-test`, then deletes that folder. Unset in normal use.
- Fits 1024x600, no horizontal scroll (SETTINGS may scroll vertically as today).

## Phase C -- local server launch (matches WPF; simple, so it is in)

When running on Windows with **Launch Servers** checked and a local host (`IsLocalHost`):
1. `ConnectAsync` (~1932) skips `EnsureLocalServersAsync` on Windows and instead: runs `WindowsHost.EvaluateLocalSetup()`; if anything is **missing**, shows `MsccDialog.AlertAsync("Setup needed: <items>. Open SETTINGS.")`, sets `StatusText` to `Setup needed in SETTINGS.` and stops (nothing started). Then resolves the server folder (below), and calls `_radio.StartAsync(launchSubsystems: true)`. Core does the rest exactly as for WPF: waits for orphan backends, adopts a running copy, starts `Mscc-trans`, `mscc-recv`, `ms-sdr-MKII`, settles 2 s, and its `Stop` kills what it started on Disconnect or close. Set `_serversOurs = true` when it launched so the log says so. Linux keeps `launchSubsystems: false`.
2. `Avalonia/src/MSCC.Core/Services/UdpRadioService.cs` (~1507): add `public static string? ServerFolder { get; set; }` and use `ServerFolder ?? AppContext.BaseDirectory` in `LaunchSubsystems`. No other Core change. The WPF Core is untouched.
3. Server folder (new `Services/WindowsServerFolder.cs`): first `AppContext.BaseDirectory` if it holds `Mscc-trans.exe`, `mscc-recv.exe`, and one of `ms-sdr-MKII.exe` / `ms-sdr-proficio.exe` / `ms-sdr.exe`; else `C:\mscc-net9` if it holds the same; else none. None = `AlertAsync("ms-sdr, mscc-recv and Mscc-trans were not found beside MSCC.Avalonia.exe or in C:\mscc-net9.")` and the connect stops. Set `UdpRadioService.ServerFolder` to the result before `StartAsync`.
4. With Launch Servers **off**, Connect only connects (servers already running, e.g. by WPF, `Start-MsccServers.bat`, or `MSCC-Remote.exe`).
5. **Not matched here (next cmd):** Start / Stop / Restart server buttons (`MSCC-Remote.exe` role) and writing `PROFICIO-MKII` (`mscc.ini`). Avalonia still never writes `mscc.ini` (Ron, 2026-11-05); the existing log text already points at `Start-MsccServers.bat legacy|mkii`.

## Later (not this command)

- **Remote audio on Windows** (R-Phones / R-Digital): needs a Windows audio engine and a Win32 COM CAT port (WPF uses NAudio, `NativeComPort`, `MsccRemotePhones.exe`). The Remote button is disabled on Windows until then.
- Seeding `%LocalAppData%\MSCC-NET9` from `init-files` and pinning local backends to loopback (WPF `ConfigBootstrap`); Avalonia only warns.
- Windows installer and packaging, the `.ico`, and autostart. None in this cmd.
- Linux Settings: the `Radio host (mscc-init)` table and its 3-column app-end cells stay exactly as they are. The Windows card replaces them **only on Windows**.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved or non-coord files are dirty. Do not pull.
- [ ] Phase A: Release build clean (0 errors, no new warnings); app runs on win-x64; the Windows-safe edits in item 3; `publish-for-windows.ps1`.
- [ ] Phase B: `WindowsAudioConfig`, `WindowsCommPortConfig`, `WindowsHostSettingsViewModel`; Windows card; Linux card only gains `IsVisible`; `MSCC_HOST_CONFIG_DIR` override.
- [ ] Phase C: Windows branch in `ConnectAsync`, `UdpRadioService.ServerFolder`, `WindowsServerFolder`. **Not run** (code review and build only).
- [ ] Save test with `MSCC_HOST_CONFIG_DIR=%TEMP%\mscc-host-test`: the five files match the WPF format (`operator-speaker.ini` has a trailing space and no newline; `comm-port.ini` is one line ending in `;`). Delete the temp folder. The real `%LocalAppData%\MSCC-NET9` files are unchanged (compare timestamps).
- [ ] Screenshot pass at 1024x600 (SETTINGS Windows card in Steel and Classic, editor, one Export dialog), `%TEMP%` only, deleted afterward. Select Steel, delete test `.skin` files. No stray files in the repo; `git status` shows only the intended source files.
- [ ] No edit to `UiChromeTheme.cs`, WPF, `rpi/`, `Solidus/`, `installers/rpi/`, `Avalonia-Migration`. No version change (1.8.0).
- [ ] One commit: `Avalonia: Windows port (win-x64 run, Windows audio and COM settings, local server launch)`.
- [ ] Report: commit hash, files changed, exact paths where the ini and skins landed on Shack, the build SDK used, and which Linux-visible lines changed (only the `IsVisible` binding and the Remote tooltip).

## Stew's check (printable, on Shack unless noted)

- [ ] `MSCC.Avalonia.exe` starts. The window fits 1024x600. Skins, Create Skin, Export, Import, and Delete work.
- [ ] `C:\Users\n8vet\AppData\Local\MSCC-Avalonia\mscc-avalonia.ini` appears (and `skins\` after a Save As, `logs\mscc.log`). Not under Roaming.
- [ ] SETTINGS shows **AUDIO AND CAT (WINDOWS)** and **no** `Radio host (mscc-init)` card.
- [ ] The card loads what WPF has set: Phones Out `Speakers`, Phones Mic `CABLE-A Output`, Digital Out `CABLE Input`, Digital In `CABLE Output`, COM6, 9600, PTT pin off.
- [ ] Refresh re-scans. Pick a different COM port and a different Phones Mic, then put them back: the files in `%LocalAppData%\MSCC-NET9` change and WPF Settings shows the same values.
- [ ] A saved device that is unplugged shows blank or `(none)`; a missing COM port shows `COM6 (not detected)`. The setup line warns and never blocks except a missing Phones Out.
- [ ] The combos are readable in Steel, Classic, Dark, Olive, and a custom skin.
- [ ] The Remote button is disabled with the Windows tooltip.
- [ ] Launch Servers on, host 127.0.0.1, Connect: the three servers start from `C:\mscc-net9`, the client connects, and Disconnect stops them.
- [ ] Launch Servers off with servers started by WPF (or `Start-MsccServers.bat`): Connect only connects and leaves them running on Disconnect.
- [ ] Clearing Phones Out and pressing Connect with Launch on shows `Setup needed` and starts nothing.
- [ ] On stew-HP after the pull: Linux builds, and SETTINGS still shows `Radio host (mscc-init)` exactly as before.