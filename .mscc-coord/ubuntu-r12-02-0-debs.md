# Ubuntu debs for kit R12-02-0

**Repo:** `/home/stew/Documents/GitHub/multus-mscc` on **stew-HP** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station` or `~/src`.

## What this does for you

This order builds and installs the Ubuntu packages that go with kit
**R12-02-0**, then puts the finished `.deb` files in
`releases/ubuntu-amd64/`.

- Servers package **mscc 1.0.115** (ms-sdr **3.216**, recv **3.158**,
  trans **3.164**).
- Client package **mscc-avalonia 1.8.0-2** (the app version stays
  **1.8.0**).
- Build installs both with `pkexec apt install` (a GUI password
  prompt for Stew) and checks the installed versions.
- New debs go in `releases/ubuntu-amd64/`. If the older
  `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` are
  present, they move to `releases/_old/`.
- README, INSTALL, CHANGELOG, and `kit-versions.md` are updated to
  those package numbers.

`testing/` is only for Windows test installers (NAS). These Ubuntu
debs are official when they sit in `releases/ubuntu-amd64/`. The
build scripts may still write a scratch copy under `testing/amd64/`.
Leave those script output paths alone. After a successful install
and version check, copy the finished debs into `releases/ubuntu-amd64/`.

Do not start a radio session. Do not Connect. You may read version
strings from the installed files. Stew will run the smoke tests
himself from the checklist at the end.

## STOP notes (read first)

- Work on **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc`.
- **Never touch** `mscc-station`, or any tree under `~/src`, or
  Windows live folders (`C:\mscc-net9`, `C:\mscc-avalonia`).
- **Do not push. Do not pull, merge, or rebase.**
- **Do not bump program versions.** Avalonia app stays **1.8.0**
  (`<Version>` in the `.csproj` does not change). Windows ms-sdr
  stays 3.219. Ubuntu ms-sdr stays **3.216**. recv stays **3.158**.
  trans stays **3.164**. Pi stays 3.227. The kit stays **R12-02-0**.
  Do not run a step that increments `version.h`.
- **Never commit** `bin/`, `obj/`, `publish/`, `_build/`,
  `testing/**` (except `testing/README.md`), or any `.deb` / `.exe`
  kit file, including the new files under `releases/ubuntu-amd64/`
  and `releases/_old/`.
- **No new protocol commands.**
- Mask IPs: 192.168.x.x may stay visible. Every other real IP is
  written `x.x.x.NNN`. 127.0.0.1, ::1, and 0.0.0.0 may stay.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.
- Do not run `source/servers-linux/packaging/mscc/build-deb.sh`
  directly. That file still has an arm64 check in the copy in git.
  The Ubuntu entry point is
  `source/servers-linux/build/build-servers-deb.sh`, which builds
  the servers and applies the amd64 substitutions to a work copy.

## Package versions (already decided)

| Package | Field | From | To | Why |
|---|---|---|---|---|
| `mscc` | `source/servers-linux/packaging/mscc/packaging/DEBIAN/control` `Version:` | 1.0.114 | **1.0.115** | Next number after the control file. 1.0.114 is also the Pi control number; do not ship that number as the Ubuntu package. stew-HP currently has **1.0.112** installed, so 1.0.115 is an upgrade. |
| `mscc-avalonia` | `source/client/packaging/mscc-avalonia/DEBIAN/control` `Version:` | 1.8.0-1 | **1.8.0-2** | The program version stays 1.8.0. stew-HP already has **1.8.0-1** installed. Plain `1.8.0` would be a downgrade. `1.8.0-2` lets apt upgrade. |

Leave `Architecture: arm64` in both committed control templates. The
build scripts rewrite architecture to amd64 in the package they
build.

## Pre-check

1. `cd /home/stew/Documents/GitHub/multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`.
   **STOP** if it is not.
3. HEAD should be `6d6a240`
   (`multus-mscc initial import (reorganized, R12-02-0)`), or a
   later commit Stew has already accepted. Record `git log -3
   --oneline` and `git status`. **STOP** if the tree has unexpected
   dirty files. This brief may already be untracked; add it in the
   first commit of this order.
