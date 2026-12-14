# cmd-125 -- Windows servers catch up with the Pi (Shack)

> **STOP -- read first.** This brief is for **Shack only**. **No pull, no push, no merge, no rebase, no installer, no `stage.ps1`, no GitHub Release, no version bump of WPF or Avalonia.** Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Do not start** any server exe, `MSCC.Avalonia.exe`, `MSCC.Wpf.exe`, or Connect. **Never touch** `C:\mscc-net9`, `Initialize.bat`, or the real `%LocalAppData%` (including `MSCC-NET9`, `MSCC`, `MSCC-Avalonia`). Desk tests use `%TEMP%\mscc-125-test\` only. Never commit `bin/`, `obj/`, or `mscc-ui/Release/`.

> **Allowed files only:** `mscc-ui/windows-work-tree/ms-sdr-MKII/`, `mscc-ui/windows-work-tree/SDRcore-recv/`, `mscc-ui/windows-work-tree/SDRcore-trans/`, and the report `.mscc-coord/cmd-125-report.md`. **Forbidden:** `rpi/` (read-only reference), `linux/`, `Solidus/`, `installers/`, WPF, Avalonia, `MSCC.Core`, `CLAUDE.md`, `AGENTS.md`, and the cmd-126 brief or report. A second Build is doing Ubuntu servers on stew-HP at the same time (`cmd-126`). Stay out of each other's trees so the later merge is conflict-free.

> **Git (Stew, not Build):** Shack is ahead of origin (cmd-122 through the notes for Ron, plus this brief). Stew pushes Shack first. Then stew-HP Build finishes and commits only `linux/` + `.mscc-coord/cmd-126-report.md`. Then on stew-HP Stew pulls (a merge with no conflicts is expected) and pushes. **Build never pulls, merges, rebases, or pushes.**

> **cmd-127:** the Linux flavors pass (BCMC-30), including the ubuntu-stew smoke test of the cmd-124 Linux SWR ini writer, is **cmd-127**. It is not this brief.

## What this is

Port the Pi server work listed in `.mscc-coord/NOTE-FOR-STEW-PI-SERVER-CHANGES-NOT-ON-WINDOWS-2026-11-18.md` into the Windows servers, so they do the same job as the Pi. The Pi trees `rpi/ms-sdr-linux`, `rpi/SDRcore-recv-linux`, and `rpi/SDRcore-trans-linux` are the read-only reference. Copy behavior exactly. Change only what the platform requires (Win32 USB, sockets, paths). No new protocol commands beyond what the Pi already uses. No client changes (WPF already has FM TONE/SQL; Avalonia is out of scope).

## STOP -- keep Windows-only behavior

If a Pi change collides with something Windows already has, keep the Windows behavior, port around it, and write the collision in the report. Do not guess, and do not revert these:

- `4b485258` (2026-11-16): Windows ms-sdr 3.214 WinUSB or Zadig picked by itself, and the SWR meter link fix.
- `48e89060` (2026-11-29): settings folder is `%LocalAppData%\MSCC-Avalonia\server` (recv 3.156, trans 3.160, ms-sdr 3.215).
- `c156c1ce` (2026-11-29): servers create the logs folder before opening the log file (recv 3.157, trans 3.161, ms-sdr 3.216).

Current tree numbers (already past the R11-30-2 shipped 3.214 / 3.155 / 3.159 because of the two folder commits above): **ms-sdr 3.216**, **recv 3.157**, **trans 3.161**.

## Versions

Bump each server **once for the whole command**, not once per group. Expected next numbers: **ms-sdr 3.217**, **recv 3.158**, **trans 3.162**. Put a short comment on the recv and trans `VERSION_MINOR` lines listing this catch-up.

Windows ms-sdr `VERSION_MINOR` auto-increments on every MSBuild (`ms-sdr-MKII/increment-version.ps1` PreBuildEvent). Do not burn extra minors on intermediate compiles. One official Release build of ms-sdr at the end should land on **3.217**. If a rebuild already moved it further, report the actual number. Do not invent a number or hand-edit it back.

## Scope, in this order

For every item: diff the named Pi files, port the same symbols, and adapt only the platform calls (Windows USB instead of the Pi/libusb read, Windows sockets and paths). Cite the Pi commit in the group commit message.

### 1. SWR fault TX block in ms-sdr

Pi commit `e6df98a9` (R11-19-0). Files: `rpi/ms-sdr-linux/source/swr_wifi_meter.c`, `main.c`, `comm-port.c`, `extern.h`. Symbol: `G_swr_fault_tx_block`. When the WiFi SWR meter reports a fault, ms-sdr itself drops transmit (client, WSJT-X over CAT, footswitch, TUN, CAT tune) and refuses new TX until the fault is cleared or the meter goes offline. Log lines as on the Pi (`TX refused: SWR meter fault not reset`). The Windows tree already has `swr_wifi_meter.c`; add the same four-file change. Not `G_TX_Inhibit` (that is the Solidus QRP/QRO switch).

### 2. Session release (Pi ms-sdr 3.219)

Pi commit `0e53e025` (R11-28-1). File: `rpi/ms-sdr-linux/source/main-controller.c` (`Session_Release`, the end of the client address set-up, the `CMD_GET_SET_PANADAPTER` send). Windows already has a short `Session_Release()` that only clears session flags (`main-controller.c` around line 200). Add the three Pi steps: set `G_Remote_GUI_Attached = FALSE`; put `si_gui` back to the address from `MSCC_IP` (saved at start-up); send recv `CMD_SET_REMOTE_RX_CTRL` with enable off. The panadapter send must also check `G_Remote_GUI_Attached`. Log: `Session_Release. GUI sends stopped; recv remote RX off`.

### 3. CAT `RM` returns the real SWR; `SM0;` / `SM1;` returns the S-meter

- **SM** (S-meter): Pi commit `e6df98a9`. Files: `rpi/ms-sdr-linux/source/comm-port.c` (the `SM` block after `RM`), `usbavrcmd.h` (`#define SM 14`). Answer `SM0;` / `SM1;` with `SM0nnnn;` on the Hamlib TS-2000 0–30 scale. Answer 0 while transmitting.
- **RM** (real SWR): Pi commit `0e53e025`. File: `comm-port.c`. While transmitting, the CAT `RM` reply uses the WiFi SWR meter's SWR, turned into dots with Hamlib's TS-2000 table (0 = 1.0, 4 = 1.5, 8 = 2.0, 12 = 3.0, 20 = 10.0). Receiving, or no meter, gives 0 (1.0). The Windows ms-sdr also has a radio meter-board SWR: when there is no WiFi meter, use that board reading the same way (the Pi note said so). Do not leave the fixed "~1.1 good match" dots.

