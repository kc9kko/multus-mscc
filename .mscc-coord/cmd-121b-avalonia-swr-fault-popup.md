# cmd-121b -- Avalonia SWR fault: one popup at most (never stacked, never blocking), RESET that reaches the right meter, no fault flapping from a second meter

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files:** under `Avalonia/src/MSCC.Avalonia/`: `ViewModels/MainViewModel.cs`, `MsccDialog.cs`, `Services/WindowsSwrIniSync.cs`, `Views/MainWindow.axaml` (the meter `Fault` binding only, section 4); under `Avalonia/src/MSCC.Core/`: `Services/UdpRadioService.cs` and `Services/IRadioService.cs` (one client-side filter property, section 2; **no opcode, no new protocol command, no wire change**); plus the report file `.mscc-coord/cmd-121b-report.md`. **Do not edit** `Controls/UiChromeTheme.cs`, `Protocol/Opcodes.cs`, the WPF client or anything under `mscc-ui/` (the server sources included: **no server change**), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish or deploy scripts, the `.csproj` (no new packages).
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write). Tests use `%TEMP%\mscc-121b-test\` only (`MSCC_HOST_CONFIG_DIR` override for the ini test). The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; anything other than your edits (his notes, `Avalonia.aip`) stays unstaged.
>
> **Stop and report (do not work around):** a fix here turns out to need a new protocol command or a server change (say what and why; do not add it); a build fails for a reason outside the allowed files; the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of `ed83a81a` (cmd-121 Build `3b22a9f6` + report). Line numbers below are at that commit; search by text if they have moved. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so. IPs are masked: the LF meter is `x.x.x.96`, the HF meter `x.x.x.99`.

## Why (Stew, 2026-11-29 20:41 ET, after cmd-121)

TUN and WSJT-X now work. On a high-SWR event with the SWR meter **on**, Avalonia opened **about 20 SWR METER FAULT popups**. Each popup is modal and takes over MSCC, so he could not click anything, including MSCC's RESET. Only resetting the meter by hand stopped them, then he closed ~20 windows.

**Wanted:** exactly one popup. He closes it, the main window is usable, he presses MSCC's RESET, the meter clears, TX works again.

## What the logs show (Shack, `logs\mscc.log` 20:40:57-20:42:51 ET, `server\logs\ms-sdr.log`)

- ms-sdr started with `SWR_METER: 1`, `SWR_METER_TO_GUI: 1`, `filter_ip=(any)`. **Two meters are powered and both send to UDP 6999:** `ms-sdr.log` prints `Swr_wifi. meter source IP:` alternating `x.x.x.96` / `x.x.x.99` twice a second from 20:40:57 on; TUN sends `/api?tune=1` once to `.96` and once to `.99`.
- 20:41:43 TUN: the **LF meter (.96)** trips: `Swr_wifi. FAULT latched. fwd=0.60 ref=0.30 swr=4.41`, client `SWR meter (ms-sdr 0x0F): fault=1 ... ip=x.x.x.96`, `Send CMD_SET_TX_ON (0xBA) PTT=OFF`, popup 1.
- From then on, every second: a packet from the **HF meter (.99)**, never faulted, gives `fault cleared` / `0x0F fault=0 ip=x.x.x.99`; the next from **.96**, still latched, gives `FAULT latched` + a new `SWR METER FAULT | SWR=1.00 FWD=0.0W REF=0.0W` message + another `0xBA PTT=OFF` + **another popup**. Count in `mscc.log`: 20 `0x0F` fault=1 from `.96`, 25 fault=0 from `.99`, 98 fault=0 from `.96` after Stew reset the meter by hand; about 20 server messages, so about 20 popups.
- **No RESET was ever sent:** no `Send CMD_SWR_METER_RESET (0x2E)` and no `SWR RESET` line in the log. The click never reached MSCC.

## Root cause (plain words)

1. **The fault flaps because ms-sdr listens to both meters at once.** With no `SWR_METER_IP=` in `mscc.ini`, ms-sdr takes every packet on 6999 (`swr_wifi_meter.c`, "Optional fixed IP filter from mscc.ini": only when `G_swr_wifi_meter_ip` is set). The HF meter's "no fault" and the LF meter's "fault" arrive in turn, so ms-sdr and the client see fault, clear, fault, clear... and every new "fault" is a new popup and a new force-RX. `WindowsSwrIniSync.cs` (cmd-121) writes `SWR_METER` and `SWR_METER_TO_GUI` only and leaves `SWR_METER_IP` alone; and it runs only when the client launches the servers (`MainViewModel.cs` ~line 2105, `launchSubsystems`), while this session was connect-only ("Launch Servers was off").
2. **Every server message opens a new dialog, with no dedupe or latch.** `OnServerErrorReported` (`MainViewModel.cs` ~line 514) calls `MsccDialog.AlertAsync(text, "SWR METER FAULT")` for each message. `MsccDialog.ShowAsync` (`MsccDialog.cs` ~line 135) uses `await win.ShowDialog(owner)`: **modal**, so the main window and its RESET cannot be clicked, and the dialogs stack.
3. **RESET is hard to reach even without dialogs.** The red RESET is the meter reading itself (`AnalogSMeterControl.axaml.cs` ~line 196, `OnReadingPressed`: works only `if (Fault)`), and `Fault` is bound to `SwrFault` (`MainWindow.axaml` line 206), which flips with every packet. Half the time the RESET is not there.
4. **The existing RESET path (existing commands only):** `ResetSwrFaultAsync` (`MainViewModel.cs` ~line 599). When ms-sdr relays the meter (`RadioSwrMeterViaServer`), it sends **`CMD_SWR_METER_RESET` (0x2E)** to ms-sdr (`UdpRadioService.cs` line 1232), and ms-sdr sends `GET http://<meter>/api?action=reset` to its **last learned source IP**. With two meters that IP flips, so half the time the reset goes to the HF meter, which has no fault. Otherwise the client sends the same HTTP GET itself (`SwrMeterService.ResetFaultAsync`). **The meter clears only with no RF (FWD < 0.1 W)**, and its own fault relay stays latched until that reset: clearing on the meter side always needs that reset (HTTP `/api?action=reset`, or the meter's own button). MSCC can send it with existing means; no new command is needed.

