# Note for Stew: Pi server changes the Windows servers don't have yet (2026-11-18)

Stew, while you work on the remote audio problem, Ron is changing only the Pi servers. We are not
touching the Windows servers or the WPF client, so nothing gets in your way. This note lists
what the Pi servers have that Windows doesn't, so the two can be brought back in step later.

Each release with Pi server changes will add to this list.

## R11-18-1: Pi ms-sdr 3.211

**What it does:** tells the operator when a Black Pill radio had to fix its receive by itself.
The client shows a pop-up:

    RECEIVE FIXED ITSELF
    The radio's receive was upset 3 times (921 frame errors) and the radio fixed it by itself.
    Most likely RF from the transmitter is getting into the radio.
    Check the SWR, the antenna and the station grounding.

**Why:** pill 3.22 fixes the receive when RF from the transmitter upsets it (see
`NOTE-FOR-STEW-DAUGHTER-BOARD-CLOCK-RESISTORS-2026-11-18.md`). The fix is so quick that the operator
never notices, so without this message nobody would know RF was getting into the radio.

**How it works:**
- Every 3 seconds, in the temperature loop (STM32 radios only), ms-sdr reads the pill's fix
  counter: radio command 0xC9 (CMD_AUDIO_STATS), wValue 0, wIndex 4, 32 bytes. That's the same
  read as `audio-stats.py`. Word 0 = layout (1 | 8 << 16), word 2 = fix count, word 4 = frame errors.
- When the count goes up, it waits until the radio has been receiving for 10 seconds, then sends
  one message with `Gui_Add_Message()`. It sends at most one every 10 minutes, and fixes in
  between are added to the next message.
- A pill older than 3.18 answers with a different layout word: one log line, and no messages.
  PSoC radios are skipped (STM32 only).
- Each fix also goes into the ms-sdr log as an `Rx_resync.` line.

**File:** `rpi/ms-sdr-linux/source/proficio-temperature.c`, the new function `Rx_resync_tick()`
just above `Check_temperature()`, and one call in the STM32 branch of the loop.

**Windows port:** the same function in the Windows ms-sdr `proficio-temperature.c`, using its own
USB read call. Both clients already show server messages, so neither needs a change.

## R11-18-3: Pi trans 3.161

**What it does:** the QRP and QRO calibration files are written once per calibration, not again
and again.

- **Save delay:** `power_cal.ini` and `amplifier_cal.ini` are saved once the slider has been still
  for 5 seconds. It was half a second, so every short pause while dragging the slider rewrote
  the file (6 writes for one 17 m calibration).
- **Saved on stop:** a value still waiting is saved when trans gets CMD_SET_STOP.
- **No rewrite when unchanged:** the client re-sends the power settings (TUNE / SSB / CW / AM / FM)
  at every connect and cal tab change, and each one rewrote `power.ini` and `amplifier_cal.ini`.
  Now the file is compared first and left alone when nothing changed (log: "Unchanged, not written").

**Files:** `rpi/SDRcore-trans-linux/sources/`
- `extern.h`: `POWER_CAL_SAVE_DELAY` 500 -> 5000 (Drive_Manager loops, about 1 ms each), version 3.161.
- `udp_thread.c`: `Flush_pending_cal_saves()` in `CMD_SET_STOP`.
- `power.c`: new `File_content_same()`, used by `Update_Proficio_User_Power_ini()`.
- `amplifier.c`: `Update_amplifier_calibration()` builds the text first and skips the write when it
  matches.

**Tested on Ron's rig:** a 75-step slider run gave one write, 5 seconds after the last step. Ending
on the same value gave no write. Clicking Main reloaded the tables with the new value.

**Windows port:** the same three changes in the Windows trans.

## R11-19-0: Pi ms-sdr 3.214, Pi trans 3.162, Black Pill 3.24

### CAT S-meter read (ms-sdr)

**What it does:** ms-sdr answers the Kenwood TS-2000 S-meter read `SM0;` / `SM1;` with `SM0nnnn;`
(0-30). Before, it didn't answer `SM` at all.

- Scale from Hamlib's TS-2000 table: S9 = 15, S9+60 dB = 30; below S9 0 = S9-54 dB, 3 = -48,
  6 = -36, 9 = -24, 12 = -12. Values between the points are interpolated. S9 = -73 dBm, as the
  client meter. Answers 0 while transmitting (`G_PTT`).
