# reorg-05b: archive leftover mscc-ui

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order parks the leftover WPF tree and puts the helper scripts in
`tools/`, so the repo root no longer has an `mscc-ui/` folder.

- The leftover `mscc-ui/` tree (WPF client source, WPF installer,
  old `Release/` drops, and the loose notes in that folder) moves to
  `archive/wpf/`. Tracked files move with `git mv`. Binaries that
  should not be in git are untracked and left on disk, ignored. Nothing
  in that tree is deleted.
- The helper scripts in `utility-scripts/` move to `tools/scripts/`.
  These are Stew's radio test and calibration tools, not archive
  material.
- The four large Visual C++ redistributable installers under
  `source/firmware/utilities/` are untracked and ignored, and left on
  disk. The canonical flash tools under `source/firmware/programmers/`
  stay tracked. The three small bootloader files in `utilities/` stay
  tracked.
- The stale `keyer-buffer` path in `KEYER-MEMORY-GUI-GUIDE.md` is
  fixed. The one live script that still names `mscc-ui/`
  (`cross-arm64.sh`) drops that fallback.
- After this order the root `mscc-ui/` folder is gone.

No compile is required. Do not bump versions and do not change
program logic. The shipped kit file names stay the same.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not run** any `.exe`, server, Connect, `Initialize.bat`, or
  `mscc-ui/installer/windows/stage.ps1` (or the copy of that script
  after it moves to `archive/`).
- **Do not push. Do not pull, merge, or rebase.**
- **Do not change program source logic** and **do not bump versions.**
  Windows ms-sdr stays **3.219**. Ubuntu stays **3.216**. Pi stays
  **3.227**. The Avalonia app stays **1.8.0**. The kit stays
  **R12-02-0**.
