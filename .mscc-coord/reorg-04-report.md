# reorg-04 report

Date: 2026-12-02. Host: Shack. Repo: `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. No pull, no merge, no rebase, no push. No servers, no kit executable, no Connect, no `Initialize.bat`, no `make`, no `dpkg-deb`, no package build. Ubuntu `VERSION_MINOR` stayed 216. Pi `VERSION_MINOR` stayed 227. Owned control `Version` stayed 1.0.114. No program source logic change.

## Pre-check

- Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`
- Branch: `main` at `f4fb959` (`Reorg 03: report`). Tracking said `origin/main: gone`.
- `git log -3 --oneline` before this order's commit:
  - `f4fb959` Reorg 03: report
  - `fbd4095` Reorg 03: Avalonia to source/client and build scripts
  - `a79456b` Reorg 02: report
- HEAD at the start: `f4fb959500872c8ac798879fcb67b42ab2add33c`
- Status at the start: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md` and untracked `.mscc-coord/reorg-04-linux-rpi.md`. Both are in the first commit. The proposal was not rewritten.
- Required sources were present. Ubuntu `linux\ms-sdr-linux\source\version.h` was `VERSION_MINOR 216`. Pi `rpi\ms-sdr-linux\source\version.h` was `VERSION_MINOR 227`. `linux-build` had `build-mscc-deb-amd64.sh`, `build-mscc-portaudio-amd64.sh`, `build-mscc-firmware-deb.sh`, and `mscc-linux.sh`. `firmware-programmers\debian\psoc-usb-bootload\`, `factory\`, `portaudio\`, `radio-psoc-firmware\`, `keyer-buffer\Release\`, `rpi\mscc-deb\build-deb.sh`, and `rpi\mscc-deb\packaging\DEBIAN\control` were present.

Pre-check passed. No STOP.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written.

## What moved

Two trees. They were not merged.

Ubuntu, short names, under `source/servers-linux/`:

| From | To |
|---|---|
| `linux/ms-sdr-linux/` | `source/servers-linux/ms-sdr/` |
| `linux/SDRcore-recv-linux/` | `source/servers-linux/recv/` |
| `linux/SDRcore-trans-linux/` | `source/servers-linux/trans/` |
| `linux/mscc-init-linux/` | `source/servers-linux/mscc-init/` |
| `linux/mscc-init-files-linux/` | `source/servers-linux/init-files/` |
| `linux/helpers/` | `source/servers-linux/helpers/` |
| `linux/udev/` | `source/servers-linux/udev/` |
| `linux/tty0tty-master/` | `source/servers-linux/tty0tty/` |
| repo-root `portaudio/` | `source/servers-linux/portaudio/` |
| `linux/mscc-portaudio/packaging/` | `source/servers-linux/packaging/portaudio/` |
| `linux/mscc-firmware-deb/packaging/` | `source/servers-linux/packaging/firmware/` |
| `linux-build/build-mscc-deb-amd64.sh` | `source/servers-linux/build/build-servers-deb.sh` |
| `linux-build/build-mscc-portaudio-amd64.sh` | `source/servers-linux/build/build-portaudio-deb.sh` |
| `linux-build/build-mscc-firmware-deb.sh` | `source/servers-linux/build/build-firmware-deb.sh` |
| `linux-build/mscc-linux.sh` | `source/servers-linux/build/install-local.sh` |
| `linux-build/desktop/*.desktop.in` (four server files) | `source/servers-linux/build/desktop/` |
| `linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md` | `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md` |

`linux/README.md` and `linux-build/README.md` were folded into `source/servers-linux/README.md` and `source/servers-linux/build/README.md`.

The old `linux/mscc-deb` tree (control Version 1.0.53) is not the official packager. Its tracked `packaging/`, `README.md`, and `install-mscc.sh` went to `archive/linux-mscc-deb-1.0.53/`.

Pi tree: `git mv rpi source/servers-rpi`. Inner names stayed (`ms-sdr-linux`, `SDRcore-recv-linux`, `SDRcore-trans-linux`, `mscc-deb`, `mscc-binaries`, `mscc-zero`, `tty0tty-master`, `mscc-init-files-linux`, and the rest). `linux-build/cross-arm64.sh` went to `source/servers-rpi/build/cross-arm64.sh`.

Stale scripts went to `archive/linux-build-stale/` with a new README: `mscc-ui-x64.sh`, `mscc-ui-arm64.sh`, `build-mscc-ui-deb-amd64.sh`, `build-mscc-ui-deb-arm64.sh`, `run-avalonia.sh`, `drop-installers.sh`, `desktop/mscc-ui.desktop.in`. `portaudio-install` went to `archive/portaudio-install`. Those libraries stayed tracked.

After the commit, repo-root `linux/`, `linux-build/`, `portaudio/`, `rpi/`, and `portaudio-install/` are gone. `installers/` does not exist. `releases/pi-arm64/zero` does not exist. `Solidus/` does not exist.

The first filesystem move of the Ubuntu trees left the index still tracking `linux/` and repo-root `portaudio/`. That was repaired before the commit: `.gitignore` was extended for the new `.deb` paths, each unstaged deletion was mapped to its new path and `git add`ed, and the six Debian control scripts that the map had placed one directory too deep were added from `source/servers-linux/packaging/firmware/DEBIAN/` and `source/servers-linux/packaging/portaudio/DEBIAN/`. The commit records those as renames, including both `version.h` files. The defines were not edited.

Five Pi tty0tty module files that were on disk and not in HEAD were added with the move: `99-tty0tty.rules`, `Makefile`, `dkms.conf`, `tty0tty.c`, `tty0tty.conf`. Already-tracked sibling `.ko`, `.cmd`, and `Module.symvers` files moved as renames. No `.deb` was added.

## Owned Ubuntu packaging copy

`build-deb.sh` and the `packaging/` tree were copied from the Pi packager into `source/servers-linux/packaging/mscc/` and path-edited. Ubuntu owns that copy. `build-servers-deb.sh` does not call `source/servers-rpi/mscc-deb/build-deb.sh` and does not mention `source/servers-rpi`, `Solidus`, `installers/`, or `firmware-programmers/rpi`.

The Ubuntu script still builds a work copy and applies the amd64 substitutions in Python. The search strings were left once each: `ROOT="$(cd "$(dirname "$0")" && pwd)"` (the work copy sets `ROOT="$MSCC_PKG_DIR"`), `grep -qi 'AArch64\|ARM aarch64'`, `echo "  arch:    AArch64 OK"`, `need_file "$STAGE/pa/usr/local/lib/libportaudio.so.19.8"`, and `PKG="$STAGE/packaging"`. After the builder's CRLF-to-LF step, the control-file anchors also occur once: `Architecture: arm64`, `linux-headers-rpi-v8 | linux-headers-rpi-2712`, the Description line, the Raspberry Pi OS platform paragraph, and the kernel-headers sentence. Those lines were left in place. Package Version stays `1.0.114`.

`build-servers-deb.sh` sets `BOOTLOADER_SRC` to `$REPO/firmware-programmers/debian/psoc-usb-bootload`. Helpers come from `source/servers-linux/helpers/`. PortAudio is built with `build-portaudio-deb.sh` from `source/servers-linux/portaudio/`. ms-sdr, recv, and trans compile from `source/servers-linux/` in a stage copy, and the ms-sdr target is built directly so `bump-version` is skipped. Output is `testing/amd64/`. The script was not run.

PSoC and keyer firmware for that kit are taken from `radio-psoc-firmware/` and `keyer-buffer/Release/` (same product names and versions as reorg-03). Black Pill firmware is still copied from `mscc-ui/installer/windows/payload/Black Pill Firmware` in this order only. The CRLF rewrite of `.hex` and `.cyacd` was kept.

The owned `build-deb.sh` still reads MSCC Init and MSCC Volume from `source/servers-rpi/mscc-init-gui` and `source/servers-rpi/mscc-volume`. Those two trees were not copied into the Ubuntu tree. Both directories exist. `FLASH_SRC` in that owned script is `$REPO/firmware-programmers/rpi/stm32-flash`. That `rpi` is a folder under `firmware-programmers`, not the server tree.

`build-portaudio-deb.sh`, `build-firmware-deb.sh`, and `install-local.sh` walk upward until a folder contains both `.git` and `factory/`. Output for the two package scripts is `testing/amd64/`. `install-local.sh` still installs into `$HOME/mscc`. It was not run. The firmware radio table inside `build-firmware-deb.sh` was not changed.

The last kit on disk in `releases/ubuntu-amd64/` is still `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb`.

## Pi scripts

`source/servers-rpi/mscc-deb/build-deb.sh` sets `TREE` to its parent (`source/servers-rpi`) and walks upward until `factory/` and `firmware-programmers/` both exist. That walk does not require `.git`, because `build-deb-from-windows.sh` stages a tree that has those two folders and no `.git`. Output is `$REPO/testing/arm64/mscc_<version>_arm64.deb`. The old drop into `installers/` was removed. The WPF payload path for the Pi packager was kept. It was not run.

`build-deb-from-windows.sh` walks until `.git` and `factory/` exist, stages `source/servers-rpi` under `/tmp/mscc-src/source/servers-rpi`, and takes the deb from `testing/arm64`. Default outdir is `testing/arm64`. It was not run.

`make-zero-deb.sh` walks the same way. Default out is `testing/arm64`. `releases/pi-arm64/zero` does not exist, so Zero output stays `testing/arm64` until a Zero kit is shipped.

`cross-arm64.sh` walks until `.git` and `factory/` exist. `RPI` is `$REPO/source/servers-rpi`. The stage directory is `$RPI/mscc-binaries`. The bootloader path is `$ROOT/firmware-programmers/rpi/psoc-usb-bootload`. Inner compile names stay `SDRcore-*-linux`, `ms-sdr-linux`, `mscc-init-linux`, and `psoc-usb-bootload-linux`. It was not run.

`scan-debs.sh` comment example now uses `source/servers-rpi/mscc-deb/scan-debs.sh testing/arm64/mscc_VER_arm64.deb`.

`source/servers-rpi/mscc-portaudio/build-deb.sh` was not retargeted. `PA_ROOT` is still `${PORTAUDIO_ROOT:-$TREE/portaudio}`, a sibling under the Pi tree. That sibling does not exist. It was not pointed at `source/servers-linux/portaudio`. `bash -n` passed.

Git Bash `bash -n` passed on the eleven kept scripts: the four Ubuntu build scripts, the owned `packaging/mscc/build-deb.sh`, Pi `build-deb.sh`, `build-deb-from-windows.sh`, `make-zero-deb.sh`, `scan-debs.sh`, `cross-arm64.sh`, and `mscc-portaudio/build-deb.sh`.

## Keyer untrack

115 tracked files under `keyer-buffer/.ca/build/` were removed from the index with `git rm --cached`. The files stayed on disk. `.gitignore` already ignores `keyer-buffer/.ca/build/`. After the commit, `git ls-files keyer-buffer/.ca/build` is empty. Shipping hex is still tracked:

- `keyer-buffer/Release/Keyer-MCU-app-20261126.hex`
- `keyer-buffer/Release/Keyer-MCU-full-20261126.hex`

The deletion bulk of commit 1 is this untrack (1584 files changed, 5609 insertions, 423052 deletions).

## Debs left on disk

14 untracked Ubuntu debs were moved, not deleted and not added, to `archive/linux-old-debs/` (gitignored): `mscc_1.0.42`, `1.0.43`, `1.0.44`, `1.0.47` through `1.0.53` (no 1.0.45 or 1.0.46), `mscc-portaudio_19.8.2_amd64.deb`, and `mscc-firmware_1.0.0`, `1.0.1`, and `1.0.2` `_all.deb`.

39 Pi in-tree debs stayed on disk under `source/servers-rpi` and are ignored by `source/servers-rpi/**/*.deb`: `mscc_1.0.42` through `mscc_1.0.77` `_arm64.deb` except 1.0.69 and 1.0.70, plus `mscc-init_1.0.18_all.deb`, `mscc-portaudio_19.8.2` and `19.8.3` `_arm64.deb`, and `mscc-volume_1.0.0` and `1.0.1` `_all.deb`. `git check-ignore` matches `.gitignore` line 114 for `source/servers-rpi/mscc-deb/mscc_1.0.42_arm64.deb`.

`.gitignore` also gained `source/servers-linux/**/*.deb` and `source/servers-rpi/build/.pa-arm64/`. The old `linux/**/*.deb`, `linux-build/**/*.deb`, and `rpi/**/*.deb` lines were left so a recreated old folder stays ignored.

## Versions and living docs

Checked again after commit 1:

- `source/servers-linux/ms-sdr/source/version.h` line 11: `#define VERSION_MINOR 216`
- `source/servers-rpi/ms-sdr-linux/source/version.h` line 11: `#define VERSION_MINOR 227`
- `source/servers-linux/packaging/mscc/packaging/DEBIAN/control`: `Version: 1.0.114`
- `git diff-tree` for modified `*.c` and `*.h` between `f4fb959` and the layout commit printed nothing.

