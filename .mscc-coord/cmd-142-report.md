# cmd-142 report — MSCC-AV amd64 deb 1.8.0-5 on stew-HP

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-12.

No launch. No Connect. No radio session. No pull, no merge, no rebase, no push. No `.deb` committed. `~/.config` was only read. Servers were not rebuilt. `kit-versions.md` was not edited. No code was edited. Nothing was built or installed for the Pi. `Avalonia.aip` and `Avalonia.aip.bak-*` were not in `git status` and were not touched. The binary was not run.

## Commits

- Control: `40dd2a4aa09396844a0090d033e5a9f517703e03` `cmd-142: mscc-av deb revision 1.8.0-5`
- Report: this commit

## Pre-check

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log -1 --format=%s`:

```
cmd-142 brief: amd64 deb 1.8.0-5 + Pi arm64 MSCC-AV kit
```

`git rev-parse HEAD~1`:

```
bedd03b55524564f51bba0880ffa50d250596e29
```

`git log --oneline -3`:

```
4bd0587 cmd-142 brief: amd64 deb 1.8.0-5 + Pi arm64 MSCC-AV kit
bedd03b cmd-141: report
888fa4b cmd-141: Favorites column headers use the row text color (UiInputTextBrush)
```

`git status -sb`: `## main...origin/main [ahead 1]`. `git rev-list --left-right --count origin/main...HEAD` printed `0	1`. `git status --short` was empty.

`.mscc-coord/cmd-141-report.md`, `.mscc-coord/cmd-139-report.md`, and `.mscc-coord/cmd-142-linux-deb-and-pi-kit.md` exist.

`dpkg -l` before install: `ii mscc 1.0.117 amd64`, `ii mscc-av 1.8.0-4 amd64`, `rc mscc-avalonia 1.8.0-3 amd64`.

Tools: `dotnet` SDKs `9.0.124` and `10.0.116`. `python3` 3.14.4. `dpkg-deb` 1.23.7 (amd64). `pkexec` is `/usr/bin/pkexec`. `pwsh -NoProfile -Command '1+1'` printed `2`. The build used `pwsh`.

`pgrep -a` for `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, and `MSCC-AV` matched nothing (exit 1).

`ls -la --time-style=full-iso` of `~/.config/MSCC`, `~/.config/MSCC-AV`, and `~/.config/MSCC-Avalonia` is the same listing as after install, copied under step 3. All three folders existed.

## Step 1 — cmd-141 is in the tree

`git show --stat 888fa4b`:

```
888fa4bc9306173c41eecdad4db5fe03bd1a44ed
cmd-141: Favorites column headers use the row text color (UiInputTextBrush)

 source/client/src/MSCC.Avalonia/Views/MainWindow.axaml | 16 ++++++++--------
 1 file changed, 8 insertions(+), 8 deletions(-)
```

Only `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`.

The eight Favorites column header `TextBlock` lines use `UiInputTextBrush`. Count: 8. Lines 905-912: Name, VFO, Band, Frequency, Mode, Low, High, CW.

## Build

`pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64` exited 0. The publish listed 9 warnings and did not print a counted summary. They are the same nine as cmd-139 (eight in `MSCC.Core`, plus `MainViewModel.cs(75,18)` CS0414). The output assembly is `net9.0/linux-x64`. The script printed:

```
OK: /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-5_amd64.deb
  size: 43.0 MB
```

`git status --short` after the build was only ` M source/client/packaging/mscc-av/DEBIAN/control`.

## Deb

File: `testing/amd64/mscc-av_1.8.0-5_amd64.deb`. Size `45059512` bytes. `sha256sum`:

```
57783d16807df84baf9e6a02fd1e31b45e8c9478f0d6b8324c58818cbf2c4c3b
```

`dpkg-deb -f`:

```
Package: mscc-av
Version: 1.8.0-5
Architecture: amd64
Replaces: mscc-avalonia
Conflicts: mscc-avalonia
Provides: mscc-avalonia
```

`dpkg-deb -c`: `-rwxr-xr-x` on `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`. `dpkg-deb -e` into `/tmp/cmd142-ctrl`: `postinst` and `postrm` were `-rwxr-xr-x`, `control` was `-rw-r--r--`. `/tmp/cmd142-ctrl` was deleted.

`pkexec apt install -y` of that absolute path exited 0. apt upgraded `mscc-av` from 1.8.0-4 to 1.8.0-5. debconf had no tty and fell back to Noninteractive. `apt autoremove` was not run.

`dpkg-query -W -f='${Package} ${Version} ${Status}\n'`:

```
mscc 1.0.117 install ok installed
mscc-av 1.8.0-5 install ok installed
mscc-avalonia 1.8.0-3 deinstall ok config-files
```

`mscc-avalonia` is still the cmd-138 `rc` entry.

- `ls -l` of `/usr/bin/mscc-av`, `/opt/mscc-av/MSCC-AV`, and `/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`.
- Desktop grep: `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` printed `enabled`.
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` printed `1528`. The binary was not run.
- `strings ~/mscc/ms-sdr | grep MSCC-VERSION` printed `MSCC-VERSION ms-sdr 3.217`.
- The same `pgrep -a` matched nothing after install (exit 1).
- The three `~/.config` listings match the pre-check, including every full-iso timestamp:

