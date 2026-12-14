# MSCC-AV for macOS — README First

MSCC-AV 1.8.0 (kit R12-13-0), the Multus SDR station control client, for macOS 12 or later on
Apple Silicon. The app is signed with a Developer ID and notarized by Apple, so it opens without
a Gatekeeper warning.

## 1. Install the app from the disk image

1. Double-click **MSCC-AV-1.8.0-R12-13-0-macos-arm64.dmg**. A window opens showing **MSCC-AV**
   and a shortcut to **Applications**.
2. Drag **MSCC-AV** onto the **Applications** shortcut. Finder copies the app into your
   Applications folder.
3. Eject the disk image: click the eject button next to **MSCC-AV 1.8.0** in the Finder sidebar,
   or drag it to the Trash.
4. Start **MSCC-AV** from Applications, Launchpad or Spotlight (Command-Space, type MSCC).
5. The first time the app or the servers use audio input, macOS asks for microphone access.
   Click **Allow**. Without it, transmit audio and radio I/Q capture are silent. You can change
   it later in System Settings → Privacy & Security → Microphone.

To update, drag the new MSCC-AV onto Applications again and choose **Replace**. Your settings
are kept in `~/.config/MSCC-AV`.

## 2. The radio servers

The disk image holds the MSCC-AV client only. The servers (`ms-sdr`, `sdrcore-recv`,
`sdrcore-trans`, `mscc-init`) are built once from the source and live in `~/mscc`:

```bash
brew install libusb portaudio pkg-config
cd ~/src/multus-mscc
make -C source/servers-macos install
```

For WSJT-X or fldigi audio, install BlackHole: `brew install blackhole-2ch`.

## 3. First run

1. In MSCC-AV click **Init MSCC** in the title bar (or choose **MSCC-AV → Init MSCC…** in the menu
   bar), pick your settings and click **Save**.
2. Set Host to `127.0.0.1`, tick **Launch**, and connect. MSCC-AV starts the servers with
   `~/mscc/mscc.sh`.
3. Click **Status & Log** in the title bar (or **MSCC-AV → Server Status and Log…**) to check
   that PortAudio loaded from the app and that all three servers are running.

## 4. The title bar buttons and the MSCC-AV menu

On macOS, MSCC-AV's title bar has three buttons on the right: **Init MSCC**, **Status & Log** and
**Config Folder**. The same commands, plus two more, are in the **MSCC-AV** menu, the bold menu next
to the Apple menu: Init MSCC…, Server Status and Log…, Open Config Folder, Open Server Logs Folder and
Show Debug Log. Both are macOS only; the Windows and Linux layouts are unchanged.

### Init MSCC…

`mscc-init` as a window. It writes the same files in `~/.local/mscc`:

- **Radio USB serial:** **Find radio** reads it straight from USB.
- **Proficio MKII and keyer:** two checkboxes.
- **Kenwood CAT port:** `PTY` (WSJT-X then uses `~/ms-sdr-cat`) or any `/dev/cu.*` port, plus the
  PTT pin. `mscc-init` couldn't see the Mac's `/dev/cu.*` ports.
- **Phones speaker and mic:** chosen from your Mac's audio devices. The radio's own audio device
  is marked "radio I/Q (not phones)".
- **Digital out and in:** default to BlackHole, where `mscc-init` always wrote the Linux-only names.
- **CW settings:** the only CW value it changes is "keyer installed", where `mscc-init` resets
  them all.
- **After Save:** the settings card in the app updates. If the servers are running, it tells you
  to restart them.

### Server Status and Log…

Refreshes every 2 seconds and shows:

- The PortAudio library MSCC-AV loaded, marked "bundled in MSCC-AV.app" when it's the one inside
  the app.
- Whether `ms-sdr`, `sdrcore-recv` and `sdrcore-trans` are running, with process ID and start time.
- The time of the last check.
- The PortAudio, Launch and Init MSCC log lines with dates. These are kept separately, so they
  don't scroll away with the 800-line debug log.

### Config Folder, Open Server Logs Folder, Show Debug Log

**Config Folder** (title bar) or **Open Config Folder** (menu) opens `~/.local/mscc`, the folder `mscc.sh status` shows.
**Open Server Logs Folder** opens `~/mscc/logs`, and **Show Debug Log** opens the existing log
window.

## 5. WSJT-X

- Radio: **Kenwood TS-2000**, serial port **`~/ms-sdr-cat`** (with CAT set to PTY in Init MSCC).
- Audio input and output: **BlackHole 2ch**, matching Digital in / out in Init MSCC.

## 6. If something does not work

- `~/mscc/mscc.sh status` lists the servers, the config folder and the radio on USB.
- Server logs: `~/ms-sdr.log`, `~/sdrcore-recv.log`, `~/sdrcore-trans.log` and `~/mscc/logs/`.
- If `~/ms-sdr.log` shows a USB claim error, macOS's own driver has the radio. Note the message
  and report it.

## License

MSCC is licensed under the Apache License 2.0; see `LICENSE` and `NOTICE` in the source tree.