### 4. FM (R11-30-0)

Pi commit `884e1219`. Files:

- trans: `rpi/SDRcore-trans-linux/sources/dsputils.c` (`fm_modulate`, `fm_modulate_reset`, `fm_ctcss_set`), `dsputils.h`, `udp_thread.c`, `main.c`
- recv: `rpi/SDRcore-recv-linux/sources/sdrcore.c`, `udp_thread.c`, `dsputils.c` / `dsputils.h`, `main.c`
- ms-sdr: `rpi/ms-sdr-linux/source/user_controls.c`

Behavior: FM transmit audio chain (DC remove, 300 Hz high-pass, 750 µs pre-emphasis, clip to 5 kHz, 3 kHz low-pass) plus CTCSS encode (50 standard tones, 12% of deviation). FM receive: 300 Hz high-pass and 3 kHz low-pass after de-emphasis, plus noise squelch (`FM_SQUELCH=0;` in mscc.ini turns it off at start; default on). The client sets tone and squelch through the existing `CMD_SET_TX_HICUT` (0xD3): 0..3 stay the TX filter; 0x40 = tone off, 0x41..0x72 = the 50 tones; 0x80 = squelch off, 0x81 = on. ms-sdr passes them on but keeps only 0..3 as `User_Controls.TX_hi_cut`. trans handles 0x40..0x72 and ignores 0x80/0x81. recv handles 0x80/0x81 and ignores 0x40..0x72. No new opcodes. No client work in this brief.

