# cmd-148 -- Restore MSCC-AV package files, docs pass, small cleanup

> **STOP -- read first.** This brief is for **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` (user `n8vet`, Windows PowerShell 5.1). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 7.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-148-report.md`.
> - **Scope is exactly the files named in steps 1, 2 and 3, plus the report.** No server code, no client code (`source/client/src/`), no protocol change, no firmware change, no version change. **No server rebuild is needed in this order:** nothing under `source/servers-windows/` changes, and the deploy script itself refuses a server exe that is not the MSCC-AV build.
> - **Shack is the radio PC. Never run a server or any MSCC exe: not `mscc-recv.exe`, `Mscc-trans.exe`, `ms-sdr-MKII.exe`, `MSCC-AV.exe`, `MSCC-Remote.exe`, not WPF. Never Connect.** Building, publishing and copying files are allowed. Running is not. Every check of an exe is a check of its bytes. Do not run any installer, `actinst.exe`, or Actual Installer. Do not run `install-mscc.sh` (it is a Linux script; step 2 only edits its text).
> - **MSCC-AV must be closed before the deploy (step 6).** Check with `Get-Process` (names `MSCC-AV`, `MSCC.Avalonia`, `MSCC-Remote`, `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`). If any is running, STOP and ask Stew to close it. Do not kill it.
> - **No new protocol commands. The app version stays 1.8.0.** The kit number is not changed: `kit=` in `source/client/kit-versions.md` stays `R12-02-0`. Kit-number text already in other files (`R12-02-0`, `R12-03-0`) is left as it is. Do not invent a kit number.
> - **Commit only.** No pull, merge, rebase, reset, clean, stash or push. No `gh`. No GitHub release. Stew pushes.
> - **Stage files by explicit path only:** `git add -- <path>` and `git rm -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Never commit** `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, kits, installers, debs, or any exe or dll that is not a removal in step 5. They are git-ignored. Do not force-add them. The two Visual C++ installers in `source/firmware/utilities/` are git-ignored and stay out of git.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or `source/client/Avalonia.aip.bak-2026-12-11-1706`.** Stew edits the `.aip` by hand in Actual Installer. Read it (read-only) only where step 0 and step 6 say so. The `.aip` edits this order needs are listed for Stew in the checklist at the end.
> - **Destructive git steps (discard, clean, reset, force) need Stew's OK first.** None is planned. The `git rm` lines in step 5 are normal commits that history keeps; they are the only deletions. If you need anything else, STOP.
> - **Never touch the real `%LocalAppData%`** (reading is fine). `C:\mscc-av` is written only by `deploy-to-working-folder.ps1` in step 6. Never write `C:\mscc-net9` (Ron's folder) or `C:\mscc-avalonia` (retired; read-only is fine). Never modify Ron's repo `w4mmp-ron/mscc-station`.
> - **IP rule, Stew's words:** "I don't mind 192.168 being visible but beyond that it needs to be masked." 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1 and 0.0.0.0 stay.
> - **Keep each file's line endings and encoding.** Check `git ls-files --eol <file>` before each edit and keep the working-tree ending (`w/lf` or `w/crlf`). In PowerShell edit text files only with `[System.IO.File]::ReadAllText` / `WriteAllText` and `New-Object System.Text.UTF8Encoding $false` (no BOM). Never use `Set-Content`, `Out-File` or `>` on a tracked file (PowerShell 5.1 changes the encoding). `git diff --stat` for each file must show only the lines you changed, never a whole-file rewrite. The git warning "LF will be replaced by CRLF" is normal. The rewritten `install-mscc.sh` is written with LF only.
> - **If the pre-check fails, an edit does not match its anchor, a script will not parse, a check fails, a script refuses, or a program is running from `C:\mscc-av`, STOP.** Write the exact message in the report. Do not work around it. A stop ends with a stop report written and committed (step 7, item 3).

## What this is, in plain words

Stew's MSCC-AV Windows installer is built from the folder `C:\mscc-av`, and that folder is filled by `deploy-to-working-folder.ps1`. Compared with the old `C:\mscc-avalonia` kit, four files that belong in the kit were left out by filters in that script. This order puts them back, does the docs pass from the 2026-12-03 leftovers list (`.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md`), and removes a few leftover files from git. Then it publishes and deploys, so `C:\mscc-av` matches the commit and Stew can compile the installer.

**Measured on Shack on 2026-12-13 (read-only), `C:\mscc-av` against the old `C:\mscc-avalonia`.** `C:\mscc-av` has 313 files, 190,889,782 bytes. The old folder has 331 files, 163,476,809 bytes. Every name that is in the old folder and not in the new one, and what to do about it:

| Old-folder file | Verdict | Why |
|---|---|---|
| `utilities\vc_redist.x86.exe` (13,767,776) and `utilities\vcredist_x86.exe` (8,993,744) | **Restore** | `deploy-to-working-folder.ps1` function `Test-ForbiddenPayloadName` (lines 529-534; the two `vcredist` / `vc_redist` lines are 530 and 531) skips all four VC++ installers. `stage-mscc-av-installer.ps1` `Test-ForbiddenName` (lines 76-79) does the same. cmd-119b removed them on purpose because the servers carry `msvcr100.dll` and `vcruntime140.dll` next to them. Stew decided on 2026-12-13 to ship them again. Only the two **x86** installers come back (the three servers are 32-bit). The two **x64** installers stay out: the 64-bit client needs no VC++ installer and the old kit never had them. |
| `Black Pill Firmware\stm32-bootloader-flash.ps1` (3,861 in the repo) | **Restore** | Same function, line 532: `if ($name -like "*.ps1" ...)` skips every `.ps1` (the cmd-119b "no scripts" rule). The package already ships `stm32-bootloader-flash.cmd`, and that `.cmd` runs this `.ps1` (`powershell.exe ... -File "%~dp0stm32-bootloader-flash.ps1"`). Today the `.cmd` fails because its `.ps1` is missing. The stage script has the same rule at `Test-ForbiddenName` line 73 and a `*.ps1` audit at lines 376-378. |
| `factory\README.md` (2,784) | **Restore, after Part 2 rewrites it** | Deploy line 518 (`if ($rel -eq "README.md") { return }` in the factory loop) skips it. Stage skips it at lines 340-343, audits against it at lines 379-381, and `Test-ForbiddenName` line 73 (`README.md`) blocks it. cmd-119b skipped it because it named `C:\mscc-net9` and `MSCC-NET9`. Step 2 item D8 rewrites it for MSCC-AV first, then it ships. |
| `Black Pill Firmware\BlackPill-25MHz-3.16-app.bin`, `3.16-boot-app.bin`, `3.17-app.bin`, `3.17-boot-app.bin` | **Do not restore** | Old versions. The repo and `C:\mscc-av` have the current `BlackPill-25MHz-3.29-app.bin` and `3.29-boot-app.bin` (plus `bootload-PA8.bin`, `dfu-util.exe`, `libusb-1.0.dll`, the `stm32-app-flash` files and `stm32-bootloader-flash.cmd`). The `Black Pill Firmware` folder is **not** missing; only the `.ps1` is. |
| `Keyer Firmware\Keyer-MCU-app-20261112.hex` and `Keyer-MCU-full-20261112.hex` | **Do not restore** | Old versions. `kit-versions.md` and both scripts name the `20261126` hex files, and `C:\mscc-av` has them. |
| `PSoC Firmware\<product>\.gitkeep` (eight 5-byte placeholders) | **Do not restore** | They only held the folders open in an older copy. All eight product folders exist in `C:\mscc-av` and each holds its `.hex` and `.cyacd`. No empty folder is missing. |
| `MSCC.Avalonia.deps.json`, `.dll`, `.exe`, `.runtimeconfig.json` | **Do not restore** | Renamed to `MSCC-AV.*` (present). |
| `power.ini`, `power_cal-restore-NEW-HP.ini` in the folder root | **Do not restore** | Stew's per-PC calibration files. The scripts protect against shipping them (`$protectedFiles` in deploy, `Test-RootOnlyForbidden` in stage). They are not part of a kit. |

**Kept excluded (correct):** every `*.pdb`, the two x64 VC++ installers, `README.md` files inside the Black Pill, utilities and init-files payload folders (the Black Pill `README.md` was never in the old kit), the stale WPF and Remote-Phones names in `$explicitNames`, `Uninstall.*`, `mscc-init.exe`, `Initialize.bat`.

**Expected result of this order in `C:\mscc-av`:** 317 files (313 + 4). Size: 190,889,782 + 13,767,776 + 8,993,744 + 3,861 + the size of the rewritten `factory\README.md` bytes. Stew's installer was 118 MB with MSCC-Remote; the two runtimes add about 21.7 MB, so it becomes about **139 MB**.

## Step 0 -- Pre-check (read-only)

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit, or this order's own later commits on a resume.** On a fresh start `git log -1 --format=%s` prints exactly `cmd-148: brief - restore MSCC-AV package files, docs pass, cleanup` and `git rev-parse HEAD~1` starts with `0e1505f` (Apache 2.0 LICENSE and NOTICE). **On a resume only:** the newest entries of `git log --format=%s -6` are, newest first, an optional `cmd-148: report` or `cmd-148: stop report`; then, each optional and in this order, `cmd-148: remove leftover binaries and copies`, `cmd-148: docs pass - MSCC-AV names, current versions, meter setup, Apache 2.0 line`, `cmd-148: restore VC++ x86 runtimes, Black Pill bootloader script and factory README in the MSCC-AV Windows package`; then the brief subject above; and the commit after the brief starts with `0e1505f`. Record `git log --oneline -6` in the report. `git status -sb` shows `## main...origin/main` with `[ahead N]` for local commits only and never `behind`. If it says `behind`, STOP (do not pull; tell Stew).
3. **`git status --short` on a fresh start lists nothing, or only these two lines, either or both:** ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706` (they are Stew's; on 2026-12-13 neither shows). Anything else means STOP. On a resume it also lists only files this order already edited.
4. These exist: `source/client/build/deploy-to-working-folder.ps1`, `source/client/build/stage-mscc-av-installer.ps1`, `source/firmware/utilities/vc_redist.x86.exe` (13,767,776 bytes), `source/firmware/utilities/vcredist_x86.exe` (8,993,744 bytes), `source/firmware/programmers/windows/stm32-flash/stm32-bootloader-flash.ps1`, `factory/README.md`, and in `source/servers-windows/output/` the files `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`. The two `vc_redist.x86.exe` / `vcredist_x86.exe` files are git-ignored on purpose; they exist on Shack only. STOP if either is missing or its size differs.
5. Nothing is running: `Get-Process MSCC-AV,MSCC.Avalonia,MSCC-Remote,ms-sdr-MKII,mscc-recv,Mscc-trans -ErrorAction SilentlyContinue` prints nothing. STOP if it prints a process.
6. Record, for the report: file count and total bytes of `C:\mscc-av` (`Get-ChildItem C:\mscc-av -Recurse -File -Force | Measure-Object Length -Sum`; 2026-12-13: 313 files, 190,889,782 bytes); SHA256 of `C:\mscc-av\MSCC-AV.exe`, `MSCC-Remote.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`; that none of the four restored files (the two `utilities\*86.exe`, `Black Pill Firmware\stm32-bootloader-flash.ps1`, `factory\README.md`) exists yet in `C:\mscc-av` on a fresh start; size and last-write time of `C:\mscc-net9\MSCC-Remote.exe` (it stays untouched); the `SourceDir`, `SourceDirFiles`, `SourceDirSize` and `SetupFileName` lines of `source\client\Avalonia.aip` (read-only: `Select-String -Path source\client\Avalonia.aip -Pattern '^(SourceDir|SourceDirFiles|SourceDirSize|SetupFileName)='`; on 2026-12-13 the file in this checkout says `SourceDir=C:\mscc-avalonia`, `SourceDirFiles=331`, `SetupFileName=mscc-avalonia-R12-03-0-install`).

## Step 1 -- Part 1: put the four files back (two scripts)

Edit by string replacement; each anchor must match exactly once. Line numbers are from 2026-12-13 and are only a guide.

### 1A. `source/client/build/deploy-to-working-folder.ps1` (working tree LF)

1. **Header.** After the line `# MSCC-Remote.exe and mscc-remote.ico are copied from publish\win-x64-remote (-RemoteSource).` add the line:
   `# The kit also ships utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.`
2. **Factory README (line 518).** In the `Get-ChildItem -LiteralPath $factoryRoot -Recurse -File -Force` loop, delete the line `    if ($rel -eq "README.md") { return }`. The loop then copies every file under `factory`.
3. **Filter (lines 529-534).** In `function Test-ForbiddenPayloadName` replace these three lines:
```
    if ($name -eq "vcredist_x86.exe" -or $name -eq "vcredist_x64.exe") { return $true }
    if ($name -eq "vc_redist.x86.exe" -or $name -eq "vc_redist.x64.exe") { return $true }
    if ($name -like "*.ps1" -or $name -like "*.pdb" -or $name -eq "README.md") { return $true }
```
   with:
```
    if ($name -eq "vcredist_x64.exe" -or $name -eq "vc_redist.x64.exe") { return $true }
    if ($name -like "*.ps1" -and $name -ne "stm32-bootloader-flash.ps1") { return $true }
    if ($name -like "*.pdb" -or $name -eq "README.md") { return $true }
```
   The two x64 installers, every other `.ps1`, every `.pdb` and every payload `README.md` stay excluded. Leave the cleanup lines `Add-Removal (Join-Path $targetFull "utilities\vcredist_x64.exe")` and `"utilities\vc_redist.x64.exe"` (lines 446-447) as they are.
4. **Source check.** The two x86 installers are not in git, so the script must refuse when they are missing. Immediately before the line `$kitMap = Read-KitMap $kitPath` insert:
```
foreach ($name in @("vc_redist.x86.exe", "vcredist_x86.exe")) {
    if (-not (Test-Path -LiteralPath (Join-Path $utilitiesSrc $name))) {
        throw "Refusing: $name is missing from $utilitiesSrc. It is not in git. Copy it from the old kit (see docs\NOT-IN-GIT-COPY-LIST.md)."
    }
}
```
5. **PathCheck.** After the line `    foreach ($name in $hostNames) { Show-Path ("host:" + $name) (Join-Path $hostDir $name) $true }` add:
```
    foreach ($name in @("vc_redist.x86.exe", "vcredist_x86.exe")) { Show-Path ("utility:" + $name) (Join-Path $utilitiesSrc $name) $true }
    Show-Path "blackpill-script" (Join-Path $blackPillTools "stm32-bootloader-flash.ps1") $true
```

Expected `git diff --stat` for this file: about 12 insertions, 3 deletions.

### 1B. `source/client/build/stage-mscc-av-installer.ps1` (working tree LF)

Stew's installer reads `C:\mscc-av`, not the stage folder, so this script is not used for the installer today. It gets the same rules so the two scripts agree. Seven edits:

1. `Test-ForbiddenName` line 73: replace `    if ($name -like "*.ps1" -or $name -eq "README.md") { return $true }` with the two lines `    if ($name -like "*.ps1" -and $name -ne "stm32-bootloader-flash.ps1") { return $true }` and `    if ($name -eq "README.md") { return $true }`.
2. Delete line 76 (`if ($name -eq "vcredist_x86.exe") { return $true }`) and line 78 (`if ($name -eq "vc_redist.x86.exe") { return $true }`). Lines 77 and 79 (the x64 names) stay.
3. `Add-Planned`: the loop `foreach ($part in $parts) {` ... `}` (lines 318-323) becomes conditional. Wrap it as `    if ($rel -ne "factory\README.md") {`, then the existing loop unchanged and indented one more level, then `    }`. The rest of `Add-Planned` is unchanged.
4. `Add-Tree`: delete the whole `if ($destRel -eq "factory" -and $_.Name -eq "README.md" -and $rel -eq "README.md") { ... return }` block (lines 340-343, four lines).
5. Audit loop (lines 375-392): change line 376 `if ($rel -like "*.ps1") {` to `if ($rel -like "*.ps1" -and $rel -ne "Black Pill Firmware\stm32-bootloader-flash.ps1") {`. Delete lines 379-381 (the `if ($rel -eq "factory\README.md") { throw ... }` block). Change line 383 `if (Test-ForbiddenName $leaf) {` to `if ($rel -ne "factory\README.md" -and (Test-ForbiddenName $leaf)) {`.
6. Final staged scan (lines 433-441): change `if (Test-ForbiddenName $_.Name) {` to `if ($rel -ne "factory\README.md" -and (Test-ForbiddenName $_.Name)) {`. (The variable `$rel` is set on the line above it.)
7. Header: after the line `# -AllowPreRenameServers continues when a server exe still has the old folder string.` add `# The stage includes utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.`

Then parse both scripts without running them; each must print `errors=0`:
```powershell
foreach ($f in 'source\client\build\deploy-to-working-folder.ps1','source\client\build\stage-mscc-av-installer.ps1') { $e = $null; [void][System.Management.Automation.Language.Parser]::ParseFile((Resolve-Path $f).Path, [ref]$null, [ref]$e); "$f errors=$($e.Count)" }
```

### 1C. Two README notes

- `source/client/build/README.md`: add one paragraph before the line that starts `The version table comes from` (the same place as the cmd-147 paragraph): "The Windows kit also ships the two Visual C++ x86 runtime installers (`utilities\vc_redist.x86.exe` and `utilities\vcredist_x86.exe`, git-ignored, kept on Shack only), the Black Pill bootloader script `stm32-bootloader-flash.ps1` and `factory\README.md`. The x64 runtime installers and all other scripts stay out." followed by a blank line.
- `source/client/installer/README.md`: in "What it ships" add one bullet that names the same four files.

## Step 2 -- Part 2: docs pass

Rules for every item: the product name is **MSCC-AV** (not Avalonia) in text a person reads. **Internal names stay:** `MSCC.Avalonia` (project, folder, namespace), `Avalonia.aip` (the installer project file), the Debian package names `mscc-avalonia` (the rename comes with a later kit; the existing text "renamed mscc-av from the next kit" stays), `mscc-avalonia.ini` (old shared settings file; the name stays), and `C:\mscc-avalonia` where the text says it is the retired folder. Versions come from `source/client/kit-versions.md` and the `version.h` files, never from memory. The app version stays 1.8.0. Kit numbers already in a file stay as they are. Do not touch `archive/`, `.mscc-coord/` command briefs and reports (only the two `.mscc-coord` files named in D18), `docs/NOT-IN-GIT-COPY-LIST.md` (a dated inventory), the `source/servers-rpi/CLAUDE*.md` history files, and the remote-audio and keyer-memory developer notes.

**Meter setup text, used in D1, D2, D3 and D5.** Exactly these three points:
- On the meter, set the UDP target to the network broadcast address (for example 192.168.1.255) or to the host that runs the servers, port 6999.
- The client has no meter settings box. The server accepts any meter when no IP is set (`SWR_METER_IP` empty), and picks the HF or LF meter by band and radio.
- When building meter firmware in the Arduino IDE, pin **LVGL 9.4.0** and **ESP32 core 3.3.12**. LVGL 9.6.0 moves `dsc` to the first field of `lv_font_t` and breaks the designated initializer in `montserrat_64_swr.h`. The trees already ship `lv_conf.h` for v9.4.0 (`swr-meter/HF/HF_SWR_R4_3/lv_conf.h` and `swr-meter/LF/LF_SWR_R4_3/lv_conf.h`).

- **D1** `swr-meter/README.md`: the HF source becomes `HF/HF_SWR_R4_3/` (R4.3) with image `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin`; the LF source becomes `LF/LF_SWR_R4_3/` (R4.3) with image `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`. Remove "Ron's R4.2" and "Stew's R4.1, behind HF". Add a section "Setup" with the three points above.
- **D2** `swr-meter/HF/README.md`: open `HF_SWR_R4_3/`; image `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin`; add the Arduino pin line (third point).
- **D3** `swr-meter/LF/README.md`: open `LF_SWR_R4_3/`; image `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`; add the Arduino pin line.
- **D4** `releases/swr-meter-lf/README.md`: current file `LF_SWR_R4_3.ino.bin` (R4.3), dated with the file's own date (`(Get-Item releases\swr-meter-lf\LF_SWR_R4_3.ino.bin).LastWriteTime`; 2026-12-03 on 2026-12-13); source `swr-meter/LF/LF_SWR_R4_3/`. `releases/swr-meter-hf/README.md` is already correct; leave it.
- **D5** `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`: rewrite the "Context" paragraph, the "Optional: keep GUI <-> meter direct" line, the "Meter setup:" lines at the end of "Implementation", and the "Bottom line", so they say what is true now: the meter sends UDP JSON to port 6999; ms-sdr ingests it; the client has no meter box and shows the readings that arrive through the existing 0x0B / 0x0C / 0x0D opcodes; and the three setup points above. Keep the opcode tables, the JSON field table and the `mscc.ini` key list. Fix the `SWR_METER_TO_GUI` line to say "default 1, 0 = log only". Add no new opcode and no new key.
- **D6** Repo-root `CLAUDE.md` (layout table row for `swr-meter/`), `AGENTS.md` (line 17) and `README.md` (folder-map row for `swr-meter/`): `HF/HF_SWR_R4_2` becomes `HF/HF_SWR_R4_3` and `LF/LF_SWR_R4_1` becomes `LF/LF_SWR_R4_3`. Nothing else in those three files changes in this item.

**D7 Software versions addendum.** `docs/manuals/MSCC-Software-Versions-Addendum.md` (working tree CRLF). Make it match `kit-versions.md` and the `version.h` files:
- Title block: `**Release R12-01-1** · 2026-12-01` becomes `**Kit <kit>** · <today, yyyy-MM-dd>`, where `<kit>` is the `kit=` value read from `kit-versions.md` (`R12-02-0` today). The downloads sentence points at `https://github.com/N8VET/multus-mscc/releases`, and the parenthesis about Ron's Windows change log is deleted.
- Installers table: Windows `mscc-av-<kit>-install.exe` → `C:\mscc-av` (write the `<kit>` value, not a new number). Raspberry Pi: `mscc_1.0.116_arm64.deb` and `mscc-avalonia_1.8.0-3_arm64.deb`. Add an Ubuntu row: `mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.8.0-3_amd64.deb`. Delete the Pi Zero 2 W row (that platform is Ron's and is not in this repo's kit). Delete the line "Ubuntu packages: not in this release ...".
- Programs table: MSCC client = `MSCC-AV 1.8.0` in the Windows, Raspberry Pi and Ubuntu columns. ms-sdr: Windows **3.221**, Pi **3.227**, Ubuntu **3.217**. recv: Windows **3.161**, Pi **3.160**, Ubuntu **3.158**. trans: Windows **3.168**, Pi **3.167**, Ubuntu **3.164**. (Source of truth: the `windows-servers=`, `pi-servers=` and `ubuntu-servers=` lines of `kit-versions.md`. If a number there differs from this list at run time, `kit-versions.md` wins and the report says so.)
- The paragraph that starts `Windows servers 3.219 / 3.158 / 3.162:` is rewritten for the current numbers (`3.221 / 3.161 / 3.168`). Delete the two WPF sentences (`WPF 12.1.1: ...` and `12.1.0: TX BW remembered.`) and the words "Details: Windows change log." Put in their place: "MSCC-AV 1.8.0 has no SWR meter settings box (the server reads the meter; see `swr-meter/README.md`)." Keep the sentence about the Pi features only if it names no number you cannot read from the source; delete any sentence that does.
- The Pi paragraph (`Pi ms-sdr 3.227:` ...) stays; it is current.
- "Files:" lines: `C:\mscc-net9\PSoC Firmware\` and `Black Pill Firmware\` become `C:\mscc-av\PSoC Firmware\` and `Black Pill Firmware\`; `C:\mscc-net9\Keyer Firmware\` becomes `C:\mscc-av\Keyer Firmware\`.
- The radio firmware table and the keyer rows already match `kit-versions.md` (PSoC 1.237 / 2.156 / 3.246 / 4.247 / 5.154 / 6.237 / 7.247 / 8.246, keyer `20261126`, Black Pill 3.29); leave them.
- Rebuild the PDF only if both are present: `python -c "import markdown"` succeeds, and `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` or `C:\Program Files\Microsoft\Edge\Application\msedge.exe` exists. Then run `python docs\manuals\make-addendum-pdf.py` from the repo root and stage `docs/manuals/MSCC-Software-Versions-Addendum.pdf` with the `.md`. Otherwise install nothing: leave the `.pdf` unstaged and unchanged and write in the report "addendum PDF not rebuilt: <missing item>" (Stew rebuilds it).

**D8 Factory README.** `factory/README.md` (working tree CRLF). Replace every `%LocalAppData%\MSCC-NET9\` (3 places) with `%LocalAppData%\MSCC-AV\server\`, so the cache path reads `%LocalAppData%\MSCC-AV\server\cal\<line>\` (the server keeps `cal\` under its live folder; source `source/servers-windows/ms-sdr-MKII/source/factory_seed.c` line 153 and `main.c` line 246). Replace `C:\mscc-net9\factory\…` with `C:\mscc-av\factory\…`. Replace `(WPF and Avalonia)` with `(MSCC-AV)`. Nothing else changes. Afterwards `Select-String -Path factory\README.md -Pattern 'NET9|mscc-net9|WPF|Avalonia'` prints nothing. This file ships in the Windows kit (step 1), so do D8 before the deploy.

**D9 `releases/windows-mscc-av/README.md`.** Rewrite so it reads as follows (the file and folder names are in single backticks, as in the other READMEs):
```
# windows-mscc-av

Stew's current MSCC-AV Windows installer goes here. Only the current kit stays in this folder. The installer is not committed.

Current file: `mscc-av-<kit>-install.exe` (the kit number is decided at release; the kit list is `source/client/kit-versions.md`). Earlier kits in this folder are named `mscc-avalonia-R12-0x-0-install.exe`.

Older kits are moved to `releases/_old/`, not deleted.

## What the installer puts in C:\mscc-av

- `MSCC-AV.exe`: the client (app version 1.8.0).
- `MSCC-Remote.exe`: a window that starts and stops the three Windows servers. `Start-MsccServers.bat` does the same from a command line.
- The Windows servers `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe` and their DLLs. The two Visual C++ DLLs the servers need (`msvcr100.dll`, `vcruntime140.dll`) sit next to them, so a PC runs them without installing anything.
- `utilities\`: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll` and the two Visual C++ x86 runtime installers `vc_redist.x86.exe` and `vcredist_x86.exe` (for a PC that needs the full runtime).
- `PSoC Firmware\`, `Keyer Firmware\`, `Black Pill Firmware\`: the radio, keyer and Black Pill firmware with their flash tools.
- `factory\`: the factory calibration tables (`README.md` explains them).
- `init-files\`: default server settings.

Settings and calibration are stored in `%LocalAppData%\MSCC-AV\`. The installer does not touch them.
```

**D10** `releases/windows-legacy-wpf/INSTALL.md` line 7: the link text and target `windows-avalonia` become `windows-mscc-av`, and the words "Windows Avalonia:" become "Windows MSCC-AV:" (the old link target does not exist).

**D11** `docs/manuals/README.md` "Installing" table: rename the existing Windows row to "Windows install guide (legacy WPF kit)" and add above it a row "Windows install guide (MSCC-AV)" that links `../../releases/windows-mscc-av/README.md` with the same "you are installing or updating MSCC on Windows" wording.

**D12 Linux `mscc.ini`.** `source/servers-linux/init-files/mscc.ini` (working tree CRLF) lines 11-12 become:
```
# SWR_METER_TO_GUI=0;         # log-only: readings are not sent to the client (the default is 1: the client gets 0x0B/0x0C/0x0D)
# SWR_METER_TO_GUI=1;         # the default: push 0x0B/0x0C/0x0D to the client
```
(Source: `source/servers-linux/ms-sdr/source/swr_wifi_meter.c` line 1008, "default 1 ... 3.227".) Lines 8-10 and 13-15 stay. The package build copies this file (`source/servers-linux/packaging/mscc/build-deb.sh` line 28 `INIT_SRC` and line 370 `cp -a "$INIT_SRC/."`) and first deletes the package's own `init-files` folder (line 84), so the 7-line stub `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/init-files/mscc.ini` is never shipped. Read `build-deb.sh` lines 80-90 and 365-372 now; if they do not say that, STOP. Otherwise the stub is removed in step 5 (item 2), not now.

**D13 Ubuntu install script.** Rewrite `releases/ubuntu-amd64/install-mscc.sh` (LF line endings, same file name) so it matches `INSTALL.md`: it installs the servers `.deb` and the client `.deb` from the folder, through a world-readable temp copy that avoids the `_apt` notice. Exact content:
```bash
#!/bin/bash
# Install the Ubuntu kit from this folder: the servers package (mscc_*_amd64.deb)
# and the MSCC-AV client package (mscc-avalonia_*_amd64.deb; the package name
# becomes mscc-av in a later kit). INSTALL.md describes the same two apt lines.
#
# apt's _apt user cannot read files under a typical $HOME, so this script copies
# the .deb files to a world-readable temp folder first. That avoids the notice
#   "Download is performed unsandboxed as root as file ... couldn't be accessed by user '_apt'".
#
# Usage (from this folder, as your normal user, not root):
#   chmod +x install-mscc.sh
#   ./install-mscc.sh                 # install both packages
#   ./install-mscc.sh --reinstall     # same versions again: run the post-install step again
#   ./install-mscc.sh --servers-only  # skip the client package
#
set -euo pipefail

REINSTALL=0
SERVERS_ONLY=0
for a in "$@"; do
  case "$a" in
    --reinstall|-r) REINSTALL=1 ;;
    --servers-only) SERVERS_ONLY=1 ;;
    -h|--help) echo "Usage: $0 [--reinstall] [--servers-only]" >&2; exit 0 ;;
    *) echo "ERROR: unknown argument: $a" >&2; exit 1 ;;
  esac
done

if [[ "$(id -u)" -eq 0 ]]; then
  echo "ERROR: run as your normal user (not root). The script uses sudo." >&2
  exit 1
fi

newest() {
  ls -1 $1 2>/dev/null | sort -V | tail -1 || true
}

SERVERS_DEB="$(newest 'mscc_*_amd64.deb')"
CLIENT_DEB="$(newest 'mscc-avalonia_*_amd64.deb')"
if [[ -z "$SERVERS_DEB" ]]; then
  echo "ERROR: no mscc_*_amd64.deb in $(pwd). Run this script from the kit folder." >&2
  exit 1
fi
if [[ "$SERVERS_ONLY" -eq 0 && -z "$CLIENT_DEB" ]]; then
  echo "ERROR: no mscc-avalonia_*_amd64.deb in $(pwd). Use --servers-only to skip the client." >&2
  exit 1
fi

STAGING="$(mktemp -d /tmp/mscc-apt-install-XXXXXX)"
cleanup() { rm -rf "$STAGING"; }
trap cleanup EXIT
chmod 755 "$STAGING"

FILES=("$STAGING/$(basename "$SERVERS_DEB")")
cp -f "$SERVERS_DEB" "${FILES[0]}"
if [[ "$SERVERS_ONLY" -eq 0 ]]; then
  FILES+=("$STAGING/$(basename "$CLIENT_DEB")")
  cp -f "$CLIENT_DEB" "${FILES[1]}"
fi
chmod 644 "${FILES[@]}"

echo "mscc kit installer"
echo "  servers: $SERVERS_DEB"
if [[ "$SERVERS_ONLY" -eq 0 ]]; then echo "  client:  $CLIENT_DEB"; fi
echo "  reinstall: $REINSTALL"
echo

sudo apt update
if [[ "$REINSTALL" -eq 1 ]]; then
  sudo apt install --reinstall -y "${FILES[@]}"
else
  sudo apt install -y "${FILES[@]}"
fi

echo
echo "Install finished. Next steps (in order):"
echo "  1. Log out and back in (or reboot): this enables the groups and the virtual digi audio service."
echo "  2. Run MSCC Init: digi speaker = VirtualA, digi mic = VirtualB.monitor."
echo "  3. mscc start"
echo "  4. Start MSCC-AV and Connect to 127.0.0.1 port 8888."
```
Check the file is LF only (`[System.IO.File]::ReadAllBytes` contains no byte 13). If `bash` is on the PATH (Git for Windows), run `bash -n releases/ubuntu-amd64/install-mscc.sh` (syntax check only; it must print nothing). Never execute the script. Then edit `releases/ubuntu-amd64/INSTALL.md` section "2. Packages": replace the paragraph that starts `Prefer these two lines.` with "Run `./install-mscc.sh` from this folder (as your normal user), or use these two lines:" and keep the two `apt install` lines. Edit `releases/ubuntu-amd64/README.md`: its last sentence becomes "`INSTALL.md`, `CHANGELOG.md`, and `install-mscc.sh` (installs both packages) are the install notes for this kit." (keep the rest of the line about older kits).

**D14 Stale Ubuntu version numbers.** `INSTALL-UBUNTU.md` lines 10 and 127, and `source/servers-linux/README.md` line 39: `mscc_1.0.102_amd64.deb` becomes `mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` becomes `mscc-avalonia_1.8.0-3_amd64.deb` (the file names in `releases/ubuntu-amd64/INSTALL.md`).

**D15 `releases/R12-03-0-NOTES.md`** (working tree LF). Product name and Windows path only: "Avalonia client" / "The Avalonia program version" / "The Avalonia client still reports" / "The Avalonia FM button" become "MSCC-AV client" / "The MSCC-AV program version" / "The MSCC-AV client still reports" / "The MSCC-AV FM button". The Windows installer name `mscc-avalonia-R12-03-0-install.exe` (lines 25, 32, 42) becomes `mscc-av-R12-03-0-install.exe`, and the install folder `C:\mscc-avalonia` (line 42) becomes `C:\mscc-av`. The package names `mscc-avalonia` (lines 11, 15, 25, 33, 34, 46, 51) and the kit number R12-03-0 stay.

**D16 Client developer docs.** `source/client/README.md` line 87: the heading `# Avalonia-Migration — Linux MSCC UI (Stew's notes)` becomes `# MSCC-AV on Linux (Stew's notes)`. `source/client/TESTING.md`: each of the three paths `C:\Users\n8vet\OneDrive\Documents\MSCC-Grok-Build\Avalonia Migration` (lines 49, 114, 177) becomes `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client`; keep the rest of each command as it is. `source/servers-windows/README.md` line 5: "Avalonia is `source/client/`." becomes "MSCC-AV is `source/client/`.".

**D17 README license line.** `README.md` has no license section. After the line that starts `Older root notes are parked in` add a blank line and: "Licensed under Apache 2.0, see [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE)." (Both files are at the repo root since commit `0e1505f`.) The `swr-meter/` row edit for `README.md` is in D6.

**D18 Coordination docs.** `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`: lines 84-85 (SWR meters table) become HF `swr-meter/HF/HF_SWR_R4_3/` → `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin` and LF `swr-meter/LF/LF_SWR_R4_3/` → `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`. Line 46 becomes: "`kit-versions.md` records Ubuntu servers as `mscc 1.0.117` and `mscc-avalonia 1.8.0-3` (renamed mscc-av from the next kit)." Line 60 becomes: "`kit-versions.md` records Pi servers as `mscc 1.0.116` and `mscc-avalonia 1.8.0-3`. Stew owns this tree. PSoC and Keil builds stay on Shack." `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md`: tick (`- [x]`) the items this order finishes: the seven meter files, the addendum, the empty LF R4.1 folder, the `mscc.ini` comment and stub, the Ubuntu install script, `releases/windows-mscc-av/README.md`, the two WHERE-THINGS-LIVE wrong lines, and the "Untrack committed binaries" items that step 5 removes (`stew.zip` and the two `libs - Copy` folders). Leave every other item as it is.

**After D1-D18**, run and record in the report: `git grep -n -i "MSCC-NET9\|mscc-net9" -- factory/README.md releases/windows-mscc-av/README.md releases/ubuntu-amd64` prints nothing; `git grep -n "HF_SWR_R4_2\|LF_SWR_R4_1" -- swr-meter README.md CLAUDE.md AGENTS.md releases` prints nothing; `git grep -n "3\.219\|3\.215" -- docs/manuals/MSCC-Software-Versions-Addendum.md` prints nothing.

## Step 3 -- Part 3: small cleanup (checks and the untracked folder now; the `git rm` lines run in step 5)

History keeps every removed file, and the `pre-squash-backup` branch stays untouched.

1. Check nothing builds from the files to be removed: `git grep -n -i "libs - Copy\|stew\.zip" -- . ":(exclude).mscc-coord"` prints nothing, else STOP.
2. Files to remove in step 5 (`git rm`):
   - `source/servers-windows/ms-sdr-MKII/source/stew.zip` (15,744 bytes: an old zip of USB sources; the same sources are in `source/firmware/radio-psoc/*/usbvend.c` and `source/servers-linux/ms-sdr/source/usbcmd.c`).
   - The two duplicate library folders `source/servers-windows/SDRcore-recv/libs - Copy` and `source/servers-windows/SDRcore-trans/libs - Copy` (8 files each, 16 in all; every file is also in the neighbouring `libs` folder, the `libs` copy of `portaudio_x86.lib` is the newer one at 15,416 bytes against 12,112, and nothing builds from `libs - Copy`). The `libs` folders (`libs/portaudio_x86.dll`, `libs/pthreadVC2.dll` and the rest) stay tracked: the servers build from them.
3. The empty folder `swr-meter/LF/LF_SWR_R4_1` is untracked (git has no empty folders). Check it holds nothing (`(Get-ChildItem -LiteralPath swr-meter\LF\LF_SWR_R4_1 -Force | Measure-Object).Count` is `0`), then `Remove-Item -LiteralPath swr-meter\LF\LF_SWR_R4_1` (no `-Recurse`). Do not touch `swr-meter/LF/LF_SWR_R4_3`. STOP if the folder holds anything.
4. **Scan for other tracked leftovers: list only, remove nothing.** Run `git ls-files` and report, grouped: files named `* - Copy.*` (for example `source/firmware/keyer/main - Copy.c` and the `... - Copy.c` files in `servers-linux`, `servers-rpi` and `servers-windows`); `*.bak` and `*.bak-*` files (including `.mscc-coord/COMMANDS.yaml.bak-20260921-101428`, 2,234,533 bytes); `init.tar` files (`source/servers-linux/ms-sdr/init/`, `source/servers-rpi/ms-sdr-linux/init/`, `source/servers-windows/ms-sdr-MKII/init/`, 92,160 bytes each); the Windows DLLs inside Linux, Pi and archive trees (`source/servers-linux/mscc-init/libs/pthreadVC2.dll`, `source/servers-linux/trans/libs/portaudio_x86.dll`, `source/servers-linux/trans/libs/pthreadVC2.dll`, `source/servers-rpi/mscc-init-linux/libs/pthreadVC2.dll`, `archive/wpf/windows-work-tree/mscc-mscc/mscc-initialize/original/mscc-init/libs/pthreadVC2.dll`); any tracked `bin/`, `obj/`, `publish/` or `output/` path. **Left tracked on purpose, never listed as leftovers:** `source/firmware/programmers/**` (flash tools and `proficio-flash-tools_1.0.5_all.deb`), `source/firmware/utilities/bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`, `source/firmware/black-pill/*.bin`, `releases/swr-meter-*/*.ino.bin`, `tools/scripts/Windows/libusb-1.0.dll`, the live `libs/` DLLs of the Windows servers, `source/client/Avalonia.aip`, `archive/wpf/installer/windows/MSCC.aip`. These lists go in the report under "Ask Stew"; a later order decides.

## Step 4 -- Static audit (read-only; nothing is run)

1. `git status --short` lists exactly: the step 1 files (`source/client/build/deploy-to-working-folder.ps1`, `stage-mscc-av-installer.ps1`, `source/client/build/README.md`, `source/client/installer/README.md`), the step 2 files D1-D18 (the PDF only if rebuilt, and `install-mscc.sh`), plus optionally the two `Avalonia.aip` lines. Nothing is deleted yet except the untracked empty folder (git does not show it). STOP on anything else (a modified exe, dll, bin, obj, or an `.aip` line you did not expect).
2. Both scripts parse with 0 errors (step 1). `git ls-files --eol` for each edited file shows the working-tree ending it had before.
3. `git diff --stat` shows no whole-file rewrite (`install-mscc.sh`, `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt` and `releases/windows-mscc-av/README.md` are the only files allowed to change most of their lines).
4. `git diff --stat -- source/client/Avalonia.aip` is the same as at step 0.

## Step 5 -- Commit (three commits, no push)

1. Part 1: `git add -- source/client/build/deploy-to-working-folder.ps1 source/client/build/stage-mscc-av-installer.ps1 source/client/build/README.md source/client/installer/README.md`, then `git commit -m "cmd-148: restore VC++ x86 runtimes, Black Pill bootloader script and factory README in the MSCC-AV Windows package"`.
2. Part 2: `git rm -- source/servers-linux/packaging/mscc/packaging/usr/share/mscc/init-files/mscc.ini`, then stage every file edited in step 2 by name (including `factory/README.md`, `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` and `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md`; the PDF only if rebuilt). Check `git diff --cached --name-status` lists only those files. Commit: `git commit -m "cmd-148: docs pass - MSCC-AV names, current versions, meter setup, Apache 2.0 line"`.
3. Part 3: `git rm -- "source/servers-windows/ms-sdr-MKII/source/stew.zip"`, then `git rm -r -- "source/servers-windows/SDRcore-recv/libs - Copy" "source/servers-windows/SDRcore-trans/libs - Copy"`. `git diff --cached --name-status` lists exactly 17 `D` lines. Commit: `git commit -m "cmd-148: remove leftover binaries and copies"`. (The ticks for those three wish-list items were committed in item 2; that is fine.)
4. Record the three hashes. `git status --short` afterwards lists nothing, or only the two `Avalonia.aip` lines.

## Step 6 -- Publish, deploy, verify (this is the end of the order)

1. `Get-Process` check as in step 0.5 (nothing running). STOP if a process shows.
2. **Publish.** From `source\client`:
```powershell
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```
   Expected exit 0. STOP on an error.
3. **Deploy.** From `source\client`:
```powershell
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```
   Do not use `-AllowPreRenameServers`. Expected: both exit 0; the PathCheck prints `utility:vc_redist.x86.exe`, `utility:vcredist_x86.exe` and `blackpill-script` with `exists=True`; the deploy prints `Copied: utilities\vc_redist.x86.exe`, `Copied: utilities\vcredist_x86.exe`, `Copied: Black Pill Firmware\stm32-bootloader-flash.ps1` and `Copied: factory\README.md`; no `Removed:` line names one of them. The only warnings are the two `WARNING: Avalonia.aip still has ...; Stew edits it by hand` lines (the file in this checkout still names `C:\mscc-avalonia` and the old setup name). List any other warning in the report.
4. **Stage script check (writes nothing).** From `source\client` run `powershell -ExecutionPolicy Bypass -File .\build\stage-mscc-av-installer.ps1 -PathCheck` and then the same with `-DryRun`. Both exit 0 and the DryRun prints `Audit: PASS`. In the DryRun "Skipped forbidden" list none of the four restored files appears; `vcredist_x64.exe`, `vc_redist.x64.exe`, other `.ps1` files and the payload `README.md` files still appear there. `source\client\installer-stage` is not created or changed.
5. **Verify** (nothing is started):
   - For each file below print path, size and SHA256, and the SHA256 of its source; they must match: `C:\mscc-av\utilities\vc_redist.x86.exe` (13,767,776) ← `source\firmware\utilities\`; `C:\mscc-av\utilities\vcredist_x86.exe` (8,993,744) ← same folder; `C:\mscc-av\Black Pill Firmware\stm32-bootloader-flash.ps1` ← `source\firmware\programmers\windows\stm32-flash\`; `C:\mscc-av\factory\README.md` ← `factory\README.md` (the rewritten one; it contains no `NET9`).
   - The file count of `C:\mscc-av` is the step 0.6 count plus 4 (**317**). The total bytes are the step 0.6 total plus 13,767,776 + 8,993,744 + the size of `stm32-bootloader-flash.ps1` + the size of `factory\README.md`. Any other difference: list every added, removed or changed file (name and size) and explain it; do not STOP for a difference that is only a rewritten `README.md` or `RELEASE-NOTES.md`.
   - Print one table: before (step 0.6) and after, file count and bytes, plus the old `C:\mscc-avalonia` figures for reference (331 files, 163,476,809 bytes on 2026-12-13; read-only).
   - Still absent from `C:\mscc-av` (correct): `utilities\vc_redist.x64.exe`, `utilities\vcredist_x64.exe`, any `*.pdb`, `Black Pill Firmware\README.md`, the 3.16 and 3.17 Black Pill bins, the `20261112` keyer hex files, `power.ini` in the root.
   - Still present: `MSCC-Remote.exe` and `mscc-remote.ico` (cmd-147); the three server exes and `MSCC-AV.exe` have the SHA256 values of step 0.6 (no code changed; if the publish produced a different `MSCC-AV.exe`, record both hashes and say so); the eight `PSoC Firmware\<product>\` folders each hold a `.hex` and a `.cyacd`; `Keyer Firmware\` holds the `20261126` hex files and both flash exes.
   - `C:\mscc-net9\MSCC-Remote.exe` still has the size and time of step 0.6. `Get-Process` as in step 0.5 prints nothing. `git status --short` lists nothing, or only the two `Avalonia.aip` lines (publish and deploy output is git-ignored).
   - Read-only, `Avalonia.aip`: print the same four lines as in step 0.6 again; this order does not change them (Stew edits them).

## Step 7 -- Report and commit

1. Write `.mscc-coord/cmd-148-report.md` with: the pre-check (step 0: exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, `git log --oneline -6`, `git status --short`, the step 0.6 records); the three commit hashes with their `git diff --stat`; for Part 1 the exact lines changed in each script; for Part 2 one line per item D1-D18 (file, what changed, done or skipped and why), the three grep results after D18, and whether the addendum PDF was rebuilt; for Part 3 the removed paths and the "Ask Stew" lists of step 3 item 4; the publish and deploy results (exit codes, warnings, the "Copied:" lines of the four files); the step 6 verification tables; the open items (the `.aip` edits below are Stew's; the installer-size estimate of about 139 MB has to be confirmed by Stew's compile; `stage-mscc-av-installer.ps1` is not used for the installer; the `mscc-avalonia` Debian package names and the kit numbers `R12-02-0` / `R12-03-0` were left alone on purpose; `kit-versions.md` says `R12-02-0` while the release notes and the `.aip` say `R12-03-0`); and the confirmation: no server or MSCC exe was run on Shack, no Connect, no pull, merge, rebase or push, no `gh`, no exe, dll, deb or kit committed, no server or client source changed, `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` untouched, the real `%LocalAppData%` untouched, `C:\mscc-net9` and `C:\mscc-avalonia` untouched, `mscc-station` untouched, `C:\mscc-av` written only by the deploy script, no new protocol command, app version 1.8.0, kit unchanged. Copy the Stew checklist below into the report as written.
2. `git add -- .mscc-coord/cmd-148-report.md`, then `git commit -m "cmd-148: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-148-report.md`.
3. **If you stopped:** write `.mscc-coord/cmd-148-stop-report.md` (what failed, the exact output, which steps are done, `git status --short`, which commits exist, and whether `C:\mscc-av` was changed). Commit only that file with `git add -- .mscc-coord/cmd-148-stop-report.md` and `git commit -m "cmd-148: stop report"`. Leave uncommitted edits in the tree and list them (`git status --short`, `git diff --stat`). Reply in chat with only the commit hash and path.

## Printable checklist for Stew (after Build finishes)

**Setup.** Build host: **Shack**. Test PC: **NEW-HP**. Nothing on Shack is run: Build only builds, copies and edits text.

**A. The `.aip` edits, by hand, on Shack (Build never touches the `.aip`)**
- [ ] Close MSCC-AV. Open `source\client\Avalonia.aip` in Actual Installer.
- [ ] **Source folder:** it must be `C:\mscc-av`. (On 2026-12-13 the `.aip` in the Shack checkout still said `SourceDir=C:\mscc-avalonia`, `SourceDirFiles=331` and `SetupFileName=mscc-avalonia-R12-03-0-install`. If your open copy already says `C:\mscc-av`, change nothing.)
- [ ] **Files:** no edit. The `[Files]` section holds only the Uninstall entry; the file list is the whole source folder. The two Visual C++ x86 installers, `stm32-bootloader-flash.ps1` and `factory\README.md` come in by themselves. After you save, the `.aip` line `SourceDirFiles` must read **317** (the file count of `C:\mscc-av` after this order; 313 + 4). If it shows any other number, use the source-folder rescan on the Files page and save again.
- [ ] **Shortcuts (from cmd-147, if you have not added them yet):** two shortcuts to `<InstallDir>\MSCC-Remote.exe` named **MSCC-AV Remote**, one in the Program group and one on the Desktop, start-in `<InstallDir>` (the file lines are in the cmd-147 checklist).
- [ ] **Shortcut names (optional, product name):** shortcuts 2 and 3 are still named **MSCC Avalonia Folder**; rename both to **MSCC-AV Folder**. This order does not need it.
- [ ] **Setup file name:** your usual `mscc-av-<kit>-install` for the test build. Save the project and compile. If anything else in the `.aip` changed besides the file-count and size lines, tell me.

**B. Size**
- [ ] The installer is about **139 MB** (118 MB before, plus about 21.7 MB for the two runtime installers). Write down the exact size: __________ MB.

**C. Install on the test PC (NEW-HP)**
- [ ] Close MSCC-AV, stop the servers if they run, run the installer.
- [ ] `C:\mscc-av\utilities\` holds `vc_redist.x86.exe` and `vcredist_x86.exe`, and **no** `vc_redist.x64.exe` or `vcredist_x64.exe`.
- [ ] `C:\mscc-av\Black Pill Firmware\` holds `stm32-bootloader-flash.cmd` **and** `stm32-bootloader-flash.ps1`, plus the 3.29 bins (no 3.16 or 3.17).
- [ ] `C:\mscc-av\Keyer Firmware\` holds the `20261126` hex files and both flash programs. `C:\mscc-av\PSoC Firmware\` has eight product folders, each with a `.hex` and a `.cyacd`.
- [ ] `C:\mscc-av\factory\README.md` opens, and it says MSCC-AV paths (`%LocalAppData%\MSCC-AV\server\`), not MSCC-NET9.
- [ ] `MSCC-AV.exe` starts. `MSCC-Remote.exe` opens (start the servers only on the radio PC, as in the cmd-147 checklist).

**D. Optional**
- [ ] A Black Pill with an ST-Link is attached: double-click `stm32-bootloader-flash.cmd`. It now finds its `.ps1` (before, it failed with a missing file).
- [ ] On stew-HP, in `releases/ubuntu-amd64`: `bash -n install-mscc.sh` prints nothing.
- [ ] Open `README.md` on GitHub after the push: the Apache 2.0 line shows under the folder map.

**E. When it all passes**
- [ ] Push from Shack (Build never pushes). Then tell JP (Mac port) to sync his fork.
- [ ] Look at the report's "Ask Stew" list (other tracked leftovers: `- Copy.c` files, `.bak` files, `init.tar` files, Windows DLLs in Linux and Pi trees) and say which, if any, a later order removes.
