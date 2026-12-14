# Status — ubuntu-stew

| | |
|--|--|
| **Host** | stew-HP-Notebook |
| **Checkout** | `/home/stew/Documents/GitHub/mscc-station` |
| **Build** | cmd-112 |
| **Last command id** | cmd-112 |
| **State** | done |
| **Updated** | 2026-11-28 |

## ACK log

| command id | state | note |
|------------|-------|------|
| cmd-112 | done | SETTINGS skin row is Create Skin, Export, Import, Delete, and Restore defaults. The five buttons sit on one row at 1024x600. The right rail is fully visible. No horizontal scroll. Delete is enabled for a custom skin and greyed for Steel. Export writes the selected skin as a .skin file. Import asks Overwrite, Keep both, or Cancel when the name already exists. Cancel writes nothing. A new import is selected and applied. Built-in Steel, Classic, Dark, and Olive colors were not changed. Commit 9287507f. Version stays 1.7.08. No push, no installer. Shots taken disconnected, main window 1024x600. Did not connect. Did not open FREQ CAL, QRP CAL, or AMP CAL. Servers left running. Settings restored (14.074 DIG-U, VFO B 7.074 DIG-U, step index 2, backlight 65, skin Custom 3, window 1024x600). Stew should press Connect. Radio behavior checklist not run. |
| cmd-111 | done | Create Skin editor is 900 by 540, minimum 820 by 480. Hue, saturation, and brightness pickers for Skin, Text, and Buttons. The sample panel follows the draft. Save As wrote Custom 1.skin and showed Custom 1 under the four built-ins, selected, tag Low CPU. Create Skin is enabled. Built-in Steel, Classic, Dark, and Olive colors were not changed. Editor open and idle was about 1.2 percent of one core over 6 seconds. The main window alone was about 1.5 percent. The first seconds after startup were warmup. Commit 7c265a65. Version stays 1.7.08. No push, no installer. Shots taken disconnected, main window 1024x600. Did not connect. Did not open FREQ CAL, QRP CAL, or AMP CAL. Servers left running. Settings restored (14.074 CW, VFO B 7.074 DIG-U, step index 2, backlight 65, skin Dark, window 1024x600). Stew should press Connect. Radio behavior checklist not run. |
| cmd-110 | done | Wheel over the spectrum and the waterfall tunes the active VFO by the current Step, and the digits below that Step go to 0. Wheel up goes higher. Checked at 100 Hz and at 10 kHz, starting from 14.061050. At 100 Hz both the spectrum and the waterfall went to 14.061100 up and 14.061000 down. At 10 kHz they went to 14.070000 up and 14.060000 down. A wheel event that was already handled did not move the frequency. Click-to-tune still set 14.061050. The VFO A face wheel still does not quantize: from 14.061050 it went to 14.061150 at 100 Hz and 14.071050 at 10 kHz. VFO B stayed 7.074. The on-screen injected wheel did not reach the window, so that part was checked by sending the wheel to the spectrum control. Commit db8276a0. Version stays 1.7.08. No push, no installer. Did not connect. Did not open FREQ CAL, QRP CAL, or AMP CAL. Servers were not running. Settings restored (14.061 CW, step 100 Hz, backlight 65, skin Dark). Stew should press Connect. Radio behavior checklist not run. |
| cmd-109 | done | Four skins on the Avalonia faceplate. Steel, Classic, Dark, and Olive are all enabled. The selected one lights blue and the window changes right away. One text color. Headings are that color and bold. Green text is gone except the meter readouts and the VFO ink. Checks are a darker green with a white mark, the same in every skin. Create Skin stays disabled. Backlight was left at 65. At 1024 nothing moved. Settled idle is about 5 to 7 percent of one core on Steel, Dark, and Olive. A switch paints once and the CPU falls back. Classic and Dark are not heavier than Steel. Commit 4192c0ad. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press HOLD, Peak, or the S-meter. Did not open FREQ CAL, QRP CAL, or AMP CAL. Servers were not running. Settings restored (14.061 CW, backlight 65). Stew should press Connect. Radio behavior checklist not run. |
| cmd-108 | done | BACKLIGHT sits under the skin buttons. The slider runs 20 to 100 in steps of 5, with a boxed percent. At 100 the faces match today. At 20 the cream is dimmer and the VFO digits stay the same dark color. Bezel, faceplate, and spectrum did not change. The settings row is 600 px in a 683 px view. No horizontal scroll. A restart kept 20. Stepping the slider for 2.6 seconds used about 0.8 percent of one core. Sitting still was about 0. Commit 6399a2ce. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press HOLD, Peak, or the S-meter. Did not change skins. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. |
| cmd-107b | done | Option A. The tab strip is inset 4 px so its left edge lines up with the working area. The strip draws the top rail. The selected tab has no bottom line and opens into the area. Unselected tabs and the gaps sit on one 1 px etch line out to the right edge. AMP CAL stays disabled, with a full-strength outline and dimmed text. Padding is 9,4 so all ten headers fit on one row. At 1024 the tabs are 668 px in a 685 px strip, 17 px spare. At 1280 the strip is 941 px. The 1280 window clamped to 1280x699. MAIN, CW, and SETTINGS were checked. Commit d8cad1c5. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press HOLD, Peak, or the S-meter. Did not open FREQ CAL, QRP CAL, or AMP CAL. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. |
| cmd-107 | done | Every main tab header has a 1 px etched outline. No selected pipe. The selected tab is top, left, and right only, with a clear fill, and it overlaps the well line by 1 px. Unselected tabs sit on that line. MAIN is not a well. A 1 px hairline at the top of MAIN content joins the selected MAIN tab. AMP CAL stays disabled and keeps a dim outline. All ten headers are on one row. At 1024 the row is 688 px in a 693 px strip, 5 px spare, inside the 690 px budget. Padding stayed 10,4. No trim. At 1280 the same row is 688 px in a 949 px strip. The 1280 window clamped to 1280x699. S-meter and ALC faces use the VFO LCD and the top shade. The dark oval fill is gone. Scale, S-METER, ALC, HOLD, and Peak use dark VFO ink. Needles, arcs, bezel, and the green boxed reading are unchanged. FWD and SWR were not shown. Commit e881e9c5. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press HOLD, Peak, or the S-meter reading. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. |
| cmd-106 | done | S/W and LOG use the steel faceplate (base, sheen, vignette, no texture). RST, the time-marker button, and Close are light-bar. Close closes the S/W window. The listed sliders are the physical style with boxed values. CUSTOM RGB stays the short Fluent sliders. Color lists stay on the dark cards. The 700-tall window opened at 500x699. S/W content is 701 px tall in a 636 px view, about 65 px of vertical scroll. No horizontal scroll. At 460x420 the same content is 701 px in a 357 px view. Vertical scroll is there. No horizontal scroll. LOG RESET LOGS and CLOSE are light-bar. CLOSE closes the log window. The log list stays a dark monospace terminal. No horizontal scroll at 720x420 or 400x240. Commit 62d5d29b. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. No CPU sample with the spectrum running. |
| cmd-105 | done | Settings skins are four light-bar buttons. Steel is on, with Low CPU under it. Classic, Dark, and Olive are disabled. Create Skin is disabled. Restore defaults selects Steel and calls the existing chrome reset. The color pickers are off the tab. The chrome keys stay in the settings file. Radio host is a 3-column table. Audio app end is a dash. SWR sits on the faceplate. Apply listen is a light-bar button. Temps and Connection are unchanged. At 1024 the content is 620 px, the scroll extent is 652 px, and the well is 685 px. No horizontal scroll. Vertical scroll is there (content about 1100 px in a 394 px view). At 1280 the client clamped to 1280x699. Same width, no horizontal scroll. Commit 0d786fe2. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not click Restore defaults, Refresh, or Apply listen. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. |
| cmd-104 | done | RX IQ heading is on its own line. The control row is 621 px in a 659 px strip, 38 px spare, so RESET ALL is fully on screen at 1024. Buttons are light-bar. The two sliders are the physical style, width 220, with boxed values. The wheel handler is off those two sliders only. RESET FREQ has the clear-and-retune tooltip. Spectrum is 661 by 238 at 1024 and 917 by 337 at 1280. No scroll bar. Resize 1024 to 1280 and back did not crash. The 1280 window clamped to 1280x699. Commit 02d5cfa0. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press START. Servers left running. Settings restored. Stew should press Connect. Radio behavior checklist not run. No CPU sample (radio not connected). |
| cmd-103 | done | Favorites, QRP CAL, AMP CAL, TX IQ, and FREQ CAL buttons are light-bar. QRP, AMP, and TX IQ sliders are the physical style. The wheel on those sliders is one step per notch, including TX IQ OFFSET and PHASE. Value boxes use the accent outline. FREQ CAL LOOSE lights blue while loose is on. At 1024 none of the five tabs shows a scroll bar. QRP content is 323 px in a 374 px view, 51 px spare. AMP is 299 in 374, 75 spare. TX IQ is 280 in 374, 94 spare. The Favorites list fits. FREQ CAL has no tab scroller. At 1280 the window clamped to 1280x699. Same five tabs, no scroll bar. QRP spare 150 px, AMP 174, TX IQ 193. Commit 06e9fbeb. Version stays 1.7.08. No push, no installer. Shots taken disconnected. Did not connect or press cal or Tune. AMP was turned on only inside the disconnected AMP CAL shot so that tab could be shown, then settings were restored. Servers left running. Stew should press Connect. Radio behavior checklist not run. |
| cmd-102 | done | RX/TX tab uses the CW compact lists. Six lists show every item and do not scroll. AGC list is SLOW, MED, FAST bound to AgcLevel. Five power sliders are the physical style with a boxed percent. Buttons are QRP, AMP, Tune, 2 TONE. Help lines are gone. At 1024 the left column is 309 px in a 378 px view, 69 px spare, no scroll bar. At 1280 the view is 498 px tall and the picture clamped to 1280x699. CW lists look the same. Commit f1479112. Version stays 1.7.08. No push, no installer. Did not connect or press Tune. Servers left running. Settings restored. Stew should press Connect. |
| cmd-101c | done | CQ slot font is 18. Wslot is 551 px at 1024. T12 is 346.78 px. MinWidth 535, MaxWidth 560. Slot height stayed 32. Padding stayed 4,3. At 1024 the 48 W string is about 520 px in a 541 px text area, about 21 px spare on the right. Counter 48/48, no horizontal scroll, R and P beside the field. At 1280 the field is 560 px with the same counters. The picture clamped to 1280x699. Commit 7587b919. Version stays 1.7.08. No push, no installer. Did not connect or press R or P. Servers left running. Settings restored. Stew should press Connect. |
| cmd-101b | done | CQ slots use DejaVu Sans Mono. 48 W measures 346.78 px. MinWidth 361, MaxWidth 560. At 1024 the field is 551 px with R and P beside it. At 1280 the row stops at 672 and the field is 560. All four test strings show 48 characters, counter 48/48, no horizontal scroll. Left heading margin 0,8,0,1. Left content 575 px in a 584 px view, 9 px spare, no scroll bar when the pointer is over the panel. Commit 1c8b2bdb. Version stays 1.7.08. No push, no installer. Did not connect or press R or P. Servers left running. Settings restored. Stew should press Connect. |
| cmd-101 | done | Avalonia etched tab wells on every tab except MAIN. CW tab matches the WPF compact layout. Commit 4b5added. Version stays 1.7.08. No push, no installer. BoxShadows resource parsed. Minus and plus stayed height 22 (the light bar sits under the glyph). Keyer block on screen 583 by 113 px. CQ row 472 px wide and the 48-character slot fits in the 360 box. CW content fits with no tab scroll bar at 1024 or 1280. RX/TX at 1024 grew a new vertical scroll bar (content about 44 px past the well). At 1280 that tab fits with no scroll bar. SETTINGS scroll bar was already there. 1280 client clamped to 1280x699. Resizing RX/TX or QRP from 1024 to 1280 aborted in Avalonia Grid.ArrangeOverride. Opening at 1280 did not. Shots taken disconnected. Did not transmit. Servers left running. Settings restored (14.074 DIG-U, remote off). Stew should press Connect. Radio behavior checklist not run. |
| cmd-100 | done | Avalonia steel faceplate. Commit 3f84285c. Version stays 1.7.08. No push, no installer. Brushed texture file kept, painting layer left out (CPU 52.83 percent before, 72.70 with the layer, 54.43 without). Left rail spare about 12 px. 1280 client clamped to 1280x699. Screenshots taken connected. Did not transmit. Servers left running. Settings restored. Stew should press Connect. |
| cmd-099b | done | Avalonia split off before cal/IQ and on lost link; S-METER legend on the face; meter frames match the VFO. Commit c7be7233. Version stays 1.7.08. No push, no installer. Top panel 142 px before, 126 px after. S-meter and ALC tops both at y=7. 1280 client clamped to 1280x699. Did not connect, transmit, or click. Servers left running. Settings restored. |
| cmd-099 | done | Avalonia VFO polish and the A>B, B>A, A<>B, SPLIT, STEP row. Commit 6789baeb. Version stays 1.7.08. No push, no installer. Top panel height matches cmd-098. At 1024 the ALC right rim is inside the panel. 1280 client clamped to 1280x699. Clicks do not reach the app, so the new buttons, split, and the wheel were not exercised. Servers left running. Settings restored. |
| cmd-098 | done | Avalonia recessed LCD VFO faces and PowerSDR band strip. Commit 9ecffa23. Version stays 1.7.08. No push, no installer. On screen: VFO B 14.074 shows 20M FT8 DIGU; VFO A at 0.000 shows a blank strip. Clicks do not reach the app, so tuning, wheel, and hover were not checked. At 1024 the ALC meter's right rim is cut at the center panel edge. Servers left running. |
| cmd-097b | done | Avalonia light-bar buttons lit from above; 13 equal band columns. Commit 140e2f82. Version stays 1.7.08. No push, no installer. Visual smoke at 1024×600 and 1280×699 (screen clamped 720). Clicks do not reach the app on this Wayland session, so GEN rotation, band changes, and the pressed edge swap were not checked. Radio left at 14.074 USB. Servers left running. |
| cmd-073 | done | Avalonia 0.6.75 smooth S-meter needle (fractional S units, 6 dB/unit to S9, 10 dB/unit above; readout whole units). recv 3.145 Pi 48a04b6 average-power S-meter (sdrcore.c Pi verbatim, udp_thread.c rounding). mscc 1.0.53 ms-sdr 3.180. Smoke pass with TG and 2.5 dB attenuator steps (Stew 2026-10-11). No rpi. No Solidus. No push. |
| cmd-072 | done | Ubuntu = Windows cmd-068..071. recv 3.144 (Pi panadapter.c verbatim, dsputils.c Pi spectrum hunks, Ubuntu cal/WINDBG kept), Avalonia max-per-pixel, 3200 fixed, true-dB defaults + SPECTRUM_DB_LAW reset, S-meter dBm click. mscc 1.0.52 ui 0.6.74 ms-sdr 3.179. Commit 4d8a583. Smoke 1-5 pass (Stew 2026-10-11); LO-point pumping near centre known (see NOTE-FOR-RON-LO-POINT-LEVELLING-2026-10-11.md). No rpi. No Solidus. No push. |
| cmd-067c | done | DIGITAL opens digital mic when operator mic missing. Revert Avalonia PTT block and comm-port.ini drop. Rebuilt mscc 1.0.51 ui 0.6.73. trans 3.142 recv 3.143 ms-sdr 3.178. Smoke pass (Stew 2026-10-08). No rpi. No Solidus. No pull, no push. |
| cmd-067 | done | Part B Linux plus 067c. trans no-mic start, DIGITAL with no op mic, Avalonia RX IQ 2200/630. PTT block and comm-port.ini drop reverted. mscc 1.0.51 ui 0.6.73 ms-sdr 3.178. Smoke pass (Stew 2026-10-08). No rpi. No Solidus. No pull, no push. |
| cmd-066 | done | mscc-firmware 1.0.1 one dated cyacd+hex per radio. Commit 7dd42fc. Stew: upgrade installed, Load File on the packaged folder. History 1.0.0 kept in linux/mscc-firmware-deb. installers/rpi still 1.0.0. No rpi source. No Solidus. No pull, no push. |
| cmd-065 | done | Ubuntu mscc-ui 0.6.72 dock icon + mscc 1.0.50 (recv 3.143, ms-sdr 3.176). Commit 9814897. Stew: installed, dock icon works. No rpi. No Solidus. No pull, no push. |
| cmd-064 | running | Ubuntu linux/SDRcore-recv-linux spectrum spur fix. Commit ef67816. recv 3.143 in $HOME/mscc. Smoke 1-5 not run (no radio USB). Rides with next kit. No rpi write. No Windows. No pull, no push. |
| cmd-063 | done | Optional mscc-firmware 1.0.0 all. Commit 54054c1. Load File default /usr/share/mscc/firmware. Eight radios installed. Load File opened at share. Remove-package warning not run. Skipped mscc Suggests. No Keil. No Avalonia/WPF/Core. No Solidus. No pull, no push. |
| cmd-061 | done | Linux host park/restore + Avalonia Save settings 0x29. Commit 1327cd0. mscc 1.0.49, ui 0.6.71, ms-sdr 3.173. Smoke 1 Save settings park pass. Smoke 2 live unchanged pass. Smoke 3 detect/swap not run (one radio). Smoke 4 same-line restart keep-live pass. No rpi server source. No WPF. No pull, no push. |
| cmd-060 | done | factory/ in mscc 1.0.48 amd64 and 1.0.51 arm64. Commit 0f92239. Smoke 1-4 pass. Live marker and iq.ini untouched. No postinst seed change. No pull, no push. |
| cmd-058 | running | Avalonia 0.6.70 SPECTRUM RESOLUTION 800/1600/3200. HEAD b6f4505. Leave cmd-053 linux dirty unstaged. No Core. No rpi. No pull, no push. |
| cmd-053 | running | Ubuntu recv panadapter -12 kHz notch width + fill. Copy Pi panadapter.c, VERSION_MINOR 142. No rpi write. No pull, no push. |
| cmd-052 | running | Avalonia 0.6.69 StartRemoteAf stop-before-open. HEAD 825781a. REMOTE smoke. No rpi. No pull, no push. |
| cmd-051 | done | Avalonia 0.6.68 Remote AF stop-before-restart. Commit 0d61d13. Smoke 1 Phones to Digital pass. Smoke 2-5 not run. Deb mscc-ui_0.6.68_amd64.deb. No rpi. No pull, no push. |
| cmd-049 | done | Avalonia 0.6.67 S-meter + ALC HOLD/Peak. Smoke 1-5, 7-9 pass. Smoke 6 ALC needles not run (boxes work). No rpi. No pull, no push. |
| cmd-047a | done | Avalonia 0.6.66 follow-up eb08e5e. Disconnect+MAIN mid-AUTO stays MAIN mode. Smoke 3, 5, and corner re-run pass. tty0tty leftovers unstaged. No rpi. No pull, no push. |
| cmd-047 | done | Avalonia 0.6.63 local smoke pass. Launch uses mscc-desktop-ctl. Drain about 30s. Hi-cut recv High: 1000.000000. DKMS tty0tty/1.4 installed. CAT works. E deferred (local only). tty0tty leftovers unstaged. No rpi. No pull, no push. |
| cmd-043 | done | mscc_1.0.47_amd64.deb; recv/trans 3.141; ms-sdr 3.171. Smoke 1 pass (servers running). 2-8 waiting on Stew. Commit 519c682. No pull, no push. CAT works after 1.0.47 install (see Notes). |
| cmd-042 | folded | Ubuntu part rides in cmd-043 (no 1.0.45 amd64). |
| cmd-040 | done | Avalonia 0.6.60 remote-audio parity |
| cmd-032 | done | mscc_1.0.44_amd64.deb with remote_mic stream reset |