## Changes

### 1. One SWR fault dialog, never stacked, never blocking (`MsccDialog.cs`, `MainViewModel.cs`)

- `MsccDialog`: add `public static Task AlertNonModalAsync(string message, string title)`: the same window and look as `AlertAsync`, shown with `win.Show(owner)` (owned, stays above the main window, **does not block it**); completes when the window closes (OK, Esc, X). Other dialogs keep `ShowDialog` unchanged.
- `MainViewModel`: `private bool _swrFaultDialogOpen;` and `private bool _swrFaultAnnounced;` (the current latch already has its popup).
- `OnServerErrorReported`: for a text starting with `SWR METER FAULT` with the meter on: if `_swrFaultDialogOpen` or `_swrFaultAnnounced` -> **no dialog**, update `StatusText` with the first line plus the SWR/FWD/REF line and log it. Otherwise set both flags, open `AlertNonModalAsync`, and on close run `OnSwrFaultDialogClosed()` (section 3). Other server messages: unchanged.
- `_swrFaultAnnounced` is reset to false **only** by a confirmed clear (section 3). So: one popup per fault; after Stew closes it, no new popup for the same latched fault; a new popup only after the fault has cleared and the meter faults again.
- The force-RX in `ApplySwrReading` also fires once per latch: on a fault edge while `_swrFaultLatched` is already true, do not send `SetTransmitAsync(false)` again; log once.

### 2. Listen to the active meter only (`WindowsSwrIniSync.cs`, `UdpRadioService.cs`, `IRadioService.cs`, `MainViewModel.cs`)

- **Server side through the ini (existing key, no server change):** `WindowsSwrIniSync.Apply` also writes `SWR_METER_IP=<active profile IP>;` (`ActiveSwrMeterIp()`: LF IP on Geminus, HF IP on Proficio), or `SWR_METER_IP=;` when that IP is empty (ms-sdr then takes any source, as today). Same in-place rules as cmd-121: exact key at line start, other lines untouched, write only on change. Call it at Connect whenever `SwrServersOnThisPc()` on Windows (launched **or** connect-only); for connect-only log `SWR meter: mscc.ini updated; the server uses it at its next start.` Also call it when the LF/HF IP or the radio model changes.
- **Client side, for at once and for servers not restarted yet:** `IRadioService`/`UdpRadioService`: `string? SwrMeterIpFilter { get; set; }`. In `TryHandleExtendedSwrMeter` (~line 2420), when the filter is set: hold the SWR/FWD/REV values from subs 0x0D/0x0B/0x0C (ms-sdr sends them just before the 0x0F of the same meter packet) and publish one reading at the 0x0F; a 0x0F whose IP is not the filter IP drops those held values and the 0x0F itself (log the first drop per IP: `SWR meter: ignoring meter x.x.x.x (not the active LF/HF meter)`). Filter empty: today's behavior. The VM sets the filter from `ActiveSwrMeterIp()` on Connect and on IP/model change.
- Settings help text stays; add to the status line on the first drop: `Two SWR meters are on. MSCC uses the <LF|HF> meter only.`

### 3. Clear on close or RESET, only when the meter agrees (`MainViewModel.cs`)

