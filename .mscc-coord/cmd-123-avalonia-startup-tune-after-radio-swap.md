# cmd-123 -- Avalonia: send the startup tune after a radio swap

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files:** `Avalonia/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`, and one new small helper under `Avalonia/src/MSCC.Avalonia/` (Services or ViewModels) if that keeps the desk test off the full window; plus the report file `.mscc-coord/cmd-123-report.md`. **Do not edit** `Controls/UiChromeTheme.cs`, `Protocol/Opcodes.cs`, the WPF client or anything under `mscc-ui/` (the Windows server sources included: **no server change, no `startup.ini` format change**), `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish or deploy scripts, or the `.csproj` (no new packages). **No new protocol command.** Shared Avalonia code only (the same path must work on Linux too: no Windows-only types in the new logic).
>
> **Scope change (read this, do not edit the old brief).** cmd-122 ended with "Next: cmd-123" for Avalonia forced RX on an SWR fault (even when the Settings meter box is unticked) and SWR meter hostname lookup. Those items, plus the Linux SWR ini writer, are now **cmd-124**. This cmd-123 is the startup-tune fix only. Leave `.mscc-coord/cmd-122-avalonia-skin-spectrum-colors.md` as written.
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write). Desk tests use `%TEMP%\mscc-123-test\` only. The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; anything other than your edits (his notes, `Avalonia.aip`) stays unstaged.
>
> **Stop and report (do not work around):** a fix here turns out to need a new protocol command or a server / `startup.ini` change (say what and why; do not add it); a build fails for a reason outside the allowed files; the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of `06be715d` (cmd-122 Build + report; Shack already matches `origin/main`). Line numbers below are at that commit; search by text if they have moved. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so.

## Why (Stew, 2026-11-30, morning ET)

Stew closes MSCC, powers off the HF radio (Proficio), powers on the LF radio (Geminus), and opens MSCC. The client shows the correct LF frequency, but the radio is not actually on that band. He has to click **2200M** or **630M** to hear the band relay click and to get the radio to tune. The same thing happens going LF to HF.

**Wanted:** on first start after a radio swap, MSCC must actually tune the radio to the frequency it is showing, so the relay clicks at startup and the SA shows a signal at that frequency. Same-radio restart must still come up on the last frequency. Band buttons stay as they are.

## What the logs show (Shack, 9:16:47-9:17:06 America/New_York, 30 Nov 2026)

Read-only look at `%LocalAppData%\MSCC-Avalonia\logs\mscc.log` and `server\logs\ms-sdr.log` / `sdrcore-trans.log` after Stew's report. IPs are not needed here (local servers).

- 9:16:47 -- this client launched the servers; 2 s settle; then 0xFE (GUI ready).
- 9:16:49 -- FW 2.156 (Geminus). ms-sdr `Apply_Appliance_Startup` read `startup.ini` `FREQUENCY=7074000` (the last HF / 40 m session) and sent `CMD_SET_SDR_CORE_BAND` 40 to the cores. The Geminus was parked on 40 m.
- 9:16:50 -- client processed 0xF6 startup band 40 and 0xBB display freq 7,074,000. `ConnectAsync` was still inside `WarnIfServerExitedAsync` (a 3 s wait that only ends early if a server has already exited). `IsConnected` was still false.
- 9:16:52 -- that wait ended, `IsConnected = true`, and only pan / smoothing / audio / NB went out. No 0xB6.
- 9:17:03 -- first tune on the wire: 474,200 Hz + USB + Lo/Hi/CW filters (the exact `SelectBandAsync` sequence). Core band 630; that is when the relay would click.
- 9:17:06 -- the same sequence at 136,000 Hz (2200 m click).

The 9:17:03 and 9:17:06 bursts are Stew clicking band buttons, not an automatic tune.

## Root cause (plain words)

Connect does not send frequency. That is intentional (cmd-091, WPF parity): "Server state wins. ms-sdr sends its saved values after 0xFE; the client shows those reports. Send only what WPF sends at start" (`ConnectAsync`, 2337-2344). After 0xFE the server reports its saved band and freq (0xF6 / 0xBB). The client treats those as display-only (`UdpRadioService.cs` 1810-1847; comments at 8266 and 9337: do not `LoadLastUsed`, that would send a tune).

The only automatic correction for a radio swap is `RetuneIfIllegalForRadioPersonalityAsync` (`MainViewModel.cs` 8359-8389): if the reported freq is illegal for the FW personality (Geminus: freq >= 1,800,000; Proficio: freq > 0 and freq < 1,800,000; idle 0 is legal and must wait for a real VFO report), retune to `LAST_LF` / `LAST_HF` (or the ship default) via `ApplyFrequencyAsync(..., "fw-personality")`. It is called from `ApplyRadioModelFromFirmware` (8320-8332) and from `FrequencyReported` once `_fwRadioModelApplied` is true (9341-9342).

That safety net updates the screen and then drops the send:

1. Firmware 2.156 arrives first (`FrequencyReported` has not run). `_frequencyHz` is still 0, which is treated as legal, so no tune.
2. 0xBB 7,074,000 arrives about a second later, still during `WarnIfServerExitedAsync` (`ConnectAsync` 2322-2333; the wait itself is 2364-2393). `FrequencyReported` (9320-9342) posts to the UI thread (`PostToUi` 9905-9908), which runs during that `await`. `_fwRadioModelApplied` is already true, so `RetuneIfIllegal` sees 7.074 MHz as illegal for Geminus and calls `ApplyFrequencyAsync(LAST_LF, "fw-personality")`.
3. `ApplyFrequencyAsync` (7533-7568) writes the VFO and `BandText` first, then hits `if (_radio == null || !IsConnected) { ScheduleSaveClientSettings(); return; }`. The UDP service is already started (`SetFrequencyAsync` only needs `_started`, `UdpRadioService.cs` 720-724). Only the Connect flag is still false. The display shows the correct LF frequency; 0xB6 is never sent.
4. After `IsConnected` becomes true, Retune is not run again. `_frequencyHz` is already `LAST_LF` (legal), so a later Retune would no-op.

`SetFrequencyAsync` has no skip-if-same. The drop is that `IsConnected` guard. LF to HF is the same path with the illegal check flipped.

A band-button press works because it happens after `IsConnected` is true. `SelectBandAsync` (8054-8116) sends `CMD_SET_MAIN_FREQ` (0xB6), `CMD_SET_MAIN_MODE` (0xB7), and the last-used filters (0xD0 / 0xD1 / 0xDB). There is no separate band-relay opcode from the client. ms-sdr queues `SetHWLO_queue` (`main-controller.c` 2135-2146), which sends `CMD_SET_SDR_CORE_BAND` (0x53) when the band changes (`main.c` 939-943). That is the relay click.

ms-sdr has one `startup.ini` (FREQUENCY + MODE only, not per HF/LF). After an HF session it still holds the HF freq; `Apply_Appliance_Startup` applies that to the new radio and reports it to the GUI. The client Retune is supposed to fix the personality mismatch. It only updated the screen. **Do not change the server or `startup.ini`.** This cmd fixes the client send.

WPF has the same Retune and the same "do not send on a server freq/band report" rule, but `StartRadioService` has no 3 s server-exit wait, and `TuneToFrequency` always calls `SetFrequencyAsync` once the service is started. WPF would have sent `LAST_LF` when 7.074 MHz was reported. Do not edit WPF.

## Changes

### 1. Once-per-connect startup tune (the wire send)

After `IsConnected = true` **and** the FW radio model is known, **and** a real VFO frequency is known (`_frequencyHz` or the active VFO > 0), run this **once per connect**:

1. Run the existing `RetuneIfIllegalForRadioPersonalityAsync` check (so an illegal reported freq becomes `LAST_LF` / `LAST_HF`, or the ship default, and the mode follows that personality last-used mode). If the freq is already legal for this model, leave it as it is.
2. Force-send the **current** VFO frequency + mode + last-used filters for that band, using the **same command sequence as `SelectBandAsync`**: 0xB6, 0xB7, and 0xD0 / 0xD1 / 0xDB when last-used filter values exist. Bypass any "already equal" / "already showing this freq" logic. This send must go out even if Retune just wrote `LAST_LF` onto the display, and even if the display already matches the server report (same-radio restart).
3. Log one line, exactly this shape: `Startup tune sent: <freq> <mode> (connect)` (freq in Hz).

**When it runs:** whichever of `IsConnected = true` and "FW radio model is known" comes last. If both are true but the VFO is still 0 (firmware arrived before the first 0xBB), do **not** send 0; arm the same once-per-connect work to run on the first `FrequencyReported` with hz > 0, then do steps 1-3. The `FrequencyReported` path may still call Retune as it does today; that must not produce a second wire send. One startup tune per connect, no repeats when more freq or FW reports arrive.

**Reset:** clear the once-per-connect flag on disconnect (next to `_fwRadioModelApplied = false` at 2449), so the next Connect sends again.

Do not add this send to the existing "only pan / smoothing / audio / NB at connect" list as a bare `SetFrequency` that skips mode and filters. Use the band-button sequence.

### 2. `ApplyFrequencyAsync` before `IsConnected` (definite behavior)

**Rely on section 1 for the wire send.** When `ApplyFrequencyAsync` is called with a connect-safety reason (`"fw-personality"`) before `IsConnected` is true:

- It may still update the local VFO and `BandText` (so the operator can see the legal `LAST_*` frequency immediately).
- It must **not** send, and must **not** log `Sent VFOA freq ...` (that line means the radio was tuned; it was not).
- It must **not** queue a second send of its own. The one wire send is the once-per-connect force-send in section 1, which runs after `IsConnected` is true and will send the current VFO (already corrected by Retune if needed).

Do not leave the Connect path in a state where Retune has moved the display to a legal `LAST_*` value and nothing later force-sends it.

### 3. What not to change

No new protocol command. No `startup.ini` format change. No server edits. No WPF, `rpi/`, `Solidus/`, or `UiChromeTheme.cs` edits. Avalonia stays 1.8.0. cmd-121 / cmd-121b SWR behavior and cmd-122 Save to Skin stay as they are. Same-radio restart still comes up on the last frequency; the new send is that frequency, once.

## Verify

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings; Linux-path build with `-p:MsccWindowsAudio=false`: 0 errors.
- Throwaway tests in `%TEMP%\mscc-123-test\` (not committed), output pasted into the report. Prefer a small helper with no Avalonia / Windows-only types, driven by a fake radio that records 0xB6 / 0xB7 / filter sends, so you do not construct the full window or call Connect. Cover at least:
  - **Model swap:** FW model = Geminus (LF), server reports an HF freq (e.g. 7,074,000). After "connected + model known + freq known": exactly one startup tune, and it is `LAST_LF` (or the ship default if `LAST_LF` is empty), plus mode and filters for that band. The same with FW model = Proficio and a reported LF freq: exactly one tune of `LAST_HF`.
  - **Same-model restart:** FW model = Proficio, server reports a legal HF freq (e.g. 14,074,000): exactly one startup tune of that current freq (not skipped just because it is legal).
  - **No repeated sends:** a second FrequencyReported or a second FW report on the same connect does not send again. A disconnect then a new connect allows one new send.
  - **Freq still 0 when connected + model known:** no send of 0; the send happens once on the first freq > 0.
- `git diff --name-only`: only the allowed files (paste it). `Protocol/Opcodes.cs`, `UiChromeTheme.cs`, `mscc-ui/`, `Avalonia.aip` untouched.
- **No live test on Shack.** Do not start the servers, the exe, or Connect. Stew does the radio test below.

## Commit, publish and deploy, then the report file

1. Commit the code (commit only, no push; `git add` specific paths). Message: `Avalonia: send startup tune after connect so a radio swap actually tunes`.
2. From `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it (still write the report, step 3).

