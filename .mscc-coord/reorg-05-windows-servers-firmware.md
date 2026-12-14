# reorg-05: Windows servers and firmware to source/

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order puts the Windows server programs in one folder, and puts
every firmware tree you still build or ship in one firmware folder.

- The four Windows server projects (ms-sdr, recv, trans, mscc-init)
  move to `source/servers-windows/`. The remote-audio / remote-phones
  tree moves there too. A Release build lands in
  `source/servers-windows/output/`, which is git-ignored.
- PSoC radio firmware, the keyer, and the flash tools move under
  `source/firmware/`. The Black Pill images, which today live only
  inside the WPF installer payload, get a real home there as well.
- Avalonia deploy, the Avalonia installer stage, and the Ubuntu and
  Pi packagers stop reading the WPF payload. They take servers from
  `output/` and firmware from `source/firmware/` (Windows init-files
  from `source/servers-windows/init-files/`).
- The WPF client source stays in `mscc-ui/` for this order. It belongs
  in `archive/` later, not in a `reference/` folder. Ron keeps the live
  WPF client in `mscc-station`.

This is one order, not 5a/5b. The server move and the firmware move
share the same consumer scripts, so they belong in the same commit.
What this order does *not* do is archive leftover `mscc-ui/` (WPF
source, WPF installer, old `Release/` drops). That is the next order.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not run** any `.exe`, server, Connect, or `Initialize.bat`.
  Building with MSBuild is required. Running the programs is not.
- **Do not push. Do not pull, merge, or rebase.**
- **Do not change program source logic** and **do not bump versions.**
  Windows ms-sdr stays **3.219**. Ubuntu ms-sdr stays **3.216**. Pi
  ms-sdr stays **3.227**. The Avalonia app stays **1.8.0** and the kit
  stays **R12-02-0**. Leave `version.h` and `.c` files alone.
- The ms-sdr project runs `increment-version.ps1` as a PreBuildEvent
  and would bump 3.219 to 3.220 on a normal build. For the
  verification build you **must** disable that event (see step 6) and
  confirm `version.h` is still 3.219 afterwards. Do not commit a
  bumped header.
