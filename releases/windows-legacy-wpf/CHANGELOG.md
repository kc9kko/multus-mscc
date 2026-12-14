# MSCC for Windows — Change Log (draft)

Installer: `mscc-net9-R<version>-install.exe` (WPF client + Windows servers). Install the newest one; older installers in this folder are kept for roll-back only.

## R12-01-1 — 2026-12-01  (WPF 12.1.1; Windows servers unchanged: ms-sdr 3.219, recv 3.158, trans 3.162)

### Changed
- **No SWR meter settings in the client:** the SWR Meter section is gone from Settings (Enable external SWR meter, UDP listen port, HF / LF IP). The server (ms-sdr) reads the meter and sends the readings, the fault and RESET to the client; the client no longer listens to the meter itself or filters meters. Set the meter to broadcast to your network (UDP target x.x.x.255, port 6999). Two meters (HF and LF): `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` in the server's mscc.ini (Pi ms-sdr 3.227 and later).
- **Known gap:** the Windows servers in this installer (ms-sdr 3.219) send the meter readings only with `SWR_METER_TO_GUI=1;` in their mscc.ini, so with them the client shows SWR faults and RESET but no readings until the Windows ms-sdr sends them by default (Stew). With the Pi servers (ms-sdr 3.227) the readings show as before.

### Tested
- On Ron's PC with the Zero (ms-sdr 3.227): readings through ms-sdr, TUN, SWR fault (transmit blocked, TUN refused), RESET.

## R12-01-0 — 2026-12-01  (WPF 12.1.0; Windows servers ms-sdr 3.219, recv 3.158, trans 3.162)

