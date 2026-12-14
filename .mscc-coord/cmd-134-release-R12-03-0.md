# cmd-134 -- Bump kit to R12-03-0, update release-flow docs, republish Windows Avalonia (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes.
> - **Do not create a GitHub release.** Do not upload assets to GitHub. Do not run Actual Installer. Stew compiles `Avalonia.aip` himself and creates the GitHub release by hand. He uploads the Windows installer and the meter images from Shack, then the Ubuntu packages from stew-HP and the Pi packages from the Pi.
> - **The Windows installer is never put in `testing/` for git and is never committed.** It may land in `testing/windows/` on Shack as Actual Installer output (that folder stays ignored). Stew then moves it to `releases/windows-avalonia/` on Shack and deletes it from `testing/windows/`. Do not `git add` anything under `testing/windows/`.
> - **Do not change `.gitignore`.** `testing/` stays ignored except `testing/README.md`. No `.exe` or `.deb` ever enters git (`releases/**/*.exe` and `releases/**/*.deb` stay ignored too).
> - **Do not start or run** `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, Avalonia, WPF, or Connect. Shack is the radio PC. Publishing and deploying are allowed. Running is not.
> - **Stew closes MSCC and all three servers before this order starts.** The deploy script refuses to run while any program is running from `C:\mscc-avalonia`. If it refuses, stop and say so. Do not kill any process.
> - **One exception to the "never touch `C:\mscc-avalonia`" rule:** the deploy step writes to `C:\mscc-avalonia` with `deploy-to-working-folder.ps1 -NoShortcut`, and nothing else writes there. This order is the later order that `MSCC-WHERE-THINGS-LIVE.md` asks for.
> - Never run `Initialize.bat`. Never touch `C:\mscc-net9` or any real `%LocalAppData%` folder (including `%LocalAppData%\MSCC-Avalonia`).
> - Do not edit the WPF client (`archive/wpf/`), the Pi server tree, the Ubuntu server tree, protocol headers, or Ron's repo `w4mmp-ron/mscc-station`.
> - **No new protocol commands.** Do not change any server or client behavior. This order is a kit-number bump, a docs update for how kits reach the GitHub Release, and a Windows republish so the installer filename shows R12-03-0.
> - **The Avalonia app version stays 1.8.0.** Do not edit the `.csproj` `<Version>`. Do not set `Avalonia.aip` `AppVersion` to R12-03-0. The title bar shows `MSCC: 1.8.0` (app version), not the kit number; leave it alone.
> - **Do not write or edit `releases/R12-03-0-NOTES.md`.** That file is already in the tree. Stew pastes it into the GitHub release.
> - Never commit `bin/`, `obj/`, `publish/`, `source/servers-windows/output/`, `installer-stage/`, exes, kits, or `.deb` files.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 may stay. Version numbers that look like IPs are not IPs; leave them.
> - Do not rebuild ms-sdr, recv, or trans. Do not bump any server or package version. Do not edit leftovers listed in `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md` except the kit-number and versions-line edits named below.
> - Stop after the report step. Write the report, commit, and reply with only the commit hash and report path.

## What this is

Today's meter and client work (cmd-130 through cmd-133) is in the tree, but the kit number is still **R12-02-0**. Stew already built a Windows installer under that name and wants a new kit **R12-03-0** so the installer filename shows the new number. The app stays 1.8.0. The servers and Linux packages already have today's versions; this order does not rebuild them.

The paste-ready GitHub release notes are already in `releases/R12-03-0-NOTES.md`. Do not edit them.

`releases/` on Shack is the local master copy of the Windows kit and the meter images. Linux and Pi `.deb` files stay on stew-HP and the Pi and go onto the GitHub Release by direct upload from those computers. Nothing in `testing/` is committed.

This order does four things on Shack:
1. Bump the kit number R12-02-0 to R12-03-0 in every current kit-number location (including the hardcoded checks in the publish/deploy scripts, or those scripts will refuse).
2. Update `testing/README.md` and `releases/README.md` so they match the flow above (drop the OneDrive wording). Leave `.gitignore` alone.
3. Publish the Windows Avalonia client and deploy it to `C:\mscc-avalonia` so it matches.
4. Write the report, commit, and stop.

Stew then pushes, compiles `Avalonia.aip`, creates GitHub release R12-03-0 from Shack (Windows installer and both meter images), and uploads the Ubuntu and Pi packages from those computers. Those steps are in the checklist at the end. They are not yours.

## Decisions already made (do not change)

- Kit number and app version are separate. Kit becomes **R12-03-0**. App stays **1.8.0**. The window title (`MainViewModel.WindowTitle`) is `MSCC Avalonia   ·   MSCC: {ClientVersionText} ...` and `ClientVersionText` comes from the assembly informational version, which is 1.8.0. There is no title-bar kit string to bump.
- `Avalonia.aip` `AppVersion` stays a 1.8.0 value (it may already be `1.8.0+<git hash>`). Change only `SetupFileName` to `mscc-avalonia-R12-03-0-install`.
- `source/client/kit-versions.md` is the source of the kit README version table and of the GitHub Release notes table. Bump `kit=` and add meter lines. Leave the already-correct server and firmware lines as they are, including the Windows exe timestamps.
- Historical mentions of R12-02-0 stay. Do not rewrite `.mscc-coord/cmd-13*.md` reports, the R12-02-0 sections of `releases/ubuntu-amd64/CHANGELOG.md`, or the STALE line in `releases/ubuntu-amd64/install-mscc.sh` (that script is a leftovers item).
- No `.exe` or `.deb` ever enters git. `testing/` stays ignored except its README.

## Versions to record (already in the tree; do not bump the programs)

| Component | Version |
|---|---|
| Kit | R12-03-0 (this order) |
| Avalonia app | 1.8.0 |
| Windows servers | ms-sdr 3.220 (exe 2026-12-03 14:16:25), recv 3.158 (`source/servers-windows/SDRcore-recv/sources/extern.h`), trans 3.162 (`source/servers-windows/SDRcore-trans/sources/extern.h`). Exes in `source/servers-windows/output/`: `mscc-recv.exe` 2026-12-02 14:59:16, `Mscc-trans.exe` 2026-12-02 14:59:25. Confirmed `MSCC-VERSION` tags: `ms-sdr 3.220`, `sdrcore-recv 3.158`, `sdrcore-trans 3.162`. |
| Ubuntu | `mscc` 1.0.117 (`mscc_1.0.117_amd64.deb`, 1,270,642 bytes) — ms-sdr 3.217, recv 3.158, trans 3.164; `mscc-avalonia` 1.8.0-3 (`mscc-avalonia_1.8.0-3_amd64.deb`, 45,055,634 bytes). From `.mscc-coord/cmd-132-report.md`. |
| Pi | `mscc` 1.0.116 (`mscc_1.0.116_arm64.deb`, 998,996 bytes, from `.mscc-coord/pi-r12-02-0-debs-report.md`; not rebuilt in cmd-133) — ms-sdr 3.227, recv 3.160, trans 3.167; `mscc-avalonia` 1.8.0-3 (`mscc-avalonia_1.8.0-3_arm64.deb`, 43,064,830 bytes, from `.mscc-coord/cmd-133-report.md`). |
| PSoC / keyer | Unchanged from `kit-versions.md`. |
| SWR meter HF | R4.3 — `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin` |
| SWR meter LF | R4.3 — `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin` |

## Pre-check

1. `git status` must be clean. `git log -1 --oneline` must show a commit Stew accepted on this brief line (`cmd-134: upload Linux and Pi debs straight to the GitHub release` or later). Record both. **STOP** if the tree has any other change.
2. `releases/R12-03-0-NOTES.md` must already exist. Do not edit it. **STOP** if it is missing.
3. `source\client\build\publish-win-x64.ps1` and `source\client\build\deploy-to-working-folder.ps1` must exist. `dotnet --list-sdks` must list a 9.x SDK. **STOP** if any is missing.
4. `Get-Process` must show no `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, or `MSCC.Avalonia`. **STOP** if any is running.
5. `source/client/kit-versions.md` must still say `kit=R12-02-0` and `gui=1.8.0`. `source/client/Avalonia.aip` `SetupFileName` must still be `mscc-avalonia-R12-02-0-install`. **STOP** if either is already R12-03-0 (someone started this) or if `gui` is not 1.8.0.

