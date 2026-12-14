# cmd-131 -- Windows meter relay on by default, Avalonia meter box removed, FM button grayed out (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes.
> - No GitHub release. Do not run `stage-avalonia-installer.ps1`. Do not run Actual Installer. Stew compiles `Avalonia.aip` himself.
> - **Do not start or run** `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, Avalonia, WPF, or Connect. Shack is the radio PC. Building and publishing are allowed. Running is not.
> - **Stew closes MSCC and all three servers before this order starts.** Step 13 refuses to deploy while any program runs from `C:\mscc-avalonia`. If it refuses, stop and say so. Do not kill any process.
> - **One exception to the "never touch `C:\mscc-avalonia`" rule:** step 13 deploys to `C:\mscc-avalonia` with `deploy-to-working-folder.ps1 -NoShortcut`, and nothing else writes there. This order is the later order that `MSCC-WHERE-THINGS-LIVE.md` asks for.
> - Never run `Initialize.bat`. Never touch `C:\mscc-net9` or any real `%LocalAppData%` folder (including `%LocalAppData%\MSCC-Avalonia`).
> - **Do not edit** the WPF client (`archive/wpf/`), the Pi tree, the Ubuntu tree, `Protocol/Opcodes.cs`, `usbavrcmd.h`, `SDRcore-recv`, `SDRcore-trans`, or any `.vcxproj`. Do not touch Ron's repo `w4mmp-ron/mscc-station`.
> - **No new protocol commands.** Every opcode used here already exists.
> - **Versions.** Windows ms-sdr goes **3.219 to 3.220** (this order says so; step 1). The Avalonia app stays **1.8.0**. The kit stays **R12-02-0**. recv stays 3.158 and trans stays 3.162. Do not edit the `.csproj` `<Version>`.
> - Never commit `bin/`, `obj/`, `publish/`, `source/servers-windows/output/`, `installer-stage/`, exes, or kits.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`).
> - Do **not** build `recv`, `trans`, or `mscc-init`. Only ms-sdr changes. Build ms-sdr **once** (step 3).
> - Stop after step 14. Write the report, commit, and reply with only the commit hash and report path.

## What this is

Today the Avalonia client has a Settings box "SWR METER" (enable box, UDP port, HF IP, LF IP). It saves the first meter IP it hears, and it drops relayed readings from any other IP. A stale IP in that box is why the remote client stopped seeing the meter on 2026-12-03.

The Pi server (ms-sdr 3.227) already works without any of that. It listens on UDP 6999, takes readings from any meter when no IP is set, keeps two meters apart (HF and LF) when `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` are set, and relays to the client by default (`SWR_METER_TO_GUI` default 1).

This order does three things:
1. **Part A (steps 1-4):** the Windows ms-sdr gets the same meter behavior as the Pi 3.227. It becomes 3.220.
2. **Part B (steps 5-8):** the Avalonia client loses the meter box, the meter IP filter, the auto-fill, and its own meter listener. Readings always come through the server. The meter is set up on the meter itself: its UDP target is the network's broadcast address (for example 192.168.1.255) or the host's own IP, port 6999.
3. **Part C (step 9):** the FM mode button is grayed out. FM cannot be entered from the client.

Then step 10 compiles the client, step 11 commits it, step 12 publishes, step 13 deploys, step 14 writes the report.

The Avalonia client is still 1.8.0. Ron's WPF client is not touched. WPF still shows its own FM button (`archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/MainWindow.xaml` line 2527). Note that in the report. Do not edit it.

## Decisions already made (do not change)