Living docs now use the new paths: `source/servers-linux/README.md`, `source/servers-linux/build/README.md`, `source/servers-rpi/README.md`, `source/servers-rpi/mscc-zero/README.md`, `archive/linux-build-stale/README.md`, `releases/ubuntu-amd64/INSTALL.md`, `releases/ubuntu-amd64/CHANGELOG.md` (the "Currently shipped" table only), `INSTALL-UBUNTU.md`, repo-root `README.md` (the Solidus row was removed because `Solidus/` does not exist), `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`, `AGENTS.md` and root `CLAUDE.md` where they give current paths, `firmware-programmers/README.md`, `firmware-programmers/debian/psoc-usb-bootload/README.md`, `docs/manuals/README.md`, the living sections of `handoff.md`, `mscc-ui/Release/avalonia/README.md`, `source/client/README.md`, `source/client/.gitignore`, and `source/servers-rpi/CLAUDE.md`.

`releases/ubuntu-amd64/INSTALL.md` names `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb`. `INSTALL-UBUNTU.md` no longer has the `mscc-init-gui_1.0.13_all.deb` apt line. `source/servers-rpi/CLAUDE.md` no longer says `installers/rpi`. Zero output there is `testing/arm64` until a Zero kit is shipped. Stable Pi kits are `releases/pi-arm64/`.

