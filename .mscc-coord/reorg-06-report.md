# Reorg 06 report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed.

## Pre-check

Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`.

```
caf709b Reorg 05b: report
ddad717 Reorg 05b: archive leftover mscc-ui
2465694 Reorg 05: report
```

`main` was at `caf709b273b8b9af23667b70571d4c632b3862a1`, tracking `origin/main` (gone). The tree was clean except the expected dirty files: modified `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md` and untracked `.mscc-coord/reorg-06-docs.md`. Both are in the first commit. The proposal was not rewritten.

Every required path was present. `source/client/kit-versions.md` had `kit=R12-02-0` and `gui=1.8.0`. `archive/Avalonia-Migration/publish/` was on disk. `source/servers-windows/init-files` was already without `src-a`.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written. Directory mtimes were the same at the start and at the end:

- `C:\mscc-avalonia` `2026-11-29T13:12:34.7126470-05:00`
- `C:\mscc-net9` `2026-11-28T11:54:56.4860841-05:00`
- `%LocalAppData%` `2026-11-28T16:42:45.6574272-05:00`

## Docs archived and rewritten

Copied, then committed, before the originals were replaced:

- `CLAUDE.md` to `archive/docs/CLAUDE-mscc-station-era.md`
- `AGENTS.md` to `archive/docs/AGENTS-mscc-station-era.md`
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` to `archive/docs/MSCC-WHERE-THINGS-LIVE-2026-11-30.md`

Each copy has a two-line header: historical snapshot from before this rewrite; paths and rules in the file may name `mscc-station` and the old layout.

`handoff.md` is `archive/docs/handoff-2026-10-07.md` (same kind of header). There is no root `handoff.md`. The new `AGENTS.md` does not tell anyone to read it.

Rewritten for this repo and for Stew: `CLAUDE.md`, `AGENTS.md`, `README.md`, and `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`. Canonical remote is `https://github.com/N8VET/multus-mscc.git`. The standing Build rules are in both `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins. The later-items list, with a priority on each item, is in `MSCC-WHERE-THINGS-LIVE.md`. `AGENTS.md` and `CLAUDE.md` point at that list. The Pi packager row is **Done**: `source/servers-rpi/mscc-deb/build-deb.sh` reads `source/firmware/`, and a search of shell and PowerShell scripts under `source/` found no read of the archived WPF payload.

`INSTALL-UBUNTU.md` already uses `source/servers-linux/`, `source/servers-rpi/`, `releases/ubuntu-amd64/`, and `testing/amd64/`. It was not edited.

## Stale-path fixes

- `releases/windows-legacy-wpf/INSTALL.md` now points the installer note at `archive/wpf/installer/windows/README.md`, and points kits this repo ships at `releases/` and `https://github.com/N8VET/multus-mscc`. The folder is described as the WPF snapshot `mscc-net9-R11-19-2-install.exe`. No radio IP was in the file.
- `source/client/INSTALL-MSCC-UI.md` now builds from `source/client/build/` into `testing/arm64/` or `testing/amd64/`, and points official kits at `releases/pi-arm64/` and `releases/ubuntu-amd64/`. Remote audio notes point at `source/servers-windows/mscc-remote-audio/`. `/opt/mscc-ui/` stays as the path on the Linux machine.
- `source/servers-rpi/CLAUDE.md` has a one-line intro: this tree is `source/servers-rpi/`, Stew owns it, root rules are in `CLAUDE.md`, and `mscc-ui/` or `utility-scripts/` in the notes below are historical. The old notes were not rewritten.
- `source/servers-rpi/CLAUDE-history.md` has a one-line header that the file is historical and that `rpi/`, `mscc-ui/`, and `utility-scripts/` are not current. The notes were not rewritten. Four host addresses in that file were masked because the file was edited: the Pi ssh address is now `192.168.12.199`, the HF meter address is `192.168.12.99`, the typo next to it is `x.x.x.99`, and the Tailscale address is `x.x.x.105`. `127.0.0.1` was left. Version-looking numbers were left.

## Publish untrack

`git rm --cached -r archive/Avalonia-Migration/publish` removed **256** files from the index. The folder is still on disk (137,297,442 bytes). `.gitignore` now ignores `archive/Avalonia-Migration/publish/`, `archive/**/publish/`, `archive/**/bin/Debug/`, `archive/**/bin/Release/`, and `archive/**/obj/`, after the `!/archive/**` re-include. Packaging scripts under `usr/bin/` and `usr/share/mscc/bin/` stay tracked. No other tracked `publish/`, `bin/Debug`, `bin/Release`, or `obj/` tree under `archive/` was found. `git ls-files archive/Avalonia-Migration/publish` is empty. `git ls-files -ci --exclude-standard` is empty.

## Copy list

