# Raspberry Pi debs for kit R12-02-0

**Repo:** `/home/pi/src/multus-mscc` on the **Raspberry Pi** only
(Debian 13 trixie, aarch64, user `pi`). Stew's repo
(`N8VET/multus-mscc`). `source/servers-rpi/` is Stew's own tree now,
not Ron's. Do not touch Ron's clone `~/src/mscc-station`.

## What this does for you

This order builds, on the Pi itself, the two Raspberry Pi packages for
kit **R12-02-0**, installs them on this Pi, checks the installed
versions, and puts the finished `.deb` files in `releases/pi-arm64/`.

- Servers package **mscc 1.0.116** (arm64): ms-sdr **3.227**, recv
  **3.160**, trans **3.167**. This is the first Pi servers package in
  the new repo. The two-meter SWR support (`SWR_METER_IP_HF`,
  `SWR_METER_IP_LF`, `SWR_METER_TO_GUI`) is in ms-sdr 3.227.
- Client package **mscc-avalonia 1.8.0-2** (arm64). The app version
  stays **1.8.0**. This Pi has never run the new Avalonia client; it
  has the old **1.7.04** installed.
- Build installs both with `pkexec apt install` (a GUI password prompt
  on the Pi desktop, for Stew) and reads the installed versions.
- Finished debs go in `releases/pi-arm64/`. `testing/` is only for
  Windows test installers (NAS). The build scripts may still write a
  scratch copy under `testing/arm64/`; leave those script output paths
  alone and copy the finished debs from there.

Do not start a radio session. Do not Connect. Do not start the servers
in this order. Stew runs the smoke tests himself from the checklist at
the end.

## STOP notes (read first)

- Work on the **Pi only**, in `/home/pi/src/multus-mscc`.
- **Never touch** `~/src/mscc-station`, any other tree under `~/src`,
  or Windows live folders. Do not delete the old `~/mscc` or
  `~/mscc-avalonia` folders; the installer replaces `~/mscc`
  binaries itself, and `~/mscc-avalonia` is an old manual copy that
  stays on disk.
- **The one allowed pull:** Stew approves exactly one `git pull
  --ff-only` at the start of this order (Pre-check 3), and only if
  the Pi clone is behind `origin/main`. The Pi has no local commits.
  **No other pull. No merge. No rebase. Do not push.** If the pull is
  not a fast-forward, **STOP**.
- **Do not bump program versions.** Avalonia app stays **1.8.0**
  (`<Version>` in the `.csproj` does not change). Pi ms-sdr stays
  **3.227**, recv **3.160**, trans **3.167**. Windows stays 3.219,
  Ubuntu stays 3.216. The kit stays **R12-02-0**. Do not run `make
  bump-version` or any step that increments `version.h` or an
  `extern.h` minor.
- **Never commit** `bin/`, `obj/`, `publish/`, `_build/`,
  `testing/**` (except `testing/README.md`), any `.deb` / `.exe` kit
  file (including the new files in `releases/pi-arm64/`), or the
  rebuilt ELF files in `source/servers-rpi/mscc-binaries/`
  (see step 4: restore them after packaging).
- **No new protocol commands.** No logic changes in program source.
  The only source-tree edits allowed are the two packaging-script
  edits named in steps 2 and 4, and the Debian `Version:` line in
  step 1.
- Mask IPs: 192.168.x.x may stay visible. Every other real IP is
  written `x.x.x.NNN`. 127.0.0.1, ::1, and 0.0.0.0 may stay.
- Only user-level installs besides the two `pkexec apt install`
  prompts. Do not use `sudo` or `apt` for anything else (no
  `apt upgrade`, no repo changes). PowerShell is installed from a
  tarball into the home folder (step 1), not with apt.
- **Do not retarget** the client from net9.0 to net10. The Pi has
  .NET SDK 9 already.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.

## Package versions (already decided)

