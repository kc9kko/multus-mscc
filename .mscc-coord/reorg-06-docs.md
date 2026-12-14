# reorg-06: docs for the new layout

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order rewrites the living docs so they describe *this* repo, with
you as the owner, and parks the old Ron-era root docs instead of
deleting them.

- Root `CLAUDE.md`, `AGENTS.md`, `README.md`, and
  `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` are rewritten for the new
  folder layout and for Stew's ownership.
- The current text of those files, and the obsolete `handoff.md`,
  are moved into `archive/docs/` so nothing is lost.
- Stale path leftovers in a short list of still-used files are fixed.
- Tracked publish output under `archive/Avalonia-Migration/publish/`
  is untracked, left on disk, and ignored.
- `docs/NOT-IN-GIT-COPY-LIST.md` is written for the copy to NEW-HP:
  every ignored or untracked folder group on Shack, with path, size,
  what it is, and whether NEW-HP needs it.
- A short later-items list, with a priority on each item, goes into
  the living docs.

No compile. No version or program-logic changes. Do not squash and
do not push.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not run** any `.exe`, server, Connect, `Initialize.bat`, or
  `stage.ps1`. Shack is the radio PC.
- **Do not push. Do not pull, merge, or rebase.**
- **Do not change program source logic** and **do not bump versions.**
  Windows ms-sdr stays **3.219**. Ubuntu stays **3.216**. Pi stays
  **3.227**. The Avalonia app stays **1.8.0**. The kit stays
  **R12-02-0**. Do not edit `.c`, `.h`, or `.cs` files.
- **Do not delete** leftover binaries from disk. Untrack what should
  no longer be in git and leave the files on disk.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb`
  files, `source/servers-windows/output/`, archived Release or payload
  binaries, or anything under `testing/` except `testing/README.md`.
- If a log or doc you edit contains a radio IP, mask it (LF ends in
  .96, HF ends in .99).
- Use PowerShell. Do not use `&&` between commands; use `;`.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `caf709b`
   (`Reorg 05b: report`), plus this brief and the updated proposal if
   they are still untracked or modified. Record `git log -3 --oneline`
   and `git branch -vv` in the report. **STOP** if HEAD is not
   `caf709b` (or a later commit Stew has already accepted), or if the
   tree has unexpected dirty files. The brief and the modified
   proposal are expected; add them in the first commit of this order.
4. Confirm these exist (read only). **STOP** if any is missing:
   - `CLAUDE.md`, `AGENTS.md`, `README.md`, `handoff.md`
   - `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`
   - `source/client/INSTALL-MSCC-UI.md`
   - `releases/windows-legacy-wpf/INSTALL.md`
   - `source/servers-rpi/CLAUDE.md`
   - `source/servers-rpi/CLAUDE-history.md`
   - `archive/Avalonia-Migration/publish/`
   - `source/client/kit-versions.md` with `kit=R12-02-0` and `gui=1.8.0`

## Decisions already made (do not reopen)

1. This is Stew's repo `N8VET/multus-mscc`. Stew owns the Avalonia
   client, the Windows / Ubuntu / Pi servers, the PSoC and keyer
   firmware, the flash tools, the SWR meter (HF and LF), and Maximus.
   Ron stays on the WPF client in `mscc-station`. Finished Ron
   projects are pulled over only if Stew chooses.
2. The old root `CLAUDE.md`, `AGENTS.md`, and
   `MSCC-WHERE-THINGS-LIVE.md` are copied into `archive/docs/` first,
   then the roots are rewritten. Do not delete the old text.
3. `handoff.md` is obsolete (dated 2026-10-07, still points at
   `mscc-station`). Archive it. Do not leave a root `handoff.md`.
   New `AGENTS.md` must not tell anyone to read `handoff.md`.
4. `source/servers-rpi/CLAUDE-history.md` is historical. Add a short
   header that old path names are historical. Do not rewrite the
   body. Give `source/servers-rpi/CLAUDE.md` a current-layout intro
   at the top; do not rewrite the old session notes in that file.
5. `archive/Avalonia-Migration/publish/` is untracked, ignored, and
   left on disk (256 files, about 131 MiB today, including the
   16,294,224-byte `System.Private.CoreLib.dll`).
6. `docs/NOT-IN-GIT-COPY-LIST.md` is written in this order, from a
   fresh measurement on Shack. Stew will copy from that list by hand
   to NEW-HP.
7. No squash and no push in this order. After this order is reviewed,
   a later brief will cover the squash and the first push. Stew must
   say go before either happens.

## What the new living docs must say

Rewrite in plain, definite wording. These four files are current
operating docs, not a history of the reorg.

**Owner and GitHub.** Canonical remote is
`https://github.com/N8VET/multus-mscc.git`. Owner is Stew (N8VET).
Do not present this repo as `w4mmp-ron/mscc-station`. Do not use
Ron's shared "cut release" rules (pull --rebase, one combined Ron/Stew
release, "no Avalonia in a release", "nothing goes into git before cut
release"). Those belong in the archived history files only.

