# R12-03-0

Update to [R12-02-0](https://github.com/N8VET/multus-mscc/releases/tag/R12-02-0). The MSCC-AV program version is still 1.8.0. The kit number is R12-03-0.

## Versions in this release

| Component | Version |
|---|---|
| Kit | R12-03-0 |
| MSCC-AV client (Windows) | 1.8.0 |
| MSCC-AV client (Ubuntu) | 1.8.0 (package `mscc-avalonia` 1.8.0-3) |
| Windows servers | ms-sdr 3.220 (built 2026-12-03), recv 3.158, trans 3.162 |
| Ubuntu servers | package `mscc` 1.0.117 — ms-sdr 3.217, recv 3.158, trans 3.164 |
| Pi servers | package `mscc` 1.0.116 — ms-sdr 3.227, recv 3.160, trans 3.167 |
| MSCC-AV client (Raspberry Pi) | 1.8.0 (package `mscc-avalonia` 1.8.0-3, arm64) |
| PSoC firmware | Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246 |
| Keyer firmware | Keyer-MCU-app-20261126 / Keyer-MCU-full-20261126 |
| SWR meter HF | R4.3 |
| SWR meter LF | R4.3 |

## What changed since R12-02-0

- HF SWR meter firmware is now R4.3 (was R4.2). LF SWR meter firmware is now R4.3 (was R4.1).
- Windows ms-sdr is 3.220 (was 3.219). Ubuntu ms-sdr is 3.217 (was 3.216), in package `mscc` 1.0.117 (was 1.0.115). On all three platforms the server now sends meter readings to the client by default, accepts any meter when no IP is set, and selects the HF or LF meter by band and radio.
- The MSCC-AV client still reports 1.8.0. The Windows installer is `mscc-av-R12-03-0-install.exe`. The Linux client packages are `mscc-avalonia` 1.8.0-3 (was 1.8.0-2) for Ubuntu amd64 and Raspberry Pi arm64. The Settings SWR meter box is gone. Set the meter itself: UDP target is the network broadcast address (for example 192.168.1.255) or the PC that runs the servers, port 6999. The FM button is grayed out until a later release.
- The Pi servers package is still `mscc` 1.0.116.

## Which file do I download?

| If you have | Download |
|---|---|
| Windows PC | `mscc-av-R12-03-0-install.exe` |
| Ubuntu / Debian PC (64-bit Intel/AMD) | `mscc_1.0.117_amd64.deb` **and** `mscc-avalonia_1.8.0-3_amd64.deb` |
| Raspberry Pi (64-bit OS) | `mscc_1.0.116_arm64.deb` **and** `mscc-avalonia_1.8.0-3_arm64.deb` |
| HF SWR meter | `HF_SWR_R4_3.ino.bin` |
| LF SWR meter | `LF_SWR_R4_3.ino.bin` |

Do not install the `amd64` packages on a Raspberry Pi, or the `arm64` packages on a PC.

## How to install

- **Windows:** run `mscc-av-R12-03-0-install.exe`. It installs to `C:\mscc-av` and keeps your existing settings. The servers, factory files and radio firmware are included. Notes: [releases/windows-avalonia/README.md](https://github.com/N8VET/multus-mscc/blob/main/releases/windows-avalonia/README.md).
- **Ubuntu:** install the servers package first, then the client. Full steps: [releases/ubuntu-amd64/INSTALL.md](https://github.com/N8VET/multus-mscc/blob/main/releases/ubuntu-amd64/INSTALL.md).
  ```
  sudo apt install ./mscc_1.0.117_amd64.deb
  sudo apt install ./mscc-avalonia_1.8.0-3_amd64.deb
  ```
- **Raspberry Pi:** install the servers package first, then the client. Full steps: [releases/pi-arm64/INSTALL.md](https://github.com/N8VET/multus-mscc/blob/main/releases/pi-arm64/INSTALL.md).
  ```
  sudo apt install ./mscc_1.0.116_arm64.deb
  sudo apt install ./mscc-avalonia_1.8.0-3_arm64.deb
  ```
- **SWR meters:** see [swr-meter-hf](https://github.com/N8VET/multus-mscc/blob/main/releases/swr-meter-hf/README.md) and [swr-meter-lf](https://github.com/N8VET/multus-mscc/blob/main/releases/swr-meter-lf/README.md). On the meter, set the UDP target to the network broadcast address (for example 192.168.1.255) or the host that runs the servers, port 6999. Build the firmware in the Arduino IDE with LVGL 9.4.0 and ESP32 core 3.3.12 (LVGL 9.6.0 will not compile).

Problem reports: <https://multussdr.groups.io/g/main/topics>

## Not in this release

- FM mode is not finished yet. The MSCC-AV FM button is grayed out.
- Utilities / offline kit (firmware tools and Visual C++ redistributables for PCs without internet).
