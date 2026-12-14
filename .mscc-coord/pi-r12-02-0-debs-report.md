# Pi R12-02-0 debs — report

Host: Raspberry Pi (Debian 13 trixie, aarch64, user `pi`). Repo: `/home/pi/src/multus-mscc`. Date: 2026-12-02.

No Connect. No radio session. MSCC Start and the Avalonia GUI were not started. No program version was bumped. `mscc-station` and the other trees under `~/src` were not touched. The Pi Zero package was not built. No merge, rebase, or push.

## Pre-check

- `git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).
- Starting HEAD: `0ecc38c` (`0ecc38ca4b0f0c859fbfe65210c5dd18bcc3420b`), `Ubuntu R12-02-0: report`. Equal to `origin/main`. Pull not needed.
- `git status` at start: clean except untracked `.mscc-coord/pi-r12-02-0-debs.md`. That brief is in the first commit.
- Source versions confirmed: ms-sdr `VERSION_MINOR` 227, recv 160, trans 167.
- Required paths, compilers, `dpkg-deb`, `readelf`, `python3`, `pkexec`, `pkg-config`, and the four build libraries were present. `libicu76` was already installed.
- Installed before this order: `mscc` 1.0.100 arm64, `mscc-avalonia` 1.7.04 arm64, distro `libportaudio2` 19.6.0. `mscc-portaudio` 19.8.3 and `mscc-ui` 0.6.71 were `rc`.
- Settings backup: `~/r12-02-0-backup/local-mscc` and `~/r12-02-0-backup/config-MSCC-Avalonia`. Left in place.

## Tools

- .NET SDK 9.0.318 at `~/.dotnet` (`DOTNET_ROOT` and `PATH` set as the order says). `dotnet publish` used `net9.0` / `linux-arm64`. The project was not retargeted.
- PowerShell 7.7.0, unpacked to `~/.local/share/powershell/7.7.0/`, linked at `~/.local/bin/pwsh`. `pwsh -NoProfile -Command '1+1'` printed `2`. The tarball is not in the repo.
- gcc (Debian 14.2.0-19) 14.2.0. GNU Make 4.4.1.

## Version table

| Item | Value |
|---|---|
| `mscc` control `Version:` | 1.0.116 (was 1.0.114). `Architecture: arm64` unchanged. |
| `mscc-avalonia` control `Version:` | 1.8.0-2 (no edit). `Architecture: arm64`. |
| App `<Version>` | 1.8.0 in `source/client/src/MSCC.Avalonia/MSCC.Avalonia.csproj` (unchanged). |
| `dpkg -s mscc` | Status: install ok installed. Architecture: arm64. Version: 1.0.116. |
| `dpkg -s mscc-avalonia` | Status: install ok installed. Architecture: arm64. Version: 1.8.0-2. |

`strings` on the installed files, both `/usr/share/mscc/binaries/` and `~/mscc/`:

- `MSCC-VERSION ms-sdr 3.227`
- `MSCC-VERSION sdrcore-recv 3.160`
- `MSCC-VERSION sdrcore-trans 3.167`

(`strings` printed a leading `@` on the recv and trans lines. The tag text is the line above.)

`mscc status` (report only): binaries OK, servers stopped, PortAudio `libportaudio.so.2 => /usr/local/lib/libportaudio.so.2`, line `OK linked against /usr/local`. `ldd ~/mscc/sdrcore-recv` shows the same `/usr/local/lib` path. `/opt/mscc-avalonia/MSCC.Avalonia` is present and is an AArch64 ELF. The menu file is `/usr/share/applications/mscc-avalonia.desktop`.

`systemctl --user is-enabled` for `mscc-virtual-audio.service` and `mscc-avalonia-remote-audio.service`: both `enabled`. Not changed by hand.

`diff -rq` of `~/.local/mscc` and `~/.config/MSCC-Avalonia` against `~/r12-02-0-backup` reported no difference. `mscc.ini` still has `SWR_METER_TO_GUI=1`.

## Script edits

Edit A, `source/servers-rpi/mscc-portaudio/build-deb.sh`: the branch that used to print "Build PortAudio on the Pi first" and exit now builds `source/servers-linux/portaudio` in a temp directory (`configure --prefix=/usr/local --with-alsa --with-pulseaudio --without-jack --enable-shared --disable-static`, then `make lib/libportaudio.la` and `make DESTDIR=... install`). `PORTAUDIO_INSTALL` and an existing `$PORTAUDIO_ROOT` library still win. Configure summary: ALSA yes, PulseAudio yes. The script ended `arch: AArch64 OK` and `strings: Pulse~217  ALSA~604`. Output name `mscc-portaudio_19.8.3_arm64.deb`. That `.deb` is gitignored and was not committed. Nothing was installed to the system in that step.

Edit B, one line in `source/servers-rpi/mscc-deb/build-deb.sh`:

```
-need_file "$STAGE/pa/usr/local/lib/libportaudio.so.19.8"
+need_file "$STAGE/pa/usr/local/lib/libportaudio.so.2"
```

## Build outputs

Scratch binaries in `~/mscc-arm64-build/bin` (AArch64, not installed by the make). recv and trans RUNPATH is `/usr/local/lib`. `ms-sdr` contains `SWR_METER_IP_HF` and `SWR_METER_IP_LF`.

| File | Bytes | sha256 |
|---|---:|---|
| `ms-sdr` | 566488 | `ed4a07743bb5ff1af332df30b5759e891df7a5d1440c83075f8239a86304a056` |
| `sdrcore-recv` | 698888 | `2e1e1555f3888c818bc3fc4dc2fb982988344fc92a35e81aee38fbec1167548d` |
| `sdrcore-trans` | 706312 | `00b9d20a4d49a25b8122cc65cbf24446974bc47aa22272e7be90196beb72d1b9` |

Packed `testing/arm64/mscc_1.0.116_arm64.deb` repeats those three version strings. `dpkg-deb -f` is Package `mscc`, Version `1.0.116`, Architecture `arm64`. The archive lists `usr/share/mscc/binaries/ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `psoc-bootloader`, `mscc.sh`, and `usr/local/lib/libportaudio.so.2`.