| Package | Field | From | To | Why |
|---|---|---|---|---|
| `mscc` | `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` `Version:` | 1.0.114 | **1.0.116** | The Pi has **1.0.100** installed, so any higher number upgrades it. 1.0.114 is the number Ron already published for the Pi (R12-01-1). 1.0.115 is the Ubuntu number in R12-02-0. The Pi servers are a different build (ms-sdr 3.227, not 3.216), so the Pi gets its own unused number above both: **1.0.116**. Apt on a Pi that has 1.0.114 or 1.0.100 upgrades to it. |
| `mscc-avalonia` | `source/client/packaging/mscc-avalonia/DEBIAN/control` `Version:` | already **1.8.0-2** (committed in the Ubuntu order) | **1.8.0-2** (no edit) | Same package number as Ubuntu. The Pi has 1.7.04 installed, so 1.8.0-2 is an upgrade. |

Leave `Architecture: arm64` in both control files. Both are already
arm64 for the Pi. Do not touch the Pi Zero package (`+zero1`); it is
not built in this order.

## Pre-check

1. `cd /home/pi/src/multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`.
   **STOP** if it is not.
3. Run `git fetch origin`, then `git log -3 --oneline` and
   `git status`. At inspect (2026-12-02, evening ET) HEAD was
   **`0ecc38c`** (`Ubuntu R12-02-0: report`), equal to `origin/main`,
   so the Pi was already up to date. If HEAD is behind
   `origin/main`, run **`git pull --ff-only`** (the one allowed
   pull) and record the old and new hash. If HEAD already equals
   `origin/main`, do not pull; write "pull not needed" in the report.
   **STOP** if the tree has unexpected dirty files. This brief is
   untracked; add it in the first commit of this order.
4. Confirm these exist. **STOP** if any is missing:
   - `source/servers-rpi/mscc-deb/build-deb.sh`
   - `source/servers-rpi/mscc-portaudio/build-deb.sh`
   - `source/servers-linux/portaudio/configure`
   - `source/servers-rpi/ms-sdr-linux/Makefile`,
     `source/servers-rpi/SDRcore-recv-linux/Makefile`,
     `source/servers-rpi/SDRcore-trans-linux/Makefile`
   - `source/servers-rpi/mscc-binaries/mscc.sh`,
     `mscc-init`, `psoc-bootloader`, `audio-setup`,
     `mscc-status-report` (tracked files; they stay as they are)
   - `source/client/build/build-mscc-avalonia-deb.ps1`
   - `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
5. Confirm versions in source (record them): ms-sdr
   `source/servers-rpi/ms-sdr-linux/source/version.h` minor **227**;
   recv `source/servers-rpi/SDRcore-recv-linux/sources/extern.h`
   minor **160**; trans
   `source/servers-rpi/SDRcore-trans-linux/sources/extern.h` minor
   **167**. **STOP** if any differs (Stew decides).
6. Confirm tools: `gcc`, `g++`, `make`, `dpkg-deb`, `readelf`,
   `python3`, `pkexec`, `pkg-config`. Confirm build libraries:
   `dpkg -s libpulse-dev libasound2-dev libusb-1.0-0-dev
   libhidapi-libusb0` (all present at inspect; **STOP** and report
   the missing name if one is gone; do not apt install it).
7. .NET: `~/.dotnet/dotnet` is **SDK 9.0.318** (runtimes 9.0.18 and
   9.0.20). Use it:
   `export DOTNET_ROOT=$HOME/.dotnet; export PATH=$HOME/.dotnet:$HOME/.local/bin:$PATH; export DOTNET_CLI_TELEMETRY_OPTOUT=1`
   `dotnet --list-sdks` must show a 9.0.x SDK. The NuGet cache
   already holds the `linux-arm64` runtime packs and Avalonia 11
   packages, and `api.nuget.org` was reachable at inspect.
8. Record the currently installed packages: `dpkg -l | grep -i -E
   'mscc|portaudio'`. At inspect: `mscc 1.0.100`,
   `mscc-avalonia 1.7.04`, `libportaudio2 19.6.0` (distro),
   `mscc-portaudio 19.8.3` and `mscc-ui 0.6.71` both in state `rc`
   (removed, config only). The MSCC PortAudio library is at
   `/usr/local/lib/libportaudio.so.2` (from `mscc 1.0.100`).
9. Disk and memory at inspect: 27 GB free, 3.9 GB RAM, 2 GB zram,
   4 cores. The self-contained .NET publish takes a few minutes. If
   it is killed for memory, **STOP** (see the fallback at the end).
10. Back up the user settings once, outside the repo:
    `mkdir -p ~/r12-02-0-backup && cp -a ~/.local/mscc ~/r12-02-0-backup/local-mscc && cp -a ~/.config/MSCC-Avalonia ~/r12-02-0-backup/config-MSCC-Avalonia`
    Do not delete the backup.

## Steps

### 1. Bump the servers Debian Version and install PowerShell

1. Edit `source/servers-rpi/mscc-deb/packaging/DEBIAN/control`:
   `Version: 1.0.114` becomes `Version: 1.0.116`. Nothing else in
   that file changes. Do not change the client control file.
2. The client packager is a PowerShell script and the Pi has no
   `pwsh`. Install PowerShell into the home folder (no apt, no
   root): download the **linux-arm64** tarball of the latest stable
   PowerShell 7 release from
   `https://github.com/PowerShell/PowerShell/releases` (at inspect:
   `v7.7.0`, `powershell-7.7.0-linux-arm64.tar.gz`, 72 MB; `gh
   release download -R PowerShell/PowerShell` or `curl -L` both
   work). Unpack to `~/.local/share/powershell/<version>/`,
   `chmod +x pwsh`, and link it:
   `mkdir -p ~/.local/bin && ln -sf ~/.local/share/powershell/<version>/pwsh ~/.local/bin/pwsh`
   `libicu76` is already installed. Check
   `pwsh -NoProfile -Command '1+1'` prints `2`. **STOP** if it does
   not run (see the fallback at the end). Record the pwsh version.
   Nothing from this download goes in the repo.