3. Write your **full report** to `.mscc-coord/cmd-123-report.md`: code commit hash; files changed; how the once-per-connect flag is set and cleared; what happens if `ApplyFrequencyAsync` runs before `IsConnected`; the test outputs; both build results; `git diff --name-only`; the publish and deploy summaries (new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`); confirmation that nothing was started, connected or opened on Shack and that Stew's files and `%LocalAppData%` are untouched. Commit it on its own (`git add .mscc-coord/cmd-123-report.md`; message `cmd-123 report`). No push.
4. **Reply in chat with only:** the report commit hash and the path `.mscc-coord/cmd-123-report.md`.

## Not in this cmd

SWR forced RX when the Settings meter box is unticked, SWR meter hostname lookup, and the Linux SWR ini writer are **cmd-124** (they were listed as next in the cmd-122 brief). No WPF port (WPF already sends this retune once the service is started). No server or `startup.ini` change. No installer or release. Avalonia stays 1.8.0.

## Stew's check (printable; Shack)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon.
- [ ] **HF to LF swap:** close MSCC, power off the HF radio, power on the LF radio, open MSCC and Connect (servers launched by this client, as usual). The radio starts already tuned on the last LF frequency (or the LF default). You hear the band relay click at startup, without pressing 2200M or 630M. The SA shows a signal at the frequency MSCC is showing.
- [ ] **LF to HF swap:** the same the other way. The radio starts tuned on the last HF frequency; the relay clicks at startup; the SA matches the shown frequency.
- [ ] **Same-radio restart:** close MSCC (leave that radio powered), open MSCC and Connect. It comes up on the last frequency for that radio and is actually tuned there.
- [ ] Band buttons still work: 2200M / 630M on Geminus, and the HF band buttons on Proficio, still tune and click the relay as before.
- [ ] cmd-121 / cmd-121b SWR behavior is unchanged (meter on/off, fault popup, RESET). cmd-122 Save to Skin is unchanged.

## Next: cmd-124

Avalonia match WPF forced RX on an SWR fault even when the Settings meter box is unticked (Stew agreed with Ron, 2026-11-30) + SWR meter hostname lookup (port Ron's R11-30-1, so a name like `hf-swr-meter.local` is looked up and is not compared raw against the meter's IP) + Linux SWR ini writer (the Windows `WindowsSwrIniSync` equivalent so Linux servers get `SWR_METER` / `SWR_METER_TO_GUI` / `SWR_METER_IP` at start).