## Notes

### cmd-073

Avalonia 0.6.75 smooth S-meter needle (fractional S units). recv 3.145 Pi average-power S-meter (sdrcore.c verbatim 48a04b6, udp_thread nearest dB). trans 3.142, ms-sdr 3.180. Debs mscc 1.0.53 and mscc-ui 0.6.75 amd64. Smoke 1-11 not run (needs apt). Stop before commit. No rpi. No Solidus.

### cmd-072

Ubuntu catch-up with Windows cmd-068..071. recv 3.144, trans 3.142, ms-sdr 3.179. Debs mscc 1.0.52 and mscc-ui 0.6.74 amd64. Pi panadapter.c verbatim; dsputils.c Pi spectrum hunks with Ubuntu WINDBG/cal kept. Avalonia max-per-pixel, 3200 fixed, true-dB defaults + SPECTRUM_DB_LAW one-time reset, S-meter dBm click. Smoke 1-9 not run (needs apt). Stop before commit. No rpi. No Solidus.

### cmd-067c

Follow-up in the same uncommitted tree. DIGITAL opens the digital mic when the operator mic is missing. Avalonia PTT block and comm-port.ini MissingSetupItems drop reverted. Rebuilt mscc 1.0.51 and mscc-ui 0.6.73 amd64. trans 3.142, recv 3.143, ms-sdr auto-bump 177 to 178. Smoke not run (needs apt install). Stop before commit. No rpi. No Solidus.