**Who owns what.**

- Stew, in this repo: Avalonia (`source/client/`), Windows servers
  (`source/servers-windows/`), Ubuntu servers (`source/servers-linux/`),
  Pi servers (`source/servers-rpi/`), PSoC and keyer firmware and
  flash tools (`source/firmware/`), SWR meters (`swr-meter/`, HF and
  LF), and Maximus.
- Ron: the live WPF client, in `mscc-station` and `C:\mscc-net9`.
  A snapshot sits in `archive/wpf/`. It is not built or shipped from
  this repo.
- Ron's Pi 2W / Orange Pi experiments stay in his repo until a
  project is finished and Stew decides to support it here.

**Layout (short map).** `source/client/`, `source/servers-windows/`
(output is git-ignored), `source/servers-linux/`, `source/servers-rpi/`,
`source/firmware/` (`radio-psoc`, `keyer`, `programmers`, `black-pill`,
`utilities`), `factory/`, `swr-meter/` (`HF/HF_SWR_R4_2`, `LF/LF_SWR_R4_1`),
`releases/` (one current kit per flavor), `testing/` (`windows`,
`amd64`, `arm64`), `tools/scripts/`, `archive/`, `docs/`, `.mscc-coord/`.

**Release flow.** Build in `source/`. Compiler output is git-ignored
(`output/`, `publish/`, `bin/`, `obj/`). Copy a kit into
`testing/windows`, `testing/amd64`, or `testing/arm64` and try it.
When the test passes, clear `testing/` and put the current kit in the
matching `releases/` folder *and* attach it to a GitHub Release. There
is one current kit per flavor. MSCC kit `.exe` and `.deb` files are
not committed. SWR meter `.bin` files under `releases/swr-meter-hf/`
and `releases/swr-meter-lf/` are committed. The kit number is separate
from the app version: today the kit is **R12-02-0** and the Avalonia
app is **1.8.0**, from `source/client/kit-versions.md`. That file is
the source of the kit README version table (GUI, Windows servers, Pi
servers, Ubuntu servers, PSoC firmware, keyer firmware) and of the
GitHub Release notes table.

**Standing Build rules** (must appear in `CLAUDE.md` and `AGENTS.md`):

- Commit only. Build does not push.
- One machine at a time.
- Pull before a new commit on a host. **Build itself never pulls,
  merges, or rebases.** That pull is for the person (or a later
  order that explicitly says Stew has pulled).
- After a Build order: write the report file, commit it, and reply
  with only the hash and the path.
- STOP notes up front. Plain definite wording. Printable checklists.
- Shack is the radio PC: never run servers or kit executables, never
  Connect.
- Never touch `C:\mscc-net9`, `C:\mscc-avalonia`, or the real
  `%LocalAppData%`.
- Never run `Initialize.bat`.
- Never commit `bin/`, `obj/`, `publish/`, or kit binaries.
- Mask IPs (LF ends in .96, HF ends in .99).
- PSoC and Keil firmware builds only on Shack.
- stew-HP `.deb` work ends with `pkexec apt install` and a version
  check.
- Avalonia Windows briefs end with publish, then deploy, then Stew
  compiles `Avalonia.aip`.
