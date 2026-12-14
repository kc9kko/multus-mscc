# cmd-123 report — Avalonia startup tune after a radio swap

Code commit: `de6cc7277094e7178a4fb5adfc1fbde0e3626ef9`
Message: Avalonia: send startup tune after connect so a radio swap actually tunes

Parent: `85afefd8e5739f1d087c41ce4ca883db4d96cf43` (cmd-123 brief). No fetch, no pull, no merge, no rebase. The code was committed on that HEAD.

Local `origin/main` (this session did not fetch) is not an ancestor of that HEAD. `git rev-list --left-right --count origin/main...HEAD` is `1 2`. The one commit on the local `origin/main` ref that is not in this branch is `d303170e` ("Note for Stew: Maximus screen headers (data on the I2C header IO32 / IO25, 5 V on the serial header)"). It was left where it is.

Avalonia version is still 1.8.0 (`Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj`). No installer. No GitHub Release. No push.

## Files changed

`git diff --name-only HEAD~1 HEAD` at the code commit:

- `Avalonia/src/MSCC.Avalonia/Services/StartupTune.cs` (new)
- `Avalonia/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`

Not edited: `Protocol/Opcodes.cs`, `Controls/UiChromeTheme.cs`, `mscc-ui/`, `Avalonia.aip`, the publish and deploy scripts, the `.csproj`, WPF, `rpi/`, `Solidus/`, `linux/`, `installers/`, server sources, `startup.ini`. No new protocol command. No new package.

## Once-per-connect flag

Field: `_startupTuneSent` on `MainViewModel`, next to `_fwRadioModelApplied`.

Set: `SendStartupTuneOnceAsync` sets it true only after `StartupTune.Resolve` says to send (connected, FW model known, not already sent, active VFO frequency > 0). It is set before the first await of the wire send, so a frequency report during the send cannot start a second tune. Frequency 0 does not set it. The same method stays armed and runs later.

Cleared: `Disconnect` sets `_startupTuneSent = false` on the line after `_fwRadioModelApplied = false`. The next Connect can send once.

When it runs (whichever condition arrives last):

- End of a successful `ConnectAsync`, after the existing pan / smoothing / audio / NB pushes. Not a bare `SetFrequency` added to that list.
- `ApplyRadioModelFromFirmware`, after the model is marked known.
- `FrequencyReported`, including the case where connect and the model were already known while the VFO was still 0.

`RetuneIfIllegalForRadioPersonalityAsync` still runs from the FW path and from `FrequencyReported`. It only updates the on-screen VFO and the active mode. It no longer calls `SetModeAsync`, so that path does not put 0xB7 on the wire. One startup tune is the wire send. A second frequency report or a second FW report on the same connect hits the flag and does not send again.

The send itself, once the flag is about to be consumed:

1. Retune check. An illegal frequency (Geminus: freq >= 1,800,000; Proficio: freq > 0 and freq < 1,800,000; 0 is legal) becomes `LAST_LF` / `LAST_HF`, or the ship default (`474200` / `14074000`) when that store value is empty. The mode follows that personality's last-used mode. The store returns USB when `LAST_LF_MODE` / `LAST_HF_MODE` is missing. A frequency that is already legal is left as it is, including its current mode.
2. Force-send of that current VFO, with no skip-if-same: `_radio.SetFrequencyAsync` (0xB6), `SetModeAsync` (0xB7), then `ApplyFilterIndices` for 0xD0 / 0xD1 / 0xDB when the destination band has a stored Lo, Hi, or CW index (`BandLastUsedStore.Load` of the band for the frequency that will be sent). A missing index keeps the current index. Connect is still busy, so `CanOperate` is false; `sendWhileBusy` still sends the three filter commands. `SetFrequencyAsync` has no already-equal skip.
3. Log line, from `StartupTune.LogLine`: `Startup tune sent: <freq> <mode> (connect)` with the frequency in Hz.

`SetModeAsync` still writes its existing `Sent mode ...` line. That is the band-button setter. The startup line is the one this cmd adds.

## ApplyFrequencyAsync before IsConnected