- **Build configuration is `MFC|Win32`, not Release x64.** These
  programs are 32-bit (`portaudio_x86.dll`, `Platform=Win32`). A
  Release x64 build is the wrong configuration and is not a
  verification of this move.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb`
  files, `source/servers-windows/output/`, or anything under
  `testing/` except `testing/README.md`.
- **Do not delete** leftover binaries from disk. Untrack what should
  no longer be in git; leave the files in place until a later order
  parks `mscc-ui/`.
- **Do not run** `mscc-ui/installer/windows/stage.ps1`. That script
  refreshes the WPF payload and is not part of this order.
- If a log or doc you edit contains a radio IP, mask it (LF ends in
  .96, HF ends in .99).
- Use PowerShell. Do not use `&&` between commands; use `;`. This Git
  has no `git rm -z --stdin`; use `--pathspec-from-file=- --pathspec-file-nul`
  if you must untrack a list.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `f90fd3d`
   (`Reorg 04: report`), plus this brief and the updated proposal if
   they are still untracked or modified. Record `git log -3 --oneline`
   and `git branch -vv` in the report. **STOP** if HEAD is not
   `f90fd3d` (or a later commit Stew has already accepted), or if the
   tree has unexpected dirty files. Untracked
   `.mscc-coord/reorg-05-windows-servers-firmware.md` and a modified
   proposal are expected; add them in the first commit of this order.
4. Confirm these exist (read only). **STOP** if any is missing:
   - `mscc-ui\windows-work-tree\ms-sdr-MKII\ms-sdr.vcxproj` with
     `OutDir` `..\..\Release\windows-wpf\` and
     `source\version.h` at `VERSION_MINOR 219`
   - `mscc-ui\windows-work-tree\SDRcore-recv\SDRcore.vcxproj`
   - `mscc-ui\windows-work-tree\SDRcore-trans\SDRcore.vcxproj`
   - `mscc-ui\windows-work-tree\mscc-init\SDRcore.vcxproj`
   - `mscc-ui\Release\windows-avalonia\` with the eight server files
     listed in step 6
   - `mscc-ui\installer\windows\payload\Black Pill Firmware\` with
     `BlackPill-25MHz-3.29-app.bin`,
     `BlackPill-25MHz-3.29-boot-app.bin`, and `bootload-PA8.bin`
   - `radio-psoc-firmware\`, `keyer-buffer\Release\`,
     `firmware-programmers\`
   - `source\client\build\deploy-to-working-folder.ps1`
   - `source\servers-linux\build\build-servers-deb.sh`
   - `source\servers-rpi\mscc-deb\build-deb.sh`
5. Confirm MSBuild is available (it is on Shack today):
   `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`
   **STOP** if you cannot find MSBuild. Do not install Visual Studio.

## Decisions already made (do not reopen)

1. OutDir changes in the same commit as the project move. The new
   value is `..\output\` (`source/servers-windows/output/`). That
   folder is git-ignored. Do not commit the rebuilt programs.
2. Verification builds use **MFC|Win32**, not Release x64.
3. Disable the ms-sdr PreBuildEvent for the verification build so
   Windows ms-sdr stays 3.219. Do not change `increment-version.ps1`.
4. WPF client source belongs in `archive/`, not `reference/`. Do not
   move it in this order. Leave `mscc-ui/windows-work-tree/mscc-mscc/`,
   `mscc-ui/installer/`, and `mscc-ui/Release/` on disk.
5. Live consumers stop using the WPF payload. Leave leftover copies
   in the payload folder on disk if `git mv` does not take them;
   when `git mv` does take them, do not run WPF `stage.ps1` to refill
   the payload.
6. `factory/` stays at the repo root. The ms-sdr post-build xcopy of
   `$(ProjectDir)..\..\..\factory` still points at that root after
   the move (three levels up from `source/servers-windows/ms-sdr-MKII/`).
   Do not change it.
7. Do not bump kit, GUI, or server versions. You may update the
   `windows-servers=` line in `kit-versions.md` so it names the new
   output folder and the new file times after the no-increment build.

## Steps

### 1. Record the before file sets (read only)

Write the before lists into the report. These are the sets that must
still be planned after the move. File *names* stay the same. Rebuilt
`.exe` bytes will not be bitwise identical (compile date is baked in).
That is expected. A missing name is not.

**Avalonia `ServerSource` drop** (today
`mscc-ui\Release\windows-avalonia\`, the drop deploy actually uses):

- `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`
- `libusb-1.0.dll`, `portaudio_x86.dll`, `pthreadVC2.dll`
- `msvcr100.dll`, `vcruntime140.dll`

All three current programs (windows-avalonia, windows-wpf, and the
payload copies) already contain the `MSCC-Avalonia/server` marker.
Deploy must keep seeing that marker and must not see `MSCC-NET9`.

**Folders deploy and the Avalonia installer stage copy from the WPF
payload today** (the four VC++ redistributable exes are copied and
then removed; they must not remain in a staged kit):

- `Black Pill Firmware\` — `BlackPill-25MHz-3.29-app.bin`,
  `BlackPill-25MHz-3.29-boot-app.bin`, `bootload-PA8.bin`, plus the
  flash tools that already live in
  `firmware-programmers\windows\stm32-flash\`
  (`stm32-app-flash.exe` and companions, `dfu-util.exe`,
  `libusb-1.0.dll`, `stm32-bootloader-flash.cmd`,
  `stm32-bootloader-flash.ps1`)
- `utilities\` — `bootloader.exe`, `Bootloader_Utils.dll`,
  `CyUSB.dll` (the four `vcredist*` / `vc_redist*` exes exist in
  the source folder but are not shipped in the Avalonia kit)
- `init-files\` — the 23 ini files already in the payload folder
  (including `power.ini`)

**PSoC and keyer** already come from the canonical trees, not the
payload, in Avalonia deploy and in the Ubuntu wrapper. Those file
names do not change: the eight radio pairs already listed in
`kit-versions.md`, and `Keyer-MCU-app-20261126.hex` /
`Keyer-MCU-full-20261126.hex`.

### 2. `git mv` the Windows servers and remote-audio

Create `source\servers-windows` if it does not exist, then:

```
git mv mscc-ui\windows-work-tree\ms-sdr-MKII source\servers-windows\ms-sdr-MKII
git mv mscc-ui\windows-work-tree\SDRcore-recv source\servers-windows\SDRcore-recv
git mv mscc-ui\windows-work-tree\SDRcore-trans source\servers-windows\SDRcore-trans
git mv mscc-ui\windows-work-tree\mscc-init source\servers-windows\mscc-init
git mv mscc-remote-audio source\servers-windows\mscc-remote-audio
```

Also move the Windows-server notes that sit next to those projects:

```
git mv mscc-ui\windows-work-tree\README.md source\servers-windows\README.md
git mv mscc-ui\windows-work-tree\CLAUDE.md source\servers-windows\CLAUDE.md
git mv mscc-ui\windows-work-tree\PHASE-A-WINDOWS-SERVER-RECONCILE.md source\servers-windows\PHASE-A-WINDOWS-SERVER-RECONCILE.md
```

Leave `mscc-ui\windows-work-tree\mscc-mscc\` where it is.

If `git mv` complains that `source\servers-windows` is missing, create
that folder first, then run the moves. Do not copy-and-delete.

### 3. Change OutDir and ignore output

In these four project files only, change the `MFC|Win32` `OutDir`
from `..\..\Release\windows-wpf\` to `..\output\`:

- `source\servers-windows\ms-sdr-MKII\ms-sdr.vcxproj`
- `source\servers-windows\SDRcore-recv\SDRcore.vcxproj`
- `source\servers-windows\SDRcore-trans\SDRcore.vcxproj`
- `source\servers-windows\mscc-init\SDRcore.vcxproj`

Do not add an x64 OutDir. Do not edit the unused `MFC|x64` or Debug
groups on the trans project. Do not change IntDir, PostBuildEvent
DLL copies, or the factory xcopy.

Add to `.gitignore`:

```
# Windows server build output (do not commit rebuilt programs)
source/servers-windows/output/
```

Update the comments that still say `mscc-ui/Release/windows-wpf/*.exe`
server programs stay tracked. They do not, after this order.

Untrack the MSVC leftovers that already ride inside the moved server
trees (`.tlog`, `.recipe`, `.lastbuildstate` under each project's
`Release\` or `MFC\` folder). `git rm --cached` those files, leave
them on disk, and ignore them so a later build does not add them
back. Do not ignore firmware `Release/` folders under
`source/firmware/`. Do not touch the same leftovers under the WPF
tree `mscc-mscc\`.

Suggested ignore rules (adjust only if a shipping file would match):

```
**/*.tlog
**/*.recipe
**/*.lastbuildstate
```

If a blanket rule would hit something you must keep, scope the rules
to `source/servers-windows/` instead.

### 4. `git mv` the firmware trees and lift payload assets

```
git mv radio-psoc-firmware source\firmware\radio-psoc
git mv keyer-buffer source\firmware\keyer
git mv firmware-programmers source\firmware\programmers
```

Create `source\firmware` first if needed.

**Black Pill images.** There is no `psoc-replacement-stm32` tree in
this repo any more. The shipping images exist today only in
`mscc-ui\installer\windows\payload\Black Pill Firmware\`. Move the
three image files to a new canonical folder, and add a short README
that says the flash tools live in
`source/firmware/programmers/windows/stm32-flash/`:

```
git mv "mscc-ui\installer\windows\payload\Black Pill Firmware\BlackPill-25MHz-3.29-app.bin" source\firmware\black-pill\BlackPill-25MHz-3.29-app.bin
git mv "mscc-ui\installer\windows\payload\Black Pill Firmware\BlackPill-25MHz-3.29-boot-app.bin" source\firmware\black-pill\BlackPill-25MHz-3.29-boot-app.bin
git mv "mscc-ui\installer\windows\payload\Black Pill Firmware\bootload-PA8.bin" source\firmware\black-pill\bootload-PA8.bin
```

Do not treat the payload copies of `stm32-app-flash.exe` and
`dfu-util.exe` as the master. The master tools already live under
`firmware-programmers\windows\stm32-flash\`. Leave those payload tool
copies on disk; untrack them if they were tracked, or leave them if
you did not move them.

**Utilities.** Move the whole payload `utilities\` folder to
`source\firmware\utilities\`:

```
git mv "mscc-ui\installer\windows\payload\utilities" source\firmware\utilities
```

**Windows init-files.** These are Windows kit defaults, not firmware.
Move them next to the Windows servers:

```
git mv "mscc-ui\installer\windows\payload\init-files" source\servers-windows\init-files
```

Update the `.gitignore` rule `keyer-buffer/.ca/build/` to
`source/firmware/keyer/.ca/build/`. Keep shipping hex tracked under
`source/firmware/keyer/Release/`. Update the comments that still name
`radio-psoc-firmware/<tree>/Release/` and
`keyer-buffer/Release/`.

### 5. Retarget every live consumer (same commit)

`$Repo` stays the repo root (the folder that contains `.git` and
`factory/`). Path strings change; script logic does not.

**Avalonia deploy**
`source\client\build\deploy-to-working-folder.ps1`

- Default `ServerSource` becomes
  `$Repo\source\servers-windows\output`
- PSoC paths: `radio-psoc-firmware\...` →
  `source\firmware\radio-psoc\...`
- Keyer hex: `keyer-buffer\Release\...` →
  `source\firmware\keyer\Release\...`
- Keyer tools: `firmware-programmers\windows\keyer-flash\...` →
  `source\firmware\programmers\windows\keyer-flash\...`
- Stop reading `mscc-ui\installer\windows\payload`. Build the three
  payload-shaped folders from the new homes:
  - `Black Pill Firmware\` = the three bins from
    `source\firmware\black-pill\` plus the tools from
    `source\firmware\programmers\windows\stm32-flash\`
  - `utilities\` from `source\firmware\utilities\` (still skip the
    four VC++ redistributable exes)
  - `init-files\` from `source\servers-windows\init-files\`
- Keep `-PathCheck` and `-DryRun` write-nothing behaviour. Keep the
  default `$Target` as `C:\mscc-avalonia` (do not point a real copy
  at that folder in this order). Keep `Test-AvaloniaServerExe` and
  `Assert-NotNet9`.

**Avalonia installer stage**
`source\client\build\stage-avalonia-installer.ps1` — the same
ServerSource, firmware, Black Pill, utilities, and init-files
changes. Update `source\client\build\README.md` and
`source\client\installer\README.md`.

**Ubuntu**
`source\servers-linux\build\build-servers-deb.sh` already fills
PSoC and keyer from the old root trees and still copies Black Pill
from the WPF payload. Point PSoC, keyer, Black Pill, and
`BOOTLOADER_SRC` at `source/firmware/...`.
`source\servers-linux\build\build-firmware-deb.sh` and
`source\servers-linux\build\install-local.sh` need the same root-path
updates. Comments in
`source\servers-linux\packaging\mscc\build-deb.sh` that still say the
packager reads the WPF payload should say it reads the assembled
`MSCC_PAYLOAD` the wrapper builds. Do not wrap the Pi tree. Do not
bump the control version (1.0.114). Shack still does not build a
`.deb`.

**Pi**
`source\servers-rpi\mscc-deb\build-deb.sh` still sets
`WIN_PAYLOAD="$REPO/mscc-ui/installer/windows/payload"` and takes
PSoC, Black Pill, and keyer hex from that payload. Retarget those
three sources to `source/firmware/` (same radio mapping the Ubuntu
wrapper already uses for PSoC; Black Pill from
`source/firmware/black-pill`; keyer hex from
`source/firmware/keyer/Release`). Flash-tool paths move from
`firmware-programmers/...` to `source/firmware/programmers/...`.
Update `build-deb-from-windows.sh` the same way (it currently copies
the three payload firmware folders into a stage tree). Do not bump
Pi versions.

**WPF `stage.ps1`** (update paths only; do not run it):

- Server drop: `source\servers-windows\output` (not
  `mscc-ui\Release\windows-wpf`)
- `firmware-programmers\`, `keyer-buffer\`, `radio-psoc-firmware\`
  → the new `source\firmware\...` paths
- Black Pill images: `source\firmware\black-pill\`, not the missing
  `psoc-replacement-stm32\proficio-stm32f411-25MHz\release` folder
- After this order, a later WPF stage can refill payload folders
  from those canonical paths. You are not running that stage here.

**`kit-versions.md`** — keep `kit=R12-02-0` and `gui=1.8.0` and the
firmware version line. Update `windows-servers=` so it names
`source/servers-windows/output/` and, after step 6, the new file
times of the three programs.

**Living docs** (paths only; leave historical cmd notes alone):

- `README.md`
- `INSTALL-UBUNTU.md` if it still names the old firmware roots
- `CLAUDE.md` and `AGENTS.md` if they still name those roots
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` (Stew-repo edition: official
  Windows server drop is now `source/servers-windows/output/`;
  firmware lives under `source/firmware/`; WPF leftover stays in
  `mscc-ui/` until the next order)