### 5. Cal files written once

Pi commit `c9c22429` (R11-18-3). Files: `rpi/SDRcore-trans-linux/sources/extern.h` (`POWER_CAL_SAVE_DELAY` 500 → **5000**), `udp_thread.c` (`Flush_pending_cal_saves()` in `CMD_SET_STOP`), `power.c` (`File_content_same()`, used by `Update_Proficio_User_Power_ini()`), `amplifier.c` (skip the write when the text matches). Windows trans already has `Flush_pending_cal_saves` and `POWER_CAL_SAVE_DELAY 500`. Change the delay to 5000, add the unchanged-file skip, and keep the flush-on-stop. Log: `Unchanged, not written`.

### 6. QRO cal stored in the radio

Pi commit `e6df98a9`. Files: `rpi/ms-sdr-linux/source/power_calibration.c` (`Radio_has_qro_store`, `Radio_cal_store_qro`, `Radio_cal_send_qro`, `Radio_cal_load_qro`, hooks in `Radio_cal_startup_load`, `Radio_cal_save_tick`, `Radio_cal_reset_all`), `amplifier.c`, `extern.h`, `usbavrcmd.h`; trans `commands.h`, `udp_thread.c` (new `CMD_SET_AMPLIFIER_CAL_RECORD` 0xF8 case), `extern.h`. Black Pill 3.24+ only (`G_firmware_type == FIRMWARE_TYPE_STM32` and minor >= 24). Use the Windows USB calls. A PSoC or an older pill keeps `amplifier_cal.ini` only. No client change.

### 7. RX resync -- "RECEIVE FIXED ITSELF"

Pi commit `f3fa796d` (R11-18-1). File: `rpi/ms-sdr-linux/source/proficio-temperature.c`, new `Rx_resync_tick()` just above `Check_temperature()`, called from the STM32 branch of the loop. Same radio command 0xC9 / wIndex 4 as on the Pi, using the Windows USB read. At most one `Gui_Add_Message()` every 10 minutes. No client change.

### 8. `MSCC-VERSION` tags

Pi commit `fb60810e` (R11-19-1). Files: `main.c` in each Pi server (tag above `main()`, one log line at start); recv and trans `extern.h`; ms-sdr `version.h`. Same text, for example `MSCC-VERSION sdrcore-recv 3.158`, using this tree's new numbers.

### 9. Reserve 0xAD in `usbavrcmd.h`

Pi commit `52b8a1f2` (R11-26-1). Port the `#define CMD_SERVER_REPORT` / `SERVER_REPORT()` / sub-code 1 from `rpi/ms-sdr-linux/source/usbavrcmd.h` into the Windows `usbavrcmd.h` so 0xAD stays taken. Do **not** add the Zero-only `Send_server_reports_to_gui()` path (Windows has a real sound card). Ron: "please treat 0xAD as taken."

### 10. Remote mic `BUFFER_MS`

Pi commit `419408e3` (R11-27-0). File: `rpi/SDRcore-trans-linux/sources/remote_mic.c` (`load_config`, ring size, target / resync). Windows still has a fixed `FILL_TARGET 4800u` (100 ms). Read `BUFFER_MS=` from the same-folder `remote-mic.ini` as the Windows trans already uses for the rest of that file (range 50–300, default 100). Ring 32768 frames. Log the value at start. Do not add Pi seed files from `rpi/mscc-init-files-linux/`.

### 11. `CW_CARRIER` (off by default)

