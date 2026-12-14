# Install MSCC-AV

Build and test kits come from `source/client/build/`. A test `.deb` lands in `testing/arm64/` (Pi) or `testing/amd64/` (Ubuntu). Official kits live in `releases/pi-arm64/` and `releases/ubuntu-amd64/`.

The install prefix `/opt/mscc-av/` is the path on the Linux machine. It is not a folder in this repo. The launcher command is `mscc-av`.

Pi operators: [`releases/pi-arm64/INSTALL.md`](../../releases/pi-arm64/INSTALL.md).
Ubuntu operators: [`releases/ubuntu-amd64/INSTALL.md`](../../releases/ubuntu-amd64/INSTALL.md) and [`INSTALL-UBUNTU.md`](../../INSTALL-UBUNTU.md).

## Build a test package

From the repo root, on a machine that is allowed to build:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\source\client\build\build-mscc-av-deb.ps1
```

The `.deb` is copied to `testing\arm64`. It is not written next to the source. Add `-Arch amd64` to build the Ubuntu package into `testing\amd64`.

When that test kit is the one to keep, copy the file into `releases/pi-arm64/` or `releases/ubuntu-amd64/`. The `.deb` is not committed. Attach it to a GitHub Release on <https://github.com/N8VET/multus-mscc>.

## On the Pi or Ubuntu PC

Put the `.deb` in a folder on that computer and install it:

```bash
sudo apt install -y ./mscc-av_*_arm64.deb
```

Use the `amd64` filename on Ubuntu. An older package may still be named `mscc-ui_*.deb` or `mscc-avalonia_*.deb`. Install the filename you copied. Do not install an arm64 package on Ubuntu, or an amd64 package on a Pi.

Servers are the separate `mscc` package. Install that from the same `releases/` folder before you expect the UI to talk to a local radio.

## Run

1. Start the servers.
2. Start the UI from the menu, or run `mscc-av`.

On the same computer the host default is `127.0.0.1` port `8888`.

## Features

| Feature | Notes |
|---|---|
| Remote audio | Left rail. With Phones, device 2 is the mic from Windows MsccRemotePhones. Disabled on Digital. Notes: `source/servers-windows/mscc-remote-audio/`. |
| External electronic keyer | CW tab. |
| CQ memory | CW tab R/P slots. |

## What gets installed

| Path | Purpose |
|---|---|
| `/opt/mscc-av/` | Self-contained MSCC-AV app |
| `/usr/bin/mscc-av` | Launcher |
| `/usr/share/applications/mscc-av.desktop` | Menu entry |
| `/usr/share/icons/hicolor/*/apps/mscc-av.png` | Icon |

## Settings

These survive a reinstall:

- `~/.config/MSCC-AV/mscc-av.ini`
- `~/.config/MSCC/mscc-favorites.ini`
- `~/.config/MSCC/mscc-avalonia.ini` (old shared file; this name stays)

## Uninstall

```bash
sudo apt remove mscc-av
```

If an older install is still named `mscc-ui` or `mscc-avalonia`, remove that name instead. This does not remove the servers package `mscc` or the settings above.

## Firmware

Firmware upload belongs to the servers package, not to this UI package. Shipping images and flash tools are under `source/firmware/`.