- **Do not delete** leftover binaries from disk. Untrack what should
  no longer be in git; move ignored and untracked leftovers with the
  archive folder; leave them on disk.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb`
  files, `source/servers-windows/output/`, `archive/wpf/Release/`,
  the archived payload binaries, or anything under `testing/` except
  `testing/README.md`.
- If a log or doc you edit contains a radio IP, mask it (LF ends in
  .96, HF ends in .99).
- Use PowerShell. Do not use `&&` between commands; use `;`. This Git
  has no `git rm -z --stdin`; use `--pathspec-from-file=- --pathspec-file-nul`
  if you must untrack a list.
- `pwsh` may be missing. PathCheck may run under Windows PowerShell
  5.1, as in order 5.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `2465694`
   (`Reorg 05: report`), plus this brief and the updated proposal if
   they are still untracked or modified, and the already-known
   untracked folder
   `mscc-ui/installer/windows/payload/Black Pill Firmware/`.
   Record `git log -3 --oneline` and `git branch -vv` in the report.
   **STOP** if HEAD is not `2465694` (or a later commit Stew has
   already accepted), or if the tree has unexpected dirty files.
   The brief, the modified proposal, and that untracked Black Pill
   folder are expected; add the brief and the proposal in the first
   commit of this order. Do not add the Black Pill tools.
4. Confirm these exist (read only). **STOP** if any is missing:
   - `mscc-ui\windows-work-tree\mscc-mscc\`
   - `mscc-ui\installer\windows\MSCC.aip`
   - `mscc-ui\installer\windows\stage.ps1`
   - `mscc-ui\Release\windows-avalonia\ms-sdr-MKII.exe`
   - `mscc-ui\Release\windows-wpf\ms-sdr-MKII.exe`
   - `utility-scripts\README.md`
   - `source\firmware\programmers\windows\keyer-flash\keyer-flash.exe`
   - `source\firmware\programmers\windows\stm32-flash\dfu-util.exe`
   - `source\firmware\utilities\bootloader.exe`
   - `source\client\KEYER-MEMORY-GUI-GUIDE.md`
   - `source\client\build\deploy-to-working-folder.ps1`
   - `source\servers-rpi\build\cross-arm64.sh`
5. Confirm `source\servers-windows\init-files\src-a` exists and is an
   empty folder. Remove it in step 4. If it already has files,
   **STOP** and report what is in it.

## Decisions already made (do not reopen)

1. Leftover `mscc-ui/` goes to `archive/wpf/`, not to `reference/`.
   This repo will not grow a `reference/` folder.
2. `utility-scripts/` goes to `tools/scripts/`. It is live helper
   tool source, not archive material.
3. Canonical flash tools under `source/firmware/programmers/` stay
   tracked (`keyer-flash.exe`, `keyer-flash-gui.exe`, `dfu-util.exe`,
   `stm32-app-flash.exe` and their companions).
4. The three small unique utilities stay tracked:
   `source/firmware/utilities/bootloader.exe`,
   `Bootloader_Utils.dll`, and `CyUSB.dll`.
5. The four Visual C++ redistributable installers in
   `source/firmware/utilities/` (`vc_redist.x64.exe`,
   `vc_redist.x86.exe`, `vcredist_x64.exe`, `vcredist_x86.exe`) are
   untracked, ignored, and left on disk. They are not unique source,
   they are large, and the Avalonia kit does not ship them.
6. Old server drops, the WPF payload binaries, `pill-diag.exe` under
   `utility-scripts/Windows/dist/`, and leftover
   `source/servers-windows/*/Release/bin/` programs are untracked,
   ignored, and left on disk. Do not delete them.
7. No compile. No version bump. Kit file names stay the same.

## Steps

### 1. Record the before kit file names and the leftover inventory (read only)

Copy the before kit name list from `.mscc-coord/reorg-05-report.md`
(the eight server drop names, Black Pill names, utilities shipped
vs not shipped, the 23 init-files, the 16 PSoC files, and the four
keyer names). You will compare this list again after PathCheck.

Also record, in the report:

- Tracked file count under `mscc-ui/` (today 348)
- The untracked `payload/Black Pill Firmware/` tool files
- Ignored leftovers still on disk under `mscc-ui/Release/` (the
  `avalonia/**/*.deb` files, the `windows-wpf/*-install.exe` files,
  and any `.pdb` files)
- That `src-a` is empty

`git mv` does **not** move untracked or ignored files. You must move
those leftovers with the filesystem so `mscc-ui/` can be removed, and
so nothing is deleted.

### 2. Move untracked and ignored `mscc-ui/` leftovers, then `git mv` the rest

Create `archive\wpf` if needed. First park the files git will not
carry, into the same relative place under `archive\wpf\`:

- Untracked `mscc-ui\installer\windows\payload\Black Pill Firmware\`
  → `archive\wpf\installer\windows\payload\Black Pill Firmware\`
- Ignored `mscc-ui\Release\avalonia\**\*.deb`
  → the matching path under `archive\wpf\Release\avalonia\`
- Ignored `mscc-ui\Release\windows-wpf\*-install.exe` and any
  `.pdb` files under `mscc-ui\Release\`
  → the matching paths under `archive\wpf\Release\`

Use `Move-Item` (or a copy-then-confirm-then-remove of only those
leftover files). Do not delete a source file until it is present at
the destination. Do not stage these binaries.

Then move the tracked tree:

```
git mv mscc-ui archive\wpf
```

If `git mv` cannot rename the folder in one step because something
was left behind, move the tracked children the same way
(`installer`, `Release`, `windows-work-tree`, and the loose notes)
into `archive\wpf\` and then remove the empty `mscc-ui` folders.
The end layout is:

```
archive/wpf/
  installer/windows/     MSCC.aip, stage.ps1, README, settings-note.rtf, payload/
  Release/               windows-avalonia/, windows-wpf/, avalonia/
  windows-work-tree/mscc-mscc/
  the loose notes that were at the root of mscc-ui/
```

The loose notes (`README.md`, `STEW-NR-AN-PUNCHLIST.md`,
`FM-FROM-GSDR.md`, `SWR-METER-MSCC-SUMMARY.txt`, the two `.docx`
files, and `main tab.png`) stay with this archive folder. They are
historical WPF notes, not current operator guides, so they do not go
to `docs/`.

After the moves, confirm there is no `mscc-ui\` folder left at the
repo root. Remove empty leftover directories if that is all that
remains. **STOP** if any file is still under a root `mscc-ui\`
folder.

### 3. Untrack leftover binaries; update `.gitignore`

Leave every file you untrack on disk.

**Archived WPF drops and payload.** `git rm --cached` (not `git rm`)
every tracked file under:

- `archive/wpf/Release/`
- `archive/wpf/installer/windows/payload/`

Also `git rm --cached` the MSVC leftovers under the archived WPF
source (`*.tlog`, `*.recipe`, `*.lastbuildstate`,
`Release/bin/*`, `FileListAbsolute.txt`). Leave the WPF *source*
tracked (`mscc-mscc` projects, `.cs`, `.xaml`, `.sln`, and the
installer files `MSCC.aip`, `stage.ps1`, `README.md`,
`settings-note.rtf`).

**Old policy leftover in `source/servers-windows`.** `git rm --cached`
the leftover programs still tracked under
`source/servers-windows/*/Release/bin/` (the `.exe` and `.dll`
files) and the `FileListAbsolute.txt` files next to them. Official
programs live in `source/servers-windows/output/`, which is already
ignored.

**Visual C++ redistributables.** `git rm --cached` these four files
and leave them on disk:

- `source/firmware/utilities/vc_redist.x64.exe`
- `source/firmware/utilities/vc_redist.x86.exe`
- `source/firmware/utilities/vcredist_x64.exe`
- `source/firmware/utilities/vcredist_x86.exe`

**Do not** untrack `bootloader.exe`, `Bootloader_Utils.dll`, or
`CyUSB.dll`.

**Do not** untrack anything under `source/firmware/programmers/`.

Add or update `.gitignore` so these stay out of git (adjust only if
a shipping file would match):

```
# Archived WPF leftovers (keep on disk, do not track)
archive/wpf/Release/
archive/wpf/installer/windows/payload/

