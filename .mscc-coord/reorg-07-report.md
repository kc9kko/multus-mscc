# Reorg 07 report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed.

## Pre-check

Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`.

```
fa8c0f9 Reorg 06: report
54e8724 Reorg 06: docs for new layout
caf709b Reorg 05b: report
```

`main` was at `fa8c0f911f4de095100b89bab88e89306eaa9d17`, tracking `origin/main` (gone). The tree was clean except the two expected untracked briefs: `.mscc-coord/reorg-07-prepush.md` and `.mscc-coord/reorg-08-squash-first-push.md`. Order 8 was not staged.

`source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` was on disk, 1,982 bytes, ignored by `source/client/.gitignore` (`bin/`).

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written. Directory mtimes were the same at the start and at the end:

- `C:\mscc-avalonia` `2026-11-29T13:12:34.7126470-05:00`
- `C:\mscc-net9` `2026-11-28T11:54:56.4860841-05:00`
- `%LocalAppData%` `2026-11-28T16:42:45.6574272-05:00`

## Files in commit 1

- `.mscc-coord/reorg-07-prepush.md` (added; example host literals in the brief were masked before it was added)
- `.mscc-coord/cmd-114-avalonia-host-switch-fix.md`
- `.mscc-coord/cmd-115-avalonia-windows-remote-audio.md`
- `.mscc-coord/cmd-121b-report.md`
- `.mscc-coord/cmd-124-report.md`
- `.mscc-coord/reorg-06-report.md`
- `AGENTS.md`
- `CLAUDE.md`
- `source/client/.gitignore`
- `source/servers-rpi/CLAUDE-history.md`
- `source/servers-windows/mscc-remote-audio/LINUX-REMOTE-MIC-TX-TROUBLESHOOT.md`
- `source/servers-windows/mscc-remote-audio/REMOTE-AUDIO-PUNCHLIST.md`
- `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` (added, not edited)

No `.c`, `.h`, or `.cs` file is in that commit. No version header changed.

## Masked addresses

Original octets are written with commas so this report does not put a non-192.168 address back into the tree. The mask keeps the last octet.

| File | Original octets | Result |
|---|---|---|
| `source/servers-windows/mscc-remote-audio/LINUX-REMOTE-MIC-TX-TROUBLESHOOT.md` | 100, 98, 121, 94 | `x.x.x.94` |
| same file | 100, 76, 242, 96 | `x.x.x.96` |
| `source/servers-windows/mscc-remote-audio/REMOTE-AUDIO-PUNCHLIST.md` | 10, 42, 0, 157 | `x.x.x.157` |
| same file | 10, 42, 0, 1 | `x.x.x.1` |
| `source/servers-rpi/CLAUDE-history.md` (typo token) | 192, 156, 12, 99 | `x.x.x.99` |
| `.mscc-coord/reorg-06-report.md` (same typo token) | 192, 156, 12, 99 | `x.x.x.99` |
| `.mscc-coord/cmd-121b-report.md` | 10, 1, 2, 96 | `x.x.x.96` |
| same file | 10, 1, 2, 99 | `x.x.x.99` |
| `.mscc-coord/cmd-114-avalonia-host-switch-fix.md` | 192, 0, 2, 10 | `x.x.x.10` |
| `.mscc-coord/cmd-115-avalonia-windows-remote-audio.md` | 192, 0, 2, 10 | `x.x.x.10` |
| `.mscc-coord/cmd-124-report.md` | 192, 0, 2, 96 | `x.x.x.96` |
| same file | 192, 0, 2, 99 | `x.x.x.99` |
| `source/servers-rpi/CLAUDE-history.md` (Tailscale; was a last-octet placeholder, original last octet 105) | 100, 113, 54, 105 | `x.x.x.105` |
| `.mscc-coord/reorg-06-report.md` (the sentence that named that placeholder) | 100, 113, 54, 105 | `x.x.x.105` |

The same example literals in `.mscc-coord/reorg-07-prepush.md` were masked to those same results before the brief was added.

The Tailscale packet line is now `x.x.x.94.xxxxx > x.x.x.96.9101`. The typo sentence in `CLAUDE-history.md` still says the typo was corrected to `192.168.12.99`.

The Pi ssh line in `CLAUDE-history.md` had been shortened to a 192.168 address with no last octet. It is `192.168.12.199` again. That address was already visible elsewhere in the same file. The reorg-06 report sentence was updated to match. The subnet phrase `192.168.12.x network` in `.mscc-coord/NOTE-FOR-STEW-SWR-METER-TWO-METERS-2026-12-01.md` was left. It is a network example, not a host.

No code default was a non-192.168 address. No default was changed to `192.168.0.1`. No program logic changed.

## Standing IP rule

`CLAUDE.md` and `AGENTS.md` now use the same line:

192.168.x.x addresses may stay visible. Every other real IP is written `x.x.x.NNN` (the last octet is kept). 127.0.0.1, ::1, and 0.0.0.0 may stay. Version numbers that look like IPs are not IPs; leave them.

The two lines match.

## Packaging script

After the existing `!packaging/mscc-avalonia/usr/bin/` line, `source/client/.gitignore` now also has:

```
!packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/
!packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh
```

`git add` was that script only. `git ls-files` lists it. After it was staged, `git check-ignore -v` on it printed nothing. No other new file under a `bin/` folder was staged. `git ls-files -ci --exclude-standard` is empty.

`docs/NOT-IN-GIT-COPY-LIST.md` still says this script stays off the index because only `usr/bin/` is re-included. That sentence is stale. This order did not rewrite the copy list. The script is tracked. It is still 1,982 bytes on disk.

## Proof grep

The IPv4 search was `git grep -I -n -E "([0-9]{1,3}\.){3}[0-9]{1,3}"` on tracked text, including `archive/` and the staged brief. Every distinct non-192.168 hit is below. 192.168.x.x addresses were left visible and are not in this table.

| Hits | Quad | Reason |
|---|---|---|
| 26 | 0.0.0.0 | listen-all / unknown |
| 303 | 127.0.0.1 | loopback |
| 4 | 255.255.255.0 | netmask |
| 1 | 255.255.255.255 | broadcast |
| 1 | 0.9.8.4 | GLM version |
| 2 | 020.03.04.1 | installer name |
| 2 | 023.02.17.01 | installer name |
| 3 | 1.0.0.0 | assembly version |
| 10 | 1.8.0.0 | Avalonia version |
| 2 | 10.10.0.0 | Actual Installer version |
| 1 | 10.11.2.0 | WPF FileVersion |
| 1 | 10.11.3.0 | WPF FileVersion |
| 1 | 10.13.0.0 | WPF FileVersion |
| 1 | 10.13.1.0 | WPF FileVersion |
| 2 | 10.13.2.0 | WPF FileVersion |
| 2 | 2.11.92.0 | libtool / linker version in portaudio `aclocal.m4` |
| 2 | 2.11.93.0 | libtool / linker version in portaudio `aclocal.m4` |
| 4 | 2.16.91.0 | GNU linker version in portaudio `aclocal.m4` |
| 2 | 3.10.2.498 | Android CMake path version |
| 5 | 4.0.0.0 | assembly version |
| 3 | 4.0.0.432 | PSoC Creator version |
| 23 | 4.2.0.641 | PSoC Creator version |
| 1 | 4.2.13.12 | fldigi version |
| 13 | 4.4.0.80 | PSoC Creator version |
| 2 | 6.3.1.4 | C11 citation |
| 1 | 6.5.3.7 | bytes inside a keyer PDF, not an address |
| 3 | 8.64.0.19 | Zulu Java path version |
| 2 | 9.6.2.1 | USB spec citation |
| 1 | 9.6.2.2 | USB spec citation |
| 1 | 9.6.2.3 | USB spec citation |
| 1 | 9.6.2.4 | USB spec citation |
| 1 | 9.6.2.5 | USB spec citation |

No leftover was a real host address, a Tailscale address, or one of the older placeholder forms named in the brief.

IPv6: `::1` was left. Other colon hits are not addresses: C++ `::`, Python `[::2]`, assembler `:::`, compiler lines shaped `file:line::`, and PDF bytes. No real unmasked IPv6 address. ISO timestamps were not treated as IPv6.

Secrets: the brief's token pattern matched nothing. Lines that assign `password` were read. They are an empty string, the placeholder `YOUR_PASSWORD`, a UI field read, and a comment that a scheduled task has no password. None is a secret.

## PathCheck and size

All required paths exist. `source/client/kit-versions.md` has `kit=R12-02-0` and `gui=1.8.0`. The packaging script is tracked.

After commit 1 the index has 5,175 tracked files, 218,064,891 bytes (208.0 MiB). That is the reorg-06 report tree plus this order's brief and the 1,982-byte script. No tracked file is over 100 MiB. Largest tracked file is 12,717,715 bytes, `source/firmware/programmers/windows/keyer-flash/keyer-flash-gui.exe`. This report is commit 2 and is not in that count.

Versions, read from the files, not from a build: Windows ms-sdr `VERSION_MINOR` 219, Ubuntu 216, Pi 227, app `gui=1.8.0`, kit `R12-02-0`.

## Not touched

No server exe, no kit executable, no Connect, no `Initialize.bat`, no `stage.ps1`. `publish/`, `output/`, and kit binaries were not committed. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not written. `mscc-station` was not edited. Order 8 was not added.

## Commits

- Layout: `5313515a92799ea6a31dfd4c43c5788a878ed37b` — `Reorg 07: pre-push IP mask and tracking fix`
- Report: this commit — `Reorg 07: report`

## Skipped

No STOP. No compile. No version bump. No program source logic change. No squash and no push.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [x] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [x] Non-192.168 real IPs masked as `x.x.x.NNN` in all tracked files; 192.168.x.x left visible
- [x] Version numbers that look like IPs were left alone
- [x] Living-doc IP rule updated in `CLAUDE.md` and `AGENTS.md`
- [x] Packaging script un-ignored, `git add`ed, and tracked; `git check-ignore` is quiet on it
- [x] Order 8 brief not staged
- [x] IP proof grep has no leftover real non-192.168 host addresses
- [x] Secret grep is clean
- [x] `git ls-files -ci --exclude-standard` is empty; PathCheck passed; no tracked file over 100 MiB
- [x] Commit 1: `Reorg 07: pre-push IP mask and tracking fix`
- [x] Commit 2: `Reorg 07: report`
