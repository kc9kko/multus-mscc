# cmd-145 -- Ubuntu servers: keep the I/Q streams open across audio switches (recv 3.161, trans 3.168, mscc 1.0.118)

> **STOP -- read first.** This brief is for **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc` (user `stew`). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 11.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-145-report.md`.
> - **Scope is `source/servers-linux/` only.** Do not touch `source/servers-rpi/` (the Pi fix is cmd-144, already done) or `source/servers-windows/` (the Windows port is a later order). Do not touch `source/client/`, `source/firmware/`, or Ron's platforms. Never modify `w4mmp-ron/mscc-station` or `~/src/mscc-station` (read only).
> - **No new protocol commands.** No new client messages, no pop-ups, no new reply fields. **The app version stays 1.8.0.** The kit number is not touched (`kit-versions.md` stays as it is). Package `mscc-av` stays 1.8.0-5 and is not rebuilt or reinstalled. Ubuntu ms-sdr stays 3.217.
> - **Root-cause fix. No workarounds, no fallbacks, no retries, no pop-up warnings.** The fix is the exact code of the Pi commit `df5b62b`, applied to the Ubuntu tree. Do not add a retry loop, a fallback device, or a second attempt anywhere. Do not write new code beyond what step 2, step 3 and step 4 name.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Edit only these tracked files.** In `source/servers-linux/`: `recv/sources/main.c`, `recv/sources/extern.h`, `trans/sources/main.c`, `trans/sources/udp_thread.c`, `trans/sources/extern.h`, and `packaging/mscc/packaging/DEBIAN/control` (the `Version:` line only). Then the report file. Nothing else.
> - **Destructive git steps (discard, clean, reset, force) need Stew's OK first.** None is planned in this order. If you need one, STOP.
> - **Never commit** `bin/`, `obj/`, `publish/`, `testing/**`, any `.deb`, any ELF, any `.o`, or any kit. They are git-ignored. Do not force-add them.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or any `Avalonia.aip.bak-*` file.** If either shows in `git status`, leave it alone and list it in the report.
> - **Do not touch `~/.config` or Stew's real data.** Read only. Do not create, change, or delete anything under `~/.config` or `~/.local/mscc` by hand (the servers write their own logs there). Never write into `~/mscc` by hand: the only way new server binaries reach `~/mscc` is the deb install in step 8.
> - **IP rule, Stew's words:** "I don't mind 192.168 being visible but beyond that it needs to be masked." 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN` (Tailscale 100.x, 10.x, public). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **Do not change any PipeWire, PulseAudio, WirePlumber, ALSA or systemd setting.** Read only.
> - **Do not start MSCC-AV. Do not Connect. No client test.** Stew runs the tests. If `MSCC.Avalonia` or `MSCC-AV` is running in step 0, STOP and tell Stew to close it.
> - **Servers are started and stopped only with `mscc stop` and `mscc start`.** No `kill`, `pkill`, or `systemctl` on any MSCC process from you. (The package's own `postinst` stops any server that is still running during the install; that is the package, not you.)
> - **The `pkexec` password prompt needs Stew at the stew-HP desktop.** Run the order from a terminal inside that desktop session (`echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`). If no prompt can appear, STOP. Do not fall back to `sudo`, do not edit polkit.
> - **If the pre-check fails, a patch does not apply, a build fails, a check fails, `mscc stop` or `mscc start` fails, or `pkexec apt install` fails, STOP.** Write the exact message in the report. Do not work around it. Do not uninstall or reinstall by hand. If you stop with edits in the tree, leave them uncommitted, list them with `git status --short` and `git diff --stat` in the report, and say whether the servers are stopped or running right now. A stop ends with a stop report written and committed (step 11, item 3).

## What this is

The Pi fix of today (cmd-144, code commit `df5b62b`, report `24ccc28`) is working: on the Pi the radio's I/Q stream now opens once and stays open, and an audio switch closes and opens only the playback stream (recv) or the mic stream (trans). Stew tested it on the Pi and the spectrum no longer freezes.

The Ubuntu servers still have the old design. Every audio switch makes `sdrcore-recv` and `sdrcore-trans` close the radio's USB sound device (`Multus IQ: USB Audio (hw:N,0)`, 96000 Hz) and open it again in the same second. When the two reopens collide, one fails with `PA -9999 'Unanticipated host error'` and the I/Q stops until the next good switch. That is the spectrum freeze. stew-HP's logs from 2026-12-12 `09:57` show no failure (0 `FAILED` lines in both logs); the design is the same as the Pi's, so the fix is ported to keep Ubuntu and Pi identical.

**The fix, definitely:** the I/Q stream opens once at server start and stays open. An audio switch closes and opens only the playback stream (recv) or the mic stream (trans). Nothing touches the radio's USB device during a switch. Remote opens no mic. The Digital mic open that fails no longer re-opens a "no mic" stream; the failure is logged with the device name. `Sleep(80)` is gone. The full design is in `.mscc-coord/cmd-144-brief.md` ("The design", recv items 1 to 12, trans items 1 to 12). Read it. This order applies the same code.

## What was read on stew-HP (2026-12-12, before this brief was written)

- The Ubuntu `recv/sources/main.c`, `trans/sources/main.c` and `trans/sources/udp_thread.c` are the Pi files as they were before `df5b62b`, with these differences only: recv `main.c` has a three-line empty `Print_Message_Box()` stub (about line 472) and some unused local variables in `main()`; trans `main.c` and `udp_thread.c` have unused local variables (`key`, `temp`, `mode`, `watts`, `mic_muted`, `stream_running`, `freq`) and the word "Pi" in a few comments. No function, log line or call site that the fix touches differs.
- **The Pi patch applies to the Ubuntu files as is.** On 2026-12-12 the three patches were checked with `git apply --check` and then applied and compiled in a scratch copy under `/tmp` (deleted afterwards): each applied cleanly (offsets of 3 to 6 lines), `sdrcore-recv` and `sdrcore-trans` built with exit 0, and the warning counts did not change: **recv 18 and trans 19, the same as the unedited tree** (counted with `grep -c 'warning:'` on the make log, the same way `build-servers-deb.sh` counts).
- The `extern.h` files do not match the Pi's (Ubuntu says recv `VERSION_MINOR 158`, trans `164`; the Pi was 160 and 167 before the fix), so they are edited by hand in steps 2 and 3. The Ubuntu code already carries the Pi's later changes (FM squelch, CTCSS, stored CW carrier); only the version labels lag. The fixed Ubuntu servers take the same numbers as the Pi's fixed servers.
- **Version numbers, definitely:** `sdrcore-recv` **3.158 to 3.161**. `sdrcore-trans` **3.164 to 3.168**. Package `mscc` **1.0.117 to 1.0.118** (the control file says `Version: 1.0.117` and the installed package is 1.0.117; `apt` does not replace a package of the same number, so the revision must go up). `ms-sdr` stays 3.217.
- **Every operator output and mic on stew-HP already takes the two-stream path** (`rate plan: ... dual=1 resample=1` in every start in today's logs, for the ALC3227 speaker and mic, VirtualA and VirtualB.monitor). The fix deletes the full-duplex branch; on stew-HP no start uses it today, so no audio path on this laptop changes. A device that supports 96000 Hz and used to open full duplex now goes through the ring and the ring bypass. That is the same behavior the Pi already runs.
- The deb is built by one script: `source/servers-linux/build/build-servers-deb.sh`. It builds PortAudio, `ms-sdr`, `recv` and `trans` from copies in a temp folder, packs `testing/amd64/mscc_<version>_amd64.deb` with the version from `packaging/mscc/packaging/DEBIAN/control`, and never writes into `~/mscc`. It does not bump any version.
- The package `postinst` asks "Continue? [y/N]" on `/dev/tty` only when a server is running. Step 7 stops the servers first, so no question appears.
- At about 13:30 ET on 2026-12-12: no `ms-sdr`, `sdrcore-recv` or `sdrcore-trans` is running, no client is running, and `lsusb` shows no `16c0:05dc` (the radio is not plugged into stew-HP). `~/mscc` holds the 3.158 / 3.164 / 3.217 binaries. `mscc 1.0.117 amd64` and `mscc-av 1.8.0-5 amd64` are installed.

## Step 0 -- Pre-check (read-only)

1. `cd /home/stew/Documents/GitHub/multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit, or this order's own earlier commits on a resume.** On a fresh start `git log -1 --format=%s` prints exactly `cmd-145: brief - port keep-I/Q-open audio switch fix to servers-linux` and `git rev-parse HEAD~1` starts with `24ccc28` (`cmd-144: report`). **On a resume only:** the newest entries of `git log --format=%s -3` are, newest first, an optional `cmd-145: stop report`, then an optional `cmd-145: keep I/Q streams open across audio switches (Ubuntu recv 3.161, trans 3.168, mscc 1.0.118)`, then the brief subject above, and the commit after the brief starts with `24ccc28`. Record `git log --oneline -5` in the report. `git status -sb` shows `## main...origin/main` with `[ahead N]` for the commits of this order only (1 on a fresh start) and never `behind`. `git status --short` is empty on a fresh start (on a resume it lists only the files this order already edited). STOP if any of this differs. Do not guess a different base.
3. These exist: `.mscc-coord/cmd-144-brief.md`, `.mscc-coord/cmd-144-report.md`, this brief, `source/servers-linux/build/build-servers-deb.sh`, `source/servers-linux/packaging/mscc/build-deb.sh`, `source/servers-linux/packaging/mscc/packaging/DEBIAN/control`, `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb`, the folder `releases/_old/`. `git cat-file -t df5b62b` prints `commit`. STOP if any is missing.
4. Versions in the tree (fresh start): `packaging/mscc/packaging/DEBIAN/control` says `Version: 1.0.117`. `VERSION_MINOR` is `158` in `recv/sources/extern.h` and `164` in `trans/sources/extern.h`. `ms-sdr/source/version.h` has `VERSION_MINOR 217`. STOP if any differs.
5. Tools: `gcc`, `g++`, `make`, `dpkg-deb`, `readelf`, `pkexec`, `python3`, `pkg-config` exist; `uname -m` prints `x86_64`; `dpkg -s libpulse-dev libasound2-dev libusb-1.0-0-dev` shows all three installed; `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`. STOP if any is missing. Do not apt-install anything.
6. `pgrep -a 'MSCC.Avalonia|MSCC-AV'` prints nothing. STOP if a client is running.
7. Record, read only: `ps -o pid,etime,cmd -C ms-sdr,sdrcore-recv,sdrcore-trans` (servers running or not), `lsusb | grep -i 16c0:05dc` and `arecord -l | grep -i multus` (radio present or not), `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av mscc-avalonia` (expected `mscc 1.0.117 amd64 install ok installed` and `mscc-av 1.8.0-5 amd64 install ok installed`), `strings ~/mscc/sdrcore-recv | grep MSCC-VERSION` (3.158), `strings ~/mscc/sdrcore-trans | grep MSCC-VERSION` (3.164), `strings ~/mscc/ms-sdr | grep MSCC-VERSION` (3.217), `ls -la --time-style=full-iso ~/.local/mscc/*.ini ~/.config/MSCC ~/.config/MSCC-AV` (saved for the comparison in step 8), and `ls -la --time-style=full-iso releases/ubuntu-amd64 releases/_old`.
8. Record that `git status --short` is empty.

## Step 1 -- Read the code sites and check the patches (read-only)

1. Open the sites and record the actual line numbers in the report. recv `recv/sources/main.c`: the `sdrAudioCallback` prototype (about line 103) and definition (about 405), `gNumNoInputs` (119), `g_split_streams` (131), `stream_out` (132), `digi_ring_reset` (156), `sdrIqOnlyCallback` (430), `sdrPlayOnlyCallback` (449), `manage_stream_close_all` (506), `manage_stream_locked` (535, static `started` at 538, full-duplex branch about 713 to 750, `Sleep(80)` at 776), startup log `Opening FULL-DUPLEX stream` (1219), shutdown `manage_stream_close_all()` (1250). trans `trans/sources/main.c`: `g_split_streams` (148), `stream_mic` (149), `mic_ring_reset` (172), `mic_ring_begin_block` (191), `sdrAudioCallback` (440), `sdrMicOnlyCallback` (486), `sdrIqPlayOnlyCallback` (512), `manage_stream_close_all` (545), `open_start_stream_once` (569), `manage_stream_locked` (872, static `stream_running` at 875, `Sleep(80)` at 933), startup (1292 to 1340), shutdown `Pa_CloseStream(stream)` (1359). trans `trans/sources/udp_thread.c`: Digital case of `CMD_SET_AUDIO_DEVICE` (about 582 to 589, the fallback `manage_stream(1, -1, 2)` at 588), Remote case (about 647 to 650), `CMD_SET_MAIN_MODE` Digital branch (about 1466 to 1492, the R-DIGITAL voice call at 1482).
2. `grep -nw 'stream\|stream_out\|stream_mic' source/servers-linux/recv/sources/*.c source/servers-linux/trans/sources/*.c`, leaving out `main.c`, `portaudio.h`, comment lines, and the `*.bak*`, `*.copy`, `driver-old.c`, `vu-old.c` and `sdrcore*.c` files in `trans/sources/` that the Makefile does not build (check `trans/Makefile` for the real source list). The only users of `stream` outside `main.c` are `recv/sources/cw_carrier_rx.c` and `trans/sources/cw_carrier.c` (`Pa_IsStreamActive`, `Pa_StopStream`, `Pa_StartStream` under `g_stream_lock`). STOP if a user of `stream`, `stream_out` or `stream_mic` exists that this brief does not name; write what you found.
3. Run the three patch checks of steps 2 and 3 with `git apply --check -v` instead of `git apply -v`. Each must report that the patch applies (offsets are fine). STOP if any one does not apply; write its output.

## Step 2 -- Edit recv (the Pi patch, then the version)

1. Apply the Pi patch for `main.c`. From the repo root:

```
git show df5b62b -- source/servers-rpi/SDRcore-recv-linux/sources/main.c \
  | sed 's#source/servers-rpi/SDRcore-recv-linux#source/servers-linux/recv#g' \
  | git apply -v
```

   It must print `Applied patch source/servers-linux/recv/sources/main.c cleanly.` and exit 0. `git apply` changes only the working tree; it stages nothing. Do not apply the Pi `extern.h` hunk (the Ubuntu line differs); step 2 item 2 does it by hand.
2. **Version.** In `source/servers-linux/recv/sources/extern.h` change `#define VERSION_MINOR 158` to `#define VERSION_MINOR 161` and put this text first in that line's comment, before `3.158 (2026-11-30)`, followed by a space: `3.161 (2026-12-12): the I/Q input stream opens once at start and stays open; an audio switch closes and opens only the playback stream, so nothing reopens the radio's USB device on a switch (no more I/Q OpenStream -9999 freeze). Playback open failures are logged with the device name. Same code as Pi 3.161; the Ubuntu tree already had the Pi 3.159 and 3.160 changes under the 3.158 label.` Do not change `VERSION_MAJOR`. Do not change any other line of `extern.h`.
3. What the patch does in recv (the same as cmd-144 recv items 1 to 11): the full-duplex branch and `sdrAudioCallback` are deleted; `stream` is always the I/Q input (`sdrIqOnlyCallback`), `stream_out` is always playback (`sdrPlayOnlyCallback`); new static functions `iq_open_locked()`, `play_open_locked()`, `play_close_locked()` and `digi_ring_reset_reader()`; `manage_stream(1, ...)` opens the I/Q stream if it is not open and then the playback stream; `manage_stream(0, ...)` closes only the playback stream; `manage_stream_close_all()` (shutdown only) closes playback, then I/Q; `Sleep(80)` is deleted; the startup log text becomes "Opening I/Q stream and speaker stream". `recv/sources/udp_thread.c` is **not** changed.

## Step 3 -- Edit trans (the Pi patches, then the version)

1. Apply the Pi patches for `main.c` and `udp_thread.c`. From the repo root:

```
git show df5b62b -- source/servers-rpi/SDRcore-trans-linux/sources/main.c \
  | sed 's#source/servers-rpi/SDRcore-trans-linux#source/servers-linux/trans#g' \
  | git apply -v
git show df5b62b -- source/servers-rpi/SDRcore-trans-linux/sources/udp_thread.c \
  | sed 's#source/servers-rpi/SDRcore-trans-linux#source/servers-linux/trans#g' \
  | git apply -v
```

   Each must print `Applied patch ... cleanly.` and exit 0. Do not apply the Pi `extern.h` hunk.
2. **Version.** In `source/servers-linux/trans/sources/extern.h` change `#define VERSION_MINOR 164` to `#define VERSION_MINOR 168` and put this text first in that line's comment, before `3.164 (2026-11-30)`, followed by a space: `3.168 (2026-12-12): the I/Q output stream opens once at start and stays open; an audio or mode switch closes and opens only the mic stream (none for Remote, TUNE and CW), so nothing reopens the radio's USB device on a switch. Mic open failures are logged with the device name. Same code as Pi 3.168; the Ubuntu tree already had the Pi 3.165 to 3.167 changes under the 3.164 label.` Do not change `VERSION_MAJOR`. No other line of `extern.h` changes.
3. What the patches do in trans (the same as cmd-144 trans items 1 to 11): the output-only and full-duplex branches and `sdrAudioCallback` are deleted; `stream` is always the I/Q output (`sdrIqPlayOnlyCallback`), `stream_mic` is always the mic (`sdrMicOnlyCallback`); new static functions `iq_open_locked()`, `mic_open_locked()`, `mic_close_locked()`, `mic_ring_request_flush()`; `manage_stream(1, device < 0, ...)` means "I/Q open, no mic"; `manage_stream(0, ...)` closes only the mic stream; `manage_stream_close_all()` (shutdown only) closes mic, then I/Q; `Sleep(80)` is deleted; the shutdown block in `main()` calls `manage_stream_close_all()`. In `udp_thread.c`: the Remote case of `CMD_SET_AUDIO_DEVICE` and the R-DIGITAL voice branch of `CMD_SET_MAIN_MODE` call `manage_stream(1, -1, 2)` (Remote opens no mic), and the fallback `manage_stream(1, -1, 2)` after a failed Digital mic open is deleted; its log line now reads "digital mic open FAILED (status %d); I/Q keeps running, no mic". The existing "retry open with 2 channels" logic and the `alt_rates` loop stay exactly as they are. The existing startup fallback in `main()` (the `manage_stream(1, -1, 2)` after a failed startup mic open, and the "Digital mic not found" operator-mic fallback) is existing code and stays as it is.

## Step 4 -- Package version

In `source/servers-linux/packaging/mscc/packaging/DEBIAN/control` change `Version: 1.0.117` to `Version: 1.0.118`. No other line changes.

## Step 5 -- Static audit, then build the deb

1. **Static audit (record each result):**
   - `git status --short` lists exactly the six files named in the STOP notes and nothing else. `git diff --stat` is recorded (the Pi commit was 501 insertions and 650 deletions in the same two `main.c` files, `udp_thread.c`, two `extern.h` and `control`; Ubuntu is within a few lines of that).
   - recv `main.c`: `grep -n 'Pa_OpenStream(&stream,'` shows exactly one hit, inside `iq_open_locked` (about line 550). `grep -n 'Pa_CloseStream(stream)'` shows hits only in `manage_stream_close_all` (about 506) and `iq_open_locked` (rate or device change about 529, StartStream failure about 563); none in `manage_stream_locked` or `play_close_locked`. `grep -n 'sdrAudioCallback\|Sleep(80)'` shows nothing.
   - trans `main.c`: `Pa_OpenStream(&stream,` shows exactly one hit, inside `iq_open_locked` (about 576). `Pa_CloseStream(stream)` shows hits only in `manage_stream_close_all` (about 536) and `iq_open_locked` (about 558 and 590). `sdrAudioCallback` and `Sleep(80)` show nothing.
   - `git diff -U0 -- <the six files> | grep '^+' | grep -i 'retry\|fallback'` shows nothing you added. The only matches allowed are the two strings that already existed and moved with the rewrite: `manage_stream. dual: mic retry OK rate=%.0f` and `manage_stream. retry open with 2 channels`.
2. **Build.** From the repo root run `source/servers-linux/build/build-servers-deb.sh` (no arguments, no `sudo`). It takes several minutes (it builds PortAudio first). It must exit 0 and write `testing/amd64/mscc_1.0.118_amd64.deb`. Its output includes the `warnings` lines and `arch: x86-64 OK`. Record: the `ms-sdr`, `recv` and `trans` warning counts. **Expected: recv 18 and trans 19, the same as the unedited tree.** If either count is higher, list the new warnings in the report (a higher count is not a STOP by itself; a compile or link error is). `ms-sdr` is not edited; record its count. Ignore the script's last line ("Install: sudo apt install"); step 8 is the install.
3. **Check the deb without installing it.** `dpkg-deb -f testing/amd64/mscc_1.0.118_amd64.deb Package Version Architecture` gives `mscc`, `1.0.118`, `amd64`. `dpkg-deb -c` lists `usr/share/mscc/binaries/ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `psoc-bootloader`, `mscc.sh`, and `usr/local/lib/libportaudio.so.2`. Extract to `/tmp/cmd145-x` with `dpkg-deb -x` and run `strings` (do not execute the binaries) on the three packed servers: `MSCC-VERSION ms-sdr 3.217`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`. STOP if any differs. `readelf -h` on the three: `Machine: Advanced Micro Devices X86-64`. `readelf -d` on recv and trans shows RUNPATH or RPATH `/usr/local/lib`. Delete `/tmp/cmd145-x`. Record the deb size and `sha256sum`.
4. `git status --short` still lists exactly the six files. STOP if anything else shows (the build script writes only under `testing/amd64/` and `/tmp`).

## Step 6 -- Commit the code (before the install)

`git add -- source/servers-linux/recv/sources/main.c source/servers-linux/recv/sources/extern.h source/servers-linux/trans/sources/main.c source/servers-linux/trans/sources/udp_thread.c source/servers-linux/trans/sources/extern.h source/servers-linux/packaging/mscc/packaging/DEBIAN/control`, then `git commit -m "cmd-145: keep I/Q streams open across audio switches (Ubuntu recv 3.161, trans 3.168, mscc 1.0.118)"`. No push. Record the hash.

## Step 7 -- Stop the servers (only if they run)

Run `mscc status` and `pgrep -a 'ms-sdr|sdrcore'` and record the output. If any server is running, run `mscc stop`, then `mscc status` and `pgrep -a 'ms-sdr|sdrcore|MSCC.Avalonia|MSCC-AV'`. `pgrep` must print nothing afterwards. STOP if a server is still running (do not `kill` it). If no server was running, write "no server was running" and go on. Do this right before step 8.

## Step 8 -- Install and verify (the standing stew-HP rule)

Tell Stew in chat before you run it: "The password prompt is coming up on the stew-HP desktop." Then:

```
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc_1.0.118_amd64.deb
```

Use the **absolute** path. Install **only** this deb. Stew types the password in the GUI prompt. Record the exact time the prompt was shown and the exit code. STOP if the install fails. Verify yourself (do not ask Stew to):

- `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av`: `mscc 1.0.118 amd64 install ok installed` and `mscc-av 1.8.0-5 amd64 install ok installed`.
- `strings` (do not execute) on `/usr/share/mscc/binaries/` and on `$HOME/mscc/` for all three: `MSCC-VERSION ms-sdr 3.217`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`. `sha256sum` of `$HOME/mscc/sdrcore-recv` equals `/usr/share/mscc/binaries/sdrcore-recv` (same for trans).
- `ldd $HOME/mscc/sdrcore-recv | grep portaudio` and the same for trans show `/usr/local/lib`.
- `ls -la --time-style=full-iso ~/.local/mscc/*.ini ~/.config/MSCC ~/.config/MSCC-AV` matches the listing recorded in step 0 (the install seeds `~/.local/mscc` only when it is missing or empty, so nothing there changes). Record both listings and say they match.
- `pactl list cards short` (read only) is recorded. Do not change any audio setting.

## Step 9 -- Start the servers and check them (only if the radio is plugged in)

- **If `lsusb | grep -i 16c0:05dc` prints the radio and `arecord -l` lists a card named `Multus IQ`:** run `mscc start`, `mscc status`, `pgrep -a 'ms-sdr|sdrcore'`. All three servers (`sdrcore-recv`, `sdrcore-trans`, `ms-sdr`) run. STOP if one does not stay up (quote the last 10 lines of `$HOME/mscc/logs/<name>.stdout`; no retry loop). Then read the new logs (read only; they are rewritten at every server start, so everything in them is from this start):
  - `grep -n 'I/Q OPEN OK\|PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log`: one `I/Q OPEN OK` line and one `PLAY OPEN OK` line.
  - `grep -n 'I/Q OPEN OK\|MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log`: one `I/Q OPEN OK` line, and one `MIC OPEN OK` line if an operator mic is configured.
  - `grep -c 'FAILED' ~/.local/mscc/sdrcore-recv.log ~/.local/mscc/sdrcore-trans.log`: 0 in both.
  - STOP if any of these three checks differs. Write the lines.
- **If the radio is not plugged in:** do not start the servers (`sdrcore-recv` cannot open the radio's I/Q stream without it). Write "radio not present; servers not started; log checks left to Stew's checklist". This is not a STOP.

**Do not launch MSCC-AV and do not Connect.** Do not send any command to the servers. Stew runs the audio-switch tests.

## Step 10 -- Put the deb where Ubuntu packages live

1. Move only `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` into `releases/_old/`. Leave `releases/ubuntu-amd64/mscc-av_1.8.0-5_amd64.deb`, `install-mscc.sh`, `README.md`, `INSTALL.md` and `CHANGELOG.md` where they are.
2. Copy `testing/amd64/mscc_1.0.118_amd64.deb` into `releases/ubuntu-amd64/`. Leave the scratch copy in `testing/amd64/`.
3. `sha256sum` and `cmp` the official copy against the scratch copy. `dpkg-deb -f` on it shows `mscc`, `1.0.118`, `amd64`. Record the sha256.
4. `git status --ignored releases/` shows the `.deb` files as ignored. `git status --short` is empty. Do not `git add` any `.deb`.
5. **Do not edit** `releases/ubuntu-amd64/README.md`, `INSTALL.md`, `CHANGELOG.md`, `source/client/kit-versions.md` (the `ubuntu-servers=` line), `source/servers-linux/README.md`, or any other doc. List them as a release to-do.

## Step 11 -- Report and commit

1. Write `.mscc-coord/cmd-145-report.md` with:
   - the pre-check (step 0): the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, `git log --oneline -5`, the servers and radio state, the versions before, the `~/.local/mscc` and `~/.config` listings
   - the step 1 line numbers, the `stream` user check, and the three `git apply --check` results
   - the `git diff --stat` of the code commit and the code commit hash
   - for each of recv and trans: a short plain description, in your own words, of what the new `iq_open_locked`, the audio open and close functions do, and the exact new log lines (`I/Q OPEN OK`, `PLAY OPEN OK` or `MIC OPEN OK`, and the `... FAILED device= name= PA` lines)
   - the build result: warning counts for ms-sdr, recv, trans against the expected 18 and 19 and any new warning, the `MSCC-VERSION` strings, `readelf` Machine and rpath
   - the static audit results (step 5)
   - the deb: name, size, `sha256`, `dpkg-deb -f` output, the `strings` versions of the packed files
   - the step 7 output, the exact time the password prompt was shown, the install exit code, and every verification of step 8
   - the step 9 outcome (started and the log lines, or "radio not present; servers not started") and the final server pids if started
   - where the deb went, and that `mscc_1.0.117_amd64.deb` moved to `releases/_old/`
   - the open items: `source/servers-windows` has the same close-and-reopen design and is not changed; porting this fix to it is a later order. The Ubuntu kit docs, `kit-versions.md` (`ubuntu-servers=` now mscc 1.0.118; ms-sdr 3.217, recv 3.161, trans 3.168), the kit number, and the GitHub Release upload of `mscc_1.0.118_amd64.deb` are decided and done at release. The `mic_open_locked` hang (a mic open that blocks trans while holding the lock) is not changed by this order.
   - confirmation: no launch of MSCC-AV, no Connect, no client test, no command sent to the servers, no pull, no merge, no rebase, no push, no `.deb`, ELF, or `.o` committed, `~/.config` and `~/.local/mscc` only read, nothing written into `~/mscc` by hand (the deb install put the binaries there), only the six named files edited, `servers-rpi` and `servers-windows` untouched, the client untouched, no PipeWire or PulseAudio or ALSA or systemd change, no new protocol command, no retry or fallback added, `Avalonia.aip` and `Avalonia.aip.bak-*` untouched, no `kill`, `pkill` or `systemctl` by you on any MSCC process, `mscc-station` and `~/src` untouched
   - the Stew test checklist below, copied as written
2. `git add -- .mscc-coord/cmd-145-report.md`, `git commit -m "cmd-145: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-145-report.md`.
3. **If you stopped:** write the stop report to `.mscc-coord/cmd-145-stop-report.md` (what failed, the exact output, which steps are done, `git status --short`, and whether the servers are running or stopped right now) and commit only that file with `git add -- .mscc-coord/cmd-145-stop-report.md` and `git commit -m "cmd-145: stop report"`. Reply in chat with only the commit hash and path.

## Printable test checklist for Stew (after Build finishes)

**Setup.** Host: stew-HP, with the radio plugged in and the spectrum analyzer on the radio's RF output. Client: MSCC-AV 1.8.0-5 on stew-HP, connected to the stew-HP servers (or a Windows client connected to stew-HP by its 192.168 address, not a name). Logs: `~/.local/mscc/sdrcore-recv.log` and `~/.local/mscc/sdrcore-trans.log` (rewritten at each server start, so they cover this run only).

Before you start: `dpkg -l mscc` shows `1.0.118`. Plug in the radio if it is not. Run `mscc stop` then `mscc start` so the logs begin clean (skip this if Build already started the servers and said so). `mscc status` shows the three servers running, with sdrcore-recv 3.161 and sdrcore-trans 3.168.

**Connect and baseline**
- [ ] Start MSCC-AV and Connect. The spectrum and waterfall are moving.
- [ ] Audio is heard on the path you normally start on.

**Rapid switching (the main test)**
- [ ] Switch audio between **Local phones**, **Remote phones** and **Digital** about 30 times, fast, in no fixed order (click again as soon as the last switch lands). Include Remote to Digital, Digital to Local, and Local to Remote several times.
- [ ] **The spectrum and waterfall never freeze,** at any point during the 30 switches.
- [ ] After the last switch the spectrum is still moving. Wait 30 seconds. It keeps moving.

**Audio on each path**
- [ ] **Local phones:** audio comes out of the laptop speaker or headset.
- [ ] **Remote phones:** audio comes out on the remote client.
- [ ] **Digital:** audio reaches the digital path (the VirtualA input of your digital program, or the meter you normally watch).
- [ ] Audio is present on all three **after** the 30 switches, not only before.

**Transmit after switches (this covers the trans side)**
- [ ] Switch to **Local phones**, then do a few more quick switches ending on Local phones. Key **voice TX** into the SA: RF appears and the modulation follows your voice. Unkey.
- [ ] Switch to **Remote phones** and do voice TX from the remote client: RF appears and the modulation follows the voice. Unkey.
- [ ] Switch to **Digital** and transmit your digital signal as you normally do (or TUNE): RF appears on the analyzer. Unkey.
- [ ] After each TX the spectrum is still moving and RX audio comes back.

**CW and TUNE**
- [ ] Switch to CW mode and key CW TX into the SA: the carrier appears on the analyzer. Unkey.
- [ ] Press TUN: the carrier appears on the analyzer. Release.
- [ ] After CW and TUN the spectrum has kept moving, RX audio returns, and switching audio paths still works.

**Log checks (in a terminal on stew-HP, after the tests)**
- [ ] `grep -c 'FAILED' ~/.local/mscc/sdrcore-recv.log` prints **0**.
- [ ] `grep -c 'FAILED' ~/.local/mscc/sdrcore-trans.log` prints **0**.
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-recv.log` prints **1** (the I/Q input opened once, at server start, and never again).
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-trans.log` prints **1**.
- [ ] `grep 'PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log | tail -5` shows a fresh line for each recent switch, and `grep 'MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log | tail -5` shows lines for the Local and Digital switches (Remote opens no mic).
- [ ] If any test above fails, keep both logs for Build Commander: `tail -60 ~/.local/mscc/sdrcore-recv.log` and `tail -60 ~/.local/mscc/sdrcore-trans.log`. A failed playback or mic open now shows as one line with `FAILED`, the device name and the PortAudio error, and the spectrum keeps running.

**Then**
- [ ] Release to-do (not now): the Windows servers port of this fix, the Ubuntu and Pi kit docs, `kit-versions.md`, the kit number, and the GitHub Release upload of `mscc_1.0.118_amd64.deb`.
