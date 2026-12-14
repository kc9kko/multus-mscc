# cmd-149 -- Release R12-13-0, Windows part (Shack)

> **STOP -- read first.** This brief is for **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` (user `n8vet`, Windows PowerShell 5.1). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 9.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-149-report.md`.
> - **This order builds no .deb.** The stew-HP and Pi packages are already built, installed and in `releases/` on those machines (see "What the stew-HP and Pi orders will do" at the end). Do not run any Linux build here.
> - **No code change.** Nothing under `source/client/src/`, `source/servers-*/` (except the one `.md` named in step 3), `source/firmware/` or `swr-meter/` is edited. **No new protocol command. The app version stays 1.8.0** (do not edit the `.csproj` `<Version>`). **No server version changes.**
> - **No server rebuild is needed.** The Windows servers in `source\servers-windows\output\` already are ms-sdr 3.221, recv 3.161, trans 3.168 and already match `C:\mscc-av` (step 0.7 proves it by SHA256). If step 0.7 shows a difference in any of the three exes, **STOP** and write a stop report. Do not rebuild them in this order.
> - **Shack is the radio PC. Never run a server or any MSCC exe: not `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `MSCC-AV.exe`, `MSCC-Remote.exe`, not WPF. Never Connect.** Building, publishing and copying files are allowed. Running is not. Every check of an exe is a check of its bytes (SHA256, `findstr` on the file).
> - **MSCC-AV must be closed before the deploy (step 7).** Check with `Get-Process` (names `MSCC-AV`, `MSCC.Avalonia`, `MSCC-Remote`, `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`). If any is running, **STOP**: write a stop report and ask Stew to close it. Do not kill it.
> - **Never touch `source/client/Avalonia.aip` or `source/client/Avalonia.aip.bak-2026-12-11-1706`.** Do not edit, stage, move, delete or commit them. The `.aip` is set `skip-worktree` on Shack and holds Stew's hand edits. You may read it (read-only) only in step 0.9. Do not run Actual Installer. Do not run `stage-mscc-av-installer.ps1`. The `.aip` edits this order needs are in the checklist for Stew, not for you.
> - **Never commit** `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, exes, installers, kits or `.deb` files. They are git-ignored; do not force-add them. Do not change `.gitignore`. No installer goes into `releases/` or `testing/` from you.
> - **Commit only.** No pull, merge, rebase, reset, clean, stash or push. No `gh`. No GitHub release. Stew pushes. **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, `git add .` or `git commit -a`.
> - **Never touch the real `%LocalAppData%`** (reading is fine). **Never write `C:\mscc-net9`** (Ron's folder) or the retired `C:\mscc-avalonia`. `C:\mscc-av` is written only by `deploy-to-working-folder.ps1` in step 7. **Never modify Ron's repo `w4mmp-ron/mscc-station`.**
> - **IP rule, Stew's words:** "I don't mind 192.168 being visible but beyond that it needs to be masked." 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1 and 0.0.0.0 stay. Version numbers that look like IPs are not IPs.
> - **Keep each file's line endings and encoding.** Run `git ls-files --eol <file>` before each edit and keep the working-tree ending (`w/lf` or `w/crlf`). Edit text files only with `[System.IO.File]::ReadAllText` and `WriteAllText` using `New-Object System.Text.UTF8Encoding $false` (no BOM). New files are `lf`.
> - **If the pre-check fails, an edit does not match its anchor, a script will not parse, a check fails, a script refuses, or a program is running from `C:\mscc-av`, STOP.** Write the exact message in `.mscc-coord/cmd-149-stop-report.md` (what failed, the exact output, which steps are done, `git status --short`, which commits exist, whether `C:\mscc-av` was changed), commit only that file with `git add -- .mscc-coord/cmd-149-stop-report.md` and `git commit -m "cmd-149: stop report"`, and reply in chat with only the commit hash and `.mscc-coord/cmd-149-stop-report.md`. Do not work around a refusal.

## What this is, in plain words

Stew cuts the clean MSCC-AV release **R12-13-0**. The last published kit is R12-03-0 (tag `R12-03-0` = `c3c1d07`). Since then the client was renamed MSCC-AV, the filters were fixed, the I/Q streams stay open across audio switches on all three server sets, the MSCC-Remote window came into the Windows package, and the packaging was restored. The kit number has not been bumped since R12-02-0, so `kit-versions.md`, the docs and the C:\mscc-av README still say R12-02-0. Stew's last test installer was `mscc-av-R12-12-2-install.exe`.

This order does the Windows half on Shack:

1. Set the kit to **R12-13-0** everywhere the number is read by a person or by a script (steps 1 and 2).
2. Bring the version numbers and file names in the shared text up to the real, already-installed Linux and Pi packages, so the stew-HP and Pi orders have nothing to write (step 3).
3. Fix one real release blocker in `releases/ubuntu-amd64/install-mscc.sh`: it looks only for `mscc-avalonia_*_amd64.deb` and would fail with the new `mscc-av_1.8.0-5_amd64.deb` (step 3).
4. Write the R12-13-0 release notes (step 4), update the Versions Addendum and rebuild its PDF (step 5), update the Windows releases README (step 6).
5. Commit, then publish and deploy so `C:\mscc-av` matches the commit (step 7), and verify (step 8).

Stew then edits `Avalonia.aip` by hand, compiles, tests on NEW-HP, pushes, and the stew-HP and Pi orders follow (checklist at the end).

## Decisions already made (do not change)

| Item | Value |
|---|---|
| Kit number | **R12-13-0** (Stew, 2026-12-13) |
| App version | **1.8.0** |
| Windows installer file | `mscc-av-R12-13-0-install.exe` |
| Windows servers | ms-sdr **3.221**, recv **3.161**, trans **3.168** (unchanged; `ms-sdr-MKII.exe` 2026-12-11 16:18:37, `mscc-recv.exe` 2026-12-12 14:29:12, `Mscc-trans.exe` 2026-12-12 14:29:21) |
| Ubuntu | `mscc` **1.0.118** (ms-sdr 3.217, recv 3.161, trans 3.168) and `mscc-av` **1.8.0-5** (amd64) |
| Pi | `mscc` **1.0.117** (ms-sdr 3.227, recv 3.161, trans 3.168) and `mscc-av` **1.8.0-5** (arm64) |
| PSoC and keyer firmware | unchanged (`kit-versions.md` lines stay) |
| SWR meters | HF R4.3, LF R4.3, unchanged |
| Release date in the texts | 2026-12-13 |

## Where the kit number is, and what is NOT edited

The two build scripts do **not** hardcode a kit number. `deploy-to-working-folder.ps1` (lines 321 and 218-232) and `stage-mscc-av-installer.ps1` (line 461) check only that `kit=` matches `^R\d{2}-\d{2}-\d$`, and they derive the expected `SetupFileName` as `mscc-av-<kit>-install` from `kit-versions.md`. **No script is edited in this order.** The deploy writes `C:\mscc-av\README.md` and `C:\mscc-av\RELEASE-NOTES.md` (lines 553-558) from `kit-versions.md`, so editing that file is what changes the kit number in the package.

## Step 0 -- Pre-check (read-only)

1. `git log -1 --format=%s` must print `cmd-149: brief - R12-13-0 release, Windows (Shack)` and `git rev-parse HEAD~1` must print `36476e0119350020b523994b854a495b96212fea`. **Resume rule:** if HEAD is instead a later commit, `git log --format="%h %s" 36476e0119350020b523994b854a495b96212fea..HEAD` must list the brief commit as the oldest entry and only commits whose subject starts with `cmd-149:` (a stop report or your own earlier step commits). Then continue from the first step whose result is not yet in the tree. Any other HEAD: **STOP**.
2. `git status --short` prints nothing. `git ls-files -v source/client/Avalonia.aip` starts with `S` (skip-worktree; do not change it). `git branch --show-current` is `main`. Record `git log --oneline -8`.
3. `Get-Process` for the six names in the STOP block prints nothing.
4. `dotnet --list-sdks` lists a 9.x SDK. `build\publish-win-x64.ps1` and `build\deploy-to-working-folder.ps1` exist in `source\client`. `python --version` prints 3.x, `python -c "import markdown"` succeeds, and `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` exists (the PDF step needs all three).
5. `source/client/kit-versions.md` still says `kit=R12-02-0` and `gui=1.8.0`. If it already says `R12-13-0`, someone started this order: **STOP**.
6. **Verify the facts of the table above from the tree.** Each must hold or **STOP**:
   - `source/servers-linux/packaging/mscc/packaging/DEBIAN/control` `Version: 1.0.118`; `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` `Version: 1.0.117`; `source/client/packaging/mscc-av/DEBIAN/control` `Version: 1.8.0-5`; `MSCC.Avalonia.csproj` `<Version>1.8.0</Version>`.
   - `VERSION_MINOR` is 221 in `source/servers-windows/ms-sdr-MKII/source/version.h`, 161 in `source/servers-windows/SDRcore-recv/sources/extern.h`, 168 in `source/servers-windows/SDRcore-trans/sources/extern.h`; `VERSION_MINOR` is 161 and 168 in the Ubuntu `source/servers-linux/recv/sources/extern.h` and `trans/sources/extern.h` and in the Pi `source/servers-rpi/SDRcore-recv-linux/sources/extern.h` and `SDRcore-trans-linux/sources/extern.h`; ms-sdr is 217 in `source/servers-linux/ms-sdr/source/version.h` and 227 in `source/servers-rpi/ms-sdr-linux/source/version.h`.
7. **Servers match.** For `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe` print the SHA256 of `source\servers-windows\output\<exe>` and of `C:\mscc-av\<exe>`. They must be equal. Also run `findstr /C:"MSCC-VERSION" "<file>"` on each `C:\mscc-av` copy (a byte search, the exe is not run); the tags must read `ms-sdr 3.221`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`. Any difference: **STOP**.
8. **Baseline of `C:\mscc-av`.** Print the file count (files only, expected **317**) and total bytes. Write a SHA256 manifest of every file in `C:\mscc-av` to `$env:TEMP\cmd149-before.csv` (outside the repo; relative path and hash). Print the first 3 lines of `C:\mscc-av\README.md` (they say `kit R12-02-0`).
9. **Read-only `.aip`.** Print these lines of `source\client\Avalonia.aip` (`Select-String` only): `AppVersion=`, `SetupFolder=`, `SetupFileName=`, `SourceDir=`, `SourceDirFiles=`. (On 2026-12-13 they read `AppVersion=1.8.0+159677a360549f640b06af334730e0674c4a0f33`, `SetupFolder=..\..\testing\windows`, `SetupFileName=mscc-av-R12-12-2-install`, `SourceDir=C:\mscc-av`, `SourceDirFiles=313`.) Also print `(Get-Item source\client\Avalonia.aip).LastWriteTime`. Do not change anything.
10. Print `Get-ChildItem testing\windows` (name, size, time). Do not change anything. (An `mscc-av-R12-13-0-install.exe` of 143,982,507 bytes from 2026-12-13 18:26 is already there. Stew compiled it before this order. It contains the old R12-02-0 README, so it is replaced by the compile after this order. Do not touch it.)