Client deb `testing/arm64/mscc-avalonia_1.8.0-2_arm64.deb`: Package `mscc-avalonia`, Version `1.8.0-2`, Architecture `arm64`. It lists `opt/mscc-avalonia/MSCC.Avalonia`, `usr/bin/mscc-avalonia`, `usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`, and the `.service` and `.desktop` files. `readelf` on the packed `MSCC.Avalonia` says AArch64.

Copies in `releases/pi-arm64/` (same bytes as the scratch debs):

| File | Bytes | sha256 | dpkg-deb -f |
|---|---:|---|---|
| `mscc_1.0.116_arm64.deb` | 998996 | `9a27c2d0d208ce6c21b411df116c8f8ee57f2f5b83be4eda996e0dd5e8841b23` | Package mscc, Version 1.0.116, Architecture arm64 |
| `mscc-avalonia_1.8.0-2_arm64.deb` | 43074122 | `35c4400fdce606c68e0bdd908201745dc750959c37e81304a4fd261283a0329f` | Package mscc-avalonia, Version 1.8.0-2, Architecture arm64 |

`git status --ignored releases/` shows both debs as ignored (`!!`). They were not force-added. `releases/_old/` was created. No older Pi deb was in `releases/pi-arm64/`, so nothing was moved. Scratch copies under `testing/arm64/` were left in place.

## Install

`mscc stop` first: no server was running. The package postinst also found none running and left `~/.local/mscc` untouched.

The first `pkexec apt install` used the relative `./testing/arm64/...` paths. `pkexec` does not keep the repo directory, and apt said `Unsupported file` for both. The install was repeated with the full paths:

`pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/mscc_1.0.116_arm64.deb /home/pi/src/multus-mscc/testing/arm64/mscc-avalonia_1.8.0-2_arm64.deb`

That command upgraded `mscc` 1.0.100 to 1.0.116 and `mscc-avalonia` 1.7.04 to 1.8.0-2. Exit 0.

## mscc-binaries

After packaging, `git checkout -- source/servers-rpi/mscc-binaries` put the three ELF files back. `git status` does not list `mscc-binaries`. The committed files are not the binaries packed in this deb (sizes 566440, 698832, and 706248 bytes). They already contain the same `MSCC-VERSION` strings (3.227 / 3.160 / 3.167).

Later item: untrack `source/servers-rpi/mscc-binaries/ms-sdr`, `sdrcore-recv`, and `sdrcore-trans`. `mscc.sh`, `mscc-init`, `psoc-bootloader`, `audio-setup`, and `mscc-status-report` stay tracked.

## Docs and commit checks

Updated: `source/client/kit-versions.md` (`pi-servers=` line only), `releases/pi-arm64/README.md`, `releases/pi-arm64/INSTALL.md`, and a historical note at the top of `source/servers-rpi/mscc-deb/BUILD-SERVERS-ON-PI.md`.

Added lines in the diff have no real IP and no `w4mmp-ron/mscc-station` link. The brief names `127.0.0.1`, which may stay. `git ls-files -ci --exclude-standard` was empty. No tracked file is over 100 MiB.

## Commits

- `34ead676de4f1f5a07f4f0fdf950df3940ace735` — `Pi R12-02-0: mscc 1.0.116 and mscc-avalonia 1.8.0-2 for arm64`
- Commit 2 is the commit that adds this file, message `Pi R12-02-0: report`. Final HEAD is that commit.

## Not done

No push. No Connect. No servers started. No GUI started. No `make bump-version`. Windows stays 3.219. Ubuntu stays 3.216. Kit stays R12-02-0. `~/src/mscc-station` and the other `~/src` trees were not touched. `~/mscc` and `~/mscc-avalonia` were not deleted. The Pi Zero package was not built.

Nothing stopped the order. Smoke tests are for Stew, from the checklist in `.mscc-coord/pi-r12-02-0-debs.md`.