### cmd-067

Part B plus 067c, stop before commit. Debs mscc 1.0.51, mscc-ui 0.6.73. trans 3.142, recv 3.143, ms-sdr 3.178. Avalonia RX IQ 2200/630 kept. PTT pop-up and comm-port.ini drop reverted. No rpi. No Solidus.

### cmd-066

Commit **7dd42fc**. Deb: `installers/linux/mscc-firmware_1.0.1_all.deb`. 16 dated files. Payload README `linux/mscc-firmware-deb/README.md`. History 1.0.0 kept in linux/mscc-firmware-deb. installers/rpi still 1.0.0. Stew: installed, Load File on packaged folder.

### cmd-065

Commit **9814897**. Debs: `installers/linux/mscc_1.0.50_amd64.deb`, `installers/linux/mscc-ui_0.6.72_amd64.deb`. recv 3.143, ms-sdr 3.176. Dock StartupWMClass and WmClass mscc-ui. Stew: installed and dock icon works. No rpi. No Solidus.

### cmd-064

Commit **ef67816**. Built locally into $HOME/mscc/sdrcore-recv. VERSION_MINOR 143. panadapter.c copied from Pi (pixel notch gone, TX-monitor blanking kept). dsputils.c DC_BLOCK_A 0.98 + pan_hist[4096]. Rides with next Ubuntu kit. No rpi write. No Windows.
Smoke 1-5 not run: no radio USB (16c0:05dc missing). Level numbers not measured.