### 2. PortAudio payload for the servers package

Why: `mscc-deb/build-deb.sh` packs the MSCC PortAudio (Pulse + ALSA,
installed to `/usr/local`) inside `mscc`. It expects
`source/servers-rpi/mscc-portaudio/mscc-portaudio_19.8.3_arm64.deb`.
That file is gitignored and not in this clone, and
`mscc-portaudio/build-deb.sh` looks for a missing sibling folder
`source/servers-rpi/portaudio/`. The PortAudio source that is in the
repo is `source/servers-linux/portaudio/` (the same tree Ubuntu
builds). A separate PortAudio package is **not** needed to install:
`mscc 1.0.116` carries the library, and `mscc-portaudio` is already
folded into `mscc` (since 1.0.79). The `mscc-portaudio_*.deb` is
only an intermediate file for the packager.

**Script edit A (minimal, say so in the report):** in
`source/servers-rpi/mscc-portaudio/build-deb.sh`, change the
"no libportaudio under `$PA_ROOT`" branch (the `else` that prints
"Build PortAudio on the Pi first" and exits) so that it builds from
`source/servers-linux/portaudio/` instead. Do exactly what
`source/servers-linux/build/build-portaudio-deb.sh` already does:
in a temp build directory, run
`bash <repo>/source/servers-linux/portaudio/configure --prefix=/usr/local --with-alsa --with-pulseaudio --without-jack --enable-shared --disable-static`,
then `mkdir -p qa examples bin lib test`,
`make -j"$(nproc)" lib/libportaudio.la`,
`make DESTDIR=<tmp>/destdir install`, and point `LIB_SRC`,
`INC_SRC`, `PC_SRC` at `<tmp>/destdir/usr/local/lib`,
`.../include`, `.../lib/pkgconfig/portaudio-2.0.pc`. Keep the
AArch64 check, the Pulse/ALSA string check, the output name
`mscc-portaudio_19.8.3_arm64.deb` in `mscc-portaudio/`, and the
control `Version: 19.8.3`. Keep the old branches (an existing
`$PORTAUDIO_ROOT` or `PORTAUDIO_INSTALL` still wins). Do not edit
the PortAudio source. Do not run `make install` without `DESTDIR`.
Nothing is installed to the system in this step.

Run `source/servers-rpi/mscc-portaudio/build-deb.sh`. It must end
with `arch: AArch64 OK` and Pulse and ALSA counts of 1 or more. The
`.deb` it writes is ignored by git (`source/servers-rpi/**/*.deb`);
do not commit it. **STOP** if configure reports no Pulse or no ALSA.