- **The client no longer listens to the meter itself.** The server (Windows, Ubuntu, Pi) owns UDP 6999 and relays to the client. This is also true when the client and server run on the same PC. `SwrMeterService` stays in `MSCC.Core` as unused code; do not delete it in this order.
- **RESET always goes through the server** (`SendSwrMeterResetAsync`, opcode 0x2E). The client no longer sends an HTTP reset to the meter.
- **`WindowsSwrIniSync` and `LinuxSwrIniSync` stay.** They are called with no IP (`Apply(null)`), only when this client launches the servers. That writes `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=;` into the server `mscc.ini`. This clears the stale `SWR_METER_IP=` value that older clients wrote, and it keeps the relay on if an old server (default 0) is launched. The two-meter keys `SWR_METER_IP_HF=` and `SWR_METER_IP_LF=` are not touched by this code (verified: `SwrIniText.cs` lines 40-49 skip every longer `SWR_METER_` key).
- **Old client settings keys** `SWR_ENABLE`, `SWR_UDP_PORT`, `SWR_HF_IP`, `SWR_LF_IP` are ignored on load (the settings reader is a plain `switch` with no `default`, `ClientSettingsStore.cs` line 593). They are no longer written. A client settings file that still has them loads without any error.
- **FM fallback mode** when something asks for FM: LSB below 10 MHz, USB at 10 MHz and above (`DefaultModeForFrequency`, `MainViewModel.cs` line 10370). If the server itself reports FM, the client shows what the server reports and does not fight it.

## Pre-check

