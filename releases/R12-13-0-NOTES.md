# R12-13-0

Update to [R12-03-0](https://github.com/N8VET/multus-mscc/releases/tag/R12-03-0). The MSCC-AV program version is 1.8.0. The kit number is R12-13-0.

## Versions in this release

| Component | Version |
|---|---|
| Kit | R12-13-0 |
| MSCC-AV client (Windows) | 1.8.0 |
| MSCC-AV client (Ubuntu) | 1.8.0 (package `mscc-av` 1.8.0-5) |
| MSCC-AV client (Raspberry Pi) | 1.8.0 (package `mscc-av` 1.8.0-5, arm64) |
| Windows servers | ms-sdr 3.221, recv 3.161, trans 3.168 |
| Ubuntu servers | package `mscc` 1.0.118 — ms-sdr 3.217, recv 3.161, trans 3.168 |
| Pi servers | package `mscc` 1.0.117 — ms-sdr 3.227, recv 3.161, trans 3.168 |
| PSoC firmware | Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246 |
| Keyer firmware | Keyer-MCU-app-20261126 / Keyer-MCU-full-20261126 |
| SWR meter HF | R4.3 |
| SWR meter LF | R4.3 |

## What changed since R12-03-0

- The client is called MSCC-AV. The program is `MSCC-AV.exe`. It installs to `C:\mscc-av`. The installer name, the menu entry, and the Linux package use that name. The Linux package `mscc-av` replaces `mscc-avalonia` on install. The first start copies the settings from `%LocalAppData%\MSCC-Avalonia` into `%LocalAppData%\MSCC-AV` and leaves the old settings folder in place. The old install folder `C:\mscc-avalonia` is left on disk.
- The Windows servers keep their data in `%LocalAppData%\MSCC-AV\server`.
- Lo cut, Hi cut, and the CW filter are saved for each band when you press the filter buttons and when you close the window. The filters follow the active VFO and the band. One GEN slot holds the filter set for every frequency outside the ham bands. The Favorites column headers use the same color as the row text.
- Pressing Remote audio no longer crashes MSCC-AV on Linux.
- Switching Local phones, Remote, or Digital used to close the radio's receive or transmit I/Q stream and open it again. When that reopen failed, the spectrum and waterfall froze until the next good switch, or transmit had no I/Q until the next good switch. Recv 3.161 and trans 3.168 keep the I/Q stream open. That is Pi package `mscc` 1.0.117, Ubuntu package `mscc` 1.0.118, and the Windows recv and trans servers.
- The Windows package includes `MSCC-Remote.exe`. Its window has Start servers, Stop servers, Restart servers, and Status for the three Windows servers. `Start-MsccServers.bat` still starts them from a command line.
- The two Visual C++ x86 runtime installers are back in `utilities`. The Black Pill bootloader script `stm32-bootloader-flash.ps1` is back, so `stm32-bootloader-flash.cmd` works again. `factory\README.md` is rewritten for MSCC-AV and is included. Old test files and leftover copies were removed from the source tree.
- The project is Apache License 2.0, Copyright Multus SDR, LLC and contributors. See `LICENSE` and `NOTICE` at the repo root.
- Linux package `mscc-av` 1.8.0-4 ships the filter and Remote audio fixes above. Linux package revision 1.8.0-5 states no change to the client source.

## Which file do I download?

| If you have | Download |
|---|---|
| Windows PC | `mscc-av-R12-13-0-install.exe` |
| Ubuntu / Debian PC (64-bit Intel/AMD) | `mscc_1.0.118_amd64.deb` **and** `mscc-av_1.8.0-5_amd64.deb` |
| Raspberry Pi (64-bit OS) | `mscc_1.0.117_arm64.deb` **and** `mscc-av_1.8.0-5_arm64.deb` |
| HF SWR meter | `HF_SWR_R4_3.ino.bin` |
| LF SWR meter | `LF_SWR_R4_3.ino.bin` |

Do not install the `amd64` packages on a Raspberry Pi, or the `arm64` packages on a PC.

## How to install

- **Windows:** run `mscc-av-R12-13-0-install.exe`. It installs to `C:\mscc-av` (a new folder; the old `C:\mscc-avalonia` is not touched) and keeps the settings in `%LocalAppData%`. The servers, MSCC-Remote, factory files and radio firmware are included. Notes: [releases/windows-mscc-av/README.md](https://github.com/N8VET/multus-mscc/blob/main/releases/windows-mscc-av/README.md).
- **Ubuntu:** install the servers package first, then the client. Full steps: [releases/ubuntu-amd64/INSTALL.md](https://github.com/N8VET/multus-mscc/blob/main/releases/ubuntu-amd64/INSTALL.md).
  ```
  sudo apt install ./mscc_1.0.118_amd64.deb
  sudo apt install ./mscc-av_1.8.0-5_amd64.deb
  ```
- **Raspberry Pi:** install the servers package first, then the client. Full steps: [releases/pi-arm64/INSTALL.md](https://github.com/N8VET/multus-mscc/blob/main/releases/pi-arm64/INSTALL.md).
  ```
  sudo apt install ./mscc_1.0.117_arm64.deb
  sudo apt install ./mscc-av_1.8.0-5_arm64.deb
  ```
- **SWR meters:** see [swr-meter-hf](https://github.com/N8VET/multus-mscc/blob/main/releases/swr-meter-hf/README.md) and [swr-meter-lf](https://github.com/N8VET/multus-mscc/blob/main/releases/swr-meter-lf/README.md). On the meter, set the UDP target to the network broadcast address (for example 192.168.1.255) or the host that runs the servers, port 6999. Build the firmware in the Arduino IDE with LVGL 9.4.0 and ESP32 core 3.3.12 (LVGL 9.6.0 will not compile).

Problem reports: <https://multussdr.groups.io/g/main/topics>

## Not in this release

- FM mode is not finished yet. The MSCC-AV FM button is grayed out.
- Utilities / offline kit (firmware tools and Visual C++ redistributables for PCs without internet).
- RADE digital voice and the smaller update package are wish-list items (`MSCC-WISH-LIST-AND-LEFTOVERS.md`), not in this release.
