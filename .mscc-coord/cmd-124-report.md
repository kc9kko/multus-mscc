# cmd-124 report

Code commit: `7c815f67b294095bb21b296d80061368a008b9d9`

Message: Avalonia SWR: forced RX with the meter unticked, meter by hostname, Linux SWR ini writer, startup-tune hardening

Parent: `aafd86e77df5f62ba1f23864bea45acd4124c5f2` (the cmd-124 brief). No fetch, no pull, no merge, no rebase. The local `origin/main` ref is `fb11e16fd6eac1a7cc82b985d558fed24c1816f2` ("Release routine: no Avalonia in a release"), which is not in this HEAD. Merge-base with that ref is `1d68f1fccfbdc6bc55e2c5b0cb7cb313ad090aa8`. The brief was written on `1d68f1fc`. This work was committed on top of the brief.

Avalonia version is still 1.8.0 (`MSCC.Avalonia.csproj`). No installer. No GitHub Release. No push.

## Files changed

`git diff --name-only HEAD~1` on the code commit:

- `Avalonia/src/MSCC.Avalonia/Services/LinuxSwrIniSync.cs` (new)
- `Avalonia/src/MSCC.Avalonia/Services/StartupTune.cs`
- `Avalonia/src/MSCC.Avalonia/Services/SwrIniText.cs` (new)
- `Avalonia/src/MSCC.Avalonia/Services/SwrMeterHostResolver.cs` (new; also holds `SwrFaultPolicy`)
- `Avalonia/src/MSCC.Avalonia/Services/WindowsSwrIniSync.cs`
- `Avalonia/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`

`LocalServerLauncher.cs` was not edited. The Linux writer is called from `EnsureLocalServersAsync` only. `SwrFaultPolicy` is in `SwrMeterHostResolver.cs` so the desk test can drive the Rule 1 decisions without a fourth new file and without a `.csproj` edit. The view-model calls that policy. No edit to `UiChromeTheme.cs`, `MSCC.Core`, WPF, `rpi/`, `Solidus/`, `linux/`, servers, or protocol files.

## Rule 1 as built

A relayed fault does not look at the Settings meter box.

- `OnRadioSwrMeterReported` (line 524) always sets `_swrFromMsSdr` and calls `ApplySwrReading`. `SwrIgnoredFaultWarning` is gone.
- `OnServerErrorReported` (line 530) on a `SWR METER FAULT` message calls `SwrFaultPolicy.OnReading` with `fault: true`, then `ApplySwrFaultDecision`, then `SwrFaultPolicy.OnServerFault` for the one popup. It does not return because the box is unticked.
- `OnSwrFaultDialogClosed` (line 591) always calls `TryReleaseSwrFault`.
- `ApplySwrReading` (line 597) always applies watts, SWR, threshold, and TX. The first fault in a latch is `SwrFaultPolicy.OnReading` → `ForceSwrRxOnce` (line 636): PTT off, TUN off, `SetTransmitAsync(false)`, TX inhibit, red RESET, and `AppendLog("SWR FAULT — forced RX / PTT off (reset meter when RF is low)")` (line 650). A later fault packet is `LogHold` only (`NoteSwrFaultHold`), so it does not send PTT off again and does not open a second popup.
- `UpdateShowExternalSwrFace` (line 758) is `SwrFaultPolicy.ShowFace`: the face shows when the box is ticked or ms-sdr is relaying, and there is a fault, RF, PTT, TUN, or server TX.
- `ClearSwrWhileMeterOff` (line 735) returns without clearing `_swrFaultLatched` or `_swrTxInhibited` while `_swrMeterReportsFault` or `_swrFaultLatched` is set. With no live fault it still clears the numbers and `_swrFromMsSdr`.
- `ApplySwrMeterSettings` is unchanged: servers on this PC stop the client UDP listener; otherwise ticked listens and unticked stops.
- Clear rules are unchanged: 3 confirmed no-fault reports spanning 3 seconds, or the meter quiet for 3 seconds. One popup per latch (`_swrFaultAnnounced` / `_swrFaultDialogOpen`).

`SwrFaultPolicy` (in `SwrMeterHostResolver.cs`, line 159) does not take the Settings box as an input to `OnReading` or `OnServerFault`. Ticked and unticked are the same force-RX and popup decision.