## 1. Bump the kit number

Change **R12-02-0** to **R12-03-0** in every current kit-number location below. Do not change historical reports or changelog history.

### `source/client/kit-versions.md`

- `kit=R12-02-0` becomes `kit=R12-03-0`.
- Leave `gui=1.8.0` and the `windows-servers=`, `ubuntu-servers=`, `pi-servers=`, `psoc-firmware=`, and `keyer-firmware=` lines as they are (they already match the table above).
- Add these two lines at the end:

```
swr-meter-hf=R4.3
swr-meter-lf=R4.3
```

### `source/client/Avalonia.aip`

- `SetupFileName=mscc-avalonia-R12-02-0-install` becomes `SetupFileName=mscc-avalonia-R12-03-0-install`.
- Do not change `AppVersion`.

### Hardcoded script checks (required, or deploy will refuse)

Update the string literals:

- `source/client/build/deploy-to-working-folder.ps1` — the `SetupFileName` check (around line 200) and the `if ($kitMap["kit"] -ne "R12-02-0")` guard (around line 272).
- `source/client/build/stage-avalonia-installer.ps1` — the `SetupFileName` check (around line 259) and the `if ($kit -ne "R12-02-0")` guard (around line 439).

Do not run `stage-avalonia-installer.ps1`.

### Current docs that name the live kit

