# cmd-126 -- Ubuntu servers catch up with the Pi (stew-HP)

> **STOP -- read first.** This brief is for **stew-HP only**. **No pull, no push, no merge, no rebase, no .deb, no install, no GitHub Release.** Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Do not start** the servers, `mscc start`, `mscc-desktop-ctl`, or Connect. **Do not install** a package or write into `$HOME/mscc` / `~/.local/mscc`. Builds use `BINDIR=/tmp/mscc-126-test`. Desk tests use `/tmp/mscc-126-test/` only. Never commit object files, ELFs, or `linux/mscc-deb` payload.

> **Allowed files only:** `linux/ms-sdr-linux/`, `linux/SDRcore-recv-linux/`, `linux/SDRcore-trans-linux/`, and if item 10 needs the seed comment, `linux/mscc-init-files-linux/remote-mic.ini`. Plus the report `.mscc-coord/cmd-126-report.md`. **Forbidden:** `rpi/` (read-only reference), `mscc-ui/` (including all Windows servers), `Solidus/`, `installers/`, WPF, Avalonia, `MSCC.Core`, `CLAUDE.md`, `AGENTS.md`, `linux/mscc-deb/` package version, and the cmd-125 brief or report. A second Build is doing Windows servers on Shack at the same time (`cmd-125`). Stay out of each other's trees so the later merge is conflict-free. If `.mscc-coord/status/ubuntu-stew.md` is already dirty, leave it alone.

> **Git (Stew, not Build):** Shack is ahead of origin and is pushed first (cmd-122 through the notes for Ron, plus both briefs). stew-HP Build does **not** pull. It writes this brief into `.mscc-coord/cmd-126-ubuntu-servers-pi-catchup.md` if that file is not already there, does the work, and commits only `linux/` paths listed above plus this brief (if it had to write it) plus `.mscc-coord/cmd-126-report.md`. Then on stew-HP Stew pulls (a merge with no conflicts is expected) and pushes. **Build never pulls, merges, rebases, or pushes.**

> **cmd-127:** the Linux flavors pass (BCMC-30), including the ubuntu-stew smoke test of the cmd-124 Linux SWR ini writer, is **cmd-127**. It is not this brief.

## What this is

Port the remaining Pi server work from `.mscc-coord/NOTE-FOR-STEW-PI-SERVER-CHANGES-NOT-ON-WINDOWS-2026-11-18.md` into the Ubuntu trees under `linux/`. The Pi trees `rpi/ms-sdr-linux`, `rpi/SDRcore-recv-linux`, and `rpi/SDRcore-trans-linux` are the read-only reference. Copy behavior exactly. Change only what the platform requires (POSIX, libusb, `~/.local/mscc` paths). No new protocol commands beyond what the Pi already uses. No client changes. Do not bump the Debian package version and do not run `build-mscc-deb-amd64.sh` or `mscc-linux.sh all`.

## Already in this tree -- verify, do not regress

Ubuntu was brought in step with Pi **R11-19-1** in `d2ebe929` (2026-11-19, mscc 1.0.102). These punch-list items are already present. Confirm they still match the Pi, record "already present" with file:line in the report, and **leave them**. Do not re-port them.

1. **SWR fault TX block** -- `G_swr_fault_tx_block` in `linux/ms-sdr-linux/source/swr_wifi_meter.c`, `main.c`, `comm-port.c`, `extern.h`. Pi commit `e6df98a9`.
5. **Cal writes** -- `POWER_CAL_SAVE_DELAY 5000`, `File_content_same`, `Flush_pending_cal_saves` on `CMD_SET_STOP` in `linux/SDRcore-trans-linux/sources/`. Pi commit `c9c22429`.
6. **QRO cal in the radio** -- `Radio_has_qro_store` and `CMD_SET_AMPLIFIER_CAL_RECORD` 0xF8 already in this tree. Pi commit `e6df98a9`.
7. **RX resync** -- `Rx_resync_tick` in `linux/ms-sdr-linux/source/proficio-temperature.c`. Pi commit `f3fa796d`.
8. **`MSCC-VERSION` tags** -- already in each Ubuntu server `main.c`. Pi commit `fb60810e`. After this command, the tag text must show the **new** Ubuntu version numbers for any server you bump.
3 (SM only). **CAT `SM0;` / `SM1;`** -- already in `linux/ms-sdr-linux/source/comm-port.c` (the `SM` block, `#define SM 14`). Pi commit `e6df98a9`.

**Still missing, and this brief's real work:** item 2 (session release 3.219), the **RM** half of item 3 (real SWR over CAT; the file still has the fixed "~1.1 good match" dots), item 4 (FM), item 9 (reserve 0xAD), item 10 (`BUFFER_MS`), item 11 (`CW_CARRIER`).

## STOP -- keep Ubuntu-only behavior