### cmd-063

Commit **54054c1**. Debs: `installers/linux/mscc-firmware_1.0.0_all.deb`, `installers/rpi/mscc-firmware_1.0.0_all.deb`. Install path `/usr/share/mscc/firmware/<RadioName>/`. Eight radios, 16 cyacd + 16 hex. Load File patched in `linux/psoc-usb-bootload-linux/bootloader-gui.py`, `linux/helpers/bootloader-gui`, `rpi/psoc-usb-bootload-linux/bootloader-gui.py`. Skipped mscc Suggests so servers 1.0.49 was not rebuilt. Desktop Firmware Upload still uses the 1.0.49 helper until the next mscc kit.
Smoke 1: dpkg mscc-firmware 1.0.0, eight radio dirs. Pass.
Smoke 2: Load File opened at `/usr/share/mscc/firmware`. Pass. Did not Program.
Smoke 3: remove-package warning path not run.

### cmd-061

Commit **1327cd0**. Debs: `installers/linux/mscc_1.0.49_amd64.deb`, `installers/linux/mscc-ui_0.6.71_amd64.deb`. ms-sdr VERSION_MINOR 173. Firmware 3.232 line proficio-mkii.
Park: `~/.local/mscc/cal/proficio-mkii/` iq.ini, power_cal.ini, amplifier_cal.ini. LAST_LINE.txt = proficio-mkii. freq_cal.ini not parked.
Smoke 1: Save settings 0x29 Factory_park files=3. Pass.
Smoke 2: live iq/power/amp/freq bytes unchanged vs pre-start backup. Pass.
Smoke 3: detect/swap not run. Only one radio on USB. First detect did bootstrap live to park for proficio-mkii.
Smoke 4: same-line restart logged cal keep live for all three plus freq; live bytes unchanged. Pass.

