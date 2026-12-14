# reorg-03: Avalonia to source/client and build scripts

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order moves the Avalonia client into one obvious folder and makes the
Windows (and Linux) build scripts match that folder.

- All Avalonia source stays **one tree** at `source/client/`. There is no
  separate amd64 or arm64 source tree. Per-flavor scripts under
  `source/client/build/` publish win-x64, linux-x64, and linux-arm64.
  Scratch publish output stays git-ignored. A finished *test* kit is copied
  into `testing/windows`, `testing/amd64`, or `testing/arm64` (OneDrive
  sync). Official kits still go to `releases/` only when a build is stable
  (you do that later; this order does not promote a kit).
- The Windows deploy script always copies `factory/` and the current PSoC
  and keyer firmware into the working folder, so a kit is complete. The
  app version stays **1.8.0**. Each kit also has its own number, starting
  at **R12-02-0**, recorded in `source/client/kit-versions.md`. Deploy
  writes a `README.md` in the kit with a version table and install steps.
  The same table is what you paste into a GitHub Release later.
- `Avalonia.aip` moves with the client. Paths that still point at Ron's
  `mscc-station` folder are fixed to paths in *this* repo. The live
  working folder stays `C:\mscc-avalonia` (this order does not write into
  it). A firmware-only utilities kit is a later job, not this one.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, or anything under `%LocalAppData%`.
- **Do not write into `C:\mscc-avalonia`.** Do not run Actual Installer
  (`actinst.exe`). Do not create or update a Desktop shortcut (always pass
  `-NoShortcut` if you run deploy). Do not run `Initialize.bat`.
- **Do not** run servers, `MSCC.Avalonia.exe`, any other `.exe` in a kit,
  or Connect.
- **Do not push. Do not pull, merge, or rebase.**
- **Avalonia app version stays 1.8.0.** Do not change
  `<Version>` in the `.csproj`, and do not add or change protocol commands.
- **Never commit** `bin/`, `obj/`, `publish/`, `installer-stage/`, kit
  `.exe` / `.deb` files, or anything under `testing/` except
  `testing/README.md`.
- If a log or doc you edit contains a radio IP, mask it (LF ends in .96,
  HF ends in .99).
- Use PowerShell. Do not use `&&` between commands; use `;`.
- If a STOP below is hit, stop, write what you found, and do not commit
  a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `a79456b`
   (`Reorg 02: report`), plus this brief and the updated proposal if they
   are still untracked or modified. Record `git log -3 --oneline` and
   `git branch -vv` in the report. **STOP** if HEAD is not `a79456b` (or
   a later commit Stew has already accepted), or if the tree has unexpected
   dirty files. Untracked
   `.mscc-coord/reorg-03-avalonia-client.md` and a modified proposal are
   expected; add them in the first commit of this order.