If a Pi change collides with something Ubuntu already has (paths under `~/.local/mscc`, amd64 / PortAudio-in-`/usr/local`, any Ubuntu-only USB or device-name handling), keep the Ubuntu behavior, port around it, and write the collision in the report. Do not copy Pi arm64 binaries, and do not edit `rpi/`.

Current tree numbers: **ms-sdr 3.215**, **recv 3.157**, **trans 3.163**.

## Versions

Bump each server that you change **once for the whole command**. Expected next numbers: **ms-sdr 3.216**, **recv 3.158**, **trans 3.164**. Recv and trans `VERSION_MINOR` get a short comment listing this catch-up.

Ubuntu ms-sdr `Makefile` auto-increments `VERSION_MINOR` on each `make`. Do not burn extra minors on intermediate compiles. One official `make` of ms-sdr at the end, with `BINDIR=/tmp/mscc-126-test`, should land on **3.216**. If a rebuild already moved it further, report the actual number.

Do not change `linux/mscc-deb/packaging/DEBIAN/control` or any package changelog (no release in this brief).

## Scope -- the work that is still left

For every remaining item: diff the named Pi files, port the same symbols, and adapt only the platform calls.

### 2. Session release (Pi ms-sdr 3.219)

Pi commit `0e53e025` (R11-28-1). File: `rpi/ms-sdr-linux/source/main-controller.c` (`Session_Release`, the end of the client address set-up, the `CMD_GET_SET_PANADAPTER` send). Ubuntu already has a short `Session_Release()` that only clears session flags (`linux/ms-sdr-linux/source/main-controller.c` around line 194). Add the three Pi steps: set `G_Remote_GUI_Attached = FALSE`; put `si_gui` back to the address from `MSCC_IP` (saved at start-up); send recv `CMD_SET_REMOTE_RX_CTRL` with enable off. The panadapter send must also check `G_Remote_GUI_Attached`. Log: `Session_Release. GUI sends stopped; recv remote RX off`.

### 3. CAT `RM` returns the real SWR (SM is already done)

Pi commit `0e53e025`. File: `rpi/ms-sdr-linux/source/comm-port.c`. While transmitting, the CAT `RM` reply uses the WiFi SWR meter's SWR, turned into dots with Hamlib's TS-2000 table (0 = 1.0, 4 = 1.5, 8 = 2.0, 12 = 3.0, 20 = 10.0). Receiving, or no meter, gives 0 (1.0). Replace the fixed "~1.1 good match" dots. Leave the existing `SM` block alone.

### 4. FM (R11-30-0)

Pi commit `884e1219`. Files:

- trans: `rpi/SDRcore-trans-linux/sources/dsputils.c` (`fm_modulate`, `fm_modulate_reset`, `fm_ctcss_set`), `dsputils.h`, `udp_thread.c`, `main.c`
- recv: `rpi/SDRcore-recv-linux/sources/sdrcore.c`, `udp_thread.c`, `dsputils.c` / `dsputils.h`, `main.c`
- ms-sdr: `rpi/ms-sdr-linux/source/user_controls.c`

Behavior: FM transmit audio chain (DC remove, 300 Hz high-pass, 750 µs pre-emphasis, clip to 5 kHz, 3 kHz low-pass) plus CTCSS encode (50 standard tones, 12% of deviation). FM receive: 300 Hz high-pass and 3 kHz low-pass after de-emphasis, plus noise squelch (`FM_SQUELCH=0;` in `~/.local/mscc/mscc.ini` turns it off at start; default on). The client sets tone and squelch through the existing `CMD_SET_TX_HICUT` (0xD3): 0..3 stay the TX filter; 0x40 = tone off, 0x41..0x72 = the 50 tones; 0x80 = squelch off, 0x81 = on. ms-sdr passes them on but keeps only 0..3 as `User_Controls.TX_hi_cut`. trans handles 0x40..0x72 and ignores 0x80/0x81. recv handles 0x80/0x81 and ignores 0x40..0x72. No new opcodes. No client work in this brief.

### 9. Reserve 0xAD in `usbavrcmd.h`

Pi commit `52b8a1f2` (R11-26-1). Port the `#define CMD_SERVER_REPORT` / `SERVER_REPORT()` / sub-code 1 from `rpi/ms-sdr-linux/source/usbavrcmd.h` into `linux/ms-sdr-linux/source/usbavrcmd.h` so 0xAD stays taken. Do **not** add the Zero-only `Send_server_reports_to_gui()` path (this Ubuntu desktop has a real sound card). Ron: "please treat 0xAD as taken."

### 10. Remote mic `BUFFER_MS`