- Tested on Ron's rig: on WWV the CAT read gave 17-18, the client showed S9+10.

**Files:** `rpi/ms-sdr-linux/source/comm-port.c` (new `SM` block after `RM`), `usbavrcmd.h`
(`#define SM 14`).

### QRO (amplifier) calibration stored in the radio (ms-sdr, trans, pill)

**What it does:** the QRO cal per band is now kept in the radio too, as the QRP and I/Q cal already
are. **The radio is the master** (Ron):
- At startup, a band the radio holds uses the radio's value, and trans rewrites `amplifier_cal.ini`.
- A band the radio doesn't hold keeps the file's value, and that value is copied into the radio.
  A -99 (not calibrated) is never copied.
- QRO slider: the band's value goes to the radio once the slider has been still for 5 seconds
  and the rig is out of transmit (same as QRP / I/Q).
- Calibration reset of the amplifier also writes -99 to the radio, so its old values can't win at
  the next start.

**Black Pill only for now (Ron).** ms-sdr sends the new requests only to a pill at 3.24 or newer.
How it tells the radios apart: at startup ms-sdr reads the firmware version (`srGetVersion` in
`main.c`) and looks at the minor number:
- **PSoC:** minor 200 or more (your MKII PSoC is 3.240).
- **Pill (STM32):** minor 1 to 199 (the pill restarted at 3.1 on 2026-10-25).
- QRO check (`Radio_has_qro_store()` in `power_calibration.c`): `G_firmware_type == FIRMWARE_TYPE_STM32`
  and `G_minor_version >= 24` (`PILL_QRO_CAL_MINOR_MIN`).
- Older pills and every PSoC get no QRO request; they use `amplifier_cal.ini` only, as before.
  The log says so: "Radio is not a Black Pill 3.24+ ... amplifier_cal.ini only".
- When the PSoC gets QRO storage, the check needs a second line: PSoC and minor >= the new PSoC
  version.

**Radio side (pill 3.24, same `CMD_CALIBRATION` 0xC8, wValue = type << 8 | band, MSCC band order):**
- Type 8 = QRO value, int16, 2 bytes, little endian (read / write).
- Type 9 = QRO valid mask, uint16, 2 bytes, bit N = band N set (read only; a write stalls).
- Type 5 (valid masks) stays 6 bytes, so older ms-sdr builds still work with pill 3.24.
- For a PSoC version later: the same types and sizes, so ms-sdr talks to both radios the same way.

**Server side:**
- New opcode `CMD_SET_AMPLIFIER_CAL_RECORD` 0xF8, ms-sdr -> trans only (0xF8 was the unused,
  reclaimed `CMD_SET_AMPLIFIER`): int32 = record (bits 0-7, 0 = 160 m ... 9 = 10 m, 10 = 630 m,
  11 = 2200 m) | int16 value << 8. Trans sets that band and saves `amplifier_cal.ini`. Before,
  trans could only take the QRO value of the band in use.

**Tested on Ron's rig:** 12 file values copied into the empty radio; a restart read them back;
a 20 m recalibration (-37) went to the radio once; with the old file put back (-26) the radio's
-37 won and trans rewrote the file; after a rig power cycle all 12 came back from the pill's flash.

**Files:**
- `rpi/ms-sdr-linux/source/`: `power_calibration.c` (`Radio_has_qro_store`, `Radio_cal_store_qro`,
  `Radio_cal_send_qro`, `Radio_cal_load_qro`; calls in `Radio_cal_startup_load`,
  `Radio_cal_save_tick`, `Radio_cal_reset_all`), `amplifier.c` (`Amplifier_cal_value`,
  `Amplifier_cal_set_value`, store call in `CMD_SET_POTENTIA_CALIBRATION`), `extern.h`, `usbavrcmd.h`.
- `rpi/SDRcore-trans-linux/sources/`: `commands.h`, `udp_thread.c` (new case), `extern.h` (3.162).
- Pill: `firmware/pio-async/` `calibration.c/.h`, `usb_vendor.c`, `proficio_config.h` (3.24).

**Windows port:** the same ms-sdr and trans changes, using the Windows USB calls. No client change.

### SWR meter fault stops transmit in ms-sdr (backstop)

**What it does:** when the WiFi SWR meter reports a fault, ms-sdr itself drops transmit, whoever
keyed it (client, WSJT-X through CAT, footswitch, TUN, CAT tune), and refuses new transmits until
the fault is reset. Before, only the client dropped transmit, so a WSJT-X transmit on the Pi
(CAT, the client never started it) kept going.

