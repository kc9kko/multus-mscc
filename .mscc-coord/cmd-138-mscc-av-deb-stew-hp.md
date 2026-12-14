# cmd-138 -- First MSCC-AV Linux deb (amd64) on stew-HP: build, install, verify

> **STOP -- read first.** This brief is for **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc` (Ubuntu amd64). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Do not start MSCC-AV, the old MSCC Avalonia client, the servers, MSCC Start, or MSCC Init. Do not Connect. No radio session.** Past stew-HP deb orders (cmd-127, cmd-132, the ubuntu R12-02-0 debs) did not launch the client. This order does the same. Stew does the launch tests. Reading version strings with `strings`, `dpkg-deb`, and `ls` is fine.
> - **Never write Stew's real settings.** Read `~/.config/...` only. Do not create, change, or delete anything under `~/.config/MSCC-Avalonia`, `~/.config/MSCC-AV`, `~/.config/MSCC`, or `~/.local/mscc`. Installing the package runs its `postinst`, which is allowed.
> - **Do not touch** `~/src/mscc-station`, any other tree under `~/src`, Ron's repo `w4mmp-ron/mscc-station`, `archive/`, or the Windows folders.
> - **No new protocol commands.** The app version stays **1.8.0** (do not edit `<Version>` in the csproj). The Debian package version stays **1.8.0-3**. **Do not change `source/client/kit-versions.md`** (`kit=R12-02-0`). Do not bump any server or firmware version.
> - **Do not rebuild the Ubuntu servers and do not build the `mscc` server deb.** The Ubuntu servers do not use the client settings folder (see "Servers" below).
> - **Do not edit the client source, the build scripts, or the packaging files' contents.** The only source change in this order is the git executable bit on four packaging files (step 1).
> - Never commit `bin/`, `obj/`, `publish/`, `source/client/_build/`, `testing/**`, or any `.deb`. They are git-ignored. Do not force-add them.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **If a build fails, `pkexec apt install` fails, a process is running, or a check fails, STOP.** Write the exact message in the report. Do not work around it. Do not kill any process. Do not uninstall or reinstall by hand.
> - Stop after the report step. Write the report, commit it, and reply in chat with only the commit hash and the report path.

## What this is

cmd-135 renamed the Avalonia client to **MSCC-AV** and renamed the Linux package from `mscc-avalonia` to `mscc-av`. It changed the source only. No Linux deb has been built since. stew-HP still has `mscc-avalonia` 1.8.0-3 installed.

This order builds the first `mscc-av` amd64 deb from the current tree (which includes the cmd-137 per-band filter save fix), makes sure the executables inside the package are 0755, installs it with `pkexec apt install`, checks that it replaced `mscc-avalonia`, and puts the deb where the repo keeps Ubuntu packages.

Names after the rename:

| Item | Value |
|---|---|
| Package | `mscc-av`, `Replaces` / `Conflicts` / `Provides`: `mscc-avalonia` |
| Deb file | `mscc-av_1.8.0-3_amd64.deb` |
| Binary | `/opt/mscc-av/MSCC-AV` |
| Launcher | `/usr/bin/mscc-av` |
| Menu entry | `/usr/share/applications/mscc-av.desktop`, `Name=MSCC-AV` |
| Remote audio script | `/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`, unit `mscc-av-remote-audio.service` |
| Settings (Linux) | `~/.config/MSCC-AV/mscc-av.ini`. On first start the client copies `~/.config/MSCC-Avalonia/` into it (copy, never move) and writes the marker `~/.config/MSCC-AV/migrated-from-MSCC-Avalonia.txt`. |
| Per-band last-used (Linux) | `~/.config/MSCC/mscc-lastused.ini`. This folder did not change with the rename. |

## Findings from the read-only check (2026-12-11, stew-HP)

- **Builder.** `source/client/build/build-mscc-av-deb.ps1` (renamed from `build-mscc-avalonia-deb.ps1` in cmd-135). There is no bash equivalent. It runs under `pwsh` on Linux. It publishes self-contained `linux-x64`, stages `source/client/packaging/mscc-av/`, and writes `testing/amd64/mscc-av_<Version>_amd64.deb`. The default `-Arch` is `arm64`, so **`-Arch amd64` is required**.
- **Package modes do not depend on git modes.** The builder packs the tarballs with its own Python step, which sets `postinst` and `postrm` to 0755, and `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, `*.so`, `*.sh`, and `createdump` to 0755. The old `mscc-avalonia_1.8.0-3_amd64.deb` shows exactly that: `postinst` and `postrm` 0755, `/usr/bin/mscc-avalonia` 0755. So the git mode 100644 is not a package defect. Step 1 still fixes the git mode, because it is a small fix and it makes a plain checkout carry the right bits.
- **`pwsh`.** `/snap/bin/pwsh` fails in a sandboxed shell with `snap-confine is packaged without necessary permissions`. The same PowerShell runs directly: `/snap/powershell/current/opt/powershell/pwsh -NoProfile -Command '...'` printed `7.7.1`. Step 0 says which one to use.
- **Installed now:** `mscc` 1.0.117 amd64 and `mscc-avalonia` 1.8.0-3 amd64. Installed servers: ms-sdr 3.217, recv 3.158, trans 3.164. `~/.config/MSCC-Avalonia/` exists (with `host/` and `skins/`). `~/.config/MSCC-AV/` does not exist yet.
- **Servers.** `git grep` finds no `MSCC-Avalonia` or `MSCC-AV` in `source/servers-linux`. The Ubuntu servers keep their data in `~/.local/mscc`. Only the Windows servers had the hardcoded client folder, and cmd-135/cmd-136 covered those. **No Ubuntu server rebuild or bump.**
- **Deb folders.** cmd-132 built into `testing/amd64/`, copied the finished debs into `releases/ubuntu-amd64/`, and moved the older debs into `releases/_old/`. This order follows that.
- **Remote audio unit.** `mscc-avalonia-remote-audio.service` is enabled globally now. The new `postinst` disables it and enables `mscc-av-remote-audio.service`.

## Step 0 -- Pre-check (read-only)

1. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. (Corrected after the first run stopped here; the brief's own commit and the stop report sit on top of c71b54a.) `git log --oneline -4` shows, newest first: the commit for this correction, `5856192 cmd-138: report` (first-run stop report), `cd8b221 cmd-138: MSCC-AV amd64 deb on stew-HP brief`, `c71b54a cmd-137: ...`. `git status -sb` shows `main...origin/main [ahead 3]` and nothing behind. `git status --short` is empty. STOP if not. Overwrite `.mscc-coord/cmd-138-report.md` with the new full report (keep a one-line "First run" note that it stopped at this pre-check).
3. `.mscc-coord/cmd-137-report.md` and this brief exist.
4. Record `dpkg -l mscc mscc-avalonia mscc-av`. Expected: `mscc` 1.0.117 installed, `mscc-avalonia` 1.8.0-3 installed, `mscc-av` not installed.
5. Record `git ls-files -s source/client/packaging/mscc-av`. Expected: all `100644`.
6. `source/client/packaging/mscc-av/DEBIAN/control` says `Package: mscc-av`, `Version: 1.8.0-3`, and the three `mscc-avalonia` lines. The csproj says `<AssemblyName>MSCC-AV</AssemblyName>` and `<Version>1.8.0</Version>`.
7. Tools: `dotnet` (SDK 9.x listed), `python3`, `dpkg-deb`, `pkexec`. PowerShell: try `pwsh -NoProfile -Command '1+1'`. If it prints `2`, use `pwsh`. If it fails with the snap-confine message, use `/snap/powershell/current/opt/powershell/pwsh -NoProfile -Command '1+1'`, which must print `2`. STOP if neither works. Do not install anything.
8. No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, or `MSCC-AV` process is running (`pgrep -a`). STOP if one is. Stew stops it.
9. Record `ls -la ~/.config/MSCC-Avalonia ~/.config/MSCC` and confirm `~/.config/MSCC-AV` does not exist. Read only.

## Step 1 -- Git executable bit on the four packaging files

```
git update-index --chmod=+x -- source/client/packaging/mscc-av/DEBIAN/postinst
git update-index --chmod=+x -- source/client/packaging/mscc-av/DEBIAN/postrm
git update-index --chmod=+x -- source/client/packaging/mscc-av/usr/bin/mscc-av
git update-index --chmod=+x -- source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh
git ls-files -s source/client/packaging/mscc-av
```

The four files are `100755` afterwards. `control`, the `.desktop` file, the systemd unit, and the icons stay `100644`. No file content changes. This is committed in step 5.

## Step 2 -- Build the amd64 client deb

From the repo root, with the PowerShell found in step 0 (`pwsh` or `/snap/powershell/current/opt/powershell/pwsh`):

```
pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64
```

Output: `testing/amd64/mscc-av_1.8.0-3_amd64.deb`. STOP if `dotnet publish` fails or the file is missing. Do not retarget from `net9.0`.

Check the package without installing it:

```
dpkg-deb -f testing/amd64/mscc-av_1.8.0-3_amd64.deb Package Version Architecture Replaces Conflicts Provides
dpkg-deb -c testing/amd64/mscc-av_1.8.0-3_amd64.deb | grep -E 'usr/bin/|opt/mscc-av/MSCC-AV$|remote-audio\.sh|\.desktop$'
mkdir -p /tmp/cmd138-ctrl && dpkg-deb -e testing/amd64/mscc-av_1.8.0-3_amd64.deb /tmp/cmd138-ctrl && ls -l /tmp/cmd138-ctrl
```

Expected:
- `Package: mscc-av`, `Version: 1.8.0-3`, `Architecture: amd64`, `Replaces`, `Conflicts`, `Provides`: `mscc-avalonia`.
- `-rwxr-xr-x` on `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`. `-rw-r--r--` on the `.desktop` file.
- `/tmp/cmd138-ctrl/postinst` and `/tmp/cmd138-ctrl/postrm` are `-rwxr-xr-x`.
- No path in the package contains `mscc-avalonia` except the control fields and the cleanup lines in `postinst` / `postrm` that remove the old names. Check with `dpkg-deb -c ... | grep -i avalonia` (expect no output) and `strings` on the extracted `/opt/mscc-av/MSCC-AV.dll` for `MSCC-AV` (`dpkg-deb -x` into `/tmp/cmd138-x`, then delete `/tmp/cmd138-x` and `/tmp/cmd138-ctrl` when done).

STOP if any mode or field is wrong. Do not edit the builder.

Record the file size and `sha256sum` of the deb.

## Step 3 -- Install and verify (the standing stew-HP rule)

```
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-3_amd64.deb
```

`pkexec` shows Stew a GUI password prompt. STOP if the install fails.

Verify yourself (do not ask Stew to):
- `dpkg -l mscc mscc-av mscc-avalonia`: `mscc-av` 1.8.0-3 `ii`; `mscc-avalonia` is gone or shows `rc` (removed); `mscc` still 1.0.117.
- `ls -l /usr/bin/mscc-av /opt/mscc-av/MSCC-AV /usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all executable (`-rwxr-xr-x`). `/usr/bin/mscc-avalonia` and `/opt/mscc-avalonia` are gone. Record `command -v mscc-av`.
- `grep -E '^(Name|Exec|Icon)=' /usr/share/applications/mscc-av.desktop` shows `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`. `/usr/share/applications/mscc-avalonia.desktop` is gone.
- `head -1 /usr/bin/mscc-av` is `#!/bin/sh`, and the launcher contains `APPDIR="/opt/mscc-av"` and `MSCC-AV/host`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` is `enabled`. Record `systemctl --global is-enabled mscc-avalonia-remote-audio.service` (expected: disabled or not-found).
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` is more than 0. Do not run the binary.
- The installed servers are unchanged: `strings ~/mscc/ms-sdr | grep MSCC-VERSION` shows `ms-sdr 3.217`.
- No client or server process is running afterwards.
- `~/.config/MSCC-AV` still does not exist (nothing was launched), and `~/.config/MSCC-Avalonia` is unchanged (`ls -la --time-style=full-iso`).

## Step 4 -- Put the deb where Ubuntu packages live

1. Move `releases/ubuntu-amd64/mscc-avalonia_1.8.0-3_amd64.deb` into `releases/_old/`. Leave `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` where it is.
2. Copy `testing/amd64/mscc-av_1.8.0-3_amd64.deb` into `releases/ubuntu-amd64/`. Check that the two copies have the same `sha256sum`.
3. Leave the scratch copy in `testing/amd64/`. Do not `git add` any `.deb`.
4. Do not edit `releases/ubuntu-amd64/README.md`, `INSTALL.md`, or `CHANGELOG.md`. They still name `mscc-avalonia_1.8.0-3_amd64.deb`. The kit docs are updated at release. List this in the report as a release to-do.

## Step 5 -- Commit the mode fix

```
git add -- source/client/packaging/mscc-av/DEBIAN/postinst source/client/packaging/mscc-av/DEBIAN/postrm source/client/packaging/mscc-av/usr/bin/mscc-av source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh
git diff --cached --summary
git commit -m "cmd-138: packaging scripts and launcher executable in git (mode 100755)"
```

`git diff --cached --summary` shows four `mode change 100644 => 100755` lines and nothing else.

## Step 6 -- Report and commit it

Write `.mscc-coord/cmd-138-report.md` with:
- the pre-check results, and which PowerShell command worked
- `git ls-files -s` before and after step 1
- the build command and its result
- `dpkg-deb -f`, the `-c` mode lines, the control-file modes, size, and sha256
- the `pkexec apt install` result and every verification item from step 3
- where the deb went and what moved to `releases/_old/`
- confirmation: no launch, no Connect, no radio session, no pull, no push, no `.deb` committed, `~/.config` only read, servers not rebuilt, `kit-versions.md` not edited
- the release to-do (Ubuntu kit docs still name the old deb)
- the checklist below, copied as written

```
git add -- .mscc-coord/cmd-138-report.md
git commit -m "cmd-138: report"
```

Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-138-report.md`.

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