The client never writes `SWR_METER=`. A line that is already `SWR_METER=0;` is left as it is. `NoteSwrMeterOff` (line 992) logs and shows this once in the SWR status line: `Server mscc.ini has SWR_METER=0: ms-sdr will not watch the meter and MSCC will not trip on high SWR.`

## Rule 2 as built

`SwrMeterHostResolver`: an IP (`IPAddress.TryParse`) is used as written and does not call the lookup. A name is resolved with `Dns.GetHostAddressesAsync`, first IPv4, cached 5 minutes. The lookup and the clock are injectable. `Peek` does not start a lookup. A failed lookup is not cached and the filter is null. Callers are the UI and connect paths, not the UDP receive thread.

- Filter: `PublishSwrOutcome` (line 921) sets `_radio.SwrMeterIpFilter` to the resolved IP, or null until the name resolves or if the lookup fails.
- Log once per result (`LogSwrLookup`, line 945): `SWR meter: <name> = <ip> (active meter)` or `SWR meter: <name> could not be looked up; taking every meter`.
- RESET (`ResetSwrFaultAsync` line 785, `SwrResetTarget` line 835): `Peek` returns the resolved IP, or the name as typed when it is not resolved. The 0x2E fallback is unchanged.
- Ini `SWR_METER_IP=`: the resolved IP, or empty. Launch waits up to 2 seconds (`ResolveActiveSwrAsync`, line 875). A launch that is still pending writes `SWR_METER_IP=;` and, after the file write succeeds, logs `SWR meter: <name> not resolved; SWR_METER_IP left empty (any meter)`. A settings change or a connect that is not launching does not block on DNS and does not write an empty IP while the lookup is still in flight. The completion pushes the filter and, on Windows with the servers on this PC, writes the IP.

Windows Connect writes the ini before `StartAsync` (line 2478). Launch on Windows waits the 2 seconds there. Connect-only still logs `SWR meter: mscc.ini updated; the server uses it at its next start.` when the write succeeds.

## Ini writer key handling

`SwrIniText.Apply` / `ApplyBytes`: string in, string out. No OS types. It rewrites only `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=<sanitized>;`. `SWR_METER=` is never changed. A value of `0` sets `SwrMeterOff`. A missing `SWR_METER=` line is not off and is not added. Keys that start with `SWR_METER_` (`SWR_METER_PORT`, `SWR_METER_MODE`, and the GUI/IP keys) are not treated as `SWR_METER=`. Other keys and their order stay. Existing line endings stay. New keys use CRLF when the file already has a CR, otherwise LF. A UTF-8 BOM is stripped for the edit and put back. Empty IP writes `SWR_METER_IP=;`.

`WindowsSwrIniSync.Apply(string? meterIp)` no longer takes `swrEnabled` and no longer writes `SWR_METER=`. Same path (`WindowsCommPortConfig.ConfigDirectory` + `mscc.ini`). Missing file: does nothing, does not create it. Changed file: temp in the same folder, `File.Replace`, BOM kept. Never throws.

## Linux call site

`EnsureLocalServersAsync` (line 2722). Windows returns immediately. `LocalServerLauncher.AllRunning()` returns as connect-only and does not write the ini. When `mscc-desktop-ctl` or `mscc` is about to be started (line 2750), the client waits up to 2 seconds, then `LinuxSwrIniSync.Apply` (line 2759), then the start command (line 2771 / 2786).

The comment at line 2752 states Stew's 2026-11-30 exception to the 2026-11-05 rule that this client never opens the host folder. Only `SWR_METER_TO_GUI` and `SWR_METER_IP` are written, and only on that launch path. No other code opens `~/.local/mscc`. A missing `mscc.ini` is not created. The write is temp + rename in the same folder. `CopyUnixMode` copies the Unix mode and returns immediately on Windows. The replacement is owned by the user running MSCC.

Not smoke-tested on Shack. Stew smoke-tests it on ubuntu-stew in the cmd-125 flavors pass.

## Startup tune

`ResetStartupTuneFlags` (line 8679) sets `_startupTuneSent`, `_fwRadioModelApplied`, and `_startupIllegalEpisodeSent` to false.

