# Where MSCC things live

Map of Stew's repo `https://github.com/N8VET/multus-mscc.git`. Owner: Stew (N8VET).

Working rules: repo-root `CLAUDE.md` and `AGENTS.md` (if they differ, `CLAUDE.md` wins). Operator folder map: repo-root `README.md`. Old root docs are in `archive/docs/`. This page was rewritten by `.mscc-coord/reorg-06-docs.md`.

Versions today, from the tree and from `source/client/kit-versions.md`: Windows ms-sdr **3.221**, Ubuntu ms-sdr **3.217**, Pi ms-sdr **3.227**, MSCC-AV app **1.8.0**, kit **R12-13-0**. Do not bump those unless an order says so. `kit-versions.md` is the source of the kit README version table and of the GitHub Release notes table.

## MSCC-AV

| | |
|---|---|
| Source | `source/client/` |
| App version | `1.8.0` in `src/MSCC.Avalonia/MSCC.Avalonia.csproj` and in `kit-versions.md` |
| Kit number | `R12-13-0` in `source/client/kit-versions.md` |
| Windows publish | `source/client/build/publish-win-x64.ps1` writes `source/client/publish/` (git-ignored) |
| Deploy script | `source/client/build/deploy-to-working-folder.ps1` |
| Installer project | `source/client/Avalonia.aip`, staged by `source/client/build/stage-mscc-av-installer.ps1` into `source/client/installer-stage/` (git-ignored) |
| Linux UI package | `source/client/build/build-mscc-av-deb.ps1` copies a test `.deb` to `testing/arm64/` or `testing/amd64/` |
| On-machine UI prefix | `/opt/mscc-ui/` on Linux. That path is on the computer, not a folder in this repo. |

A Windows MSCC-AV brief ends with publish, then deploy, then Stew compiles `Avalonia.aip`. Shack does not run the client, the servers, or Connect unless a later order says to.

## Windows servers

| | |
|---|---|
| Source | `source/servers-windows/ms-sdr-MKII/`, `SDRcore-recv/`, `SDRcore-trans/`, plus `mscc-init/`, `mscc-remote-audio/`, `init-files/` |
| Build | Visual Studio, configuration **MFC**, platform **Win32**. ms-sdr `VERSION_MINOR` is 221. |
| Drop | `source/servers-windows/output/`. Git-ignored. This is the official Windows server drop. MSCC-AV deploy reads it. |
| Not the drop | In-tree `Release/bin/` copies under the server trees are leftovers. They are ignored. |

## Ubuntu servers

| | |
|---|---|
| Source | `source/servers-linux/` (`ms-sdr`, `recv`, `trans`, `mscc-init`, packaging, init-files) |
| ms-sdr | `VERSION_MINOR` 217 |
| From-source notes | `INSTALL-UBUNTU.md` |
| Local install script | `source/servers-linux/build/install-local.sh` (not run on Shack) |
| Package script | `source/servers-linux/packaging/mscc/build-deb.sh` |
| Test kit | `testing/amd64/` |
| Current kit folder | `releases/ubuntu-amd64/` |
| On stew-HP | A `.deb` order ends with `pkexec apt install` and a version check. |

`kit-versions.md` records Ubuntu servers as `mscc 1.0.118` and `mscc-av 1.8.0-5`.

## Pi servers

| | |
|---|---|
| Source | `source/servers-rpi/` |
| ms-sdr | `VERSION_MINOR` 227 in `ms-sdr-linux/source/version.h` |
| Package script | `source/servers-rpi/mscc-deb/build-deb.sh` reads firmware from `source/firmware/` |
| Cross script | `source/servers-rpi/build/cross-arm64.sh` |
| Test kit | `testing/arm64/` |
| Current kit folder | `releases/pi-arm64/` |
| Notes | `source/servers-rpi/CLAUDE.md` starts with the current layout. The rest of that file, and `CLAUDE-history.md`, are historical notes. |

`kit-versions.md` records Pi servers as `mscc 1.0.117` and `mscc-av 1.8.0-5`. Stew owns this tree. PSoC and Keil builds stay on Shack.

## Firmware and flash tools