- No new protocol commands without Stew's OK.

**`README.md`** is the operator and folder map. **`CLAUDE.md`** and
**`AGENTS.md`** are the working rules (they must agree; if they
differ, `CLAUDE.md` wins). **`MSCC-WHERE-THINGS-LIVE.md`** is the
detailed map (Avalonia, Windows servers, Ubuntu, Pi, firmware,
factory, SWR meters, live-PC folders, later items). WPF is described
there as Ron's work in `mscc-station`, with only a snapshot here.

**Later items** (put this list in `CLAUDE.md` or
`MSCC-WHERE-THINGS-LIVE.md`, and point to it from `AGENTS.md`). Each
item has a priority. Do not start this work in order 6.

| Item | Priority |
|---|---|
| Port the Pi 3.227 two-meter SWR work and `TO_GUI=1` into the Windows and Ubuntu servers (Ron flagged this urgent) | Later, but first among later items |
| A utilities / offline kit (includes the VC++ redistributables) | Later |
| Catch the LF SWR meter up to HF R4.2 | Later |
| Strip the Avalonia SWR settings | Later |
| Ubuntu ms-sdr 3.216 vs Pi 3.227 drift | Later |
| The Pi `mscc-portaudio` packager path | Later |
| Ubuntu `build-deb` still pulling `mscc-init-gui` / `mscc-volume` from `source/servers-rpi/` | Later |
| Pi packager WPF payload leftover | Later, only if a live script still reads the archived payload. Order 5 already retargeted the packager to `source/firmware/`. Confirm with a grep. If it is already clean, mark this item done. |
| Ubuntu FM / session / cal tests | Later |
| The client build stamp | Later |

## Steps

Every step below is **Immediate** (do it in this order) unless it
says Later.

### 1. Archive the current root docs (Immediate)

Create `archive/docs` if needed. Copy, then `git add`, these files
*before* you rewrite the originals, so the old text is committed:

- `CLAUDE.md` → `archive/docs/CLAUDE-mscc-station-era.md`
- `AGENTS.md` → `archive/docs/AGENTS-mscc-station-era.md`
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` →
  `archive/docs/MSCC-WHERE-THINGS-LIVE-2026-11-30.md`

Add a two-line header at the top of each archived copy: this is a
historical snapshot from before the Stew-repo docs rewrite; paths and
rules in the file may name `mscc-station` and the old layout.

```
git mv handoff.md archive/docs/handoff-2026-10-07.md
```

Add the same kind of historical header. There must be no root
`handoff.md` after this.

### 2. Rewrite the four living docs (Immediate)

Rewrite `CLAUDE.md`, `AGENTS.md`, `README.md`, and
`.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` so they match the section
"What the new living docs must say." Keep them short enough to use.
Do not paste the whole reorg history into them. A one-line pointer
to `archive/docs/` and to this brief is enough.

Update `INSTALL-UBUNTU.md` only if it still names a retired current
path. Path fixes in the next step cover the known leftovers.

### 3. Fix the remaining stale-path files (Immediate)

- `releases/windows-legacy-wpf/INSTALL.md`: it still points at
  `../../mscc-ui/installer/windows/README.md` and at
  `w4mmp-ron/mscc-station` releases, and it uses `../rpi/` and
  `../linux/`. Point the installer-README link at
  `../../archive/wpf/installer/windows/README.md`. Point readers at
  this repo's `releases/` and `https://github.com/N8VET/multus-mscc`
  for kits that this repo ships. This folder is a legacy WPF kit
  snapshot; do not pretend this repo still cuts that installer.
  Mask any radio IP if you find one.
- `source/client/INSTALL-MSCC-UI.md`: rewrite current paths. Build
  and test kits live under `source/client/build/` and
  `testing/arm64/` or `testing/amd64/`. Official kits live under
  `releases/pi-arm64/` and `releases/ubuntu-amd64/`. Remove
  `rpi/pi-install/` and `mscc-station` as current paths. The
  install prefix `/opt/mscc-ui/` is the *on-machine* path and may
  stay. Point remote-audio notes at
  `source/servers-windows/mscc-remote-audio/`.
