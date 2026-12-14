# cmd-121b report (windows-shack)

Date: 2026-11-29. Host: windows-shack. Checkout: `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`.

Avalonia stays **1.8.0**. No push, no pull, no merge, no rebase, no installer, no GitHub Release. No new protocol command and no server change. Nothing was started, connected, or opened on Shack.

## Commit

`93b8dc8ea2371f8cffdf950bada6b6278feab40b`

Message:

```
Avalonia SWR fault: one non-blocking popup per latch, active meter only (SWR_METER_IP + client filter), clear on close/RESET only when the meter agrees
```

Parent: `c3b9765475418dc9601ce71070bc66f0581eb918` ("cmd-121b brief: Avalonia SWR fault, one non-blocking popup per latch, active meter only, RESET that clears").

6 files changed, 478 insertions, 64 deletions. `git add` of those six paths only. After the commit, `git status --short` was empty and `git diff --name-only` was empty.

**HEAD vs the brief.** The brief was written on top of `ed83a81a` (cmd-121 code `3b22a9f6` plus its report). At the start of this work `HEAD` was already `c3b97654` (the brief commit itself). `git rev-list --left-right --count origin/main...HEAD` was not refreshed with `git fetch`. On the local `origin/main` ref it was `0 5` before this code commit (behind 0, ahead 5) and `0 6` after it. Nothing was fetched, pulled, merged, or rebased. The code commit is on `c3b97654`. Not pushed.

## Files changed

`git show --name-only 93b8dc8ea2371f8cffdf950bada6b6278feab40b`:

- `Avalonia/src/MSCC.Avalonia/MsccDialog.cs`
- `Avalonia/src/MSCC.Avalonia/Services/WindowsSwrIniSync.cs`
- `Avalonia/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`
- `Avalonia/src/MSCC.Avalonia/Views/MainWindow.axaml` (the meter `Fault` binding only)
- `Avalonia/src/MSCC.Core/Services/IRadioService.cs`
- `Avalonia/src/MSCC.Core/Services/UdpRadioService.cs`

`MainWindow.axaml` diff is the one binding:

```
-                                    Fault="{Binding SwrFault}"
+                                    Fault="{Binding SwrFaultShown}"
```

Untouched, as required: `Controls/UiChromeTheme.cs`, `Protocol/Opcodes.cs`, the WPF client, `mscc-ui/` (no server change), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish and deploy scripts, the `.csproj` (no new packages; Avalonia `Version` is still `1.8.0`). `SwrMeterService.cs` and `SwrMeterReading.cs` were not edited. Stew's files were not staged: before the add, `git status --short` listed only the six paths above. `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, and `%LocalAppData%\MSCC-Avalonia` were not read or written. `C:\mscc-net9` was not touched. Tests used `%TEMP%\mscc-121b-test\` only. `DebugMonitor.Initialize` was pointed at `%TEMP%\mscc-121b-test\logs` before any drop log.

## Dialog dedupe

`OnServerErrorReported` (`MainViewModel.cs` 541–566). A text that starts with `SWR METER FAULT` and the meter off still sets `StatusText` to the existing ignored-fault warning and returns. With the meter on, if `_swrFaultDialogOpen` or `_swrFaultAnnounced` is set, there is no dialog: `StatusText` becomes the first line plus the SWR/FWD/REF line (`SwrFaultStatusLine`, 583–593) and the message is already logged. Otherwise both flags are set and `ShowSwrFaultDialogAsync` runs. Other server messages still call `MsccDialog.AlertAsync`.

```csharp
if (_swrFaultDialogOpen || _swrFaultAnnounced)
{
    StatusText = SwrFaultStatusLine(text);
    return;
}

_swrFaultDialogOpen = true;
_swrFaultAnnounced = true;
_ = ShowSwrFaultDialogAsync(text);
return;
```

`AlertNonModalAsync` (`MsccDialog.cs` 33–41) uses the same window as `AlertAsync` with `modal: false`. `ShowAsync` (156–168): an owned modal dialog still uses `ShowDialog`. A non-modal owned window uses `win.Show(owner)` and completes on `Closed`. Other dialogs keep the default `modal: true`.

`_swrFaultAnnounced` is cleared only in `ReleaseSwrFault` (688), which runs from a confirmed clear or from the dialog-close / RESET check when the meter agrees or has gone quiet. Closing the window sets `_swrFaultDialogOpen` false (579 and 597) and does not clear `_swrFaultAnnounced` by itself.

Force-RX is once per latch (`ApplySwrReading`, 624–646). The first fault while not latched sets the latch, turns PTT and TUN off, and calls `SetTransmitAsync(false)` once, then logs `SWR FAULT — forced RX / PTT off (reset meter when RF is low)`. A later fault while already latched does not call `SetTransmitAsync` again. It logs once: `SWR fault still latched — TX stays off (not sending PTT off again)`.

