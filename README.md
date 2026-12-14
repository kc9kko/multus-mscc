# MSCC — Stew's station repo

Multus SDR control software: MSCC-AV, Windows / Ubuntu / Pi servers, PSoC and keyer firmware, flash tools, and the HF and LF SWR meters.

| | |
|---|---|
| **GitHub** | <https://github.com/N8VET/multus-mscc> |
| **Owner** | Stew (N8VET) |
| **Working rules** | [`CLAUDE.md`](CLAUDE.md) and [`AGENTS.md`](AGENTS.md). If they differ, `CLAUDE.md` wins. |
| **Where things live** | [`.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`](.mscc-coord/MSCC-WHERE-THINGS-LIVE.md) |
| **Problem reports** | <https://multussdr.groups.io/g/main/topics> |

```bash
git clone https://github.com/N8VET/multus-mscc.git
```

Older root notes are parked in [`archive/docs/`](archive/docs/).

Licensed under Apache 2.0, see [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE).

## Folder map

| Path | What it is |
|---|---|
| [`source/client/`](source/client/) | MSCC-AV. App **1.8.0**. Scripts in `source/client/build/`. |
| [`source/servers-windows/`](source/servers-windows/) | Windows servers. Build drop is `output/` and is not in git. ms-sdr **3.221**. |
| [`source/servers-linux/`](source/servers-linux/) | Ubuntu servers. ms-sdr **3.217**. From-source notes: [`INSTALL-UBUNTU.md`](INSTALL-UBUNTU.md). |
| [`source/servers-rpi/`](source/servers-rpi/) | Pi servers. ms-sdr **3.227**. |
| [`source/firmware/`](source/firmware/) | `radio-psoc`, `keyer`, `programmers`, `black-pill`, `utilities`. |
| [`factory/`](factory/) | Factory calibration tables. |
| [`swr-meter/`](swr-meter/) | HF `HF/HF_SWR_R4_3`, LF `LF/LF_SWR_R4_3`. |
| [`releases/`](releases/) | One current kit per flavor. See [`releases/README.md`](releases/README.md). |
| [`testing/`](testing/) | Scratch kits: `windows`, `amd64`, `arm64`. Only `testing/README.md` is in git. |
| [`tools/scripts/`](tools/scripts/) | Test and utility scripts. |
| [`archive/`](archive/) | Parked trees, including the WPF snapshot. Not the live build. |
| [`docs/`](docs/) | Guides, and [`docs/NOT-IN-GIT-COPY-LIST.md`](docs/NOT-IN-GIT-COPY-LIST.md) for a copy to another PC. |

Kit **R12-13-0** and the rows that go on a kit README or a GitHub Release come from [`source/client/kit-versions.md`](source/client/kit-versions.md).

## How a kit moves

1. Build in `source/`. Compiler output (`output/`, `publish/`, `bin/`, `obj/`) stays out of git.
2. Copy the kit into `testing/windows`, `testing/amd64`, or `testing/arm64` and try it.
3. When it passes, clear `testing/` and put that one current kit in the matching `releases/` folder, and attach the same files to a GitHub Release.

MSCC `.exe` and `.deb` files are not committed. Meter `.bin` files in `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are committed.

Do not install an `*_arm64.deb` on Ubuntu, or an `*_amd64.deb` on a Pi.

## Who owns the WPF client

Ron owns the live WPF client in his repo and in `C:\mscc-net9`. This repo keeps a snapshot under `archive/wpf/` and does not ship a new WPF installer. The last WPF kit file kept here is under `releases/windows-legacy-wpf/`.

## Operators

| Computer | Start here |
|---|---|
| Windows MSCC-AV | [`releases/windows-mscc-av/`](releases/windows-mscc-av/) |
| Ubuntu | [`releases/ubuntu-amd64/INSTALL.md`](releases/ubuntu-amd64/INSTALL.md) |
| Raspberry Pi | [`releases/pi-arm64/INSTALL.md`](releases/pi-arm64/INSTALL.md) |
| Guides | [`docs/manuals/README.md`](docs/manuals/README.md) |