4. Confirm these exist. **STOP** if any is missing:
   - `source/servers-linux/build/build-servers-deb.sh`
   - `source/servers-linux/packaging/mscc/build-deb.sh`
   - `source/client/build/build-mscc-avalonia-deb.ps1`
   - `source/servers-rpi/mscc-init-gui/mscc_init_gui/` (the Ubuntu
     packager still copies Init and Volume from the Pi tree; those
     paths were present at inspect)
   - `source/servers-rpi/mscc-volume/mscc-volume.py`
   - `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
5. Confirm tools: `gcc`, `make`, `dpkg-deb`, `readelf`, `python3`,
   `pkexec`, `dotnet`. The machine had .NET SDK **10.0.115** and
   project target **net9.0** at inspect. `pwsh` is `/snap/bin/pwsh`.
   A non-interactive snap run failed with a snap-confine error. If
   `pwsh -NoProfile -Command '1+1'` fails, **STOP** and write the
   error. Do not invent a bash client packager in this order, and
   do not retarget the client from net9.0 to net10.
6. Record the currently installed packages:
   `dpkg -s mscc mscc-avalonia` (inspect had mscc **1.0.112** and
   mscc-avalonia **1.8.0-1**).

## Steps

### 1. Bump only the two Debian Version fields

Edit the two control files to 1.0.115 and 1.8.0-2 as in the table.
Do not change the `.csproj` `<Version>`. Do not change `version.h`.
Do not edit `build-deb.sh` or `build-mscc-avalonia-deb.ps1` unless a
STOP requires a one-line fix, and then say so in the report.

### 2. Build the servers deb

```
./source/servers-linux/build/build-servers-deb.sh
```

This compiles the Ubuntu servers without bumping `version.h`, packs
firmware from `source/firmware/`, and writes a scratch file:

`testing/amd64/mscc_1.0.115_amd64.deb`

**STOP** if the script fails, if `dpkg-deb -f` on that file is not
`Architecture: amd64` and `Version: 1.0.115`, or if you had to
change the packager substitutions.

### 3. Build the client deb (amd64)

You must pass `-Arch amd64`. The script default is arm64.

```
pwsh -NoProfile -File source/client/build/build-mscc-avalonia-deb.ps1 -Arch amd64
```

Scratch output:

`testing/amd64/mscc-avalonia_1.8.0-2_amd64.deb`

If `dotnet publish` fails because the .NET 9 targeting pack is
missing, **STOP** and write the error. Do not retarget to net10.
Installing `dotnet-sdk-9.0` (with Stew's OK, via `pkexec apt
install`) and retrying is allowed; do not do any other install.

**STOP** if the package architecture is not amd64 or the version is
not 1.8.0-2.

### 4. Install both and verify

Install the servers package first, then the client, from the scratch
copies (or from `releases/ubuntu-amd64/` after you copy them — either
order is fine as long as the files you install are the ones you just
built):

```
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc_1.0.115_amd64.deb
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-avalonia_1.8.0-2_amd64.deb
```

`pkexec` should show Stew a GUI password prompt. **STOP** if install
fails.

Verify, without Connect and without needing a radio:

- `dpkg -s mscc` is Version 1.0.115, Architecture amd64, status
  install ok.
- `dpkg -s mscc-avalonia` is Version 1.8.0-2, Architecture amd64,
  status install ok.
- The installed binaries contain `MSCC-VERSION ms-sdr 3.216`,
  `MSCC-VERSION sdrcore-recv 3.158`, and
  `MSCC-VERSION sdrcore-trans 3.164` (for example with `strings` on
  `$HOME/mscc/ms-sdr` and the recv/trans binaries, or the copies
  under `/usr/share/mscc/binaries/`).
- The client package is 1.8.0-2; the app version in the project is
  still 1.8.0.

Do not start MSCC Start, the Avalonia GUI, or Connect for this
check. If you need a file-only version dump, use the installed
files.

### 5. Put the finished debs in `releases/ubuntu-amd64/`

1. If `releases/ubuntu-amd64/` still has
   `mscc_1.0.102_amd64.deb` or `mscc-avalonia_1.7.08_amd64.deb`,
   move those two files to `releases/_old/`. Create `_old` if
   needed. Those files were not on stew-HP at inspect time (this
   clone only had the tracked README/INSTALL/CHANGELOG/script). If
   they are still absent, say so in the report and continue.
2. Copy the new `mscc_1.0.115_amd64.deb` and
   `mscc-avalonia_1.8.0-2_amd64.deb` into `releases/ubuntu-amd64/`.
3. Leave any scratch copies under `testing/amd64/` as scratch. Do
   not git-add them. The official location is
   `releases/ubuntu-amd64/`.

### 6. Update the docs (Immediate)

- `source/client/kit-versions.md`: set the Ubuntu row to
  `mscc 1.0.115 and mscc-avalonia 1.8.0-2` (you may also name
  ms-sdr 3.216, recv 3.158, trans 3.164). Do not change the Windows,
  Pi, firmware, or kit rows.
- `releases/ubuntu-amd64/README.md`: current files are
  `mscc_1.0.115_amd64.deb` and `mscc-avalonia_1.8.0-2_amd64.deb`.
- `releases/ubuntu-amd64/INSTALL.md`: install those two filenames.
  Say that `install-mscc.sh` is stale (it only installs the servers
  `.deb` and still talks about a separate `mscc-portaudio` package
  that is now inside `mscc`). Prefer the two `apt install` lines.
- `releases/ubuntu-amd64/CHANGELOG.md`: add a short **R12-02-0**
  section at the top for mscc 1.0.115 / mscc-avalonia 1.8.0-2
  (2026-12-02), naming ms-sdr 3.216, recv 3.158, trans 3.164, and
  that the program version of the client is still 1.8.0.
- `releases/ubuntu-amd64/install-mscc.sh`: add a short comment at
  the top that the script is stale and that INSTALL.md is the
  install path for this kit. Do not rewrite the script.

### 7. Commits (no push)

Stage the control bumps, the docs, this brief, and nothing else
that is a `.deb`, `publish/`, `_build/`, or `testing/` kit.

```
git commit -m "Ubuntu R12-02-0: mscc 1.0.115 and mscc-avalonia 1.8.0-2"
```

Do not push. Record the hash.

Then write `.mscc-coord/ubuntu-r12-02-0-debs-report.md` with:
pre-check, tools used (including whether `pwsh` and the .NET 9
target worked), both package files and sizes, dpkg versions after
install, the three `MSCC-VERSION` strings, where the debs were
copied, whether old 1.0.102 / 1.7.08 files were moved or were
absent, any script edit beyond this brief, confirmation you did
not Connect and did not bump `version.h`, both commit hashes, and
confirmation you did not touch `mscc-station` or `~/src`. Then:

```
git add .mscc-coord/ubuntu-r12-02-0-debs-report.md
git commit -m "Ubuntu R12-02-0: report"
```

Do not push.

**Chat reply:** after both commits, reply with **only** the report
commit hash and the path `.mscc-coord/ubuntu-r12-02-0-debs-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station` or `~/src`
- [ ] Did not bump version.h or the Avalonia app version (stays 1.8.0)
- [ ] Did not Connect, and did not start a radio session
- [ ] Servers built with `build-servers-deb.sh` → `mscc_1.0.115_amd64.deb`
- [ ] Client built with `build-mscc-avalonia-deb.ps1 -Arch amd64` → `mscc-avalonia_1.8.0-2_amd64.deb`
- [ ] Both installed with `pkexec apt install`; dpkg versions 1.0.115 and 1.8.0-2
- [ ] Binaries report ms-sdr 3.216, recv 3.158, trans 3.164
- [ ] New debs are in `releases/ubuntu-amd64/`; old 1.0.102 / 1.7.08 moved to `_old` if they were present
- [ ] `.deb` files were not staged or committed
- [ ] kit-versions, README, INSTALL, CHANGELOG updated; `install-mscc.sh` marked stale
- [ ] Commit 1: `Ubuntu R12-02-0: mscc 1.0.115 and mscc-avalonia 1.8.0-2`
- [ ] Commit 2: `Ubuntu R12-02-0: report`

## Smoke tests for Stew (after Build finishes)

Build does not run these. On stew-HP, with the radio on USB if you
are testing on the air:

- [ ] MSCC Init: speaker and mic look right
- [ ] MSCC Start: servers stay up (`mscc status`)
- [ ] MSCC Avalonia: Connect to 127.0.0.1 port 8888
- [ ] RX audio is present
- [ ] TX on SA (a short TUNE or a known-good test)
- [ ] FM: mode change and audio (if you have an FM test)
- [ ] Cal load: factory or parked cal loads; Save settings if you
      change anything

When that passes, this kit is the one to attach to the GitHub
Release R12-02-0 (replace the Nov 19 Ubuntu files).
