# Windows — legacy WPF kit snapshot

This folder is a snapshot of an old WPF installer. The file on disk here is `mscc-net9-R11-19-2-install.exe`. This repo does not build that installer and does not cut a new WPF kit. Ron's live WPF client stays in his repo. A source snapshot is in `archive/wpf/`.

Kits this repo ships are under [`../`](../README.md) (`releases/`) and on <https://github.com/N8VET/multus-mscc>.

Pi: [`../pi-arm64/INSTALL.md`](../pi-arm64/INSTALL.md). Ubuntu: [`../ubuntu-amd64/INSTALL.md`](../ubuntu-amd64/INSTALL.md). Windows MSCC-AV: [`../windows-mscc-av/`](../windows-mscc-av/).

## The file in this folder

The installer is not in git. `mscc-net9-R11-19-2-install.exe` is the WPF client of that kit plus the Windows servers that were packed with it. A typical folder for that old install is `C:\mscc-net9`. Do not run it as part of a Build on Shack.

How that installer was built is a historical note: [`../../archive/wpf/installer/windows/README.md`](../../archive/wpf/installer/windows/README.md).

Old release notes through R10.13.2: [`CHANGELOG.md`](CHANGELOG.md).

That kit packed the WPF client, the Windows servers of that date, the PSoC radio firmware, the Black Pill firmware and flash tools, and the keyer firmware and update tool. Factory tables from that kit were installed next to the servers (`C:\mscc-net9\factory\`). The radio keeps its own calibration.

**USB driver:** a radio with Black Pill 3.17 or later needs no Zadig. Windows installs WinUSB when the radio is plugged in. PSoC radios and older Black Pill firmware still need the Zadig driver once per PC.

**Keyer:** close the servers, then use the kit's Keyer Firmware Update tool on `Keyer-MCU-app-<date>.hex`. Power-cycle the radio afterwards. `Keyer-MCU-full-` is for the PICkit (bootloader plus app).

Problem reports: <https://multussdr.groups.io/g/main/topics>

## Use of that old kit

- **Local radio on that PC:** the old client can launch its servers and connect, or the servers can already be running.
- **Remote to a Pi or another PC:** leave the local servers off and connect to that computer, UDP port **8888**.

## Uninstall of that old kit

Close the client and the servers, then Settings, Apps, **MSCC-NET9**, Uninstall (or `C:\mscc-net9\Uninstall.exe`). Program files and shortcuts go away. Settings in `%LOCALAPPDATA%\MSCC-NET9` stay, so a reinstall of that kit picks them up. Installers since R11-12-5 have that uninstaller. Installing a newer copy of that old kit over an existing one updates it in place.
