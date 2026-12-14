# cmd-132 report — Ubuntu ms-sdr 3.217 and client deb

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-03.

No Connect. No radio session. MSCC, the servers, and the Avalonia GUI were not started by this order. No pull, no merge, no rebase, no push. `mscc-station` and `~/src` were not touched. No `.deb` was committed. No script was edited.

## Pre-check

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push). Working tree was clean. HEAD at start: `bb5bc88`.

`git log -8 --oneline`:

```
bb5bc88 cmd-131: report
6492ed5 Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)
31ff25b Windows ms-sdr 3.220: meter relay to client on by default, HF/LF meters (port of Pi 3.227)
846cb80 cmd-132: Ubuntu meter servers and client debs brief
8757f41 cmd-131: Windows meter relay, Avalonia meter box removal, FM gray-out brief
738694c new LF release for over wifi update
6eb74d5 cmd-130: report
11c927a LF meter R4.3 source (Ron's R4.3 with LF toggle) replaces R4.1
```

cmd-131 commit message, `.mscc-coord/cmd-131-report.md`, and this brief were present. `grep -c SwrMeterIpFilter` on `MainViewModel.cs` printed `0`. `version.h` line 11 was `VERSION_MINOR 216`. Required paths were present. Tools: gcc 15.2.0, GNU Make 4.4.1, dpkg-deb 1.23.7, readelf, python3 3.14.4, pkexec, dotnet SDK 9.0.124 (and 10.0.115), `pwsh` printed `2`. The client stayed `net9.0`.

The first process check found the installed servers running (`/home/stew/mscc/sdrcore-recv`, `sdrcore-trans`, `ms-sdr`). The order stopped there with a clean tree. After Stew stopped them, `pgrep` showed none, and the order continued. No `MSCC.Avalonia` process.

Installed before this order: `mscc` 1.0.115 amd64, install ok installed. `mscc-avalonia` 1.8.0-2 amd64, install ok installed.

## Step 1 — meter file

Ubuntu file was 784 lines. Pi file was 1018 lines. `diff` `<` lines (Ubuntu-only) were all inside the allowed ranges:

| Ubuntu line | Text |
|---|---|
| 35 | `/* Push F/R/SWR opcodes to GUI (0 = log-only ingest; safer until client ready) */` |
| 36 | `uint8_t G_swr_wifi_to_gui = 0;` |
| 174 | `const char *ip = G_swr_wifi_learned_ip[0] ? G_swr_wifi_learned_ip : G_swr_wifi_meter_ip;` |
| 297 | `static const char *swr_wifi_ip(void)` |
| 299 | `return G_swr_wifi_learned_ip[0] ? G_swr_wifi_learned_ip : G_swr_wifi_meter_ip;` |
| 309 | `snprintf(ip, sizeof(ip), "%s", swr_wifi_ip());` |
| 335 | `if (!G_swr_wifi_enable || !G_swr_wifi_online || !swr_wifi_ip()[0])` |
| 344-351 | `Swr_wifi_request_reset` and its body |
| 368-369 | `snprintf` of the learned or configured IP |
| 390-392 | log line using the learned or configured IP |
| 486 | `STARTED` log format with `filter_ip` and `to_gui` |
| 516-520 | old single-IP filter |
| 774 | `SWR_METER_TO_GUI` comment (default 0) |

`cp` of the Pi file over the Ubuntu file, then `cmp`: the two files are identical (1018 lines). `grep -rn Swr_wifi_request_reset source/servers-linux/ms-sdr/source/` shows only `extern.h:214`. That line was left alone. No caller. The servers package compiled with no patch.

## version.h sha256

- Before (`VERSION_MINOR 216`): `9fff81965c027e83a5f96be566496cc45f3336ee378047379e8ce0b3af76ff04`
- After (`VERSION_MINOR 217`): `6af0aed090381b8a4166495c74a1fe1cfa3738421e4b550b0c8a075662698be5`

Hand edit only. `bump-version.sh` was not run. `make` was not run in `source/servers-linux/ms-sdr/`. `build-deb.sh` was not run directly.

## Packages

| File | Bytes | dpkg-deb -f |
|---|---:|---|
| `testing/amd64/mscc_1.0.117_amd64.deb` and `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` | 1270642 | Package mscc, Version 1.0.117, Architecture amd64 |
| `testing/amd64/mscc-avalonia_1.8.0-3_amd64.deb` and `releases/ubuntu-amd64/mscc-avalonia_1.8.0-3_amd64.deb` | 45055634 | Package mscc-avalonia, Version 1.8.0-3, Architecture amd64 |

`dpkg-deb -x` of the servers deb, then `strings` (not executed): `MSCC-VERSION ms-sdr 3.217`. The same extract also has recv 3.158 and trans 3.164. `<Version>` in the `.csproj` stays `1.8.0`. `<TargetFramework>` stays `net9.0`. Committed control files stay `Architecture: arm64`. PortAudio script mode was set executable for the build and restored to 644. `git diff --summary` showed no mode change.

## Installed

`pkexec apt install` of the scratch debs, servers first, then the client.

- `dpkg -s mscc`: Version 1.0.117, Architecture amd64, Status install ok installed.
- `dpkg -s mscc-avalonia`: Version 1.8.0-3, Architecture amd64, Status install ok installed.

`strings` on the installed files (not executed):

`$HOME/mscc/`:

- `MSCC-VERSION ms-sdr 3.217`
- `MSCC-VERSION sdrcore-recv 3.158`
- `MSCC-VERSION sdrcore-trans 3.164`

`/usr/share/mscc/binaries/`: the same three strings.

(`strings` printed a leading `@` on the recv and trans lines. The tag text is the line above.)

After install, no `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, or `MSCC.Avalonia` process was running.

## Where the debs went

Moved to `releases/_old/`:

- `mscc_1.0.115_amd64.deb` (1263912 bytes)
- `mscc-avalonia_1.8.0-2_amd64.deb` (45076492 bytes)

Official copies now in `releases/ubuntu-amd64/`: `mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.8.0-3_amd64.deb`. Scratch copies remain in `testing/amd64/` (including the previous 1.0.115 and 1.8.0-2 files). None of them were staged. They are gitignored.

## Script edit

None.

## Commits

- `f16eb479af6fa92e8011cb6d22e2463d9f25c61e` — `Ubuntu ms-sdr 3.217 (Pi 3.227 meter code); mscc 1.0.117 and mscc-avalonia 1.8.0-3`
- Commit 2 is the commit that adds this file, message `cmd-132: report`.

No push.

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