### 3. Build the three servers (scratch folder, nothing installed)

1. `mscc stop` first is **not** needed (servers were stopped at
   inspect). Do not start them.
2. Extract the PortAudio deb you just built to a scratch prefix:
   `mkdir -p ~/mscc-arm64-build/pa && dpkg-deb -x source/servers-rpi/mscc-portaudio/mscc-portaudio_19.8.3_arm64.deb ~/mscc-arm64-build/pa`
3. Build into a scratch `BINDIR`, never into `~/mscc` and never into
   the repo. Link against the fresh PortAudio headers and library,
   but keep the run-time path `/usr/local/lib` (this is how the
   Makefiles are set up: `PORTAUDIO_PREFIX` and `PORTAUDIO_RPATH`):
   ```
   export BINDIR=$HOME/mscc-arm64-build/bin
   P=$HOME/mscc-arm64-build/pa/usr/local
   make -C source/servers-rpi/SDRcore-recv-linux clean
   make -C source/servers-rpi/SDRcore-recv-linux -j4 BINDIR=$BINDIR PORTAUDIO_PREFIX=$P PORTAUDIO_RPATH=/usr/local/lib
   make -C source/servers-rpi/SDRcore-trans-linux clean
   make -C source/servers-rpi/SDRcore-trans-linux -j4 BINDIR=$BINDIR PORTAUDIO_PREFIX=$P PORTAUDIO_RPATH=/usr/local/lib
   make -C source/servers-rpi/ms-sdr-linux clean
   make -C source/servers-rpi/ms-sdr-linux -j4 BINDIR=$BINDIR
   ```
   Use `make` only (target `all`). **Never** run `make
   bump-version`. If the trans or ms-sdr Makefile does not accept
   `PORTAUDIO_PREFIX`, drop it for that one; do not edit a Makefile.
   Build must not leave object files tracked: check `git status`
   afterwards.
4. Prove the binaries before packaging:
   - `readelf -h $BINDIR/ms-sdr | grep Machine` says AArch64 (same
     for recv and trans).
   - `strings $BINDIR/ms-sdr | grep MSCC-VERSION` gives
     `MSCC-VERSION ms-sdr 3.227`.
     `strings $BINDIR/sdrcore-recv | grep MSCC-VERSION` gives
     `... 3.160`, and trans gives `... 3.167`. **STOP** if any
     differs.
   - `strings $BINDIR/ms-sdr | grep SWR_METER_IP_HF` finds the
     two-meter key (also `SWR_METER_IP_LF`).
   - `readelf -d $BINDIR/sdrcore-recv | grep -i -E 'rpath|runpath'`
     shows `/usr/local/lib`.
5. Record the sizes and sha256 of the three files in the report.

### 4. Build the servers deb

1. Copy the three new ELF files over the old ones in
   `source/servers-rpi/mscc-binaries/` (`ms-sdr`, `sdrcore-recv`,
   `sdrcore-trans`). These three names are tracked in git but are
   stale (Nov 2026 builds with no `MSCC-VERSION` string). Keep
   `mscc.sh`, `mscc-init`, `psoc-bootloader`, `audio-setup`,
   `mscc-status-report` as they are.

**Script edit B (one line, say so in the report):** in
`source/servers-rpi/mscc-deb/build-deb.sh`, the packager checks for
`libportaudio.so.19.8` inside the PortAudio deb (about line 258:
`need_file "$STAGE/pa/usr/local/lib/libportaudio.so.19.8"`). The
fresh PortAudio build names its real file differently. Change that
check to `libportaudio.so.2` (the soname link, which is always
there). Do not change anything else in that script.

2. Run `source/servers-rpi/mscc-deb/build-deb.sh`. It writes
   `testing/arm64/mscc_1.0.116_arm64.deb`.
3. Check the deb: `dpkg-deb -f ... Package Version Architecture`
   gives `mscc`, `1.0.116`, `arm64`. `dpkg-deb -c` lists
   `usr/share/mscc/binaries/ms-sdr`, `sdrcore-recv`,
   `sdrcore-trans`, `psoc-bootloader`, `mscc.sh`, and
   `usr/local/lib/libportaudio.so.2`. Extract it to a temp folder
   and repeat the three `strings ... MSCC-VERSION` checks on the
   packed files (3.227 / 3.160 / 3.167).
