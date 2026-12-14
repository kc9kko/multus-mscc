Historical snapshot from before the Stew-repo docs rewrite (reorg-06).
Paths and rules in this file may name `mscc-station` and the old layout.

# CLAUDE.md: shared working rules (mscc-station)

Claude Code loads this file in every session in this repo, for Ron (W4MMP) and for Stew (N8VET).
The rules are the same for both. "The owner" below means whoever is running the session.
Machine-specific notes stay in the folder files: `source/servers-rpi/CLAUDE.md` (Pi / STM32 work) and
`source/servers-windows/CLAUDE.md` (Stew's Windows servers). Grok follows `AGENTS.md`.

## Keywords

| The owner says | Claude does |
|---|---|
| "build", "build R...", "make the installer" | Builds only. Test kits go into `testing/`. A stable kit is copied to `releases/`. Nothing is committed, pushed or published. |
| "update the notes" | Edits the notes only. No commit. |
| **"cut release"** | Runs the checklist below: installers, docs, one commit, push, GitHub Release. (Was "finished" until 2026-11-27; "finished" is now a normal word, not a keyword.) |
| "stop" | Stops at once. |

**Pull first.** Before starting any new work, run `git pull --rebase --autostash` and tell the
owner what came in (who, when, one line each). Run `git fetch` again before the push at
"cut release"; if the other person pushed meanwhile, rebase and rebuild whatever their changes touch.

**Nothing goes into git before "cut release"**, notes included. Don't ask "shall I commit?" after
each step; the owner says "cut release" when the job is done.

## Working style

- Short, plain answers. Say what was checked and what wasn't.
- **Ask before editing:** give the diagnosis and the proposed fix, and edit once the owner says OK.
- One commit per release, with `git add` of specific paths only (other people and tools work
  in this repo too).
- READMEs, how-tos and notes for the other person: the command first, then plain instructions.
- Notes for the other person go in `.mscc-coord/NOTE-FOR-STEW-*.md` / `NOTE-FOR-RON-*.md`. Word
  them as facts and options.

## Keep the trees in step

The Pi and Windows servers do the same job and are kept functionally identical (since 2026-11-10).

- **A server change (ms-sdr, recv, trans) goes into every server tree in the same step**, not at
  "cut release":
  - Pi: `source/servers-rpi/ms-sdr-linux`, `source/servers-rpi/SDRcore-recv-linux`, `source/servers-rpi/SDRcore-trans-linux`
  - Windows: `source/servers-windows/ms-sdr-MKII`, `source/servers-windows/SDRcore-recv`, `source/servers-windows/SDRcore-trans`
  - Ubuntu: `source/servers-linux/ms-sdr`, `source/servers-linux/recv`, `source/servers-linux/trans` (see `source/servers-rpi/CLAUDE.md`)
- Platform code stays different (USB, sockets, paths, audio device discovery).
- **Clients have separate owners (2026-11-28, Stew OK'd):** the WPF client
  (`archive/wpf/windows-work-tree/mscc-mscc/mscc-new`) is Ron's; Avalonia (`source/client/`) is Stew's.
  A change in one does not have to go into the other. Each has its own copy of `MSCC.Core`;
  protocol files (opcodes, `Protocol/KenwoodTs2000.cs`) must still agree with the servers.
  `archive/Avalonia-Migration` is no longer kept up to date (to be deleted).
- Bump the version of every server whose code changed, in every tree.

## Versions

- Version numbers live only in the **Software Versions Addendum**
  (`docs/manuals/MSCC-Software-Versions-Addendum.md` + `.pdf`). Guides say "see the Software
  Versions Addendum" and never carry version numbers in their text.
- Windows ms-sdr bumps its own `VERSION_MINOR` on every build (pre-build event). Pi ms-sdr does not
  (since 2026-12-01): raise it by hand once per change (`make bump-version`). recv / trans:
  `VERSION_MINOR` in `sources/extern.h`, bumped by hand.

## "Cut release" checklist

**ONE release, whoever cuts it (Ron 2026-11-30).** There is only ever one release package. Ron's
releases and Stew's releases use the same routine (below) and carry everything current from
both sides in the same release:
- Ron's: the Windows installer with the WPF client, the Pi `mscc` .deb and the Pi Zero .deb.
- Stew's: the Windows servers (inside the Windows installer) and the Ubuntu servers, when Stew is
  ready to ship them.
- **No Avalonia in a release (Ron 2026-11-30).** No Pi `mscc-avalonia` .deb, no Windows or Ubuntu
  Avalonia files, no Avalonia rows in the version table, Downloads lines or the Addendum installer
  list. Avalonia is not built or attached at "cut release".
- Whatever the other side has not changed is carried over unchanged from the last release (the
  same files, marked "unchanged" in the version table). Never a separate release for "my part".
- When Stew ships Ubuntu packages, they go in this same release (table rows + Downloads lines);
  until then a release has no Ubuntu files.

1. **Pi ms-sdr version.h:** raised by hand in the repo once per change (a Pi build no longer
   changes it); check that the built ms-sdr reports the same number.
2. **Installers** for whatever changed (an unchanged one is reused and marked "unchanged"):
   - Windows: build the servers and/or the client, run `pwsh archive/wpf/installer/windows/stage.ps1`,
     set `AppVersion` and `SetupFileName` in `MSCC.aip`, run
     `"C:\Program Files (x86)\Actual Installer\actinst.exe" /S MSCC.aip` -> `installers/windows/`.
     - **Virus check (Ron 2026-11-30):** the installer is not signed, so scan it before the release:
       `& "$env:ProgramFiles\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File <installer.exe> -DisableRemediation`
       (PowerShell). It must say "found no threats"; if not, stop and tell the owner. The release
       notes get one line: "Windows installer scanned with Windows Defender (definitions <date>):
       no threats." (date from `(Get-MpComputerStatus).AntivirusSignatureLastUpdated`). Nothing is
       uploaded to VirusTotal or any other site unless the owner says so.
     - **Client number = R number** (R11-19-1 -> 11.19.1). `ClientVersion.txt` counts itself on
       every build: the first build of a day gives M.D.0, each later build +1. **Build the client
       once** per R number (a second build bumps it again); if the number is off, set
       `ClientVersion.txt` to one less and build once more. For a number-only build that leaves
       `C:\mscc-net9` alone: `dotnet build MSCC.Wpf.csproj -c Release -p:CustomAfterMicrosoftCommonTargets=<file>`,
       where the file holds `<Project><Target Name="CopyToMsccNet9" /></Project>`.
     - **stage.ps1 copies the client from the local WPF build.** Afterwards run
       `git status archive/wpf/installer/windows/payload` and look: only the files that belong in this
       release may change. If the payload already had a newer client or servers (the other person's
       pushed build), restore those payload files from git.
   - Pi: new server binaries into `source/servers-rpi/mscc-binaries/`, bump `Version:` in
     `source/servers-rpi/mscc-deb/packaging/DEBIAN/control`, build the .deb, compare it file by file with the last
     one -> `testing/arm64/` (move the previous file aside). Copy a stable kit to `releases/pi-arm64/`. No `mscc-avalonia` .deb (no
     Avalonia in a release).
     - **Pi Zero 2 W .deb, every release:** `source/servers-rpi/mscc-zero/make-zero-deb.sh <mscc_VER_arm64.deb> 1`
       (WSL; N = 1 for a new mscc version, +1 for a rebuild) -> `testing/arm64/` until a Zero kit is shipped. Against the
       normal .deb only control, conffiles, the PipeWire .conf, MSCC Init `devices.py` and the
       postinst differ (2 files more).
     - **Virus check of the Pi packages (Ron 2026-11-30):** in any Linux shell with `dpkg-deb`
       (WSL, Ubuntu or a Pi; ClamAV: `sudo apt install clamav clamav-freshclam` once),
       `bash source/servers-rpi/mscc-deb/scan-debs.sh <mscc .deb> <Zero .deb>` (ClamAV; run
       `sudo freshclam` first for fresh definitions). Each must say "no threats"; if not, stop and
       tell the owner. Release notes line: "Pi packages scanned with ClamAV (definitions <date>): no
       threats." (the date is in the first line the script prints).
     - **File-by-file check:** unpack both (`dpkg-deb -R old.deb old`, `dpkg-deb -R new.deb new`),
       md5sum every file, diff the lists. Only the expected files may differ (control, the changed
       servers, firmware), and the file count stays the same unless a file was meant to be added.
   - Ubuntu (amd64): Stew's; in the release only once he ships it (Stew, 2026-11-25). Ron's side
     builds it only when asked; how it was done for R11-25-0 is in `source/servers-rpi/CLAUDE-history.md`.
3. **Docs:** the Addendum (`python docs/manuals/make-addendum-pdf.py`, keep it to 2 pages), the
   Updating Firmware guide if a firmware tool or step changed (`python docs/manuals/make-addendum-pdf.py MSCC-Updating-Firmware.md`),
   `releases/windows-legacy-wpf/CHANGELOG.md`, `releases/windows-legacy-wpf/INSTALL.md`, `releases/pi-arm64/INSTALL.md`,
   and the folder notes (`source/servers-rpi/CLAUDE.md` / `source/servers-windows/CLAUDE.md`).
4. **One commit, then push.** The message says what changed and ends with the current open list
   for the other person (Ron's commits: a "With Stew" list).
5. **GitHub Release** `R<month>-<day>-<n>` (e.g. R11-13-2):
   `gh release create R.. --title R.. --target main --notes-file notes.md <installers>`.
   **Every release carries ALL the installers** (Ron and Stew, 2026-11-19), changed or not: the
   Windows installer, the Pi (arm64) `mscc` .deb and the Pi Zero 2 W
   `mscc_<ver>+zero<N>` .deb, plus Stew's Ubuntu server files once he ships them (one
   release, see the top of this checklist). No Avalonia files (Ron 2026-11-30). The top release is always the complete current set. Notes start with a short **version table** (each package, its version, changed or
   unchanged), then what changed, then **"Downloads: which file do I need?"** (one line per file, what
   computer it's for), then the links:
   [Windows install guide](https://github.com/w4mmp-ron/mscc-station/blob/main/installers/windows/INSTALL.md) ·
   [Raspberry Pi install guide](https://github.com/w4mmp-ron/mscc-station/blob/main/installers/rpi/INSTALL.md) ·
   [Software versions (PDF)](https://github.com/w4mmp-ron/mscc-station/blob/main/docs/manuals/MSCC-Software-Versions-Addendum.pdf) ·
   [Documentation](https://github.com/w4mmp-ron/mscc-station/blob/main/docs/manuals/README.md)
   (the user documentation page: every guide, one line each; add new guides to it).
   Use links, not repo paths (people on the release page have no repo). Check the uploaded sizes.
   **Ubuntu .debs:** none until Stew ships them (Stew, 2026-11-25); then they go in the one
   release with everything else, with table rows and Downloads lines.
   **Keep only the newest release and one earlier one** as the fallback: after publishing, delete
   the older releases (`gh release delete R.. -R w4mmp-ron/mscc-station --yes`; keep the git tags,
   so an old version can still be rebuilt from the repo).

If nothing installable changed, "cut release" is just the commit and push; no new release.

**Installers are not in git** (`.gitignore`); people download them from
<https://github.com/w4mmp-ron/mscc-station/releases>.

## Never commit

- The Visual Studio build bookkeeping files under `source/servers-windows`
  (`.tlog`, `.recipe`, `.iobj`, `.ipdb`, `.lastbuildstate`). They change at every build.
  The WPF client is in `archive/wpf/windows-work-tree/mscc-mscc`. Its Visual Studio leftovers (`.tlog`, `.recipe`, `.lastbuildstate`, `Release/bin`, `FileListAbsolute.txt`) are untracked and ignored.
- Installers and test kits (`releases/**/*.exe`, `releases/**/*.deb`, `testing/**/*.deb`). They are gitignored.

## Build notes

- **Windows servers:** VS 2022 MSBuild, Configuration `MFC`; ms-sdr Platform `Win32`, recv / trans
  `x86`. Output: `source/servers-windows/output/`. That folder is git-ignored.
- **Pi servers:** the Makefiles install into `~/mscc` (`BINDIR`); use `BINDIR=/tmp/...` for a test
  build. They don't track header files: after a header change (e.g. a version bump in
  `extern.h`), run `make clean` first.
- **Actual Installer:** run actinst from **PowerShell** (Git Bash turns `/S` into a path and the GUI
  opens). If it sits at 0 % CPU with no .exe, it's showing a hidden "subscribe to our newsletter?"
  box: answer No. Keep `MSCC.aip` at one UTF-8 BOM (a doubled BOM makes actinst exit 1).
- **`MSCC.aip` settings (don't guess them):** `UpgradeMode` must stay **0** (at 2 the installer
  refuses a fresh install: "This update program cannot continue"). `IfInstalled=2` = install over
  the old version without asking (0 = ask to uninstall, 1 = uninstall silently, 4 = ask the user).
  `Uninstall=1` + `ShowAddRemove=1` = uninstaller + Apps & features entry (settings in
  `%LOCALAPPDATA%\MSCC-NET9` are kept). Before changing any key, look it up in Actual Installer's
  help (`hh.exe -decompile` on its `Help.chm`), and test a fresh install, an install over it, and
  an uninstall.
- **Pi .deb from Windows:** build from a /tmp copy in WSL Debian, with CR stripped from text files
  (not from `.hex` / `.cyacd`).