Pi commit `419408e3` (R11-27-0). File: `rpi/SDRcore-trans-linux/sources/remote_mic.c` (`load_config`, ring size, target / resync). Ubuntu trans still has a fixed 100 ms fill. Read `BUFFER_MS=` from `remote-mic.ini` next to the other Ubuntu trans settings (range 50–300, default 100). Ring 32768 frames. Log the value at start. If `linux/mscc-init-files-linux/remote-mic.ini` exists, add the same comment the Pi seed has; do not copy files out of `rpi/`.

### 11. `CW_CARRIER` (off by default)

Pi commit `0991a328` (R11-25-1). New files and hooks: `rpi/ms-sdr-linux/source/cw_carrier.c`, trans `cw_carrier.c/.h`, recv `cw_carrier_rx.c/.h`; hooks in each `main.c`, recv/trans `udp_thread.c`, ms-sdr `main-controller.c` (0x15 case, `CW_CARRIER=` parse, stop), `extern.h`, `commands.h`, each `Makefile`, `usbavrcmd.h` (0x15). Switch: `CW_CARRIER=1;` in `~/.local/mscc/mscc.ini`, read by ms-sdr at start. **Off by default.** Without the line, or with `CW_CARRIER=0;`, behavior is unchanged. A PSoC or a pill older than 3.25 is not touched.

## Commit in four groups

Commit after each group so a partial stop is still usable. Message must name the group and the Pi commit(s). No push. If a group has no code change because the items were already present, skip the empty commit and say so in the report.

1. Items 1–3: no re-port of the SWR TX block or of CAT SM; commit the session-release and CAT RM work (and nothing else).
2. Item 4 (FM).
3. Items 5–9: no re-port of cal writes, QRO, RX resync, or existing version tags; commit the 0xAD reserve (and the version comment updates if you bump in this group).
4. Items 10–11 (`BUFFER_MS`, `CW_CARRIER`).

Then one official `make` of all three servers into `/tmp/mscc-126-test`, then the report commit.

## Build

From the repo root, in each of `linux/ms-sdr-linux`, `linux/SDRcore-recv-linux`, and `linux/SDRcore-trans-linux`:

```bash
make clean && make BINDIR=/tmp/mscc-126-test
```

After a header or version change, `make clean` first (the Makefiles do not always track headers). 0 errors. Do **not** run `./linux-build/mscc-linux.sh all` or `./linux-build/build-mscc-deb-amd64.sh` (those write `$HOME/mscc` and build a .deb). Do not start the new ELFs.

## Desk tests

Only under `/tmp/mscc-126-test/`. No live radio, no Connect, no CAT port, no writes to `~/.local/mscc`. Prefer small compiled checks of the ported functions (CAT RM scale table, CTCSS tone list, `BUFFER_MS` clamp, `CW_CARRIER` default off, 0xD3 value decode) against the Pi source. Record what you ran and the result. If a check cannot be done without a radio, say so; do not invent a pass.

## Report and reply

Write the full report to `.mscc-coord/cmd-126-report.md` and commit that file only (message: `cmd-126 report`), no push. Include: each group commit hash; the final ms-sdr / recv / trans version numbers; a short "already present" list for items 1, 5, 6, 7, 8 and CAT SM; any Ubuntu-only collision you ported around; desk-test results; "not started, not installed." Reply in chat with **only** the report commit hash and the path `.mscc-coord/cmd-126-report.md`.

## Stew's check (not executed by Build)

This is the Ubuntu servers on stew-HP. The new ELFs are in `/tmp/mscc-126-test` until you choose to install them; this brief does not. Mask IPs in any log you paste (LF meter x.x.x.96, HF x.x.x.99).

- [ ] Do not start or replace `$HOME/mscc` until you have read the report. When you do try them, stop the running servers first.
- [ ] (Already on this tree, still confirm:) Settings SWR meter on, Connect, TUN into a bad match: ms-sdr itself drops TX and refuses a new PTT/TUN/CAT key until RESET. Log: `TX refused: SWR meter fault not reset`.
- [ ] WSJT-X or N1MM CAT: while receiving, `SM0;` still returns a live S-meter; while transmitting with the WiFi meter on, `RM;` now follows the real SWR, not a fixed 1.1.
- [ ] FM: WPF TONE and SQL under SIMPLEX change the tone and squelch on these Ubuntu servers (a repeater with a tone if you can). `FM_SQUELCH=0;` in `~/.local/mscc/mscc.ini` turns squelch off at the next start.
- [ ] Remote Disconnect: server log shows session release and `GUI sends stopped; recv remote RX off`. A second client can then attach.
- [ ] (Already on this tree, still confirm:) QRP/QRO cal files are written once after about 5 s, and not rewritten when Connect sends the same values (`Unchanged, not written`).
- [ ] `CW_CARRIER` left unset (off). CW sounds as it does today. Optional later: `CW_CARRIER=1;` on a Black Pill 3.25+.