## Step 1 -- `source/client/kit-versions.md` (lf)

The result must read exactly as below. The header comment lines, the `windows-servers`, `psoc-firmware` and `keyer-firmware` lines stay byte for byte as they are today (the angle-bracket placeholders below stand for those unchanged lines; do not write the placeholders into the file). Only `kit`, `ubuntu-servers` and `pi-servers` change, and two meter lines are added at the end:

```
# Edit this file when a component in the kit changes.
# GUI must stay in sync with <Version> in src/MSCC.Avalonia/MSCC.Avalonia.csproj
# (1.8.0 in this order). Deploy reads these values; it does not invent them.
kit=R12-13-0
gui=1.8.0
windows-servers=<unchanged line from the file today>
ubuntu-servers=mscc 1.0.118 and mscc-av 1.8.0-5; ms-sdr 3.217, recv 3.161, trans 3.168
pi-servers=mscc 1.0.117 and mscc-av 1.8.0-5; ms-sdr 3.227, recv 3.161, trans 3.168
psoc-firmware=<unchanged line from the file today>
keyer-firmware=<unchanged line from the file today>
swr-meter-hf=R4.3
swr-meter-lf=R4.3
```

Do the edit as three line replacements and one append on the existing text, not by retyping the unchanged lines. `git diff` must show exactly: `kit=`, `ubuntu-servers=`, `pi-servers=` changed and two lines added. (The deploy's version table reads only `gui` and the five component lines, so the two meter lines do not change `C:\mscc-av\README.md` beyond the three changed rows. `Read-KitMap` accepts any `key=value` line.)

## Step 2 -- Kit-number text (R12-02-0 becomes R12-13-0)

Change **R12-02-0** to **R12-13-0** in these current-state places only. Print each changed line before and after in the report.

| File | Line (today) | New text |
|---|---|---|
| `CLAUDE.md` | 51 `- Kit **R12-02-0**` | `- Kit **R12-13-0**` |
| `AGENTS.md` | 23, in "kit **R12-02-0**" | `kit **R12-13-0**` |
| `README.md` | 38 `Kit **R12-02-0** and the rows ...` | `Kit **R12-13-0** and the rows ...` |
| `source/client/README.md` | 5 `(R12-02-0)` | `(R12-13-0)` |
| `source/client/build/README.md` | 22 `The kit number starts at R12-02-0.` | `The current kit is R12-13-0.` |
| `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` | 7 `kit **R12-02-0**` | `kit **R12-13-0**` |
| `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` | 15, the "Kit number" table row, value `R12-02-0` | value `R12-13-0` |

In `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` also update line 46 (Ubuntu: `kit-versions.md` records `mscc 1.0.118` and `mscc-av 1.8.0-5`) and line 60 (Pi: `mscc 1.0.117` and `mscc-av 1.8.0-5`). Remove the words "renamed mscc-av from the next kit" there.

**Stays as it is, on purpose (history or previous-release text):** every `.mscc-coord/cmd-*.md` and `reorg-*` file, the `R12-02-0` and `R12-01-x` sections of `releases/ubuntu-amd64/CHANGELOG.md` and `releases/windows-legacy-wpf/CHANGELOG.md`, `releases/R12-03-0-NOTES.md`, `.mscc-coord/PROPOSAL-multus-mscc-layout-2026-12-02.md`, `source/servers-rpi/CLAUDE-history.md`, `source/servers-rpi/mscc-deb/INSTALL-FOR-PI.md` line 17 ("Kits up to R12-03-0 ship this client as mscc-avalonia"), `docs/NOT-IN-GIT-COPY-LIST.md`.

After the edits run `git grep -n "R12-02-0" -- . ":!.mscc-coord" ":!archive" ":!releases/R12-03-0-NOTES.md" ":!releases/windows-legacy-wpf"`. Allowed hits: the `R12-02-0` history heading in `releases/ubuntu-amd64/CHANGELOG.md`, `releases/pi-arm64/*` lines handled in step 3 (they must be gone after step 3), and `source/servers-rpi/CLAUDE-history.md`. Report any other hit.

## Step 3 -- Linux and Pi text and `install-mscc.sh` (so the stew-HP and Pi orders write nothing)

The packages are already built. Their final names are: `mscc_1.0.118_amd64.deb`, `mscc-av_1.8.0-5_amd64.deb` (Ubuntu); `mscc_1.0.117_arm64.deb`, `mscc-av_1.8.0-5_arm64.deb` (Pi). Edit the text so it names them. Where a sentence says "(renamed mscc-av from the next kit)", drop that clause and say that `mscc-av` replaces `mscc-avalonia` on install.

- `releases/ubuntu-amd64/README.md` (lf), line 5: current files `mscc_1.0.118_amd64.deb` (mscc 1.0.118) and `mscc-av_1.8.0-5_amd64.deb` (MSCC-AV 1.8.0-5, replaces mscc-avalonia).
- `releases/ubuntu-amd64/INSTALL.md` (lf), lines 21-27: the two `apt install` lines and the two description sentences use the new names.
- `releases/ubuntu-amd64/CHANGELOG.md` (**crlf**): the "Currently shipped" table (`mscc` 1.0.118, `mscc-av` 1.8.0-5) and a new top section `## R12-13-0 -- mscc 1.0.118 / mscc-av 1.8.0-5 -- 2026-12-13` above the R12-02-0 sections, with a `### Changed` list: servers package mscc 1.0.118 (recv 3.161, trans 3.168, ms-sdr 3.217: the radio's I/Q stream stays open across audio switches); client package renamed `mscc-av` (1.8.0-3 to 1.8.0-5: read `.mscc-coord/cmd-138-report.md`, `cmd-139-report.md`, `cmd-142-report.md` and state only what they say changed); the program version is still 1.8.0.
- `releases/ubuntu-amd64/install-mscc.sh` (keep the file mode shown by `git ls-files -s` and its `lf` ending): change the client lookup so it takes the newest `mscc-av_*_amd64.deb` first and falls back to `mscc-avalonia_*_amd64.deb` only when no `mscc-av_*` file exists (today line 39 is `CLIENT_DEB="$(newest 'mscc-avalonia_*_amd64.deb')"` and line 45 prints the error text). Update the header comment (lines 3-4) and the two error texts to name `mscc-av_*_amd64.deb`. Change nothing else in the script. If `bash` exists on Shack (Git for Windows), run `bash -n` on it and print the result; if not, write "bash not available on Shack; stew-HP runs bash -n" (the stew-HP order runs it).
- `INSTALL-UBUNTU.md` (lf), line 10 and line 127: file names as above.
- `source/servers-linux/README.md` (**crlf**), line 39: file names as above.
- `releases/pi-arm64/README.md` (lf): heading line `Kit R12-13-0:`; bullets `mscc_1.0.117_arm64.deb` (servers ms-sdr 3.227, recv 3.161, trans 3.168) and `mscc-av_1.8.0-5_arm64.deb` (graphical client, app version 1.8.0).
- `releases/pi-arm64/INSTALL.md` (lf): the table (`mscc` 1.0.117 with ms-sdr 3.227, recv 3.161, trans 3.168; `mscc-av` 1.8.0-5), the line "A Pi Zero 2 W package is not part of kit R12-13-0.", and the `apt install` line (`./mscc_1.0.117_arm64.deb ./mscc-av_1.8.0-5_arm64.deb`).
- Do not edit `releases/ubuntu-amd64/INSTALL.md` or the Pi `INSTALL.md` beyond the lines above. Do not touch `source/servers-rpi/`.

## Step 4 -- `releases/R12-13-0-NOTES.md` (new, lf)

Mirror `releases/R12-03-0-NOTES.md` (read it first): same headings in the same order (title, intro line, "Versions in this release", "What changed since R12-03-0", "Which file do I download?", "How to install", "Not in this release"). Plain language for ham operators. Definite wording: no "may", "often", "probably". The intro line reads: `Update to [R12-03-0](https://github.com/N8VET/multus-mscc/releases/tag/R12-03-0). The MSCC-AV program version is 1.8.0. The kit number is R12-13-0.`

**Versions table** (same rows as the R12-03-0 file; values):

| Component | Version |
|---|---|
| Kit | R12-13-0 |
| MSCC-AV client (Windows) | 1.8.0 |
| MSCC-AV client (Ubuntu) | 1.8.0 (package `mscc-av` 1.8.0-5) |
| MSCC-AV client (Raspberry Pi) | 1.8.0 (package `mscc-av` 1.8.0-5, arm64) |
| Windows servers | ms-sdr 3.221, recv 3.161, trans 3.168 |
| Ubuntu servers | package `mscc` 1.0.118 -- ms-sdr 3.217, recv 3.161, trans 3.168 |
| Pi servers | package `mscc` 1.0.117 -- ms-sdr 3.227, recv 3.161, trans 3.168 |
| PSoC firmware / Keyer firmware | the lines from `kit-versions.md` |
| SWR meter HF / LF | R4.3 / R4.3 |

**"What changed since R12-03-0" must cover these items.** Read the named report for each and state only what it says. Each bullet is one or two plain sentences with the new version numbers where they apply. A change that a report does not describe is not claimed.

1. **New name, MSCC-AV** (cmd-135, `df401cf` `09d5368` `7861202` `db53130`). The client is called MSCC-AV: title bar, `MSCC-AV.exe`, install folder `C:\mscc-av`, installer name, menu entry, and the Linux package `mscc-av` (it replaces `mscc-avalonia` on install). Say exactly what happens to existing settings and to the old `C:\mscc-avalonia` folder as `cmd-135-report.md` describes (settings folder copy; the old folder is left on disk).
2. **Windows servers rebuilt for the MSCC-AV folder** (cmd-136, `ea3e1c4` `ec6af71`): the servers keep their data in `%LocalAppData%\MSCC-AV\server`.
3. **Filters** (cmd-137 `c71b54a`: per-band filter save fix; cmd-139 `76724e9`: the filters follow the active VFO and the band, and a GEN slot holds one filter set for every frequency outside the ham bands; cmd-141 `888fa4b`: Favorites column headers use the row text color).
4. **Linux remote-audio crash fixed** (cmd-139 `76724e9`: pressing Remote audio no longer crashes MSCC-AV on Linux).
5. **The radio's I/Q stream stays open when you switch audio** (cmd-144 `df5b62b` Pi: recv 3.161, trans 3.168, mscc 1.0.117; cmd-145 `77219970` Ubuntu: recv 3.161, trans 3.168, mscc 1.0.118; cmd-146 `6203b57` Windows: recv 3.161, trans 3.168). Describe the symptom that is fixed from the `cmd-144-brief.md` "What this is" section (the receive or transmit I/Q stream failing to reopen on a switch, spectrum and waterfall freezing until the next good switch).
6. **MSCC-Remote window in the Windows package** (cmd-147 `159677a`): Start servers, Stop servers, Restart servers and Status buttons for the three Windows servers; `Start-MsccServers.bat` still works.
7. **Windows package restored and checked** (cmd-148 `89d291b`): the two Visual C++ x86 runtime installers are back in `utilities`, the Black Pill bootloader flash script is back (the `stm32-bootloader-flash.cmd` flasher works again), and `factory\README.md` is rewritten for MSCC-AV and included. Old test files and leftover copies were removed from the source tree (cmd-148 `7b63ac6`).
8. **License** (`0e1505f`): the project is Apache License 2.0, Copyright Multus SDR, LLC and contributors (`LICENSE` and `NOTICE` at the repo root).
9. **Linux package revisions** 1.8.0-4 (cmd-139 `022c52d`) and 1.8.0-5 (cmd-142 `40dd2a4`): read those two reports and say what each added for the user, or say "package revision" with no claim if the report states no user-visible change.

Before writing item 3, 4 and 5, run `git log --format="%h %s" c3c1d07..HEAD -- source/client/src` and confirm the commits above are the client-source commits; if the list has a user-visible client commit that is not covered, add one bullet for it from its commit message and report it.

**"Which file do I download?"** table (same layout as R12-03-0):

| If you have | Download |
|---|---|
| Windows PC | `mscc-av-R12-13-0-install.exe` |
| Ubuntu / Debian PC (64-bit Intel/AMD) | `mscc_1.0.118_amd64.deb` **and** `mscc-av_1.8.0-5_amd64.deb` |
| Raspberry Pi (64-bit OS) | `mscc_1.0.117_arm64.deb` **and** `mscc-av_1.8.0-5_arm64.deb` |
| HF SWR meter | `HF_SWR_R4_3.ino.bin` |
| LF SWR meter | `LF_SWR_R4_3.ino.bin` |

Keep the sentence "Do not install the `amd64` packages on a Raspberry Pi, or the `arm64` packages on a PC."

**"How to install":** Windows: run `mscc-av-R12-13-0-install.exe`. It installs to `C:\mscc-av` (a new folder; the old `C:\mscc-avalonia` is not touched) and keeps the settings in `%LocalAppData%`; the servers, MSCC-Remote, factory files and radio firmware are included; link to `releases/windows-mscc-av/README.md` (the R12-03-0 file's link says `windows-avalonia`, which is the old name: use `windows-mscc-av`). Ubuntu and Pi: the two `apt install` lines with the new file names, then the same INSTALL.md links as the R12-03-0 file. SWR meters: copy the bullet from the R12-03-0 file unchanged. Problem reports link: `https://multussdr.groups.io/g/main/topics`.

**"Not in this release":** keep the FM line only if `git grep` in `source/client/src` shows the FM button is still disabled (find where `R12-03-0-NOTES.md` says it is grayed out; check the button's `IsEnabled` binding). Keep the "Utilities / offline kit" line. Add: RADE digital voice and the smaller update package are wish-list items (`MSCC-WISH-LIST-AND-LEFTOVERS.md`), not in this release.

## Step 5 -- Versions Addendum and its PDF

`docs/manuals/MSCC-Software-Versions-Addendum.md` (**crlf**):
- Line 3: `**Kit R12-13-0** · 2026-12-13`.
- Installers table: Windows `mscc-av-R12-13-0-install.exe` -> `C:\mscc-av`; Pi `mscc_1.0.117_arm64.deb` and `mscc-av_1.8.0-5_arm64.deb`; Ubuntu `mscc_1.0.118_amd64.deb` and `mscc-av_1.8.0-5_amd64.deb`.
- Programs table: recv Pi **3.161** / Ubuntu **3.161**; trans Pi **3.168** / Ubuntu **3.168** (Windows 3.161 / 3.168, ms-sdr 3.221 / 3.227 / 3.217 stay).
- After the table, one sentence: recv 3.161 and trans 3.168 keep the radio's I/Q stream open when the audio is switched, on Windows, the Pi and Ubuntu. Do not change the other paragraphs. (The paragraph "Windows servers 3.221 / 3.161 / 3.168 ... not yet tested on the air" stays as it is; Stew decides about it. List it under "Ask Stew" in the report.)

Then, from the repo root, run `python docs\manuals\make-addendum-pdf.py` (it writes `docs\manuals\MSCC-Software-Versions-Addendum.pdf` through Edge; it starts no MSCC program). Report the PDF's new size and `LastWriteTime`. If `pypdf` or `pdftotext` is installed, extract the text and confirm `R12-13-0` and `mscc-av-R12-13-0-install.exe` appear; if neither is installed, write "text not extracted; Stew opens the PDF" (it is in the checklist). If the script fails, **STOP**.

## Step 6 -- `releases/windows-mscc-av/README.md` (lf)

Replace the "Current file" paragraph with: current file `mscc-av-R12-13-0-install.exe` (kit R12-13-0, MSCC-AV 1.8.0); earlier kits in this folder (`mscc-avalonia-R12-02-0-install.exe` and `mscc-avalonia-R12-03-0-install.exe` and any `mscc-av-*` test installers) move to `releases/_old/`. Keep the rest of the file, and add `PSoC Firmware` / `Keyer Firmware` lines only if they are missing (they are present today). Keep the `utilities` line naming the two VC++ x86 runtime installers.

## Step 6b -- Check and commit the text edits

1. `git status --short` lists only the files named in steps 1-6 plus the new `releases/R12-13-0-NOTES.md` and the rebuilt PDF. Nothing under `source/client/src`, no `.aip`, no server tree.
2. `git diff --stat` and, for each `crlf` file, `git ls-files --eol` confirms the ending did not change.
3. Stage by path and commit once:
   `git add -- source/client/kit-versions.md CLAUDE.md AGENTS.md README.md source/client/README.md source/client/build/README.md .mscc-coord/MSCC-WHERE-THINGS-LIVE.md releases/ubuntu-amd64/README.md releases/ubuntu-amd64/INSTALL.md releases/ubuntu-amd64/CHANGELOG.md releases/ubuntu-amd64/install-mscc.sh INSTALL-UBUNTU.md source/servers-linux/README.md releases/pi-arm64/README.md releases/pi-arm64/INSTALL.md releases/R12-13-0-NOTES.md docs/manuals/MSCC-Software-Versions-Addendum.md docs/manuals/MSCC-Software-Versions-Addendum.pdf releases/windows-mscc-av/README.md`
   Message: `cmd-149: kit R12-13-0 - kit-versions, release notes, install docs, addendum`. No push.

## Step 7 -- Publish, then deploy (Windows, ends the code-free part)

Re-run the process check of step 0.3 (nothing running). From `source\client`:

```
powershell -ExecutionPolicy Bypass -File build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File build\deploy-to-working-folder.ps1 -NoShortcut
```

- If the publish fails, **STOP**. Output goes to `source\client\publish\` (git-ignored).
- `-PathCheck` prints two `WARNING: Avalonia.aip still has ...` lines if Stew has not yet set `SetupFileName` to `mscc-av-R12-13-0-install`. That warning is expected (Stew edits the `.aip` after this order) and is not a stop. Any other missing path is a **STOP**.
- Do not pass `-Target`. If the deploy refuses, **STOP** with the exact message.
- Do not create a desktop shortcut (`-NoShortcut`). Do not run `stage-mscc-av-installer.ps1`.

## Step 8 -- Verify (read-only; no exe is run)

1. `C:\mscc-av` has **317** files. Print count and total bytes next to the step 0.8 baseline.
2. `C:\mscc-av\README.md` starts with `# MSCC-AV kit R12-13-0`, and its table rows read the new Ubuntu line (`mscc 1.0.118 and mscc-av 1.8.0-5`) and Pi line (`mscc 1.0.117 and mscc-av 1.8.0-5`). `C:\mscc-av\RELEASE-NOTES.md` starts with `# MSCC-AV kit R12-13-0`. Print the first 12 lines of each.
3. The three server exes in `C:\mscc-av` have the same SHA256 as in `source\servers-windows\output\` and the same `MSCC-VERSION` tags as in step 0.7 (ms-sdr 3.221, recv 3.161, trans 3.168).
4. Write a new SHA256 manifest and compare it with `$env:TEMP\cmd149-before.csv`. **Expected differences only:** `README.md`, `RELEASE-NOTES.md`, and the files a fresh publish rebuilds (`MSCC-AV.dll`, `MSCC-AV.exe`, `MSCC.Core.dll`, `MSCC-AV.deps.json`, `MSCC-Remote.exe`; the assembly's informational version carries the git commit). List every file that differs. **Must be identical:** the three server exes, every file under `PSoC Firmware`, `Keyer Firmware`, `Black Pill Firmware`, `utilities`, `factory`, `init-files`, and the two VC++ x86 installers. A difference there is a **STOP**. Delete `$env:TEMP\cmd149-before.csv` and the after manifest at the end.
5. `utilities\vc_redist.x86.exe` and `utilities\vcredist_x86.exe` exist; `Black Pill Firmware\stm32-bootloader-flash.ps1` and `factory\README.md` exist; `MSCC-Remote.exe` and `mscc-remote.ico` exist.
6. `Get-Process` (six names) prints nothing. `C:\mscc-net9` and `C:\mscc-avalonia` were not written (compare `LastWriteTime` of the folders with step 0 if you printed them; otherwise state that no command wrote there). `git status --short` prints nothing (publish and deploy output is git-ignored). Re-print the five `.aip` lines of step 0.9 and `(Get-Item source\client\Avalonia.aip).LastWriteTime`: all unchanged.
7. Print the final sizes of `testing\windows` files again (unchanged).

## Step 9 -- Report and commit

1. Write `.mscc-coord/cmd-149-report.md` with: the step 0 results (exact `git log -1 --format=%s`, `git rev-parse HEAD~1`, `git log --oneline -8`, `git status --short`, the step 0.6-0.10 records); the step 6b commit hash with `git diff --stat`; the step 2 before/after lines and the remaining `R12-02-0` hits; the step 3 `install-mscc.sh` diff and the `bash -n` result; a short summary of each release-notes bullet and the report each came from; the addendum PDF result; the step 7 last lines of publish, `-PathCheck` and deploy (`Files copied`, `Files removed`, `Kit`, `Target`; mask non-192.168 IPs); every step 8 result including the list of differing files; anything not done and why; an "Ask Stew" list (the "not yet tested on the air" sentence in the addendum; any client commit you found that the notes did not cover; any other open question); the checklist below, copied in.
2. `git add -- .mscc-coord/cmd-149-report.md`, then `git commit -m "cmd-149: report"`. No push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-149-report.md`.

## What the stew-HP and Pi orders will do (not part of this order)

Both packages are **already built, installed and in `releases/`** on their machines (cmd-142, cmd-143, cmd-144, cmd-145 reports). No deb is rebuilt. The only source change since those debs is a comment inside `source/servers-linux/init-files/mscc.ini` (cmd-148); it does not change behavior, so the amd64 `mscc 1.0.118` stays. No new revision is needed.

- **stew-HP order (cmd-150), after Stew pulls:** read-only checks plus text-free verification. `dpkg -l` shows `mscc 1.0.118` and `mscc-av 1.8.0-5`; `releases/ubuntu-amd64/` holds exactly `mscc_1.0.118_amd64.deb` (1,265,968 bytes, sha256 `daaa97df05e08551de4d67b6ba07ec0d29632316d8ba1d1781a4ca84a32703f4`) and `mscc-av_1.8.0-5_amd64.deb` (45,059,512 bytes) plus the three text files and `install-mscc.sh`; `dpkg-deb -f` on both; `bash -n install-mscc.sh`; `mscc status`; older debs sit in `releases/_old/`. If a file is missing or a hash differs, the order stops and Stew decides on a rebuild (then the deb steps end with `pkexec apt install` and a version check, as the standing rule says).
- **Pi order (cmd-151), after Stew pulls on the Pi:** same read-only checks: `mscc 1.0.117` and `mscc-av 1.8.0-5` installed; `releases/pi-arm64/` holds `mscc_1.0.117_arm64.deb` (995,092 bytes, sha256 `20d64c1c30622fa7c4033dbe54e366bfc8ef33a29699d893e4cbbb5a1a916713`) and `mscc-av_1.8.0-5_arm64.deb` (43,066,824 bytes, sha256 `276609b0bc7c20fba0d5dae6e206599ee97de919cda5e02aed4e10e3158f4202`); the servers are not stopped because nothing is installed. If an install were ever needed, `mscc stop` comes first and `mscc start` after.
- Neither order edits docs or kit files. Both only write a report. They can be skipped when Stew prefers to upload straight from those machines, as for R12-03-0.

## Printable checklist for Stew

**Setup.** Build host: **Shack**. Test PC: **NEW-HP**. Build only builds, copies and edits text on Shack. One machine at a time.

**A. Before Build starts**
- [ ] Close MSCC-AV, MSCC-Remote and the three servers on Shack.
- [ ] Build runs this brief (cmd-149). It stops after the report. Commit only, no push.

**B. The `.aip` edits, by hand, on Shack (Build never touches the `.aip`)**
- [ ] Open `source\client\Avalonia.aip` in Actual Installer.
- [ ] **Setup file name (SetupFileName):** `mscc-av-R12-13-0-install` (today it says `mscc-av-R12-12-2-install`).
- [ ] **Version (AppVersion):** leave as it is (`1.8.0+<commit>`). It is the app version, not the kit number. Do not type R12-13-0 there.
- [ ] **Source folder (SourceDir):** `C:\mscc-av` (already). After you let the project rescan, the file count reads **317** (the `.aip` says 313 until then).
- [ ] **Output folder (SetupFolder):** `..\..\testing\windows` (already). The installer lands in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\testing\windows\`. That folder is git-ignored. (The `OneDrive\Documents\Multus\multus-mscc` folder holds your earlier test installers; copy the new one there by hand if you want it there too. The `.aip` does not write to it.)
- [ ] Shortcuts: the two **MSCC-AV Remote** shortcuts (Program group and Desktop) are present; shortcut names say MSCC-AV, not Avalonia.
- [ ] Delete the pre-brief `testing\windows\mscc-av-R12-13-0-install.exe` (143,982,507 bytes, 6:26 PM) so no old copy is left, then **compile**.

**C. Size**
- [ ] The installer is about **137 MB** (143.9 million bytes). Write down the exact size: __________.

**D. Install test on NEW-HP**
- [ ] Close MSCC-AV and the servers on NEW-HP, run `mscc-av-R12-13-0-install.exe`.
- [ ] `C:\mscc-av\README.md` and `RELEASE-NOTES.md` say **kit R12-13-0** and list Ubuntu `mscc 1.0.118` and Pi `mscc 1.0.117`.
- [ ] `MSCC-AV.exe` starts and its title bar shows `1.8.0`. `MSCC-Remote.exe` opens.
- [ ] `utilities` holds both VC++ x86 installers; `Black Pill Firmware` holds the `.cmd` and the `.ps1`; `factory\README.md` opens.
- [ ] Open `docs\manuals\MSCC-Software-Versions-Addendum.pdf`: it says Kit R12-13-0 and the new file names.

**E. Push, then the other machines**
- [ ] When D passes, **push from Shack** (Build never pushes).
- [ ] stew-HP: pull, then Build runs the cmd-150 verify order (or skip it and go straight to the upload below).
- [ ] Pi: pull, then Build runs the cmd-151 verify order (or skip it).
- [ ] Every Build commit is pushed before the GitHub release is created, so the release (target `main`) holds `releases/R12-13-0-NOTES.md`.

**F. The GitHub release, by hand**
- [ ] On Shack: move `releases\windows-mscc-av\mscc-avalonia-R12-02-0-install.exe` and `mscc-avalonia-R12-03-0-install.exe` to `releases\_old\`. Move the new installer from `testing\windows` to `releases\windows-mscc-av\mscc-av-R12-13-0-install.exe`. Delete the older test installers (R12-11-0 to R12-12-2) from `testing\windows`.
- [ ] Create release **R12-13-0** (title `R12-13-0`, target `main`). Paste the body from `releases/R12-13-0-NOTES.md`.
- [ ] Upload from Shack: `mscc-av-R12-13-0-install.exe`, `HF_SWR_R4_3.ino.bin`, `LF_SWR_R4_3.ino.bin`.
- [ ] Upload from stew-HP: `mscc_1.0.118_amd64.deb`, `mscc-av_1.8.0-5_amd64.deb`.
- [ ] Upload from the Pi: `mscc_1.0.117_arm64.deb`, `mscc-av_1.8.0-5_arm64.deb`.
- [ ] The release page lists all seven files.
- [ ] Tell JP (Mac port) to sync his fork when the release is out.
