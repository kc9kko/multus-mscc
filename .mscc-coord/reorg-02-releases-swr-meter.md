# reorg-02: releases layout and SWR meter project

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order sets up the `releases/` folders you will actually use, and turns
`swr-meter/` into a proper project with separate HF and LF firmware.

- When a build is ready to try, it goes in `testing/` (that folder syncs
  with OneDrive). When it is stable, the current kit for that flavor sits
  in `releases/` and is also uploaded to a GitHub Release. The Windows and
  Ubuntu installer files themselves stay out of git. The SWR meter
  firmware `.bin` files *are* kept in git, under `releases/swr-meter-hf/`
  and `releases/swr-meter-lf/`.
- Your current Avalonia Windows installer goes under
  `releases/windows-avalonia/`. The older `mscc-net9-R*` WPF installers
  go under `releases/windows-legacy-wpf/` (kept, not deleted; only the
  newest WPF kit stays in that folder, older ones are moved aside on
  disk). Ubuntu packages go under `releases/ubuntu-amd64/`.
- HF meter source becomes `swr-meter/HF/HF_SWR_R4_2/` (Ron's current
  R4.2). LF meter source is copied from your Arduino folder into
  `swr-meter/LF/LF_SWR_R4_1/` (your R4.1; that Arduino folder is not
  changed). The two meters are different code. Your original HF R4.1
  snapshot is parked in `archive/`.

No server or client code is edited. The Arduino LF folder is only read
and copied from.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Never write into or delete** `C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1`.
  Read and copy only.
- **Do not** run servers, `.exe` programs, Connect, Arduino IDE, or any
  installer / `stage.ps1` / linux-build / publish script.
- **Do not push. Do not pull, merge, or rebase.**
- **No program-source edits** (no `.c`, `.cs`, `.h`, `.ino`, `.ps1`,
  `.sh`, `.vcxproj`, `.aip`). You may edit `.gitignore`, write/move
  markdown and `.txt` docs, and write the short README files this order
  asks for.
- **Do not delete kit binaries** (no `.exe`, `.deb`, or meter `.bin`
  removed from disk). Older kits are moved aside, not thrown away.
- Use PowerShell. Do not use `&&` between commands; use `;`.
- If a STOP below is hit, stop, write what you found, and do not commit
  a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `4d0db3a`
   (`Reorg 01: report`), plus this brief and the updated proposal if they
   are still untracked. Record `git log -3 --oneline` and `git branch -vv`
   in the report. **STOP** if the tree has unexpected dirty files, or if
   HEAD is not `4d0db3a` (or a later commit Stew has already accepted).
   Untracked `.mscc-coord/reorg-02-releases-swr-meter.md` and a modified
   proposal file are expected; add them in the first commit of this order.
