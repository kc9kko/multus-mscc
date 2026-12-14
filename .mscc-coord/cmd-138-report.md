# cmd-138 report — First MSCC-AV Linux deb (amd64) on stew-HP

First run: stopped at the step 0 pre-check (HEAD was not c71b54a). This report replaces that stop report.

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-11.

No launch. No Connect. No radio session. No pull, no merge, no rebase, no push. No `.deb` committed. `~/.config` was only read. Servers were not rebuilt. `kit-versions.md` was not edited. The binary was not run.

## Pre-check

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log --oneline -4`:

```
3a701b0 cmd-138: fix pre-check expected HEAD
5856192 cmd-138: report
cd8b221 cmd-138: MSCC-AV amd64 deb on stew-HP brief
c71b54a cmd-137: per-band filter save fix (buttons, startup tune order, close save)
```

`git status -sb`: `## main...origin/main [ahead 3]`. `git rev-list --left-right --count origin/main...HEAD` printed `0	3` (nothing behind). `git status --short` was empty.

`.mscc-coord/cmd-137-report.md` and `.mscc-coord/cmd-138-mscc-av-deb-stew-hp.md` exist.

`dpkg -l mscc mscc-avalonia mscc-av` printed `dpkg-query: no packages found matching mscc-av`, then:

```
ii  mscc           1.0.117      amd64
ii  mscc-avalonia  1.8.0-3      amd64
```

`git ls-files -s source/client/packaging/mscc-av` before step 1, all `100644`:

```
100644 61e1d507a91192cf0c83d605506922d57a81d451 0	source/client/packaging/mscc-av/DEBIAN/control
100644 d47be678fd37bb75acc0a8e3c553832bde10947f 0	source/client/packaging/mscc-av/DEBIAN/postinst
100644 712f129566ee7441ecd353d97d4c33321cfadd7f 0	source/client/packaging/mscc-av/DEBIAN/postrm
100644 6637cf91bb0d50074001081100e0f211a4535bfd 0	source/client/packaging/mscc-av/icons/mscc-av-256.png
100644 aa9170929974252fef0efe9a34438e84983f2a4a 0	source/client/packaging/mscc-av/icons/mscc-av-48.png
100644 7b19c0b9f14193e339c435a71195e84311de8598 0	source/client/packaging/mscc-av/usr/bin/mscc-av
100644 8fd5d0061859716dac7403d57a537057952f73bf 0	source/client/packaging/mscc-av/usr/lib/systemd/user/mscc-av-remote-audio.service
100644 a812858b71befa9e01ca87e0076accc2aad75c28 0	source/client/packaging/mscc-av/usr/share/applications/mscc-av.desktop
100644 e8ea8be57044f3187eb37121e3c0a828e04b6084 0	source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh
```

`source/client/packaging/mscc-av/DEBIAN/control`: `Package: mscc-av`, `Version: 1.8.0-3`, `Architecture: arm64` (the template), `Conflicts: mscc-avalonia`, `Replaces: mscc-avalonia`, `Provides: mscc-avalonia`. The csproj has `<AssemblyName>MSCC-AV</AssemblyName>` and `<Version>1.8.0</Version>`.

Tools: `dotnet` SDKs `9.0.124` and `10.0.115`. `python3` 3.14.4. `dpkg-deb` 1.23.7 (amd64). `pkexec` is `/usr/bin/pkexec`. `pwsh -NoProfile -Command '1+1'` printed `2`. The build used `pwsh`.

`pgrep -a` for `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, and `MSCC-AV` matched nothing (exit 1).

`~/.config/MSCC-AV` did not exist. `ls -la --time-style=full-iso` of `~/.config/MSCC-Avalonia` and `~/.config/MSCC` is the same listing as after install, copied under step 3.

## Step 1 — git executable bit

`git update-index --chmod=+x` on `DEBIAN/postinst`, `DEBIAN/postrm`, `usr/bin/mscc-av`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`.

`git ls-files -s` after that. The four files are `100755`. `control`, the `.desktop` file, the systemd unit, and the icons stay `100644`. Blob hashes are unchanged.

```
100644 61e1d507a91192cf0c83d605506922d57a81d451 0	source/client/packaging/mscc-av/DEBIAN/control
100755 d47be678fd37bb75acc0a8e3c553832bde10947f 0	source/client/packaging/mscc-av/DEBIAN/postinst
100755 712f129566ee7441ecd353d97d4c33321cfadd7f 0	source/client/packaging/mscc-av/DEBIAN/postrm
100644 6637cf91bb0d50074001081100e0f211a4535bfd 0	source/client/packaging/mscc-av/icons/mscc-av-256.png
100644 aa9170929974252fef0efe9a34438e84983f2a4a 0	source/client/packaging/mscc-av/icons/mscc-av-48.png
100755 7b19c0b9f14193e339c435a71195e84311de8598 0	source/client/packaging/mscc-av/usr/bin/mscc-av
100644 8fd5d0061859716dac7403d57a537057952f73bf 0	source/client/packaging/mscc-av/usr/lib/systemd/user/mscc-av-remote-audio.service
100644 a812858b71befa9e01ca87e0076accc2aad75c28 0	source/client/packaging/mscc-av/usr/share/applications/mscc-av.desktop
100755 e8ea8be57044f3187eb37121e3c0a828e04b6084 0	source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh
```