| Path | What it is |
|---|---|
| `source/firmware/radio-psoc/` | PSoC Creator trees. Shipping hex and cyacd stay in git. Creator scratch (Archive, Backup, codegentemp, logs) is ignored. |
| `source/firmware/keyer/` | Keyer source. Shipping hex is `Release/Keyer-MCU-app-20261126.hex` and `Release/Keyer-MCU-full-20261126.hex`. |
| `source/firmware/black-pill/` | Black Pill images (25 MHz 3.29 app, boot-app, `bootload-PA8.bin`). |
| `source/firmware/programmers/` | Flash tools for Windows, Pi, and Debian, including keyer flash and STM32 flash. These stay tracked. |
| `source/firmware/utilities/` | Tracked: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`. The four Visual C++ redistributables are ignored and are not in the MSCC-AV kit. |

PSoC and Keil firmware builds run only on Shack.

## Factory

`factory/` at the repo root: `iq/`, `freq/`, `power/`. These tables ship with a kit. Live per-radio cal is not in git. See `factory/README.md`.

## SWR meters

HF and LF are different programs.

| Meter | Source | Stable image (tracked) |
|---|---|---|
| HF | `swr-meter/HF/HF_SWR_R4_3/` | `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin` |
| LF | `swr-meter/LF/LF_SWR_R4_3/` | `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin` |

The desktop helper is `swr-meter/desktop-app/`. Arduino and esp32 `build/` folders are git-ignored. The old HF R4.1 snapshot is `archive/swr-meter-HF_SWR_R4_1/`.

## WPF (Ron's)

The live WPF client is Ron's, in `mscc-station` and in `C:\mscc-net9`. This repo does not build it and does not cut a new WPF installer.

`archive/wpf/` is a snapshot only: WPF source under `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/`, and the old installer notes under `archive/wpf/installer/windows/`. `archive/wpf/Release/` and `archive/wpf/installer/windows/payload/` are on disk, untracked, and ignored.

`releases/windows-legacy-wpf/` keeps one old WPF kit file on disk. See that folder's `INSTALL.md`.

## Releases and testing

| Folder | Role |
|---|---|
| `releases/windows-mscc-av/` | Current Windows MSCC-AV kit |
| `releases/ubuntu-amd64/` | Current Ubuntu kit |
| `releases/pi-arm64/` | Pi kit, when one is shipped |
| `releases/windows-legacy-wpf/` | Last WPF kit snapshot kept here |
| `releases/utilities/` | Later utilities / offline kit |
| `releases/swr-meter-hf/` and `releases/swr-meter-lf/` | Tracked meter `.bin` files |
| `releases/_old/` | Superseded kits, ignored |
| `testing/windows`, `testing/amd64`, `testing/arm64` | Scratch. Ignored except `testing/README.md` |

Flow: build in `source/`, try the kit in `testing/`, then put the one current kit in `releases/` and on a GitHub Release. Clear `testing/` when that kit is accepted.

## Live folders on the PC

Build on Shack does not write these. A later order has to say so before a deploy.

| Folder | What it is |
|---|---|
| `C:\mscc-net9` | Ron's installed WPF kit. Do not write it from this repo. |
| `C:\mscc-av` | MSCC-AV working copy. Written only by `deploy-to-working-folder.ps1` when an order says so. |
| `C:\mscc-avalonia` | Retired old folder. It stays on disk and is not used. |
| `%LocalAppData%\MSCC-NET9` | WPF settings on the PC. Do not touch it from Build. |
| `%LocalAppData%` itself | The real Windows local app-data tree. Do not write it. |

## What stays out of git

`bin/`, `obj/`, `publish/`, `source/servers-windows/output/`, kit `.exe` and `.deb` files, archived Release and payload binaries, and `testing/` except `testing/README.md`. The measured list for a hand copy to NEW-HP is `docs/NOT-IN-GIT-COPY-LIST.md`.

## Later items

Do not start these in a docs order. Each line has a priority.

| Item | Priority |
|---|---|
| Port the Pi 3.227 two-meter SWR work and `TO_GUI=1` into the Windows and Ubuntu servers (Ron flagged this urgent) | Done (cmd-131 Windows, cmd-132 Ubuntu) |
| A utilities / offline kit (includes the VC++ redistributables) | Later |
| Catch the LF SWR meter up to HF R4.2 | Done (cmd-130, cmd-131) |
| Strip the MSCC-AV SWR settings | Done (cmd-130, cmd-131) |
| Ubuntu ms-sdr 3.217 vs Pi 3.227 drift (the meter code is the same now; the rest is not compared) | Later |
| The Pi `mscc-portaudio` packager path | Later |
| Ubuntu `build-deb` still copying `mscc-init-gui` and `mscc-volume` from `source/servers-rpi/` | Later |
| Pi packager reading an archived WPF payload | Done. `source/servers-rpi/mscc-deb/build-deb.sh` reads `source/firmware/`. A search of shell and PowerShell scripts under `source/` found no read of `archive/wpf/installer/windows/payload/`. |
| Ubuntu FM / session / cal tests | Later |
| The client build stamp | Later |
