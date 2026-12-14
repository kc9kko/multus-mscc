# cmd-143 -- Pi arm64 MSCC-AV kit: `mscc-av` 1.8.0-5 (arm64) built and installed on the Pi

> **STOP -- read first.** This brief is for the **Raspberry Pi only**, in `/home/pi/src/multus-mscc` (user `pi`). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stew pushed stew-HP and pulled on the Pi before this order.** Step 0 checks the exact HEAD. **STOP** if the check fails. Build does not pull, merge, or rebase.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **No code changes and no doc edits in this order.** The only file you write in the repo is `.mscc-coord/cmd-143-report.md`. Do not edit any `.cs`, `.axaml`, `.csproj`, script, `control`, `kit-versions.md`, `README.md`, `INSTALL.md`, or `CHANGELOG.md`. The control file already says `Version: 1.8.0-5` (commit `40dd2a4`).
> - **The app version stays 1.8.0.** Package `mscc-av` is **1.8.0-5** (arm64). Package `mscc` stays **1.0.116**. Pi ms-sdr stays **3.227**, recv **3.160**, trans **3.167**. The kit number is decided at release (`kit-versions.md` says `R12-02-0`; do not touch it).
> - **No server changes and no `mscc` servers deb rebuild.** Do not run `source/servers-rpi/mscc-deb/build-deb.sh`, the PortAudio packager, or `make` in the Pi server trees. Do not edit or touch `source/servers-rpi/` or `source/servers-rpi/mscc-binaries/`. Do not install `mscc_1.0.116_arm64.deb` again. The I/Q reopen waterfall freeze in `sdrcore-recv` is a known wish-list item and is **not** part of this order.
> - **The servers are running now.** This order **stops** them (step 3) and **starts** them again (step 5), with `mscc stop` and `mscc start`, and nothing else. Do not use `kill`, `pkill`, or `systemctl` on any MSCC process. If `mscc stop` leaves a server running, **STOP**.
> - **Do not start MSCC-AV. Do not Connect. No radio session.** Stew does the launch tests. If any `MSCC.Avalonia` or `MSCC-AV` process is running at the start, **STOP** and tell Stew to close it.
> - **Never write Stew's real settings.** Read `~/.config/...` only. Do not create, change, or delete anything under `~/.config/MSCC`, `~/.config/MSCC-Avalonia`, `~/.config/MSCC-AV`, or `~/.local/mscc`. Installing the package runs its `postinst`, which is allowed. The old settings folder is copied by MSCC-AV itself on its first start, which is Stew's test, not yours.
> - **Do not touch** `~/src/mscc-station`, any other tree under `~/src`, Ron's repo `w4mmp-ron/mscc-station` (read only), Solidus or Ron's other platforms (Pi 2W, Orange Pi), `archive/`, or the Windows folders. `source/servers-rpi/` is Stew's own Pi tree; you may read it.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or any `Avalonia.aip.bak-*` file.** They are Shack's. If either shows in `git status` here, leave it alone and list it in the report.
> - **Never commit** `bin/`, `obj/`, `publish/`, `_build/`, `testing/**`, any `.deb`, exe, or kit. They are git-ignored. Do not force-add them.
> - **IP rule:** 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **The `pkexec` password prompt needs Stew at the Pi desktop.** Step 4 shows a GUI password prompt on the Pi's Wayland desktop (`labwc`). Run the order from a terminal inside that desktop session (check `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`). cmd-133 used the same prompt on this Pi and it worked. If no prompt can appear (no desktop session, or `pkexec` reports no authentication agent), **STOP**. Do not fall back to `sudo`, do not edit polkit, do not install an agent.
> - **If the pre-check fails, a build fails, `mscc stop` or `mscc start` fails, `pkexec apt install` fails, or any check fails, STOP.** Write the exact message in the report. Do not work around it. Do not uninstall or reinstall by hand. A stop still ends with a stop report written and committed (step 8, item 3). If you stopped after step 3, say whether the servers are stopped or running right now.
> - **Stop after step 8.** Write the report, commit it (no push), and reply in chat with only the commit hash and `.mscc-coord/cmd-143-report.md`.

## What this is

The product was renamed from MSCC Avalonia to **MSCC-AV** on Dec 11. The Pi still has `mscc-avalonia` 1.8.0-3 installed (cmd-133). Since then the client gained the rename (cmd-135), the per-band filter fixes (cmd-137), the Remote audio lock fix and filters that follow VFO and band with a shared off-band GEN slot (cmd-139), and the Favorites header color (cmd-141). Windows (Shack and NEW-HP) and Ubuntu (stew-HP, `mscc-av` 1.8.0-5 amd64, cmd-142) are built, installed, and tested.

