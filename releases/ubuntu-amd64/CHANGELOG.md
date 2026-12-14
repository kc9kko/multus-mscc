# MSCC for Ubuntu Desktop (x86_64 / amd64) — Change Log (draft)

Currently shipped in this folder:

| Package | Version |
|---------|---------|
| `mscc` (servers, PortAudio, MSCC Init, Volume, firmware, flash tools) | 1.0.118 |
| `mscc-av` (client) | 1.8.0-5 |

The program version of the client is still 1.8.0. Older package files named in the history below are not in this folder.

## R12-13-0 -- mscc 1.0.118 / mscc-av 1.8.0-5 -- 2026-12-13

### Changed
- Servers package mscc 1.0.118 (recv 3.161, trans 3.168, ms-sdr 3.217). The radio's I/Q stream stays open across audio switches.
- Client package renamed `mscc-av` (it replaces `mscc-avalonia` on install). cmd-138 installed `mscc-av` 1.8.0-3 in place of `mscc-avalonia`. cmd-139 shipped `mscc-av` 1.8.0-4 with the filter and Remote audio fixes. cmd-142 shipped package revision 1.8.0-5 and states no change to the client source.
- The program version is still 1.8.0.
## R12-02-0 update -- mscc 1.0.117 / mscc-avalonia 1.8.0-3 -- 2026-12-03