```
/home/stew/.config/MSCC:
total 24
drwxrwxr-x  2 stew stew 4096 2026-09-28 13:14:36.475881085 -0400 .
drwx------ 25 stew stew 4096 2026-12-11 20:00:20.809183725 -0500 ..
-rw-rw-r--  1 stew stew 2270 2026-11-13 12:16:04.189202223 -0500 mscc-avalonia.ini
-rw-rw-r--  1 stew stew  194 2026-10-07 10:58:07.665499787 -0400 mscc-favorites.ini
-rw-rw-r--  1 stew stew  448 2026-12-11 18:58:18.583516969 -0500 mscc-lastused-vfob.ini
-rw-rw-r--  1 stew stew 1140 2026-12-11 19:59:34.113722771 -0500 mscc-lastused.ini

/home/stew/.config/MSCC-AV:
total 24
drwxrwxr-x  4 stew stew 4096 2026-12-11 18:52:02.997968340 -0500 .
drwx------ 25 stew stew 4096 2026-12-11 20:00:20.809183725 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-12 09:18:02.955589752 -0500 host
-rw-rw-r--  1 stew stew   75 2026-12-11 18:52:02.997968340 -0500 migrated-from-MSCC-Avalonia.txt
-rw-rw-r--  1 stew stew 2811 2026-12-12 09:36:32.623534300 -0500 mscc-av.ini
drwxrwxr-x  2 stew stew 4096 2026-12-11 18:52:02.994821420 -0500 skins

/home/stew/.config/MSCC-Avalonia:
total 20
drwxrwxr-x  4 stew stew 4096 2026-11-28 14:31:57.767052071 -0500 .
drwx------ 25 stew stew 4096 2026-12-11 20:00:20.809183725 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-03 15:09:00.195471525 -0500 host
-rw-rw-r--  1 stew stew 2823 2026-12-03 15:13:15.380447079 -0500 mscc-avalonia.ini
drwxrwxr-x  2 stew stew 4096 2026-11-30 16:02:30.325229168 -0500 skins
```

## Where the deb went

Moved `releases/ubuntu-amd64/mscc-av_1.8.0-4_amd64.deb` to `releases/_old/mscc-av_1.8.0-4_amd64.deb` (45059488 bytes). Left `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` in place.

Copied `testing/amd64/mscc-av_1.8.0-5_amd64.deb` to `releases/ubuntu-amd64/mscc-av_1.8.0-5_amd64.deb`. Both copies share the sha256 above. The scratch copy remains in `testing/amd64/`. Neither deb was `git add`ed.

`git status --short` before the control commit was still only the `control` change. `README.md`, `INSTALL.md`, and `CHANGELOG.md` in `releases/ubuntu-amd64/` were not edited.

## Confirmation

- MSCC-AV, the servers, MSCC Start, and MSCC Init were not started. No Connect. No radio session.
- No pull, no merge, no rebase, no reset, no clean, no stash, no push. No `gh`. No GitHub release.
- No `.deb`, `testing/`, `publish/`, or `_build/` was committed.
- `~/.config` was only read. Nothing was created, changed, or deleted there.
- Ubuntu servers were not rebuilt. Installed `ms-sdr` is still `3.217`. `mscc` is still `1.0.117`.
- `source/client/kit-versions.md` was not edited. App version stays 1.8.0. The Debian package revision is 1.8.0-5. No `.cs`, `.axaml`, `.csproj`, build script, or doc was edited.
- Nothing was built or installed for the Pi. `source/servers-rpi/` was not touched. No `arm64` package was built.
- `Avalonia.aip` and `Avalonia.aip.bak-*` were not touched.

## Release to-do

Ubuntu and Pi kit docs, and `kit-versions.md` package lines, still name 1.8.0-3 and need the release update. The installed file on stew-HP is `releases/ubuntu-amd64/mscc-av_1.8.0-5_amd64.deb`.

## Follow-up to-do

The Pi arm64 client deb 1.8.0-5 is a Pi order, written on the Pi after Stew pushes from stew-HP and pulls there.

## Printable test checklist for Stew (stew-HP)

Before you start: `dpkg -l mscc-av` shows 1.8.0-5 installed.

**Favorites headers (the cmd-141 fix)**
- [ ] Start MSCC-AV from the menu. Open the Favorites tab. The eight column headers are the same light color as the saved favorite rows and easy to read.
- [ ] Switch skins (Classic and at least one other). The headers stay readable in each.

**Quick sanity (the cmd-139 fixes still work)**
- [ ] Connect. Press Remote audio on, off, on. It stays running, no crash.
- [ ] VFO A on 40m and VFO B on 20m each keep their own filters when you click between them.
- [ ] Tune from 40m to AM broadcast (about 1000 kHz) and back. The 40m filters return.
- [ ] Close and reopen. The filters are right before and after Connect.

**Then**
- [ ] Push from stew-HP.
- [ ] Next order: the Pi arm64 client deb (1.8.0-5). Pull on the Pi first, then run `mscc stop` and close MSCC-AV on the Pi before that order starts.
