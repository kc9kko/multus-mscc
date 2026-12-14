# cmd-121 report (windows-shack)

Date: 2026-11-29. Host: windows-shack. Checkout: `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`.

Avalonia stays **1.8.0**. No push, no pull, no merge, no rebase, no installer, no GitHub Release. No protocol commands and no server change. Nothing was started, connected, or opened on Shack.

## Commit

`3b22a9f6f88e3df9ed889e23f8c18b55bc801df9`

Message:

```
Avalonia SWR meter: ignore the meter while it is off in Settings, FWD power through ms-sdr when servers run here, PTT lit and FWD face when WSJT-X keys
```

Parent: `b40dda666ee7411f58ee86c6e76c37820ed33c31` ("Merge branch 'main' of https://github.com/w4mmp-ron/mscc-station").

4 files changed, 317 insertions, 60 deletions. `git add` of those four paths only. After the commit, `git status --short` was empty.

**HEAD vs the brief.** The brief says it was written on `2aa05be2` and that Shack was 1 commit behind `origin/main`, and to commit on the current HEAD and say so. At the start of this work `HEAD` was already `b40dda66`, and `git rev-list --left-right --count origin/main...HEAD` was `0 2` (behind 0, ahead 2). Nothing was pulled. The code commit is on that HEAD. After it, the count is `0 3` (behind 0, ahead 3). Not pushed. The brief file itself is already in history as `1f1f1443`.

## Files changed

All under `Avalonia/src/MSCC.Avalonia/`:

- `Services/WindowsSwrIniSync.cs` (new)
- `ViewModels/MainViewModel.cs`
- `Views/MainWindow.axaml` (PTT binding, PTT tooltip, SWR settings help text)
- `App.axaml` (one style in `MsccLightBarButtonTheme`)

`git diff --name-only` is empty after the commit. Those four paths are the whole code commit.

Untouched, as required: `Controls/UiChromeTheme.cs`, `MSCC.Core`, the WPF client, `mscc-ui/` (no server change), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish and deploy scripts, the `.csproj`. Stew's notes were not staged. `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, and `%LocalAppData%\MSCC-Avalonia` were not read or written. `C:\mscc-net9` was not touched. Tests used `%TEMP%\mscc-121-test\` only, with `MSCC_HOST_CONFIG_DIR` set before any `Apply` call.

## What the code does

### 1. Meter off: MSCC ignores the meter

`OnRadioSwrMeterReported`: when `SwrEnabled` is false, it does not call `ApplySwrReading` and does not set `_swrFromMsSdr` (if the flag was already true, this path sets it false). On a fault rising edge only (`_swrRelayedFault`), it logs and sets `StatusText` to:

`SWR meter reports a fault (SWR meter is off in Settings): MSCC did not stop TX. The meter's own relay still protects the radio.`

`OnServerErrorReported`: text that starts with `SWR METER FAULT` (ordinal, ignore case) while the meter is off does not open a dialog. The existing `AppendLog("Server message: " + text)` still runs, and `StatusText` gets the same warning. Every other server message still uses `MsccDialog.AlertAsync`. With the meter on, that path is unchanged (title `SWR METER FAULT`, force-RX and inhibit stay as they were).

`UpdateShowExternalSwrFace` returns false whenever `SwrEnabled` is false (the `&& !_swrFromMsSdr` escape is gone). Then:

`ShowExternalSwrFace = SwrFault || _swrFaultLatched || SwrTxRf || PttOn || TuneMode || TxSetByServer`

`ClearSwrWhileMeterOff` (from `OnSwrEnabledChanged` when the box goes off) clears `SwrFault`, `_swrFaultLatched`, `_swrTxInhibited`, zeros `SwrForwardWatts`, `SwrReflectedWatts`, and `SwrValue`, sets `_swrFromMsSdr = false`, then updates the face. `ApplySwrReading` also returns immediately when `SwrEnabled` is false, so a UDP packet already queued cannot act.

### 2. FWD power through ms-sdr

`WindowsSwrIniSync.Apply` writes `SWR_METER=0;` or `SWR_METER=1;` (follows the checkbox) and `SWR_METER_TO_GUI=1;` into `mscc.ini` under `WindowsCommPortConfig.ConfigDirectory`. Line-start match, so `SWR_METER_PORT=` and `SWR_METER_IP=` are left alone. Other lines and their order stay. CRLF and the `KEY=value;` form. A missing key is appended. Write only when the text changes (temp file + `File.Replace`). A missing `mscc.ini` is not created; the call returns false with `SWR meter: mscc.ini does not exist; not created.` Errors are caught and returned as a message.