- `source/servers-linux/README.md` and
  `source/servers-linux/packaging/firmware/README.md`
- `mscc-ui/README.md` and `mscc-ui/installer/windows/README.md`
  (say what is leftover, and point at the new homes)
- `source/servers-windows/README.md` (the moved work-tree readme):
  fix any old paths you just broke

### 6. Verify: MSBuild, PathCheck, grep

Seed `source\servers-windows\output\` by copying the eight
windows-avalonia files listed in step 1 (not the README, not
`factory\`, not any `.pdb`). This keeps `msvcr100.dll` and
`vcruntime140.dll` present; the vcxproj post-build steps do not
copy those two.

Find MSBuild with the path in the pre-check (or `vswhere`). Then
build each server project, **MFC|Win32**, with the ms-sdr
PreBuildEvent cleared so 3.219 does not increment:

```
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild source\servers-windows\ms-sdr-MKII\ms-sdr-MKII.sln /p:Configuration=MFC /p:Platform=Win32 /p:PreBuildEvent= /m
& $msbuild source\servers-windows\SDRcore-recv\sdrcore-recv.sln /p:Configuration=MFC /p:Platform=Win32 /m
& $msbuild source\servers-windows\SDRcore-trans\sdrcore-trans.sln /p:Configuration=MFC /p:Platform=Win32 /m
& $msbuild source\servers-windows\mscc-init\mscc-init.sln /p:Configuration=MFC /p:Platform=Win32 /m
```

If a `.sln` name differs, use the `.vcxproj` instead. **STOP** if a
build fails. Do not run the programs. Do not use `/p:Platform=x64`
or `/p:Configuration=Release`.

Immediately after the ms-sdr build, confirm
`source\servers-windows\ms-sdr-MKII\source\version.h` still has
`VERSION_MINOR 219`. If it was bumped, restore that file to 3.219
and **STOP** (the built `ms-sdr-MKII.exe` would already be 3.220;
report it and do not commit a bumped header).

Confirm the eight names from step 1 exist under
`source\servers-windows\output\`. Confirm the three new programs
still contain `MSCC-Avalonia/server` and do not contain `MSCC-NET9`.
Do not add `output\` to git.

Then PathCheck only, and not at `C:\mscc-avalonia`:

```
pwsh source\client\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut -Target "C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\testing\windows"
```

If `stage-avalonia-installer.ps1` has a `-PathCheck` switch, run
that too with the same rules. Confirm both commands write nothing
into `testing\windows` and nothing into `C:\mscc-avalonia`.

Put the after file set (the PathCheck / DryRun planned destination
names for servers, Black Pill, utilities, init-files, PSoC, and
keyer) in the report next to the before set. The names must match.
A rebuilt `.exe` with a new timestamp is not a failure.

Grep live scripts and living docs for leftover paths. Allowed
leftovers are historical notes, `archive/`, and comments that
describe what used to live under `mscc-ui/`. **STOP** if a live
build, deploy, stage, or packager script still names:

- `mscc-ui\Release\windows-avalonia` or `mscc-ui/Release/windows-avalonia`
- `mscc-ui\Release\windows-wpf` (except a leftover WPF note that
  you are not still reading as a source)
- `mscc-ui/installer/windows/payload` as a *source* of Black Pill,
  utilities, init-files, PSoC, or keyer
- a repo-root `radio-psoc-firmware`, `keyer-buffer`, or
  `firmware-programmers` path
- `psoc-replacement-stm32`
- `linux/`, `rpi/`, or `Avalonia/` as a current path
- `installers/` as a current path

Also confirm `git ls-files -ci --exclude-standard` is empty, no
tracked file is over 100 MiB, and `output\`, `.pdb`, kit binaries,
and the untracked tlog/recipe files are not staged.

Do not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or
`%LocalAppData%`. Record in the report that those folders were not
written (you may check mtimes on `C:\mscc-avalonia` if you want;
do not open or run anything there).

### 7. Commits (no push)

```
git commit -m "Reorg 05: Windows servers and firmware to source/"
```

Include the moves, the OutDir change, `.gitignore`, consumer path
fixes, living-doc edits, this brief, and the updated proposal. Do
not stage `source/servers-windows/output/` or any rebuilt binary.
Do not push. Record the hash.

Then write `.mscc-coord/reorg-05-report.md` with: pre-check, what
moved, the OutDir values you set, the before and after kit file
sets, the MSBuild configuration actually used (`MFC|Win32`),
confirmation `version.h` is still 3.219, confirmation you did not
run any program or `stage.ps1`, confirmation you did not touch
`mscc-station` / `C:\mscc-net9` / `C:\mscc-avalonia` /
`%LocalAppData%`, leftover old-path mentions, both commit hashes,
and anything skipped. Then:

```
git add .mscc-coord/reorg-05-report.md
git commit -m "Reorg 05: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-05-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, or `Initialize.bat`
- [ ] Did not run WPF `stage.ps1`
- [ ] Did not change program source logic; Windows ms-sdr is still 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0
- [ ] `git mv` of the four server projects and `mscc-remote-audio` into `source/servers-windows/`
- [ ] `OutDir` on all four `MFC|Win32` projects is `..\output\`; `output/` is git-ignored
- [ ] `git mv` of `radio-psoc-firmware`, `keyer-buffer`, and `firmware-programmers` under `source/firmware/`
- [ ] Black Pill images live in `source/firmware/black-pill/`; utilities in `source/firmware/utilities/`; Windows init-files in `source/servers-windows/init-files/`
- [ ] Avalonia deploy and stage default `ServerSource` is `source/servers-windows/output`
- [ ] Avalonia deploy/stage, Ubuntu packager, and Pi packager no longer read the WPF payload for firmware, Black Pill, utilities, or init-files
- [ ] WPF `stage.ps1` paths updated but the script was not run; WPF client source still in `mscc-ui/`
- [ ] MSBuild was `MFC|Win32`, not Release x64; PreBuildEvent was disabled for ms-sdr; `version.h` is still 3.219
- [ ] Before and after kit file *names* match; `MSCC-Avalonia/server` marker is present
- [ ] `deploy-to-working-folder.ps1 -PathCheck -NoShortcut` was not aimed at `C:\mscc-avalonia` and wrote nothing
- [ ] Live-script grep for old paths is clean; `git ls-files -ci --exclude-standard` is empty
- [ ] No kit binaries, no `output/`, no `.pdb` committed; no tracked file over 100 MiB
- [ ] Commit 1: `Reorg 05: Windows servers and firmware to source/`
- [ ] Commit 2: `Reorg 05: report`