4. **Restore the tracked files:** `git checkout -- source/servers-rpi/mscc-binaries`
   so the stale ELF files are back to the committed state and
   nothing under `mscc-binaries/` is modified. `git status` must not
   list any `mscc-binaries` change. (The tracked stale ELF files are
   a repo clean-up item for later; list it in the report.)

### 5. Build the client deb (arm64)

1. `pwsh -NoProfile -File source/client/build/build-mscc-avalonia-deb.ps1 -Arch arm64`
   This runs `dotnet publish -r linux-arm64 --self-contained` on the
   Pi (several minutes) and packs
   `testing/arm64/mscc-avalonia_1.8.0-2_arm64.deb`. Do not edit the
   script or the project.
2. **STOP** if `dotnet publish` fails (missing pack, NuGet error,
   out of memory). Write the exact error. Do not retarget, and do
   not install anything with apt.
3. Check: `dpkg-deb -f ... Package Version Architecture` gives
   `mscc-avalonia`, `1.8.0-2`, `arm64`. `dpkg-deb -c` lists
   `opt/mscc-avalonia/MSCC.Avalonia`,
   `usr/bin/mscc-avalonia`,
   `usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`,
   and the `.service` and `.desktop` files.
   `file`/`readelf` on the packed `MSCC.Avalonia` says aarch64.
4. Record the app version inside the package: the `.csproj`
   `<Version>` stays **1.8.0** (`grep -n '<Version>' source/client/src/MSCC.Avalonia/MSCC.Avalonia.csproj`).

### 6. Install both and verify

1. Stew must be at the Pi desktop for the password prompt (it is
   polkit; the Pi desktop session was active at inspect). If no
   prompt can appear, **STOP**.
2. Stop servers (they were stopped at inspect, run it anyway):
   `mscc stop`. The servers package asks before it stops running
   servers; none should be running.
3. Install, one `pkexec` prompt for both:
   `pkexec apt install -y ./testing/arm64/mscc_1.0.116_arm64.deb ./testing/arm64/mscc-avalonia_1.8.0-2_arm64.deb`
   Run it with the full paths from the repo root. This upgrades
   `mscc 1.0.100` and `mscc-avalonia 1.7.04`.
4. Verify:
   - `dpkg -s mscc`: `Version: 1.0.116`, `Architecture: arm64`,
     `Status: install ok installed`.
   - `dpkg -s mscc-avalonia`: `Version: 1.8.0-2`, `arm64`, installed.
   - `strings /usr/share/mscc/binaries/ms-sdr | grep MSCC-VERSION`
     is `ms-sdr 3.227`; recv `3.160`; trans `3.167`. The same three
     checks on `~/mscc/ms-sdr`, `~/mscc/sdrcore-recv`,
     `~/mscc/sdrcore-trans` (the installer copies them there).
   - `mscc status` (it only reports; it does not start anything)
     shows OK for the binaries and the PortAudio line says linked
     against `/usr/local`. `ldd ~/mscc/sdrcore-recv | grep portaudio`
     shows `/usr/local/lib`.
   - `ls /opt/mscc-avalonia/MSCC.Avalonia` exists; `dpkg -L
     mscc-avalonia | grep desktop` finds the menu entry.
   - `systemctl --user is-enabled mscc-virtual-audio.service
     mscc-avalonia-remote-audio.service` (both were enabled at
     inspect). Record the result; do not change it.
   - `ls ~/.local/mscc` still holds the settings (`mscc.ini` has
     `SWR_METER_TO_GUI=1`). The installer seeds config only when
     missing; it must not overwrite. If a file is missing compared
     to `~/r12-02-0-backup/local-mscc`, **STOP** and report.
5. Do **not** run MSCC Start, do not start the Avalonia GUI, do not
   Connect. If an install check fails, write the output and **STOP**.
   Do not remove the old installs by hand.

### 7. Put the finished debs in `releases/pi-arm64/`

1. `mkdir -p releases/_old` (it does not exist on this clone).
2. If an older Pi deb already sits in `releases/pi-arm64/`, move it to
   `releases/_old/`. None was there at inspect.