`ApplyFrequencyAsync` with reason `fw-personality` still writes the local VFO and `BandText` first. It then returns before `_radio.SetFrequencyAsync`. It does not log `Sent VFOA freq ...`. It does not queue a send.

That return is not limited to `!IsConnected`. The same reason returns before the send when `IsConnected` is already true. Otherwise a Retune that runs after connect would send 0xB6, and the startup tune would send a second burst. The one wire send is `SendStartupTuneOnceAsync` after `IsConnected` is true. If Retune moved the display to `LAST_LF` / `LAST_HF` during the 3 second server-exit wait, the connect path still force-sends that current VFO, mode, and filters.

## Desk tests

Throwaway project: `%TEMP%\mscc-123-test\` (not committed). It references `StartupTune` only. It does not construct `MainViewModel`, does not call Connect, does not open UDP, and does not read or write `%LocalAppData%`. The fake radio records `B6` / `B7` / `D0` / `D1` / `DB`.

The first run failed two checks: the test passed an empty personality mode and expected USB. The store returns USB when the key is missing, and the view-model passes that string. The helper was not changed. The test was corrected to pass USB, which is what the store returns. Re-run:

```
PASS  freq 0 does not send  send=False hz=0
PASS  not connected does not send  send=False
PASS  model unknown does not send  send=False
PASS  AlreadySent does not send  send=False
PASS  Geminus + 7074000 -> LAST_LF  send=True hz=136000 mode=USB retuned=True
PASS  empty LAST_LF uses ship default  hz=474200 mode=USB
PASS  Proficio + LF freq -> LAST_HF  hz=7074000 mode=LSB
PASS  empty LAST_HF uses ship default  hz=14074000 mode=USB
PASS  legal HF is sent as-is (not LAST_HF)  hz=14074000 mode=USB retuned=False
PASS  legal LF is sent as-is (not LAST_LF)  hz=136000 mode=CW
PASS  idle 0 is legal  geminus and proficio
PASS  missing filter index keeps current  lo=1 hi=4 cw=2
PASS  no stored filters  all -1
PASS  log line shape  Startup tune sent: 136000 USB (connect)
PASS  swap before connect: no wire
PASS  HF->LF after connect: one LAST_LF tune with mode and filters  B6 474200, B7 USB, D0 1, D1 2, DB 0, LOG Startup tune sent: 474200 USB (connect)
PASS  second freq and FW report: no extra send  ops=6
PASS  LF->HF: one LAST_HF tune  B6 14074000, B7 USB, D0 0, D1 3, DB 1, LOG Startup tune sent: 14074000 USB (connect)
PASS  second LF report on same connect: no extra send  B6 14074000, B7 USB, D0 0, D1 3, DB 1, LOG Startup tune sent: 14074000 USB (connect)
PASS  disconnect then connect: one new send  B6 14074000, B7 USB, D0 0, D1 3, DB 1, LOG Startup tune sent: 14074000 USB (connect), B6 14074000, B7 USB, D0 0, D1 3, DB 1, LOG Startup tune sent: 14074000 USB (connect)
PASS  same-radio legal 14074000 is sent once  B6 14074000, B7 USB, D0 2, D1 1, DB 0, LOG Startup tune sent: 14074000 USB (connect)
PASS  connected + model + freq 0: no send
PASS  first freq > 0 sends once and skips filters when none stored  B6 7074000, B7 USB, LOG Startup tune sent: 7074000 USB (connect)
PASS  later freq report does not send again  B6 7074000, B7 USB, LOG Startup tune sent: 7074000 USB (connect)
PASS  freq before model: no send
PASS  model arriving last sends LAST_LF once  B6 136000, B7 CW, D0 0, D1 1, DB 2, LOG Startup tune sent: 136000 CW (connect)
ALL PASS
```

The throwaway project also printed CS0649 on two unused test fields (`Session.CurLo`, `Session.CurCw`). Those are not product warnings.

## Builds

`dotnet build Avalonia\MSCC.Avalonia.sln -c Release` (incremental, objects already built): succeeded, 0 errors, 0 warnings, 00:00:02.29. Nothing was recompiled, so the warning list is the rebuild below.

`dotnet build Avalonia\MSCC.Avalonia.sln -c Release -t:Rebuild`: succeeded, 0 errors, 9 warnings, 00:00:17.61. All nine are the pre-existing set. CS0414 is now line 73 because `_startupTuneSent` was inserted above `_suppressAlcCommand` (the brief named line 71). Same field, same warning.

- CS8602 `UdpRadioService.cs` 410
- CS8602 `UdpRadioService.cs` 469
- CS8625 `UdpRadioTransport.cs` 292
- CS0162 `UdpRadioService.cs` 1807
- CS0162 `UdpRadioService.cs` 1863
- CS0162 `UdpRadioService.cs` 2405
- CS0067 `UdpRadioService.AmpCurrentReported` line 145
- CS0067 `UdpRadioService.AmpTempReported` line 144
- CS0414 `MainViewModel._suppressAlcCommand` line 73

`dotnet build Avalonia\MSCC.Avalonia.sln -c Release -p:MsccWindowsAudio=false`: succeeded, 0 errors, 1 warning, 00:00:14.64. The warning is CS0414 at `MainViewModel.cs` line 73. Core was already up to date, so its eight warnings were not reprinted. No new warning in either build. No pragma was added.

## Publish and deploy

From `Avalonia\`:

`powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1`

Done. Framework-dependent `Avalonia\publish\win-x64` (needs .NET 9). Self-contained `Avalonia\publish\win-x64-sc`. Publish compiled with the same nine pre-existing warnings and 0 errors. The published exe was not started.

`powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1`

Nothing was running from `C:\mscc-avalonia` before the deploy (`Win32_Process` ExecutablePath check: NONE). Deploy did not refuse.

```
Files copied: 235
Files removed: 0
Bytes freed: 0
Target size: 163445283
Exe version: 1.8.0.0
Exe timestamp: 2026-11-30 09:54:36
Server exe versions:
  Mscc-trans.exe (no VERSIONINFO resource) (259584 bytes)
  mscc-recv.exe (no VERSIONINFO resource) (252416 bytes)
  ms-sdr-MKII.exe (no VERSIONINFO resource) (388608 bytes)
