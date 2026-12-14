# cmd-126 report — Ubuntu servers catch up with the Pi

Host: stew-HP. No pull, no push, no merge, no rebase. No .deb, no install, no GitHub Release. Servers were not started. Nothing was written under `$HOME/mscc` or `~/.local/mscc`.

Not started, not installed.

## Group commits

| Group | Hash | Pi commits |
|---|---|---|
| 1 session release and CAT RM (brief included) | `120b9edee8c655df84b73d95e62ef10383d3d99e` | `0e53e025` |
| 2 FM audio, CTCSS, and squelch | `bf1698c2fb62e2769c6eab54ba9b970da29bcc46` | `884e1219` |
| 3 reserve opcode 0xAD | `3bb54d93cb105898358e97baf2f54e07eb3f2745` | `52b8a1f2` |
| 4 BUFFER_MS and CW_CARRIER | `cb5cff57ef76d33f9b6f4a580bb067c55c9e0d44` | `419408e3`, `0991a328` |

Items 1, 5, 6, 7, 8 and CAT SM were already present. They were not re-ported and did not get an empty commit. Group 3 is only the 0xAD reserve.

## Versions

| Server | Before | After | Where |
|---|---|---|---|
| ms-sdr | 3.215 | 3.216 | `linux/ms-sdr-linux/source/version.h` bumped once by the official make (`bump-version.sh`). ELF string: `MSCC-VERSION ms-sdr 3.216`. |
| sdrcore-recv | 3.157 | 3.158 | `linux/SDRcore-recv-linux/sources/extern.h` (group 4). ELF string: `MSCC-VERSION sdrcore-recv 3.158`. |
| sdrcore-trans | 3.163 | 3.164 | `linux/SDRcore-trans-linux/sources/extern.h` (group 4). ELF string: `MSCC-VERSION sdrcore-trans 3.164`. |

`version.h` (3.216) is unstaged. This report commit is that file only, so the make bump is not in git yet. Recv 3.158 and trans 3.164 are in group 4. One make, one minor. No second bump.

## Already present (not re-ported)

1. SWR fault TX block — `G_swr_fault_tx_block` in `linux/ms-sdr-linux/source/swr_wifi_meter.c:45` (set 597, clear 617 and 645), `main.c:674` and `main.c:713`, `comm-port.c:140`, `extern.h:209`. Pi `e6df98a9`.
5. Cal writes — `POWER_CAL_SAVE_DELAY 5000` in `linux/SDRcore-trans-linux/sources/extern.h:184`; `Flush_pending_cal_saves` in `power.c:16` and on `CMD_SET_STOP` in `udp_thread.c:1531`; `File_content_same` in `power.c:236`. Pi `c9c22429`.
6. QRO cal in the radio — `Radio_has_qro_store` in `linux/ms-sdr-linux/source/power_calibration.c:280`; `CMD_SET_AMPLIFIER_CAL_RECORD` 0xF8 in `usbavrcmd.h:529` and trans `udp_thread.c:807`. Pi `e6df98a9`.
7. RX resync — `Rx_resync_tick` in `linux/ms-sdr-linux/source/proficio-temperature.c:323` (call 431). Pi `f3fa796d`.
8. `MSCC-VERSION` tags already in each `main.c` (`ms-sdr` `main.c:1238`, recv `main.c:836`, trans `main.c:994`). Pi `fb60810e`. The built ELFs show the new numbers above.
3. CAT SM only — `#define SM 14` in `linux/ms-sdr-linux/source/usbavrcmd.h:243`; the SM handler is `comm-port.c:565`. Left as it was. Pi `e6df98a9`.

## What changed

