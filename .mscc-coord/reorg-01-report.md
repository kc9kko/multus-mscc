# reorg-01 report

Date: 2026-12-02. Host: Shack. Repo: `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. No pull, no merge, no rebase, no push. No servers, installers, or Connect. No program source edits.

## Pre-check

- Remote fetch and push: `https://github.com/N8VET/multus-mscc.git`
- Branch: `main` at `ba1b856` (`new mscc repo`). Tracking said `origin/main: gone`.
- `git count-objects -vH` before any `git rm`: count 6046, size 3.01 GiB, in-pack 0.
- Tracked files that still existed on disk: 9116 files, 14 missing (the deleted `installers/` paths). Sum **3,774,294,467 bytes (3599.45 MiB)**.
- Status matched the brief: deleted `installers/` (docs plus the old kits), untracked `.gitignore`, `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`, `.mscc-coord/reorg-01-cleanup.md`, and `releases/`.

## What changed

`.gitignore` was edited in place. The rules that re-included all of `installers/` are gone (`!installers/`, `!installers/**`, `!installers/**/*.pdb`, `!installers/**/*.log`, and the comment that said the folder stays fully tracked).

Added ignores for `releases/` `.exe` / `.deb` / `.msi` / `.bin`, with the `swr-meter-hf` and `swr-meter-lf` exceptions after those rules. `testing/**` is ignored except `testing/README.md` (that README was missing, so it was created). `swr-meter/**/build/`, `*.elf`, and `*.map` are ignored. `mscc-ui/Release/windows-wpf/*-install.exe` is ignored. `archive/Avalonia-Migration/**/*.deb` was added. The old `mscc-ui/Avalonia-Migration/**/*.deb` line was kept.

Windows git has `core.ignorecase=true`, so the existing `**/Archive/` rule also hid repo-root `archive/`. Two lines were added right after it: `!/archive/` and `!/archive/**`. PSoC `Archive` folders still match `**/Archive/`. The later deb rule still ignores debs inside `archive/Avalonia-Migration/`.

This Git (2.55.0.windows.5) has no `git rm -z --stdin`. The same untrack was done with `git ls-files -ci --exclude-standard -z` piped to `git rm -r --cached -f --pathspec-from-file=- --pathspec-file-nul`. That removed 3448 tracked paths from the index and left them on disk: PSoC `DP8051` (1530) and `codegentemp` (1303), `obj` (272), in-tree `.deb` (121), `bin` (50), `.pdb` (18), the seven `windows-wpf/*-install.exe` leftovers, three `linux-logs` files, and 144 other build files. Then `git rm -r --cached --ignore-unmatch installers` dropped the old `installers/` index entries (14 paths). No `installers/` path remains in `git ls-files`.

`releases/` docs and `install-mscc.sh` are tracked. Git recorded them as renames from `installers/`. No `.exe` or `.deb` under `releases/` is tracked. The kit files stayed on disk.

`linux-logs/` was already out of the index after the untrack. The folder was then removed from disk. It is not in git and not on disk.

`archive/` holds `keyer-standalone`, `oboe-main`, `Avalonia-Migration`, and `remote-audio-thoughts-ron.odt` (renamed from `remote audio thoughts ron.odt`). 24 old `.deb` files moved with `Avalonia-Migration` and stayed on disk, untracked.

## Grep before the moves

Searched tracked text for `keyer-standalone`, `oboe-main`, and `Avalonia-Migration`, excluding those three trees. No content match for `remote audio thoughts`. The `.odt` was tracked under that filename.

Known stale scripts, left in place for a later order:

- `linux-build/mscc-ui-x64.sh` line 12 sets `AVA` to `mscc-ui/Avalonia-Migration`
- `linux-build/mscc-ui-arm64.sh` line 9, same
- `linux-build/build-mscc-ui-deb-amd64.sh` line 8, same
- `linux-build/build-mscc-ui-deb-arm64.sh` line 8, same
- `linux-build/run-avalonia.sh` lines 8-9, project and bin under that tree
- `linux-build/drop-installers.sh` lines 57 and 71, fallback `copy_latest` from that tree

No STOP. These current build files did not reference the moved folders: `stage.ps1`, `Avalonia/build-mscc-avalonia-deb.ps1`, `Avalonia/publish-for-windows.ps1`, `linux-build/build-mscc-deb-amd64.sh`, `linux-build/build-mscc-firmware-deb.sh`, any `.csproj`, any `.vcxproj`, `Avalonia.aip`.

Other hits are notes and docs, not build scripts: `.mscc-coord` briefs and `COMMANDS.yaml`, `CLAUDE.md`, `README.md`, `handoff.md`, `Avalonia/*.md`, `mscc-ui/README.md`, `keyer-buffer/RESUME.md`, `rpi/CLAUDE.md`, `rpi/CLAUDE-history.md`, `rpi/mscc-deb/resume.md` (calls `oboe-main` unused), and `rpi/PI-LOCAL-WSJTX-2026-09-16.md`.

