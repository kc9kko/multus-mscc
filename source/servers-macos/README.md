# MSCC servers on macOS

This folder holds no server source. `Makefile` builds `ms-sdr`, `sdrcore-recv`,
`sdrcore-trans` and `mscc-init` from `../servers-linux`, with clang and Homebrew
`libusb` and `portaudio`. Objects go to `build/` here (git-ignored). Binaries go
to `~/mscc`, the same place MSCC-AV's Launch checkbox looks on Linux.

## One-time setup

```bash
xcode-select --install            # clang, make
brew install libusb portaudio pkg-config
```

## Build and install

```bash
make -C source/servers-macos install
```

`install` also puts `helpers/mscc-macos.sh` at `~/mscc/mscc.sh`, copies
`factory/` to `~/mscc/factory`, and copies any missing `init-files/*.ini` into
`~/.local/mscc`. Existing ini files are never overwritten. Run `~/mscc/mscc-init`
once to choose the radio's serial port and audio devices.

Intel Mac: same command. Universal binary: `make ARCHFLAGS="-arch arm64 -arch x86_64"`
needs universal Homebrew libraries, which Homebrew does not ship, so build on each kind.

## Set up from MSCC-AV (macOS)

MSCC-AV has an **MSCC** menu in the Mac menu bar:

- **Init MSCC…** does what `~/mscc/mscc-init` does, in a window: radio USB serial (Find radio),
  Proficio MKII and keyer, Kenwood CAT port (`PTY` or `/dev/cu.*`) and PTT pin, phones speaker and
  mic, and Digital out / in (BlackHole 2ch by default). It writes the same `~/.local/mscc/*.ini` files.
  Unlike mscc-init it keeps your other CW settings in `cw.ini`.
- **Server Status and Log…** shows the PortAudio library MSCC-AV loaded, whether ms-sdr,
  sdrcore-recv and sdrcore-trans are running (pid, start time; refreshed every 2 s) and the
  PortAudio / Launch / Init MSCC log lines with dates.
- **Open Config Folder** opens `~/.local/mscc`; **Open Server Logs Folder** opens `~/mscc/logs`.

## Run

```bash
~/mscc/mscc.sh start | stop | status | restart
```

Or tick **Launch** in MSCC-AV with Host `127.0.0.1`.

## macOS notes

- **CAT for WSJT-X / fldigi.** There is no `tty0tty` kernel module on macOS. Set the
  CAT port in `~/.local/mscc/comm-port.ini` to `PTY`. ms-sdr then makes a pseudo-terminal
  and links it at `~/ms-sdr-cat`. Point the digital app at that path. MSCC-AV's
  Kenwood CAT port already looks there.
- **Virtual audio.** Linux uses PulseAudio null sinks (`VirtualA` / `VirtualB`). On macOS
  install BlackHole 2ch (`brew install blackhole-2ch`) and put its exact Core Audio
  name in `digital-speaker.ini` and `digital-microphone.ini`.
- **Microphone permission.** sdrcore-trans and sdrcore-recv capture from the radio's USB
  audio device. macOS asks once for microphone access for the app that started them:
  MSCC-AV when you use Launch, or Terminal when you run `mscc.sh` by hand.
- **USB.** ms-sdr talks to the radio through libusb. If macOS has claimed the device with
  its own driver, ms-sdr logs a claim error in `~/ms-sdr.log`; report it with the log.
- **No I2C, LCD or GPIO.** Those Pi-only files are not in the Linux Makefile and are not
  built here either.

## Source changes this needed in `servers-linux`

All are `#if defined(__APPLE__)` guards. Linux builds the same code as before.

| File | Change |
|---|---|
| `ms-sdr/source/platform_linux.c` | `<util.h>` for `openpty()`; one-argument `pthread_setname_np` |
| `ms-sdr/source/factory_seed.c` | `_NSGetExecutablePath` in place of `/proc/self/exe` |
| `ms-sdr/source/extern.h`, `mscc-init/sources/extern.h` | `<stdlib.h>` in place of `<malloc.h>` |