4. Confirm these sources exist (read only). **STOP** if either is missing:
   - `swr-meter\ron\HF_SWR_R4_2\` (sketch files) and
     `swr-meter\ron\build\HF_SWR_R4_2.ino.bin`
   - `C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1\LF_SWR_R4_1.ino`
     and `C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1\build\esp32.esp32.esp32\LF_SWR_R4_1.ino.bin`

## Steps

### 1. `.gitignore`: ignore `releases/_old/`

Add:

```
# Older kits parked on disk, not in git
releases/_old/
```

Leave the existing `releases/**/*.exe` / `*.deb` / `*.msi` / `*.bin` rules
and the `!releases/swr-meter-hf/**` and `!releases/swr-meter-lf/**`
exceptions as they are.

### 2. `releases/` layout

Create these folders (and a short `README.md` in each):

| Folder | What goes there | Current kit on disk (after this order) |
|---|---|---|
| `releases/windows-avalonia/` | Stew's Avalonia Windows installer | `mscc-avalonia-1.8.0-install.exe` (stays untracked) |
| `releases/windows-legacy-wpf/` | The last official WPF Windows installer, kept so an old machine can still be installed. This is not the kit Stew ships going forward. | Newest only: `mscc-net9-R11-19-2-install.exe` (untracked) |
| `releases/ubuntu-amd64/` | Current Ubuntu kit (servers `.deb` and Avalonia `.deb` together) | `mscc_1.0.102_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` (untracked) |
| `releases/pi-arm64/` | Raspberry Pi 64-bit kit, when you ship one | Docs only today (no `.deb` is in `releases/` yet) |
| `releases/utilities/` | Later offline / utilities kit | README only for now |
| `releases/swr-meter-hf/` | Current stable HF meter firmware | `HF_SWR_R4_2.ino.bin` (**tracked**) |
| `releases/swr-meter-lf/` | Current stable LF meter firmware | `LF_SWR_R4_1.ino.bin` (**tracked**) |

Each flavor README should say, in a few plain sentences: what belongs
here, that only the current kit stays in this folder, and the current
version if you know it from the file name (for example Avalonia 1.8.0,
WPF R11-19-2, Ubuntu `mscc` 1.0.102 and `mscc-avalonia` 1.7.08). Do not
invent versions you cannot see.

**Rewrite `releases/README.md`** so it explains the flow:

1. Build the kit.
2. Copy it into `testing/` (this folder syncs via OneDrive) and install
   it there, including offline if you have every file the machine needs
   in that testing folder.
3. When it is stable, put *that one current kit* in the matching
   `releases/` subfolder, and upload the same files to a GitHub Release.
4. MSCC `.exe` and `.deb` files are not committed. Meter `.bin` files
   in `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are committed.
5. Older kits are not deleted. Move them to `releases/_old/` (ignored,
   stays on disk).

**Move tracked docs** with `git mv` (paths today to new):

- `releases/linux/CHANGELOG.md`, `INSTALL.md`, `install-mscc.sh` to
  `releases/ubuntu-amd64/`
- `releases/rpi/INSTALL.md` to `releases/pi-arm64/`
- `releases/windows/CHANGELOG.md` and `INSTALL.md` are the WPF
  installer docs to `releases/windows-legacy-wpf/`
- Write a new short `releases/windows-avalonia/README.md` (and
  `INSTALL.md` only if you can fill it from facts already in the repo;
  otherwise the README is enough).

**Move on-disk kits** with `Move-Item` (they stay untracked):

- `releases/windows/mscc-avalonia-1.8.0-install.exe` to
  `releases/windows-avalonia/`
- `releases/windows/mscc-net9-R11-19-2-install.exe` to
  `releases/windows-legacy-wpf/`
- The older WPF kits
  `mscc-net9-R11-16-0-install.exe`, `R11-16-2`, and `R11-18-4`
  to `releases/_old/` (create that folder). Do not delete them.
- `releases/linux/mscc_1.0.102_amd64.deb` and
  `mscc-avalonia_1.7.08_amd64.deb` to `releases/ubuntu-amd64/`

Remove empty leftover `releases/linux`, `releases/windows`, and
`releases/rpi` folders after the moves.

`git add` the new READMEs and the moved tracked docs. Confirm with
`git status -- releases` that **no** `.exe` or `.deb` is staged, and
that `releases/_old/` is untracked or ignored.

### 3. `swr-meter/` project layout

Arduino requires the `.ino` filename to match its folder name. Use
these exact paths.

**HF (git mv, source only):**

```
git mv swr-meter/ron/HF_SWR_R4_2 swr-meter/HF/HF_SWR_R4_2
```

Create the parent `swr-meter/HF/` first if `git mv` needs it. Do not
move `swr-meter/ron/build/`. That folder stays on disk and stays
untracked.

**LF (copy from Arduino, source only, then git add):**

Copy only the sketch files (`.ino` and `.h`) from
`C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1\`
into `swr-meter/LF/LF_SWR_R4_1\`. Do not copy `build/` or any other
subfolder. Leave the Arduino folder untouched. Then `git add`
`swr-meter/LF/LF_SWR_R4_1`.

Expected files to copy: `LF_SWR_R4_1.ino`, `CrossNeedle.h`, `KS9A.h`,
`lv_conf.h`, `montserrat_64_swr.h`, `powerTables.h`, `User_Setup.h`.

**Desktop app and docs:**

```
git mv swr-meter/swr-meter-json.pyw swr-meter/desktop-app/swr-meter-json.pyw
git mv swr-meter/SWR-METER-MSCC-SUMMARY.txt swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt
```

**Archive the original HF R4.1 snapshot:**

```
git mv swr-meter/HF_SWR_R4_1 archive/swr-meter-HF_SWR_R4_1
```

Its old `build/` leftovers stay on disk and stay untracked (already
ignored by `swr-meter/**/build/` before the move; if a path warning
appears after the move, add `archive/swr-meter-HF_SWR_R4_1/build/` to
`.gitignore` and continue).

If `swr-meter/ron/` has no tracked files left, leave the leftover
`build/` on disk and do not add `ron/` to git.

**Write `swr-meter/README.md`.** It must say, in plain language:

- This is its own project. It talks to MSCC (ms-sdr) over the network.
- HF and LF are different meters with different code, not one program
  with a switch in this repo.
- HF current source is `HF/HF_SWR_R4_2/` (Ron's R4.2). Build it in
  the Arduino IDE by opening that folder. Stable image:
  `releases/swr-meter-hf/`.
- LF current source is `LF/LF_SWR_R4_1/` (Stew's R4.1, behind HF).
  Build it the same way. Stable image: `releases/swr-meter-lf/`.
- The desktop helper is `desktop-app/swr-meter-json.pyw`. More detail
  is in `docs/SWR-METER-MSCC-SUMMARY.txt`.

Short `HF/README.md` and `LF/README.md` pointers to the sketch folder
and the matching `releases/` folder are fine.

### 4. Copy stable meter bins into `releases/` (these are tracked)

```
New-Item -ItemType Directory -Force releases\swr-meter-hf, releases\swr-meter-lf
Copy-Item swr-meter\ron\build\HF_SWR_R4_2.ino.bin releases\swr-meter-hf\HF_SWR_R4_2.ino.bin
Copy-Item "C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1\build\esp32.esp32.esp32\LF_SWR_R4_1.ino.bin" releases\swr-meter-lf\LF_SWR_R4_1.ino.bin
```

**Verify they are not ignored**, then add them:

```
git check-ignore -v --no-index -- releases/swr-meter-hf/HF_SWR_R4_2.ino.bin releases/swr-meter-lf/LF_SWR_R4_1.ino.bin
```

The last matching rule must be a negation (`!releases/swr-meter-...`).
If either file is still ignored, **STOP** and report. If they are
trackable:

```
git add releases/swr-meter-hf/HF_SWR_R4_2.ino.bin releases/swr-meter-lf/LF_SWR_R4_1.ino.bin
git ls-files -- releases/swr-meter-hf releases/swr-meter-lf
```

Both `.bin` files must appear in `git ls-files`. Also add a short
README in each of those two folders (version and date from the file
names or timestamps you see).

### 5. Docs path updates (docs only)

Search:

```
git grep -n -I -e "swr-meter/" -e "HF_SWR_R4" -e "LF_SWR" -- ":!archive/**" ":!.mscc-coord/NOTE-FOR-*" ":!.mscc-coord/cmd-*" ":!.mscc-coord/PROPOSAL-*"
```

Update **living docs** so they point at the new paths: repo-root
`README.md` if it has a folder table, `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`
if it still says "this folder: swr-meter-json.pyw", `rpi/CLAUDE.md` if it
still says `swr-meter/ron/HF_SWR_R4_2/`, `INSTALL-UBUNTU.md` if it still
says `installers/`. You may also fix `releases/` docs you just moved if
they still say `installers/`.

**Do not edit** `.c`, `.h`, `.cs`, `.ino`, or build scripts. **Do not
rewrite** historical `.mscc-coord/NOTE-FOR-*` or old `cmd-*` briefs;
those are dated records. List leftover old-path mentions in the report.

### 6. Verify (before the first commit)

- [ ] `git ls-files -ci --exclude-standard` prints nothing
- [ ] Tracked: `swr-meter/HF/HF_SWR_R4_2/` sketch files,
      `swr-meter/LF/LF_SWR_R4_1/` sketch files,
      `swr-meter/desktop-app/swr-meter-json.pyw`,
      `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`,
      `swr-meter/README.md`
- [ ] Tracked: `releases/swr-meter-hf/HF_SWR_R4_2.ino.bin` and
      `releases/swr-meter-lf/LF_SWR_R4_1.ino.bin`
- [ ] Tracked under `releases/`: markdown and `install-mscc.sh` only,
      plus the two meter `.bin` files. No `.exe` or `.deb`.
- [ ] On disk: newest WPF kit in `releases/windows-legacy-wpf/`,
      Avalonia exe in `releases/windows-avalonia/`, both Ubuntu debs in
      `releases/ubuntu-amd64/`, older WPF exes in `releases/_old/`
- [ ] Arduino `LF_SWR_R4_1` folder is unchanged
- [ ] `archive/swr-meter-HF_SWR_R4_1/` exists (source)
- [ ] No tracked file is larger than 100 MiB
- [ ] Empty leftover `releases/linux`, `releases/windows`, and
      `releases/rpi` folders are gone

### 7. Commits (no push)

```
git commit -m "Reorg 02: releases layout and SWR meter project"
```

Include `.gitignore`, `releases/` docs and meter bins, `swr-meter/`
layout, `archive/swr-meter-HF_SWR_R4_1/`, the living-doc edits, this
brief, and the updated proposal. Do not push. Record the hash.

Then write `.mscc-coord/reorg-02-report.md` with: pre-check, what
moved (including where each on-disk kit went), confirmation the
Arduino folder was not written, `git ls-files` of the two meter bins,
any leftover old-path doc mentions, both commit hashes, and anything
skipped. Then:

```
git add .mscc-coord/reorg-02-report.md
git commit -m "Reorg 02: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-02-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not write into the Arduino `LF_SWR_R4_1` folder
- [ ] Did not run servers, installers, Arduino IDE, or Connect
- [ ] Did not edit program source
- [ ] Did not delete any `.exe`, `.deb`, or meter `.bin` from disk
- [ ] `releases/_old/` ignored; older WPF kits moved there, not deleted
- [ ] `releases/` flavor folders and READMEs created; docs git-moved
- [ ] Avalonia exe in `windows-avalonia/`; newest WPF kit in `windows-legacy-wpf/`; Ubuntu debs in `ubuntu-amd64/`
- [ ] No `.exe` or `.deb` staged or tracked under `releases/`
- [ ] HF source at `swr-meter/HF/HF_SWR_R4_2/`; LF source at `swr-meter/LF/LF_SWR_R4_1/`
- [ ] Desktop app and summary moved; original HF R4.1 archived
- [ ] Both stable meter `.bin` files tracked under `releases/swr-meter-hf/` and `releases/swr-meter-lf/`
- [ ] Living docs updated; no code comments edited
- [ ] `git ls-files -ci --exclude-standard` is empty
- [ ] No tracked file over 100 MiB
- [ ] Commit 1: `Reorg 02: releases layout and SWR meter project`
- [ ] Commit 2: `Reorg 02: report`
- [ ] Chat reply is only the report hash and `.mscc-coord/reorg-02-report.md`