- Released when the meter reports the fault clear (RESET on the meter or in the client), or when
  the meter goes offline (a dead meter can't be reset).
- Pop-up: "SWR METER FAULT ... Transmit stopped and blocked until the fault is reset."
- Log: "Swr_wifi. FAULT latched ... TX blocked", "Set_PTT . TX refused: SWR meter fault not reset",
  "Swr_wifi. fault cleared. TX allowed again".
- The meter's tune allowance is unchanged.

**How it works:** new flag `G_swr_fault_tx_block` (`swr_wifi_meter.c`, set on the fault edge, cleared
on the clear edge or offline). `Set_PTT` and `Tune_button` (`main.c`) and the CAT tune start
(`comm-port.c`) refuse to turn transmit ON while it's set; turning transmit off always works. It is
not `G_TX_Inhibit`: that one belongs to the Solidus QRP/QRO switch, which clears it by itself.
The CAT and footswitch paths now tell the client (and, for the footswitch, recv / trans) the real
state `G_PTT` after `Set_PTT`, not the request, so a refused transmit shows as receive.

**Tested on Ron's rig:** WSJT-X keyed through the CAT port's PTT line on 15 m; meter fault at SWR 3.32
(86.6 W forward, 25 W reflected); ms-sdr dropped transmit 3 ms later. WSJT-X's next cycle was
refused. The client's RESET (0x2E through ms-sdr) cleared it, and TUN worked after.

**Files:** `rpi/ms-sdr-linux/source/swr_wifi_meter.c`, `main.c`, `comm-port.c`, `extern.h`.

**Windows port:** the Windows ms-sdr has the same `swr_wifi_meter.c` (since 2026-11-10), so the same
four changes apply there.

## R11-19-1: Pi ms-sdr 3.215, recv 3.157, trans 3.163

**What it does:** each server carries its version as text inside the program file, for example
`MSCC-VERSION sdrcore-recv 3.157`, and writes the same line to its log at start. `mscc status`
reads it from the file without running the server. Details and the `mscc status` part:
`NOTE-FOR-STEW-MSCC-STATUS-AND-RELEASES-REPLY-2026-11-19.md`.

**Files:** `main.c` in `rpi/ms-sdr-linux/source`, `rpi/SDRcore-recv-linux/sources` and
`rpi/SDRcore-trans-linux/sources` (the tag above `main()`, one log line after the start-up line);
recv and trans `extern.h` (version).

**Windows port:** the same few lines in each Windows server's `main.c`, when the hold ends.

## R11-25-1: Pi ms-sdr 3.216, recv 3.158, trans 3.164 (stored CW carrier)

**What it does:** with a Black Pill 3.25 or later, the radio makes the CW carrier itself. trans
captures one 1 ms block of its CW carrier I/Q (96 frames, 384 bytes, the 12 kHz tone at 96 kHz),
ms-sdr loads it into the pill, and in CW the pill plays that block instead of the USB transmit
audio. The servers also stop the I/Q streams while they are not needed: trans stops its output
stream once the pill has the block (and when idle in voice / digital), recv stops receive during
voice, digital and TUNE transmit when Monitor is off.

**Switch:** `CW_CARRIER=1;` in the Pi's `~/.local/mscc/mscc.ini`, read by ms-sdr at start. Off by
default: without the line (or with `CW_CARRIER=0;`) the servers work exactly as before. A PSoC
radio or a pill older than 3.25 logs "off" and is not touched. Pi install guide has the how-to.

**How it works:**
- Radio command `CMD_SET_CW_CARRIER 0x15` (pill side shipped in 3.25): OUT wValue 0-5 = the six
  64-byte pieces of the block, wValue 0xFF = clear; IN = status byte (bit 0 feature present,
  bit 1 block loaded).
- Server opcode 0x15 between ms-sdr, trans and recv: ms-sdr -> trans / recv value 1 = on (capture
  a block), 0 = off, 2 = the radio has the block; trans -> ms-sdr = `[0x15][384 bytes]`.
- trans takes a new block after any command from ms-sdr except keep-alive, TX on / off, 0x15 and the
  WiFi SWR meter power (band, power, mode and offset changes all count); ms-sdr checks the pill status every few seconds in CW and asks trans again if the block
  is gone. At stop, ms-sdr clears the pill's block.
- Same code as Ron's cw-carrier test repo (`w4mmp-ron/cw-carrier`, release cw-R11-20-1).

**Files:** new `rpi/ms-sdr-linux/source/cw_carrier.c`, `rpi/SDRcore-trans-linux/sources/cw_carrier.c/.h`,
`rpi/SDRcore-recv-linux/sources/cw_carrier_rx.c/.h`; small hooks in each server's `main.c`,
`udp_thread.c` (recv / trans), ms-sdr `main-controller.c` (0x15 case, `CW_CARRIER=` parse, stop),
`extern.h`, `commands.h`, the Makefiles, and `usbavrcmd.h` (0x15).

**Tested (Ron, proficio, Black Pill 3.28 / 3.29):** CW on 17 m and 20 m (power the same as TUNE),
band change in CW (new block each time), TUNE (uses the normal stream, back to the stored block
after), FT8 on 20 m (recv pauses at key-down, back about 1 s after key-up). An A/B with
`CW_CARRIER=0` gave the same receive, so nothing changed there.

**Windows / Ubuntu port:** not done. The Windows ms-sdr, recv and trans would need the same five
files and hooks with their own USB and socket calls; without the port they work as before
(the pill keeps using the USB transmit audio).

**Stats:** with `CW_CARRIER=1` recv stops reading receive during transmit, so the pill's audio
counters saw those seconds as drops. Black Pill 3.29 counts them apart (see the release notes);
`audio-stats.py` shows `tx 52.9 s (5x, in_drop_tx ..., gaps_tx ...)` on each line.

## R11-26-1: Pi ms-sdr 3.217 (server report 0xAD)

**What it does:** at client connect, right after the CW settings, ms-sdr sends one
`CMD_SERVER_REPORT` (0xAD, ms-sdr -> client only) saying whether the Pi has local operator audio.
Payload (the usual 4-byte int): byte 0 = sub-code, byte 1 = value.

    sub-code 1 SERVER_REPORT_NO_OPERATOR_AUDIO   value 1 = no local operator audio

Value 1 when `~/.local/mscc/operator-speaker.ini` starts with `OperatorNull` (the dummy speaker
of the new Pi Zero 2 W package), else 0. 0xAD was the unused `CMD_SET_COMMIT_POWER_VALUES`; it
is now a multiplexed report so later server facts need no new opcode (we are short of opcodes).
Clients that don't know 0xAD ignore it, so nothing changes for them.

**Why:** the Zero 2 W has one USB 2.0 line; a USB sound card next to the radio drops audio there,
so the Zero package uses two dummy sound devices and has no local Phones. A client that reads the
report can grey out Phones and use Digital (option for WPF / Avalonia; not required).

**Files:** `rpi/ms-sdr-linux/source/usbavrcmd.h` (`CMD_SERVER_REPORT`, `SERVER_REPORT()`, sub-code
1), `main-controller.c` (`Send_server_reports_to_gui()`), `extern.h`. Zero package:
`rpi/mscc-zero/` (README).

**Windows / Ubuntu port:** not needed for the Windows servers (Windows PCs have their own sound
cards); please treat 0xAD as taken in the Windows / Ubuntu `usbavrcmd.h` too.

**Tested (Ron, Zero 2 W + Ethernet HAT):** the report arrives at connect (ms-sdr log:
`0xAD no local operator audio: 1`), receive clean with the dummy devices.

## R11-27-0: Pi trans 3.165 (remote mic buffer setting)

**What it does:** the remote mic buffer in trans (`remote_mic.c`) was fixed at 100 ms. It is now
set in `~/.local/mscc/remote-mic.ini`:

    BUFFER_MS=200

Range 50 to 300, default 100 (same as before, so nothing changes without the line). trans logs
the value at start: `remote_mic: ... PORT 9101 BUFFER_MS 200 (target 9600 frames, resync above
16800)`. The "skip the oldest audio" point moves with it (target + 150 ms; was 250 ms), and the
ring grew from 16384 to 32768 frames (about 680 ms) so 300 + 150 ms fits.

**Why:** remote audio over WiFi to a Pi Zero 2 W (the Zero's WiFi shares one radio for send and
receive). All packets arrive (100 a second), but some are held back 50 to 120 ms, several times a
minute. With 100 ms in reserve the buffer ran dry (`hold_last reprime`) and the transmit power
dipped about once a second at worst. Ruled out: WiFi power saving, Bluetooth, RF (same at QRP
into a dummy load). The router's channel can't be changed on this one. On a cable: no holdups.

**Tested (Ron, Zero 2 W on WiFi, BUFFER_MS=200):** power steady; WiFi holdups up to 109 ms with
no empty buffer during transmit; FT8 sends and a real FT8 QSO. The 0.1 s extra delay doesn't cut
FT8: WSJT-X unkeys about 13.9 s into the slot, its audio ends about 13.14 s, and with 200 ms it
reaches the radio by about 13.35 s.

**Zero package:** its install step adds `BUFFER_MS=200` once (a line already there is kept).

**Files:** `rpi/SDRcore-trans-linux/sources/remote_mic.c` (`load_config`, ring size, target /
resync), `extern.h` (3.165), `rpi/mscc-init-files-linux/remote-mic.ini` (comment),
`rpi/mscc-zero/postinst-zero-insert.sh`.

**Windows / Ubuntu port:** not done. Their `remote_mic.c` has the same fixed 100 ms
(`FILL_TARGET 4800u`); the same small change would let a WiFi client or host use 200.

## R11-28-1: Pi ms-sdr 3.218 (real SWR over CAT) and 3.219 (your session release request)

**3.219, your NOTE-FOR-RON-server-session-release:** done on the Pi and the Zero. When the session
is released (the client says it is leaving with 0xFE 0, or the keep-alives stop for about 15 s),
`Session_Release()` now also:

1. sets `G_Remote_GUI_Attached = FALSE`, so `Gui_send_param` sends nothing until the next client
   claims the session;
2. puts `si_gui` back to the address from `MSCC_IP` (saved at start-up), not the last client;
3. sends recv `CMD_SET_REMOTE_RX_CTRL` with enable off (port 9100), so the remote receive audio
   stops (`remote_phones: CTRL enable=0` in the recv log).

The panadapter send also checks `G_Remote_GUI_Attached` now, so with no session nothing goes to
the old client. recv itself needed no change. The ms-sdr log shows
`Session_Release. GUI sends stopped; recv remote RX off`.

**Tested (Ron, Zero 2 W):** client with remote audio on, Disconnect: client leaving, session
released, recv enable=0 twice (once from the client, once from the server). Your two-hosts
switching test is not done here yet (we have one radio).

**Windows / Ubuntu / Solidus:** not done (your trees). The change is in
`rpi/ms-sdr-linux/source/main-controller.c` (`Session_Release`, the end of the client address
set-up, the `CMD_GET_SET_PANADAPTER` send); the same three steps fit the other ms-sdr copies.

**3.218: real SWR to WSJT-X over CAT.** The CAT `RM` reply (meter read) always gave 2 dots,
which WSJT-X shows as SWR 1.25. Now, while transmitting, it gives the WiFi SWR meter's SWR,
turned into dots with Hamlib's TS-2000 table (0 = 1.0, 4 = 1.5, 8 = 2.0, 12 = 3.0, 20 = 10.0,
straight lines in between); receiving, or no meter, gives 0 (1.0). File: `comm-port.c`.
The Windows ms-sdr has its own SWR from the radio's meter board as well, so it could use that
when there is no WiFi meter. The WPF client got the same change for its Remote CAT port.

