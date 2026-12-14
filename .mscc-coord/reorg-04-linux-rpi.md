# reorg-04: Linux and Pi servers to source/

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order puts all Ubuntu server work in one folder, and puts the Pi
tree in a second folder that is *your* source, not a reference copy.

- Ubuntu servers, PortAudio, packaging, and the build scripts live under
  `source/servers-linux/`. The official Ubuntu packager no longer wraps
  a script inside the Pi tree and no longer copies firmware from the WPF
  installer payload. The missing Solidus bootloader path is replaced with
  the one in `firmware-programmers/debian/`.
- Today's `rpi/` folder becomes `source/servers-rpi/`. You will edit this.
  Ron's Pi 2W / Orange Pi experiments stay in *his* repo until a project
  is finished and you decide to support it here.
- Ubuntu ms-sdr stays at version 3.216 and Pi ms-sdr stays at 3.227. That
  drift is later work, not this order. A firmware-only utilities kit is
  also later.
- Shack cannot build `.deb` files. This order is a move and path fix
  only. Real package builds happen later on stew-HP and on the Pi.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not** run servers, any `.exe`, Connect, `Initialize.bat`,
  `dpkg-deb`, `make`, or the package build scripts (no real `.deb` build
  on Shack).
- **Do not push. Do not pull, merge, or rebase.**
- **Do not change program source logic** and **do not bump versions.**
  Leave `version.h` alone (Ubuntu 3.216, Pi 3.227). Do not edit `.c`
  or `.h` files except a comment that only names a moved path, and only
  if you must. Shell and packaging path fixes are required.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb` files,
  or anything under `testing/` except `testing/README.md`.
- **Do not delete** leftover `.deb` or firmware binaries from disk; move
  them aside if a folder would otherwise be left behind, and keep them
  untracked.
- If a log or doc you edit contains a radio IP, mask it (LF ends in .96,
  HF ends in .99).
- Use PowerShell. Do not use `&&` between commands; use `;`. This Git
  has no `git rm -z --stdin`; use `--pathspec-from-file=- --pathspec-file-nul`
  if you must untrack a list.
- If a STOP below is hit, stop, write what you found, and do not commit
  a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `f4fb959`
   (`Reorg 03: report`), plus this brief and the updated proposal if they
   are still untracked or modified. Record `git log -3 --oneline` and
   `git branch -vv` in the report. **STOP** if HEAD is not `f4fb959` (or
   a later commit Stew has already accepted), or if the tree has unexpected
   dirty files. Untracked `.mscc-coord/reorg-04-linux-rpi.md` and a
   modified proposal are expected; add them in the first commit of this
   order.
4. Confirm these exist (read only). **STOP** if any is missing:
   - `linux\ms-sdr-linux\source\version.h` with `VERSION_MINOR 216`
   - `rpi\ms-sdr-linux\source\version.h` with `VERSION_MINOR 227`
   - `linux-build\build-mscc-deb-amd64.sh`, `build-mscc-portaudio-amd64.sh`,
     `build-mscc-firmware-deb.sh`, `mscc-linux.sh`
   - `firmware-programmers\debian\psoc-usb-bootload\`
   - `factory\`, `portaudio\`, `radio-psoc-firmware\`, `keyer-buffer\Release\`
   - `rpi\mscc-deb\build-deb.sh` and `rpi\mscc-deb\packaging\DEBIAN\control`

## Decisions already made (do not reopen)

1. `rpi/` is Stew's working Pi source at `source/servers-rpi/`, not a
   reference copy. Do not merge it into `source/servers-linux/`.
2. Ubuntu packaging must stand alone: it must not wrap a packager that
   lives under the Pi tree. How: see step 3 (an owned copy under
   `source/servers-linux/packaging/mscc/`).
3. Do not bump Ubuntu 3.216 or Pi 3.227 in this order. Porting the
   two-meter SWR work from Pi 3.227 into Ubuntu is later.
4. Shack verification is path and grep checks only. No package build
   and no install on Shack.

## Steps

### 1. Untrack MPLAB leftovers in `keyer-buffer/.ca/build/`

These are compiler leftovers, not shipping firmware. Count them, then
`git rm --cached` every tracked file under `keyer-buffer/.ca/build/`.
Leave the files on disk. Do not delete them.

Add to `.gitignore`:

```
# MPLAB leftovers (shipping keyer hex stays in keyer-buffer/Release/)
keyer-buffer/.ca/build/
```

Do not untrack `keyer-buffer/Release/*.hex`. Record the file count in
the report (the earlier review of `/build/` paths was 145; a later
count of this exact folder may differ — use the number you see).

### 2. `git mv` Ubuntu into `source/servers-linux/`

`source/` already exists. Create `source/servers-linux/` (and
`packaging/`, `build/` as needed). Use `git mv` so history is kept.
Rename the inner trees to the short names below. Do not split or merge
program source.

| Today | New path |
|---|---|
| `linux/ms-sdr-linux/` | `source/servers-linux/ms-sdr/` |
| `linux/SDRcore-recv-linux/` | `source/servers-linux/recv/` |
| `linux/SDRcore-trans-linux/` | `source/servers-linux/trans/` |
| `linux/mscc-init-linux/` | `source/servers-linux/mscc-init/` |
| `linux/mscc-init-files-linux/` | `source/servers-linux/init-files/` |
| `linux/helpers/` | `source/servers-linux/helpers/` |
| `linux/udev/` | `source/servers-linux/udev/` |
| `linux/tty0tty-master/` | `source/servers-linux/tty0tty/` |
| `portaudio/` (repo-root vendored source) | `source/servers-linux/portaudio/` |
| `linux/mscc-portaudio/packaging/` | `source/servers-linux/packaging/portaudio/` |
| `linux/mscc-firmware-deb/packaging/` | `source/servers-linux/packaging/firmware/` |
| `linux-build/build-mscc-deb-amd64.sh` | `source/servers-linux/build/build-servers-deb.sh` |
| `linux-build/build-mscc-portaudio-amd64.sh` | `source/servers-linux/build/build-portaudio-deb.sh` |
| `linux-build/build-mscc-firmware-deb.sh` | `source/servers-linux/build/build-firmware-deb.sh` |
| `linux-build/mscc-linux.sh` | `source/servers-linux/build/install-local.sh` |
| `linux-build/desktop/*.desktop.in` (the four server ones: start/stop/status/bootloader) | `source/servers-linux/build/desktop/` |
| `linux/README.md` | start of `source/servers-linux/README.md` (rewrite for the new layout) |
| `linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md` | `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md` |

**Old `linux/mscc-deb/` (Version 1.0.53) is not the official packager.**
`git mv` its tracked `packaging/` and README to
`archive/linux-mscc-deb-1.0.53/`. Any leftover untracked `.deb` files
under `linux/mscc-deb/`, `linux/mscc-portaudio/`, or
`linux/mscc-firmware-deb/` stay untracked: move them on disk into
`archive/linux-old-debs/` (add `archive/linux-old-debs/` to `.gitignore`
if needed). Do not `git add` those `.deb` files and do not delete them.

`linux-build/README.md` can be folded into `source/servers-linux/README.md`
or `git mv`'d next to the build scripts, then updated.

After the moves, remove empty leftover `linux/` and `linux-build/`
folders (except you still have the stale scripts to archive in step 5).

### 3. Ubuntu packaging stands alone (owned copy, not the Pi tree)

Do **not** point `build-servers-deb.sh` at `source/servers-rpi/mscc-deb`.
That would still wrap a packager that lives in the Pi tree.

**Do this:** after `rpi/` has been moved (step 4), or from `rpi/mscc-deb`
before the move if that is simpler, **copy** the tracked packager files
(`build-deb.sh` and the `packaging/` tree) into
`source/servers-linux/packaging/mscc/`. `git add` that copy. Ubuntu
now owns it. Later Pi packager edits do not change the Ubuntu kit until
you choose to copy them over.

Then change `build-servers-deb.sh` so that:

- `$Repo` is the **repo root** (the folder that contains `.git` and
  `factory/`). Walk upward. Do not use `$HERE/..` — the script now
  lives at `source/servers-linux/build/`.
- It compiles `ms-sdr`, `recv`, and `trans` from
  `source/servers-linux/`, in a stage copy, without bumping `version.h`.
- `BOOTLOADER_SRC` is
  `$Repo/firmware-programmers/debian/psoc-usb-bootload`
  (Solidus is gone; `firmware-programmers/` stays at the repo root in
  this order).
- PortAudio is built from `source/servers-linux/portaudio/` with
  `build-portaudio-deb.sh`.
- Helper scripts come from `source/servers-linux/helpers/`
  (`mscc.sh`, `mscc-status-report`), **not** from `rpi/mscc-binaries`.
- Packaging templates and `build-deb.sh` come from
  `source/servers-linux/packaging/mscc/`. You may keep the current
  "copy the packager and apply the amd64 substitutions" method, but
  the source of that packager must be the owned copy, not the Pi tree.
  After this change, `build-servers-deb.sh` must not reference
  `rpi/` or `source/servers-rpi/`.
- Firmware for the servers kit is **not** copied from
  `mscc-ui/installer/windows/payload`. Build a payload-shaped folder
  in the work directory from the canonical trees, then point the
  packager at that:
  - `PSoC Firmware\<product>\` shipping `.hex` / `.cyacd` from the
    `release` or `Release` folders under `$Repo/radio-psoc-firmware/`,
    using the same product names as order 3
    (Geminus-legacy 5.154, Geminus-MKII 2.156, Proficio-legacy 1.237,
    Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237,
    Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246)
  - `Keyer Firmware\` from `$Repo/keyer-buffer/Release/`
    (`Keyer-MCU-app-20261126.hex`, `Keyer-MCU-full-20261126.hex`) plus
    the flash tools the packager already expects, taken from
    `firmware-programmers/` if they live there
  - `Black Pill Firmware\` may still be copied from
    `$Repo/mscc-ui/installer/windows/payload/Black Pill Firmware`
    **in this order only** (that tree has not been moved yet)
- If the current script rewrites `.hex` / `.cyacd` to CRLF, keep that.
- Package **Version** stays whatever is already in the owned control
  file (today the Pi control is 1.0.114; do not bump it). Do not invent
  a new number. Note in the report that the last kit on disk in
  `releases/ubuntu-amd64/` is still `mscc_1.0.102_amd64.deb`.
- `OUT_DIR` is `testing/amd64/` (already gitignored). Do not write
  kits into `releases/` or into any path named `installers/`.

Update `build-portaudio-deb.sh` and `build-firmware-deb.sh` the same
way: `$Repo` is the repo root, PortAudio source is
`source/servers-linux/portaudio/`, firmware packaging is
`source/servers-linux/packaging/firmware/`, `FW_ROOT` is
`$Repo/radio-psoc-firmware` (still at the repo root this order),
output is `testing/amd64/`. Remove any copy into `installers/linux`
or `installers/rpi`.

Update `install-local.sh` so `$LINUX` / firmware-programmers paths
match the new layout. It still installs into `$HOME/mscc` for a later
Ubuntu machine; do not run it on Shack.

Write `source/servers-linux/README.md` in plain language: what lives
here, which script builds which package, that test kits go to
`testing/amd64/`, that official kits are copied to
`releases/ubuntu-amd64/` only when stable, that Shack does not build
debs, and that Ubuntu ms-sdr is 3.216 (Pi is 3.227, later work).

### 4. `git mv` the Pi tree to `source/servers-rpi/`

```
git mv rpi source/servers-rpi
```

Keep the **inner** folder names (`ms-sdr-linux`, `mscc-deb`,
`mscc-binaries`, `mscc-zero`, and the rest). Do not rename them to the
Ubuntu short names. Do not fold this tree into `source/servers-linux/`.

There is no leftover `installers/rpi/` folder (those docs already live
in `releases/pi-arm64/`). Nothing else to move from an old installers
path.

`linux-build/cross-arm64.sh` is a Pi cross-build tool. `git mv` it to
`source/servers-rpi/build/cross-arm64.sh` and retarget every `rpi/`,
`ROOT=$HERE/..`, and `installers/` path to `source/servers-rpi/` and
`$Repo`. It must compile Pi sources, not Ubuntu sources. Do not run it
on Shack.

Retarget any remaining scripts *inside* `source/servers-rpi/` that
assume they live at repo-root `rpi/` (packager output to
`installers/rpi` should become `testing/arm64/`, not `releases/`).
Do not change `.c` / `.h` logic or `version.h`.

Add a short `source/servers-rpi/README.md`: this is Stew's Pi source;
he will edit it; Ron's Pi 2W / Orange Pi work is pulled over only when
finished and Stew decides; current ms-sdr is 3.227; test kits go to
`testing/arm64/`.

### 5. Retire stale scripts and `portaudio-install/`

`git mv` these to `archive/linux-build-stale/` (do **not** delete):

- `linux-build/mscc-ui-x64.sh`
- `linux-build/mscc-ui-arm64.sh`
- `linux-build/build-mscc-ui-deb-amd64.sh`
- `linux-build/build-mscc-ui-deb-arm64.sh`
- `linux-build/run-avalonia.sh`
- `linux-build/drop-installers.sh` (the whole script, including the
  fallback lines that still look for `Avalonia-Migration` and
  `installers/`)
- `linux-build/desktop/mscc-ui.desktop.in` if it is still there

Write a short `archive/linux-build-stale/README.md`: these scripts
pointed at the old Avalonia-Migration tree or copied kits into git;
the current client packager is `source/client/build/`; they are kept
only as history.

```
git mv portaudio-install archive/portaudio-install
```

That prebuilt prefix is not used by the current package build. Leave
the tracked files tracked under `archive/`. Do not delete the
libraries.

Remove empty `linux/`, `linux-build/`, `portaudio/`, and `rpi/`
folders when they have nothing left.

### 6. Fix order-2 leftovers and living docs

Update these living docs (plain definite wording, no invented kit
numbers):

- `releases/ubuntu-amd64/INSTALL.md`: the commands and sentences must
  name the files that are actually in that folder today:
  `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb`. Remove
  `mscc_1.0.112_amd64.deb` and `mscc-avalonia_1.8.0-1_amd64.deb`.
- `INSTALL-UBUNTU.md` line 123: there is no
  `mscc-init-gui_1.0.13_all.deb` in `releases/ubuntu-amd64/`. Remove
  that `apt-get` line. The current `mscc` servers kit already replaces
  the old `mscc-init-gui` package (see the Ubuntu install notes). Also
  retarget `linux/tty0tty-master` and `linux/udev` in that same section
  to `source/servers-linux/tty0tty` and `source/servers-linux/udev`,
  and change "run from the mscc-station clone" to this repo.
- `source/servers-rpi/CLAUDE.md` (after the move; today's
  `rpi/CLAUDE.md` lines 27, 30, and 35): replace `installers/rpi/` with
  `releases/pi-arm64/` (the Zero kit path becomes
  `releases/pi-arm64/zero/` or "testing/arm64 until a Zero kit is
  shipped" if that folder does not exist). Update other *living* `rpi/`
  path mentions in that file to `source/servers-rpi/`. Do **not**
  rewrite `CLAUDE-history.md`.

Also update living docs that still say `linux/`, `linux-build/`,
`portaudio/` at the repo root, or `installers/linux`: repo-root
`README.md`, `INSTALL-UBUNTU.md` more generally, `releases/ubuntu-amd64/`
docs if needed, `linux-build/README.md` if it remains as a living file,
`.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`, and `AGENTS.md` / `CLAUDE.md`
only where they give current paths (not historical command logs).

Search (after the moves):

```
git grep -n -I -e "linux-build/" -e "Solidus/" -e "installers/linux" -e "installers/rpi" -e "mscc-ui/Avalonia-Migration" -e "BOOTLOADER_SRC" -- ":!archive/**" ":!.mscc-coord/NOTE-FOR-*" ":!.mscc-coord/cmd-*" ":!.mscc-coord/briefs/**" ":!.mscc-coord/COMMANDS.yaml*" ":!.mscc-coord/reorg-0[123]*" ":!.mscc-coord/PROPOSAL-*"
```

**Do not rewrite** historical briefs. List leftover old-path mentions
in the report. A later mention of `linux/ms-sdr-linux` inside
`archive/` is expected.

### 7. Verify (no build, no install)

Do not run the packagers, `dotnet`, `make`, `dpkg-deb`, or any install.
On Shack, verify by paths and grep only:

- [ ] `git ls-files -ci --exclude-standard` prints nothing
- [ ] `linux/`, `linux-build/`, repo-root `portaudio/`, repo-root `rpi/`,
      and repo-root `portaudio-install/` are gone (or only untracked
      leftovers you already moved aside)
- [ ] Tracked Ubuntu tree is `source/servers-linux/` with the short
      names and `packaging/mscc/`, `packaging/portaudio/`,
      `packaging/firmware/`, `build/`
- [ ] Tracked Pi tree is `source/servers-rpi/` (inner names unchanged)
- [ ] `source/servers-linux/ms-sdr/source/version.h` is still 3.216
- [ ] `source/servers-rpi/ms-sdr-linux/source/version.h` is still 3.227
- [ ] `build-servers-deb.sh` has no `Solidus`, no
      `mscc-ui/installer/windows/payload` as the PSoC/keyer source, no
      `installers/linux`, and no `source/servers-rpi/mscc-deb` (or
      `rpi/mscc-deb`) wrap
- [ ] `BOOTLOADER_SRC` points at
      `firmware-programmers/debian/psoc-usb-bootload`
- [ ] Every kept build script computes the repo root correctly (not
      `$HERE/..`)
- [ ] Stale UI scripts and `drop-installers.sh` are under
      `archive/linux-build-stale/`; `portaudio-install` is under
      `archive/portaudio-install/`
- [ ] `keyer-buffer/.ca/build/` is not tracked; `keyer-buffer/Release/*.hex` still is
- [ ] `releases/ubuntu-amd64/INSTALL.md` names 1.0.102 and 1.7.08
- [ ] `INSTALL-UBUNTU.md` no longer mentions `mscc-init-gui_1.0.13_all.deb`
- [ ] No `installers/rpi` remains in `source/servers-rpi/CLAUDE.md`
- [ ] No kit `.deb` or `.exe` is staged; `testing/` has no new tracked
      files other than `testing/README.md`
- [ ] No tracked file is larger than 100 MiB
- [ ] If `bash` is available (Git Bash is fine), `bash -n` the kept
      `.sh` scripts (syntax only)

### 8. Commits (no push)

```
git commit -m "Reorg 04: Linux and Pi servers to source/"
```

Include the moves, the owned Ubuntu packager copy, script path fixes,
`.gitignore`, living-doc edits, this brief, and the updated proposal.
Do not push. Record the hash.

Then write `.mscc-coord/reorg-04-report.md` with: pre-check, what
moved, how the owned packaging copy was made, the keyer untrack
count, confirmation you did not bump versions or run a package build,
confirmation you did not touch `mscc-station` / `C:\mscc-net9` /
`C:\mscc-avalonia` / `%LocalAppData%`, leftover old-path mentions,
both commit hashes, and anything skipped. Then:

```
git add .mscc-coord/reorg-04-report.md
git commit -m "Reorg 04: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-04-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, `Initialize.bat`, `make`, or a `.deb` build
- [ ] Did not change `version.h` or program source logic (Ubuntu still 3.216, Pi still 3.227)
- [ ] `git mv` of the Ubuntu trees into `source/servers-linux/` with the short names
- [ ] Ubuntu packager is an owned copy at `source/servers-linux/packaging/mscc/`; the Ubuntu script does not wrap the Pi tree
- [ ] Bootloader path is `firmware-programmers/debian/psoc-usb-bootload`; PSoC/keyer firmware comes from the canonical trees, not the WPF payload
- [ ] Build script output is `testing/amd64/` or `testing/arm64/`, not `releases/` or `installers/`
- [ ] `$Repo` is the repo root in every kept build script
- [ ] `git mv rpi source/servers-rpi` (inner names kept); `cross-arm64.sh` retargeted there
- [ ] Stale UI scripts and `drop-installers.sh` are in `archive/linux-build-stale/` (not deleted)
- [ ] `portaudio-install/` is `archive/portaudio-install/`
- [ ] `keyer-buffer/.ca/build/` untracked and ignored; shipping hex still tracked
- [ ] Order-2 leftovers fixed (Ubuntu INSTALL versions, Init GUI line, `installers/rpi` in CLAUDE.md)
- [ ] Living docs updated; historical notes left alone
- [ ] `git ls-files -ci --exclude-standard` is empty
- [ ] No kit binaries committed; no tracked file over 100 MiB
- [ ] Commit 1: `Reorg 04: Linux and Pi servers to source/`
- [ ] Commit 2: `Reorg 04: report`
- [ ] Chat reply is only the report hash and `.mscc-coord/reorg-04-report.md`