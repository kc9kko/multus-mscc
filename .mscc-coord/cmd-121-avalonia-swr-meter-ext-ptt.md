# cmd-121 -- Avalonia SWR meter and external PTT: no SWR action while the meter is off, FWD power on TUN (ms-sdr relay), PTT lit when WSJT-X keys

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files, all under `Avalonia/src/MSCC.Avalonia/`:** `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml` (PTT binding, tooltips and the SWR settings help text only), `App.axaml` (one style, section 3), and one **new** file `Services/WindowsSwrIniSync.cs`. **Do not edit** `Controls/UiChromeTheme.cs`, `MSCC.Core` (no protocol commands, no new opcodes; none are needed), the WPF client or anything under `mscc-ui/` (the server sources included: **no server change in this cmd**), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish or deploy scripts, the `.csproj` (no new packages).
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write). Tests use `%TEMP%\mscc-121-test\` only, through the `MSCC_HOST_CONFIG_DIR` override (section 2). The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; if anything other than your edits shows (his notes, `Avalonia.aip`), leave it unstaged.
>
> **Stop and report (do not work around):** a fix in this brief turns out to need a protocol change or a server change (say what and why; do not add it); a build fails for a reason outside the allowed files; the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of `2aa05be2` (Shack HEAD; Shack is 1 commit behind origin/main: do not pull, commit on the current HEAD and say so). Line numbers below are at that commit; search by text if they have moved. All IPs below are masked (`x.x.x.x`).

## Why (Stew, 2026-11-29 evening, 2200 m, Geminus, radio on Shack)

1. With the SWR meter **not enabled in Settings**, a high-SWR event on 2200 m brought up an Avalonia popup and the radio went back to RX. Stew: MSCC must not act on an SWR meter he never turned on.
2. After enabling the SWR meter for LF: on TX the meter face changes to FWD, but **TUN shows no forward power**.
3. When **WSJT-X keys the radio** (CAT), the meter does **not** change to FWD and the **PTT button only grays out**: no red text, no lit bar.

## What the logs show (Shack, `%LocalAppData%\MSCC-Avalonia\logs\mscc.log` and `server\logs\ms-sdr.log`, times ET)

- **The LF WiFi meter is on the network and ms-sdr listens to it on its own, from the first second.** `ms-sdr.log`: `Swr_wifi_meter_main STARTED. enable=1 port=6999 filter_ip=(any) timeout_ms=3000 to_gui=0`, `Swr_wifi. listening UDP 0.0.0.0:6999`, `meter source IP: x.x.x.x`. No `SWR_*` key exists in any server ini (`server\mscc.ini` has 7 lines: PROFICIO_SERIAL_NUMBER, MSCC_PORT, MSCC_IP, PROFICIO_DLL_PORT, PROFICIO_DLL_IP, PCB_VERSION, PROFICIO-MKII), so ms-sdr uses its built-in defaults: **meter on, readings not sent to the client** (`swr_wifi_meter.c` lines 47-54: `G_swr_wifi_enable = 1`, `G_swr_wifi_to_gui = 0`).
- `mscc.log`: from 16:54:50 on, ms-sdr sends the meter state (extended `0x0B` sub `0x0F`, `fault, online, IP`) once a second: `payload=0F-00-01-...` (12,320 of them). **Not one** forward/reflected/SWR packet (subs `0x0B`/`0x0C`/`0x0D`) arrives: those are only sent when `SWR_METER_TO_GUI=1`.
- **Item 1, the trip:** WSJT-X keys at 19:30:00 (`Processed TX set by server (0xBC): 1`). 19:30:40 the meter itself reports a fault: `SWR meter (ms-sdr 0x0F): fault=1 online=1`, then the client sends `Send CMD_SET_TX_ON (0xBA) PTT=OFF (0)` and ms-sdr's message `SWR METER FAULT | SWR=2.27  FWD=1.0W  REF=0.2W` pops the dialog. Again at 19:31:04: `SWR=2.79  FWD=0.6W  REF=0.1W`, TX ends 19:31:05.
- **The client meter was off at that time:** the client's own listener (`SwrMeterService`) never ran before 19:34:59. The first attempts are when Stew enabled it in Settings: 19:34:59, 19:35:28 and 19:36:54, each `SwrMeterService start error: Only one usage of each socket address ... is normally permitted.` (ms-sdr already owns UDP 6999 on this PC).
- **Item 2:** after 19:35, TUN presses (`Send set mode: TUNE`, `CMD_SET_RIG_TUNE 01`) while the meter shows fault=0 online=1, but no forward power can reach the client: its listener failed to bind and ms-sdr does not relay readings (`to_gui=0`). `ms-sdr.log` also shows `Swr_wifi_tune. /api?tune=1 ... meter has no tune flag (old firmware?)` on every TUN: the LF meter's firmware has no Tune Allowance (information for Stew; no code change).
- **Item 3:** each WSJT-X over is `0xBC: 1` ... `0xBC: 0` (19 overs logged). The client logs `TxSetByServer reported: True (server owns TX; PTT/TUN not mirrored)`; nothing else changes on screen.

## What the source shows (root cause per item)

### Item 1 -- the client acts on the meter even when the SWR meter is off in Settings (bug)

- The popup text comes from **ms-sdr** (`mscc-ui/windows-work-tree/ms-sdr-MKII/source/swr_wifi_meter.c` ~line 640: on the meter's fault edge, `Gui_Add_Message("SWR METER FAULT\nSWR=..  FWD=..W  REF=..W")`). The client shows it as a modal dialog for any text: `MainViewModel.cs` ~line 9435, `radio.ServerErrorReported` -> `MsccDialog.AlertAsync(text, "SWR METER FAULT")`. No check of `SwrEnabled`.
- The **drop to RX is the client**, not the server: `MainViewModel.cs` ~line 9119, `radio.RadioSwrMeterReported += r => { _swrFromMsSdr = true; OnSwrReading(r); }`, and `OnSwrReading` (~line 447) on the fault edge sets `PttOn = false`, `TuneMode = false`, calls `SetTransmitAsync(false)` (the logged `0xBA PTT=OFF`) and latches `_swrTxInhibited`. The relayed path never checks `SwrEnabled`; only the client's own UDP listener is gated by it.
- `UpdateShowExternalSwrFace` (~line 492) also shows the FWD face when `_swrFromMsSdr` is true even with `SwrEnabled` off, and every `0x0F` packet sets `_swrFromMsSdr`.
- **The reading was real, not garbage:** the meter measured SWR 2.27 at 1.0 W and set its own fault flag (its threshold is 2.0). The meter also has its **own hardware fault relay** (`swr-meter/HF_SWR_R4_1/HF_SWR_R4_1.ino` line 703, `mcp.digitalWrite(2, HIGH); // SWR Fault Relay ON`), so protection does not depend on MSCC. ms-sdr itself does not key the radio off on a WiFi meter fault (file header: "Display / telemetry only -- do not use WiFi SWR for hard TX foldback").
- **Decision:** with `SwrEnabled` off, MSCC does nothing about the WiFi meter: no forced RX, no TX inhibit, no modal popup, no FWD face; one warning line instead (section 1). With `SwrEnabled` on, the existing protection stays exactly as it is (popup + force RX + inhibit until the meter clears): that part is intended and correct.