Called at the start of `ConnectAsync` next to the packet-counter resets (line 2421), in `Disconnect` (line 2626), and at the start of `PrepareForCloseAsync` (line 2877).

`FrequencyReported` (line 9680) saves `_startupTuneSent` before `SendStartupTuneOnceAsync`. The report that sends the startup tune does not also call `SelectBandAsync`. After the startup tune has been sent, `MaybeSendIllegalBandCorrectionAsync` (line 8690) uses `StartupTune.LegalFrequency` (LAST_LF / LAST_HF or the ship default) and `StartupTune.OnReportedFrequency`. One illegal episode calls `SelectBandAsync` with `BandKeyForFrequency` of that legal target (`2200`, `630`, `160`, …). The next illegal report in the same episode does not send. A legal report clears the episode flag. Before the startup tune, `OnReportedFrequency` sends nothing. `ApplyFrequencyAsync` with reason `fw-personality` is still display-only.

## Desk tests

`%TEMP%\mscc-124-test\` only (`C:\Users\n8vet\AppData\Local\Temp\mscc-124-test`). The program compiles `SwrIniText.cs`, `SwrMeterHostResolver.cs`, and `StartupTune.cs`. It does not construct `MainViewModel`, does not call `DebugMonitor.Initialize`, does not call `WindowsSwrIniSync.Apply` or `LinuxSwrIniSync.Apply`, does not use DNS, and does not open `%LocalAppData%` or `~/.local/mscc`. Fake ini bytes were written only under that temp folder. Result: ALL PASS.

```
PASS  windows line endings kept
PASS  windows SWR_METER=1 untouched
PASS  windows SWR_METER=1 is not off
PASS  windows =1 meter line kept: SWR_METER=1;
PASS  windows =1 TO_GUI=1
PASS  windows =1 IP updated
PASS  windows =1 PORT unchanged
PASS  windows =1 longer key unchanged
PASS  windows =1 other key unchanged
PASS  windows =1 SwrMeterOff=False expected False
PASS  windows SWR_METER=0 untouched
PASS  windows SWR_METER=0 detected
PASS  windows =0 same checks (PORT, longer key, other key, off=true)
PASS  windows missing SWR_METER= not added
PASS  windows missing SWR_METER= is not off
PASS  windows missing keys appended CRLF
PASS  linux LF ini stays LF
PASS  linux SWR_METER=0 untouched and detected
PASS  linux TO_GUI added LF
PASS  linux empty IP
PASS  linux PORT, other key, and longer key unchanged
PASS  linux SWR_METER=1 untouched and not off
PASS  no-newline file gets new keys on the next line
PASS  BOM kept
PASS  BOM file SWR_METER=0 untouched and detected
PASS  IP x.x.x.96 passes through; lookup not called
PASS  hf-swr-meter.local resolves to x.x.x.99 (first IPv4)
PASS  second call within 5 min does not look up
PASS  cache expires at 5 min (fake clock); lookup runs again
PASS  failed lookup: null filter, RESET target is the name, ini IP empty
PASS  peek after failure: no filter, RESET target is the name
PASS  failed lookup is not cached
PASS  one lookup shared while the first is in flight
PASS  unticked relayed fault: forced RX once, one popup
PASS  second fault packet: no second PTT off, no second popup
PASS  ticked path is the same decision
PASS  unticked + relayed fault or RF shows the face
PASS  unticked + no relay hides the face
PASS  ticked + PTT shows the face
PASS  connect start (flags false): illegal report does not send
PASS  proficio illegal mid-session: one band send, key 20
PASS  same episode: second illegal report does not send
PASS  legal report clears the episode
PASS  new episode sends once
PASS  geminus illegal mid-session: band key 630
PASS  14.074 MHz band key is 20; 474.2 kHz band key is 630
PASS  legal target outside a ham segment does not send or latch
ALL PASS
```

The two temp files were `windows-mscc.ini` (CRLF, BOM) and `linux-mscc.ini` (LF).

## Builds

Both are `dotnet build Avalonia\MSCC.Avalonia.sln -c Release -t:Rebuild`. The Linux path adds `-p:MsccWindowsAudio=false`. They were run one after the other. 0 errors. No new warnings. The nine warnings are the pre-existing ones:

- CS8602 `UdpRadioService.cs` 410 and 469
- CS8625 `UdpRadioTransport.cs` 292
- CS0162 `UdpRadioService.cs` 1807, 1863, and 2405
- CS0067 `AmpTempReported` (144) and `AmpCurrentReported` (145)
- CS0414 `MainViewModel._suppressAlcCommand` (line 75)

An earlier Windows rebuild warned CA1416 on `File.SetUnixFileMode` in `LinuxSwrIniSync`. `CopyUnixMode` now returns on Windows before that call, the same shape as `LocalServerLauncher.IsExecutable`. The rebuild after that fix has no CA1416. No `NETSDK1194` (no `-o` on the solution).

## Publish and deploy

From `Avalonia\`:

`powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1` completed. Framework-dependent `publish\win-x64` and self-contained `publish\win-x64-sc`. The publish compile showed the same nine warnings.

`powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1` completed. Nothing was running from `C:\mscc-avalonia` before it.

```
Deploy summary
Files copied: 235
Files removed: 0
Bytes freed: 0
Target size: 163474467
Exe version: 1.8.0.0
Exe timestamp: 2026-11-30 11:09:44
Server exe versions:
  Mscc-trans.exe (no VERSIONINFO resource) (259584 bytes)
  mscc-recv.exe (no VERSIONINFO resource) (252416 bytes)
  ms-sdr-MKII.exe (no VERSIONINFO resource) (388608 bytes)
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-avalonia
```

`FileVersionInfo` on `C:\mscc-avalonia\MSCC.Avalonia.exe`: FileVersion 1.8.0.0, ProductVersion `1.8.0+7c815f67b294095bb21b296d80061368a008b9d9`, length 222720, last write 2026-11-30 11:09:44. A read-only process query after deploy found nothing running from `C:\mscc-avalonia` and no `MSCC.Avalonia`, `ms-sdr-MKII`, `mscc-recv`, or `Mscc-trans`. The exe was not started.

## Not done on Shack

Nothing was started, connected, or opened. No server exe, no `MSCC.Avalonia.exe`, no Connect, no COM, no audio. `Initialize.bat` and `Add-MsccFirewall.ps1` were not run. Tests did not read or write `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, `%LocalAppData%\MSCC-Avalonia`, or `~/.local/mscc`. No live radio test. The Linux writer was not smoke-tested here.