- `source/client/README.md`
- `source/client/build/README.md`
- `source/client/installer/README.md` (all current `mscc-avalonia-R12-02-0-install` strings, including the `testing\windows\` output name)
- Repo-root `README.md` (the kit line)
- Repo-root `CLAUDE.md` (the Versions "Kit **R12-02-0**" line only; do not fix the stale SWR path row, that is a leftovers item)
- Repo-root `AGENTS.md` (the "kit **R12-02-0**" line)
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` — the versions line at the top (kit **R12-03-0**; leave the already-correct server and app numbers) and the "Kit number" row in the Avalonia table. Do not rewrite the stale SWR meters table or the stale Ubuntu/Pi "kit-versions currently records" sentences; those are leftovers.
- `releases/pi-arm64/README.md` ("Kit R12-02-0:")
- `releases/pi-arm64/INSTALL.md` (the "not part of kit R12-02-0" line)
- `releases/windows-avalonia/README.md` — this file is stale (`mscc-avalonia-1.8.0-install.exe`). Set the current file to `mscc-avalonia-R12-03-0-install.exe` (Avalonia 1.8.0, kit R12-03-0). Do not create that exe; Stew compiles it later.

After the edits, search the current (non-history) tree for leftover `R12-02-0` that still means "this is the live kit". Allowed remaining hits: `.mscc-coord/cmd-13*.md` and other historical briefs/reports, `releases/ubuntu-amd64/CHANGELOG.md` historical headings, `releases/ubuntu-amd64/install-mscc.sh` STALE comment, `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`, and the already-written `releases/R12-03-0-NOTES.md` (it mentions R12-02-0 as the previous release). Report any other hit.

## 2. Update the testing and releases READMEs

Edit `testing/README.md` and `releases/README.md` only. Do not edit `.gitignore`. Do not stage any `.deb` or `.exe`.

### `testing/README.md`

Replace the file. Drop the OneDrive wording. Use this text:

```
# testing

This folder is for install-test copies on the way to a release. It stays git-ignored (except this README). Do not commit kits here.

The Windows installer is built on Shack and lands in `testing/windows/`. Stew moves it to `releases/windows-avalonia/` on Shack and then deletes it from `testing/windows/`.

Linux and Pi `.deb` files are built on stew-HP and the Pi and stay in `releases/` on those machines. They go to the GitHub Release by direct upload from those computers. They do not sync through git.

`releases/` on Shack is the local master copy of the Windows kit and the meter images. Kit `.exe` and `.deb` files in `releases/` stay git-ignored.
```

### `releases/README.md`

Keep the folder table as it is now. Replace the opening paragraph and the numbered steps so the file reads:

```
# releases

This folder holds the current kit for each kind of install. It is a window onto the finished files, not a second copy of the source. Shack is the local master copy of the Windows kit and the meter images. Kit `.exe` and `.deb` files here stay git-ignored and do not sync.

1. Build the kit.
2. On Shack, the Windows installer goes into `testing/windows/` (git-ignored) for a first try, then Stew moves the current file into `releases/windows-avalonia/`. Linux and Pi packages stay in `releases/ubuntu-amd64/` on stew-HP and `releases/pi-arm64/` on the Pi.
3. When the kit is stable, upload those files to a GitHub Release: the Windows installer and the SWR meter `.bin` files from Shack, the Ubuntu packages from stew-HP, and the Pi packages from the Pi.
4. MSCC `.exe` and `.deb` files in this folder are not committed. Meter `.bin` files in `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are committed.
5. Older kits are not deleted. Move them to `releases/_old/`. That folder stays on disk and is ignored by git.
```

Then leave the existing folder table under that list.

## 3. Publish

From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

**STOP** if it fails. Output is `source\client\publish\` (git-ignored). Do not commit it. Do not copy the publish output into `testing/` for git.

## 4. Deploy to the working folder

From `source\client`, check first, then deploy:

```
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

The target is the script default, `C:\mscc-avalonia`. The script reads the servers from `source\servers-windows\output\` (the existing ms-sdr 3.220, recv 3.158, trans 3.162). Do not pass `-Target`. Do not pass a servers path. If the script refuses (a program is running, a kit-number check fails, or a server exe check fails), **stop**, report the exact message, and do not work around it.

After the deploy, verify all of these and record them in the report. Do not run any exe.

- `C:\mscc-avalonia\ms-sdr-MKII.exe` carries `MSCC-VERSION ms-sdr 3.220` (`findstr`).
- `C:\mscc-avalonia\mscc-recv.exe` carries `MSCC-VERSION sdrcore-recv 3.158`.
- `C:\mscc-avalonia\Mscc-trans.exe` carries `MSCC-VERSION sdrcore-trans 3.162`.
- `C:\mscc-avalonia\kit-versions.md` says `kit=R12-03-0` and `gui=1.8.0`.
- `source\client\Avalonia.aip` `SetupFileName` is `mscc-avalonia-R12-03-0-install`.

Do not run Actual Installer. Do not copy an installer into `testing/` or `releases/`.

## 5. Report

Write `.mscc-coord/cmd-134-report.md` with:

- starting `git status` and `git log -1 --oneline`
- the list of files you edited for the kit bump, and any remaining `R12-02-0` hits you left on purpose
- confirmation that `AppVersion` and the window title were not changed to R12-03-0
- confirmation that `.gitignore` was not changed, and that no `.deb` and no `.exe` was staged
- confirmation that `releases/R12-03-0-NOTES.md` was left as it was
- the publish and deploy results (the scripts' last lines; no IP except 192.168.x.x)
- the verify results from step 4
- anything you did not do, and why
- the Stew checklist below, copied in

Commit (one or more commits is fine; keep the kit edits, the two README edits, and the report in git; do not stage the notes file unless you accidentally changed it, do not stage publish output, `C:\mscc-avalonia`, any installer exe, or any `.deb`) with messages such as:

- `cmd-134: bump kit to R12-03-0 and update release-flow docs`
- `cmd-134: report`

If you prefer a single commit after the report is written, use `cmd-134: bump kit to R12-03-0, update release-flow docs, report`.

Reply in chat with only the final commit hash and the report path.

## Stew's steps after this order (printable)

Work one machine at a time, in this order. Build does not do these steps. Upload the files by hand on the GitHub release page. No pull is needed on stew-HP or the Pi just to upload.

### (a) Shack — Build, push, compile the installer, start the release

- [ ] Close MSCC and the three servers if they are running.
- [ ] Build runs this brief (cmd-134). Commit only. No push. No GitHub release. No Windows installer in git.
- [ ] Push the cmd-134 commits to GitHub (`N8VET/multus-mscc`, branch `main`). The release you create next should target branch `main`, after this push, so `releases/R12-03-0-NOTES.md` is on that branch.
- [ ] Compile `source\client\Avalonia.aip` in Actual Installer. Output is `testing\windows\mscc-avalonia-R12-03-0-install.exe`. That file stays ignored. Do not commit it.
- [ ] Move `releases\windows-avalonia\mscc-avalonia-R12-02-0-install.exe` to `releases\_old\`.
- [ ] Move the new installer to `releases\windows-avalonia\mscc-avalonia-R12-03-0-install.exe`, then delete it from `testing\windows\`.
- [ ] On GitHub, create release **R12-03-0** (title `R12-03-0`, target `main`). Paste the body from `releases\R12-03-0-NOTES.md`.
- [ ] Upload these three files from Shack:

      - `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\releases\windows-avalonia\mscc-avalonia-R12-03-0-install.exe`
      - `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\releases\swr-meter-hf\HF_SWR_R4_3.ino.bin`
      - `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\releases\swr-meter-lf\LF_SWR_R4_3.ino.bin`

### (b) stew-HP — upload the Ubuntu packages

No pull is required for this upload. The files are already on disk:

- [ ] `/home/stew/Documents/GitHub/multus-mscc/releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` (1,270,642 bytes)
- [ ] `/home/stew/Documents/GitHub/multus-mscc/releases/ubuntu-amd64/mscc-avalonia_1.8.0-3_amd64.deb` (45,055,634 bytes)

Upload both onto the same GitHub release **R12-03-0**.

### (c) Pi — upload the Pi packages

No pull is required for this upload. The files are already on disk:

- [ ] `/home/pi/src/multus-mscc/releases/pi-arm64/mscc_1.0.116_arm64.deb` (998,996 bytes)
- [ ] `/home/pi/src/multus-mscc/releases/pi-arm64/mscc-avalonia_1.8.0-3_arm64.deb` (43,064,830 bytes)

Upload both onto the same GitHub release **R12-03-0**.

### (d) Optional — confirm the seven assets

- [ ] The R12-03-0 release page lists all seven files:

      - `mscc-avalonia-R12-03-0-install.exe`
      - `mscc_1.0.117_amd64.deb`
      - `mscc-avalonia_1.8.0-3_amd64.deb`
      - `mscc_1.0.116_arm64.deb`
      - `mscc-avalonia_1.8.0-3_arm64.deb`
      - `HF_SWR_R4_3.ino.bin`
      - `LF_SWR_R4_3.ino.bin`