`docs/NOT-IN-GIT-COPY-LIST.md` was written from this Shack measurement (`git status --ignored --porcelain=v1 -uall`). 6,354 ignored or untracked files, 5,465,815,370 bytes (5.09 GiB). The file has the refresh command and a pasteable PowerShell script. Meter `.bin` files under `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are tracked and are not in the list. `testing/windows`, `testing/amd64`, and `testing/arm64` had 0 files.

NEW-HP **needed to build**:

- `source/servers-windows/output/` — 23,047,607 bytes, 32 files. Official Windows server drop, unless NEW-HP rebuilds with MSBuild `MFC|Win32`.
- `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` — 1,982 bytes. The Avalonia `.deb` build copies it. `source/client/.gitignore` ignores `bin/`, and the re-include is only `usr/bin/`, so this file is not in git. Not needed for a Windows kit.

## Leftover old-path mentions

Left on purpose. They are historical notes or install pages this order did not rewrite.

- `source/servers-rpi/CLAUDE.md` body, under the new historical intro.
- `source/servers-rpi/CLAUDE-history.md` body, under the new historical header.
- `releases/pi-arm64/INSTALL.md` still links `../linux/`, `../../rpi/mscc-deb/INSTALL-FOR-PI.md`, and `w4mmp-ron/mscc-station` releases.
- `tools/scripts/Windows/README.md` and `tools/scripts/Pi/README.md` still name `firmware-programmers/keyer-flash/README.md`.
- `source/firmware/radio-psoc/README.md` still names `firmware-programmers/` for the upload tools.
- `source/servers-rpi/mscc-deb/README.md` still draws the old `rpi/` tree and `installers/rpi/`.
- Dated notes: `source/servers-linux/UBUNTU-LOCAL-WSJTX-2026-09-16.md`, `source/servers-rpi/PI-LOCAL-WSJTX-2026-09-16.md`, `source/servers-windows/PHASE-A-WINDOWS-SERVER-RECONCILE.md`, `source/servers-rpi/si5351-drive.md`, `source/servers-rpi/GUIDE-REVIEW-WINDOWS-2026-11-01.md`.
- `docs/manuals/MSCC-Software-Versions-Addendum.md` still links `w4mmp-ron/mscc-station` and `installers/windows/CHANGELOG.md`.
- `docs/RON-2026-09-21-UI-CHANGES.md`, `MSCC-POLISH-AND-FACTORY-PLAN.md`, and `source/firmware/radio-psoc/STEW-KEYER-UPDATE-TEST.md` still use old root names.
- Files under `archive/`, including `archive/docs/`, keep the old text.

The new root docs do not present those old root names as current paths. The only `mscc-ui/` hit in the rewritten pages is the on-machine prefix `/opt/mscc-ui/`.

## Tracked size

HEAD before this order had 5,423 tracked files. After the publish untrack and the new docs, the tree has 5,172 tracked files, 218,039,779 bytes (207.9 MiB). The arithmetic is 5,423 minus 256 publish files plus 5 new files (three archived snapshots, this order's brief, and the copy list). No tracked file is over 100 MiB. Largest tracked file is 12,717,715 bytes, `source/firmware/programmers/windows/keyer-flash/keyer-flash-gui.exe`. `System.Private.CoreLib.dll` under `archive/Avalonia-Migration/publish/` is no longer tracked.

Versions, read from the files, not from a build: Windows ms-sdr `VERSION_MINOR` 219, Ubuntu 216, Pi 227, app `gui=1.8.0`, kit `R12-02-0`. No `.c`, `.h`, or `.cs` file is in the layout commit.

## Not touched

No server exe, no kit executable, no Connect, no `Initialize.bat`, no `stage.ps1`. `output/` was not committed. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not written. `mscc-station` was not edited.

## Commits

- Layout: `54e8724d1cdb5f61d846cd5a346e22ece96cf7c1` — `Reorg 06: docs for new layout`
- Report: this commit — `Reorg 06: report`

## Skipped

No STOP. No compile. No version bump. Publish files were not deleted from disk. The updated proposal was committed as it already stood. No squash and no push.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git`
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [x] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [x] Old `CLAUDE.md`, `AGENTS.md`, and `MSCC-WHERE-THINGS-LIVE.md` copied to `archive/docs/` before rewrite
- [x] `handoff.md` is `archive/docs/handoff-2026-10-07.md`; no root `handoff.md`
- [x] New root docs describe `N8VET/multus-mscc`, Stew's ownership, the new layout, the release flow, kit R12-02-0, and the standing Build rules
- [x] Later-items list with priorities is in the living docs
- [x] Stale paths fixed in `releases/windows-legacy-wpf/INSTALL.md`, `source/client/INSTALL-MSCC-UI.md`, and the rpi CLAUDE intro / history header
- [x] `archive/Avalonia-Migration/publish/` untracked, ignored, and still on disk
- [x] `docs/NOT-IN-GIT-COPY-LIST.md` written from a fresh Shack measurement, with NEW-HP need and a refresh command
- [x] Living-doc grep for old current root paths is clean; `archive/` history is exempt
- [x] `git ls-files -ci --exclude-standard` is empty; tracked size recorded; no tracked file over 100 MiB
- [x] Commit 1: `Reorg 06: docs for new layout`
- [x] Commit 2: `Reorg 06: report`
