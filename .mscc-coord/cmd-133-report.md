# cmd-133 — report

Host: Raspberry Pi (Debian 13 trixie, aarch64, user `pi`). Repo: `/home/pi/src/multus-mscc`. Date: 2026-12-03.

No Connect. No radio session. MSCC, the servers, and the Avalonia GUI were not started. No pull, no merge, no rebase, no push. `~/src/mscc-station` and the other trees under `~/src` were not touched. The `mscc` 1.0.116 servers deb was not rebuilt. No script was edited. The client control file was not edited. The app version stays 1.8.0.

## Pre-check

- `git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).
- `git status`: clean. Starting HEAD: `0b17923` (`0b1792369b928a74b739dead88abeedc31f2b527`), `cmd-133: Pi client deb 1.8.0-3 arm64 brief`.
- `git merge-base --is-ancestor 7d0ce8c HEAD` exited 0. `7d0ce8c` (`cmd-132: report`) is an ancestor.
- The commit `6492ed5` is in the log: `Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)`.
- Present: `.mscc-coord/cmd-131-report.md`, `.mscc-coord/cmd-132-report.md`, `.mscc-coord/cmd-133-pi-client-deb-meter-fm.md`.
- `grep -c SwrMeterIpFilter` on `MainViewModel.cs` printed `0`.
- Client control already `Version: 1.8.0-3`, `Architecture: arm64`. Not edited. `git diff` on that file was empty after the build.
- Servers control stays `Version: 1.0.116`. ms-sdr `VERSION_MINOR` is 227. Neither file was edited.
- Required paths were present, including `releases/pi-arm64/mscc-avalonia_1.8.0-2_arm64.deb` and `releases/pi-arm64/mscc_1.0.116_arm64.deb`.
- Shell for the order: `DOTNET_ROOT=$HOME/.dotnet`, `PATH=$HOME/.dotnet:$HOME/.local/bin:$PATH`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`. SDK `9.0.318` at `~/.dotnet`. `pwsh` is `~/.local/bin/pwsh` → PowerShell 7.7.0. `1+1` printed `2`. `dpkg-deb`, `readelf`, `python3`, and `pkexec` are present. Nothing was apt-installed. The client was not retargeted.
- No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process was running.
- Installed before this order: `mscc` 1.0.116 arm64, install ok installed. `mscc-avalonia` 1.8.0-2 arm64, install ok installed.

`git log -8 --oneline` at the start:

```
0b17923 cmd-133: Pi client deb 1.8.0-3 arm64 brief
7d0ce8c cmd-132: report
f16eb47 Ubuntu ms-sdr 3.217 (Pi 3.227 meter code); mscc 1.0.117 and mscc-avalonia 1.8.0-3
bb5bc88 cmd-131: report
6492ed5 Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)
31ff25b Windows ms-sdr 3.220: meter relay to client on by default, HF/LF meters (port of Pi 3.227)
846cb80 cmd-132: Ubuntu meter servers and client debs brief
8757f41 cmd-131: Windows meter relay, Avalonia meter box removal, FM gray-out brief
```

## Client packager

`source/client/build/build-mscc-avalonia-deb.ps1` publishes the Avalonia client (`dotnet publish -r linux-arm64 --self-contained`) and packs `testing/arm64/mscc-avalonia_<Version>_arm64.deb` from `source/client/packaging/mscc-avalonia/`. It does not call `source/servers-rpi/mscc-deb/build-deb.sh` and it does not read `source/servers-rpi/mscc-binaries/`. No server script was run. No `make` was run in the Pi server trees. `mscc` 1.0.116 was not rebuilt.

## Package

Scratch file `testing/arm64/mscc-avalonia_1.8.0-3_arm64.deb`: 43064830 bytes, sha256 `501abd526c37408e2307937cf4c21ac1b2e8fe3bdebb4e26951881344e6f8bc6`. `dpkg-deb -f`: Package `mscc-avalonia`, Version `1.8.0-3`, Architecture `arm64`.

The archive lists `opt/mscc-avalonia/MSCC.Avalonia`, `usr/bin/mscc-avalonia`, `usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`, `usr/lib/systemd/user/mscc-avalonia-remote-audio.service`, and `usr/share/applications/mscc-avalonia.desktop`.

`readelf -h` on the packed `MSCC.Avalonia`: Machine AArch64 (ELF64). The same `readelf -h` on the installed `/opt/mscc-avalonia/MSCC.Avalonia`: Machine AArch64.