1. `git status` must be clean. `git log -1 --oneline` must show `738694c` or a later commit Stew accepted. Record both. **STOP** if the tree has any other change.
2. `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe` must exist. `dotnet --list-sdks` must list a 9.x SDK. **STOP** if either is missing.
3. `Get-Process` must show no `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, or `MSCC.Avalonia`. **STOP** if any is running.
4. `source\servers-windows\ms-sdr-MKII\source\version.h` must say `VERSION_MINOR 219` at line 11. **STOP** if it does not.
5. `source\client\build\publish-win-x64.ps1` and `source\client\build\deploy-to-working-folder.ps1` must exist. **STOP** if either is missing.

## Part A -- Windows ms-sdr 3.220

File: `source/servers-windows/ms-sdr-MKII/source/swr_wifi_meter.c` (833 lines now).
Reference: `source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c` (Pi 3.227, 1018 lines). Read only. Do not edit the Pi file.
Only this one `.c` file changes, plus `version.h`. The other meter code (`extern.h`, `main.c`, `main-controller.c`) is already the same on Windows. No header change is needed.

### 1. Version

Edit `source/servers-windows/ms-sdr-MKII/source/version.h` line 11: `VERSION_MINOR 219` becomes `VERSION_MINOR 220`. This is a hand edit. Step 3 turns the auto-increment off, so the build does not bump it again.

### 2. Port the Pi 3.227 meter code into the Windows file

Work from the bottom of the file up so the Windows line numbers below stay valid. Windows line numbers are for the file as it is now. Pi line numbers are for the Pi file.

| # | Windows lines | Change | Pi lines to copy from |
|---|---|---|---|
| 1 | 823 (comment) | Change the comment to `/* SWR_METER_TO_GUI=0 -> ingest/log only (default 1: push 0x0B/0x0C/0x0D to client, 3.227) */`. | 1008 |
| 2 | after 800 (end of the `SWR_METER_IP=` block, before `SWR_METER_TIMEOUT=`) | Insert the two calls `swr_wifi_parse_str(record, "SWR_METER_IP_HF=", ...)` and `swr_wifi_parse_str(record, "SWR_METER_IP_LF=", ...)` with the 3.227 comment. | 983-986 |
| 3 | before 747 (`void Parse_swr_wifi_record`) | Insert the function `swr_wifi_parse_str()`. | 902-927 |
| 4 | after 727, before the `Starting Swr_wifi_meter thread` log at 729 (inside `Start_swr_wifi_meter_thread`) | Insert the name-lookup start block (`if (swr_wifi_any_name()) { ... pthread_create(... swr_wifi_resolver_thread ...) } else { swr_wifi_resolve_all(); }`). | 869-883 |
| 5 | 565-569 | Replace the `Optional fixed IP filter` block with `if (!swr_wifi_take(src_ip)) continue;` and the 3.227 comment. | 707-709 |
| 6 | after 558 (after `now_ms = ...`, before `if (n > 0) {`) | Insert the band-switch block (`side = swr_wifi_two_meters() ? ... last_side = side; }`). | 676-701 |
| 7 | 529 (declarations, after `struct timespec ts;`) | Add `int side, last_side = -1;   /* 0 = one meter, 1 = HF meter active, 2 = LF meter active */`. | 643 |
| 8 | 534-541 (the `STARTED` log) | Use the Pi text with `hf=%s lf=%s` and the two extra arguments. | 647-657 |
| 9 | 404-412 (`Swr_wifi_client_reset`) | Add `char ip[64];`, call `swr_wifi_ip(ip, sizeof(ip));` before the log, and log `ip[0] ? ip : "unknown"`. | 546-554 |
| 10 | 388-389 (`swr_wifi_reset_thread`) | Replace the `snprintf(ip, ..., learned ? ... : meter_ip)` with `swr_wifi_ip(ip, sizeof(ip));`. | 531 |
| 11 | 364-370 (`Swr_wifi_request_reset`) | Delete the function (the Pi deleted it; nothing calls it). Leave the `extern` line in `extern.h` alone. | (removed on Pi) |
| 12 | 350-356 (`Swr_wifi_tune`) | Add `char ip[64];`, call `swr_wifi_ip(ip, sizeof(ip));` first, and test `!ip[0]` instead of `!swr_wifi_ip()[0]`. | 500-507 |
| 13 | 329 (`swr_wifi_send_tune`) | Replace `snprintf(ip, sizeof(ip), "%s", swr_wifi_ip());` with `swr_wifi_ip(ip, sizeof(ip));`. | 478 |
| 14 | 317-320 (`swr_wifi_ip`) | Replace with the Pi version: `static void swr_wifi_ip(char *out, size_t n)` and its comment. | 462-469 |
| 15 | 190-198 (`swr_wifi_send_fault`) | Replace `const char *ip = ...` (line 194) with `char ip[64];`, and after the `G_Remote_GUI_Attached` return add the `if (G_swr_wifi_learned_ip[0]) snprintf(...); else swr_wifi_cfg_num(ip, sizeof(ip));` lines. | 335-342 |
| 16 | after 70 (`static int G_swr_wifi_sock = -1;`) | Insert the whole 3.227 block, from the comment `/* ---- 3.227 (Ron 2026-12-01): two meters, one for HF and one for LF ----` through the end of `swr_wifi_cfg_num()`. | 53-211 |
| 17 | 55-56 | Replace with the Pi comment and `uint8_t G_swr_wifi_to_gui = 1;`. | 35-37 |
| 18 | 8-11 (header comment) | Keep the Windows text. Add one line under it: ` * 3.220 (Stew 2026-12-03): two meters (HF/LF) and relay to the client on by default, ported from Pi 3.227.` | none |

Windows-only edit (the Pi file calls `usleep`; the Windows build has no `usleep`): in the copied `swr_wifi_resolver_thread()` (Pi lines 170-171), write the wait loop as

```c
        for (waited = 0; waited < SWR_WIFI_RESOLVE_MS && G_all_threads_run; waited += 200)
#ifdef _WIN32
            Sleep(200);
#else
            usleep(200000);
#endif
```

**Keep these Windows lines as they are** (do not copy the Pi version over them):
- the `_WIN32` shim at lines 24-40 (`Set_Thread_Name`, `clock_gettime`)
- the `WSAStartup` block, the `socket FAILED: WSA error` text, and the `#else` `DWORD tv_ms = 200` receive-timeout block, all inside `swr_wifi_bind` (lines 429-506)
- the `closesocket` call at line 706
- the Windows wording of the comment at lines 691-692

**Check.** After the edits, run `git diff --no-index --ignore-space-at-eol source\servers-rpi\ms-sdr-linux\source\swr_wifi_meter.c source\servers-windows\ms-sdr-MKII\source\swr_wifi_meter.c`. The only differences left must be: the header comment (item 18), the `_WIN32` shim, the `WSAStartup` / WSA error / `DWORD tv_ms` blocks in `swr_wifi_bind`, the `closesocket` line, the `Sleep(200)` block, and the comment wording near the "meter offline" line. **STOP** and report if any other difference is left.

### 3. Build ms-sdr once

From the repo root:

```
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild source\servers-windows\ms-sdr-MKII\ms-sdr-MKII.sln /p:Configuration=MFC /p:Platform=Win32 /p:PreBuildEventUseInBuild=false /m
```

`PreBuildEventUseInBuild=false` turns off the version auto-increment (reorg-05 used the same switch). Configuration is `MFC`, platform `Win32`. Do not use x64 or Release. Output goes to `source\servers-windows\output\` (git-ignored). **STOP** if the build has any error. The old conversion warnings are expected. Report any warning that points into `swr_wifi_meter.c`.

If the build fails and you fix the source, run the same command again. Do not run any other MSBuild.

### 4. Check the built exe, update the version docs, commit

Do not run the exe. Check:
- `source\servers-windows\ms-sdr-MKII\source\version.h` still says `VERSION_MINOR 220` (`git diff` shows only 219 to 220).
- `findstr /C:"MSCC-VERSION ms-sdr 3.220" source\servers-windows\output\ms-sdr-MKII.exe` finds the tag.
- The exe contains `MSCC-Avalonia/server` and does not contain `MSCC-NET9` (the deploy script also checks this in step 13).
- Record the exe's size and last-write time (Stew's time zone).

Version docs (change only the Windows ms-sdr number):
- `source/client/kit-versions.md` `windows-servers=` line: set it to `no VERSIONINFO; source/servers-windows/output/; ms-sdr 3.220; ms-sdr-MKII.exe <last-write time from above>; mscc-recv.exe 2026-12-02 14:59:16; Mscc-trans.exe 2026-12-02 14:59:25`. Change nothing else in that file (`kit=` and `gui=` stay).
- `CLAUDE.md` line 47 and `AGENTS.md` line 23: `219` becomes `220` (and `3.219` becomes `3.220`).
- `README.md` line 24 and `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` lines 7 and 29: `3.219` / `219` becomes `3.220` / `220`.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` "Later items" table (lines 133, 135, 136): in row 135 ("Catch the LF SWR meter up...") and row 136 ("Strip the Avalonia SWR settings") change the priority cell to `Done` (cmd-130, cmd-131). In row 133 ("Port the Pi 3.227 two-meter SWR work ...") change the priority cell to `Windows done (cmd-131). Ubuntu is cmd-132.`
- Do not edit `docs/manuals/`. Say in the report that `docs/manuals/MSCC-Software-Versions-Addendum.md` lines 25 and 29 still say Windows 3.219 and still describe the "no readings" gap.

**Commit 1** (stage `swr_wifi_meter.c`, `version.h`, and the doc files above): `Windows ms-sdr 3.220: meter relay to client on by default, HF/LF meters (port of Pi 3.227)`

## Part B -- Avalonia client: remove the meter box

Client source root: `source/client/src/`. Line numbers below are for the files as they are at HEAD `738694c`. Work from the bottom of each file up. Use the symbol names to find the lines if a number has moved.

### 5. MSCC.Core: remove the client-side meter IP filter

`source/client/src/MSCC.Core/Services/UdpRadioService.cs` (bottom to top):
1. Lines 2598-2606: delete `NoteIgnoredSwrMeter`.
2. Lines 2588-2596: delete `MeterIpMatchesFilter`.
3. Lines 2545-2586: delete `PublishFilteredFault`.
4. Lines 2509-2543: delete `TryHandleFilteredSwrMeter`.
5. **Keep** `PublishSwrReading` (line 2608). The path at line 2505 uses it.
6. Lines 2447-2448: delete the `if (!string.IsNullOrWhiteSpace(_swrMeterIpFilter)) return TryHandleFilteredSwrMeter(...)` lines.
7. Lines 1782-1786: add `or Opcodes.EXT_CMD_SET_SWR_FAULT` to the `quietExtendedSwr` pattern, so the 0x0F packets stop flooding the log. The line at 2495 already logs a 0x0F change once.
8. Lines 735-755 (`SetModeAsync`, FM backstop): after the line `string m = (mode ?? "").Trim().ToUpperInvariant().Replace('_', '-');` add

```csharp
        if (m == "FM")
        {
            DebugMonitor.MonitorTextBoxText(" Set mode FM refused: FM is not available in this release");
            return;
        }
```

9. Lines 164-187: delete the fields `_swrMeterIpFilter`, `_swrHoldFwd`, `_swrHoldRef`, `_swrHoldSwr`, `_swrHoldDirty`, `_swrIgnoredIps` (164-169) and the `SwrMeterIpFilter` property with its summary (171-187). Keep `_radioSwrMeterIp`, `RadioSwrMeterIp`, `_radioSwrMeterViaServer`, `RadioSwrMeterViaServer`.

`source/client/src/MSCC.Core/Services/IRadioService.cs`: delete lines 434-438 (the `SwrMeterIpFilter` summary and property). Leave `RadioSwrMeterIp` (430-432) and `RadioSwrMeterViaServer` (440-442).

### 6. Avalonia view-model: remove the box, the listener, the filter, and the auto-fill

`source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs` (edit bottom to top, in this order):

1. Line 10414: delete `try { _swrMeter.Dispose(); } catch { /* ignore */ }`.
2. Lines 10230-10247: in `OnDebugLogMessage`, delete the call `NoteOtherSwrMeter(message);` (line 10234), so the lambda keeps only `AppendLog(message, fromCore: true);`. Delete `NoteOtherSwrMeter` (10237-10247).
3. Lines 9351-9352 and 9359-9360: delete the two `if (_swrApplyReady) ApplySwrMeterSettings(...)` lines (one in `OnHostChanged`, one in `OnLaunchServersChanged`). Keep the other lines in both methods.
4. Lines 9245-9248: delete `SwrEnabled = ...`, `SwrUdpPort = ...`, `SwrHfIp = ...`, `SwrLfIp = ...` from the settings object.
5. Lines 9061-9070: delete the whole `_suppressSwrSettings = true; try { ... } finally { ... }` block.
6. Line 8528: delete `PushActiveSwrMeter();` in `OnIsGeminusRadioModelChanged`.
7. Lines 2756-2769 (`EnsureLocalServersAsync`, Linux launch): replace the block that starts `string meterName = ActiveSwrMeterIp();` and ends at `_swrMeterOffNoted = false;` with

```csharp
            var wrote = LinuxSwrIniSync.Apply(null);
            AppendLog(wrote.Message);
            if (wrote.SwrMeterOff)
                NoteSwrMeterOff();
            else if (wrote.Ok)
                _swrMeterOffNoted = false;
