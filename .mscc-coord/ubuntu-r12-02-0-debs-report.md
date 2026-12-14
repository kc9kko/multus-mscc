# Ubuntu R12-02-0 debs — report

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-02.

No Connect. No radio session. MSCC Start and the Avalonia GUI were not started. `version.h` was not bumped. The Avalonia `<Version>` stays 1.8.0. `mscc-station` and `~/src` were not touched. No pull, merge, rebase, or push.

## Pre-check

- `git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).
- HEAD at start: `6d6a240` (`6d6a240c88787cd36016b8beeda55791e9918ffe`), `multus-mscc initial import (reorganized, R12-02-0)`. `git log -3 --oneline` showed only that commit.
- `git status`: clean except untracked `.mscc-coord/ubuntu-r12-02-0-debs.md` (this brief). That file is in the first commit.
- Required paths were all present: `source/servers-linux/build/build-servers-deb.sh`, `source/servers-linux/packaging/mscc/build-deb.sh`, `source/client/build/build-mscc-avalonia-deb.ps1`, `source/servers-rpi/mscc-init-gui/mscc_init_gui/`, `source/servers-rpi/mscc-volume/mscc-volume.py`, `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`.
- Installed before this order: `mscc` 1.0.112 amd64, status install ok installed. `mscc-avalonia` 1.8.0-1 amd64, status install ok installed.

## Tools

- gcc 15.2.0, GNU Make 4.4.1, dpkg-deb 1.23.7, readelf, python3 3.14.4, pkexec.
- `pwsh` is `/snap/bin/pwsh`. `pwsh -NoProfile -Command '1+1'` printed `2`. The client packager ran under that `pwsh`.
- At the start, the only SDK was .NET 10.0.115 (runtimes 10.0.15). Ubuntu 26.04.1 does not ship `dotnet-sdk-9.0` in the main archive (`apt-cache show` found no package). .NET 9 for this release is in the Ubuntu backports PPA. Installed with one `pkexec` prompt: `add-apt-repository -y ppa:dotnet/backports`, then `apt-get update`, then `apt-get install -y dotnet-sdk-9.0`.
- After that install: SDK 9.0.124 and SDK 10.0.115. Targeting pack `dotnet-targeting-pack-9.0` 9.0.23.
- `dotnet publish` for the client succeeded on `net9.0` / `linux-x64` (`MSCC.Core` -> `bin/Release/net9.0/`, `MSCC.Avalonia` -> `publish/linux-x64-sc/`). `<TargetFramework>` stays `net9.0`. The project was not retargeted to net10.

## Script edit

`build-deb.sh` and `build-mscc-avalonia-deb.ps1` were not edited. The amd64 substitution list in `build-servers-deb.sh` was not changed.

One line in `source/servers-linux/build/build-servers-deb.sh`: the install step looked for `$WORK/src/psoc-bootloader/bootloader`. The Makefile `TARGET` is `psoc-bootloader`. Make succeeded, then `install` failed with `cannot stat .../bootloader`. The source path is now `psoc-bootloader`. The destination was already `$BIN/psoc-bootloader`, which is the name `build-deb.sh` requires. The rebuilt package contains that amd64 binary.

`build-servers-deb.sh` and `build-portaudio-deb.sh` are mode 644 in git. The entry point was run with `bash` so that mode stayed as committed. The entry script executes `build-portaudio-deb.sh` directly, so that file's user executable bit was set for the run and restored to 644 afterward. No mode change is in the commit.

## Packages

| File | Bytes | dpkg-deb -f |
|---|---:|---|
| `releases/ubuntu-amd64/mscc_1.0.115_amd64.deb` | 1263912 | Package mscc, Version 1.0.115, Architecture amd64 |
| `releases/ubuntu-amd64/mscc-avalonia_1.8.0-2_amd64.deb` | 45076492 | Package mscc-avalonia, Version 1.8.0-2, Architecture amd64 |

The same two files are the scratch copies under `testing/amd64/`. Those scratch copies were left in place and were not staged. `.deb` files are gitignored (`releases/**/*.deb`, `testing/**`).

## Installed

`pkexec apt install` of the scratch debs, servers first, then the client. Both prompts were accepted.

- `dpkg -s mscc`: Version 1.0.115, Architecture amd64, Status install ok installed.
- `dpkg -s mscc-avalonia`: Version 1.8.0-2, Architecture amd64, Status install ok installed.

`strings` on the installed files (not executed), both `$HOME/mscc/` and `/usr/share/mscc/binaries/`:

- `MSCC-VERSION ms-sdr 3.216`
- `MSCC-VERSION sdrcore-recv 3.158`
- `MSCC-VERSION sdrcore-trans 3.164`

(`strings` printed a leading `@` on the recv and trans lines. The tag text is the line above.)

After install, no `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process was running.

`source/client/src/MSCC.Avalonia/MSCC.Avalonia.csproj` is still `<TargetFramework>net9.0</TargetFramework>` and `<Version>1.8.0</Version>`.

`version.h` / extern minors, unchanged: ms-sdr `VERSION_MINOR` 216, recv 158, trans 164. sha256 of `source/servers-linux/ms-sdr/source/version.h` is still `9fff81965c027e83a5f96be566496cc45f3336ee378047379e8ce0b3af76ff04`. Both committed control templates are still `Architecture: arm64`.

## Where the debs went

Official copies: `releases/ubuntu-amd64/mscc_1.0.115_amd64.deb` and `releases/ubuntu-amd64/mscc-avalonia_1.8.0-2_amd64.deb`.

`mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` were absent (this clone had only the tracked README, INSTALL, CHANGELOG, and `install-mscc.sh`). Nothing was moved. `releases/_old/` was not created.

Docs updated: `source/client/kit-versions.md` Ubuntu row, `releases/ubuntu-amd64/README.md`, `INSTALL.md`, `CHANGELOG.md`, and a stale-script comment at the top of `install-mscc.sh`. The script body was not rewritten.

## Commits

- `545785c6be5489d9e567d582b9847fa88a326036` — `Ubuntu R12-02-0: mscc 1.0.115 and mscc-avalonia 1.8.0-2`
- Commit 2 is the commit that adds this file, message `Ubuntu R12-02-0: report`.

No push.