This order builds the same client as Pi arm64 **`mscc-av` 1.8.0-5** on the Pi, installs it over `mscc-avalonia` (the package uses Replaces, Conflicts, and Provides `mscc-avalonia`), and puts it in `releases/pi-arm64/`. It does not change the Pi servers. The pattern is cmd-133 (same build and install steps), with the new script and package names.

Facts from the Pi, read on 2026-12-12 before this brief was written:

- `mscc` 1.0.116 arm64 and `mscc-avalonia` 1.8.0-3 arm64 are installed. `mscc-av` is not installed.
- `sdrcore-recv`, `sdrcore-trans`, and `ms-sdr` run from `/home/pi/mscc/` (started by MSCC Start, parent pid 1). No client is running.
- `/usr/local/bin/mscc` is a link to `/home/pi/mscc/mscc.sh`. It takes `start`, `stop`, `status`, and `restart`. Stop order is ms-sdr, sdrcore-trans, sdrcore-recv. Start order is sdrcore-recv, sdrcore-trans, ms-sdr.
- `~/.config/MSCC` and `~/.config/MSCC-Avalonia` exist. `~/.config/MSCC-AV` does not exist yet.
- The user service `mscc-avalonia-remote-audio.service` is enabled and active (exited). PipeWire holds `MSCC_Remote_RX` and `MSCC_Remote_TX` (suspended).
- `releases/pi-arm64/` holds `mscc_1.0.116_arm64.deb` and `mscc-avalonia_1.8.0-3_arm64.deb`. `releases/_old/` holds `mscc-avalonia_1.8.0-2_arm64.deb`. `testing/arm64/` holds the `mscc-avalonia` 1.8.0-2 and 1.8.0-3 scratch debs. None are in git.
- PowerShell is `~/.local/bin/pwsh` 7.7.0 and the .NET SDK is 9.0.318 at `~/.dotnet`. The build script is `source/client/build/build-mscc-av-deb.ps1` (default `-Arch arm64`, output `testing/arm64/mscc-av_<Version>_arm64.deb`).

## Step 0 -- Pre-check (read-only)

1. `cd /home/pi/src/multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit.** `git log -1 --format=%s` prints exactly `cmd-143 brief: Pi arm64 MSCC-AV kit (mscc-av 1.8.0-5)`. `git rev-parse HEAD~1` starts with `fe1c373` (`cmd-142: report`). `git log --oneline -4` newest first: the cmd-143 brief commit, `fe1c373 cmd-142: report`, `40dd2a4 cmd-142: mscc-av deb revision 1.8.0-5`, `4bd0587 cmd-142 brief: amd64 deb 1.8.0-5 + Pi arm64 MSCC-AV kit`. `git status -sb` shows `## main...origin/main [ahead 1]` and nothing behind. `git status --short` is empty. STOP if any of this differs. Do not guess a different base. Write the stop report with the exact output.
3. These exist: `.mscc-coord/cmd-142-report.md`, `.mscc-coord/cmd-139-report.md`, `.mscc-coord/cmd-133-report.md`, this brief, `source/client/build/build-mscc-av-deb.ps1`, `source/client/packaging/mscc-av/DEBIAN/control`, `source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`, `releases/pi-arm64/mscc_1.0.116_arm64.deb`, `releases/pi-arm64/mscc-avalonia_1.8.0-3_arm64.deb`, and the folder `releases/_old/`. STOP if any is missing.
4. `grep -E '^(Package|Version|Architecture|Replaces|Conflicts|Provides):' source/client/packaging/mscc-av/DEBIAN/control` shows `mscc-av`, `1.8.0-5`, `arm64`, and `mscc-avalonia` on the three relation lines. STOP if not. Do not edit the file.
5. Versions in the tree: `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` says `Version: 1.0.116`, and `source/servers-rpi/ms-sdr-linux/source/version.h` has `VERSION_MINOR 227`. STOP if either differs. `grep -n '<Version>' source/client/src/MSCC.Avalonia/MSCC.Avalonia.csproj` prints `1.8.0` and `<TargetFramework>` is `net9.0`.
6. Tools. Set this in the shell you use for the whole order, and record that you did:
   ```
   export DOTNET_ROOT=$HOME/.dotnet
   export PATH=$HOME/.dotnet:$HOME/.local/bin:$PATH
   export DOTNET_CLI_TELEMETRY_OPTOUT=1
   ```
   Confirm: `dotnet --list-sdks` shows 9.0.318, `pwsh -NoProfile -Command '1+1'` prints `2`, and `dpkg-deb`, `readelf`, `python3`, and `pkexec` exist. `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`. STOP if any is missing. Do not apt-install anything. Do not retarget the client from net9.0.