```

   Change the comment at lines 2752-2755 to say: "SWR_METER_TO_GUI=1 and an empty SWR_METER_IP only, and only when this client is about to launch the servers."
8. Lines 2479-2493 (the Connect method, just after `AppendLog($"Connect -> ...")`): delete the `ResolveActiveSwrAsync` call, the `_radio.SwrMeterIpFilter = ...` line, and the `_swrIniRelayNoted` block. Replace the comment at 2479-2482 with `// A Windows ms-sdr reads SWR_METER_TO_GUI / SWR_METER_IP at startup, so when this client launches the servers the ini is cleaned before StartAsync.` Just before `_radio = new UdpRadioService(...)` add

```csharp
            if (launchSubsystems && OperatingSystem.IsWindows())
                ClearWindowsSwrIniIp();
```

9. Lines 992-999 (`NoteSwrMeterOff`): keep it; delete the line `SwrStatusText = SwrMeterOffWarning;` (the box is gone).
10. Lines 974-990 (`WriteWindowsSwrIni`): replace the whole method with

```csharp
    /// <summary>Server launch only: SWR_METER_TO_GUI=1 and an empty SWR_METER_IP in the server mscc.ini.</summary>
    private void ClearWindowsSwrIniIp()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var wrote = WindowsSwrIniSync.Apply(null);
        AppendLog(wrote.Message);
        if (wrote.SwrMeterOff)
            NoteSwrMeterOff();
        else if (wrote.Ok)
            _swrMeterOffNoted = false;
    }
```