### Changed
- Servers package mscc 1.0.117 with ms-sdr 3.217 (the WiFi SWR meter readings go to the client by default; two meters, HF and LF, by name or IP; a meter with no IP set is taken from any source), recv 3.158, trans 3.164.
- Client package 1.8.0-3 with the SWR meter box removed (the meter is set on the meter itself: UDP target is the network's broadcast address, for example 192.168.1.255, or the PC that runs the servers, port 6999) and the FM button grayed out. The program version of the client is still 1.8.0.

## R12-02-0 — mscc 1.0.115 / mscc-avalonia 1.8.0-2 — 2026-12-02

### Changed
- Servers package mscc 1.0.115: ms-sdr 3.216, recv 3.158, trans 3.164.
- Client package mscc-avalonia 1.8.0-2. The program version of the client is still 1.8.0.
- Built and installed on stew-HP. Official files: `mscc_1.0.115_amd64.deb` and `mscc-avalonia_1.8.0-2_amd64.deb`.
| `mscc-ui` | retired — replaced by `mscc-avalonia` |
| `mscc-firmware` | retired — inside `mscc` since 1.0.79 |
| `mscc-init-gui` | retired — inside `mscc` since 1.0.79 |
| `mscc-portaudio` | retired — inside `mscc` since 1.0.79 |

## mscc 1.0.112 / mscc-avalonia 1.8.0-1 — 2026-11-30

### Changed
- Servers match the Pi package number 1.0.112: ms-sdr 3.216, recv 3.158, trans 3.164.
- Client package revision is 1.8.0-1 so apt installs over the already-installed 1.8.0. The program version stays 1.8.0.
- Built on stew-HP. Not installed yet. Not a GitHub release.

## mscc-avalonia 1.8.0 — 2026-11-28

### Changed
- Folder tabs, backlight, and skins: four built-ins, the Create Skin editor, and Export, Import, and Delete.
- Compact RX IQ, Settings, S/W, and Log.
- Spectrum wheel tuning.
- Servers stay mscc 1.0.105. Installed locally on stew-HP. Not a GitHub release.

## mscc 1.0.105 / mscc-avalonia 1.7.08 — 2026-11-25 (release R11-25-0)

### Changed
- Same contents and number as the Pi `mscc` 1.0.105. Black Pill firmware 3.28 (was 3.24): Line sound devices, HDSDR / Quisk fixes, softer clock edges. The Black Pill updater needs no jumper.
- Servers unchanged: ms-sdr 3.215, recv 3.157, trans 3.163. `mscc-avalonia` 1.7.08 unchanged (rebuilt from the same source).
- From now on Ron's releases carry the Ubuntu packages too.

### Tested
- Built by Ron in WSL Debian; file-by-file check against the Pi 1.0.105 package: only the programs and PortAudio differ. Not yet installed on Ubuntu.

## mscc 1.0.102 / mscc-avalonia 1.7.08 — 2026-11-19

### Changed
- The Ubuntu servers match the Pi at R11-19-1: ms-sdr 3.215, recv 3.157, trans 3.163. A WiFi SWR fault stops transmit. CAT answers the S-meter (`SM`). QRO calibration is kept in a Black Pill 3.24 or later. Each server carries an `MSCC-VERSION` tag. `mscc status` starts with a Versions section.
- Avalonia 1.7.07: on Remote Digital, the mic is silent until the radio is keyed, then silent for 400 ms and a 5 ms fade-in. Key-up fades out over 5 ms. Receive playback is muted while keyed. The Remote Audio window scrolls so Mic and Mic vol stay on a 1366x768 screen.
- Avalonia 1.7.08: Connect shows the server's settings and does not write this client's saved settings over them. Connect still sends spectrum resolution, spectrum smoothing, the audio route, and the noise blanker. CAT Mode changes the radio's mode. If firmware or core has not arrived, MSCC asks after 2.5 s. A fresh band memory uses USB (20 m at 14.074 MHz, 630 m at 474.2 kHz).

### Tested
- Stew, stew-HP, 2026-11-19: SA checks passed (status Versions, TX/RX and QRO cal, WSJT-X TUNE and FT8, CAT S-meter, Remote Audio Mic vol). The radio session was to the Pi, which reported ms-sdr 3.211.

## mscc 1.0.53 / mscc-ui 0.6.75 — 2026-10-11

### Changed
- S-meter needle moves smoothly with the signal (it used to jump one S unit, 6 dB, at a time). The reading still shows whole S units (S9+10), or dBm when clicked.
- S-meter reads the average signal power instead of the peak: noise reads steadier and about one S unit lower; a steady carrier reads the same. Rounded to the nearest dB.
- Receive server 3.145 (Ubuntu). Install mscc and mscc-ui together.

## mscc 1.0.52 / mscc-ui 0.6.74 — 2026-10-11 (superseded)

### Fixed
- Spectrum: a steady signal no longer drops 10-15 dB and jumps back while tuning (each screen pixel now shows the strongest of the points it covers, in the client and in the receiver).
- Spectrum dB scale now matches real dB: a 20 dB change in signal moves the trace 20 dB, so one dB CAL holds at every level.
- Spectrum: no more dark hole (or spike) at VFO -12 kHz; the noise there is levelled to match its surroundings. After a transmission the middle of the spectrum no longer shows a slow-fading dip.

### Added
- S-meter: click the reading to switch between S units and dBm. The choice is remembered.

### Changed
- Spectrum resolution fixed at Max (3200); the selector is gone.
- On first start, dB CAL trim, GRID MIN and the waterfall LOW/HIGH are reset once to new defaults (trim 0 = -83.6, GRID MIN -155, waterfall Proficio -115/-40, Geminus -105/-35). Set dB CAL once with a known signal if you need exact levels.
- S-meter S units round to the nearest unit (S9 is -76 to -73 dBm).
- Spectrum smoothing (PANADAPTER_AVERAGE in ~/.local/mscc/user_controls.ini): 0 looks as before; 1 to 100 give a calmer trace at full frame rate (value x 0.025 s).
- Receive server 3.144 (Ubuntu). Install mscc and mscc-ui together.

## mscc 1.0.51 / mscc-ui 0.6.73 — 2026-10-08 (superseded)

### Fixed
- Transmit server starts when the operator mic is missing or not found (TX voice off; TUNE/CW still work, I/Q output-only).
- Digital audio uses the digital mic even when the operator mic is missing.
- RX IQ START works on 2200 m and 630 m (UI).

If your mic changes, re-run MSCC Init, then Stop/Start MSCC.

## mscc 1.0.50 / mscc-ui 0.6.72 — 2026-10-07 (superseded)

### Fixed
- Receiver DC blocker (spur about 12 kHz below the VFO) and full-block spectrum FFT.
- SPECTRUM RESOLUTION 800 now reaches the receiver.
- MSCC UI dock icon shows as running on the pinned icon (no extra gear icon); the window shows the MSCC icon.

### Removed
- CW tab **PHONES** checkbox (amd64).

## mscc 1.0.49 / mscc-ui 0.6.71 — 2026-10-02 (superseded)

### Added
- **Save settings** in MSCC UI saves the live TX IQ, QRP and amplifier calibration for the connected radio on the server, filed per radio line (`~/.local/mscc/cal/<line>/`). Frequency (PPM) calibration is not part of this.
- The servers detect which radio is connected: the same radio keeps its live calibration; a different radio gets its saved calibration, or the factory calibration if it has none.
- Firmware Upload (bootloader GUI): **Load File** opens `/usr/share/mscc/firmware` when the `mscc-firmware` package is installed. If it is not installed you get a warning and can still browse anywhere.

## mscc-firmware 1.0.1 — 2026-10-07
### Changed
- One firmware file of each type per radio: only the dated `<Name>-YYYYMMDD.cyacd` and `.hex`. The undated duplicates (byte-identical) are gone; upgrading from 1.0.0 removes them.

## mscc-firmware 1.0.0 — 2026-10-02 (superseded by 1.0.1)
### Added
- Radio (PSoC) firmware files for all eight supported radios, installed to `/usr/share/mscc/firmware/<radio>/` for use with Firmware Upload.

## mscc 1.0.48 — 2026-10-02 (superseded by 1.0.49)
### Added
- Factory calibration tables (TX IQ, frequency, QRP power) per radio line installed with the package in `/usr/share/mscc/factory/`.

## mscc-ui 0.6.68 – 0.6.70 — 2026-09-29/30 (superseded by 0.6.71)
### Added
- **SPECTRUM RESOLUTION** control (800 / 1600 / 3200), matching the Windows client.
### Fixed
- Remote audio: switching between Phones and Digital, or turning Remote on with Digital selected, no longer crashes the audio stream.

Earlier changes: see git history.