## Stew's check (not executed)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon.
- [ ] **First:** open `%LocalAppData%\MSCC-Avalonia\server\mscc.ini`. If it has `SWR_METER=0;` (left there by cmd-121 when the box was unticked), change it to `SWR_METER=1;` or delete the line. MSCC no longer writes that line. With `SWR_METER=0;` the status line says ms-sdr will not watch the meter.
- [ ] Settings SWR meter box **unticked**, Connect, TUN into a bad match (high SWR): the radio goes to RX, **one** SWR METER FAULT popup, red RESET on the meter face. The main window still clicks. No second popup.
- [ ] Still unticked: FWD/SWR show on the meter face during TX (relayed by ms-sdr).
- [ ] RESET (RF off) clears the fault; PTT/TUN work again.
- [ ] Box **ticked**: same trip, same one popup, same RESET. Behavior unchanged from cmd-121b.
- [ ] Settings meter field set to a **hostname** (e.g. `hf-swr-meter.local`): log shows `SWR meter: <name> = x.x.x.99 (active meter)`; FWD/SWR show during TX; a trip's RESET works; after a server restart `mscc.ini` has `SWR_METER_IP=x.x.x.99;` (the IP, not the name).
- [ ] Bad hostname: log says it could not be looked up and MSCC takes every meter; readings and trips still work.
- [ ] Radio swap HF↔LF: startup still tuned (relay clicks at startup), as after cmd-123.
- [ ] Disconnect / Connect and close / reopen MSCC: each new connect sends one startup tune; nothing repeats mid-session unless the radio reports a frequency that is illegal for it, which then tunes once to the legal band.
- [ ] Linux writer: smoke-tested on ubuntu-stew in the cmd-125 flavors pass (not on Shack).