## Filter

`IRadioService.SwrMeterIpFilter` (`IRadioService.cs` 434–438): when set, a relayed WiFi meter packet whose source IP is not this address is dropped. Empty accepts every source. Client-side only. No new opcode.

`TryHandleExtendedSwrMeter` (`UdpRadioService.cs` 2447–2448) sends the packet to `TryHandleFilteredSwrMeter` when the filter is set. The unfiltered switch is unchanged and still publishes one reading with `SourceIp` null after a handled sub (2502–2506).

Filtered path (`2513–2585`): subs `0x0D` / `0x0B` / `0x0C` are held and not published. A `0x0F` whose IP is not the filter drops the held values and the `0x0F` (no publish). The first drop per IP logs exactly `SWR meter: ignoring meter {ip} (not the active LF/HF meter)` (`NoteIgnoredSwrMeter`, 2598–2605). A matching `0x0F` copies the held power into the reading and publishes once with that source IP.

Connect sets the filter from `ActiveSwrMeterIp()` on every OS (`MainViewModel.cs` 2302–2304). On Windows, when `SwrServersOnThisPc()` (launch or connect-only), `WindowsSwrIniSync.Apply` writes the three keys (2307–2315). Connect-only success logs exactly `SWR meter: mscc.ini updated; the server uses it at its next start.` The old "servers not launched by this client" line remains only when the servers are not on this PC.

`PushActiveSwrMeter` (810–820) runs on LF IP, HF IP, and radio-model change, and only after settings have finished loading (`_swrApplyReady`). It clears the two-meter note, sets the filter, and on Windows with servers on this PC writes the ini again.

`WindowsSwrIniSync.Apply(bool swrEnabled, string? meterIp, out string message)` (20–84) writes `SWR_METER`, then matches `SWR_METER_TO_GUI=` before `SWR_METER_IP=` before `SWR_METER=`. An empty IP writes `SWR_METER_IP=;`. Unchanged text is not rewritten. A missing file is not created.

The first ignored-meter log line sets the status once (`NoteOtherSwrMeter`, 9894–9902): `Two SWR meters are on. MSCC uses the LF meter only.` or `HF`, from `IsGeminusRadioModel`. No second interface event.

## Clear check

A report stores the fault bit and its UTC (`NoteSwrMeterReport`, 654–669). A fault zeros the streak. A fault=0 starts the streak on the first one and then increments it.

Confirmed clear (`IsSwrClearConfirmed`, 671–676) is all of: latest report is fault=0, at least 3 reports in a row (`SwrClearReports`), and the time from the first of that streak to the latest report is at least 3 seconds (`SwrClearSpan`). A single fault=0 does not clear. A burst of fault=0 readings inside one second does not clear.

```csharp
private bool IsSwrClearConfirmed()
    => !_swrMeterReportsFault
       && _swrClearStreak >= SwrClearReports
       && _swrClearStreakStartUtc != default
       && _swrMeterReportUtc - _swrClearStreakStartUtc >= SwrClearSpan;
```

`ReleaseSwrFault` (683–699) clears the latch, the TX inhibit, `_swrFaultAnnounced`, and `SwrFault`, then logs `SWR fault cleared -- TX re-enabled` only when something was actually held.

`OnSwrFaultDialogClosed` (595–601) and `ResetSwrFaultAsync` (804) both call `TryReleaseSwrFault` (702–716). Confirmed clear, or the meter offline (a report has been seen and 3 seconds have passed since it; "never reported" is not offline), releases the latch. If the meter still reports a fault, or the latch is still held, TX stays inhibited and `StatusText` is exactly `Reset the SWR meter`. That path does not open a dialog.

`ResetSwrFaultAsync` (759–807): PTT and TUN off, and `SetTransmitAsync(false)` when connected. If `ActiveSwrMeterIp()` is set and the servers are on this PC, HTTP `GET http://<active IP>/api?action=reset` via `_swrMeter.ResetFaultAsync`. If that fails, or there is no active IP, `CMD_SWR_METER_RESET` (`0x2E`) when connected. If still nothing was sent and the servers are not on this PC, the existing last-learned / relayed-IP HTTP path remains. After the send, the same check runs. While the meter still reports a fault, `StatusText` is `Reset the SWR meter`.

`SwrFaultShown` (408) is `SwrFault || _swrFaultLatched`. It is raised from `OnSwrFaultChanged` (410–414) and from `RaiseSwrFaultShown` (718–722) when the latch changes. The meter binding is `Fault="{Binding SwrFaultShown}"` (`MainWindow.axaml` line 206). `MeterCaption` uses the same flag so the face stays `SWR FAULT` for the whole latch.

## Throwaway tests