- `AGENTS.md` (the new one) must not keep the cmd-121b paragraph as
  current work. The archived `AGENTS-mscc-station-era.md` keeps that
  history.
- `source/servers-rpi/CLAUDE.md`: add a short intro at the top:
  this tree is `source/servers-rpi/`, Stew owns it, root rules are
  in the new root `CLAUDE.md`, and path names such as `mscc-ui/` or
  `utility-scripts/` in the notes below are historical. Do not
  rewrite the body of the old notes.
- `source/servers-rpi/CLAUDE-history.md`: add only a short header
  that the file is historical and that old root names
  (`rpi/`, `mscc-ui/`, `utility-scripts/`) are not current. Do not
  rewrite the body.

Root `CLAUDE.md` blob URLs that still say `installers/rpi` or
`installers/windows` go away when you rewrite that file. The
archived copy keeps them.

### 4. Untrack archived publish output (Immediate)

```
git rm --cached -r archive/Avalonia-Migration/publish
```

Leave the files on disk. Also `git rm --cached` any other tracked
compile output under `archive/` that is clearly `publish/`,
`bin/Debug`, `bin/Release`, or `obj/` (not packaging scripts such
as `archive/linux-mscc-deb-1.0.53/packaging/usr/share/mscc/bin/*.sh`,
and not `oboe-main` source).

Add `.gitignore` rules *after* the `!/archive/**` re-include, in
the same style as the `archive/wpf/` rules:

```
archive/Avalonia-Migration/publish/
```

Add any extra `archive/**/publish/` or SDK `bin/obj` rules you need
so a later add does not bring those files back. `git ls-files -ci
--exclude-standard` must be empty. Confirm
`git ls-files archive/Avalonia-Migration/publish` is empty and the
folder is still on disk.

### 5. Write `docs/NOT-IN-GIT-COPY-LIST.md` (Immediate)

This file is for Stew's manual copy to NEW-HP. Measure on Shack in
this order; do not invent sizes. Include a refresh command so the
list can be rebuilt later:

```
git status --ignored --porcelain=v1 -uall
```

A short script next to the command (PowerShell or Python) that rolls
the `!!` and `??` paths up by folder, with file count and size, is
required. Put the script in the same doc, in a fenced block, so it
can be pasted and run again.

For each group give: path, approximate size, file count, what it is,
and a NEW-HP need of exactly one of: **needed to build**, **useful as
reference**, or **not needed**.

Group the list (do not list every object file). It must cover at
least:

- `releases/_old/` (old WPF installers, about 230 MiB today)
- Current ignored kits under `releases/windows-avalonia/`,
  `releases/windows-legacy-wpf/`, `releases/ubuntu-amd64/`
  (meter `.bin` files are tracked; do not list those as missing
  from git)
- `archive/linux-old-debs/`
- `archive/Avalonia-Migration/` ignored `.deb` files and, after
  step 4, `archive/Avalonia-Migration/publish/`
- `archive/wpf/Release/` (about 1.69 GiB today: old Avalonia
  Linux debs, old WPF R9 installers, and the old Windows server
  drops)
- `archive/wpf/installer/windows/payload/` (about 31 MiB)
- `archive/wpf/windows-work-tree/` ignored `.vs` / `bin` / `obj`
  leftovers
- `archive/swr-meter-HF_SWR_R4_1/build/`
- `source/firmware/utilities/` Visual C++ redistributables (the
  four installers; `bootloader.exe`, `Bootloader_Utils.dll`, and
  `CyUSB.dll` are tracked)
- `tools/scripts/Windows/dist/pill-diag.exe` (about 25 MiB)
- `source/servers-windows/output/` (about 22 MiB; official
  Windows server drop)
- Ignored `Release/` / `bin/` leftovers under
  `source/servers-windows/`
- `source/client/publish/` and `source/client/installer-stage/`
- `source/client/src/**/bin/` and `**/obj/`
- `source/firmware/radio-psoc/` Creator build leftovers
  (Archive, Backup, codegentemp, logs; shipping hex stays tracked)