## Verify

- `git ls-files -ci --exclude-standard` printed nothing.
- `git ls-files testing` is only `testing/README.md`.
- No `bin/`, `obj/`, `publish/`, kit `.exe`, or kit `.deb` was staged.
- No tracked file over 100 MiB (5650 tracked files scanned before the commit, 0 over the limit).
- `git ls-files keyer-buffer/.ca/build` is empty. The two shipping hex files are still tracked.

## Leftover old-path mentions

Left on purpose. The search was:

```
git grep -l -I -e "linux-build/" -e "Solidus/" -e "installers/linux" -e "installers/rpi" -e "mscc-ui/Avalonia-Migration" -e "BOOTLOADER_SRC" -- ":!archive/**" ":!.mscc-coord/NOTE-FOR-*" ":!.mscc-coord/cmd-*" ":!.mscc-coord/briefs/**" ":!.mscc-coord/COMMANDS.yaml*" ":!.mscc-coord/reorg-0[123]*" ":!.mscc-coord/PROPOSAL-*"
```

Hits after commit 1, with a clean tree:

- `.gitignore` — old `linux-build/` and `Avalonia-Migration` ignore lines, left so a recreated folder stays ignored.
- `.mscc-coord/reorg-04-linux-rpi.md` — this order's text.
- `.mscc-coord/status/rpi.md` and `.mscc-coord/status/ubuntu-stew.md` — other hosts' status. Not edited.
- `AGENTS.md` — the cmd-121b paragraph, and the "Don't touch Solidus/" standing line. The canonical GitHub URL is still `w4mmp-ron/mscc-station`.
- `CLAUDE.md` — the historical `mscc-ui/Avalonia-Migration` sentence, and the GitHub blob URL that still contains `installers/rpi/INSTALL.md`. The Windows actinst example still says `installers/windows`.
- `docs/RON-2026-09-21-UI-CHANGES.md` — dated note.
- `handoff.md` — the dated "Current state (2026-10-07)" table still names `installers/linux` and `installers/rpi`. Living sections were retargeted.
- `mscc-remote-audio/REMOTE-AUDIO-PUNCHLIST.md` — historical Solidus mention.
- `mscc-ui/installer/windows/README.md` — historical `gh` example with `installers/rpi/*.deb`.
- `mscc-ui/windows-work-tree/PHASE-A-WINDOWS-SERVER-RECONCILE.md`
- `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md` — dated note.
- `source/servers-linux/build/build-servers-deb.sh` — the intended `BOOTLOADER_SRC` line (`firmware-programmers/debian/psoc-usb-bootload`).
- `source/servers-linux/packaging/firmware/README.md` and `source/servers-linux/packaging/portaudio/README.md` — inner packaging READMEs, not mass-rewritten.
- `source/servers-rpi/CLAUDE-history.md` — not rewritten.
- `source/servers-rpi/PI-LOCAL-WSJTX-2026-09-16.md` — dated note.
- `source/servers-rpi/mscc-deb/BUILD-SERVERS-ON-PI.md`, `INSTALL-FOR-PI.md`, and `README.md` — Pi how-tos, not mass-rewritten.