4. Confirm these exist (read only). **STOP** if any is missing:
   - `Avalonia\` (the client tree) and repo-root `Avalonia.aip`
   - `Avalonia\src\MSCC.Avalonia\MSCC.Avalonia.csproj` with `<Version>1.8.0</Version>`
   - `Avalonia\src\MSCC.Avalonia\Assets\mscc-avalonia.ico`
   - `Avalonia\installer\settings-note.rtf`
   - `factory\`, `radio-psoc-firmware\`, `keyer-buffer\Release\`
   - `mscc-ui\Release\windows-avalonia\` with `ms-sdr-MKII.exe`,
     `mscc-recv.exe`, and `Mscc-trans.exe`

## Decisions already made (do not reopen)

1. Deploy **always** copies `factory/` and PSoC / keyer firmware into the
   target folder so the kit is complete.
2. App version stays 1.8.0. The *kit* has its own number, style `R12-02-0`.
   The first value in the versions file is **R12-02-0**.
3. Each kit includes a `README.md` with a version table (GUI, Windows
   servers, Pi servers, Ubuntu servers, PSoC firmware, keyer firmware)
   plus install steps. The same table is the GitHub Release notes text.
4. A firmware-only kit under `releases/utilities/` is **later**. Note it
   in `source/client/README.md` and `releases/utilities/README.md` in one
   short sentence. Do not build that kit.

## Steps

### 1. Move the client (`git mv`)

Create `source/` if needed, then:

```
git mv Avalonia source/client
git mv Avalonia.aip source/client/Avalonia.aip
```

One source tree only. Do not split amd64/arm64 source. Leave
`MSCC.Avalonia.sln` and `src/MSCC.Avalonia` + `src/MSCC.Core` as they
are relative to each other (project references stay valid).

`.gitignore`: replace the old `Avalonia/publish/`,
`Avalonia/installer-stage/`, and `Avalonia/**/*.deb` rules with:

```
source/client/publish/
source/client/installer-stage/
source/client/_build/
source/client/**/*.deb
```

`testing/**` (with `!testing/README.md`) stays as it is.

### 2. `source/client/kit-versions.md` (source of truth)

Create this tracked file. Deploy and the kit `README.md` read **only**
this file for the version table. Do not scrape `.csproj` or `.exe`
resources to fill the table (that is easier to get wrong). When a
component changes later, a person edits this file first.

Use a simple `key=value` list that PowerShell can parse, plus a short
comment at the top:

```
# Edit this file when a component in the kit changes.
# GUI must stay in sync with <Version> in src/MSCC.Avalonia/MSCC.Avalonia.csproj
# (1.8.0 in this order). Deploy reads these values; it does not invent them.
kit=R12-02-0
gui=1.8.0
windows-servers=
ubuntu-servers=
pi-servers=
psoc-firmware=
keyer-firmware=
```

Fill the empty values from what is on disk *today*. Do not invent a
newer number:

- `windows-servers`: the FileVersion of the three server exes in
  `mscc-ui\Release\windows-avalonia\`, or a short label if they have
  no VERSIONINFO, plus the file dates you see.
- `ubuntu-servers`: the current kit in `releases/ubuntu-amd64/`
  (`mscc` 1.0.102 and `mscc-avalonia` 1.7.08).
- `pi-servers`: `none shipped yet` (no `.deb` in `releases/pi-arm64/`).
- `psoc-firmware`: the shipping image names
  (Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237,
  Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237,
  Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246).
- `keyer-firmware`: `Keyer-MCU-app-20261126` / `Keyer-MCU-full-20261126`.

### 3. Per-flavor build scripts

Put the scripts in `source/client/build/`. `git mv` the existing
ones in and rename them to these names (update any in-repo references).
Do not leave a second copy at `source/client/`.

| Script | Role | Scratch output (gitignored) | Finished test kit |
|---|---|---|---|
| `build/publish-win-x64.ps1` | from `publish-for-windows.ps1` | `source/client/publish/win-x64` and `publish/win-x64-sc` | not a kit by itself |
| `build/publish-linux-x64.ps1` | new, same idea as the Pi script, RID `linux-x64` | `source/client/publish/linux-x64` and `publish/linux-x64-sc` | not a kit by itself |
| `build/publish-linux-arm64.ps1` | from `publish-for-pi.ps1` | `source/client/publish/linux-arm64` and `publish/linux-arm64-sc` | not a kit by itself |
| `build/deploy-to-working-folder.ps1` | from the current deploy script | — | default live target stays `C:\mscc-avalonia` (do not use it in this order). A test kit target may be `testing/windows` |
| `build/stage-avalonia-installer.ps1` | from the current stage script | `source/client/installer-stage` only | not `C:\mscc-avalonia` |
| `build/build-mscc-avalonia-deb.ps1` | from the current deb packager | publish under `source/client/publish/` | copy the `.deb` to `testing/amd64` or `testing/arm64`, not next to the source and not into `releases/` |

Every script must compute `$Repo` as the **repo root** (the folder that
contains `.git` and `factory/`). After this move, the parent of
`source/client` is not the repo root if the script later lives in
`build/`. Do not assume "one level up."

Default Windows **ServerSource** stays
`<repo>\mscc-ui\Release\windows-avalonia` until a later order moves
Windows servers. That folder is the current Avalonia-built server drop
(it is not empty). Do not point it at `mscc-ui\Release\windows-wpf`.

`publish-*.ps1` scripts only need `$Client` (the `source/client` folder)
and may keep writing under `source/client/publish\`.

Add `source/client/build/README.md`: which script to run for each flavor,
where scratch output goes, where a test kit goes, that official kits
are copied to `releases/` only when stable, and that this order does
not write into `C:\mscc-avalonia`.

### 4. Deploy always includes factory, firmware, and the kit README

Update `build/deploy-to-working-folder.ps1`:

- Default `$Target` stays `C:\mscc-avalonia`. Still refuse `C:\mscc-net9`.
- Always copy, into the target, in addition to the published GUI, the
  Windows servers, and the `windows-host` scripts:
  - `factory\` from `<repo>\factory\`, **except** `factory\README.md`
  - `PSoC Firmware\<product>\` shipping `.hex` and `.cyacd` from the
    `release` or `Release` folders under `<repo>\radio-psoc-firmware\`
    (same product names and file names already used in the WPF payload:
    Geminus-legacy, Geminus-MKII, Proficio-legacy, Proficio-MKII-ATU,
    Proficio-MKII-PTT, Ultimus-Legacy, Ultimus-MKII-ATU, Ultimus-MKII-PTT)
  - `Keyer Firmware\` from `<repo>\keyer-buffer\Release\Keyer-MCU-app-20261126.hex`
    and `Keyer-MCU-full-20261126.hex`, plus
    `<repo>\firmware-programmers\windows\keyer-flash\keyer-flash.exe` and
    `keyer-flash-gui.exe`
- **This order only**, still copy `Black Pill Firmware`, `utilities`, and
  `init-files` from `<repo>\mscc-ui\installer\windows\payload\` (those
  trees have not been moved yet). Do not invent a new layout for them.
- Write `README.md` in the target from `kit-versions.md`: kit number at
  the top, the version table (GUI, Windows servers, Pi servers, Ubuntu
  servers, PSoC firmware, keyer firmware), and short Windows install
  steps taken from the existing Avalonia installer notes (install to
  `C:\mscc-avalonia`; do not touch `%LocalAppData%`). Also write
  `RELEASE-NOTES.md` in the target with the **same table only**, for
  pasting into a GitHub Release.
- Keep refusing a publish tree that itself contains `factory` or
  firmware folder names, so a publish cannot overwrite those copies.
- You may let deploy *create* the target folder when it will also copy
  the servers, factory, and firmware (never a GUI-only folder). Still
  refuse `C:\mscc-net9`.
- Desktop shortcut: only when the target is the real `C:\mscc-avalonia`
  and `-NoShortcut` was not passed. Default in docs and in every test
  you run this order: `-NoShortcut`.

Update `build/stage-avalonia-installer.ps1` the same way for factory
and PSoC / keyer sources (canonical trees, not only the WPF payload).
It may still take Black Pill, utilities, and init-files from the
payload. Stage output stays `source/client/installer-stage`. It must
still refuse `C:\mscc-avalonia` and `C:\mscc-net9` as `OutDir`. Point
it at `source/client/Avalonia.aip`. If `-SyncAip` is used: **do not**
change app version (stays 1.8.0); `SetupFileName` must use the kit
number from `kit-versions.md`.

**Installer file name:** `mscc-avalonia-R12-02-0-install.exe` (kit
number). The app version inside the kit remains 1.8.0. Linux `.deb`
package version stays 1.8.0; the kit README still shows kit R12-02-0.
Do not write a `.deb` next to the source; copy a test package into
`testing/amd64` or `testing/arm64` only.

### 5. Fix `Avalonia.aip` paths

Edit only the path fields below (and `SetupFileName` if it is still
`mscc-avalonia-1.8.0-install`). Keep `SourceDir=C:\mscc-avalonia`.
Do not retarget the installer at any other live folder. Paths are
relative to `source/client/Avalonia.aip`.

| Field | New value |
|---|---|
| `SetupFolder` | `..\..\testing\windows` |
| `IconFile` | `src\MSCC.Avalonia\Assets\mscc-avalonia.ico` |
| `Readme` | `installer\settings-note.rtf` |
| `SourceDir` | `C:\mscc-avalonia` (unchanged) |
| `SetupFileName` | `mscc-avalonia-R12-02-0-install` |

There must be **no** `mscc-station` path left in `Avalonia.aip`.
`SourceDirFiles` / `SourceDirSize` may stay as they are (do not run
Actual Installer to refresh them).

### 6. Docs path updates (docs only)

Search:

```
git grep -n -I -e "Avalonia/" -e "Avalonia.aip" -e "publish-for-windows" -e "publish-for-pi" -e "deploy-to-working-folder" -e "build-mscc-avalonia-deb" -e "stage-avalonia-installer" -- ":!archive/**" ":!.mscc-coord/NOTE-FOR-*" ":!.mscc-coord/cmd-*" ":!.mscc-coord/briefs/**" ":!.mscc-coord/COMMANDS.yaml" ":!.mscc-coord/COMMANDS.yaml.bak*" ":!.mscc-coord/reorg-01*" ":!.mscc-coord/reorg-02*" ":!.mscc-coord/PROPOSAL-*"
```

Update **living docs** to the new paths: `source/client/README.md`,
`source/client/installer/README.md`, `source/client/INSTALL-MSCC-UI.md`,
`source/client/TESTING.md`, `source/client/TEST-ON-PI.md`,
`source/client/build/README.md`, repo-root `README.md`,
`INSTALL-UBUNTU.md` if it still says `Avalonia/`,
`testing/README.md` if it should point at the new scripts,
`.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` (it is a current map).

**Do not edit** `.cs` / `.axaml` / protocol files except as needed for
a broken path in a comment inside a *script* you already have to
change. **Do not rewrite** historical `.mscc-coord` briefs, `cmd-*`,
or `COMMANDS.yaml`. List leftover old-path mentions in the report.

Note in `source/client/README.md` and `releases/utilities/README.md`
that a firmware-only utilities kit is planned later, and is not built
in this order.

### 7. Verify (do not write `C:\mscc-avalonia`)

Add a `-PathCheck` switch (or equivalent) on deploy and stage that
prints every resolved path (repo root, publish source, ServerSource,
factory, each firmware source, `kit-versions.md`, `Avalonia.aip`
fields) and exits 0 if all exist, non-zero if any is missing. It must
not create a shortcut, must not write into `C:\mscc-avalonia`, and
must not run any `.exe`.

Run that path check. You may also run
`deploy-to-working-folder.ps1 -DryRun -NoShortcut -Target` at a
git-ignored scratch folder under `source/client/_build\` or at
`testing/windows`. **Never** use `-Target C:\mscc-avalonia` in this
order.

`dotnet publish` is optional. If you run it, output must stay under
`source/client/publish/` (ignored). Do not run the published
`MSCC.Avalonia.exe` or any server. You do not have to produce a
Linux `.deb` on Shack; the linux scripts and their output paths must
still be correct.

Also verify:

- [ ] `git ls-files -ci --exclude-standard` prints nothing
- [ ] Tracked client is `source/client/` (plus `source/client/Avalonia.aip`). No leftover tracked `Avalonia/` tree
- [ ] `<Version>1.8.0</Version>` unchanged
- [ ] `Avalonia.aip` has no `mscc-station` path; `SourceDir` is still `C:\mscc-avalonia`
- [ ] No `bin/`, `obj/`, `publish/`, `installer-stage/`, `.exe` kit, or `.deb` is staged
- [ ] `testing/` has no new tracked files other than `testing/README.md`
- [ ] No tracked file is larger than 100 MiB
- [ ] Desktop shortcut was not created or changed

### 8. Commits (no push)

```
git commit -m "Reorg 03: Avalonia to source/client and build scripts"
```

Include the client move, `.gitignore`, scripts, `kit-versions.md`,
`Avalonia.aip` path fixes, living docs, this brief, and the updated
proposal. Do not push. Record the hash.

Then write `.mscc-coord/reorg-03-report.md` with: pre-check, what
moved, the filled `kit-versions.md` values, path-check output
(summary), confirmation you did not write `C:\mscc-avalonia` or a
Desktop shortcut and did not touch `mscc-station` / `C:\mscc-net9` /
`%LocalAppData%`, leftover old-path mentions, both commit hashes,
and anything skipped. Then:

```
git add .mscc-coord/reorg-03-report.md
git commit -m "Reorg 03: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-03-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, or `%LocalAppData%`
- [ ] Did not write into `C:\mscc-avalonia`
- [ ] Did not run servers, `MSCC.Avalonia.exe`, Actual Installer, Connect, or `Initialize.bat`
- [ ] Did not create or update a Desktop shortcut
- [ ] App version is still 1.8.0; no protocol changes
- [ ] `git mv` of `Avalonia/` and `Avalonia.aip` into `source/client/`
- [ ] `source/client/build/` scripts for win-x64, linux-x64, linux-arm64; `$Repo` is the repo root
- [ ] ServerSource default is `<repo>\mscc-ui\Release\windows-avalonia`
- [ ] `kit-versions.md` exists and is the source of the version table; kit `R12-02-0`
- [ ] Deploy (and stage) always copy factory, PSoC firmware, and keyer firmware from the canonical trees
- [ ] Kit `README.md` + `RELEASE-NOTES.md` planned/generated from that file
- [ ] `Avalonia.aip` paths are in this repo; `SourceDir` is still `C:\mscc-avalonia`
- [ ] Living docs updated; historical notes left alone
- [ ] Firmware-only utilities kit noted, not built
- [ ] Path-check ran; no kit binaries committed
- [ ] `git ls-files -ci --exclude-standard` is empty
- [ ] No tracked file over 100 MiB
- [ ] Commit 1: `Reorg 03: Avalonia to source/client and build scripts`
- [ ] Commit 2: `Reorg 03: report`
- [ ] Chat reply is only the report hash and `.mscc-coord/reorg-03-report.md`