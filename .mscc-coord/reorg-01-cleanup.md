# reorg-01: cleanup (gitignore, untrack junk, archive unused folders)

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
This is Stew's new repo (`N8VET/multus-mscc`), not Ron's `mscc-station`.

## What this does for you

This first order does not move your working code (Avalonia, Windows/Ubuntu
servers, PSoC, keyer, factory). It only tidies the repo so git stops tracking
build junk and leftover installer files, puts a few unused folders into
`archive/`, and records a `.gitignore` that keeps kit binaries out of git
(those go on GitHub Releases). Docs and install helper scripts under
`releases/` stay in git. After this, the repo is smaller and safer to commit.
Later orders will rearrange the live source folders.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not** run servers, `.exe` programs, or Connect.
- **Do not push.**
- **Do not pull, merge, or rebase.** This is a new repo with its own history.
  Do not follow the "pull first" / "cut release" rules in the old `CLAUDE.md`
  (those still describe Ron's repo).
- **No code edits** (no `.c`, `.cs`, `.ps1`, `.sh`, `.vcxproj`, `.aip` changes).
  The only file you edit is `.gitignore`. You may create `archive/README.md`,
  `testing/README.md` if it is missing, the report file, and this brief is
  already on disk.
- **No installer or release build.** Do not run Actual Installer, `stage.ps1`,
  or any `linux-build` / Avalonia publish script.
- Use PowerShell. Do not use `&&` between commands; use `;`.
- If a STOP condition below is hit, stop, write what you found in the report
  (or in chat if you cannot finish the report), and do not commit a half-done
  cleanup.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. Run `git remote -v`. **STOP** unless both fetch and push are
   `https://github.com/N8VET/multus-mscc.git`.
3. Record `git status --short`, `git branch -vv`, and `git log -1 --oneline`
   (you will put these in the report). The working tree is expected to show:
   - deleted `installers/` (folder already renamed on disk to `releases/`)
   - untracked `.gitignore`, `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`,
     `.mscc-coord/reorg-01-cleanup.md`, and `releases/`
4. Record the **before** tracked size (do this before any `git rm --cached`):
   - `git count-objects -vH`
   - Sum of sizes of every path from `git ls-files` that still exists on disk
     (a short Python or PowerShell loop is fine). Write the number in bytes
     and in MiB.

## Steps

### 1. Update `.gitignore` (keep the file that is already in the repo root)

The file is already written and untracked. Edit it in place. Do not start over
from Ron's old file.

**Remove** every rule and comment that re-includes or talks about tracking
all of `installers/`, including:

- `!installers/`
- `!installers/**`
- `!installers/**/*.pdb`
- `!installers/**/*.log`

**Add** (plain comments, grouped) these rules. Place the `releases/` binary
ignores *before* the meter-folder exceptions so the exceptions win:

```
# Kit binaries under releases/ go to GitHub Releases, not git (Stew, 2026-12-02).
# Docs, changelogs, and install helper scripts in releases/ stay tracked.
releases/**/*.exe
releases/**/*.deb
releases/**/*.msi
releases/**/*.bin

# Stable SWR meter images will be added in reorg 02 and must stay trackable:
!releases/swr-meter-hf/
!releases/swr-meter-hf/**
!releases/swr-meter-lf/
!releases/swr-meter-lf/**

# testing/ is a local OneDrive scratch area for install tests. Track only README.
testing/**
!testing/
!testing/README.md

# SWR meter Arduino/esp32 work output (stable .bin lives in releases/ later)
swr-meter/**/build/
swr-meter/**/*.elf
swr-meter/**/*.map

# Old leftover Windows installer copies next to the server programs (keep on disk)
mscc-ui/Release/windows-wpf/*-install.exe
```

Do **not** add a global `*.exe` or `*.deb` rule. That would hide
`firmware-programmers` tools and the Windows server programs in
`mscc-ui/Release/windows-wpf/`.

After `Avalonia-Migration` is moved to `archive/` (step 5), also add:

```
archive/Avalonia-Migration/**/*.deb
```

(Keep the existing `mscc-ui/Avalonia-Migration/**/*.deb` line as well, or
replace it with the archive path after the move.)

If `testing/README.md` does not exist, create a short one: this folder is for
temporary install-test copies, it syncs with OneDrive, clear it after a test,
and do not commit kits here.

### 2. Untrack files the new rules ignore (files stay on disk)

```
git ls-files -ci --exclude-standard
```

Then, if that list is not empty:

```
git ls-files -ci --exclude-standard -z | git rm -r --cached -f -z --stdin
```

This must include (among other junk already matched by the existing rules):
`.pdb` files, .NET `bin/`/`obj/`, PSoC `DP8051/` and `codegentemp/`, old
in-tree `.deb` files, `linux-logs/` if it is already ignored, and the
`mscc-ui/Release/windows-wpf/*-install.exe` leftovers (the R9 installers).

**Also untrack the old `installers/` index entries** (the folder is already
gone from disk; git still has those paths as deleted in the work tree):

```
git rm -r --cached --ignore-unmatch installers
```

If `git rm` complains because some paths were already removed from the index,
that is fine. The goal is: no `installers/` path remains in `git ls-files`.

**Add `releases/` non-binary files** (README, INSTALL, CHANGELOG, `install-mscc.sh`,
and any other `.md` / `.txt` / `.sh`). The ignore rules will skip `.exe`,
`.deb`, `.msi`, and `.bin` under `releases/` except the meter folders (those
folders may not exist yet; that is fine).

```
git add releases
git status -- releases
```

Confirm no `.exe` or `.deb` is staged under `releases/`.

### 3. Delete `linux-logs/` from git and from disk

```
git rm -r --ignore-unmatch linux-logs
```

If git no longer tracks it (already untracked in step 2) but the folder is
still on disk, remove the folder from disk only (`Remove-Item -Recurse -Force linux-logs`).
Do not leave an empty `linux-logs/` behind.

### 4. Create `archive/` and move unused folders

Create `archive/README.md` (tracked). Plain wording: these items are parked,
not part of a current build; `keyer-standalone` is a draft battery-keyer
schematic; `oboe-main` is an unused Android audio library; `Avalonia-Migration`
is the old Avalonia tree; the Ron `.odt` is an old note.

**Before any `git mv`, search for references:**

```
git grep -n -I -e "keyer-standalone" -e "oboe-main" -e "Avalonia-Migration" -- ":!archive/**"
```

Also search for the Ron document name `remote audio thoughts`.

**Known stale references — do not STOP for these:**
`linux-build/mscc-ui-x64.sh`, `linux-build/mscc-ui-arm64.sh`,
`linux-build/build-mscc-ui-deb-amd64.sh`, `linux-build/build-mscc-ui-deb-arm64.sh`,
`linux-build/run-avalonia.sh`, and the fallback lines in
`linux-build/drop-installers.sh` still point at `mscc-ui/Avalonia-Migration`.
Those scripts are retired in a later order. List them in the report and
continue the move.

**STOP** only if some *other* build or packaging script references one of
these folders (for example `stage.ps1`, `Avalonia/build-mscc-avalonia-deb.ps1`,
`Avalonia/publish-for-windows.ps1`, `linux-build/build-mscc-deb-amd64.sh`,
`linux-build/build-mscc-firmware-deb.sh`, a `.csproj`, a `.vcxproj`, or
`Avalonia.aip`). Mentions in notes, README, or `CLAUDE.md` are not a STOP;
list those in the report.

If the grep is clean (or only the known stale list / notes), then:

```
git mv keyer-standalone archive/keyer-standalone
git mv oboe-main archive/oboe-main
git mv mscc-ui/Avalonia-Migration archive/Avalonia-Migration
git mv "remote audio thoughts ron.odt" "archive/remote-audio-thoughts-ron.odt"
git add archive/README.md
```

Move the whole `Avalonia-Migration` folder on disk, including old `.deb`
files. Those debs stay on disk and must stay untracked (ignore rule above).

### 5. Verify (do this before the first commit)

- [ ] `git ls-files -ci --exclude-standard` prints nothing.
- [ ] `git ls-files` has no path starting with `installers/`.
- [ ] `git ls-files` has no `linux-logs/` path.
- [ ] No staged or tracked `.exe` / `.deb` under `releases/`.
- [ ] These are still tracked (do not untrack them):
  - `factory/` (the master cal trees)
  - `keyer-buffer/Release/Keyer-MCU-*.hex`
  - `radio-psoc-firmware/<tree>/Release/` or `release/` versioned `.hex` and `.cyacd`
  - `firmware-programmers` Windows tools (`keyer-flash.exe`, `keyer-flash-gui.exe`,
    `stm32-app-flash.exe`)
  - `mscc-ui/Release/windows-wpf/` server programs:
    `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `MsccRemotePhones.exe`
    (and their needed DLLs). Not the `*-install.exe` leftovers.
- [ ] No tracked file is larger than 100 MiB (104,857,600 bytes). List the
      ten largest tracked files in the report.
- [ ] Record the **after** tracked size the same way as the pre-check
      (`git count-objects -vH` will not shrink until later; the number that
      matters is the sum of `git ls-files` sizes).

### 6. First commit (no push)

Stage only what this order changed, including:

- `.gitignore`
- this brief: `.mscc-coord/reorg-01-cleanup.md`
- the layout proposal: `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`
- `testing/README.md` if you created or it already exists
- `archive/` (README + the moved folders, without ignored debs)
- the index updates from `git rm --cached` and the `installers/` removal
- `releases/` docs and scripts only

```
git commit -m "Reorg 01: gitignore, untrack build junk, archive unused folders"
```

Do not push. Record this commit hash.

### 7. Report, second commit (no push)

Write `.mscc-coord/reorg-01-report.md` with:

- Pre-check: remote, branch, status summary, `git log -1` before the work
- What changed, in plain language
- The grep result for the archive moves (including the known stale
  `linux-build` scripts)
- Tracked-size before and after (bytes and MiB), and the ten largest
  remaining tracked files
- Confirmation of the "still tracked" list in step 5
- Both commit hashes
- Anything you skipped or any STOP you hit

Then:

```
git add .mscc-coord/reorg-01-report.md
git commit -m "Reorg 01: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the report
commit hash and the path `.mscc-coord/reorg-01-report.md`. Put the cleanup
commit hash inside the report.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git` (fetch and push)
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, installers, or Connect
- [ ] Did not edit program source
- [ ] `.gitignore` no longer re-includes all of `installers/`
- [ ] `releases/` `.exe` / `.deb` / `.msi` / `.bin` ignored, with meter-folder exceptions in place
- [ ] `testing/` contents ignored; `testing/README.md` tracked
- [ ] `swr-meter/**/build/` ignored
- [ ] `windows-wpf/*-install.exe` ignored and untracked (files still on disk)
- [ ] `git rm --cached` applied for every previously tracked ignored file
- [ ] `installers/` gone from the index; `releases/` docs/scripts added, no kits staged
- [ ] `linux-logs/` gone from git and from disk
- [ ] `archive/` created; `keyer-standalone`, `oboe-main`, `Avalonia-Migration`, and the Ron `.odt` moved
- [ ] Grep done; stopped only if a current build script referenced a moved folder
- [ ] `git ls-files -ci --exclude-standard` is empty
- [ ] factory, keyer hex, PSoC hex/cyacd, flash-tool exes, and windows-wpf server exes still tracked
- [ ] No tracked file over 100 MiB
- [ ] Before/after tracked sizes recorded
- [ ] Commit 1: `Reorg 01: gitignore, untrack build junk, archive unused folders`
- [ ] Commit 2: `Reorg 01: report` (`.mscc-coord/reorg-01-report.md`)
- [ ] Chat reply is only the report hash and `.mscc-coord/reorg-01-report.md`
