# cmd-117 -- Windows servers own their settings folder: \MSCC-NET9 becomes \MSCC-Avalonia\server

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Edit only** these server sources under `mscc-ui/windows-work-tree/`: `ms-sdr-MKII/source/main.c` and `version.h` (the prebuild bumps it), `SDRcore-recv/sources/main.c` and `extern.h`, `SDRcore-trans/sources/main.c` and `extern.h`. Add only `mscc-ui/Release/windows-avalonia/` (new folder, section 4). **Do not edit** `mscc-ui/Release/windows-wpf/` (WPF keeps its tracked binaries exactly as they are), the WPF client, `mscc-init`, any Avalonia source or script (including `deploy-to-working-folder.ps1`), `rpi/`, `Solidus/`, `installers/` (any), `linux/`, the Pi or Linux servers, or the Software Versions Addendum. **No new protocol commands.** Never commit bin/obj, `.tlog`, `.recipe`, `.iobj`, `.ipdb`, `.pdb`, scratch files, or `.mscc-coord/status/*`. Keep each file's existing line endings (`core.autocrlf=true`) and touch only the lines you change. Stew pushes.
>
> **Hardware and config safety (Shack is the radio PC).** **Do not run any server exe** (not `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, old or new). Do not click Connect, do not launch `MSCC.Avalonia.exe`, do not open any COM port or audio device. **Never touch `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.** **Never run `Initialize.bat`.** **The new servers must not be used for real until cmd-118 lands** (they read an empty `%LocalAppData%\MSCC-Avalonia\server` that only cmd-118's Avalonia seeding fills). They are built and committed here, nothing more.
>
> **Stop and report (do not work around):** MSBuild fails for a reason other than a plain compile error you can fix inside the files named above; the build wants to write into `mscc-ui/Release/windows-wpf/`; `git status` shows any change under `mscc-ui/Release/windows-wpf/`; the new exes still contain the text `MSCC-NET9`; the new exes import a DLL the old ones did not.
>
> **Time box.** One implementation pass, one build pass (three builds), one binary check. No test projects or scratch files in the repo. Temp build files live under `%TEMP%\mscc-117-build\` and are deleted at the end.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack at `f43772fc`, which contains cmd-116 (`8d6f2c3b`). If `git fetch` shows Shack behind origin, that is fine: do not pull; commit on the current HEAD and say so in the report. Follows cmd-116. Run scripts with `powershell -ExecutionPolicy Bypass -File ...`.

## Why

Stew's decision (2026-11-29): Windows Avalonia is fully standalone from WPF. Today all three Windows servers keep their inis, cal files and logs in `%LocalAppData%\MSCC-NET9`, the folder WPF uses. A fresh Avalonia PC must create only Avalonia folders. WPF is not Multus-supported going forward, so future server fixes are Avalonia-only and WPF keeps its existing tracked binaries.

## Findings (read-only, already checked)

- Each server has one function `My_getenv()` that ignores its argument, calls `SHGetKnownFolderPath(FOLDERID_LocalAppData)` and appends the literal `/MSCC-NET9`: `ms-sdr-MKII/source/main.c:204-222` (literal at 217), `SDRcore-recv/sources/main.c:79-97` (literal at 92), `SDRcore-trans/sources/main.c:420-438` (literal at 433). Every ini, cal file, log and `remote-*.ini` path goes through it. `factory\` is already found beside the exe, so it needs no change.
- No server creates that folder itself except one level inside `remote_phones.c:89` and `remote_mic.c:232` (`CreateDirectoryA(homedir)`), which fails if the parent is missing.
- `SDRcore-trans/sources/sdrcore-trans.c:256` has a dead copy that says `/MSCC-PW`. It is not in the vcxproj. Leave it.
- Cosmetic text: `SDRcore-recv/sources/main.c:279` and `SDRcore-trans/sources/main.c:708` say "(MSCC-NET9 folder)". The client does not parse these strings.
- Tracked outputs: `mscc-ui/Release/windows-wpf/` tracks the exes and the three DLLs (not pdb: `.gitignore` has `**/*.pdb`). The vcxproj files write to it by default. The `Release\` object folders next to the sources hold **tracked** `.tlog` files, so a normal build would dirty tracked files.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Folder | The literal in all three `My_getenv()` becomes `"/MSCC-Avalonia/server"`, so the folder is `%LocalAppData%\MSCC-Avalonia\server`. No marker file, no argument. |
| Env override | **None.** `MSCC_CONFIG_DIR` is not added: the servers cannot be run on Shack to use it, and it would add a second path to maintain. |
| Missing folder | `My_getenv()` creates the chain once per process: first `<LocalAppData>\MSCC-Avalonia`, then `...\server`, with `CreateDirectoryA`, ignoring `ERROR_ALREADY_EXISTS`. A static flag makes later calls skip it. Failure is silent (the existing file-open code already reports missing files). |
| mscc-init | **Skipped.** Avalonia will not ship it. Its source stays pointing at `MSCC-NET9`. |
| Versions | recv `VERSION_MINOR` 155 to **156**, trans 159 to **160**, by hand, with a new date comment in the existing style (`2026-11-29: settings folder is %LocalAppData%\MSCC-Avalonia\server`). ms-sdr: the prebuild script bumps `version.h` itself (3.214 to 3.215); commit that change. The Addendum is not touched (release step). |
| Output | The new exes go to `mscc-ui/Release/windows-avalonia/`, never `windows-wpf`. The vcxproj files are **not edited**: pass `/p:OutDir=` and `/p:IntDir=` on the command line (command-line values override the project). `IntDir` goes to `%TEMP%\mscc-117-build\` so no tracked `.tlog` changes. |
| Commit the binaries? | **Yes**, the three exes and the three DLLs, as `windows-wpf` does. Why: stew-HP and the other test PCs have no Visual Studio, and cmd-118 (deploy) and cmd-119 (installer) must stage servers from a clean checkout. About 1.6 MB. The copied `factory\` folder is **not** committed (it duplicates the repo's `factory\`). |
| Deploy | **Deferred to cmd-118.** `deploy-to-working-folder.ps1` is not touched. `C:\mscc-avalonia` keeps its current `MSCC-NET9` servers, so Stew's working folder keeps working until cmd-118 lands the new servers and the Avalonia seeding together. |
| Standing end step | **Skipped for this brief only** (publish + deploy): no Avalonia code changes, and the working folder must not change. |

## Do this

### 1. `My_getenv()` in the three servers

In each of the three `main.c` files:
- Replace `"/MSCC-NET9"` with `"/MSCC-Avalonia/server"` (one literal each).
- After the path is built and before `return G_l_path;`, add the one-time folder creation from the Decisions table. Write it as a small `static` helper `Ensure_config_dir()` in the same file (three copies, in the existing style). It builds the parent path by copying `G_l_path` up to the `/server` suffix, calls `CreateDirectoryA` for the parent, then for the full path.
- Do not change the function's signature, the buffer, or any caller.

### 2. Cosmetic messages

recv `main.c:279` and trans `main.c:708`: change "(MSCC-NET9 folder)" to "(MSCC-Avalonia server folder)". Nothing else in those strings.

### 3. Versions

recv and trans as in Decisions. Do not hand-edit ms-sdr `version.h`: let the prebuild do it once. If a build fails after the prebuild ran, the number is already bumped; keep it and rebuild (do not rewind it).

### 4. Build (PowerShell, from the repo root; no spaces in these paths, so do not quote the `/p:` values)

```
$msb  = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'
$wt   = (Resolve-Path 'mscc-ui\windows-work-tree').Path
$out  = (Join-Path (Resolve-Path 'mscc-ui').Path 'Release\windows-avalonia') + '\'
$tmp  = Join-Path $env:TEMP 'mscc-117-build'
New-Item -ItemType Directory -Force $out | Out-Null
& $msb "$wt\ms-sdr-MKII\ms-sdr.vcxproj"   /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\ms-sdr\ /m /v:minimal
& $msb "$wt\SDRcore-recv\SDRcore.vcxproj"  /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\recv\   /m /v:minimal
& $msb "$wt\SDRcore-trans\SDRcore.vcxproj" /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\trans\  /m /v:minimal
```

Build all three (version bumps and message fixes apply to all). Then delete `mscc-ui/Release/windows-avalonia/factory\` (ms-sdr's post-build copied it) and the `%TEMP%\mscc-117-build\` folder. Expect `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `pthreadVC2.dll`, `portaudio_x86.dll`, `libusb-1.0.dll` (plus ignored `.pdb` files) in `windows-avalonia`. Add a short `README.md` there: what the folder is, that these servers use `%LocalAppData%\MSCC-Avalonia\server`, that WPF must keep using `windows-wpf`, and that they are for Avalonia from cmd-118 on.

### 5. Verify (no exe is run)

- **Strings:** read each new exe's bytes. Each must contain `MSCC-Avalonia/server`. None may contain `MSCC-NET9` (case-insensitive). Report the counts.
- **Imports:** the import tables of the three new exes list the same DLLs as the old ones in `windows-wpf` (ms-sdr: `libusb-1.0`, `pthreadVC2`, KERNEL32, USER32, SHELL32, WS2_32; recv and trans: `portaudio_x86`, `pthreadVC2`, same system DLLs), and all are x86.
- **WPF untouched:** `git status --short mscc-ui/Release/windows-wpf` is empty, and `git diff --stat` shows no `.tlog` or `Release\` object file changed under the server trees.
- **Diff review:** `git diff` on the six source files shows only the literal, the helper and its call, the two messages, and the version lines.

### 6. Commit

Commit only, no push. `git add` the specific paths: the six source files, and `mscc-ui/Release/windows-avalonia/` (three exes, three DLLs, README only; check `git status` first). Message: `Windows servers: settings folder is %LocalAppData%\MSCC-Avalonia\server (recv 3.156, trans 3.160, ms-sdr 3.215)`.

## Report back to Stew

Commit hash; the three new version numbers; the string and import check results; the file list and sizes in `windows-avalonia`; confirmation that `windows-wpf`, `C:\mscc-net9`, `C:\mscc-avalonia`, `%LocalAppData%` and Initialize.bat were untouched, that no server exe, COM port or audio device was run or opened, and whether Shack was behind origin.

## Later (not in this cmd)

cmd-118: Avalonia reads and seeds `%LocalAppData%\MSCC-Avalonia\server`, drops every `C:\mscc-net9` fallback, ships its own `Start-MsccServers.bat`, copies these servers into `C:\mscc-avalonia`, and adds `Import-FromMsccNet9.ps1` so Stew's cal files carry over (copy, never move). cmd-119: the Actual Installer project. `mscc-init` stays on `MSCC-NET9` and is not shipped.

## Stew's check (printable; Shack; nothing is launched in this cmd)

- [ ] `git log -1` shows the cmd-117 Build commit; `git status` is clean.
- [ ] `git status --short mscc-ui/Release/windows-wpf` is empty (WPF binaries unchanged).
- [ ] `mscc-ui/Release/windows-avalonia/` holds three exes, three DLLs and a README, and no `factory` folder.
- [ ] Build's report shows `MSCC-Avalonia/server` in all three new exes and no `MSCC-NET9`.
- [ ] Versions: recv 3.156, trans 3.160, ms-sdr 3.215.
- [ ] `C:\mscc-avalonia` is unchanged and still starts as before (it still uses the old servers).
- [ ] Do **not** start the new servers yet. The live test (new settings folder, seeding, Connect, remote) is part of cmd-118.