- Session release restores the configured GUI address, clears `G_Remote_GUI_Attached`, and sends recv `CMD_SET_REMOTE_RX_CTRL` 9100. Panadapter sends only while a session is attached.
- CAT `RM` while transmitting uses the WiFi SWR meter and Hamlib's TS-2000 dots (0=1.0, 4=1.5, 8=2.0, 12=3.0, 20=10.0). Receive or no meter is 0. SM was not edited.
- FM: trans modulator and CTCSS on `CMD_SET_TX_HICUT` 0x40..0x72; recv filters, squelch, and 0x80/0x81. No new opcode.
- 0xAD is `CMD_SERVER_REPORT` in `usbavrcmd.h`. Ubuntu does not send the Zero-only no-operator-audio report.
- Remote mic `BUFFER_MS` 50..300, default 100, ring 32768, resync margin 7200 frames. Seed comment added to `linux/mscc-init-files-linux/remote-mic.ini` (same text as the Pi seed, including "trans 3.165+").
- `CW_CARRIER` off by default (`G_cw_carrier_ini = FALSE`). Opcode 0x15. A PSoC or a pill that does not report the feature is not written. The key is read from the existing ms-sdr ini (`My_getenv("HOME")` is already `~/.local/mscc`). That ini was not written.

## Ubuntu-only collisions kept

- Paths stay `~/.local/mscc` (ms-sdr `My_getenv`, remote mic `getenv("HOME")` + `/.local/mscc`). No Pi path was copied in.
- USB stays the existing `usbControlMsgIN` / `usbControlMsgOUT` (libusb). No Pi USB device search was copied.
- PortAudio stays `/usr/local` (the recv and trans link lines show `libportaudio.so.2 => /usr/local/lib/libportaudio.so.2`).
- 0xAD is reserved and not sent. This desktop has a sound card, so there is no Zero no-operator-audio sender.
- `linux/mscc-init-linux` was not edited. Its old `CMD_SET_IO` 0x15 name is unused by these servers. The live define is `linux/ms-sdr-linux/source/usbavrcmd.h`.
- `make clean` was run with `BINDIR=/tmp/mscc-126-test`. A clean without `BINDIR` would delete `$HOME/mscc/<server>`. Live ELFs were not touched (same size and mtime before and after: ms-sdr 755592 / 1795113638, recv 748504 / 1795113659, trans 777072 / 1795113680).

## Build

Each tree: `make clean BINDIR=/tmp/mscc-126-test && make -j BINDIR=/tmp/mscc-126-test`. Exit 0. No error lines. Warnings only (existing `wsfirgen.h` header-guard mismatch, format-truncation, unused `TX_Hold_Timer`).

ELFs, not executed:

- `/tmp/mscc-126-test/ms-sdr`
- `/tmp/mscc-126-test/sdrcore-recv`
- `/tmp/mscc-126-test/sdrcore-trans`

All three are x86-64. They were not copied to `$HOME/mscc`.

## Desk tests

`/tmp/mscc-126-test/desk-check` (compiled and run under `/tmp`; exit 0, `ALL PASS`). It uses the same RM steps and CTCSS table as the source and checks those strings are in the files.

- CAT RM dots, transmitting with a meter: 1.0→0, 1.5→4, 2.0→8, 3.0→12, 10→20, 1.25→2. Receive or meter offline: 10→0.
- CTCSS: 50 tones in `dsputils.c`. 0x40→0, 0x41→67.0, 0x72→254.1, 0x73→0.
- 0xD3: below 0x40 is the TX filter; 0x40..0x72 is a tone; 0x80/0x81 is squelch; 0x73 is neither.
- BUFFER_MS clamp 50..300, default 100. 100 ms → 4800 frames, resync above 12000. 300 ms → 14400 frames.
- `CW_CARRIER` default off: `uint8_t G_cw_carrier_ini = FALSE` in `cw_carrier.c`.

Not run, because they need a radio, a CAT port, or Connect: live SWR fault, live RM/SM, FM tone and squelch on the air, a real remote-mic UDP stream, and `CW_CARRIER=1` on a Black Pill. No pass is claimed for those.