7. `pgrep -a 'MSCC.Avalonia|MSCC-AV'` prints nothing. STOP if a client is running. Record `pgrep -a 'ms-sdr|sdrcore'` and `ps -o pid,etime,cmd -C ms-sdr,sdrcore-recv,sdrcore-trans`. **The three servers are expected to be running.** Record that.
8. Record `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av mscc-avalonia`. Expected: `mscc 1.0.116 arm64 install ok installed`, `mscc-avalonia 1.8.0-3 arm64 install ok installed`, and no `mscc-av`.
9. Record the user service and audio devices (read only): `systemctl --user status mscc-avalonia-remote-audio.service --no-pager`, `systemctl --global is-enabled mscc-avalonia-remote-audio.service`, `systemctl --global is-enabled mscc-av-remote-audio.service` (expected to fail, not installed yet), and `pactl list short sinks` and `pactl list short sources` filtered for `MSCC`.
10. Record `ls -la --time-style=full-iso ~/.config/MSCC ~/.config/MSCC-Avalonia ~/.config/MSCC-AV` (a folder that does not exist is recorded as absent). Do not create anything there.
11. Record `ls -la --time-style=full-iso releases/pi-arm64 releases/_old testing/arm64`.

## Step 1 -- Confirm the client packager does not need a servers rebuild (read-only)

Read `source/client/build/build-mscc-av-deb.ps1`. It publishes the client and packs `testing/arm64/mscc-av_<Version>_arm64.deb` from `source/client/packaging/mscc-av/`. It does not call `source/servers-rpi/mscc-deb/build-deb.sh` and does not read `source/servers-rpi/mscc-binaries/`. Record that. `git show --stat 888fa4b` lists only `MainWindow.axaml`. Record the line.

## Step 2 -- Build the arm64 deb (the servers keep running during the build)

```
pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch arm64
```

The output is `testing/arm64/mscc-av_1.8.0-5_arm64.deb`. This is a self-contained `linux-arm64` publish and takes a few minutes. STOP if `dotnet publish` fails (missing pack, NuGet error, out of memory). Write the exact error. Do not retarget to net10, do not edit the script or the project, do not install anything with apt, and do not improvise a packager. Record the warning count if the output shows one.

Check without installing:

- `dpkg-deb -f testing/arm64/mscc-av_1.8.0-5_arm64.deb Package Version Architecture Replaces Conflicts Provides` shows `mscc-av`, `1.8.0-5`, `arm64`, and `mscc-avalonia` on the three relation lines.
- `dpkg-deb -c` lists `opt/mscc-av/MSCC-AV` (`-rwxr-xr-x`), `usr/bin/mscc-av` (`-rwxr-xr-x`), `usr/share/mscc-av/bin/mscc-av-remote-audio.sh` (`-rwxr-xr-x`), the `.service` file, and `usr/share/applications/mscc-av.desktop`. Record the full mode column for those five lines.
- `dpkg-deb -e` into `/tmp/cmd143-ctrl`: `postinst` and `postrm` are `-rwxr-xr-x`. Delete `/tmp/cmd143-ctrl` afterwards.
- Extract the deb to a temp folder (`dpkg-deb -x` into `/tmp/cmd143-x`) and run `readelf -h` on the packed `opt/mscc-av/MSCC-AV`: Machine is AArch64. Delete `/tmp/cmd143-x` afterwards.
- `git diff --stat` is empty (the build changed no tracked file) and `git status --short` is empty.
- Record the size and `sha256sum`.

STOP if any field or mode is wrong. Do not edit the builder.

## Step 3 -- Stop the servers

```
mscc stop
mscc status
pgrep -a 'ms-sdr|sdrcore|MSCC.Avalonia|MSCC-AV'
```

`mscc stop` stops ms-sdr, then sdrcore-trans, then sdrcore-recv. Record the exact output. `pgrep` must print nothing afterwards. STOP if any server is still running (do not `kill` it). Do this step right before step 4 so the servers are down for as short a time as possible.

## Step 4 -- Install and verify (the standing Pi and stew-HP rule)

```
pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/mscc-av_1.8.0-5_arm64.deb
```

