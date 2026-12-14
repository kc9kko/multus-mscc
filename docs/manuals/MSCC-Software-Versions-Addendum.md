# MSCC Software Versions Addendum

**Kit R12-13-0** · 2026-12-13

The Operator's Guides describe how MSCC works; this addendum lists the version numbers that
go with the current release. It is updated with every release, so the guides don't change
when only version numbers do. Downloads and what changed in each release:
<https://github.com/N8VET/multus-mscc/releases>.

## Installers

| Computer | File |
|---|---|
| Windows | `mscc-av-R12-13-0-install.exe` → `C:\mscc-av` |
| Raspberry Pi (64-bit, Pi 4 / Pi 5) | `mscc_1.0.117_arm64.deb` and `mscc-av_1.8.0-5_arm64.deb` |
| Ubuntu | `mscc_1.0.118_amd64.deb` and `mscc-av_1.8.0-5_amd64.deb` |

## MSCC programs

| Program | Windows | Raspberry Pi | Ubuntu |
|---|---|---|---|
| MSCC client | MSCC-AV 1.8.0 | MSCC-AV 1.8.0 | MSCC-AV 1.8.0 |
| ms-sdr (server) | 3.221 | 3.227 | 3.217 |
| recv (receive server) | 3.161 | 3.161 | 3.161 |
| trans (transmit server) | 3.168 | 3.168 | 3.168 |

Recv 3.161 and trans 3.168 keep the radio's I/Q stream open when the audio is switched, on Windows, the Pi and Ubuntu.

Windows servers 3.221 / 3.161 / 3.168: they now have the Pi features below (FM, session release, SWR over CAT, CW carrier, mic buffer); not yet tested on the air. MSCC-AV 1.8.0 has no SWR meter settings box (the server reads the meter; see `swr-meter/README.md`).

Pi ms-sdr 3.227: two SWR meters, `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` (IP or name), LF meter below 1.8 MHz; meter readings to the client by default. 3.226: clean-up, core file on a crash. Pi FM (trans 3.166 / 3.167, recv 3.159 / 3.160, ms-sdr 3.220): transmit audio 300 Hz to 3 kHz with pre-emphasis, CTCSS tone for repeaters; receive 300 Hz to 3 kHz, noise squelch (`FM_SQUELCH=0;` in the Pi's mscc.ini turns it off), ±7.5 kHz filter. Pi trans 3.165: remote mic buffer `BUFFER_MS=`. Stored CW carrier: `CW_CARRIER=1;` in the Pi's mscc.ini (Pi install guide). `mscc status` lists packages, servers, firmware and the newest release. Windows ms-sdr 3.214 and later: Zadig or WinUSB (Black Pill 3.17+ needs no Zadig).

Windows and Pi server numbers differ because each build counts up on its own.

## Radio firmware

The radio's firmware must be at least the version below for this release (the calibration is
stored in the radio). After you connect, the client's title bar shows the radio's firmware as
**FW: major.minor**; the major number tells which radio it is. If yours is lower, update it
(Operator's Guide, Chapter 3).

| Radio | Firmware | Status |
|---|---|---|
| Proficio Legacy | 1.237 | tested |
| Geminus MKII | 2.156 | tested |
| Proficio MKII PTT | 3.246 | tested |
| Proficio MKII ATU | 4.247 | tested |
| Geminus Legacy | 5.154 | **built, not hardware-tested** |
| Ultimus Legacy | 6.237 | tested |
| Ultimus MKII ATU | 7.247 | tested |
| Ultimus MKII PTT | 8.246 | tested |
| Black Pill board (any radio) | 3.29 (no Zadig; fixes its receive; keeps QRO cal; HDSDR / Quisk; Line devices; soft clocks; TX stats apart) | tested (Proficio MKII), Pi + Windows |
| Black Pill bootloader | 2026-11-16 (WinUSB in flash mode) | tested on the Pi |

All eight PSoC images and the Black Pill use the USB name Multus IQ; the MKII ones pass 0x9D (paddle Farnsworth) to the keyer (tested on all MKII radios).

Files: Windows `C:\mscc-av\PSoC Firmware\` and `Black Pill Firmware\`; Pi `/usr/share/mscc/firmware/`.

## Keyer (MKII daughter board)

| Item | Version | Status |
|---|---|---|
| Keyer firmware | `Keyer-MCU-app-20261126.hex` (prosigns, repeat play) | tested (Proficio MKII with Black Pill) |
| Keyer bootloader (put on once with the PICkit) | version 2, in `Keyer-MCU-full-20261126.hex` | tested |
| Keyer Firmware Update (window and command line) | R11-12-4 | tested on Windows and Raspberry Pi |

Keyer update needs Black Pill 3.16 or later. Files: `C:\mscc-av\Keyer Firmware\` and `/usr/share/mscc/firmware/keyer/`.