- `source/firmware/keyer/.ca/build/`
- `testing/windows`, `testing/amd64`, `testing/arm64` (empty today)
- SWR meter Arduino / esp32 build leftovers if any exist outside
  git (`swr-meter/ron/build/` was present in a survey)
- Any other ignored group over about 1 MiB that the refresh
  command finds

A survey on Shack just before this brief was written, useful as a
starting checklist (Build must remeasure and replace these numbers):

| Path | About | What it is | NEW-HP |
|---|---|---|---|
| `source/servers-windows/output/` | 22 MiB, 32 files | Official MFC\|Win32 server drop used by Avalonia deploy | **Needed to build** a Windows kit unless NEW-HP rebuilds the servers with MSBuild (`MFC\|Win32`) |
| `source/client/publish/` | 337 MiB | Avalonia publish output | **Not needed** if you publish on NEW-HP. Useful as a shortcut. |
| `source/client/installer-stage/` | 134 MiB | Avalonia installer stage tree | **Not needed** if you restage on NEW-HP. Useful as a shortcut. |
| `source/client/src/**/bin` and `**/obj` | ~778 MiB | .NET build leftovers | **Not needed** (rebuild) |
| `source/firmware/utilities/` VC++ installers | 45 MiB, four `.exe` | Visual C++ redistributables (not in the Avalonia kit) | **Useful as reference** for a later utilities / offline kit. Not needed to build. |
| `tools/scripts/Windows/dist/pill-diag.exe` | 25 MiB | Built helper | **Not needed** (rebuild from `pill-diag.py`) |
| `releases/windows-avalonia/mscc-avalonia-1.8.0-install.exe` | 95 MiB | Current Windows Avalonia kit | **Useful as reference** (last shipped kit). Not needed to build. |
| `releases/windows-legacy-wpf/mscc-net9-R11-19-2-install.exe` | 73 MiB | Last WPF kit kept here | **Useful as reference**. Not needed to build. |
| `releases/ubuntu-amd64/*.deb` | 42 MiB + 1.2 MiB | Current Ubuntu Avalonia and servers kits | **Useful as reference**. Not needed to build. |
| `releases/_old/` | 230 MiB, three old WPF installers | Superseded kits | **Not needed** |
| `archive/wpf/Release/` | 1.69 GiB | Old Linux debs, R9 WPF installers, old server drops | **Not needed** |
| `archive/wpf/installer/windows/payload/` | 31 MiB | Archived WPF installer payload | **Not needed** |
| `archive/Avalonia-Migration/publish/` | 131 MiB (still tracked until step 4) | Old Avalonia publish tree | **Not needed** |
| `archive/Avalonia-Migration/*.deb` | ~0.7 GiB of old UI debs | Old Pi UI packages | **Not needed** |
| `archive/linux-old-debs/` | 8 MiB, 14 files | Old Ubuntu debs | **Not needed** |
| `archive/swr-meter-HF_SWR_R4_1/build/` | 41 MiB | Old meter build | **Not needed** |
| `source/firmware/radio-psoc/` Creator leftovers | ~344 MiB ignored | PSoC build scratch (shipping firmware is already in git) | **Not needed** (PSoC / Keil builds stay on Shack) |
| `source/firmware/keyer/.ca/build/` | part of ~12 MiB ignored under keyer | MPLAB leftovers (shipping hex is in git) | **Not needed** |
| `source/servers-windows/` `Release/` leftovers | tens of MiB | In-tree IntDir / `Release/bin` copies | **Not needed** (`output/` is the official drop) |
| `testing/windows`, `testing/amd64`, `testing/arm64` | empty | Scratch test-kit folders | **Not needed** (create as needed) |
| `swr-meter/ron/build/` | 1.4 MiB | Meter build leftover | **Not needed** (current source and `releases/` `.bin` files are in git) |

Total ignored material on Shack in that survey was about **4.96 GiB**
(plus the still-tracked Migration `publish/` tree, about 131 MiB,
which step 4 moves into the ignored set).