Use the **absolute** path (a relative path fails under `pkexec`). Install **only** this client deb. Tell Stew in chat before you run it: "The password prompt is coming up on the Pi desktop." Stew types the password in the GUI prompt. STOP if the install fails. apt removes `mscc-avalonia` as part of the replace.

Verify yourself (do not ask Stew to):

- `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av mscc-avalonia`: `mscc-av 1.8.0-5 arm64 install ok installed`; `mscc 1.0.116 arm64 install ok installed`; `mscc-avalonia` absent or `deinstall ok config-files` (`rc`). Record exactly which.
- `ls -l /usr/bin/mscc-av /opt/mscc-av/MSCC-AV /usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`. `readelf -h /opt/mscc-av/MSCC-AV` says AArch64. `ls /opt/mscc-avalonia` is gone or empty (record which).
- `grep -E '^(Name|Exec|Icon)=' /usr/share/applications/mscc-av.desktop`: `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`. `ls /usr/share/applications | grep -i mscc` (record the list; the old `mscc-avalonia.desktop` should be gone).
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` prints more than 0. **Do not run the binary.**
- `strings` (not executed) on both `$HOME/mscc/` and `/usr/share/mscc/binaries/`: `MSCC-VERSION ms-sdr 3.227`, `MSCC-VERSION sdrcore-recv 3.160`, `MSCC-VERSION sdrcore-trans 3.167`. (`strings` may print a leading `@` on the recv and trans lines; the tag text is the line above.)
- **Remote audio user service** (record each result, and do not start, restart, enable, or disable anything yourself):
  - `systemctl --global is-enabled mscc-av-remote-audio.service` and `systemctl --global is-enabled mscc-avalonia-remote-audio.service` (expected: `enabled` and `disabled` or not found, because `postinst` swaps them).
  - `systemctl --user status mscc-av-remote-audio.service --no-pager`. On stew-HP the install ran under `pkexec`, so `postinst` could not start the unit for the user (it needs `SUDO_USER`), and the unit started at the next login. Expect the same here: record whether it is active now or `inactive (dead)`. If it is not active, that is **not** a failure. Write "starts at next login" in the report.
  - `pactl list short sinks` and `pactl list short sources` filtered for `MSCC`: record whether `MSCC_Remote_RX` and `MSCC_Remote_TX` still exist from the old unit.
- `ls -la --time-style=full-iso ~/.config/MSCC ~/.config/MSCC-Avalonia ~/.config/MSCC-AV` matches the step 0 listing exactly, including every timestamp (read only). `~/.config/MSCC-AV` is still absent.

## Step 5 -- Start the servers again, the way they were

```
mscc start
mscc status
pgrep -a 'ms-sdr|sdrcore'
```

This is the same script the MSCC Start menu item runs. The three servers (sdrcore-recv, sdrcore-trans, ms-sdr) are running again and `MSCC.Avalonia` and `MSCC-AV` are not. Record the output. STOP if a server does not stay up (check `$HOME/mscc/logs/<name>.stdout`; quote the last 10 lines; do not retry in a loop). **Do not launch MSCC-AV and do not Connect.**

## Step 6 -- Put the deb where Pi packages live

1. `releases/_old/` exists. Move only `releases/pi-arm64/mscc-avalonia_1.8.0-3_arm64.deb` into it. Leave `releases/pi-arm64/mscc_1.0.116_arm64.deb` where it is.
2. Copy `testing/arm64/mscc-av_1.8.0-5_arm64.deb` into `releases/pi-arm64/`. Leave the scratch copy in `testing/arm64/`.
3. `sha256sum` and `cmp` the official copy against the scratch copy (same bytes). `dpkg-deb -f` on the official copy shows Package `mscc-av`, Version `1.8.0-5`, Architecture `arm64`. Record the sha256.
4. `git status --ignored releases/` shows the `.deb` files as ignored. `git status --short` is empty. Do not `git add` any `.deb`.
5. **Do not edit** `releases/pi-arm64/README.md`, `releases/pi-arm64/INSTALL.md`, `source/client/kit-versions.md`, or `CHANGELOG.md`. They still name `mscc-avalonia` 1.8.0-3. List that as a release to-do.

## Step 7 -- Final checks (read only)

- `pgrep -a 'MSCC.Avalonia|MSCC-AV'` prints nothing. The three servers run.
- `git status --short` is empty. `git log --oneline -1` is still the cmd-143 brief commit.
- `~/.config` listings unchanged from step 0 (record once more only if anything above ran after the step 4 check).

## Step 8 -- Report and commit

1. Write `.mscc-coord/cmd-143-report.md` with:
   - the pre-check results (step 0) with the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, the environment exports, the server pids and elapsed times, and the `dpkg-query` result before
   - the step 1 result
   - the build result, warning count, deb name, size, `sha256`, the `dpkg-deb -f` output, the mode lines, and `readelf` Machine for the packed and installed binary
   - the `mscc stop` and `mscc status` output (step 3), the exact time the password prompt was shown, and the install exit code
   - the installed versions from `dpkg-query` (mscc-avalonia: absent or `rc`), and every item verified in step 4
   - the Remote audio user service state after install, and the `MSCC_Remote_RX` and `MSCC_Remote_TX` device state (record "starts at next login" if the unit is inactive)
   - the `mscc start` and `mscc status` output (step 5) and the final server pids
   - where the deb went, and that `mscc-avalonia_1.8.0-3_arm64.deb` moved to `releases/_old/`
   - the `~/.config` listings before and after
   - the commit hash of the report
   - confirmation: no launch of MSCC-AV, no Connect, no radio session, no pull, no push, no `.deb` committed, `~/.config` only read, servers deb not rebuilt, no server code edited, `kit-versions.md` and release docs not edited, no code edited, `Avalonia.aip` and `Avalonia.aip.bak-*` untouched, no `kill`, `pkill`, or `systemctl` run on any MSCC process, `mscc-station` and `~/src` untouched
   - **release to-do:** the Pi kit docs (`releases/pi-arm64/README.md` and `INSTALL.md`), `source/client/kit-versions.md` (`pi-servers=` still names `mscc-avalonia` 1.8.0-3), the Ubuntu kit docs, the kit number, and the GitHub Release uploads are decided and done at release. Stew uploads the Pi packages (`mscc_1.0.116_arm64.deb` and `mscc-av_1.8.0-5_arm64.deb`) to the GitHub release from the Pi. Also: `mscc status` does not list `mscc-av` in its package list on the Pi (1.0.116 was built before cmd-135); that is a report-text gap and needs a servers deb rebuild at release.
   - the Stew test checklist below, copied as written
2. `git add -- .mscc-coord/cmd-143-report.md`, `git commit -m "cmd-143: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-143-report.md`.
3. **If you stopped:** write the stop report to the same path (what failed, the exact output, which steps are done, and whether the servers are running or stopped right now) and commit it with `git add -- .mscc-coord/cmd-143-report.md` and `git commit -m "cmd-143: stop report"`. Reply in chat with only the commit hash and path.