`source/client/README.md` still has the heading `Avalonia-Migration — Linux MSCC UI`. That heading does not match the path `mscc-ui/Avalonia-Migration`, so it is not in the list above. `firmware-programmers/rpi/` folder names were left. They are the programmer tree, not `source/servers-rpi`.

## Commits

- Layout: `5b8358f4fcb37740de607d5127b01f04b37cc5cb` — `Reorg 04: Linux and Pi servers to source/`
- Report: this commit — `Reorg 04: report`

## Skipped

No STOP.

Not run: `build-servers-deb.sh`, `build-portaudio-deb.sh`, `build-firmware-deb.sh`, `install-local.sh`, the owned `build-deb.sh`, Pi `build-deb.sh`, `build-deb-from-windows.sh`, `make-zero-deb.sh`, `cross-arm64.sh`, `dpkg-deb`, `make`, `dotnet`, servers, any `.exe`, Connect, and `Initialize.bat`. No kit was written into `releases/` or into a path named `installers/`.

Later work, not this order: a firmware-only utilities kit, and bringing Ubuntu ms-sdr 3.216 up to the Pi 3.227 two-meter SWR work.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, `Initialize.bat`, `make`, or a `.deb` build
- [x] Did not change `version.h` or program source logic (Ubuntu still 3.216, Pi still 3.227)
- [x] `git mv` of the Ubuntu trees into `source/servers-linux/` with the short names
- [x] Ubuntu packager is an owned copy at `source/servers-linux/packaging/mscc/`; the Ubuntu script does not wrap the Pi tree
- [x] Bootloader path is `firmware-programmers/debian/psoc-usb-bootload`; PSoC/keyer firmware comes from the canonical trees, not the WPF payload
- [x] Build script output is `testing/amd64/` or `testing/arm64/`, not `releases/` or `installers/`
- [x] `$Repo` is the repo root in every kept build script
- [x] `git mv rpi source/servers-rpi` (inner names kept); `cross-arm64.sh` retargeted there
- [x] Stale UI scripts and `drop-installers.sh` are in `archive/linux-build-stale/` (not deleted)
- [x] `portaudio-install/` is `archive/portaudio-install/`
- [x] `keyer-buffer/.ca/build/` untracked and ignored; shipping hex still tracked
- [x] Order-2 leftovers fixed (Ubuntu INSTALL versions, Init GUI line, `installers/rpi` in CLAUDE.md)
- [x] Living docs updated; historical notes left alone
- [x] `git ls-files -ci --exclude-standard` is empty
- [x] No kit binaries committed; no tracked file over 100 MiB
- [x] Commit 1: `Reorg 04: Linux and Pi servers to source/`
- [x] Commit 2: `Reorg 04: report`
- [x] Chat reply is only the report hash and `.mscc-coord/reorg-04-report.md`