Pi commit `0991a328` (R11-25-1). New files and hooks: `rpi/ms-sdr-linux/source/cw_carrier.c`, trans `cw_carrier.c/.h`, recv `cw_carrier_rx.c/.h`; hooks in each `main.c`, recv/trans `udp_thread.c`, ms-sdr `main-controller.c` (0x15 case, `CW_CARRIER=` parse, stop), `extern.h`, `commands.h`, the project files / makefile equivalent, `usbavrcmd.h` (0x15). Switch: `CW_CARRIER=1;` in the server mscc.ini, read by ms-sdr at start. **Off by default.** Without the line, or with `CW_CARRIER=0;`, behavior is unchanged. A PSoC or a pill older than 3.25 is not touched. Use Windows USB and sockets. Add the new `.c` files to the `.vcxproj` so they compile; do not commit build output.

## Commit in four groups

Commit after each group so a partial stop is still usable. Message must name the group and the Pi commit(s). No push.

1. Items 1–3 (SWR TX block, session release, CAT RM/SM).
2. Item 4 (FM).
3. Items 5–9 (cal writes, QRO, RX resync, version tags, 0xAD reserved).
4. Items 10–11 (`BUFFER_MS`, `CW_CARRIER`).

Then one official Release build of all three servers, then the report commit.

## Build

VS 2022 MSBuild, Configuration **MFC**. ms-sdr Platform **Win32** (`mscc-ui/windows-work-tree/ms-sdr-MKII/ms-sdr-MKII.sln`). recv and trans Platform **x86** (`SDRcore-recv/sdrcore-recv.sln`, `SDRcore-trans/sdrcore-trans.sln`). 0 errors. Do not copy anything to `C:\mscc-net9`. Do not run `stage.ps1`. Do not run the exes.

## Desk tests

Only under `%TEMP%\mscc-125-test\`. No live radio, no Connect, no CAT port, no real ini writes. Prefer small compiled checks or scripted comparisons of the ported functions (CAT SM/RM scale tables, `File_content_same`, CTCSS tone list, `BUFFER_MS` clamp, `CW_CARRIER` default off, 0xD3 value decode) against the Pi source. Record what you ran and the result. If a check cannot be done without a radio, say so; do not invent a pass.

## Report and reply

Write the full report to `.mscc-coord/cmd-125-report.md` and commit that file only (message: `cmd-125 report`), no push. Include: each group commit hash; the final ms-sdr / recv / trans version numbers; any Windows-only collision you ported around; desk-test results; "not started, not installed." Reply in chat with **only** the report commit hash and the path `.mscc-coord/cmd-125-report.md`.

## Stew's check (not executed by Build)

Start MSCC from the usual Windows folder after Build is done. Mask IPs in any log you paste (LF meter x.x.x.96, HF x.x.x.99).

- [ ] Close MSCC and the servers before Build runs. After Build, the new exes are in `mscc-ui/Release/windows-wpf/` until you choose to copy them; this brief does not install to `C:\mscc-net9`.
- [ ] Settings SWR meter on, Connect, TUN into a bad match: ms-sdr itself drops TX and refuses a new PTT/TUN/CAT key until RESET. Log: `TX refused: SWR meter fault not reset`. The client's popup can still appear, but the block is in the server.
- [ ] WSJT-X or N1MM CAT: while receiving, `SM0;` returns a live S-meter; while transmitting with the WiFi meter on, `RM;` follows the real SWR, not a fixed 1.1.
- [ ] FM: WPF TONE and SQL under SIMPLEX change the tone and squelch (a repeater with a tone if you can). `FM_SQUELCH=0;` in the server mscc.ini turns squelch off at the next start.
- [ ] Remote Disconnect: server log shows session release and `GUI sends stopped; recv remote RX off`. A second client can then attach.
- [ ] QRP/QRO cal: drag a slider and stop; `power_cal.ini` / `amplifier_cal.ini` are written once after about 5 s, and not rewritten when Connect sends the same values (`Unchanged, not written`).
- [ ] `CW_CARRIER` left unset (off). CW sounds as it does today. Optional later: `CW_CARRIER=1;` on a Black Pill 3.25+.