## Sizes

| | Files on disk in the index | Bytes | MiB |
|---|---|---|---|
| Before | 9116 (14 index paths missing) | 3,774,294,467 | 3599.45 |
| After | 5676 (0 missing) | 477,650,410 | 455.52 |

`git count-objects -vH` after the commit is still about 3.01 GiB (count 6047, in-pack 0). That store does not shrink until a later garbage collect. It was not run.

No tracked file is over 100 MiB (104,857,600 bytes). Ten largest:

| Bytes | Path |
|---|---|
| 25,951,253 | `utility-scripts/Windows/dist/pill-diag.exe` |
| 16,294,224 | `archive/Avalonia-Migration/publish/linux-arm64-sc/System.Private.CoreLib.dll` |
| 14,572,000 | `mscc-ui/installer/windows/payload/utilities/vc_redist.x64.exe` |
| 13,767,776 | `mscc-ui/installer/windows/payload/utilities/vc_redist.x86.exe` |
| 12,717,715 | `mscc-ui/installer/windows/payload/Keyer Firmware/keyer-flash-gui.exe` |
| 12,717,715 | `firmware-programmers/windows/keyer-flash/keyer-flash-gui.exe` |
| 10,848,184 | `archive/Avalonia-Migration/publish/linux-arm64/libSkiaSharp.so` |
| 10,848,184 | `archive/Avalonia-Migration/publish/linux-arm64-sc/libSkiaSharp.so` |
| 10,277,328 | `mscc-ui/installer/windows/payload/utilities/vcredist_x64.exe` |
| 9,578,376 | `mscc-ui/installer/windows/payload/Keyer Firmware/keyer-flash.exe` |

## Still tracked

- `factory/` (19 files: README plus freq, iq, and power for the six radio lines)
- `keyer-buffer/Release/Keyer-MCU-app-20261126.hex` and `Keyer-MCU-full-20261126.hex`
- Versioned PSoC images, each as `.hex` and `.cyacd`: Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Ultimus-Legacy 6.237, Proficio-MKII-PTT 3.246, Proficio-MKII-ATU 4.247, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246
- `firmware-programmers/windows/keyer-flash/keyer-flash.exe`, `keyer-flash-gui.exe`, and `firmware-programmers/windows/stm32-flash/stm32-app-flash.exe`
- `mscc-ui/Release/windows-wpf/ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `MsccRemotePhones.exe`, plus `libusb-1.0.dll`, `portaudio_x86.dll`, `pthreadVC2.dll`, and `MsccRemotePhones.dll`
- The seven `windows-wpf/*-install.exe` files are on disk and not tracked

`git ls-files -ci --exclude-standard` is empty. No `installers/` path. No `linux-logs/` path.

## Commits

- Cleanup: `0cdec3f656bb5f857b88e229bb8b0cacc0c96e3a` — `Reorg 01: gitignore, untrack build junk, archive unused folders`
- Report: this commit — `Reorg 01: report`

## Skipped or STOP

No STOP. Nothing was skipped from the order.

Before this brief was found, this session ran `git fetch` and read-only status in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station` because the file is not in that repo. No file there was edited, and nothing was committed or pushed there. After the brief was read, that repo was not touched. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not touched.

## Checklist

- [x] Remote is `https://github.com/N8VET/multus-mscc.git` (fetch and push)
- [x] Did not pull, merge, rebase, or push
- [x] Did not edit `mscc-station`. A read-only `git fetch` there happened before this brief was found. `C:\mscc-net9`, `C:\mscc-avalonia`, and `%LocalAppData%` were not touched
- [x] Did not run servers, installers, or Connect
- [x] Did not edit program source
- [x] `.gitignore` no longer re-includes all of `installers/`
- [x] `releases/` `.exe` / `.deb` / `.msi` / `.bin` ignored, with meter-folder exceptions in place
- [x] `testing/` contents ignored; `testing/README.md` tracked
- [x] `swr-meter/**/build/` ignored
- [x] `windows-wpf/*-install.exe` ignored and untracked (files still on disk)
- [x] Previously tracked ignored files removed from the index
- [x] `installers/` gone from the index; `releases/` docs and scripts added; no kits staged
- [x] `linux-logs/` gone from git and from disk
- [x] `archive/` created; the four items moved
- [x] Grep done; did not stop
- [x] `git ls-files -ci --exclude-standard` is empty
- [x] factory, keyer hex, PSoC hex/cyacd, flash-tool exes, and windows-wpf server exes still tracked
- [x] No tracked file over 100 MiB
- [x] Before and after tracked sizes recorded
- [x] Commit 1 message: `Reorg 01: gitignore, untrack build junk, archive unused folders`
- [x] Commit 2 message: `Reorg 01: report`