## R11-30-0: FM on the Pi: trans 3.166 / 3.167, recv 3.159 / 3.160, ms-sdr 3.220

FM had no audio filtering at all, on transmit or on receive. Not on the air yet: please test FM
transmit and receive (a repeater with a tone if you can).

**trans 3.166, transmit audio chain** (`dsputils.c` `fm_modulate`): DC remove, 300 Hz high-pass,
750 us pre-emphasis (gain 1 at 1 kHz, levels off at 6 kHz), x2 and clip (the 5 kHz deviation
limit), 3 kHz low-pass (4th order), then the modulator. Before, the mic went straight to the clipper
and the modulator (the SSB filter and the RF FIR are skipped in FM), so the signal had no width
limit. `fm_modulate_reset()` (called from `main.c` on every non-FM block) starts the filters clean.

**trans 3.167, CTCSS encode:** one of the 50 standard tones (67.0 to 254.1 Hz) is added after the
3 kHz low-pass at 12% of full deviation (about 600 Hz); the voice is scaled to 88% so the total
stays at 5 kHz. Only while transmitting FM. `fm_ctcss_set()` in `dsputils.c`.

**recv 3.159, receive audio** (`sdrcore.c` FM block): after de-emphasis, a 300 Hz high-pass (the
repeater's tone is no longer heard) and a 3 kHz low-pass, 4th order (hiss above speech). Plus a
noise squelch: the discriminator output above 5 kHz (only noise lives there) averaged over 10 ms;
opens below 0.15, closes above 0.20 after a 150 ms hang, with a 5 ms fade. It does not depend on
the signal level. The log shows `FM squelch: noise x` every 5 s in FM, to set the levels if needed.
`FM_SQUELCH=0;` in mscc.ini turns it off at start (default on). The FM filter is ±7.5 kHz when the
client's high cut is at its widest (5500); the FM default in `udp_thread.c` is 7500.

**recv 3.160 / ms-sdr 3.220, the client sets tone and squelch** through `CMD_SET_TX_HICUT`
(0xD3), which already goes client -> ms-sdr -> trans and recv, one byte. Values 0..3 stay the TX
filter. New: 0x40 = tone off, 0x41..0x72 = the 50 tones in order, 0x80 = squelch off, 0x81 = on.
- ms-sdr (`user_controls.c`): passes them on but keeps only 0..3 as `User_Controls.TX_hi_cut`.
- trans (`udp_thread.c`): 0x40..0x72 sets the tone, ignores 0x80/0x81.
- recv (`udp_thread.c`): 0x80/0x81 sets the squelch, ignores 0x40..0x72, leaves `G_tx_band_pass`.
- The WPF client (TONE list and SQL button under SIMPLEX, FM only) sends tone, squelch and then
  the real TX filter index every time, so an old server that saves the odd value as its TX filter
  gets it put right at once (it just has no tone).

**Windows / Ubuntu / Avalonia / Solidus:** not done (yours). The Windows servers need the same
four files' worth (trans `dsputils.c` + `udp_thread.c` + `main.c`, recv `sdrcore.c` +
`udp_thread.c` + `dsputils.c`, ms-sdr `user_controls.c`); Avalonia needs the TONE / SQL controls
if you want them.