11. Lines 825-972: delete `PushActiveSwrMeter`, `SwrResetTarget`, `ResolveActiveSwrAsync`, `CompleteSwrLookupLaterAsync`, `PublishSwrOutcome`, `LogSwrLookup`, `LogSwrIniUnresolved`.
12. Lines 770-823 (`ResetSwrFaultAsync`): keep the PTT-off and `SetTransmitAsync(false)` lines at the top (777-783). Replace everything from `string ip = SwrResetTarget();` down to the end of the `if (!resetSent && !SwrServersOnThisPc()) { ... }` block (lines 785-818) with

```csharp
        if (_radio != null && IsConnected)
        {
            bool sent = await _radio.SendSwrMeterResetAsync().ConfigureAwait(true);
            AppendLog(sent
                ? "SWR RESET -> via ms-sdr (0x2E)"
                : "SWR RESET: 0x2E not sent");
        }
```

    Keep the last lines (`TryReleaseSwrFault();` and the `StatusText = SwrResetStatus` test). Change the summary above the method to: "RESET goes to the meter through ms-sdr (0x2E). The meter clears only with no RF, and only a confirmed clear releases TX."
13. Lines 758-768 (`UpdateShowExternalSwrFace`): drop the first argument `SwrEnabled`. In `Services/SwrMeterHostResolver.cs` change `SwrFaultPolicy.ShowFace` to drop the `settingsEnabled` parameter: `=> fromMsSdr && (faultShown || txRf || ptt || tune || txFromServer);` and fix its summary.
14. Lines 731-756 (`ClearSwrWhileMeterOff`): delete (only the removed Settings box called it).
15. Lines 605-610 (`ApplySwrReading`): delete the `// Auto IP into the active profile if empty` block. This is the auto-fill that saved the first reading's IP, the root cause of the stale IP.
16. Line 521: delete `OnSwrReading` (only the removed listener used it). **Keep** `OnRadioSwrMeterReported` (524).
17. Lines 424-519: delete the whole "SETTINGS -> SWR meter" region: `_swrEnabled`, `_swrUdpPortText`, `_swrHfIp`, `_swrLfIp`, `_swrUdpPort`, `_suppressSwrSettings`, `OnSwrEnabledChanged`, `OnSwrHfIpChanged`, `OnSwrLfIpChanged`, `ApplySwrListen`, `ActiveSwrMeterIp`, `SwrServersOnThisPc`, `ApplySwrMeterSettings`.
18. Lines 359-401 (fields): delete `_swrMeter`, `_swrHosts`, `_swrResolveGen`, `_swrActiveFilter`, `_swrLoggedLookup`, `_swrLoggedUnresolved`, `_swrApplyReady`, `_swrIniRelayNoted`, `_swrOtherMeterNoted`, and `_swrStatusText`. **Keep** `_swrMeterOffNoted`, the fault latch fields, and `SwrMeterOffWarning`.
19. Lines 216-220: delete the `// External SWR meter (UDP)` comment, `_swrMeter.ReadingReceived += OnSwrReading;`, `_swrMeter.StatusChanged += ...`, `_swrApplyReady = true;`, and `ApplySwrMeterSettings("startup");`.