Not committed. Project: `%TEMP%\mscc-121b-test\check\`. `MSCC_HOST_CONFIG_DIR` pointed at `%TEMP%\mscc-121b-test\ini`. No `MainViewModel` or `UdpRadioService` constructor (both would touch logs or open a socket). No window. The dialog stand-in is the internal `AlertNonModalForTest` field, set by reflection. Packet IPs in the UDP replay are `x.x.x.96` and `x.x.x.99` (four bytes). The ini tests use the literal strings `x.x.x.96` and `x.x.x.99`.

`dotnet build` of that project, Release: 0 errors. Product warning in that build: the existing `CS0414` on `MainViewModel._suppressAlcCommand`. The test project itself reported `CA1416` on its direct `WindowsSwrIniSync.Apply` calls (the product call sites stay inside `OperatingSystem.IsWindows()`).

Output:

```
PASS ini (a) LF append SWR meter: wrote mscc.ini SWR_METER=1; SWR_METER_TO_GUI=1; SWR_METER_IP=x.x.x.96; prefix=True keys=True
PASS ini (b) no rewrite SWR meter: mscc.ini already SWR_METER=1; SWR_METER_TO_GUI=1; SWR_METER_IP=x.x.x.96; same=True
PASS ini (c) HF replace SWR meter: wrote mscc.ini SWR_METER=1; SWR_METER_TO_GUI=1; SWR_METER_IP=x.x.x.99; port=True ipLines=1
PASS ini (d) empty IP SWR meter: wrote mscc.ini SWR_METER=0; SWR_METER_TO_GUI=1; SWR_METER_IP=; empty=True
PASS ini (e) missing returned=False created=False message=SWR meter: mscc.ini does not exist; not created.
PASS filter keeps LF only readings=20 ignoreLogs=1 fwd0=0.60
PASS replay filter: one dialog, one force-RX, no clear dialogs=1 forceRx=1 announced=True inhibited=True clearedLogs=0
PASS 20 fault messages: one dialog, last status is message 20 dialogs=1 status=SWR METER FAULT SWR=4.19  FWD=0.6W  REF=0.3W
PASS status line on first drop status=Two SWR meters are on. MSCC uses the LF meter only.
PASS status line once status=Two SWR meters are on. MSCC uses the LF meter only.
PASS dialog closed while fault=1 inhibited=True announced=True status=Reset the SWR meter dialogs=1
PASS 3s of fault=0 clears heldAfter2=True released=True clearLog=True
PASS new fault after clear: one new dialog dialogs=2 announced=True forceRx=2
PASS replay no filter: one dialog, no confirmed clear newDialogs=1 messages=77 readings=160 announced=True forceRx=1 clearLogs=0
PASS RESET HTTP to active IP done=True hit=http://127.0.0.1:55519/api?action=reset status=Reset the SWR meter
ALL PASS
```

Exit code 0. What that covers:

- Filter = `x.x.x.96`, 20 seconds of HF fault=0 then LF fault=1: 20 readings, all LF, fault, forward 0.60 W, one ignore log for `x.x.x.99`. One dialog request, one force-RX log, no clear log, `_swrFaultAnnounced` stays true.
- The same 20 `SWR METER FAULT` messages: one dialog. Messages 2–20 update the status line. The last status is `SWR METER FAULT SWR=4.19  FWD=0.6W  REF=0.3W`.
- Dialog closed while fault=1: TX inhibited, announced stays true, `StatusText` is `Reset the SWR meter`, dialog count stays 1.
- fault=0 at t, t+1 s: still held. fault=0 at t+3 s: cleared, one log `SWR fault cleared -- TX re-enabled`, announced false. A new fault opens one new dialog (dialogs = 2) and one more force-RX.
- No filter: the unfiltered path publishes on every sub, so the replay is 160 readings and 77 fault-bearing readings. Each of those got a server-message call. Dedupe still opened one dialog. Timestamps were restamped to `UtcNow`, so the flap span is not 3 seconds and there is no confirmed clear. One force-RX.
- RESET with the active IP set to `127.0.0.1:<ephemeral>` and a local `HttpListener`: the GET is `http://127.0.0.1:55519/api?action=reset`. It does not contain `x.x.x.99`. Status stays `Reset the SWR meter` because the meter is still reporting a fault. `IsConnected` was left false, so `0x2E` and `SetTransmitAsync` were not sent on that path.

## Builds

`dotnet build Avalonia\MSCC.Avalonia.sln -c Release --no-incremental`: succeeded, 0 errors, 9 warnings, all pre-existing:

- `CS8602` `UdpRadioService.cs` 410, 469
- `CS8625` `UdpRadioTransport.cs` 292
- `CS0162` `UdpRadioService.cs` 1807, 1863, and 2405
- `CS0067` `AmpCurrentReported` (145), `AmpTempReported` (144)
- `CS0414` `MainViewModel._suppressAlcCommand` (71)