### cmd-060

Commit **0f92239**. Debs: `installers/linux/mscc_1.0.48_amd64.deb`, `installers/rpi/mscc_1.0.51_arm64.deb`.
Ships `/usr/share/mscc/factory/{iq,freq,power}/<line>/` for six lines. Files-only. postinst still seeds flat init-files only.
Smoke 1: six iq.ini, six freq_cal.ini, six power_cal.ini installed. Pass.
Smoke 2: live marker OK, iq.ini identical to pre-install backup. Pass.
Smoke 3: /usr/share/mscc/init-files/ still present. Pass.
Smoke 4: Pi deb listing same 18 factory inis. Pass. Not installed on this laptop.
init-files = first-boot seed. factory/ = per-line templates for phase 2+. No reboot needed for this cmd.

### cmd-058

Accepted then running. S/W SPECTRUM RESOLUTION Normal/High/Max, sticky PAN_RESOLUTION, ApplyPanResolution on Connect and S/W change. Bump 0.6.70. Do not edit Core. Leave cmd-053 linux files unstaged.

### cmd-053

Accepted then running. Copy `rpi/SDRcore-recv-linux/sources/panadapter.c` onto `linux/` as-is (b08af65 + ef1d612). Bump recv VERSION_MINOR 141 to 142. make clean && make. No deb.