`source/client/src/MSCC.Avalonia/Services/SwrMeterHostResolver.cs`: delete the `SwrMeterHostResolver` class (lines 1-153) and keep `SwrFaultPolicy` (155-194). Then `git mv` the file to `Services/SwrFaultPolicy.cs`.

Keep unchanged: `Services/SwrIniText.cs`, `WindowsSwrIniSync.cs`, `LinuxSwrIniSync.cs`, `MSCC.Core/Services/SwrMeterService.cs`, `SwrMeterReading.cs`.

### 7. Settings store: stop saving and ignore the old keys

`source/client/src/MSCC.Avalonia/Services/ClientSettingsStore.cs` (bottom to top):
1. Lines 893-905: delete the four `case` blocks `SWR_ENABLE`, `SWR_UDP_PORT`, `SWR_HF_IP`, `SWR_LF_IP`. The switch has no `default`, so these keys in an old settings file are skipped without any message. Put one comment line where they were: `// SWR_ENABLE, SWR_UDP_PORT, SWR_HF_IP, SWR_LF_IP: old keys, ignored (the server relays the meter).`
2. Lines 471-475: delete the `# External WiFi SWR meter` comment and the four `sb.AppendLine` lines. Keep `PAN_RESOLUTION` (476).
3. Lines 175-179: delete the comment and the four properties `SwrEnabled`, `SwrUdpPort`, `SwrHfIp`, `SwrLfIp`.

