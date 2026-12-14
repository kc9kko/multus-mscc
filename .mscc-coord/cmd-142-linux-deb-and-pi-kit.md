# cmd-142 -- MSCC-AV amd64 deb 1.8.0-5 (Favorites header fix) on stew-HP; Pi arm64 kit plan

> **STOP -- read first.** This brief is for **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc` (Ubuntu amd64). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **No code changes in this order.** The Favorites header fix (cmd-141, commit `888fa4b`) is already in the tree. The only edit allowed is the Debian package revision **1.8.0-4 to 1.8.0-5** in `source/client/packaging/mscc-av/DEBIAN/control` (step 2), plus the report. Do not edit any `.cs`, `.axaml`, `.csproj`, build script, or doc.
> - **The app version stays 1.8.0.** Do not edit `<Version>` in the csproj. Do not edit `source/client/kit-versions.md` (it says `kit=R12-02-0`; the kit number is decided at release). Do not bump any server or firmware version.
> - **The Pi is not part of this order.** Do not build, copy, or install anything for the Pi. Do not touch `source/servers-rpi/`, and do not build any `arm64` package. The Pi kit is a separate later order (see "The Pi kit" below).
> - **Do not start MSCC-AV, the servers, MSCC Start, or MSCC Init. Do not Connect. No radio session.** Stew does the launch tests.
> - **Never write Stew's real settings.** Read `~/.config/...` only. Do not create, change, or delete anything under `~/.config/MSCC-AV`, `~/.config/MSCC-Avalonia`, `~/.config/MSCC`, or `~/.local/mscc`. Installing the package runs its `postinst`, which is allowed.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or any `Avalonia.aip.bak-*` file.** They are Shack's. If either shows up in `git status` here, leave it alone and list it in the report.
> - **Do not touch** `~/src/mscc-station`, any other tree under `~/src`, Ron's repo `w4mmp-ron/mscc-station` (read only), Solidus or Ron's other platforms, `archive/`, or the Windows folders.
> - **Never commit** `bin/`, `obj/`, `publish/`, `source/client/_build/`, `testing/**`, any `.deb`, exe, or kit. Do not force-add them.
> - **IP rule:** 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **If the pre-check fails, a build fails, `pkexec apt install` fails, a client or server process is running, or any check fails, STOP.** Write the exact message in the report. Do not work around it. Do not kill any process. Do not uninstall or reinstall by hand. A stop still ends with a stop report written and committed (step 6, items 3 and 4) and a chat reply of the commit hash and path only.
> - Stop after step 6. Write the report, commit it (no push), and reply in chat with only the commit hash and `.mscc-coord/cmd-142-report.md`.

## What this is

All MSCC-AV fixes are now on Windows (Shack and NEW-HP, tested and pushed). stew-HP still has `mscc-av` 1.8.0-4 installed, which is the cmd-139 build (Remote audio lock, filters follow VFO and band, GEN off-band slot). It does not have the cmd-141 fix: the eight Favorites column headers use the row text color (`UiInputTextBrush` in `MainWindow.axaml`), so they are readable on every skin. Linux and Windows share that screen file.

This order rebuilds the amd64 deb as **1.8.0-5** so stew-HP gets the header fix, installs it with the password prompt, and puts it in `releases/ubuntu-amd64/`. It is the same recipe as cmd-139 steps 5 to 7, with no code change.

## The Pi kit (decided by the read-only check on 2026-12-12; nothing to do in this order)

Facts found, for the next order:

- The Pi kit is two packages: `mscc_1.0.116_arm64.deb` (servers ms-sdr 3.227, recv 3.160, trans 3.167) and the client (`mscc-avalonia_1.8.0-3_arm64.deb` today). Both live in `releases/pi-arm64/` **on the Pi** (`/home/pi/src/multus-mscc`). Debs are not in git, and Shack and the NAS do not carry Linux packages. Stew uploads the Pi packages to the GitHub release from the Pi.
- Every earlier Pi package (R12-02-0 servers and client, and cmd-133's client) was built **on the Pi itself** by a Build running on the Pi: the client with `pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch arm64` (a self-contained `linux-arm64` `dotnet publish`, a few minutes), then installed with `pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/<deb>` (absolute path) and verified with `dpkg -s`.
- No Pi source changed since the 1.0.116 servers build except two cmd-135 text edits (`INSTALL-FOR-PI.md` and `mscc-status-report` package list). No server code changed. **The Pi order builds only the client** (`mscc-av_1.8.0-5_arm64.deb`). The servers deb `mscc_1.0.116` stays. The I/Q reopen freeze is on the wish list, so there is no server change.
- The Pi clone is at `bedd03b`, clean, equal to `origin/main`, with pwsh 7.7.0 and .NET SDK 9.0.318 installed. Its servers are running now (`mscc stop` before the Pi order). The Pi has `mscc-avalonia` 1.8.0-3 installed; `mscc-av` 1.8.0-5 replaces it (Replaces, Conflicts, Provides).
- Order of events: this order, then Stew's launch tests and push from stew-HP, then Stew pulls on the Pi, then the Pi order (cmd-143) is written on the Pi so its Build can start without a pull of its own. The Pi deb uses the same revision, **1.8.0-5**, from the control file this order commits. The kit number is decided at release. `kit-versions.md` and the Pi and Ubuntu release docs (`README.md`, `INSTALL.md`, `CHANGELOG.md`) are left for the release pass.
- Not part of this order, for Stew to decide at release: the packaged `mscc-status-report` in `mscc` 1.0.117 (Ubuntu, installed here) and 1.0.116 (Pi) was built before cmd-135, so `mscc status` does not list `mscc-av` in its package list. It is a report-text gap only. Fixing it needs a servers deb rebuild with a new version number.

## Step 0 -- Pre-check (read-only)

1. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit.** Run `git log -1 --format=%s`. It prints exactly `cmd-142 brief: amd64 deb 1.8.0-5 + Pi arm64 MSCC-AV kit`. Run `git rev-parse HEAD~1`. It starts with `bedd03b` (the cmd-141 report). Run `git log --oneline -3`. Newest first: the cmd-142 brief commit, `bedd03b cmd-141: report`, `888fa4b cmd-141: Favorites column headers use the row text color (UiInputTextBrush)`. `git status -sb` shows `## main...origin/main [ahead 1]` and nothing behind. `git status --short` is empty. STOP if any of this differs. Do not guess a different base. Write the stop report with the exact output.
3. `.mscc-coord/cmd-141-report.md`, `.mscc-coord/cmd-139-report.md`, and this brief exist.
4. Record `dpkg -l mscc mscc-av mscc-avalonia`. Expected: `mscc` 1.0.117 `ii`, `mscc-av` 1.8.0-4 `ii`, `mscc-avalonia` gone or `rc`.
5. Tools: `dotnet` (SDK 9.x), `python3`, `dpkg-deb`, `pkexec`. PowerShell: on this machine `pwsh` (the snap shim at `/snap/bin/pwsh`) fails with a snap-confine error. Use the direct path: `/snap/powershell/current/opt/powershell/pwsh -NoProfile -Command '1+1'` must print `2`. (If plain `pwsh -NoProfile -Command '1+1'` prints `2`, use that.) Record which one you used. STOP if neither works.
6. No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, or `MSCC-AV` process runs (`pgrep -a`). STOP if one does. Stew stops it.
7. Record `ls -la --time-style=full-iso ~/.config/MSCC ~/.config/MSCC-AV ~/.config/MSCC-Avalonia` (read only; a folder that does not exist is recorded as absent).

## Step 1 -- Confirm the cmd-141 fix is in the tree (read-only)

1. `git show --stat 888fa4b` shows only `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml` (plus nothing else). Record the line.
2. In `MainWindow.axaml` the eight Favorites column header `TextBlock` lines use `UiInputTextBrush`. Record the line numbers and the count. STOP if they do not.

## Step 2 -- Bump the deb revision and build the amd64 deb

1. In `source/client/packaging/mscc-av/DEBIAN/control` change the line `Version: 1.8.0-4` to `Version: 1.8.0-5`. Change nothing else in the file. The builder reads the version from this line.
2. From the repo root, with the PowerShell from step 0: `<pwsh> -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64`. **`-Arch amd64` is required** (the default is arm64). Output: `testing/amd64/mscc-av_1.8.0-5_amd64.deb`. STOP if the publish fails or the file is missing. Record the build warning count if the output shows one.
3. Check it without installing: `dpkg-deb -f testing/amd64/mscc-av_1.8.0-5_amd64.deb Package Version Architecture Replaces Conflicts Provides` shows `mscc-av`, `1.8.0-5`, `amd64`, and the three `mscc-avalonia` lines. `dpkg-deb -c ...` shows `-rwxr-xr-x` on `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`. `dpkg-deb -e` into `/tmp/cmd142-ctrl`: `postinst` and `postrm` are `-rwxr-xr-x`. Delete `/tmp/cmd142-ctrl` afterwards. STOP if any field or mode is wrong. Do not edit the builder.
4. Record the size and `sha256sum`.
5. `git status --short` shows only ` M source/client/packaging/mscc-av/DEBIAN/control`. STOP if anything else is listed (build output must be ignored by git).

## Step 3 -- Install and verify (the standing stew-HP rule)

`pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-5_amd64.deb`

Use the absolute path. `pkexec` shows Stew a GUI password prompt. STOP if the install fails. Verify yourself (do not ask Stew to):
- `dpkg-query -W -f='${Package} ${Version} ${Status}\n' mscc mscc-av mscc-avalonia`: `mscc-av 1.8.0-5 install ok installed`; `mscc` still 1.0.117; `mscc-avalonia` absent or `rc`.
- `ls -l /usr/bin/mscc-av /opt/mscc-av/MSCC-AV /usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`.
- `grep -E '^(Name|Exec|Icon)=' /usr/share/applications/mscc-av.desktop`: `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` prints `enabled`.
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` is more than 0. Do not run the binary.
- `strings ~/mscc/ms-sdr | grep MSCC-VERSION` still shows `ms-sdr 3.217`.
- No client or server process runs. The `~/.config` folders you recorded in step 0 are unchanged (`ls -la --time-style=full-iso`, read only).

## Step 4 -- Put the deb where Ubuntu packages live

1. Move `releases/ubuntu-amd64/mscc-av_1.8.0-4_amd64.deb` into `releases/_old/`. Copy `testing/amd64/mscc-av_1.8.0-5_amd64.deb` into `releases/ubuntu-amd64/`. Check both copies of -5 have the same `sha256sum`. Leave the scratch copy in `testing/amd64/`. `mscc_1.0.117_amd64.deb` stays where it is. Do not `git add` any `.deb`.
2. Do not edit `README.md`, `INSTALL.md`, or `CHANGELOG.md` in `releases/ubuntu-amd64/`, or `kit-versions.md`. They name older debs. List "Ubuntu and Pi kit docs, and `kit-versions.md` package lines, still name 1.8.0-3 and need the release update" as a release to-do.
3. `git status --short` still shows only the `control` change.

## Step 5 -- Commit the control bump

`git add -- source/client/packaging/mscc-av/DEBIAN/control`. `git diff --cached` shows one line changed (`Version:`). `git commit -m "cmd-142: mscc-av deb revision 1.8.0-5"`. Record the hash.

## Step 6 -- Report and commit

1. Write `.mscc-coord/cmd-142-report.md` with:
   - the pre-check results (step 0) with the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, and which PowerShell command worked
   - the step 1 result (the `888fa4b` stat and the header lines)
   - the build result and warning count if shown
   - the deb name, size, `sha256`, the `dpkg-deb -f` output, the installed versions from `dpkg-query`, and every item verified in step 3
   - where the deb went and what moved to `releases/_old/`
   - the commit hashes: control commit and report commit
   - confirmation: no launch, no Connect, no radio session, no pull, no push, no `.deb` committed, `~/.config` only read, servers not rebuilt, `kit-versions.md` not edited, no code edited, nothing built or installed for the Pi, `Avalonia.aip` and `Avalonia.aip.bak-*` untouched
   - the release to-do (kit docs and `kit-versions.md`) and the follow-up to-do: the Pi arm64 client deb 1.8.0-5 (a Pi order, written on the Pi after Stew pushes and pulls there)
   - the Stew test checklist below, copied as written
2. `git add -- .mscc-coord/cmd-142-report.md`, `git commit -m "cmd-142: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-142-report.md`.
3. **If you stopped:** write the stop report to the same path (what failed, the exact output, which steps are done), and commit it with `git add -- .mscc-coord/cmd-142-report.md` and `git commit -m "cmd-142: stop report"`. If the control file is already edited and not committed, say so in the report and leave it uncommitted (do not reset it). Reply in chat with only the commit hash and path.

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