# Visual C++ redistributables (not unique source; not in the Avalonia kit)
source/firmware/utilities/vc_redist*.exe
source/firmware/utilities/vcredist*.exe

# Leftover in-tree server build copies (official drop is output/)
source/servers-windows/**/Release/bin/
source/servers-windows/**/FileListAbsolute.txt

# Helper script build output
tools/scripts/Windows/dist/
tools/scripts/**/__pycache__/
```

Retarget or remove the old `mscc-ui/Release/...` and
`mscc-ui/Avalonia-Migration/**/*.deb` ignore rules so they match
the new archive paths (or drop them once the `archive/wpf/Release/`
rule covers those files).

### 4. Remove the empty `src-a` folder

```
Remove-Item -LiteralPath source\servers-windows\init-files\src-a
```

Only if it is still empty. Do not touch the 23 init-files.

### 5. `git mv utility-scripts` to `tools/scripts/`

```
mkdir tools
git mv utility-scripts tools\scripts
```

Then `git rm --cached tools/scripts/Windows/dist/pill-diag.exe`
(leave the 25 MiB file on disk). The `pill-diag.py`,
`build-pill-diag.cmd`, `libusb-1.0.dll`, and the other scripts
stay tracked. The new gitignore rules above must cover `dist/` and
`__pycache__/`.

If any living doc names `utility-scripts/`, update it to
`tools/scripts/`.

### 6. Path and doc fixes (same commit)

**Live script.** In `source/servers-rpi/build/cross-arm64.sh`,
`find_pa_deb` still tries

`$ROOT/mscc-ui/Release/avalonia/arm64/mscc-portaudio_19.8.2_arm64.deb`

as a third fallback. Remove that one line. Keep the two paths under
`source/servers-rpi/` (`pi-install/packages/` and `mscc-portaudio/`).
The second of those files is present today. Do not point this script
at `archive/`. Do not change how the script uses a found `.deb`.

**Keyer guide.** In `source/client/KEYER-MEMORY-GUI-GUIDE.md`, change
the backend-protocol line from `worktrees/keyer-buffer/...` and
`keyer-buffer/RESUME.md` to:

`source/firmware/keyer/KEYER-MEMORY.md`, `source/firmware/keyer/RESUME.md`

In the same file, if the "Linux host" line still says
`worktrees/ms-sdr-linux/RESUME.md`, point it at
`source/servers-linux/ms-sdr/README-LINUX.md` or the nearest existing
readme in that tree. Do not rewrite the guide.

**Living docs** (current paths only; leave historical cmd notes
alone):

- Root `README.md` (the `mscc-ui/` section)
- `INSTALL-UBUNTU.md` (it still points at
  `mscc-ui/Release/avalonia/` for old debs; point readers at
  `releases/ubuntu-amd64/` and `testing/amd64/` instead)
- `source/client/README.md` and `source/client/INSTALL-MSCC-UI.md`
  if they still name `mscc-ui/`
- `source/servers-windows/README.md` (WPF is now in `archive/wpf/`)
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` current tables, if they
  still present `mscc-ui/` as a live folder
- `CLAUDE.md` / `AGENTS.md` sentences that describe where the WPF
  tree *currently* lives. Do not rewrite old cmd-121b paragraphs.

Do not edit program `.c` / `.h` / `.cs` files. A comment that only
names a moved path is allowed only if you must.

### 7. Verify (no build, no install)

Confirm all of this, and put the results in the report:

- There is no `mscc-ui\` folder at the repo root.
- `archive\wpf\` holds the WPF source, the installer files, the
  loose notes, and the on-disk Release / payload leftovers.
- `tools\scripts\` holds the former `utility-scripts/` tree.
- `source\servers-windows\init-files\src-a` is gone.
- Canonical programmers tools are still tracked. The three small
  `utilities\` bootloader files are still tracked. The four VC++
  redistributables are untracked and still on disk. `pill-diag.exe`
  is untracked and still on disk. The old Release and payload
  binaries are untracked and still on disk (not deleted).
- Windows ms-sdr is still 3.219. Ubuntu 3.216. Pi 3.227. App 1.8.0.
  Kit R12-02-0. `increment-version.ps1` was not edited.

PathCheck only, and not at `C:\mscc-avalonia`:

```
powershell -NoProfile -File source\client\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut -Target "C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\testing\windows"
```

Confirm it reports PathCheck PASS, writes nothing into
`testing\windows`, and writes nothing into `C:\mscc-avalonia`.
If `stage-avalonia-installer.ps1` has `-PathCheck`, run that too
the same way. The planned kit file *names* must match the before
list from step 1.

Grep live build, deploy, stage, and packager scripts for `mscc-ui`.
**STOP** if a live script still uses `mscc-ui/` as a current path
(historical comments in archived files and old cmd notes are
allowed). Also grep for a repo-root `utility-scripts/` path in
living docs you updated.

Also confirm:

- `git ls-files -ci --exclude-standard` is empty
- No tracked file is over 100 MiB
- The new tracked size (file count and MiB)
- `git ls-files` does not list `source/servers-windows/output/`,
  `archive/wpf/Release/`, `archive/wpf/installer/windows/payload/`,
  the four VC++ redistributables, or `pill-diag.exe`
- `git ls-files source/firmware/programmers` still includes
  `keyer-flash.exe`, `keyer-flash-gui.exe`, `dfu-util.exe`, and
  `stm32-app-flash.exe`

Do not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or
`%LocalAppData%`. You may record their directory mtimes (order 5
had `C:\mscc-avalonia` at 2026-11-29 1:12:34 PM ET and
`C:\mscc-net9` at 2026-11-28 11:54:56 AM ET).

### 8. Commits (no push)

```
git commit -m "Reorg 05b: archive leftover mscc-ui"
```

Include the moves, the untrack steps, `.gitignore`, the path and
doc fixes, this brief, and the updated proposal. Do not stage
`archive/wpf/Release/`, the archived payload binaries, the four
VC++ redistributables, `pill-diag.exe`, or `output/`. Do not push.
Record the hash.

Then write `.mscc-coord/reorg-05b-report.md` with: pre-check, what
moved, what was untracked and left on disk, confirmation
`mscc-ui/` is gone, the before and after kit file names, PathCheck,
confirmation you did not run any program or `stage.ps1`,
confirmation you did not touch `mscc-station` / `C:\mscc-net9` /
`C:\mscc-avalonia` / `%LocalAppData%`, leftover old-path mentions,
both commit hashes, the tracked size, and anything skipped. Then:

```
git add .mscc-coord/reorg-05b-report.md
git commit -m "Reorg 05b: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-05b-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [ ] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [ ] `git mv` of leftover `mscc-ui/` to `archive/wpf/`; untracked and ignored leftovers moved on disk, not deleted
- [ ] Root `mscc-ui/` folder is gone
- [ ] `git mv utility-scripts tools/scripts`
- [ ] Canonical `source/firmware/programmers/` tools still tracked; `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll` still tracked
- [ ] Four VC++ redistributables, archived Release/payload binaries, `pill-diag.exe`, and leftover `servers-windows/*/Release/bin/` programs untracked, ignored, and still on disk
- [ ] Empty `source/servers-windows/init-files/src-a` removed
- [ ] `KEYER-MEMORY-GUI-GUIDE.md` no longer names `keyer-buffer`
- [ ] `cross-arm64.sh` no longer names `mscc-ui/`
- [ ] Living docs updated; historical cmd notes left alone
- [ ] `deploy-to-working-folder.ps1 -PathCheck -NoShortcut` passed, was not aimed at `C:\mscc-avalonia`, and wrote nothing; kit file names match
- [ ] Live-script grep for `mscc-ui/` is clean; `git ls-files -ci --exclude-standard` is empty
- [ ] No kit binaries, no `output/`, no archived Release/payload binaries, no `.pdb` committed; no tracked file over 100 MiB; tracked size recorded
- [ ] Commit 1: `Reorg 05b: archive leftover mscc-ui`
- [ ] Commit 2: `Reorg 05b: report`