### 8. Settings tab: replace the box with one note

`source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`: replace lines 1772-1810 (the whole `<!-- External WiFi SWR meter ... -->` `<Border>`) with

```xml
                <!-- SWR meter: no client setting. The server relays the meter (cmd-131). -->
                <StackPanel Margin="0,12,0,0" Spacing="4">
                  <TextBlock Text="SWR METER" Classes="mscc-face-heading" FontSize="13"/>
                  <TextBlock Text="No setting here. Set the meter's UDP target to your network's broadcast address (for example 192.168.1.255) or to the PC that runs the servers, port 6999. The server passes the readings on to this client."
                             Foreground="{DynamicResource UiFaceMutedTextBrush}" FontSize="11" TextWrapping="Wrap"/>
                </StackPanel>
```

## Part C -- FM button grayed out

### 9. Gray out FM and keep FM from being entered

1. `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml` lines 1921-1924 (the `<Button Content="FM" ...>`; do this edit before step 8 if you work bottom to top): add `IsEnabled="False"` and `ToolTip.ShowOnDisabled="True"`, and replace the `ToolTip.Tip` text with `FM coming in a later release`. Keep the `Command`, `CommandParameter`, and `Classes.mscc-selected` lines. `ToolTip.ShowOnDisabled="True"` is already used at `MainWindow.axaml` lines 131 and 1587.
2. `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`: after `CanonicalMode` (ends line 8400) add

```csharp
    /// <summary>FM is not available in this release. A request for FM becomes the normal mode for that frequency.</summary>
    private string NoFm(string? mode, long hz)
        => CanonicalMode(mode) == "FM" ? DefaultModeForFrequency(hz) : (mode ?? "");
```

3. Use it at these places (all in `MainViewModel.cs`):
   - **Line 8130** (`SetModeAsync`; this covers the button, favorites recall at 5055, startup tune at 8662, band defaults at 8765, and CAT `SetModeDigit` at 3842-3846): after `string m = mode.Trim();` add `string wanted = m; m = NoFm(m, UseVfoA ? _frequencyHz : _vfoBFrequencyHz); if (m != wanted) AppendLog($"Mode {wanted} is not available in this release; using {m}");`.
   - **Line 8113** (`PushVfo`): `SetModeAsync(NoFm(mode, hz))`.
   - **Lines 5042 and 5045** (favorite recall, local part): `fav.Mode` becomes `NoFm(fav.Mode, fav.FrequencyHz)`.
   - **Lines 8600 and 8604** (`RetuneIfIllegalForRadioPersonalityAsync`): `mode` becomes `NoFm(mode, target)`.
   - **Line 8938** (VFO B restore from settings): `s.LastVfoBMode.Trim()` becomes `NoFm(s.LastVfoBMode.Trim(), _vfoBFrequencyHz)`.
4. Do **not** change the mode a server reports (lines 9711-9719, `ModeReported`). Do not touch the FM Power slider (`MainWindow.axaml` line 762), the Simplex checkbox (line 1926), or the `FmSimplex` setting.
5. Do not edit WPF.

## Compile and commit the client

### 10. Compile

```
dotnet build source\client\src\MSCC.Avalonia\MSCC.Avalonia.csproj -c Release
```