### Changed
- **Windows servers updated (Stew's builds):** they catch up with the Raspberry Pi servers: FM transmit and receive filters, CTCSS tone and noise squelch (the TONE / SQL buttons now work on Windows), session release on Disconnect, SWR fault blocks transmit in the server, real SWR and S-meter to WSJT-X over CAT, stored CW carrier (`CW_CARRIER=1;`, off by default) and the remote mic buffer (`BUFFER_MS=` in `remote-mic.ini`).
- WPF client: no code change since 11.30.3; renumbered 12.1.0.

### Tested
- Servers: Stew's desk tests only (connect, SWR trip blocks transmit, CW). Not yet on the air with FM, session release or calibration writes.

## R11-30-3 — 2026-11-30  (WPF 11.30.3; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- **TX BW is remembered:** the transmit bandwidth you pick is saved (`TX_BW` in MSCC_Client.ini) and comes back at the next start.
- **TX BW warning:** picking 5.5 kHz shows "TRANSMIT BANDWIDTH NOW ABOVE BANDWIDTH NORMS". The change still happens; the warning is not shown when the saved value is loaded at start-up.
- **Remote window** keeps its place and size across restarts (`REMOTE_LEFT` / `TOP` / `WIDTH` / `HEIGHT`), unless that spot is off every screen.

### Fixed
- **Wrong-band frequency at connect** (for example an HF frequency on a Geminus): the client now sends one correction per episode instead of one for every frequency report, so a bad saved LAST_HF / LAST_LF can't keep re-sending (same fix as Avalonia 7c815f67).

### Tested
- Built and in use on Ron's PC (11.30.9, same code).

## R11-30-2 — 2026-11-30  (WPF 11.30.2; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- **Save to Skin** (Settings → UI Appearance, next to Create Skin): saves the spectrum BACKGROUND (and its custom colour), FILL, LINE and the waterfall palette into the selected skin. Picking that skin later puts them back (the palette for both Proficio and Geminus). A built-in skin can't change, so it offers to save a new skin under a name you type. Create Skin's Save As keeps the current spectrum colours too, and Export / Import carry them in the .skin file (same file as MSCC Avalonia). Skins without saved colours leave the spectrum alone. Start-up keeps the colours you last used.

### Changed
- **S/W is a toggle:** the first press opens the Spectrum / Waterfall window and lights the bar, the second press closes it (it used to bring the open window to the front).

### Tested
- On Ron's PC: Save to Skin tried ("works fine"). The S/W toggle built and installed.

## R11-30-1 — 2026-11-30  (WPF 11.30.1; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- **SWR meter entered by name** (for example `hf-swr-meter.local` in Settings): 11.30.0 compared the name with the meter's IP, so it threw away every report from the meter: no FWD / SWR readings, no red RESET after a trip, and the server kept transmit blocked (TUN did not key) until the meter was reset by hand. The name is now looked up first; if it can't be, every meter is taken, as before.

### Changed
- Remote Audio window: "VAC" dropped from the digital labels (DIGITAL RX, DIGITAL MIC TX, Mute digital play).

### Tested
- On Ron's PC with the radio: TUN keys, the meter readings are back, and a real trip shows the red RESET and clears with it.

## R11-30-0 — 2026-11-30  (WPF 11.30.0; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- **FM TONE and SQL** (under SIMPLEX, FM only): **TONE** picks a CTCSS tone (67.0 to 254.1 Hz, or TONE off) sent with FM transmit, for repeaters that need one. **SQL** turns the FM noise squelch on or off (lit = on). Both are saved. They need the Pi servers in this release (ms-sdr 3.220, trans 3.167, recv 3.160); the Windows servers don't have them yet, and an older server ignores them.
- **PTT lit when WSJT-X keys the radio:** when WSJT-X or another CAT program transmits, PTT shows red and the meter shows FWD / SWR. PTT can't be clicked until it goes back to receive.

### Changed
- **SIMPLEX** is a light-bar button (it was a check box): lit = simplex.
- **SWR fault:** one SWR METER FAULT window per fault, and it no longer blocks the main window (a meter that kept flipping could stack 20 of them). The fault now clears only when the meter has said "no fault" for 3 seconds (or has gone quiet), not on one packet. RESET stays on the meter face for the whole fault. With two meters on, only the active one counts (LF on Geminus, HF on Proficio) when its IP is filled in Settings. A fault still forces receive, even with the SWR meter unticked in Settings.
- **Right panel:** the FM buttons show only in FM and CW SPEED / CW PITCH only in CW; NB / NR / AN have a NOISE heading; all headings are on the left. RIT and Clear sit side by side, and LOG moved to the bottom of the right panel.
- **Remote Audio window:** Playback EQ is in the PHONES RX box; the lower box is MIC TX.

### Fixed
- **CMP** and the COMPRESSION slider were greyed on Remote Phones when the local audio was left on Digital. They now follow the audio path in use.

### Tested
- On Ron's PC: SIMPLEX, the new layout and CMP on Remote Phones tried with the radio. TONE / SQL and the SWR fault changes built and installed; Stew tests FM on the air.

## R11-29-0 — 2026-11-29  (WPF 11.29.0; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- **Light bar = state.** The bar under a button now only shows on buttons that stay on or pick one of a group (bands, modes, PTT, TUN, AMP, NB, NR, LOG, S/W, KNOB, Remote and the like). Buttons that act once (A>B, B>A, A<>B, Clear RIT, Save settings, filters, Step, AGC, SAVE / RESET buttons, R and P on the CQ slots, the S/W window buttons and so on) have no bar, and their text is centred.
- **Input boxes:** text boxes, lists and the number boxes next to the sliders are dark grey with white text in every skin (they were white on the light skins). List rows go lighter grey on hover and when picked. The numbers in those boxes are white now (were green).
- **KNOB** has the light bar again: lit while the knob window is open. Click KNOB again, or close the knob with X, to close it.
- **Remote** is one of Phones / Digital / Remote: pressing Remote while it is on keeps Remote and brings its window up (it used to switch back to Phones or Digital). Close the Remote window with X, or pick Phones or Digital, to leave Remote.

### Tested
- On Ron's PC: buttons and input boxes looked at, Remote and the KNOB toggle tried with the radio.

## R11-28-2 — 2026-11-28  (WPF 11.28.2; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- **AUTO TUN** (as in the original MSCC): right-click **TUN** to switch between TUN and AUTO TUN (saved). With AUTO TUN, a band change from a band button or from CAT (the Remote Audio CAT port or CAT on the server) tunes for 10 s by itself; the button counts down. Only on the MAIN tab, when connected, inside an amateur band, not while transmitting and not with an SWR fault. A TUN click, PTT, a calibration tab or Disconnect stops it early. Tuning across a band edge with the wheel, knob or spectrum does not start it.
- **Tuning knob:** **KNOB** on the VFO row opens a window with a big knob and the active VFO's frequency. Drag round it (about 100 steps a turn, faster spin = bigger steps) or roll the wheel over it (Ctrl = 10 steps); each step is the current STEP. It remembers its place.
- Colour chart (UI BACKGROUND / BUTTON / ACCENT CUSTOM): the client changes live while you move the sliders (Cancel puts the colours back), and **LINK** moves R, G and B together for grey scale.

### Fixed
- The colour chart window was cut off at the bottom (OK / Cancel hidden).

### Tested
- Knob, colour chart and AUTO TUN built and the knob drawn on Ron's PC; AUTO TUN not yet tried with the radio.

## R11-28-1 — 2026-11-28  (WPF 11.28.1; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- **Skins** (from Stew's Avalonia 1.8.0) in Settings → SKINS: **Off** (the default: today's look, the UI Appearance colours work as before), **Steel**, **Classic**, **Dark**, **Olive**. A skin changes the faceplate, all text to one colour, the buttons, the tabs and the check boxes. While a skin is on, the UI Appearance colours are greyed out. TINT and BACKLIGHT are never changed by a skin.
- **Create Skin...**: make your own skin from three colours (face, text, buttons) with Hue / Saturation / Brightness or a hex code and a live sample. **Export...**, **Import...** and **Delete** work with `.skin` files, the same files MSCC Avalonia uses (saved in `%LOCALAPPDATA%\MSCC-NET9\skins`).
- **TINT** slider in Settings → UI Appearance: turns the colour of the backlit VFO and meter faces round the colour wheel (far left = the original amber).
- Every slider moves with the mouse wheel (Ctrl = bigger steps), including BACKLIGHT, TINT, the colour picker and the Remote Audio window.
- **Real SWR to WSJT-X** over the Remote Audio CAT port (it always read 1.25): the SWR the client shows from the WiFi meter, on transmit.

### Changed
- **Disconnect** tells the server the client is leaving, so the session is free at once (it took about 15 s). **Closing the window (X)** now does everything Disconnect does: remote receive audio off and the server back to its own audio, split off, then "leaving".
- Folder-style tabs: the selected tab joins its panel; the tab row draws the panel's top line. Under a skin the tab panels are see-through with an etched outline.
- The spectrum (MAIN, RX IQ, FREQ CAL) sits in a dark bezel like the VFOs.
- RX IQ tab is more compact so RESET ALL stays in view on a 1024-wide window.
- S/W and LOG windows: light-bar buttons, PowerSDR-style sliders, tighter spacing.

### Tested
- Ron's PC with the Zero 2 W servers: TINT, SWR 1.5 shown the same on the meter, client and WSJT-X (ATU bypassed), Disconnect and X with remote audio (server log: client leaving, recv remote audio off). Skins, editor, export / import / delete, tabs and spectrum bezel checked by launching the client on the PC (not connected); import / export file windows not tried.

## R11-28-0 — 2026-11-28  (WPF 11.28.0, now maintained by Ron; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- **Backlit VFO faces:** cream LCD look, large MHz.kHz digits with smaller Hz digits, and a strip showing the US band-plan section (PowerSDR band text, e.g. "20M FT8"). Roll the wheel over a digit to tune that digit. A red dot marks the active VFO; the other one is dimmed.
- **Backlit meters:** the S-meter and ALC have the same cream face. The S-meter face reads S-METER, FWD / SWR, or SWR FAULT (red). **BACKLIGHT** slider in Settings → UI Appearance (20–100 %) dims the VFOs and meters together.
- **VFO button row** under VFO B: A>B, B>A, A<>B, SPLIT and STEP.
  - SPLIT receives on VFO A and transmits on VFO B, in VFO A's mode. **Same band only**: the power calibration, TX IQ and amplifier filters follow VFO A's band. Selecting VFO B, a band change, a cal / IQ tab or Disconnect turns it off.
  - STEP sets the wheel step over the spectrum / waterfall.
- CW tab: **REPEAT** play of a CQ memory with a pause of 1–30 s (keyer 20261126; a paddle tap stops it), and a prosign legend line.
- CW tab **HOLD** shows real milliseconds (the radio counts 10 ms units), ± steps of 50 ms. **AUTO** sets the hold between letter and word spacing from SPEED / FARNSWORTH.
- Phones is greyed out when the server is a Zero 2 W without a sound card (Pi ms-sdr 3.217+), and Digital is used.

### Changed
- Light-bar buttons and PowerSDR-style sliders throughout.
- RIT moved to the right panel with the CW controls, as a light-bar RIT button. LOG and Save settings moved to the left panel. The left-panel Step button was removed (STEP is on the VFO row).
- Tooltips wrap (max 420 px) and stay inside the window.

### Fixed
- Wheel tuning over the spectrum tunes the **active** VFO (it always tuned VFO A) and rounds to the step.
- FM: the −100 kHz repeater offset (Simplex unchecked) is used only on the 10 m repeater outputs, 29.610–29.700 MHz. Elsewhere FM is simplex and VFO B is left alone (it was set to A − 100 kHz on every band).

### Tested
- Ron's PC with the Pi servers (Proficio MKII, Black Pill): look, VFO row, A>B band fix, backlight. SPLIT and the FM change were built and checked off-screen, not yet tested on the air. Installer built on Ron's PC, not installed yet.

## R11-26-0 — 2026-11-26  (keyer firmware 20261126; WPF 11.26.0 = 11.25.1 renumbered; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Added
- Keyer firmware `Keyer-MCU-app-20261126.hex` in `C:\mscc-net9\Keyer Firmware\` (MKII daughter board): prosigns in the CQ memories, one character each: `*` = SK, `(` = KN, `&` = AS (`=` BT and `+` AR as before).
- Same keyer firmware: repeat play. The keyer can play a memory over and over with a pause of 1 to 30 s between plays, receiving during the pause; a paddle tap stops it. The client needs a Repeat control to use it (not in this client yet).

### Changed
- Windows installer `mscc-net9-R11-26-0-install.exe`. The client is the same as 11.25.1 with a new number; the Windows servers are the same as R11-19-2.

### Tested
- Keyer 20261126 in Ron's Proficio MKII (Black Pill, Pi): prosigns on the air, repeat play started and stopped with a paddle tap. Installer built on Ron's PC, not installed yet.

## R11-25-2 — 2026-11-25  (keyer firmware 20261125; WPF 11.25.2 = 11.25.1 renumbered; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- Keyer firmware `Keyer-MCU-app-20261125.hex` in `C:\mscc-net9\Keyer Firmware\` (MKII daughter board): with Farnsworth on the paddles, a normal pause between letters no longer turns into a word space. The keyer now ends a word after a pause of 7 dits at the Farnsworth speed (646 ms at 13 wpm), the same at any character speed. Before, it was 5 dits at the character speed (330 ms at 18 wpm, 240 ms at 25 wpm), so letters were often sent as separate words.

### Changed
- Windows installer `mscc-net9-R11-25-2-install.exe`. The client is the same as 11.25.1 with a new number; the Windows servers are the same as R11-19-2.

### Tested
- Keyer 20261125 in Ron's Proficio MKII (Black Pill, Pi), measured from the radio's own keying: 18/13, 18/15, 20/15, 25/13 and 25/15 wpm, letters kept together, letter and word gaps as set. Installer built on Ron's PC, not installed yet.

## R11-25-1 — 2026-11-25  (Black Pill firmware 3.29; WPF 11.25.1 Launch Servers fix; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- WPF 11.25.1: **Launch Servers is only for a Host on this PC** (127.0.0.1). With another Host (for example the Pi, `proficio.local`), MSCC unticks Launch Servers and greys it out, and Connect never starts servers on this PC. Before, a ticked box with a remote Host started the Windows servers anyway (they could not find the radio and showed warnings). Switching Host back to 127.0.0.1 makes the box clickable again; it stays unticked until you tick it.

### Changed
- Black Pill firmware 3.29 in `C:\mscc-net9\Black Pill Firmware\`: the pill's audio counters (`audio-stats.py`) count receive faults only. Receive packets missed while the radio transmits (and for 2 s after) are counted apart, with the transmit time. Nothing changes for operating.
- Windows installer `mscc-net9-R11-25-1-install.exe`. The Windows servers are the same as R11-19-2.

### Tested
- WPF 11.25.1 against the Pi servers (Ron): with Host `proficio.local` the box unticks and greys out, Connect starts nothing on the PC; Host 127.0.0.1 makes it clickable again. Black Pill 3.29 in Ron's Proficio MKII (Pi): FT8 and TUNE, transmit time counted as 52.9 s / 5 key-downs, the same as the server logs, receive drops 0. Installer built on Ron's PC, not installed yet.

## R11-25-0 — 2026-11-25  (Black Pill firmware 3.28; WPF 11.25.0 = 11.19.2 renumbered; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- Black Pill firmware 3.28 in `C:\mscc-net9\Black Pill Firmware\`: softer edges on the clock and data lines to the codec (LRCK, BCK, transmit data), so they ring less. Only Black Pill boards are affected.
- Black Pill updater (`Black Pill Firmware\stm32-app-flash.exe`): **no jumper needed.** **Burn application** now puts the pill into flash mode by itself, burns, waits for the radio and shows the new firmware version, as the Pi tool does. **List DFU devices** is now **Check Radio** (shows the running version, flash mode, or not found). A good burn is no longer reported as an error because of the normal "get_status" message. The BOOT jumper still works as a fallback.
- Windows installer `mscc-net9-R11-25-0-install.exe`. The client is the same as 11.19.2 with a new number; the Windows servers are the same as R11-19-2.

### Tested
- Black Pill 3.28 in Ron's Proficio MKII on Windows, flashed with the new updater (and burned again over itself from its window by Ron). Overnight 8.4 h (FT8, two TUNEs): no receive resyncs, no frame errors, no overruns. Still to come: Stew's scope check at the codec and a high-SWR TUNE. Installer built on Ron's PC, not installed yet.
- Added later the same day: the Ubuntu packages `mscc_1.0.105_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` (Black Pill 3.28; servers unchanged), built by Ron, not yet installed on Ubuntu. Windows and Pi files unchanged.

## R11-24-0 — 2026-11-24  (Black Pill firmware 3.27; WPF 11.24.0 = 11.19.2 renumbered; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- Black Pill firmware 3.27 in `C:\mscc-net9\Black Pill Firmware\`:
  - HDSDR and Quisk work with the pill, as with the PSoC (SoftRock crystal, frequency format and start-up frequency).
  - Windows shows the pill's sound devices as `Line (Multus IQ Sound)` both ways (a PC that has seen an older pill may keep the old name `Line (Multus Sound)`; it is the same device), as the PSoC, with no audio enhancements or volume slider. After updating the pill, point MSCC (and HDSDR) at the new Line devices.
- Windows installer `mscc-net9-R11-24-0-install.exe`. The client is the same as 11.19.2 with a new number; the Windows servers are the same as R11-19-2.
- New guides: `docs/MSCC-Burning-Black-Pill-Firmware.md` and `docs/MSCC-Burning-PSoC-Firmware.md` (Windows, Pi, Ubuntu; updates and new chips). The Updating Firmware guide now points to them.

### Tested
- Black Pill 3.27 in Ron's Proficio MKII (Pi): ms-sdr reads 3.27, recv and trans find the radio. Not yet tested on Windows. Installer built on Ron's PC, not installed yet.

## R11-22-0 — 2026-11-22  (Black Pill firmware 3.25; WPF 11.22.0 = 11.19.2 renumbered; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- Black Pill firmware 3.25 in `C:\mscc-net9\Black Pill Firmware\`. The pill can store a CW carrier (one 1 ms block) and play it in CW instead of the transmit audio from the PC. It stays off until a server sends the block; today's servers don't, so the radio works as with 3.24.
- Windows installer `mscc-net9-R11-22-0-install.exe`. The client is the same as 11.19.2 with a new number; the Windows servers are the same as R11-19-2.

### Tested
- Black Pill 3.25 in Ron's Proficio MKII since 2026-11-21 (Pi: receive, FT8, CW, TUNE). Installer built on Ron's PC, not installed yet.

## R11-19-2 — 2026-11-19  (WPF 11.19.2 one-cable Digital TX guard; Windows servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- Remote digital: a one-cable VB-Cable setup no longer sends a short burst of received audio at key-down. While keyed, MSCC stops playing receive audio into the cable, and it drops the first 400 ms of transmit audio after key-down. The mic is silent in Digital while not transmitting. When the mic goes from silence to live, the level ramps from 0 to full over 5 ms.

### Changed
- Windows installer `mscc-net9-R11-19-2-install.exe`. The Windows servers are the same as R11-19-1.

### Tested
- Installer built on Shack. Not installed on NEW-HP yet.

## Avalonia 1.7.08 — 2026-11-19  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Fixed
- Connect no longer writes this client's saved settings over the server. The server's frequency, mode, filters, AGC, power, CW settings, and the rest stay, and the client shows what the server reports. Connect still sends spectrum resolution, spectrum smoothing, the audio route, and the noise blanker (the receiver starts with the blanker on until told).
- WSJT-X Mode (CAT) now changes the radio's mode, not only the on-screen label. DIG-U is used when Remote Digital is on.
- After connect, if the firmware or core version has not arrived in 2.5 s, MSCC asks whether to request it. No leaves the session running.
- Noise blanker limits match the controls: pulse 50–510 µs, threshold 1–1000, including values loaded from settings. A saved pulse below 50 becomes 50.
- A fresh band memory uses USB: 20 m at 14.074 MHz, 630 m at 474.2 kHz.

### Changed
- The transverter on/off report from the server is stored. There is no new control, and the report is not written back.
- The temporary microphone peak lines from 1.7.07 are gone. The digital transmit guard (400 ms silence, then a 5 ms fade) is unchanged.

### Tested
- Built on stew-HP (amd64). Stew has not run the checklist yet.

## Avalonia 1.7.07 — 2026-11-19  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Fixed
- Remote Digital (WSJT-X): the wide noise bump at the start and end of TUNE and FT8. While Digital is not keyed the mic sends silence, so the radio's transmit buffer is empty at key-down. At key-down the mic stays silent for 400 ms, then fades in over 5 ms. At key-up it fades out over 5 ms, then silence. Receive playback is muted while keyed and comes back at key-up. Phones remote is unchanged.
- Remote Audio window: the control panels scroll and the log is a short box, so Mic and Mic vol stay reachable on a 1366x768 screen. The window is kept on the screen. Debug Log opens beside Remote Audio.

### Tested
- Built on stew-HP (amd64). Not smoked yet.

## WPF 11.19.2 — 2026-11-19  (drop-in built first; shipped in the R11-19-2 installer above)

### Fixed
- Remote digital: a one-cable VB-Cable setup no longer sends a short burst of received audio at key-down. While keyed, MSCC stops playing receive audio into the cable, and it drops the first 400 ms of transmit audio after key-down.
- The mic is silent in Digital while not transmitting, so the Pi's transmit buffer holds only silence at key-down.
- When the Digital mic goes from silence to live, including the end of the 400 ms dump, the level ramps from 0 to full over 5 ms instead of stepping.

### Tested
- Built on Shack as a drop-in to C:\mscc-net9. The installer is R11-19-2 above.

## R11-19-1 — 2026-11-19  (WPF 11.19.1 = 11.18.4 code, new number only; Black Pill 3.24; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- New number only, to match the installer. Nothing changed for Windows; this release is for the Raspberry Pi (`mscc status` shows the installed versions, the servers carry their version number).
- From this release on, the release page carries every installer (also the unchanged ones), with a version table at the top; only the newest release and one earlier one are kept.

## R11-19-0 — 2026-11-19  (WPF 11.19.0 = 11.18.4 code, new number only; Black Pill 3.24; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- Black Pill firmware 3.24: the radio also keeps the QRO (amplifier) calibration per band, as it already keeps the QRP and I/Q calibration. Only the Raspberry Pi servers use it so far (Pi ms-sdr 3.214 + trans 3.162); the Windows servers keep using `amplifier_cal.ini` and work with 3.24 as with 3.23.
- Nothing else changed for Windows. The other changes in this release are on the Raspberry Pi (CAT S-meter read, transmit stopped on a WiFi SWR meter fault).

### Tested
- Ron's rig (Proficio MKII with Black Pill 3.24) on the Pi: QRO cal copied into the radio, read back after a restart and after a rig power cycle; a 20 m recalibration reached the radio.
- The client and Windows servers are the same code as R11-18-4.

## R11-18-4 — 2026-11-18  (WPF 11.18.4, Stew's remote mic fix; Black Pill 3.23; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- Remote digital transmit no longer scrambles 10 ms microphone chunks when the capture thread wakes late. Buffers are handed out oldest first. The debug log adds late= and maxq=.

### Tested
- Built and smoked on Shack (spectrum analyzer, WSJT-X TUNE, drive and mic-gain sliders).

## R11-18-3 — 2026-11-18  (WPF 11.18.3 = 11.16.2 code, new number only; Black Pill 3.23; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- New number only, to match the installer. Nothing changed for Windows; this release is for the Raspberry Pi transmit server 3.161 (QRP / QRO calibration files are written once per calibration, not at every pause of the slider).

## R11-18-2 — 2026-11-18  (WPF 11.18.2 = 11.16.2 code, new number only; Black Pill 3.23; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- The client's title bar shows 11.18.2, to match the installer. R11-18-1 still showed 11.18.0. Nothing else changed from R11-18-1.

## R11-18-1 — 2026-11-18  (Black Pill 3.23 only; WPF 11.18.0 and servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Changed
- Black Pill firmware 3.23: the radio now shows up as "Multus IQ" (sound devices "Multus IQ Sound", "Multus IQ Receive", "Multus IQ Transmit"), the same names as the PSoC radios. It was "Multus Control" / "Multus Sound". MSCC finds the radio either way. Windows may keep showing the old names in Sound settings until you unplug the radio and plug it back in.

### Tested
- Ron's rig (Proficio MKII with Black Pill) on the Pi: the servers found the radio under the new name; receive, FT8 and calibration normal.
- The client and Windows servers are the same files as R11-18-0.

## R11-18-0 — 2026-11-18  (WPF 11.18.0 = 11.16.2 code, new number only; Black Pill 3.22; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- Black Pill firmware 3.22: the receive could also get stuck in a second way (spectrum all bright yellow, no audio), seen once during normal FT8 with no high SWR. The Black Pill now also watches the audio chip's frame errors and restarts the audio chip by itself, a little more thoroughly than 3.19 did. It loses about 0.2 s of receive and never does this while transmitting.

### Tested
- Ron's rig (Proficio MKII with Black Pill) on the Pi: about 10 TUNEs at SWR 2.3, up to 169 W. The Black Pill fixed the receive 7 times by itself and the spectrum stayed normal throughout. Both faked slip tests are fixed in about 0.2 s.
- Installer built from the R11-16-2 code; the client is only renumbered.

## R11-17-0 — 2026-11-17  (WPF 11.17.0 = 11.16.2 code, new number only; Black Pill 3.19; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- Black Pill firmware 3.19: after a TUNE into a high SWR the radio's receive could get stuck (spectrum all bright yellow, S-meter S9+40, no audio) until NRST on the Black Pill. The receive data had slipped one bit. The Black Pill now notices this and restarts its audio chip by itself, losing about 0.1 s of receive. It never does this while transmitting.

### Tested
- Ron's rig (Proficio MKII with Black Pill) on the Pi: a faked slip was fixed in about 0.2 s; no false restarts at power-up, server restart, band changes or TUNE; receive normal.
- Installer built from the R11-16-2 code; the client is only renumbered.

## R11-16-2 — 2026-11-16  (WPF 11.16.2; servers unchanged: ms-sdr 3.214, recv 3.155, trans 3.159)

### Fixed
- The filter passband is a 12% sky-blue tint; dB grid now drawn through the passband, so the band stays visible on light and dark backgrounds and signals inside the filter stay readable.
- The "Orange filter edges" comment was wrong; the edges were already sky blue RGB(32,176,255). The comment now says sky blue. Colour unchanged.

### Tested
- Built and smoked on Shack. Installer `mscc-net9-R11-16-2-install.exe` (Stew); installed on Ron's PC, versions checked.

## Avalonia 1.7.06 — 2026-11-16  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Fixed
- The filter passband on the spectrum is much more transparent (fill reduced from B+30/G+40/R+70 to B+5/G+10/R+16), so signals inside the filter stay clearly visible, like PowerSDR.
- The filter edge lines are sky blue RGB(32,176,255), matching WPF. They had been orange because DrawVLine's (b,g,r) arguments were swapped.

### Tested
- Built and smoked on Ubuntu amd64. Pi arm64 package not built in this step.

## Avalonia 1.7.05 — 2026-11-16  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Fixed
- Avalonia packages 12.1.1 → 12.1.6. The 12.1.1 X11 event loop kept the client busy while idle (about half a core on the Pi even when not connected). Ron measured idle 0.2–0.3 % on 12.1.6.
- The AGC button no longer shows SLO at every start. It now keeps SLO / MED / FST from the saved level.
- CMP is greyed and not clickable in Digital, like WPF. It still turns off when you enter Digital, and comes back for Phones.

### Tested
- Built and smoked on Ubuntu amd64. Pi arm64 package not built in this step.

## R11-16-1 — 2026-11-16  (ms-sdr 3.214, Black Pill 3.17; client 11.15.0 unchanged)

### Changed
- ms-sdr 3.214 talks to the radio through the Zadig driver (libusb-win32) or Windows' own WinUSB
  driver and picks the right one by itself (Zadig first). New file next to it: `libusb-1.0.dll`.
- Black Pill firmware 3.17: the radio asks Windows for WinUSB itself, so it needs no Zadig.
  New Black Pill bootloader (ST-Link, new boards): flash mode also needs no Zadig.

### Fixed
- WiFi SWR meter on Windows: the meter link failed at start-up, so the meter never got the
  "tuning" flag and could trip during an ATU tune.

### Tested
- Ron, Proficio MKII with Black Pill 3.17: WinUSB and Zadig, receive, TUNE with the meter,
  QRP and AMP calibration. PSoC radio on 3.214: asked of Stew.

## PSoC firmware — 2026-11-16  (released in R11-16-0)

### Changed
- USB product name is "Multus IQ" on all eight radios: Proficio Legacy 1.237, Ultimus Legacy 6.237, Geminus Legacy 5.154, Geminus MKII 2.156, Proficio MKII PTT 3.246, Proficio MKII ATU 4.247, Ultimus MKII ATU 7.247, Ultimus MKII PTT 8.246.
- The three MKII trees forward 0x9D SET_PADDLE_FARNSWORTH to the keyer PIC.

### Tested
- Keyer PIC update tested on all MKII radios and works.
- Geminus Legacy 5.154 is built but not hardware-tested.
- Shack TUNE bursts were the PC/USB cable, not the firmware.

## WPF 11.15.0 — 2026-11-15  (not a new Windows installer; drop-in to C:\mscc-net9)

### Fixed
- QRP CAL CALIBRATE and TX/TUNE now set mode TUNE and send 0xA6 before 0xAC, and restore the previous mode on stop, leaving the tab, disconnect, or close. AMP CAL leave-tab already stopped TX; disconnect and close now use that same leave path.

### Changed
- QRP CAL and AMP CAL use the current VFO if already on that band, else last-used, else the main-tab button default. QRP sends 0xA1 then 0xB6. AMP uses the same picker, then 0xB6, 0xF9 and 0xFA. Opening the tab auto-selects the band. Last-used is not overwritten during cal. LF not yet tested on Geminus.

## Avalonia 1.7.04 — 2026-11-15  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Changed
- QRP CAL and AMP CAL now use the last frequency tuned on that band (or the current VFO if you are already there, or the main-tab default if the band has not been used). Opening the tab auto-selects the band you were on. The freq box and the transmit frequency stay the same. Tested on Ubuntu (Ultimus MKII). LF not yet tested on Geminus.

### Fixed
- AGC FAST RELEASE is 0–2000 ms in steps of 10, like WPF, including the view-model and settings clamps (was 0–100 on the slider, 0–1000 in the clamps). The value is kept after a reload. Mouse wheel on this slider is one notch = 10 ms.

### Known
- Leaving the AMP CAL tab while still keyed does not yet force-stop AMP TX (QRP leave-tab already does). Do not jump from AMP to QRP while keyed.

## Avalonia 1.7.03 — 2026-11-15  (not a new Windows installer; WPF and the Windows servers are unchanged)

### Added
- Main-window sliders move one SmallChange per mouse-wheel notch, like WPF (RIT step 10, IQ sliders step 1). AGC FAST RELEASE was left at 0–100 in this build; Ron has since confirmed 0–2000 ms, step 10, for a follow-up.

### Fixed
- QRP CAL CALIBRATE and TX/TUNE now set mode TUNE and send 0xA6 before keying 0xAC, and restore the previous mode on stop, leaving the tab, or disconnect. That stops phone audio on the tune carrier.

## R11.14.3 — 2026-11-14  (`mscc-net9-R11-14-3-install.exe`, title bar 11.14.3)

### Fixed
- RX I/Q calibration: ending a session (leaving the RX IQ tab, pressing START again, disconnecting or closing) now tells recv to forget the band, so later I/Q changes can't land on that band without pressing RX IQ START first. recv 3.155 also forgets it when you change band.
- ms-sdr 3.213 and trans 3.159 unchanged.

## R11.14.2 — 2026-11-14  (`mscc-net9-R11-14-2-install.exe`, title bar 11.14.1)

### Fixed
- Spectrum and waterfall: a carrier on the tuned frequency now sits on the centre line at every zoom. Before, it was hidden just left of the line at 1x and one pixel right of it at 4x. Peak markers use the same maths.
- ms-sdr 3.213: in AM the carrier sat about 140 Hz left of the centre line; it is now on centre (the AM receive offset is now 12000 Hz, as in every other mode).
- recv 3.154 and trans 3.159 unchanged.

## R11.14.1 — 2026-11-14  (`mscc-net9-R11-14-1-install.exe`, title bar 11.13.6)

### Changed (servers)
- ms-sdr 3.212: the CAT commands TX0; and TX1; now key the radio, the same as TX;. Programs that send TX0; or TX1; now key. The transmit audio still comes from the source the client chose.
- Client unchanged (11.13.6); recv 3.154 and trans 3.159 unchanged.

## R11.13.5 — 2026-11-13  (`mscc-net9-R11-13-5-install.exe`, title bar 11.13.6)

### Changed (client)
- Clear RIT now only puts the RIT offset back to 0; the RIT box stays on.
- RIT is kept across restarts: the RIT box and the offset are saved and sent to the servers when you connect.
- Servers unchanged (ms-sdr 3.211, recv 3.154, trans 3.159).

## R11.13.4 — 2026-11-13  (`mscc-net9-R11-13-4-install.exe`, title bar 11.13.4)

### Added (client, Remote Digital: WSJT-X on this PC, radio on another computer)
- WSJT-X PTT = RTS (or DTR) now works in Remote Digital, as it does locally. Turn on the PTT line box in Settings → COM Port (PIN=1).
- WSJT-X right-click Tune works in Remote Digital: TUN comes on and stops by itself after 10 s, or at a second right-click (same as local).
- The Remote window's CAT line shows which PTT works: "PTT: CAT or RTS" or "PTT: CAT (PTT line off in Settings)".
- The Remote window keeps its devices by name, separately for Phones and Digital, and remembers Phones or Digital for the next start.

### Fixed
- Settings → COM Port: the PTT line box was turned off at every start (comm-port.ini got PIN=0). This also affected local PTT by RTS.
- Changing the COM port, baud rate or PTT line in Settings while in Remote Digital now applies at once.
- ms-sdr 3.211: PTT by DTR (PIN=2) never keyed; it does now. The log shows the real Windows error when the CAT port can't be opened.
- recv 3.154 and trans 3.159 unchanged.

## R11.13.3 — 2026-11-13  (`mscc-net9-R11-13-3-install.exe`, title bar 11.11.4)

### Changed
- Black Pill flasher (`stm32-app-flash.exe`): the hint in its window now gives the real steps (fit the BOOT jumper, press NRST, burn, remove the jumper, press NRST). It used to say "hold KEY (PA0) + NRST".
- New guide: Updating Firmware (`docs/manuals/MSCC-Updating-Firmware.pdf`): PSoC, Black Pill and keyer on Windows and the Pi.
- Everything else unchanged from R11-13-2 (servers ms-sdr 3.209, recv 3.154, trans 3.159).

## R11.13.2 — 2026-11-13  (`mscc-net9-R11-13-2-install.exe`, title bar 11.11.4)

### Fixed (servers: ms-sdr 3.209, recv 3.154, trans 3.159)
- Server pop-up messages: the queue held 50-byte slots (its sizes were swapped), so a long message ran into the next one and a second pop-up close behind the first could be lost.
- Heat sink temperature averaging: a reset cleared only part of the stored readings.
- ms-sdr start-up: if startup.ini had no FREQUENCY= or MODE= line, a random value was used; now 0.
- recv: an unknown low-cut value left the filter edge unset; it now keeps the current one.
- Log lines print 32-bit numbers with the right format (log text only).
- The recv and trans start-up log lines show the real version (were fixed text: recv 3.151, trans 3.158).
- Client and firmware unchanged.

## R11.12.9 — 2026-11-12  (`mscc-net9-R11-12-9-install.exe`, title bar 11.11.4)

### Changed
- Installing over an existing MSCC-NET9 now updates it in place, with no "uninstall MSCC-NET9?" question.
- New page in the setup wizard: "Your settings are kept. Installing, updating or uninstalling MSCC-NET9 does not touch your settings. They are stored separately in %LOCALAPPDATA%\MSCC-NET9".
- Tested: fresh install, install again, uninstall (settings kept).
- Everything else unchanged from R11-12-6. (R11-12-7 and R11-12-8 were test builds, not released.)

## R11.12.6 — 2026-11-12  (`mscc-net9-R11-12-6-install.exe`, title bar 11.11.4)

### Changed
- Black Pill app flasher (`Black Pill Firmware\stm32-app-flash.exe`): **List DFU devices** and **Burn application** now say "No Black Pill in flash mode found. Fit the BOOT jumper and press NRST (LED B), then try again." when the pill is not in flash mode (List used to show only the dfu-util copyright text). The dfu-util copyright text is no longer shown.
- Everything else unchanged from R11-12-5.

## R11.12.5 — 2026-11-12  (`mscc-net9-R11-12-5-install.exe`, title bar 11.11.4)

### Added
- Uninstaller: MSCC-NET9 now appears in Windows Settings → Apps & features, and `C:\mscc-net9\Uninstall.exe` removes the program files and shortcuts. Your settings in `%LOCALAPPDATA%\MSCC-NET9` are kept. Tested: install, uninstall, install.
- Everything else unchanged from R11-12-4.

## R11.12.4 — 2026-11-12  (`mscc-net9-R11-12-4-install.exe`, title bar 11.11.4)

### Changed
- Black Pill app flasher (`Black Pill Firmware\stm32-app-flash.exe`): refuses to run while the MSCC servers are running ("close them"), like Keyer Firmware Update. Its file box lists only `BlackPill-25MHz-<version>-app.bin`; the bootloader files (`-boot-app.bin`, `bootload-PA8.bin`, ST-Link only) are refused.

### Fixed
- Keyer Firmware Update: the running-servers check missed `mscc-recv.exe` and `Mscc-trans.exe` (it only caught `ms-sdr-MKII.exe`).
- Client, servers and all firmware unchanged from R11-12-3.

## R11.12.3 — 2026-11-12  (`mscc-net9-R11-12-3-install.exe`, title bar 11.11.4)

### Added
- PSoC radio firmware with the keyer update over USB (same as Black Pill 3.16), for the radios with the daughter board: Proficio MKII PTT 3.244, Proficio MKII ATU 4.245, Geminus MKII 2.154, Ultimus MKII PTT 8.244, Ultimus MKII ATU 7.245. **Not tested on a radio yet** (Stew is testing). Nothing else changed in them.
- Keyer Firmware Update: its message for older radio firmware now lists these versions.
- Client, servers, Black Pill and the other PSoC firmware unchanged from R11-12-2.

## R11.12.2 — 2026-11-12  (`mscc-net9-R11-12-2-install.exe`, title bar 11.11.4)

### Fixed
- Keyer Firmware Update (`keyer-flash-gui.exe`): no more blank command windows flashing up when it starts and at each button (the check for running servers now runs hidden).
- Everything else unchanged from R11-12-1.

## R11.12.1 — 2026-11-12  (`mscc-net9-R11-12-1-install.exe`, title bar 11.11.4)

### Added
- Keyer firmware update over USB, no PICkit: `C:\mscc-net9\Keyer Firmware\` holds `keyer-flash-gui.exe` (Start menu **Keyer Firmware Update**), `keyer-flash.exe` (command line) and the keyer files `Keyer-MCU-app-20261112.hex` (for the update tool) and `Keyer-MCU-full-20261112.hex` (PICkit only: bootloader + app). Close the servers first; the tool refuses while they run. Keyer settings and CQ memories are kept. The keyer needs the new bootloader put on once with the PICkit (the full file).

### Changed
- Black Pill firmware 3.16 (`BlackPill-25MHz-3.16-app.bin` / `-boot-app.bin`): passes the keyer update through to the keyer chip (USB opcode 0x9F). Nothing else changed.
- Client, servers and PSoC firmware unchanged from R11-11-5.

## R11.11.5 — 2026-11-11  (`mscc-net9-R11-11-5-install.exe`, title bar 11.11.4)

### Changed
- Black Pill firmware files now carry their version, like the PSoC files: `BlackPill-25MHz-3.15-app.bin` and `BlackPill-25MHz-3.15-boot-app.bin` (were `app-firmware-async.bin` / `boot-app-firmware-async.bin`). Same firmware (3.15). `bootload-PA8.bin` is unchanged. The ST-Link script's `-Image combined` picks the newest versioned file.
- Manuals: a "Firmware update required" note: upgrade the radio firmware for your transceiver (the calibration is now stored in the radio).
- Client and servers unchanged from R11-11-4.

## R11.11.4 — 2026-11-11  (`mscc-net9-R11-11-4-install.exe`, title bar 11.11.4)

### Added
- S/W window: new SPECTRUM SIZE slider (20–80 %) under Climbing. It sets how much of the display height the spectrum uses; the waterfall gets the rest. Default 40 % (was fixed at 38 %). One setting for all bands, saved.

## R11.11.2 — 2026-11-11  (`mscc-net9-R11-11-2-install.exe`, title bar 11.11.2)

### Changed
- Power meter: the dial is now labelled in watts and picks a full scale of 10, 20, 50, 100, 200, 500 or 1000 W (was ×1 / ×10 / ×100). About 110 W now reads on the 200 W scale, just past the middle, instead of near the bottom of the 1000 W scale.
- RX IQ START: the client now says "receive" before it sends the band. After a TX I/Q calibration, RX IQ START could retune to the TX calibration frequency and put the transmit server in TUNE.
- ms-sdr 3.208: WSJT-X right-click Tune (CAT `AC111;`) now gives a 10-11 s tune carrier, the same as the client's TUN button (SWR meter tune flag first, then RF; back to the old mode after). The client shows "Server owns TX" while it runs.

## R10.13.2 — 2026-10-13  (`mscc-net9-R10-13-2-install.exe`, title bar 10.13.2)

### Changed
- RX IQ tab: RESET ALL is now labelled APPLY ALL (it copies the current value to all bands). START now reads ACTIVE while a session runs. Cancelling APPLY now says the value was not saved.

## R10.13.1 — 2026-10-13  (`mscc-net9-R10-13-1-install.exe`, title bar 10.13.1)

### Changed
- S/W window: REFRESH is now SMOOTHING. It sets the host's spectrum smoothing (0 = light, higher = calmer; default 3) and the spectrum and waterfall always run at full speed (no more dropped frames). The waterfall therefore scrolls faster than with the old REFRESH 3-4.
- Waterfall: new lines now appear at the top and move down (Falling) by default. Tick "Climbing" for the old direction. Existing settings are moved to Falling once.
- S/W window: BASELINE and the waterfall HIGH / LOW / GAIN / ZERO are remembered per band (bands with different noise keep their own settings). A band you have not adjusted keeps the current values.

## R10.13.0 — 2026-10-13  (`mscc-net9-R10-13-0-install.exe`, title bar 10.13.0)

### Changed
- TX ALC is always on. The ALC button is gone from the TX tab; the transmit server ignores an "ALC off" from older clients.
- Volume and mic gain (phones and digital): the slider settings are now saved on the host a few seconds after you stop moving them, and come back after a restart.
- Transmit server 3.147, ms-sdr 3.183 (Windows).

## R10.11.3 — 2026-10-11  (`mscc-net9-R10-11-3-install.exe`, title bar 10.11.3)

### Changed
- S-meter: the needle now moves smoothly in fractions of an S unit (6 dB per unit up to S9, 10 dB per unit above) instead of jumping a whole S unit. The digital readout still shows whole units (S9, S9+10) or dBm.
- S-meter: the receive server measures average power instead of the block peak, smoothed (fast rise, 0.3 s fall) and rounded to the nearest dB. Noise reads steadier and a little lower; a steady carrier reads the same.
- Receive server 3.147 (Windows).

## R10.11.2 — 2026-10-11  (`mscc-net9-R10-11-2-install.exe`, title bar 10.11.2)

### Fixed
- Spectrum: no more dark hole (or spike) in the middle of the spectrum and down the waterfall at VFO -12 kHz. The noise there is now levelled to match its surroundings.
- Spectrum: after a transmission the middle of the spectrum no longer shows a dip that takes many seconds to fade.

### Changed
- Spectrum smoothing (PANADAPTER_AVERAGE in user_controls.ini): 0 looks as before; 1 to 100 give a calmer trace at full frame rate (time constant = value x 0.025 s, e.g. 9 = 0.225 s). Signal levels are unchanged. The waterfall is smoothed the same way.
- Receive server 3.146 (Windows). Client unchanged apart from the version number.

## R10.11.1 — 2026-10-11  (`mscc-net9-R10-11-1-install.exe`, title bar 10.11.1)

### Added
- S-meter: click the digital readout to switch between S units (S9+10) and dBm (-63 dBm). The choice is remembered.

### Fixed
- Spectrum and waterfall: a steady signal no longer dips by 10-15 dB (and its waterfall line no longer breaks up) as you tune, at any zoom. Each screen pixel now shows the strongest point it covers instead of a single sample.
- Spectrum dB scale now matches real dB: a 20 dB change in signal moves the trace 20 dB (it moved only about 10 to 15 dB before), so one dB CAL holds at every level. The receive server's spectrum averaging no longer adds gain.

### Changed
- SPECTRUM RESOLUTION is fixed at Max (3200) and the selector is gone from the S/W controls. A saved Normal/High setting is ignored. Use the spectrum zoom to see more detail.
- At 1x zoom the noise floor on the spectrum looks slightly higher and smoother than before (same signal levels).
- On first start, dB CAL, the spectrum GRID MIN and the waterfall LOW/HIGH are reset once to new defaults (centre −83.6, GRID MIN −155, waterfall −150…−40), because the old values were set for the old scale. Signals now stand about twice as far above the noise floor, and the floor reads lower (about −140). Set dB CAL once with a known signal if you need exact levels.
- Receive server 3.145 (Windows). Install the client and the servers together (this installer does both).
- S-meter S units now round to the nearest unit (S9 is -76 to -73 dBm; it used to show S9 down to -78).
- Spectrum dB CAL centre set from a signal-generator step test (-70 dBm reads -70 with the trim at 0).

## R10.8.1 — 2026-10-08  (`mscc-net9-R10-8-1-install.exe`, title bar 10.8.1)

### Fixed
- MSCC no longer stops with "Server Not Responding" (keep-alive) or "SDRcore-trans initialization FAILED" when an audio device is missing or wrong. The transmit and receive servers check the saved device before opening it.
- RX IQ tab now works on 2200 m and 630 m (Geminus); it used to say "INVALID BAND (GENERAL)".

### Changed
- The radio's own **Multus IQ Sound** device is no longer offered in any audio list (it must never be used as a speaker or mic).
- Only **Operator Out** (speaker) is required to Start. Operator Mic, Digital Out and Digital Mic have a **(none)** choice, and the COM port is optional (blank = CAT off, no pop-up). Anything missing shows as a short orange setup note under Start.
- With no mic set, PTT in a voice mode shows "Set up audio (Mic) in the Settings tab to transmit voice." and does not key; DIG-U with no Digital Mic shows a similar message. TUNE and CW still key, and Remote audio is not affected.
- Note: if an older install saved a shortened mic name (for example "Line "), pick the mic again in SETTINGS.
## R10.4.0 — 2026-10-04  (`mscc-net9-R10-4-0-install.exe`, title bar 10.4.0)

### Fixed
- Saving calibration from a remote client now saves correctly on the radio host.

### Changed
- Spectrum: the receiver now removes the DC offset from the raw I/Q (DC blocker), which removes the spur that used to appear about 12 kHz below the VFO at the source. The old "notch" that blanked that spot on the display is gone.
- Spectrum: the FFT now uses the full sample block, so strong signals look narrower with less wide "skirt". Expect signal and noise levels on the spectrum to read slightly higher than before.

## R10.2.0 — 2026-10-02  (`mscc-net9-R10-2-0-install.exe`)

### Added
- **Save settings** now saves the calibration (TX IQ, QRP power and amplifier power) on the computer that runs the radio servers, filed under the radio line in use. This works for a local radio and for a client connected to a remote host.

## R10.1.2 — 2026-10-01  (`mscc-net9-R10-1-2-install.exe`)

### Added
- **Save settings** button: copies the live TX IQ, QRP and amplifier calibration for the connected radio into a per-radio store. Changing to a different radio puts the old radio's calibration away and loads the saved (or factory) calibration for the new one; starting again on the same radio keeps the live calibration.
- QRP CAL, AMP CAL and TX IQ tabs show "When done, press Save settings."

### Changed
- The **Save settings** button now sits at the bottom of the right panel, directly under LOG.
- QRP and QRO (amplifier) power calibration is now written by the transmit server once the slider has settled; a missing QRP table is no longer filled with a generic default.
- Shorter tooltips on Save settings and the calibration tabs.

## R9.30.4 — 2026-09-30  (superseded, no longer in this folder)

### Changed
- **PAN RESOLUTION** renamed **SPECTRUM RESOLUTION** (800 / 1600 / 3200). Label and tooltip only; your saved setting is kept.

## R9.30.1 – R9.30.3 — 2026-09-30  (superseded, no longer in this folder)

### Changed
- CW tab: unused **PHONES** checkbox removed. POTENTIA / QSK stays.
- POTENTIA / QSK tooltip now reads "Amplifier PIN diode T/R switching".
- Spectrum spur notch sized to the spectrum resolution (later replaced by the DC blocker in R10.4.0).

### Fixed
- FREQ CAL: pressing STOP a second time while a stopped run is still finishing no longer ends the clean-up early.

## Not yet in an installer / upcoming
- Spectrum: each display point showing the strongest FFT bin it covers (done on the Raspberry Pi servers; not yet ported to the Windows servers, and the client still draws one data point per pixel).

Earlier changes: see git history.