3. Copy (do not move; keep the scratch copy until the commit is
   done):
   `cp testing/arm64/mscc_1.0.116_arm64.deb testing/arm64/mscc-avalonia_1.8.0-2_arm64.deb releases/pi-arm64/`
4. `sha256sum` both files and record them. `dpkg-deb -f` each file
   once more from `releases/pi-arm64/`.
5. `git status --ignored releases/` must show the debs as ignored
   (they are). **Never `git add -f` them.**

### 8. Update the docs

1. `source/client/kit-versions.md`: change the line
   `pi-servers=none shipped yet` to
   `pi-servers=mscc 1.0.116 and mscc-avalonia 1.8.0-2; ms-sdr 3.227, recv 3.160, trans 3.167`.
   Change no other line.
2. `releases/pi-arm64/README.md`: replace the "no `.deb` is in
   `releases/` yet" text with the two new file names, the versions
   above, and the one-line note that the packages are not in git
   (they are attached to the GitHub Release).
3. `releases/pi-arm64/INSTALL.md`:
   - Replace the download link to Ron's repo with
     `https://github.com/N8VET/multus-mscc/releases`.
   - Package table: `mscc` **1.0.116** (servers ms-sdr 3.227, recv
     3.160, trans 3.167; the rest of the description stays) and a new
     row `mscc-avalonia` **1.8.0-2** (the graphical client for the Pi).
   - The install command installs both:
     `sudo apt install -y ./mscc_1.0.116_arm64.deb ./mscc-avalonia_1.8.0-2_arm64.deb`
     (keep the note about removing older `mscc_*.deb` files from the
     folder).
   - Change `../linux/` to `../ubuntu-amd64/`.
   - Fix any other stale path that points outside this repo
     (`rpi/mscc-deb/...` becomes `../../source/servers-rpi/mscc-deb/...`).
   - Remove the "mscc (Zero) 1.0.114+zero1" table row and add one
     line: "A Pi Zero 2 W package is not part of kit R12-02-0." Leave
     the Zero explanation text, since it is correct for the later
     package.
   - Do not change the SWR meter, firmware, or remote audio text.
4. `source/servers-rpi/mscc-deb/BUILD-SERVERS-ON-PI.md`: add one short
   note at the top (below the title): this file is historical; the
   current Pi build steps are in `.mscc-coord/pi-r12-02-0-debs.md`
   (PortAudio payload from `source/servers-linux/portaudio`, binaries
   built into a scratch `BINDIR`, restore `mscc-binaries/` after
   packaging). Do not rewrite the rest.
5. Run the standing grep: no non-192.168 real IP in any file you
   touched (`git diff` plus the new files), and no old
   `w4mmp-ron/mscc-station` link in the files you edited.

### 9. Commits (no push)

1. Check `git status`: the changes must be only:
   the control `Version:`, script edit A, script edit B,
   `kit-versions.md`, `releases/pi-arm64/README.md` and `INSTALL.md`,
   `BUILD-SERVERS-ON-PI.md`, and this brief (new). **Nothing** under
   `mscc-binaries/`, `testing/`, `publish/`, `_build/`, or any
   `.deb`. `git ls-files -ci --exclude-standard` must be empty. No
   tracked file over 100 MiB.
2. `git add` those paths by name (no `git add -A`). Commit
   `Pi R12-02-0: mscc 1.0.116 and mscc-avalonia 1.8.0-2 for arm64`.
3. Write `.mscc-coord/pi-r12-02-0-debs-report.md` (see below). Add and
   commit it as `Pi R12-02-0: report`.
4. **No push.** Reply with only the hash of the second commit and
   the report path.

## Report contents (`.mscc-coord/pi-r12-02-0-debs-report.md`)

Plain, definite wording. Include:

- Starting HEAD, whether the one pull ran (old and new hash, or
  "pull not needed"), final HEAD.
- Tools: dotnet SDK used, pwsh version installed and where, gcc,
  make.
- The version table: control versions, `dpkg -s` output for both
  packages, and the three `MSCC-VERSION` strings from the installed
  files.