`<Version>` in `MSCC.Avalonia.csproj` is still `1.8.0`. `<TargetFramework>` is still `net9.0`.

Official copy `releases/pi-arm64/mscc-avalonia_1.8.0-3_arm64.deb`: same 43064830 bytes, same sha256 `501abd526c37408e2307937cf4c21ac1b2e8fe3bdebb4e26951881344e6f8bc6`. `dpkg-deb -f`: Package `mscc-avalonia`, Version `1.8.0-3`, Architecture `arm64`. `cmp` against the scratch file matched.

## Installed

`pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/mscc-avalonia_1.8.0-3_arm64.deb` (absolute path). Only that client deb. Exit 0. It upgraded `mscc-avalonia` 1.8.0-2 to 1.8.0-3.

After the install:

- `dpkg -s mscc-avalonia`: Version 1.8.0-3, Architecture arm64, Status install ok installed.
- `dpkg -s mscc`: Version 1.0.116, Architecture arm64, Status install ok installed.

`strings` (not executed), both `$HOME/mscc/` and `/usr/share/mscc/binaries/`:

- `MSCC-VERSION ms-sdr 3.227`
- `MSCC-VERSION sdrcore-recv 3.160`
- `MSCC-VERSION sdrcore-trans 3.167`

(`strings` printed a leading `@` on the recv and trans lines. The tag text is the line above.)

No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process was running after the install.

## Where the deb went

`releases/pi-arm64/mscc-avalonia_1.8.0-2_arm64.deb` moved to `releases/_old/`. `releases/pi-arm64/mscc_1.0.116_arm64.deb` stayed. The new client deb is `releases/pi-arm64/mscc-avalonia_1.8.0-3_arm64.deb`. The scratch copy stayed in `testing/arm64/`. `git status --ignored releases/` shows the `.deb` files as ignored. No `.deb` was staged.

Docs: `pi-servers=` in `source/client/kit-versions.md` now names `mscc-avalonia` 1.8.0-3. The `ubuntu-servers=` line was not changed. `releases/pi-arm64/README.md` names `mscc_1.0.116_arm64.deb` and `mscc-avalonia_1.8.0-3_arm64.deb` (graphical client, app version 1.8.0; SWR meter box removed; FM button grayed out). `INSTALL.md` table and apt line use 1.8.0-3. The `mscc` 1.0.116 row and the other sections were left as they were.

## Script edits

None.

## Commits

- `2c868bcbed02b127f8e94c897994ac31a21b25bc` — `Pi mscc-avalonia 1.8.0-3 arm64 (cmd-131 client: meter box removed, FM grayed out)`
- Commit 2 is the commit that adds this file, message `cmd-133: report`.

No push. No GitHub release.

## Smoke checklist for Stew (after the command; FM is not tested except the button)

On the Pi, radio on USB. Meter target is the network's broadcast address (192.168.1.255) port 6999. No IP is typed in the client.

- [ ] `dpkg -s mscc mscc-avalonia` shows 1.0.116 and 1.8.0-3 (arm64).
- [ ] MSCC Init: speaker and mic look right.
- [ ] MSCC Start: servers stay up (`mscc status`).
- [ ] MSCC Avalonia on the Pi: Connect to 127.0.0.1 port 8888. RX audio is present.
- [ ] Settings tab shows "SWR METER" with only the note. No checkbox, no port box, no IP boxes.
- [ ] The FM button is gray and does nothing. Hovering shows "FM coming in a later release". LSB, USB, DIG-U, CW and AM work.
- [ ] Pi host + Pi client: FWD, REF and SWR show on the face during TX (TUN is fine).
- [ ] Pi host + Shack client: the meter shows on Shack too, with no IP typed.
- [ ] Optional, both meters on: switching the connected radio (or band) between HF and LF makes the face follow the right meter.
- [ ] The ms-sdr log line `Swr_wifi_meter_main STARTED` shows `to_gui=1`.
- [ ] The client log is not flooded with `SWR meter (ms-sdr 0x0F)` lines.
- [ ] A `~/.config/MSCC-Avalonia/mscc-avalonia.ini` that still has `SWR_HF_IP=` or `SWR_LF_IP=`: MSCC starts, shows the meter, and does not write those lines back.

When that passes, this is the Pi client for the R12-02-0 release (replace the Dec 2 `mscc-avalonia` 1.8.0-2 file; the `mscc` 1.0.116 servers deb stays).