Connect path, `MainViewModel.cs` lines 2104–2115, after `WireRadioEvents` and before `await _radio.StartAsync`:

```
if (OperatingSystem.IsWindows() && launchSubsystems)
{
    WindowsSwrIniSync.Apply(SwrEnabled, out string iniMsg);
    AppendLog(iniMsg);
}
else if (OperatingSystem.IsWindows() && !_swrIniRelayNoted)
{
    _swrIniRelayNoted = true;
    AppendLog("SWR meter: servers not launched by this client; their mscc.ini decides the relay.");
}
```

`launchSubsystems` is set true only on Windows, after the launch checks succeed, and only when `LaunchServers && IsLocalHost(Host)`.

While connected to servers this client launched (`IsConnected && _serversOurs`), turning the checkbox also calls `Apply` and sets `SwrStatusText` to `Saved. The server picks this up at the next Connect.` The client-side gate acts at once.

**"Servers on this PC"** (`SwrServersOnThisPc`, lines 448–456) is the listener decision, separate from the ini write:

- `localhost` (ignore case), `127.0.0.1`, or `::1`: always true.
- Otherwise: `LaunchServers && IsLocalHost(Host)`.

When true, `ApplySwrMeterSettings` stops `_swrMeter`, does not start it, logs `SWR meter: servers on this PC, readings come through ms-sdr`, and sets `SwrStatusText` to `Readings through the MSCC server (port 6999 is the server's)`. Host and Launch Servers changes re-apply this after startup (`_swrApplyReady` is set immediately before the existing ctor call `ApplySwrMeterSettings("startup")`, so the constructor's own assignments do not apply twice).

Settings help text in `MainWindow.axaml` is the sentence in section 2 of the brief.

### 3. Server/CAT TX lights PTT and moves the meter

`public bool PttLit => PttOn || TxSetByServer;` Raised from `OnPttOnChanged` (first line) and `OnTxSetByServerChanged`. `OnTxSetByServerChanged` also calls `UpdateShowExternalSwrFace()`, and calls `MaybeZeroAlcMeterOnRx()` when the value goes false. PTT button: `Classes.mscc-tx-on="{Binding PttLit}"`. Tooltip is the sentence in section 3. TUN stays `Classes.mscc-tx-on="{Binding TuneMode}"`. `CanUserControlTransmit` still locks the button. `OnPttOnChanged` still returns before `SendPttAsync` while `TxSetByServer`.

`:disabled` override, one, in `MsccLightBarButtonTheme` in `App.axaml`, immediately after `^:disabled` (lines 473–481):

```
<Style Selector="^.mscc-tx-on:disabled">
  <Setter Property="Opacity" Value="1"/>
  <Setter Property="Foreground" Value="{DynamicResource UiBarTextTxBrush}"/>
</Style>
```

`MsccFolderTabItem` line 571 (`^:disabled /template/ ContentPresenter#PART_ContentPresenter`) sets Opacity 0.5 only. It does not set Foreground, and it is a `TabItem` theme, so it does not apply to the PTT button. No second override.

### FWD face full scale

`AnalogSMeterControl` was not edited. Dial positions stay 0–10. Full-scale watts auto-range `10, 20, 50, 100, 200, 500, 1000`, starting at 10 W. A 1.0 W reading (the watts in the fault log) stays on the 10 W scale at dial position 1.0. `TuneMode` alone does not invent watts: with no reading, forward watts stay 0 (dial 0 on the 10 W scale).

## Tests run and results

Throwaway harness only, under `%TEMP%\mscc-121-test\check\` (not committed). `MSCC_HOST_CONFIG_DIR` pointed at folders under that temp tree. IPs masked as `x.x.x.x`. The view-model was never constructed (`RuntimeHelpers.GetUninitializedObject`, then the `LogLines` backing field and `_swrEnabled` set by reflection). Setting the `SwrEnabled` property would schedule a settings save under `%LocalAppData%`. UDP was not started. Re-run after the code commit; exit 0; `ALL PASS`.

### Ini (a–e)

```
PASS (a) SWR meter: wrote mscc.ini SWR_METER=1; SWR_METER_TO_GUI=1; prefix=True
PASS (b) SWR meter: mscc.ini already SWR_METER=1; SWR_METER_TO_GUI=1; bytes=True stamp=True
PASS (c) SWR meter: wrote mscc.ini SWR_METER=0; SWR_METER_TO_GUI=1; prefix=True
PASS (d) SWR meter: wrote mscc.ini SWR_METER=1; SWR_METER_TO_GUI=1;
--- (d) file ---
PROFICIO_SERIAL_NUMBER=0000;
MSCC_PORT=0;
MSCC_IP=x.x.x.x;
PROFICIO_DLL_PORT=0;
PROFICIO_DLL_IP=x.x.x.x;
PCB_VERSION=0;
PROFICIO-MKII=1;
SWR_METER_PORT=6999;
SWR_METER_IP=x.x.x.x;
SWR_METER_TO_GUI=1;
SWR_METER=1;
PASS (e) returned=False created=False message=SWR meter: mscc.ini does not exist; not created.
```

(a) and (c): the original 7 CRLF lines stayed a byte prefix. (b): second identical write did not change bytes or `LastWriteTimeUtc`. (d): `SWR_METER_PORT` and `SWR_METER_IP` untouched; `SWR_METER_TO_GUI` flipped from 0 to 1; `SWR_METER=1;` appended. (e): nothing created.

### Logic

```
PASS logic meter off fault 0->1 PttOn=True TuneMode=True inhibited=False warns=1 status=SWR meter reports a fault (SWR meter is off in Settings): MSCC did not stop TX. The meter's own relay still protects the radio.
PASS logic meter off no dialog status=SWR meter reports a fault (SWR meter is off in Settings): MSCC did not stop TX. The meter's own relay still protects the radio.
PASS logic meter on force RX PttOn=False TuneMode=False inhibited=True SwrFault=True fwd=1
PASS logic CAT TX on PttLit=True face=True PttOn=False
PASS logic CAT TX off PttLit=False face=False
PASS logic CAT TX meter off PttLit=True face=False
PASS logic TUN no reading yet face=True fwd=0 dial=0 on FS 10 W
PASS logic TUN 1.0 W fwd=1.0 W dial=1.0 of 0-10 on full scale 10 W (ranges 10/20/50/100/200/500/1000)
ALL PASS
```

Meter-off fault 0 to 1: `PttOn` and `TuneMode` stayed true, `_swrTxInhibited` stayed false, the warning was set once (a second fault packet did not log again). The server-message path while disabled set `StatusText` to the warning and returned before `AlertAsync`. Meter on: force RX (`PttOn` and `TuneMode` cleared, inhibit latched, `SwrFault` true, forward watts 1). `TxSetByServer` true with the meter on: `PttLit` true, face true, `PttOn` false. False: both back. Meter off plus `TxSetByServer`: `PttLit` true, face false.

### Builds

`dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors. The first compile had a new CS0414 on `_swrFromMsSdr` (assigned, never read, because the face no longer reads it). The meter-off relay path now reads that flag and clears it. Later compiles do not warn on it. Remaining warnings are pre-existing: CS0414 `_suppressAlcCommand` in `MainViewModel`, and in `MSCC.Core` CS8602, CS8625, CS0162, CS0067.

Linux-path build:

`dotnet build Avalonia/MSCC.Avalonia.sln -c Release -p:MsccWindowsAudio=false -o %TEMP%\mscc-121-test\linux-out`

0 errors. NETSDK1194 is the SDK note for `-o` on a solution. Same pre-existing CS0414 on `_suppressAlcCommand`. No CA1416 in the product (call sites are inside `OperatingSystem.IsWindows()`). The temp harness warns CA1416 because it calls `Apply` without that guard; that project is not in the repo.

### Publish and deploy

From `Avalonia\`, in order. Both exit 0. No exe was run afterward.

`publish-for-windows.ps1`: framework-dependent `Avalonia\publish\win-x64` and self-contained `Avalonia\publish\win-x64-sc`. 0 errors. Same pre-existing warnings as the Release build. No new warning.

`deploy-to-working-folder.ps1`:

- Files copied: 235. Files removed: 0. Bytes freed: 0.
- Target: `C:\mscc-avalonia`. Target size: 163418659.
- `MSCC.Avalonia.exe`: version 1.8.0.0, 222720 bytes, timestamp 2026-11-29 20:33:21.
- The script also copied the existing server exes and host scripts from `mscc-ui\Release\windows-avalonia` and `Avalonia\windows-host` (it always does). Those servers were not rebuilt and were not started.
- Desktop shortcut `MSCC Avalonia.lnk` points at `C:\mscc-avalonia\MSCC.Avalonia.exe`. The shortcut was not launched.
- A read-only `Win32_Process` query found no process whose executable path starts with `C:\mscc-avalonia\`. Nothing was killed.

## Skipped

- Stew's printable radio checklist (2200 m / 630 m, Connect, TUN, WSJT-X, high-SWR trip). The brief says no live test on Shack and that Stew does that check. No Connect, no `MSCC.Avalonia.exe`, no server exe, no COM, no audio.
- `Initialize.bat` and `Add-MsccFirewall.ps1` were not run.
- The Shack `%LocalAppData%` logs named in the brief were not opened.
- No installer, no GitHub Release, no version bump, no push.

## Deviations from the brief

1. **HEAD.** See above. Committed on `b40dda66` (behind 0, ahead 2 at the start). Did not pull. The brief's `2aa05be2` / "1 behind" did not match this checkout.

2. **"Servers on this PC" is narrower than a literal OR.** The brief says: Launch Servers on, or the host is `127.0.0.1` / `localhost`. The predicate treats loopback as this PC always (`localhost`, `127.0.0.1`, and also `::1`). Otherwise it requires `LaunchServers && IsLocalHost(Host)`. A remote host keeps the client listener even if the Launch Servers checkbox is still ticked, because this client does not launch servers for that host. A literal OR would stop the listener whenever the checkbox is ticked, including the "Windows client talking to a server on another PC" case the same paragraph says should keep today's listen behavior. `::1` is extra; the brief named `127.0.0.1` and `localhost` only.

3. **Ini write uses `launchSubsystems`, not the checkbox alone.** That flag is true only when this Windows client is actually about to launch (Launch Servers on, host is this PC, setup checks passed). A ticked checkbox against a remote host does not write. That matches the brief's next sentence (do not write when this client is not launching the servers). The "not launched" log is also inside `OperatingSystem.IsWindows()`, so the Linux `EnsureLocalServersAsync` path (it can start servers while leaving `launchSubsystems` false) does not log a false "not launched" line.

4. **`WindowsSwrIniSync` is `internal`, and the parameter is named `meterOn`.** The brief said `public static class` and `Apply(bool swrEnabled, out string message)`. Behavior matches: same two keys, same folder rule, same missing-file and no-throw rules. It is only called from this assembly.

5. **`_swrFromMsSdr` is read on the meter-off path.** The brief said do not set it when the meter is off. After the face stopped reading it, the field was a new CS0414. The disabled relay path now reads it and clears it if it was set, so a relayed packet cannot leave it true. The enabled path still sets it before `ApplySwrReading`.

6. **`ApplySwrReading` returns immediately when `SwrEnabled` is false.** Extra gate on a UDP packet that was already queued. The brief gated the relayed handler and whether the listener starts.

7. **`ClearSwrWhileMeterOff` does not clear `SwrTxRf`.** The brief named `SwrFault`, the latch, the inhibit flag, FWD/REF/SWR, and `_swrFromMsSdr`.

8. **The log line `TxSetByServer reported: {v} (server owns TX; PTT/TUN not mirrored)` was left as it was.** The screen now lights PTT and switches the face. The brief did not ask to change that log string. Clicks still do not send PTT while the server owns TX.

9. **`_swrApplyReady`.** Not in the brief. It stops the constructor's host and Launch Servers assignments from applying the listener twice before settings have loaded.

10. **Logic test did not construct `MainViewModel`.** The constructor writes logs under `%LocalAppData%\MSCC-Avalonia`. The harness used an uninitialized object and reflection, and set `_swrEnabled` on the field. The disabled server-message check confirms the method returns before `AlertAsync` (no dialog was created).

11. **Linux build used `-o %TEMP%\mscc-121-test\linux-out`.** That kept the git tree clean and produced NETSDK1194. 0 errors.

12. **Deploy refreshed server binaries and the desktop shortcut** because `deploy-to-working-folder.ps1` always copies them. No server source was edited. No process was started.