Target: C:\mscc-avalonia
```

A file read of `C:\mscc-avalonia\MSCC.Avalonia.exe` after deploy: length 222720, last write 2026-11-30 09:54:36, FileVersion 1.8.0.0, ProductVersion `1.8.0+de6cc7277094e7178a4fb5adfc1fbde0e3626ef9`. A second process query after deploy: NONE. No process was killed.

## Not started, not opened

No server exe, no `MSCC.Avalonia.exe`, no Connect, no COM, no audio. `Initialize.bat` and `Add-MsccFirewall.ps1` were not run. `C:\mscc-net9` was not touched. `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, and `%LocalAppData%\MSCC-Avalonia` were not read or written. Stew's other files were not staged. No live radio test.

## Stew's check (not executed)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon.
- [ ] HF to LF swap: close MSCC, power off the HF radio, power on the LF radio, open MSCC and Connect (servers launched by this client, as usual). The radio starts already tuned on the last LF frequency (or the LF default). You hear the band relay click at startup, without pressing 2200M or 630M. The SA shows a signal at the frequency MSCC is showing.
- [ ] LF to HF swap: the same the other way. The radio starts tuned on the last HF frequency; the relay clicks at startup; the SA matches the shown frequency.
- [ ] Same-radio restart: close MSCC (leave that radio powered), open MSCC and Connect. It comes up on the last frequency for that radio and is actually tuned there.
- [ ] Band buttons still work: 2200M / 630M on Geminus, and the HF band buttons on Proficio, still tune and click the relay as before.
- [ ] cmd-121 / cmd-121b SWR behavior is unchanged (meter on/off, fault popup, RESET). cmd-122 Save to Skin is unchanged.

cmd-124 (SWR forced RX, SWR meter hostname lookup, Linux SWR ini writer) was not started.
