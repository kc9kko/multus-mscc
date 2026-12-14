# Ubuntu servers (x86_64)

This folder is the Ubuntu Desktop source. It is separate from the Pi source in `source/servers-rpi/`. Do not mix the two.

Shack does not build debs. Build on an Ubuntu machine.

Ubuntu ms-sdr is 3.217. Pi ms-sdr is 3.227. Bringing those two numbers together is later work.

## What lives here

| Path | Role |
|------|------|
| `ms-sdr/`, `recv/`, `trans/`, `mscc-init/` | Server programs (short names) |
| `helpers/` | `mscc.sh`, status report, virtual audio, desktop helper |
| `init-files/` | Config seed for `~/.local/mscc` |
| `tty0tty/` | CAT null-modem |
| `udev/` | Proficio USB rules |
| `portaudio/` | PortAudio source for the amd64 package |
| `packaging/mscc/` | Owned Ubuntu packager (not the Pi packager) |
| `packaging/portaudio/` | PortAudio package files |
| `packaging/firmware/` | Firmware-only package files |
| `build/` | Scripts below |

The PSoC flasher source is `source/firmware/programmers/debian/psoc-usb-bootload`.

## Which script builds which package

From the repo root. Do not run these on Shack.

| Script | Package | Output |
|--------|---------|--------|
| `build/install-local.sh` | Compiles into `$HOME/mscc` and installs the user menu | This machine only |
| `build/build-servers-deb.sh` | `mscc_*_amd64.deb` (servers, PortAudio, firmware, flash tools, Init, Volume) | `testing/amd64/` |
| `build/build-portaudio-deb.sh` | `mscc-portaudio_*_amd64.deb` | `testing/amd64/` |
| `build/build-firmware-deb.sh` | `mscc-firmware_*_all.deb` | `testing/amd64/` |

The servers package version comes from `packaging/mscc/packaging/DEBIAN/control`. Do not bump it for a layout change.

Test kits stay in `testing/amd64/`. Copy a kit to `releases/ubuntu-amd64/` only when it is stable. The kit in that folder today is `mscc_1.0.118_amd64.deb` and `mscc-av_1.8.0-5_amd64.deb`.