**STOP** on any error. Then search `source/client/src/` (not `obj`, not `bin`) for `SwrEnabled`, `SwrHfIp`, `SwrLfIp`, `SwrUdpPort`, `SwrMeterIpFilter`, `SwrMeterHostResolver`, `SwrStatusText`, `ApplySwrMeterSettings`, `SwrServersOnThisPc`, `_swrMeter\b`. The only hits allowed are inside `SwrMeterService.cs` and the old-key comment from step 7. Report any other hit. Report the warning count the build prints.

### 11. Commit the client

**Commit 2** (all client source from steps 5-9, including the `git mv`): `Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)`

## Part D -- publish, deploy, report

### 12. Publish

From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

**STOP** if it fails. Output is `source\client\publish\` (git-ignored). Do not commit it.

### 13. Deploy to the working folder

From `source\client`, check first, then deploy:

```
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

The target is the script default, `C:\mscc-avalonia`. The script reads the servers from `source\servers-windows\output\` (the ms-sdr 3.220 from step 3, plus the existing recv, trans, and DLLs). Do not pass `-Target`. Do not pass a servers path. If the script refuses (a program is running, or a server exe check fails), **stop**, report the exact message, and do not work around it.

After the deploy, `C:\mscc-avalonia\ms-sdr-MKII.exe` must carry `MSCC-VERSION ms-sdr 3.220` (`findstr`). Do not run it. Do not run Actual Installer. Stew compiles `source\client\Avalonia.aip` next.

### 14. Report

Write `.mscc-coord/cmd-131-report.md` with:
- the two commit hashes (Windows ms-sdr, Avalonia) and the report commit
- the step 2 check result (the remaining diff against the Pi file)
- the step 4 exe size, time (Stew's time zone), and tag
- the step 10 compile result, warning count, and grep result
- the step 9 line numbers as they were actually edited
- the publish and deploy results (the scripts' last lines; no IP except 192.168.x.x)
- that WPF still has its FM button (file and line)
- anything you did not do, and why
- the smoke checklist below, copied in

Commit the report as `cmd-131: report`. Reply in chat with only the commit hash and report path.

## Smoke checklist for Stew (after the command; FM is not tested except the button)

Before you start: close MSCC and the servers. Then compile `source\client\Avalonia.aip` in Actual Installer (or run `C:\mscc-avalonia` as it is for a first pass).

- [ ] Settings tab shows "SWR METER" with only the note. No checkbox, no port box, no IP boxes.
- [ ] The FM button is gray. Clicking it does nothing. Hovering shows "FM coming in a later release". LSB, USB, DIG-U, CW and AM still work.
- [ ] Windows host and Shack client on the same PC, meter set to the broadcast address (192.168.1.255) port 6999: FWD, REF and SWR show on the face during TX (TUN is fine).
- [ ] Same setup, TUN into a bad match: one SWR METER FAULT popup, red RESET on the face. RESET clears the fault (the reset goes through the server). TX works again.
- [ ] Windows host, remote client on another PC: the remote client shows the same meter readings. No IP is typed anywhere.
- [ ] Pi host, Shack client: still works as before.
- [ ] A client settings file that still has `SWR_HF_IP=` or `SWR_LF_IP=`: MSCC starts, shows the meter, and does not write those lines back.
- [ ] `%LocalAppData%\MSCC-Avalonia\server\mscc.ini` has `SWR_METER_TO_GUI=1;` and an empty `SWR_METER_IP=;` after a launch from the client. Any `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` lines you added are still there.
- [ ] The server log line `Swr_wifi_meter_main STARTED` shows `to_gui=1`.
- [ ] The client log no longer fills with `SWR meter (ms-sdr 0x0F)` lines.
- [ ] Optional, two meters: put `SWR_METER_IP_HF=hf-swr-meter.local;` and `SWR_METER_IP_LF=lf-swr-meter.local;` in the server `mscc.ini`, restart the servers, and switch between a Proficio band and an LF band. The server log says `band now LF` / `band now HF` and the face follows the right meter. (If a `.local` name does not resolve on Windows, use the meter's 192.168.x.x address instead.)