## R11-30-3: Pi clean-up, ms-sdr 3.226 (recv 3.160 and trans 3.167 not renumbered)

Nothing changes in use; this is tidying of the Pi trees only. You don't need to copy it to the
Windows servers, but some of it may be worth doing there too.

- **Files removed** from the Pi trees: .c files the Makefiles never compiled, `.bak` / `.copy`
  sources, old `Makefile.bak`s, the old Windows project files and `libs` in the Pi trans tree,
  and the unused header folders (`sources/include`, `include/temp`, `sources/temp` in trans).
- **Unused functions removed:** 79 functions nothing called (found with a `--gc-sections` build),
  and their prototypes.
- **Warnings:** the Makefiles now build with `-Wall -Wextra` and no `-Wno-...` flags, and all
  three servers build with no warnings. To get there: about 105 unused variables removed (any
  function call in them kept), `(void)name;` for unused parameters, `strncpy` followed by an
  explicit end-of-string byte, `snprintf` paths in `factory_seed.c` checked for being cut short,
  `int static` -> `static int`, and one sign compare in recv `dsputils.c`. The fall-through in trans
  `udp_thread.c` (SET_IQ_PHASE answers like GET_IQ_PHASE) is on purpose and is now commented.
- **Core files:** `mscc.sh` sets `ulimit -c unlimited`, so a crashing server leaves
  `~/mscc/core.<pid>` for gdb.

## R12-01-1: Pi ms-sdr 3.227, two SWR meters and readings on by default

All in `swr_wifi_meter.c`; the details, the meter set-up (broadcast x.x.x.255) and the WPF side are
in `NOTE-FOR-STEW-SWR-METER-TWO-METERS-2026-12-01.md`.

- `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` (IP or name): the band picks the meter (LF below 1.8 MHz,
  from `G_tune_freq`), switching by itself; a switch clears the old meter's readings, fault and TX
  block. Names are looked up in their own thread; "not found" is logged once.
- `SWR_METER_IP=` may now be a name (before, a name dropped every reading).
- `SWR_METER_TO_GUI` defaults to 1 (was 0). Until the Windows ms-sdr does the same, WPF 12.1.1 with
  the Windows servers shows faults but no readings.

## FYI: Black Pill 3.23 uses your USB names

The Black Pill now uses the same USB names as your PSoC images: "Multus IQ", "Multus IQ Sound",
"Multus IQ Receive", "Multus IQ Transmit". The servers find the radio by "Multus", so the
Windows servers need no change for it.
