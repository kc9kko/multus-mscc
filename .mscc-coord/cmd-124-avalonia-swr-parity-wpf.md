# cmd-124 -- Avalonia SWR parity with WPF: forced RX with the meter unticked, meter by hostname, Linux SWR ini writer, startup-tune hardening

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files:** under `Avalonia/src/MSCC.Avalonia/`: `ViewModels/MainViewModel.cs`, `Services/WindowsSwrIniSync.cs`, `Services/LocalServerLauncher.cs` (only to call the new Linux writer before the servers start), `Services/StartupTune.cs` (only if a helper is needed for item 4), and **new** small files under `Services/`: `SwrIniText.cs` (shared line-edit logic, no OS types), `LinuxSwrIniSync.cs`, `SwrMeterHostResolver.cs`. Plus the report file `.mscc-coord/cmd-124-report.md`.
>
> **Do not edit** `Controls/UiChromeTheme.cs`, `Protocol/Opcodes.cs`, `MSCC.Core` (the `SwrMeterIpFilter` property is already a `string?`; set it from the view-model with the resolved IP -- no Core change), the WPF client or anything under `mscc-ui/` (server sources included: **no server change**), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish or deploy scripts, the `.csproj` (no new packages). **No new protocol command.**
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write). Desk tests use `%TEMP%\mscc-124-test\` only: fake `mscc.ini` files for the Windows and Linux writer logic (call the shared `SwrIniText` functions on strings / temp files; never resolve the real Windows `ConfigDirectory` or the real `~/.local/mscc`), and a **fake resolver** for the hostname cache (no real DNS needed). The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; anything other than your edits stays unstaged.
>
> **Stop and report (do not work around):** a fix needs a new protocol command, a server change, or a `MSCC.Core` change (say what and why); a build fails for a reason outside the allowed files; the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of `1d68f1fc` (cmd-123 pushed, merged with Ron's R11-30-2; Shack even with `origin/main`). Line numbers are at that commit; search by text if they moved. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so. IPs are masked (LF meter `x.x.x.96`, HF meter `x.x.x.99`).

## Why (Stew, 2026-11-30)

- Ron's note `.mscc-coord/NOTE-FOR-STEW-SWR-METER-OFF-FORCED-RX-2026-11-30.md`: without an amplifier the meter's own relay may switch nothing, so MSCC's forced RX can be the only protection. WPF keeps the forced RX with the meter box unticked. **Stew agrees.** A router can also hand the meter a new IP; then MSCC's meter display breaks, but the trip must still protect the radio.
- WPF R11-30-1 (`a5a13678`): a meter entered by **name** (`hf-swr-meter.local`) was compared raw with the meter's IP, so every report was dropped (no FWD/SWR, no RESET, server kept TX blocked). Avalonia has the same bug today (`PushActiveSwrMeter` / `ConnectAsync` push `ActiveSwrMeterIp()` raw into `SwrMeterIpFilter`).
- Linux: Avalonia has no SWR ini writer, so SWR_METER_IP / SWR_METER_TO_GUI are never set when this client launches the local servers.
- cmd-123 report: `_startupTuneSent` is cleared in `Disconnect` only; a mid-session illegal-frequency correction is display-only after the startup tune has been sent.

## Rules (definite)

**Rule 1 -- SWR fault protection does not depend on the Settings meter box.**
- A fault relayed by ms-sdr (0x0F fault=1, or a `SWR METER FAULT` server message) **always** forces RX once per latch (PTT off, TUN off, `SetTransmitAsync(false)`), sets the TX inhibit, shows the red RESET, and opens the **single** non-blocking SWR METER FAULT popup per latch (cmd-121b dedupe unchanged). Clear rules stay as cmd-121b (3 s of confirmed no-fault, or meter quiet 3 s).
- **Readings (match WPF):** relayed ms-sdr readings (0x0B/0x0C/0x0D/0x0F) are **always** applied and shown on the FWD/SWR face, ticked or not (WPF: `RadioSwrMeterReported` sets `_swrFromMsSdr` and calls `OnSwrReading`; `UpdateShowExternalSwrFace` shows the face when `Enabled || _swrFromMsSdr`). The Settings box controls only the **client's own UDP listener** (servers on another PC): ticked = listen on the port, unticked = no client listener. Unticking no longer clears a live latch (`ClearSwrWhileMeterOff` must not drop `_swrFaultLatched` / `_swrTxInhibited` while the meter still reports a fault).
- Remove `SwrIgnoredFaultWarning` and every `if (!SwrEnabled) return;` gate on the relayed fault/reading path (`OnRadioSwrMeterReported`, `OnServerErrorReported`, `OnSwrFaultDialogClosed`, `ApplySwrReading`, `UpdateShowExternalSwrFace`).
- **Server ini (Windows and Linux writer):** the client **never writes `SWR_METER=`** any more. It leaves that line exactly as it is (missing line = ms-sdr default on). It writes `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=<resolved IP or empty>;` only. To make ms-sdr ignore the meter completely, the operator sets `SWR_METER=0;` in the server `mscc.ini` **by hand** (Ron's note). When the writer sees `SWR_METER=0;`, it logs and shows once in the SWR status line: `Server mscc.ini has SWR_METER=0: ms-sdr will not watch the meter and MSCC will not trip on high SWR.` It does not change it.

**Rule 2 -- Meter entered by name.**
- New `Services/SwrMeterHostResolver.cs` (shared, no Windows types): if the active meter setting parses as an IP, use it as is. Otherwise resolve it in the background (`Dns.GetHostAddressesAsync`, first IPv4) with a **5-minute cache** per name, never on the UDP thread. The resolver takes an injectable lookup function so the desk test uses a fake.
- **Filter:** `SwrMeterIpFilter` = resolved IP. Until a name is resolved, or if the lookup fails: **no filter** (null: accept every meter, as before). Log once per result: `SWR meter: <name> = <ip> (active meter)` or `SWR meter: <name> could not be looked up; taking every meter`. When a lookup finishes, push the new filter to `_radio`.
- **RESET (HTTP `GET /api?action=reset`):** use the resolved IP; if not resolved, use the name as typed (the HTTP client resolves it itself). The 0x2E fallback through ms-sdr is unchanged.
- **Server ini `SWR_METER_IP=`:** resolved IP only. If the name is not resolved when the ini is written, write `SWR_METER_IP=;` (any meter) and log `SWR meter: <name> not resolved; SWR_METER_IP left empty (any meter)`. On Connect with Launch Servers, wait up to **2 s** for a pending lookup before writing the ini, then continue.

## Changes

### 1. Forced RX with the meter unticked (Rule 1)
`ViewModels/MainViewModel.cs` SWR block (~380-830): apply Rule 1. Keep the client listener logic in `ApplySwrMeterSettings` (servers on this PC = no listener; else ticked = listen, unticked = stop). Keep cmd-121b's one-popup-per-latch, RESET, and clear rules. Keep `AppendLog("SWR FAULT — forced RX / PTT off (reset meter when RF is low)")`.

### 2. Shared ini line logic, Windows writer
- New `Services/SwrIniText.cs`: pure string in / string out (keep BOM handling, line endings, other keys and order, `SWR_METER_PORT` untouched, longer keys not matched by `SWR_METER=`). Returns the new text, whether it changed, and whether `SWR_METER=0;` was seen.
- `Services/WindowsSwrIniSync.cs`: drop the `swrEnabled` → `SWR_METER=` write; call `SwrIniText` for `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=`. Same file location, same "does nothing when mscc.ini is missing", same atomic replace.

### 3. Linux SWR ini writer
- New `Services/LinuxSwrIniSync.cs`: edits the **real** `~/.local/mscc/mscc.ini` (Ubuntu and Pi server config) through `SwrIniText`, same Rule 1 / Rule 2 keys. Atomic write (temp + rename in the same folder), keeps file mode/owner, does nothing if the file is missing.
- Call it **only** from the Linux launch path (`EnsureLocalServersAsync` in `MainViewModel.cs`, just before `mscc-desktop-ctl start` / `mscc start`), and **only** when this client is about to launch the servers (not when `LocalServerLauncher.AllRunning()` → connect only). No other code opens `~/.local/mscc`. This is a deliberate exception to the 2026-11-05 "this client never opens the host folder" rule, by Stew's decision; state it in a code comment and in the report.
- Not smoke-tested on the radio here; Stew smoke-tests it on `ubuntu-stew` in the cmd-125 flavors pass.

### 4. Startup-tune hardening (from cmd-123)
- Set `_startupTuneSent = false` (and `_fwRadioModelApplied = false`) at the **start** of `ConnectAsync`, next to the other per-connect resets, and on the window-close path (`PrepareForCloseAsync`).
- Mid-session: after the startup tune has been sent, a `FrequencyReported` that `StartupTune.IsIllegal` flags for this personality must **send** the correction through `SelectBandAsync` with the band key for the legal target (`LAST_LF` / `LAST_HF` or the ship default, the same target `RetuneIfIllegalForRadioPersonalityAsync` computes). Once per illegal episode (a flag cleared when a legal frequency is reported), not on every report. Before the startup tune is sent, behavior stays as cmd-123.

### 5. Desk tests (`%TEMP%\mscc-124-test\` only)
- `SwrIniText`: fake Windows ini (CRLF, BOM) and fake Linux ini (LF): `SWR_METER=` line untouched in all cases (`=1`, `=0`, missing); `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=` added/updated; `SWR_METER_PORT=` and other keys unchanged; `SWR_METER=0;` detection true.
- Resolver with a fake lookup: IP passes through; name → IP cached (second call within 5 min does not call lookup); expiry after 5 min (fake clock); failed lookup → null filter; RESET target = resolved IP, else the name; ini value = resolved IP, else empty.
- Rule 1 logic (a small helper or the view-model logic extracted if needed): unticked + relayed fault → forced RX once, one popup; second fault packet → no second popup or PTT off; ticked path unchanged.
- Startup tune: flag reset at connect start; illegal mid-session report after startup → exactly one band send via the `SelectBandAsync` path; next illegal report in the same episode → no send.

## Verify
- `dotnet build Avalonia\MSCC.Avalonia.sln -c Release` and `-p:MsccWindowsAudio=false` (Linux path compile): 0 errors, no new warnings.
- `git status --short` shows only allowed files.
- Desk tests pass; output in the report.

## Commit, publish and deploy, then the report file
1. Commit the code (commit only, no push; `git add` specific paths). Message: `Avalonia SWR: forced RX with the meter unticked, meter by hostname, Linux SWR ini writer, startup-tune hardening`.
2. From `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it (still write the report, step 3).

3. Write your **full report** to `.mscc-coord/cmd-124-report.md`: code commit hash; files changed; the exact Rule 1 and Rule 2 behavior as built (with line references); the ini writer key handling; the Linux call site; the startup-tune changes; test outputs; both builds; `git diff --name-only`; publish and deploy summaries (new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`); confirmation that nothing was started, connected or opened on Shack and that `%LocalAppData%` and `~/.local/mscc` were not touched by tests. Commit it on its own (`git add .mscc-coord/cmd-124-report.md`; message `cmd-124 report`). No push.
4. **Reply in chat with only:** the report commit hash and the path `.mscc-coord/cmd-124-report.md`.

## Not in this cmd
No server change (the Windows ms-sdr session-release port is separate). No protocol command. No WPF. No meter firmware. No installer or release. No change to the cmd-121b popup and clear rules.

## Stew's check (printable; Shack, then ubuntu-stew in cmd-125)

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