- Both script edits (A and B) as short diffs.
- Build outputs: sizes and sha256 of the three ELF files, the two
  debs in `releases/pi-arm64/`, `dpkg-deb -f` output.
- The proof that `mscc-binaries/` was restored (`git status` clean
  for that folder) and the later item: the three stale tracked ELF
  files there should be untracked in a later order.
- What was not done: no push, no Connect, no servers started, no GUI
  started, no program version bumped, `mscc-station` and the other
  `~/src` untouched, Pi Zero package not built.
- Anything that stopped you, with the exact error text.

## Fallback (only if a STOP above says so)

If pwsh will not run, or `dotnet publish` cannot finish on the Pi,
**STOP**. Do not improvise a bash packager. The option for Stew is
a cross-publish on stew-HP (`source/client/build/publish-linux-arm64.ps1`
then `build-mscc-avalonia-deb.ps1 -Arch arm64`), with the finished
`mscc-avalonia_1.8.0-2_arm64.deb` copied to the Pi. The servers
deb is always built on the Pi.

## Checklist (print and tick)

- [ ] STOP notes read. Repo remote is N8VET/multus-mscc.
- [ ] Pull decision recorded (done once, or not needed).
- [ ] Source versions confirmed: ms-sdr 3.227, recv 3.160, trans 3.167.
- [ ] Settings backup made in `~/r12-02-0-backup`.
- [ ] mscc control Version is 1.0.116 (client stays 1.8.0-2).
- [ ] pwsh runs (`1+1` prints 2).
- [ ] PortAudio payload built, AArch64 OK, edit A noted.
- [ ] recv, trans, ms-sdr built in the scratch folder; version strings
      3.160 / 3.167 / 3.227; AArch64.
- [ ] mscc deb built (edit B noted); packed strings match.
- [ ] `mscc-binaries/` restored; `git status` clean for it.
- [ ] Client deb built on the Pi; app stays 1.8.0.
- [ ] Both debs installed with one pkexec prompt.
- [ ] `dpkg -s` shows mscc 1.0.116 and mscc-avalonia 1.8.0-2.
- [ ] Installed binary strings show 3.227 / 3.160 / 3.167.
- [ ] Debs copied to `releases/pi-arm64/`; sha256 recorded.
- [ ] `kit-versions.md`, README, INSTALL, BUILD-SERVERS-ON-PI.md updated.
- [ ] IP grep clean; `ls-files -ci` empty; nothing over 100 MiB.
- [ ] Commit 1 and report commit made. No push.

## Smoke tests for Stew (after Build finishes, on the Pi)

Log out and back in once first, so menus and audio devices refresh.
Do these with the radio connected and a dummy load.

- [ ] **MSCC Init** (menu MSCC): opens, finds the radio and the sound
      card, saves.
- [ ] **MSCC Start**: ms-sdr, sdrcore-recv, sdrcore-trans all show
      running (`mscc status`).
- [ ] **MSCC Avalonia** opens (first run of the new client on the Pi).
      Connect to `127.0.0.1:8888`. The panadapter and frequency
      show.
- [ ] RX audio: a signal is heard on the Pi audio (Phones) at the
      expected level.
- [ ] TX on a spectrum analyser (SA) into a dummy load: power and
      frequency look right; PTT drops cleanly.
- [ ] Two-meter SWR: with both WiFi meters on and
      `SWR_METER_IP_HF` / `SWR_METER_IP_LF` set in
      `~/.local/mscc/mscc.ini`, the client shows the HF reading above
      1.8 MHz and the LF reading below it.
- [ ] FM: switch to FM on a test frequency; RX and TX both work.
- [ ] Calibration load: load a saved calibration (power / frequency /
      amplifier); values apply with no error.
- [ ] From the **Windows 11 client** (1.8.0), connect to the Pi on its
      LAN address (192.168.x.x) with the Pi servers running; the same
      controls work and audio runs (Digital or Remote).
- [ ] After Stop and a reboot, MSCC Init and Start still work, and the
      client settings (`~/.config/MSCC-Avalonia/mscc-avalonia.ini`)
      are kept.
- [ ] Back-out if needed: `~/r12-02-0-backup/` has the old settings;
      the old install folders `~/mscc` and `~/mscc-avalonia` were not
      deleted.