### Item 2 -- no forward power on TUN (bug: two listeners on one PC, and ms-sdr does not relay)

- The meter sends its readings by UDP to port 6999. When the servers run on the same PC as the client (Stew's case: `LAUNCH_SERVERS=1`, host loopback), **ms-sdr and the client both try to listen on 6999**. ms-sdr binds with `SO_REUSEADDR` (`swr_wifi_meter.c` ~line 460) and wins; the client's `SwrMeterService.Start` (`MSCC.Core/Services/SwrMeterService.cs` line 46, `new UdpClient(new IPEndPoint(IPAddress.Any, _port))`) fails, or binds and gets nothing.
- ms-sdr can hand the readings on (`SWR_METER_TO_GUI=1` in `mscc.ini` -> subs `0x0B`/`0x0C`/`0x0D` every 500 ms, already decoded by `UdpRadioService.TryHandleExtendedSwrMeter`, ~line 2419), but the key is missing, so it defaults to 0.
- During TUN the face switches (`TuneMode` is in `UpdateShowExternalSwrFace`) but `SwrForwardWatts` stays 0. Not a cal problem: `power_cal.ini` / `amplifier_cal.ini` are not involved in the WiFi meter display, and the LF band index is not used on this path.
- **Fix without a protocol or server change:** ms-sdr already reads `SWR_METER=` and `SWR_METER_TO_GUI=` from `mscc.ini` (`swr_wifi_meter.c` `Parse_swr_wifi_record`, called from `main-controller.c` line 2926; `initialize_mscc` runs before the meter thread starts, confirmed in `ms-sdr.log`). The client writes those two keys into its own server `mscc.ini` before it launches the servers, and does not open its own listener when the servers are on this PC (section 2).

### Item 3 -- WSJT-X (CAT) PTT grays the button and does not move the meter (bug in the client display)

- ms-sdr tells the client when CAT/PTT-line TX starts and stops: `CMD_SET_TX_SET_BY_SERVER` (`0xBC`) 1/0 (`comm-port.c` lines 124, 144, 299). The client decodes it (`UdpRadioService.cs` ~line 1945) and sets `TxSetByServer` (`MainViewModel.cs` ~line 9200), on purpose **without** touching `PttOn` ("Ownership only. Do not light PTT/TUN").
- `CanUserControlTransmit` (~line 1276) is false while `TxSetByServer`, so the PTT command is disabled and `App.axaml` `^:disabled` (~line 473: `Opacity 0.45`, `UiBarTextDisabledBrush`) grays it. The red text and red bar come only from `Classes.mscc-tx-on="{Binding PttOn}"` (`MainWindow.axaml` line 1847), and `PttOn` stays false.
- `UpdateShowExternalSwrFace` looks at `PttOn || TuneMode` only, and `OnTxSetByServerChanged` (~line 1301) never calls it, so the meter stays on the S face.
- WPF (Ron's, read-only reference `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/ViewModels/MainViewModel.cs` line 7597) does the same "not mirrored" thing; this cmd makes Avalonia better than WPF here, it is not a port.
- **Fix:** display only. Server TX lights PTT (red text + red bar) and switches the meter face; the button stays locked against clicks while the server owns TX (section 3). The lock itself is correct: the client must not fight WSJT-X for PTT.

## Changes

### 1. SWR meter off = MSCC ignores the meter (`MainViewModel.cs`)

- In the `radio.RadioSwrMeterReported` handler: when `SwrEnabled` is false, do **not** call `OnSwrReading` and do **not** set `_swrFromMsSdr`. On a fault rising edge only (keep a private `bool` for the last relayed fault so it fires once per edge), `AppendLog` and set `StatusText` to exactly: `SWR meter reports a fault (SWR meter is off in Settings): MSCC did not stop TX. The meter's own relay still protects the radio.`
- In `radio.ServerErrorReported`: when the text starts with `SWR METER FAULT` and `SwrEnabled` is false, **no dialog**: log it and show the same warning in `StatusText`. Every other server message keeps its dialog. With `SwrEnabled` true nothing changes.
- `UpdateShowExternalSwrFace`: return false whenever `SwrEnabled` is false (drop the `&& !_swrFromMsSdr` escape).
- `OnSwrEnabledChanged` to false: clear `SwrFault`, `_swrFaultLatched`, `_swrTxInhibited`, zero the FWD/REF/SWR values, `_swrFromMsSdr = false`, then `UpdateShowExternalSwrFace()`. A disabled meter never leaves TX inhibited.
- Keep everything that happens with `SwrEnabled` true exactly as it is (popup, force RX, inhibit until the meter's fault clears, RESET).

### 2. FWD power through ms-sdr when the servers run on this PC (`Services/WindowsSwrIniSync.cs` new, `MainViewModel.cs`)

- New `[SupportedOSPlatform("windows")] public static class WindowsSwrIniSync` with `public static bool Apply(bool swrEnabled, out string message)`. Folder: same rule as `WindowsCommPortConfig.ConfigDirectory` (`%LocalAppData%\MSCC-Avalonia\server`, or `MSCC_HOST_CONFIG_DIR` when set; reuse that property). File `mscc.ini`.
- It sets two keys, in place, keeping every other line and its order, the `KEY=value;` form and CRLF: `SWR_METER=1;` or `SWR_METER=0;` (follows `SwrEnabled`) and `SWR_METER_TO_GUI=1;`. Add a missing key as a new last line. Match the key exactly at line start: `SWR_METER=` must not touch `SWR_METER_TO_GUI=`, `SWR_METER_PORT=` or `SWR_METER_IP=`; leave those two others alone. Write only if something changed (temp file + replace). If `mscc.ini` does not exist, do nothing (ms-sdr writes its own default). Never throws: any error returns false with a message.
- Call it on Windows, when the client is about to launch the servers itself (Launch Servers on), **before** the radio service starts them (the Connect path that ends in `UdpRadioService.StartAsync` / `LaunchSubsystems`; find it by `LaunchServers`). Log the message. When servers are not launched by the client (connect-only or another PC), do not write; log once `SWR meter: servers not launched by this client; their mscc.ini decides the relay`.
- `OnSwrEnabledChanged` while connected with client-launched servers: also call `Apply`; set `SwrStatusText` to `Saved. The server picks this up at the next Connect.` (the client-side gate from section 1 acts at once).
- `ApplySwrMeterSettings`: when the servers are on this PC (Launch Servers on, or the host is `127.0.0.1` / `localhost`), **do not start `_swrMeter`** (stop it if running); log `SWR meter: servers on this PC, readings come through ms-sdr` and set `SwrStatusText` to `Readings through the MSCC server (port 6999 is the server's)`. Otherwise keep today's behavior (the client listens; for a Windows client talking to a server on another PC). Re-run this when the host or Launch Servers setting changes (search the existing setters).
- Settings help text in `MainWindow.axaml` (~line 1774): replace with `External WiFi SWR (HF/LF). When the servers run on this computer, MSCC turns the server's meter link on or off with this box and the readings come through the server. Otherwise the meter must send UDP to this computer. Profile follows Proficio/Geminus. Only one meter powered at a time. IP is filled in from the first packet.`
- Report the FWD face full scale you find (the face caption says 0-10) and the value that appears on TUN in a `%TEMP%` unit test; do not change the scale.

### 3. Server/CAT TX lights PTT and moves the meter (`MainViewModel.cs`, `MainWindow.axaml`, `App.axaml`)

- Add `public bool PttLit => PttOn || TxSetByServer;` Raise `OnPropertyChanged(nameof(PttLit))` from `OnPttOnChanged` and `OnTxSetByServerChanged`.
- `OnTxSetByServerChanged`: also call `UpdateShowExternalSwrFace()`; when it goes false, call `MaybeZeroAlcMeterOnRx()` as the PTT-off path does.
- `UpdateShowExternalSwrFace`: `ShowExternalSwrFace = SwrFault || _swrFaultLatched || SwrTxRf || PttOn || TuneMode || TxSetByServer;` (after the `SwrEnabled` check from section 1).
- PTT button (`MainWindow.axaml` line 1847): `Classes.mscc-tx-on="{Binding PttLit}"`. Tooltip: `Transmit (PTT) for voice modes (USB/LSB/AM...). In CW, Proficio keys PA from the keyer/paddle line; host PTT does not drive CW RF. Red = transmitting: host PTT, or WSJT-X / CAT keyed the radio (then the button is locked until RX).` TUN stays bound to `TuneMode` (CAT TX is not TUNE).
- `App.axaml`, in the bar `ControlTheme`, **after** `^:disabled` (~line 473): add `^.mscc-tx-on:disabled` with `Opacity 1` and `Foreground {DynamicResource UiBarTextTxBrush}`, so a locked button that is transmitting stays red with its red bar. Check whether another `:disabled` setter (e.g. ~line 566, ContentPresenter) also overrides the foreground for this theme; if so add the matching `.mscc-tx-on:disabled` override there too and say which.
- Keep the click lock (`CanUserControlTransmit`) and keep the "server owns TX" behavior of `OnPttOnChanged` (no `SendPttAsync` while `TxSetByServer`).

## Verify

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings. Linux-path build with `-p:MsccWindowsAudio=false`: 0 errors (`WindowsSwrIniSync` is Windows-only and its call sites are guarded by `OperatingSystem.IsWindows()`).
- A throwaway test in `%TEMP%\mscc-121-test\` (not committed) with `MSCC_HOST_CONFIG_DIR` pointed there, on a copy of a 7-line `mscc.ini` like Shack's (masked IPs): (a) enabled -> both keys appended, other 7 lines byte-identical; (b) run again -> file not rewritten (timestamp unchanged); (c) disabled -> `SWR_METER=0;`, `SWR_METER_TO_GUI=1;` unchanged; (d) a file that already has `SWR_METER_PORT=6999;` and `SWR_METER_IP=x.x.x.x;` -> those untouched; (e) missing file -> nothing created, returns false with a message. Paste the output.
- Logic check (unit-style, no UI): feed `OnSwrReading`-path readings with `SwrEnabled` false and fault 0->1: `PttOn`/`TuneMode` unchanged, `_swrTxInhibited` false, no dialog, the warning text set once. Same with `SwrEnabled` true: today's force-RX behavior. `TxSetByServer` true -> `PttLit` true, `ShowExternalSwrFace` true (meter enabled); false -> both back. Paste the output.
- `git diff --name-only`: only the allowed files (paste it). `MSCC.Core`, `UiChromeTheme.cs`, `mscc-ui/`, `Avalonia.aip` untouched.
- **No live test on Shack** (nothing is launched or connected). Stew does the radio test below.

## Commit, then publish and deploy

Commit only, no push. `git add` the specific paths you changed (check `git status` first). Message: `Avalonia SWR meter: ignore the meter while it is off in Settings, FWD power through ms-sdr when servers run here, PTT lit and FWD face when WSJT-X keys`. Then, from `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it. Confirm after a successful deploy: new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`; no exe started. (The installer is compiled later by Stew in Actual Installer from `C:\mscc-avalonia`; no stage script.)

## Report back to Stew

Commit hash; files changed; the exact Connect-path line where `WindowsSwrIniSync.Apply` is called and how "servers on this PC" is decided; the `%TEMP%` ini test output (a-e); the logic check output; the `:disabled` override(s) added and where; the FWD face full scale; both build results; `git diff --name-only`; the publish and deploy summaries; confirmation that nothing was started, connected or opened on Shack and that Stew's files and `%LocalAppData%` are untouched.

## Not in this cmd

No server change (ms-sdr already reads both keys). No new protocol commands. No change to the meter firmware (the LF meter's missing Tune Allowance is a firmware matter; it is why a TUN into a bad match trips fast). No change to the protection while the meter is enabled. No WPF. No change to cal files or the meter scale. No installer or release.

## Stew's check (printable; Shack, 2200 m and 630 m, dummy load or the LF antenna)

- [ ] Close MSCC and any ms-sdr / mscc-recv / Mscc-trans in Task Manager **before** Build runs. After Build, launch from the **MSCC Avalonia** desktop icon.
- [ ] **Meter off:** Settings > SWR meter **unticked**. Connect. Press TUN on 2200 m: the meter stays **S-METER** (no FWD face). Open `%LocalAppData%\MSCC-Avalonia\server\mscc.ini` in Notepad: it ends with `SWR_METER=0;` and `SWR_METER_TO_GUI=1;`.
- [ ] **Meter off, fault:** (only if you can make one safely, e.g. TUN into a bad match) no popup, the radio is **not** forced to RX by MSCC, the status line shows `SWR meter reports a fault (SWR meter is off in Settings)...`. The meter's own relay still trips.
- [ ] **Meter on:** tick SWR meter (LF IP filled). Status reads `Readings through the MSCC server`. Disconnect and Connect again. `mscc.ini` now has `SWR_METER=1;`.
- [ ] **TUN on 2200 m:** meter face changes to **FWD / SWR** and shows forward power and SWR; release TUN: back to **S-METER**.
- [ ] **TUN on 630 m:** same.
- [ ] **WSJT-X keys the radio (2200 m):** **PTT shows red text and a red bar** (the button cannot be clicked while WSJT-X holds TX); meter face changes to **FWD / SWR** with power. When WSJT-X goes to RX: PTT back to normal, meter back to **S-METER**.
- [ ] **Your own PTT** (click PTT in USB): red as before; meter FWD; click again: RX, S-METER.
- [ ] **High-SWR trip, meter on:** popup `SWR METER FAULT` with SWR/FWD/REF, the radio goes to RX, PTT/TUN refuse until the meter clears (or RESET); after the clear, PTT and TUN work and **RX still works**.
- [ ] Untick the SWR meter while a fault is showing: the fault and the TX lock clear at once; PTT works.