## Printable test checklist for Stew (on the Pi, after Build finishes)

Before you start: `dpkg -l mscc mscc-av` shows `mscc` 1.0.116 and `mscc-av` 1.8.0-5 (arm64). `mscc status` shows the three servers running.

**Launch and settings**
- [ ] Start **MSCC-AV** from the menu (the MSCC menu entry is named MSCC-AV now). It opens.
- [ ] Your old settings carried over (host, skin, and the sticky values). They were copied from `~/.config/MSCC-Avalonia/` into `~/.config/MSCC-AV/` on this first start. The old folder is still there, unchanged.
- [ ] Connect to 127.0.0.1 port 8888. RX audio is present.

**Favorites headers (cmd-141)**
- [ ] Open the Favorites tab. The eight column headers are the same light color as the saved favorite rows and easy to read.
- [ ] Switch skins (Classic and one other). The headers stay readable.

**Filters (cmd-137 and cmd-139)**
- [ ] VFO A on 40m and VFO B on 20m each keep their own filters when you click between them.
- [ ] Changing band with the band buttons loads that band's filters.
- [ ] Tune from 40m to AM broadcast (about 1000 kHz), shortwave, and CB. All of them share one off-band filter set. Tune back to 40m and the 40m filters return.
- [ ] Cross a band edge (7.299 to 7.301 MHz). The filters follow.
- [ ] A>B, B>A, and A<>B load the right filters.

**Remote audio (cmd-139 lock fix)**
- [ ] Turn Remote audio on, off, on, off several times. MSCC-AV stays running, no crash.
- [ ] Leave Remote audio on for a minute. It keeps running.
- [ ] `systemctl --user status mscc-av-remote-audio.service` shows active after the next login (if it was inactive right after the install).
- [ ] Known and not part of this order: switching audio paths can freeze the waterfall (the I/Q reopen item on the wish list). Selecting Phones again brings it back.

**Close and reopen**
- [ ] Close MSCC-AV and reopen it. Filters and settings are right before and after Connect.

**Then**
- [ ] Release to-do (not now): Pi kit docs, `kit-versions.md`, the kit number, and the GitHub Release uploads from the Pi at release time.