### cmd-052

Accepted then running. StartRemoteAf Stop before ApplyRemoteAfDevices / StartRx / StartMic. Do not call StopRemoteAf. Leave ApplyRemoteAfDevicesAndRestart alone. Bump 0.6.69.

### cmd-051

Commit **0d61d13**. Deb: `installers/linux/mscc-ui_0.6.68_amd64.deb`. Client **0.6.68**.
Stop RemoteAf (RX+player+mic) before restart on Phones↔Digital. Do not call StopRemoteAf.
Smoke 1: Remote on Phones, switch to Digital, app survived. Pass (Stew: fixed, good job).
Smoke 2: Digital to Phones not run.
Smoke 3: start Digital then flip to Phones not run.
Smoke 4: play/mic device change not run.
Smoke 5: Mic TX drops=0 not run.

### cmd-049

Deb: `installers/linux/mscc-ui_0.6.67_amd64.deb`. Client **0.6.67**.
HOLD default on, Peak default off. Persist SMETER_HOLD / SMETER_PEAK / ALC_HOLD / ALC_PEAK in `~/.config/MSCC/mscc-avalonia.ini`.
Smoke 1: HOLD/Peak clickable, first start HOLD on Peak off. Pass.
Smoke 2: HOLD on slow fall. Pass.
Smoke 3: HOLD off instant, on slow again. Pass.
Smoke 4: Peak orange holds ~2 s then falls. Pass.
Smoke 5: Peak off orange gone. Pass.
Smoke 6: ALC needle tests not run (no TX today). ALC checkboxes work.
Smoke 7: independent mix sticks. Pass.
Smoke 8: restart mix + INI SMETER_HOLD=0 SMETER_PEAK=1 ALC_HOLD=1 ALC_PEAK=0. Pass.
Smoke 9: HOLD on Peak off both meters, INI all HOLD=1 PEAK=0. Pass.