The worktree files stayed `0644` (`core.filemode` is true), so `git status --short` showed `MM` on those four paths. `chmod +x` on the same four paths made the worktree match the index before `git add`. No file content changed.

## Step 2 — build

```
pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64
```

Exit 0. `dotnet publish` of `net9.0` / `linux-x64` self-contained finished. The same 9 warnings recorded in the cmd-135 report were printed. The script printed:

```
OK: /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-3_amd64.deb
  size: 43.0 MB
```

`dpkg-deb -f testing/amd64/mscc-av_1.8.0-3_amd64.deb Package Version Architecture Replaces Conflicts Provides`:

```
Package: mscc-av
Version: 1.8.0-3
Architecture: amd64
Replaces: mscc-avalonia
Conflicts: mscc-avalonia
Provides: mscc-avalonia
```

`dpkg-deb -c` lines for the launcher, the binary, the remote-audio script, and the desktop file:

```
drwxr-xr-x root/root         0 2026-12-11 18:19 usr/bin/
-rwxr-xr-x root/root      1040 2026-12-11 18:19 usr/bin/mscc-av
-rw-r--r-- root/root       314 2026-12-11 18:19 usr/share/applications/mscc-av.desktop
-rwxr-xr-x root/root      1882 2026-12-11 18:19 usr/share/mscc-av/bin/mscc-av-remote-audio.sh
-rwxr-xr-x root/root     75304 2026-12-11 18:19 opt/mscc-av/MSCC-AV
```

`/tmp/cmd138-ctrl` after `dpkg-deb -e`:

```
-rw-r--r-- control
-rwxr-xr-x postinst
-rwxr-xr-x postrm
```

`dpkg-deb -c | grep -i avalonia` listed 23 Avalonia framework assemblies under `opt/mscc-av/` (`Avalonia.dll`, `Avalonia.Base.dll`, and the other `Avalonia.*.dll` files). No path contains `mscc-avalonia`. The maintainer scripts name the old unit only as cleanup:

- `postinst`: `rm -f /etc/alsa/conf.d/99-mscc-avalonia-remote.conf` and `systemctl --global disable mscc-avalonia-remote-audio.service`
- `postrm`: the same disable, and the same `rm -f`

`dpkg-deb -x` into `/tmp/cmd138-x`. `strings /tmp/cmd138-x/opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` printed `1528`. `/tmp/cmd138-x` and `/tmp/cmd138-ctrl` were deleted.

File size `45058534` bytes. `sha256sum`:

```
2e6360084b6d29576f9aedc4e34b10bf02320dd5d210b003ac1eb63e3e59d6c8  testing/amd64/mscc-av_1.8.0-3_amd64.deb
```

## Step 3 — install and verify

```
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-3_amd64.deb
```

Exit 0. apt removed `mscc-avalonia` and installed `mscc-av` (1.8.0-3). debconf had no tty and fell back to Noninteractive. The setup line was `mscc-av installed. Menu: MSCC -> MSCC-AV (or run: mscc-av)`. `apt autoremove` was not run.

- `dpkg -l`: `ii mscc 1.0.117 amd64`, `ii mscc-av 1.8.0-3 amd64`, `rc mscc-avalonia 1.8.0-3 amd64`.
- `ls -l` of `/usr/bin/mscc-av`, `/opt/mscc-av/MSCC-AV`, and `/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`.
- `/usr/bin/mscc-avalonia`, `/opt/mscc-avalonia`, and `/usr/share/applications/mscc-avalonia.desktop` are gone.
- `command -v mscc-av` printed `/usr/bin/mscc-av`.
- `grep -E '^(Name|Exec|Icon)=' /usr/share/applications/mscc-av.desktop`:

```
Name=MSCC-AV
Exec=mscc-av
Icon=mscc-av
```

- `head -1 /usr/bin/mscc-av` is `#!/bin/sh`. The launcher contains `APPDIR="/opt/mscc-av"` and `MSCC-AV/host`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` printed `enabled`. `systemctl --global is-enabled mscc-avalonia-remote-audio.service` printed `not-found` (exit 4).
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` printed `1528`. The binary was not run.
- `strings ~/mscc/ms-sdr | grep MSCC-VERSION` printed `MSCC-VERSION ms-sdr 3.217`.
- The same `pgrep -a` matched nothing after install (exit 1).
- `~/.config/MSCC-AV` still does not exist. `ls -la --time-style=full-iso` matches the pre-check:

