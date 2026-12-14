# cmd-132 -- Ubuntu ms-sdr 3.217 (meter relay on by default, HF/LF meters) and the new client deb (stew-HP)

> **STOP -- read first.** This brief is for **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc`. Follow repo-root `CLAUDE.md` and `AGENTS.md`.
> - **Stew pushes Shack and pulls on stew-HP before running this.** This brief and the cmd-131 commits are written on Shack. They reach stew-HP only after that push and pull. Step 0 checks it. **STOP** if the check fails. Build does not pull.
> - **Do not pull, merge, rebase, or push.** Commit only.
> - **Do not touch** `~/src/mscc-station`, any other tree under `~/src`, Ron's repo `w4mmp-ron/mscc-station`, or the Windows live folders (`C:\mscc-net9`, `C:\mscc-avalonia`).
> - **Do not start MSCC, the servers, or the Avalonia GUI. Do not Connect. No radio session.** Stew closes MSCC and runs `mscc stop` before this order. Reading version strings from files is fine.
> - **No new protocol commands.**
> - **Versions (this order says so):** Ubuntu ms-sdr **3.216 to 3.217** (hand edit; step 2). Package `mscc` **1.0.115 to 1.0.117**. Package `mscc-avalonia` **1.8.0-2 to 1.8.0-3**. Everything else stays: Avalonia app **1.8.0** (do not edit the `.csproj` `<Version>`), recv 3.158, trans 3.164, Windows ms-sdr 3.220 (cmd-131), Pi ms-sdr 3.227, kit R12-02-0.
> - **Do not edit** the client source (cmd-131 owns it), the Windows tree, the Pi tree, `Protocol/Opcodes.cs`, or `usbavrcmd.h`.
> - **Do not run `make` in `source/servers-linux/ms-sdr/`** and do not run `bump-version.sh`. The Makefile bumps `version.h` on every build. `build-servers-deb.sh` builds the `ms-sdr` target directly and does not bump.
> - **Do not run `source/servers-linux/packaging/mscc/build-deb.sh` directly.** Use `source/servers-linux/build/build-servers-deb.sh`.
> - Never commit `bin/`, `obj/`, `publish/`, `testing/**`, or any `.deb` (they are git-ignored; do not force-add them).
> - Mask every real IP except 192.168.x.x (`x.x.x.NNN`). 127.0.0.1, ::1, 0.0.0.0 may stay.
> - If any STOP below is hit, stop, write what you found, and do not commit a half-done tree.
> - Stop after step 10. Reply in chat with only the report commit hash and report path.

## What this is

cmd-131 (Shack) ports the Pi 3.227 meter code into the Windows ms-sdr and removes the meter box from the Avalonia client. This order does the same for the Ubuntu server and builds the Ubuntu debs, so Ubuntu gets the same server and the same client.

- **Server.** The Ubuntu `swr_wifi_meter.c` is the Pi file from before 3.227. It has no 3.227 changes and no Ubuntu-only code. The 3.227 file replaces it as a whole.
- **Client deb.** The `mscc-avalonia` deb must be rebuilt, because the Avalonia client changed in cmd-131 (no meter box, no IP filter, no auto-fill, FM button grayed out). Without the new client, Ubuntu would keep the box that caused the stale-IP trouble.
- **Pi.** The Pi servers already have this (3.227). The Pi client deb needs the cmd-131 client later. That is not part of this order.

## Pre-check (step 0)

1. `git remote -v` must show `https://github.com/N8VET/multus-mscc.git`. **STOP** if not.
2. `git status` must be clean. **STOP** if not. Record `git log -8 --oneline`.
3. These must exist, which proves Stew pulled cmd-131. **STOP** if any is missing:
   - the commit message `Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)` in `git log`
   - `.mscc-coord/cmd-131-report.md`
   - `.mscc-coord/cmd-132-ubuntu-meter-servers-and-client-deb.md` (this brief)
4. `grep -c SwrMeterIpFilter source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs` must print `0`. **STOP** if not.
5. `source/servers-linux/ms-sdr/source/version.h` must say `VERSION_MINOR 216` at line 11. **STOP** if not.
6. These must exist. **STOP** if any is missing: `source/servers-linux/build/build-servers-deb.sh`, `source/client/build/build-mscc-avalonia-deb.ps1`, `source/servers-rpi/mscc-init-gui/mscc_init_gui/`, `source/servers-rpi/mscc-volume/mscc-volume.py`, `source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c`.
7. Tools: `gcc`, `make`, `dpkg-deb`, `readelf`, `python3`, `pkexec`, `dotnet` (SDK 9.x must be listed), and `pwsh` (`/snap/bin/pwsh`; `pwsh -NoProfile -Command '1+1'` must print `2`). **STOP** if any is missing. Do not retarget the client from net9.0.
8. No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process is running (`pgrep -a`). **STOP** if one is. Stew runs `mscc stop`.
9. Record `dpkg -s mscc mscc-avalonia` (expected: mscc 1.0.115 and mscc-avalonia 1.8.0-2).

## Steps

### 1. Server: the Pi 3.227 meter file replaces the Ubuntu file

Files:
- Ubuntu: `source/servers-linux/ms-sdr/source/swr_wifi_meter.c` (784 lines)
- Pi (read only): `source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c` (1018 lines)

1. Check that Ubuntu has no code of its own. Run `diff source/servers-linux/ms-sdr/source/swr_wifi_meter.c source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c`. The lines that start with `<` (Ubuntu-only lines) must all be inside these Ubuntu line ranges, which are the old 3.216 code that 3.227 replaced: 35-36 (`to_gui` default 0), 174 (`send_fault` `const char *ip`), 297-299 (`swr_wifi_ip`), 309, 335, 344-351 (`Swr_wifi_request_reset`), 368-369, 390-392, 486, 516-520 (the old single-IP filter), 774 (comment). **STOP** if any `<` line is outside them.
2. `cp source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c source/servers-linux/ms-sdr/source/swr_wifi_meter.c`. Then `cmp` the two files. They must be identical.
3. `Swr_wifi_request_reset` is gone from the file, as on the Pi. `grep -rn Swr_wifi_request_reset source/servers-linux/ms-sdr/source/` must show only the declaration at `extern.h` line 214. Leave that line alone. **STOP** if any caller shows up.
4. The new code uses `G_tune_freq` (`extern.h` line 364), `G_all_threads_run` (402), `Set_Thread_Name` (`platform.h` line 72), `getaddrinfo`, and `pthread_mutex`. Step 5 compiles it. A compile error is a **STOP**: write the exact error. Do not patch around it.

### 2. Server version

Edit `source/servers-linux/ms-sdr/source/version.h` line 11: `VERSION_MINOR 216` becomes `VERSION_MINOR 217`. Record the sha256 before and after.

### 3. Package version fields

- `source/servers-linux/packaging/mscc/packaging/DEBIAN/control`: `Version: 1.0.115` becomes `Version: 1.0.117`. (The Pi package already uses 1.0.116. Ubuntu skips to 1.0.117 so the two numbers never repeat.)
- `source/client/packaging/mscc-avalonia/DEBIAN/control`: `Version: 1.8.0-2` becomes `Version: 1.8.0-3`.

Leave `Architecture: arm64` in both committed control files. The build scripts write amd64 into the package.

### 4. Build the servers deb

```
chmod u+x source/servers-linux/build/build-portaudio-deb.sh
bash ./source/servers-linux/build/build-servers-deb.sh
chmod 644 source/servers-linux/build/build-portaudio-deb.sh
```

(`build-servers-deb.sh` runs the portaudio script directly, and git has it as mode 644. The `chmod` back leaves no mode change. `git status` must show no mode change.) The output is `testing/amd64/mscc_1.0.117_amd64.deb`.

**STOP** if the script fails, if `dpkg-deb -f` on that file is not `Architecture: amd64` and `Version: 1.0.117`, or if you had to change the packager substitutions. Check that `dpkg-deb -x` of the deb gives an `ms-sdr` that contains `MSCC-VERSION ms-sdr 3.217` (`strings`; do not run it).

### 5. Build the client deb (amd64)

You must pass `-Arch amd64`. The script default is arm64.

```
pwsh -NoProfile -File source/client/build/build-mscc-avalonia-deb.ps1 -Arch amd64
```

The output is `testing/amd64/mscc-avalonia_1.8.0-3_amd64.deb`.

**STOP** if the package is not `Architecture: amd64` and `Version: 1.8.0-3`, or if `dotnet publish` fails. Do not retarget to net10. The `.csproj` `<Version>` stays `1.8.0`.

### 6. Install both and verify (the standing stew-HP rule)

```
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc_1.0.117_amd64.deb
pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-avalonia_1.8.0-3_amd64.deb
```

Install the servers first, then the client. `pkexec` shows Stew a GUI password prompt. **STOP** if an install fails. Then verify yourself (do not ask Stew to):
- `dpkg -s mscc`: Version 1.0.117, Architecture amd64, status install ok installed.
- `dpkg -s mscc-avalonia`: Version 1.8.0-3, Architecture amd64, status install ok installed.
- `strings` on the installed files (not executed) under both `$HOME/mscc/` and `/usr/share/mscc/binaries/`: `MSCC-VERSION ms-sdr 3.217`, `MSCC-VERSION sdrcore-recv 3.158`, `MSCC-VERSION sdrcore-trans 3.164`.
- No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process is running after the install.

### 7. Put the finished debs in `releases/ubuntu-amd64/`

1. Create `releases/_old/` if it is missing. Move `releases/ubuntu-amd64/mscc_1.0.115_amd64.deb` and `releases/ubuntu-amd64/mscc-avalonia_1.8.0-2_amd64.deb` into it.
2. Copy `mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.8.0-3_amd64.deb` from `testing/amd64/` into `releases/ubuntu-amd64/`.
3. Leave the scratch copies in `testing/amd64/`. Do not `git add` any `.deb`.

### 8. Docs

Change only the Ubuntu numbers.
- `source/client/kit-versions.md` `ubuntu-servers=` line: `mscc 1.0.117 and mscc-avalonia 1.8.0-3; ms-sdr 3.217, recv 3.158, trans 3.164`. Nothing else in that file changes.
- `CLAUDE.md` line 48: Ubuntu ms-sdr `216` becomes `217`. `AGENTS.md` line 23: Ubuntu ms-sdr `3.216` becomes `3.217`. `README.md` line 25: `3.216` becomes `3.217`.
- `source/servers-linux/README.md` line 7: `Ubuntu ms-sdr is 3.217. Pi ms-sdr is 3.227.` Keep the rest of the sentence.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`: line 7 `Ubuntu ms-sdr **3.216**` becomes `**3.217**`; line 38 `VERSION_MINOR 216` becomes `217`; row 133 ("Port the Pi 3.227 two-meter SWR work ...") priority cell becomes `Done (cmd-131 Windows, cmd-132 Ubuntu)`; row 137 text becomes `Ubuntu ms-sdr 3.217 vs Pi 3.227 drift (the meter code is the same now; the rest is not compared)`. Keep its priority `Later`. (If the line numbers have moved, find the rows by their text.)
- `releases/ubuntu-amd64/README.md`: the "Current files" line names `mscc_1.0.117_amd64.deb` (mscc 1.0.117) and `mscc-avalonia_1.8.0-3_amd64.deb` (mscc-avalonia 1.8.0-3).
- `releases/ubuntu-amd64/INSTALL.md`: the two `apt install` lines and the two file-name sentences use the new names.
- `releases/ubuntu-amd64/CHANGELOG.md`: update the "Currently shipped" table to 1.0.117 and 1.8.0-3. Add a new section at the top, above `R12-02-0 -- mscc 1.0.115 ...`: `## R12-02-0 update -- mscc 1.0.117 / mscc-avalonia 1.8.0-3 -- 2026-12-03` with these bullets under `### Changed`: servers package mscc 1.0.117 with ms-sdr 3.217 (the WiFi SWR meter readings go to the client by default; two meters, HF and LF, by name or IP; a meter with no IP set is taken from any source), recv 3.158, trans 3.164; client package 1.8.0-3 with the SWR meter box removed (the meter is set on the meter itself: UDP target is the network's broadcast address, for example 192.168.1.255, or the PC that runs the servers, port 6999) and the FM button grayed out; the program version of the client is still 1.8.0.

**Commit 1:** stage `swr_wifi_meter.c`, `version.h`, the two `control` files, and the doc files above. Do not stage any `.deb`. Message: `Ubuntu ms-sdr 3.217 (Pi 3.227 meter code); mscc 1.0.117 and mscc-avalonia 1.8.0-3`.

### 9. Report

Write `.mscc-coord/cmd-132-report.md` with:
- the pre-check results and `git log -8 --oneline`
- the step 1 diff check (the `<` lines you accepted) and the `cmp` result
- the sha256 of `version.h` before and after
- both package file names and sizes, and `dpkg-deb -f` for each
- the `dpkg -s` result for both packages after the install
- the three `MSCC-VERSION` strings, from both places
- where the debs went, and what moved to `releases/_old/`
- confirmation: no Connect, no radio session, no MSCC started, no pull, no push, `mscc-station` and `~/src` untouched, `.deb` files not committed
- any script edit (there must be none; say so)
- the smoke checklist below, copied in

### 10. Commit the report

```
git add .mscc-coord/cmd-132-report.md
git commit -m "cmd-132: report"
```

Do not push. Reply in chat with only the report commit hash and the path `.mscc-coord/cmd-132-report.md`.

## Smoke checklist for Stew (after the command; FM is not tested except the button)

On stew-HP, radio on USB:

- [ ] `dpkg -s mscc mscc-avalonia` shows 1.0.117 and 1.8.0-3.
- [ ] MSCC Init: speaker and mic look right.
- [ ] MSCC Start: servers stay up (`mscc status`).
- [ ] MSCC Avalonia: Connect to 127.0.0.1 port 8888. RX audio is present.
- [ ] Settings tab shows "SWR METER" with only the note. No checkbox, no port box, no IP boxes.
- [ ] The FM button is gray and does nothing. LSB, USB, DIG-U, CW and AM work.
- [ ] Meter set to the network's broadcast address (192.168.1.255) port 6999: FWD, REF and SWR show on the face during TX (TUN is fine).
- [ ] TUN into a bad match: one SWR METER FAULT popup, red RESET on the face, RESET clears it, TX works again.
- [ ] Remote client on Shack connected to this Ubuntu host: the meter shows there too, with no IP typed.
- [ ] The ms-sdr log line `Swr_wifi_meter_main STARTED` shows `to_gui=1`.
- [ ] `~/.local/mscc/mscc.ini` has `SWR_METER_TO_GUI=1;` and an empty `SWR_METER_IP=;` after a launch from the client. Any `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` lines you added are still there.
- [ ] Cal load: factory or parked cal loads; Save settings if you change anything.

When that passes, this is the Ubuntu kit for the R12-02-0 release (replace the Dec 2 Ubuntu files).