`CS0162` at line 2405 is the old unreachable line inside `if (VerboseSpectrumLogging)` on the extended-command handler. The filter edit moved that site. It is not a new warning and not code in the filter.

Linux-path: `dotnet build Avalonia\MSCC.Avalonia.sln -c Release -p:MsccWindowsAudio=false -o %TEMP%\mscc-121b-test\linux-out`. Succeeded, 0 errors. Warnings: `NETSDK1194` (solution `-o` is an SDK note) and the same `CS0414`. Output: `%TEMP%\mscc-121b-test\linux-out\MSCC.Avalonia.dll`.

`Avalonia\src\MSCC.Avalonia\MSCC.Avalonia.csproj` still has `<Version>1.8.0</Version>`. It was not edited.

## Publish and deploy

From `Avalonia\`:

`powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1`

Both publishes finished. Framework-dependent `publish\win-x64` and self-contained `publish\win-x64-sc`. The publish rebuild printed the same nine pre-existing warnings and 0 errors. No exe was run after that.

`powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1`

```
Deploy summary
Files copied: 235
Files removed: 0
Bytes freed: 0
Target size: 163425315
Exe version: 1.8.0.0
Exe timestamp: 2026-11-29 21:11:22
Server exe versions:
  Mscc-trans.exe (no VERSIONINFO resource) (259584 bytes)
  mscc-recv.exe (no VERSIONINFO resource) (252416 bytes)
  ms-sdr-MKII.exe (no VERSIONINFO resource) (388608 bytes)
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-avalonia
```

A later file read of `C:\mscc-avalonia\MSCC.Avalonia.exe`: length 222720, last write 2026-11-29 21:11:22, `FileVersion` 1.8.0.0, `ProductVersion` `1.8.0+93b8dc8ea2371f8cffdf950bada6b6278feab40b` (the assembly version property is still 1.8.0; the `+` suffix is the SDK source revision of this commit). A read-only process query found no process whose executable path starts with `C:\mscc-avalonia\`. The deploy did not refuse. No process was killed. `MSCC.Avalonia.exe` was not started. No Connect. No COM or audio. `Initialize.bat` and `Add-MsccFirewall.ps1` were not run.

Server byte sizes in the working folder are the same as before this deploy (Mscc-trans 259584, mscc-recv 252416, ms-sdr-MKII 388608).

## Confirmation

Nothing was started, connected, or opened on Shack. Stew's files stayed unstaged. `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, and `%LocalAppData%\MSCC-Avalonia` were not read or written. `C:\mscc-net9` was not touched. The only real folder this job wrote, besides the git commit of the six source files, is `C:\mscc-avalonia`, and only through the deploy script. Publish output is not committed.

## Deviations

- No protocol or server change was required. The client filter and the existing `SWR_METER_IP` ini key cover both meters until the next server start. After that start, ms-sdr itself ignores the other meter.
- Confirmed clear is 3 fault=0 reports in a row and a span of at least 3 seconds between the first and the latest of that streak. A single fault=0 does not clear. A burst inside one second does not clear.
- The repeat-fault log while already latched is one line, `SWR fault still latched — TX stays off (not sending PTT off again)`. There is no counter.
- When the servers are not on this PC, RESET still falls back to the last learned IP or the relayed meter IP for the HTTP reset if `0x2E` was not sent. The active-IP HTTP is the path when the servers are on this PC.
- The two-meter status sentence is taken from the existing debug log line (`ignoring meter`). No new event was added to `IRadioService`.
- UDP tests used `x.x.x.96` / `x.x.x.99`. Ini tests used `x.x.x.96` / `x.x.x.99`. The HTTP mock used `127.0.0.1` and an ephemeral port, not a radio address.
- `git fetch` was not run. The behind/ahead count above is against the local `origin/main` ref.

## Stew's check (printable; not run)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon, SWR meter **on**, LF IP filled, Connect.
- [ ] **Best: power only the meter for the radio in use.** If both stay on, the status line says `Two SWR meters are on. MSCC uses the LF meter only.` (after one server restart, `mscc.ini` has `SWR_METER_IP=x.x.x.96;`).
- [ ] Make a high-SWR trip (TUN into a bad match): **exactly one** SWR METER FAULT popup; the radio goes to RX; the meter shows the red **RESET** and keeps showing it.
- [ ] Leave the popup open: the main window still clicks (tabs, buttons). No second popup appears, however long you wait.
- [ ] Close the popup: no new popup. Status line: `Reset the SWR meter`. PTT/TUN stay blocked.
- [ ] Click the red **RESET** on the meter (PTT off): the meter clears, the RESET goes away within a few seconds, PTT/TUN work again.
- [ ] Trip it again: **one** new popup (a new fault, after the clear).
- [ ] WSJT-X TX and TUN still show FWD power and the PTT light as after cmd-121.