- Keep the last relayed fault state of the active meter (`_swrMeterReportsFault`, from section 2's filtered readings) and the time of the last report.
- **Confirmed clear** = the active meter reports `fault=0` for 3 s (3 reports) in a row. Only then: `_swrFaultLatched = false`, `_swrTxInhibited = false`, `SwrFault = false`, `_swrFaultAnnounced = false`, log `SWR fault cleared -- TX re-enabled`. A single `fault=0` packet no longer clears anything.
- `OnSwrFaultDialogClosed()` and the RESET press both run the same check: if the active meter's latest report is `fault=0` (confirmed as above, or meter offline), clear as above. If it still reports a fault: keep TX inhibited and set `StatusText` to exactly `Reset the SWR meter`. Never reopen the dialog from here.
- RESET (`ResetSwrFaultAsync`), existing commands only: if `ActiveSwrMeterIp()` is set and the servers are on this PC, send the HTTP `GET http://<active IP>/api?action=reset` directly (`_swrMeter.ResetFaultAsync`, the exact meter); if that fails, or no active IP is known, send `CMD_SWR_METER_RESET` (0x2E) through ms-sdr as today. Before either, make sure PTT and TUN are off (the meter resets only with no RF). After the send, wait for the next reports and run the check above; while the meter still reports a fault, `StatusText` = `Reset the SWR meter`.

### 4. RESET stays clickable for the whole latch (`MainWindow.axaml`, `MainViewModel.cs`)

- Add `public bool SwrFaultShown => SwrFault || _swrFaultLatched;` (raise on both changes) and bind the meter `Fault="{Binding SwrFaultShown}"` (line 206). The red RESET then stays on the meter until a confirmed clear, and a click always reaches `ResetSwrFaultAsync`.

## Verify

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings; Linux-path build with `-p:MsccWindowsAudio=false`: 0 errors.
- Throwaway tests in `%TEMP%\mscc-121b-test\` (not committed), output pasted into the report:
  - **Replay of Stew's sequence** (from the log above): fault=1 from `.96`, then alternating `.99` fault=0 / `.96` fault=1 for 20 s. With the filter = `.96`: one dialog request, one `SetTransmitAsync(false)`, no clear, `_swrFaultAnnounced` stays true. Without a filter: still one dialog request (dedupe), no confirmed clear (the 3 s rule).
  - 20 `SWR METER FAULT` server messages in a row: exactly one dialog request, 19 status updates.
  - Dialog closed while the meter reports fault=1: TX stays inhibited, `StatusText == "Reset the SWR meter"`, no new dialog. Then 3 s of fault=0: cleared, `_swrFaultAnnounced` false; a new fault -> one new dialog.
  - RESET with the active IP set: the HTTP reset goes to the active IP (mock), not to the last learned IP.
  - Ini: `SWR_METER_IP=` written for LF/HF and empty; other lines byte-identical; no rewrite when unchanged.
- `git diff --name-only`: only the allowed files (paste it). `Protocol/Opcodes.cs`, `UiChromeTheme.cs`, `mscc-ui/`, `Avalonia.aip` untouched.
- **No live test on Shack.** Stew does the radio test below.

## Commit, publish and deploy, then the report file

1. Commit the code (commit only, no push; `git add` specific paths). Message: `Avalonia SWR fault: one non-blocking popup per latch, active meter only (SWR_METER_IP + client filter), clear on close/RESET only when the meter agrees`.
2. From `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it (still write the report, step 3).

3. Write your **full report** to `.mscc-coord/cmd-121b-report.md`: code commit hash; files changed; the exact lines of the dialog dedupe, the filter and the clear check; the test outputs; both build results; `git diff --name-only`; the publish and deploy summaries (new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`); confirmation that nothing was started, connected or opened on Shack and that Stew's files and `%LocalAppData%` are untouched. Commit it on its own (`git add .mscc-coord/cmd-121b-report.md`; message `cmd-121b report`). No push.
4. **Reply in chat with only:** the report commit hash and the path `.mscc-coord/cmd-121b-report.md`.

## Not in this cmd

No server change, no new protocol command, no meter firmware change. No change to the protection itself (a fault still forces RX once and inhibits TX until a confirmed clear). No change to other dialogs. No WPF. No installer or release.

## Stew's check (printable; Shack)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon, SWR meter **on**, LF IP filled, Connect.
- [ ] **Best: power only the meter for the radio in use.** If both stay on, the status line says `Two SWR meters are on. MSCC uses the LF meter only.` (after one server restart, `mscc.ini` has `SWR_METER_IP=x.x.x.96;`).
- [ ] Make a high-SWR trip (TUN into a bad match): **exactly one** SWR METER FAULT popup; the radio goes to RX; the meter shows the red **RESET** and keeps showing it.
- [ ] Leave the popup open: the main window still clicks (tabs, buttons). No second popup appears, however long you wait.
- [ ] Close the popup: no new popup. Status line: `Reset the SWR meter`. PTT/TUN stay blocked.
- [ ] Click the red **RESET** on the meter (PTT off): the meter clears, the RESET goes away within a few seconds, PTT/TUN work again.
- [ ] Trip it again: **one** new popup (a new fault, after the clear).
- [ ] WSJT-X TX and TUN still show FWD power and the PTT light as after cmd-121.