Classification rules: git already has the source, factory files,
shipping firmware, and meter `.bin` files, so NEW-HP does not need
build leftovers to compile. The one build-input that is *not* in git
is `source/servers-windows/output/`.

### 6. Verify (Immediate; no build)

- Grep the living docs for old *current* root paths:
  `mscc-ui/`, `linux/`, `linux-build/`, a repo-root `rpi/`,
  `Avalonia/`, `installers/`, `utility-scripts/`,
  `radio-psoc-firmware`, `keyer-buffer`, `firmware-programmers`.
  **STOP** if a living doc still presents one of those as a current
  path. Historical files under `archive/` (including `archive/docs/`)
  and `source/servers-rpi/CLAUDE-history.md` are exempt. The rpi
  `CLAUDE.md` body may still contain old names if the new intro says
  those notes are historical.
- Confirm there is no root `handoff.md`.
- Confirm `git ls-files archive/Avalonia-Migration/publish` is empty
  and the folder is still on disk.
- `git ls-files -ci --exclude-standard` is empty.
- Report the tracked file count, the total tracked size, and the
  largest tracked file (after the publish untrack that largest file
  should no longer be `System.Private.CoreLib.dll` under
  `archive/Avalonia-Migration/publish/`).
- No tracked file over 100 MiB.
- Versions unchanged: 3.219 / 3.216 / 3.227 / 1.8.0 / R12-02-0.
- `docs/NOT-IN-GIT-COPY-LIST.md` exists, has sizes measured in this
  order, has a NEW-HP column, and has the refresh command.
- You did not touch `mscc-station`, `C:\mscc-net9`,
  `C:\mscc-avalonia`, or `%LocalAppData%`. You may record their
  directory mtimes (order 5b had `C:\mscc-avalonia` at 2026-11-29
  1:12:34 PM ET and `C:\mscc-net9` at 2026-11-28 11:54:56 AM ET).

### 7. Commits (no push)

```
git commit -m "Reorg 06: docs for new layout"
```

Include the archived docs, the rewritten living docs, the stale-path
fixes, `.gitignore`, the untrack of archived publish, the copy list,
this brief, and the updated proposal. Do not stage `publish/`,
`output/`, kit binaries, or archived Release / payload files. Do not
push. Record the hash.

Then write `.mscc-coord/reorg-06-report.md` with: pre-check, which
docs were archived and rewritten, the stale-path fixes, the publish
untrack count, confirmation `docs/NOT-IN-GIT-COPY-LIST.md` was
measured on Shack, the NEW-HP needed-to-build rows, leftover
old-path mentions that were left as history, both commit hashes,
the tracked size, confirmation you did not run any program, and
confirmation you did not touch `mscc-station` / `C:\mscc-net9` /
`C:\mscc-avalonia` / `%LocalAppData%`. Then:

```
git add .mscc-coord/reorg-06-report.md
git commit -m "Reorg 06: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-06-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [ ] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [ ] Old `CLAUDE.md`, `AGENTS.md`, and `MSCC-WHERE-THINGS-LIVE.md` copied to `archive/docs/` before rewrite
- [ ] `handoff.md` is `archive/docs/handoff-2026-10-07.md`; no root `handoff.md`
- [ ] New root docs describe `N8VET/multus-mscc`, Stew's ownership, the new layout, the release flow, kit R12-02-0, and the standing Build rules
- [ ] Later-items list with priorities is in the living docs
- [ ] Stale paths fixed in `releases/windows-legacy-wpf/INSTALL.md`, `source/client/INSTALL-MSCC-UI.md`, and the rpi CLAUDE intro / history header
- [ ] `archive/Avalonia-Migration/publish/` untracked, ignored, and still on disk
- [ ] `docs/NOT-IN-GIT-COPY-LIST.md` written from a fresh Shack measurement, with NEW-HP need and a refresh command
- [ ] Living-doc grep for old current root paths is clean; `archive/` history is exempt
- [ ] `git ls-files -ci --exclude-standard` is empty; tracked size recorded; no tracked file over 100 MiB
- [ ] Commit 1: `Reorg 06: docs for new layout`
- [ ] Commit 2: `Reorg 06: report`
