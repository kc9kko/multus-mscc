# reorg-02 report

Date: 2026-12-02. Host: Shack. Repo: `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. No pull, no merge, no rebase, no push. No servers, installers, Arduino IDE, or Connect. No program source edits.

## Pre-check

- Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`
- Branch: `main` at `4d0db3a` (`Reorg 01: report`). Tracking said `origin/main: gone`.
- `git log -3 --oneline` before this order's commit:
  - `4d0db3a` Reorg 01: report
  - `0cdec3f` Reorg 01: gitignore, untrack build junk, archive unused folders
  - `ba1b856` new mscc repo
- HEAD: `4d0db3a7367f8a67c37f9e6d1cfef26ec979decc`
- Status at the start of the order: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md` and untracked `.mscc-coord/reorg-02-releases-swr-meter.md`. Both are in the first commit. The proposal was not rewritten.
- Both meter sources were present: `swr-meter/ron/HF_SWR_R4_2/` plus `swr-meter/ron/build/HF_SWR_R4_2.ino.bin`, and the Arduino `LF_SWR_R4_1.ino` plus `build/esp32.esp32.esp32/LF_SWR_R4_1.ino.bin`.

## What moved

`.gitignore` gained `releases/_old/` after the meter-bin negations, so those negations still win for the two bins. After the HF R4.1 snapshot moved, `!/archive/**` would have un-ignored its build leftovers. `archive/swr-meter-HF_SWR_R4_1/build/` was added. `git check-ignore -v` now matches that line for the bin inside the archive build. It stays on disk and stays untracked.

`git check-ignore -v --no-index` for the two stable bins:

- `.gitignore:153:!releases/swr-meter-hf/**` — `releases/swr-meter-hf/HF_SWR_R4_2.ino.bin`
- `.gitignore:155:!releases/swr-meter-lf/**` — `releases/swr-meter-lf/LF_SWR_R4_1.ino.bin`

`git check-ignore -q` exit code was 1 for both (not ignored).

Tracked docs, `git mv`:

- `releases/linux/CHANGELOG.md`, `INSTALL.md`, `install-mscc.sh` to `releases/ubuntu-amd64/`
- `releases/rpi/INSTALL.md` to `releases/pi-arm64/`
- `releases/windows/CHANGELOG.md` and `INSTALL.md` to `releases/windows-legacy-wpf/`
- `swr-meter/ron/HF_SWR_R4_2` to `swr-meter/HF/HF_SWR_R4_2` (sketches only)
- `swr-meter/swr-meter-json.pyw` to `swr-meter/desktop-app/swr-meter-json.pyw`
- `swr-meter/SWR-METER-MSCC-SUMMARY.txt` to `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt` (path lines updated)
- `swr-meter/HF_SWR_R4_1` to `archive/swr-meter-HF_SWR_R4_1`

`swr-meter/ron/build/HF_SWR_R4_2.ino.bin` stayed on disk. `swr-meter/ron/` has no tracked files. It was not added.

LF sketches were copied (not moved) into `swr-meter/LF/LF_SWR_R4_1/`: `LF_SWR_R4_1.ino`, `CrossNeedle.h`, `KS9A.h`, `lv_conf.h`, `montserrat_64_swr.h`, `powerTables.h`, `User_Setup.h`. No `build/` and no other subfolder.

New READMEs: `releases/README.md` (rewritten flow), one README in each flavor folder, `swr-meter/README.md`, `swr-meter/HF/README.md`, `swr-meter/LF/README.md`. No `releases/windows-avalonia/INSTALL.md`. The README is enough.

Empty `releases/linux`, `releases/windows`, and `releases/rpi` were removed after the moves.

## On-disk kits

Not deleted. Not committed.

| File | Where it is now |
|---|---|
| `mscc-avalonia-1.8.0-install.exe` | `releases/windows-avalonia/` |
| `mscc-net9-R11-19-2-install.exe` | `releases/windows-legacy-wpf/` |
| `mscc-net9-R11-16-0-install.exe` | `releases/_old/` |
| `mscc-net9-R11-16-2-install.exe` | `releases/_old/` |
| `mscc-net9-R11-18-4-install.exe` | `releases/_old/` |
| `mscc_1.0.102_amd64.deb` | `releases/ubuntu-amd64/` |
| `mscc-avalonia_1.7.08_amd64.deb` | `releases/ubuntu-amd64/` |
| `HF_SWR_R4_2.ino.bin` (copy, 1509584 bytes, 2026-11-24 10:12:28) | `releases/swr-meter-hf/` (tracked) |
| `LF_SWR_R4_1.ino.bin` (copy, 1481920 bytes, 2026-09-22 09:49:31) | `releases/swr-meter-lf/` (tracked) |

The HF original remains at `swr-meter/ron/build/HF_SWR_R4_2.ino.bin`. SHA256 of the copy matches: `64C9C296AA334D7276AA61074BC18CF0AB2348155E80913A09F7C1C75B9A0127`.

`git status -- releases` before the commit showed no staged `.exe` or `.deb`. `releases/_old/` did not appear (ignored). `git ls-files -- releases` is markdown, `install-mscc.sh`, and the two meter bins.

`git ls-files -- releases/swr-meter-hf releases/swr-meter-lf`:

```
releases/swr-meter-hf/HF_SWR_R4_2.ino.bin
releases/swr-meter-hf/README.md
releases/swr-meter-lf/LF_SWR_R4_1.ino.bin
releases/swr-meter-lf/README.md
```

## Arduino folder

`C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1` was read and copied from only. It was not written and nothing in it was deleted.

After the copy, SHA256 of the seven sketch files and of `build/esp32.esp32.esp32/LF_SWR_R4_1.ino.bin` still matched the copies and the hashes taken before the copy. The LF bin hash is `1C08538C5607E8654C9E153D3535CFAC6E98A8B5CDC551D9DFB031DFD85E52F4` (1481920 bytes). The folder timestamp was still `2026-09-22T09:50:14.9867903-04:00`.

## Living docs

Updated: repo-root `README.md` (folder table and kit paths), `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt` (desktop helper and project paths), `rpi/CLAUDE.md` folder-rules row for the meter, `INSTALL-UBUNTU.md` (Pi link, share-kit paragraph, Avalonia apt line).

## Leftover old-path mentions

Left on purpose. No `.c` edit. No rewrite of historical notes.

- `.mscc-coord/reorg-01-cleanup.md` and `.mscc-coord/reorg-01-report.md` still describe the old `swr-meter/**/build/` ignore. Dated records.
- `handoff.md:79` still lists `swr-meter/`. That folder name is still correct.
- `linux/ms-sdr-linux/RESUME.md:96` and `rpi/ms-sdr-linux/RESUME.md:96` still say `swr-meter/SWR-METER-MSCC-SUMMARY.txt`. The file is now `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`.
- Not edited: `linux/ms-sdr-linux/source/swr_wifi_meter.c` (lines 9, 252, 285), `mscc-ui/windows-work-tree/ms-sdr-MKII/source/swr_wifi_meter.c` (11, 272, 305), `rpi/ms-sdr-linux/source/swr_wifi_meter.c` (9, 417, 450). They name the old summary path and `swr-meter/ron/HF_SWR_R4_1`.
- `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/swr-meter-roadmap.md` lines 13, 270, 271 name `Backup-Refs/References/LF_SWR_R3_8/`. That is an older firmware reference, not this move.
- `rpi/CLAUDE-history.md` lines 1820, 1925, 1929, 1930, 1934, 1961, 2156, 2171 still say `swr-meter/ron/HF_SWR_R4_1`. History.
- `rpi/mscc-deb/resume.md` lines 71 and 172 still say `swr-meter/` as optional notes. The folder still exists.
- `rpi/CLAUDE.md` lines 27, 30, and 35 still say `installers/rpi/`. Those lines are not the meter row. The meter row was updated.
- `releases/ubuntu-amd64/INSTALL.md` still tells the operator to install `mscc_1.0.112_amd64.deb` and `mscc-avalonia_1.8.0-1_amd64.deb`. The files in that folder are `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb`. Those 1.0.112 and 1.8.0-1 packages were not invented.
- `INSTALL-UBUNTU.md` line 123 points the heredoc at `releases/ubuntu-amd64/mscc-init-gui_1.0.13_all.deb`. That file is not in the folder. The share-kit paragraph names only the two debs that are there.
- `releases/ubuntu-amd64/install-mscc.sh` still uses `mscc_1.0.42_amd64.deb` as an example. The order forbids `.sh` edits.

`git grep` for `installers/` under `releases/` returned no hits. The moved INSTALL, CHANGELOG, and `install-mscc.sh` were not rewritten for that string.

## Verify

- `git ls-files -ci --exclude-standard` printed nothing.
- Tracked: `swr-meter/HF/HF_SWR_R4_2/` sketches, `swr-meter/LF/LF_SWR_R4_1/` sketches, `swr-meter/desktop-app/swr-meter-json.pyw`, `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`, `swr-meter/README.md`.
- Both meter bins are tracked (see `git ls-files` above).
- No `.exe` or `.deb` is tracked under `releases/`.
- Newest WPF kit, Avalonia exe, both Ubuntu debs, and the three older WPF exes are on disk in the folders in the table above.
- Arduino folder unchanged (hashes and folder time above).
- `archive/swr-meter-HF_SWR_R4_1/` exists. Seven source files are tracked. Its `build/` is not tracked.
- No tracked file is larger than 100 MiB (104857600 bytes).
- `releases/linux`, `releases/windows`, and `releases/rpi` are gone.

## Commits

- Layout: `cd60575bffd9e5343e4c2a72bb23cac105c73b7b` — `Reorg 02: releases layout and SWR meter project`
- Report: this commit — `Reorg 02: report`

## Skipped or STOP

No STOP. The order's moves, copies, docs, and both commits were done.

Not done, and listed above: rewriting `.c` comments, historical notes, `releases/ubuntu-amd64/INSTALL.md` version lines, and `install-mscc.sh`. No `windows-avalonia/INSTALL.md`.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. One read-only `git status` ran there before the work moved to this repo. No file there was edited, and nothing was committed or pushed there. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not touched.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station` beyond one read-only status. Did not touch `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not write into the Arduino `LF_SWR_R4_1` folder
- [x] Did not run servers, installers, Arduino IDE, or Connect
- [x] Did not edit program source
- [x] Did not delete any `.exe`, `.deb`, or meter `.bin` from disk
- [x] `releases/_old/` ignored; older WPF kits moved there, not deleted
- [x] `releases/` flavor folders and READMEs created; docs git-moved
- [x] Avalonia exe in `windows-avalonia/`; newest WPF kit in `windows-legacy-wpf/`; Ubuntu debs in `ubuntu-amd64/`
- [x] No `.exe` or `.deb` staged or tracked under `releases/`
- [x] HF source at `swr-meter/HF/HF_SWR_R4_2/`; LF source at `swr-meter/LF/LF_SWR_R4_1/`
- [x] Desktop app and summary moved; original HF R4.1 archived
- [x] Both stable meter `.bin` files tracked under `releases/swr-meter-hf/` and `releases/swr-meter-lf/`
- [x] Living docs updated; no code comments edited
- [x] `git ls-files -ci --exclude-standard` is empty
- [x] No tracked file over 100 MiB
- [x] Commit 1: `Reorg 02: releases layout and SWR meter project`
- [x] Commit 2: `Reorg 02: report`
- [x] Chat reply is only the report hash and `.mscc-coord/reorg-02-report.md`