```
/home/stew/.config/MSCC:
total 24
drwxrwxr-x  2 stew stew 4096 2026-09-28 13:14:36.475881085 -0400 .
drwx------ 24 stew stew 4096 2026-12-11 15:53:09.085982379 -0500 ..
-rw-rw-r--  1 stew stew 2270 2026-11-13 12:16:04.189202223 -0500 mscc-avalonia.ini
-rw-rw-r--  1 stew stew  194 2026-10-07 10:58:07.665499787 -0400 mscc-favorites.ini
-rw-rw-r--  1 stew stew  452 2026-11-27 15:27:34.592045122 -0500 mscc-lastused-vfob.ini
-rw-rw-r--  1 stew stew 1073 2026-12-03 15:10:00.758932143 -0500 mscc-lastused.ini

/home/stew/.config/MSCC-Avalonia:
total 20
drwxrwxr-x  4 stew stew 4096 2026-11-28 14:31:57.767052071 -0500 .
drwx------ 24 stew stew 4096 2026-12-11 15:53:09.085982379 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-03 15:09:00.195471525 -0500 host
-rw-rw-r--  1 stew stew 2823 2026-12-03 15:13:15.380447079 -0500 mscc-avalonia.ini
drwxrwxr-x  2 stew stew 4096 2026-11-30 16:02:30.325229168 -0500 skins
```

## Step 4 — where the deb went

Moved `releases/ubuntu-amd64/mscc-avalonia_1.8.0-3_amd64.deb` to `releases/_old/mscc-avalonia_1.8.0-3_amd64.deb` (45055634 bytes). Left `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` in place.

Copied `testing/amd64/mscc-av_1.8.0-3_amd64.deb` to `releases/ubuntu-amd64/mscc-av_1.8.0-3_amd64.deb`. Both copies:

```
2e6360084b6d29576f9aedc4e34b10bf02320dd5d210b003ac1eb63e3e59d6c8
```

The scratch copy remains in `testing/amd64/`. Both paths are git-ignored (`testing/**`, `releases/**/*.deb`). Neither was `git add`ed.

`releases/ubuntu-amd64/README.md`, `INSTALL.md`, and `CHANGELOG.md` were not edited.

## Step 5 — mode commit

`git diff --cached --summary` showed four `mode change 100644 => 100755` lines and nothing else. `git diff --cached --stat` was 4 files, 0 insertions, 0 deletions.

Commit `dd9fd65957b653ade6936b6f3446926f772baffb`:

```
cmd-138: packaging scripts and launcher executable in git (mode 100755)
```

## Confirmation

- MSCC-AV, the old client, the servers, MSCC Start, and MSCC Init were not started. No Connect. No radio session.
- No pull, no merge, no rebase, no push. No `gh`. No GitHub release.
- No `.deb`, `testing/`, `publish/`, or `_build/` was committed.
- `~/.config` was only read. Nothing was created, changed, or deleted there. `~/.config/MSCC-AV` does not exist.
- Ubuntu servers were not rebuilt. Installed `ms-sdr` is still `3.217`. `mscc` is still `1.0.117`.
- `source/client/kit-versions.md` was not edited. App version stays 1.8.0. Package version stays 1.8.0-3. No new protocol command.

## Release to-do

The Ubuntu kit docs still describe the old client package. `README.md` and `INSTALL.md` still name `mscc-avalonia_1.8.0-3_amd64.deb`. `CHANGELOG.md` still names `mscc-avalonia` 1.8.0-3. Update those at release. The installed file is `releases/ubuntu-amd64/mscc-av_1.8.0-3_amd64.deb`.

## Printable test checklist for Stew (stew-HP)

Before you start: `dpkg -l mscc-av mscc-avalonia` shows `mscc-av` 1.8.0-3 installed.

- [ ] The MSCC menu shows **MSCC-AV**. The old "MSCC Avalonia" entry is gone.
- [ ] Record what is in the old folder before the first start: `ls -la ~/.config/MSCC-Avalonia`.
- [ ] Start MSCC-AV from the menu. The title bar reads `MSCC-AV   ·   MSCC: 1.8.0 ...`.
- [ ] `ls -la ~/.config/MSCC-AV` shows `mscc-av.ini`, `migrated-from-MSCC-Avalonia.txt`, `host/`, and `skins/`.
- [ ] `~/.config/MSCC-Avalonia` is still there with the same files as before.
- [ ] Your settings came across: the skin, favorites, and host choice look the same as in the old client.
- [ ] Close MSCC-AV. Start MSCC Start (local servers), then MSCC-AV, Connect to 127.0.0.1. RX audio is present.
- [ ] Connect to the Pi servers (host = the Pi). RX audio is present. Disconnect.
- [ ] Filter stays per band (cmd-137 fix): on 20M set Lo and Hi, write them down: Lo ______ Hi ______. Close MSCC-AV, reopen, Connect. Lo and Hi stay.
- [ ] Switch to 40M. 40M shows 40M's own Lo and Hi. Set them differently, close, reopen on 40M, Connect. They stay.
- [ ] Switch back to 20M. The 20M values are back.
- [ ] Remote Digital: WSJT-X still sees `MSCC_Remote_RX.monitor` and `MSCC_Remote_TX` (`pactl list short sinks | grep Remote`).
- [ ] Close MSCC-AV and run MSCC Stop.
