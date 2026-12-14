# cmd-149 report

Windows half of kit R12-13-0. Shack only. Commit only. Stopped after step 9.

One fact from step 8.7 is up front. Step 0 listed `testing\windows\mscc-av-R12-13-0-install.exe` at 143,982,507 bytes, 2026-12-13 18:26:08. Step 8 lists the other five installers only. That file is absent. The folder LastWriteTime is 2026-12-13 18:50. No command in this order wrote `testing\windows`. The other five files match step 0. See step 8.7 and Ask Stew.

## Step 0

`git log -1 --format=%s`

```
cmd-149: brief - R12-13-0 release, Windows (Shack)
```

`git rev-parse HEAD~1`

```
36476e0119350020b523994b854a495b96212fea
```

`git branch --show-current` was `main`. `git status --short` printed nothing. `git ls-files -v source/client/Avalonia.aip` starts with `S`.

`git log --oneline -8` at step 0:

```
0c06de1 cmd-149: brief - R12-13-0 release, Windows (Shack)
36476e0 Wish list: MSCC-Remote shares MSCC-AV runtime; smaller update package
aaa2775 cmd-148: report
7b63ac6 cmd-148: remove leftover binaries and copies
5113505 cmd-148: docs pass - MSCC-AV names, current versions, meter setup, Apache 2.0 line
89d291b cmd-148: restore VC++ x86 runtimes, Black Pill bootloader script and factory README in the MSCC-AV Windows package
70dfd97 cmd-148: brief - restore MSCC-AV package files, docs pass, cleanup
0e1505f Add Apache 2.0 LICENSE and NOTICE (Copyright Multus SDR, LLC and contributors)
```

Get-Process for MSCC-AV, MSCC.Avalonia, MSCC-Remote, ms-sdr-MKII, mscc-recv, and Mscc-trans printed nothing.

Step 0.4: a 9.x SDK was present (9.0.314 and 10.0.401). `build\publish-win-x64.ps1` and `build\deploy-to-working-folder.ps1` exist. Python 3 with `import markdown` succeeded. `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` exists. This continuation rechecked `import markdown` (markdown-ok) and Edge by the PDF write.

Step 0.5: `kit-versions.md` said `kit=R12-02-0` and `gui=1.8.0` before the edit.

Step 0.6, each held:

- Ubuntu `source/servers-linux/packaging/mscc/packaging/DEBIAN/control` Version 1.0.118
- Pi `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` Version 1.0.117
- `source/client/packaging/mscc-av/DEBIAN/control` Version 1.8.0-5
- `MSCC.Avalonia.csproj` `<Version>1.8.0</Version>`
- VERSION_MINOR: Windows ms-sdr 221, recv 161, trans 168; Ubuntu ms-sdr 217, recv 161, trans 168; Pi ms-sdr 227, recv 161, trans 168

Step 0.7. SHA256 of each exe matched between `source\servers-windows\output` and `C:\mscc-av`. `findstr /C:"MSCC-VERSION"` on the `C:\mscc-av` copies read `ms-sdr 3.221`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`.

| File | Bytes | Time | SHA256 |
|---|---:|---|---|
| ms-sdr-MKII.exe | 400896 | 2026-12-11 16:18:37 | DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A |
| mscc-recv.exe | 260608 | 2026-12-12 14:29:12 | 227F477E72DC501EF528D393F9961BC3FE83C97FC0DFB7E14ADC361918BC21C0 |
| Mscc-trans.exe | 273408 | 2026-12-12 14:29:21 | 35AA0242A96E1DA13252C8E5E84D3431FA5D500F13DB43A9C414AC9292E63C3A |

Step 0.8. `C:\mscc-av` had 317 files, 213,657,947 bytes. The first README line was `# MSCC-AV kit R12-02-0`. SHA256 manifest written to `%TEMP%\cmd149-before.csv` (header plus 317 files).

Step 0.9, read-only:

```
AppVersion=1.8.0+159677a360549f640b06af334730e0674c4a0f33
SetupFolder=..\..\testing\windows
SetupFileName=mscc-av-R12-12-2-install
SourceDir=C:\mscc-av
SourceDirFiles=313
```

`(Get-Item source\client\Avalonia.aip).LastWriteTime` was 2026-12-12T19:38:34.3369875-05:00.

Folder LastWriteTime at step 0:

- `C:\mscc-net9` 2026-12-09T12:46:39.7989300-05:00
- `C:\mscc-avalonia` 2026-12-02T18:31:55.7394881-05:00
- `C:\mscc-av` 2026-12-12T15:04:31.2496243-05:00

Step 0.10 `testing\windows`:

| Name | Bytes | Time |
|---|---:|---|
| mscc-av-R12-11-0-install.exe | 76516990 | 2026-12-11 17:07:55 |
| mscc-av-R12-11-1-install.exe | 76517014 | 2026-12-11 18:04:50 |
| mscc-av-R12-12-0-install.exe | 76517650 | 2026-12-12 09:35:06 |
| mscc-av-R12-12-1-install.exe | 76520183 | 2026-12-12 14:32:28 |
| mscc-av-R12-12-2-install.exe | 121459189 | 2026-12-12 15:59:57 |
| mscc-av-R12-13-0-install.exe | 143982507 | 2026-12-13 18:26:08 |

## Step 6b

Commit `4bc3be6617b3a46b6187272be8ff9636381cb9bd`

Message: `cmd-149: kit R12-13-0 - kit-versions, release notes, install docs, addendum`

`git diff --stat HEAD~1` of that commit:

```
 .mscc-coord/MSCC-WHERE-THINGS-LIVE.md            |   8 +--
 AGENTS.md                                        |   2 +-
 CLAUDE.md                                        |   2 +-
 INSTALL-UBUNTU.md                                |   4 +-
 README.md                                        |   2 +-
 docs/manuals/MSCC-Software-Versions-Addendum.md  |  14 ++---
 docs/manuals/MSCC-Software-Versions-Addendum.pdf | Bin 104662 -> 105413 bytes
 releases/R12-13-0-NOTES.md                       |  66 +++++++++++++++++++++++
 releases/pi-arm64/INSTALL.md                     |   8 +--
 releases/pi-arm64/README.md                      |   6 +--
 releases/ubuntu-amd64/CHANGELOG.md               |  10 +++-
 releases/ubuntu-amd64/INSTALL.md                 |   8 +--
 releases/ubuntu-amd64/README.md                  |   2 +-
 releases/ubuntu-amd64/install-mscc.sh            |  11 ++--
 releases/windows-mscc-av/README.md               |   2 +-
 source/client/README.md                          |   2 +-
 source/client/build/README.md                    |   2 +-
 source/client/kit-versions.md                    |   8 +--
 source/servers-linux/README.md                   |   2 +-
 19 files changed, 119 insertions(+), 40 deletions(-)
```

`git status --short` before the commit listed only those paths. Nothing under `source/client/src`, no `.aip`, no server tree.

`git ls-files --eol` for the three CRLF files, after the edits and before the commit:

```
i/lf    w/crlf  docs/manuals/MSCC-Software-Versions-Addendum.md
i/lf    w/crlf  releases/ubuntu-amd64/CHANGELOG.md
i/lf    w/crlf  source/servers-linux/README.md
```

The working-tree ending stayed CRLF. The index stays LF under `core.autocrlf=true`. The LF files stayed LF. Git printed the usual "LF will be replaced by CRLF the next time Git touches it" warning on add. The working-tree files were left as they were.

`install-mscc.sh` mode is `100644`.

## Step 1

`kit`, `ubuntu-servers`, and `pi-servers` changed. Two meter lines were added. `windows-servers`, `psoc-firmware`, and `keyer-firmware` stayed byte for byte. `gui=1.8.0` stayed.

```
kit=R12-02-0
kit=R12-13-0
ubuntu-servers=mscc 1.0.117 and mscc-avalonia 1.8.0-3; ms-sdr 3.217, recv 3.158, trans 3.164
ubuntu-servers=mscc 1.0.118 and mscc-av 1.8.0-5; ms-sdr 3.217, recv 3.161, trans 3.168
pi-servers=mscc 1.0.116 and mscc-avalonia 1.8.0-3; ms-sdr 3.227, recv 3.160, trans 3.167
pi-servers=mscc 1.0.117 and mscc-av 1.8.0-5; ms-sdr 3.227, recv 3.161, trans 3.168
swr-meter-hf=R4.3
swr-meter-lf=R4.3
```

## Step 2 before and after

```
CLAUDE.md: - Kit **R12-02-0**
CLAUDE.md: - Kit **R12-13-0**
AGENTS.md: kit **R12-02-0**
AGENTS.md: kit **R12-13-0**
README.md: Kit **R12-02-0** and the rows
README.md: Kit **R12-13-0** and the rows
source/client/README.md: (R12-02-0)
source/client/README.md: (R12-13-0)
source/client/build/README.md: The kit number starts at R12-02-0.
source/client/build/README.md: The current kit is R12-13-0.
MSCC-WHERE-THINGS-LIVE.md line 7: kit **R12-02-0**
MSCC-WHERE-THINGS-LIVE.md line 7: kit **R12-13-0**
MSCC-WHERE-THINGS-LIVE.md line 15: | Kit number | `R12-02-0` in `source/client/kit-versions.md` |
MSCC-WHERE-THINGS-LIVE.md line 15: | Kit number | `R12-13-0` in `source/client/kit-versions.md` |
MSCC-WHERE-THINGS-LIVE.md line 46: `kit-versions.md` records Ubuntu servers as `mscc 1.0.117` and `mscc-avalonia 1.8.0-3` (renamed mscc-av from the next kit).
MSCC-WHERE-THINGS-LIVE.md line 46: `kit-versions.md` records Ubuntu servers as `mscc 1.0.118` and `mscc-av 1.8.0-5`.
MSCC-WHERE-THINGS-LIVE.md line 60: `kit-versions.md` records Pi servers as `mscc 1.0.116` and `mscc-avalonia 1.8.0-3`. Stew owns this tree. PSoC and Keil builds stay on Shack.
MSCC-WHERE-THINGS-LIVE.md line 60: `kit-versions.md` records Pi servers as `mscc 1.0.117` and `mscc-av 1.8.0-5`. Stew owns this tree. PSoC and Keil builds stay on Shack.
```

## Remaining R12-02-0 hits

`git grep -n "R12-02-0" -- . ":!.mscc-coord" ":!archive" ":!releases/R12-03-0-NOTES.md" ":!releases/windows-legacy-wpf"`

```
releases/ubuntu-amd64/CHANGELOG.md:18:## R12-02-0 update -- mscc 1.0.117 / mscc-avalonia 1.8.0-3 -- 2026-12-03
releases/ubuntu-amd64/CHANGELOG.md:24:## R12-02-0 — mscc 1.0.115 / mscc-avalonia 1.8.0-2 — 2026-12-02
releases/windows-mscc-av/README.md:5:Current file: `mscc-av-R12-13-0-install.exe` (kit R12-13-0, MSCC-AV 1.8.0). Earlier kits in this folder (`mscc-avalonia-R12-02-0-install.exe` and `mscc-avalonia-R12-03-0-install.exe` and any `mscc-av-*` test installers) move to `releases/_old/`.
```

The two changelog lines are the history headings the brief keeps. The windows README line is the sentence the brief required. `source/servers-rpi/CLAUDE-history.md` had no hit. `docs/NOT-IN-GIT-COPY-LIST.md` had no hit.

## Step 3 install-mscc.sh

`bash -n` through `C:\Program Files\Git\bin\bash.exe` exited 0. The script was not executed. Mode stayed `100644`. The servers glob `mscc_*_amd64.deb` and the servers error text were left as they were. The file has one client error text. That one now names `mscc-av_*_amd64.deb`.

Header:

```
# and the MSCC-AV client package (mscc-av_*_amd64.deb; mscc-av replaces
# mscc-avalonia on install). INSTALL.md describes the same two apt lines.
```

Lookup:

```
CLIENT_DEB="$(newest 'mscc-av_*_amd64.deb')"
if [[ -z "$CLIENT_DEB" ]]; then
  CLIENT_DEB="$(newest 'mscc-avalonia_*_amd64.deb')"
fi
```

Client error:

```
echo "ERROR: no mscc-av_*_amd64.deb in $(pwd). Use --servers-only to skip the client." >&2
```

Ubuntu and Pi text now name mscc 1.0.118 / mscc-av 1.8.0-5 and mscc 1.0.117 / mscc-av 1.8.0-5. The changelog gained a `## R12-13-0` section above the existing R12-02-0 history. Sentences that said "renamed mscc-av from the next kit" now say mscc-av replaces mscc-avalonia on install.

## Release notes

`releases/R12-13-0-NOTES.md` is new, LF, no BOM. Intro is the sentence the brief set. `git log --format="%h %s" c3c1d07..HEAD -- source/client/src` listed:

```
159677a cmd-147: add MSCC-Remote server start/stop window to the MSCC-AV Windows package
888fa4b cmd-141: Favorites column headers use the row text color (UiInputTextBrush)
76724e9 cmd-139: Remote audio PortAudio lock; filters follow VFO and band; GEN off-band filter slot
c71b54a cmd-137: per-band filter save fix (buttons, startup tune order, close save)
df401cf cmd-135: MSCC-AV client names, settings folder copy, exe name
```

No extra user-visible client commit. The brief also names cmd-135 hashes `09d5368`, `7861202`, and `db53130`. Those three are not in that `source/client/src` log, so no extra bullet was added.

1. The client is called MSCC-AV (`MSCC-AV.exe`, `C:\mscc-av`, installer, menu, Linux package `mscc-av` replaces `mscc-avalonia`). First start copies settings from `%LocalAppData%\MSCC-Avalonia` to `%LocalAppData%\MSCC-AV` and leaves the old settings folder. `C:\mscc-avalonia` stays on disk. From cmd-135 (`df401cf`).
2. Windows servers keep data in `%LocalAppData%\MSCC-AV\server`. From cmd-136.
3. Lo/Hi/CW saved per band on the buttons and on close (cmd-137 `c71b54a`). Filters follow the active VFO and the band, and one GEN slot covers every frequency outside the ham bands (cmd-139 `76724e9`). Favorites headers use the row text color (cmd-141 `888fa4b`).
4. Pressing Remote audio no longer crashes MSCC-AV on Linux. From cmd-139 (`76724e9`).
5. A failed reopen of the receive or transmit I/Q stream froze the spectrum and waterfall, or left transmit with no I/Q, until the next good switch. Recv 3.161 and trans 3.168 keep the I/Q stream open. Pi package mscc 1.0.117 (cmd-144), Ubuntu package mscc 1.0.118 (cmd-145), Windows recv and trans (cmd-146 `6203b57`).
6. `MSCC-Remote.exe` has Start servers, Stop servers, Restart servers, and Status. `Start-MsccServers.bat` still starts them from a command line. From cmd-147 (`159677a`).
7. The two VC++ x86 installers are back in `utilities`. `stm32-bootloader-flash.ps1` is back so `stm32-bootloader-flash.cmd` works. `factory\README.md` is rewritten for MSCC-AV and included (cmd-148 `89d291b`). Old test files and leftover copies were removed (cmd-148 `7b63ac6`).
8. Apache License 2.0, Copyright Multus SDR, LLC and contributors. `LICENSE` and `NOTICE`. From `0e1505f`.
9. Linux package `mscc-av` 1.8.0-4 ships the filter and Remote audio fixes (cmd-139 `022c52d`). Revision 1.8.0-5 states no change to the client source (cmd-142 `40dd2a4`).

The FM button stays `IsEnabled="False"`, so the grayed-out FM line stays. The Utilities / offline kit line stays. RADE and the smaller update package are listed as wish-list items.

## Addendum PDF

`python docs\manuals\make-addendum-pdf.py` printed `wrote` and exited 0.

`docs\manuals\MSCC-Software-Versions-Addendum.pdf` is 105,413 bytes (was 104,662). LastWriteTime 2026-12-13T18:55:48.5574246-05:00.

`pypdf` is not installed. `pdftotext` is not on PATH. text not extracted; Stew opens the PDF.

A page read of the new PDF shows `Kit R12-13-0` and `mscc-av-R12-13-0-install.exe` on page 1, with recv 3.161 and trans 3.168 on all three columns, and the new I/Q sentence. The "not yet tested on the air" paragraph is still there.

## Step 7

Process check before publish, before PathCheck, and before deploy: nothing running.

Publish (`publish-win-x64.ps1`) exited 0. Nine existing warnings, zero errors: CS8602 at UdpRadioService.cs 386 and 445, CS8625 at UdpRadioTransport.cs 292, CS0162 at UdpRadioService.cs 1789, 1845, and 2387, CS0067 AmpCurrentReported and AmpTempReported, CS0414 MainViewModel._suppressAlcCommand. Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
  MSCC-Remote:        C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-remote   (single file; deploy copies it)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
PUBLISH_EXIT=0
```

`-PathCheck -NoShortcut` exited 0. Every required path existed. One expected warning, because `SourceDir` is already `C:\mscc-av` and `SetupFileName` is still the previous kit:

```
WARNING: Avalonia.aip still has mscc-av-R12-12-2-install; Stew edits it by hand
target=C:\mscc-av (not written)
shortcut=skipped
PathCheck: PASS
PATHCHECK_EXIT=0
```

Deploy `-NoShortcut` exited 0. No `-Target`. Shortcut skipped. Last lines:

```
Shortcut: skipped.

Deploy summary
Files copied: 317
Files removed: 0
Bytes freed: 0
Kit: R12-13-0
GUI: 1.8.0
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Remote launcher copied: MSCC-Remote.exe, mscc-remote.ico
Target: C:\mscc-av
DEPLOY_EXIT=0
```

## Step 8

1. `C:\mscc-av` has 317 files, 213,657,926 bytes. Step 0.8 was 317 files, 213,657,947 bytes. The 21-byte change is the text and the rebuilt client files below.

2. `C:\mscc-av\README.md` and `RELEASE-NOTES.md` both start with `# MSCC-AV kit R12-13-0`. The table rows read Ubuntu `mscc 1.0.118 and mscc-av 1.8.0-5` and Pi `mscc 1.0.117 and mscc-av 1.8.0-5`. First 12 lines of README:

```
# MSCC-AV kit R12-13-0

| Component | Version |
|---|---|
| GUI | 1.8.0 |
| Windows servers | no VERSIONINFO; source/servers-windows/output/; ms-sdr 3.221; ms-sdr-MKII.exe 2026-12-11 16:18:37; mscc-recv.exe 2026-12-12 14:29:12; Mscc-trans.exe 2026-12-12 14:29:21; recv 3.161, trans 3.168 |
| Pi servers | mscc 1.0.117 and mscc-av 1.8.0-5; ms-sdr 3.227, recv 3.161, trans 3.168 |
| Ubuntu servers | mscc 1.0.118 and mscc-av 1.8.0-5; ms-sdr 3.217, recv 3.161, trans 3.168 |
| PSoC firmware | Geminus-Legacy 5.154, Geminus-MKII 2.156, Proficio-Legacy 1.237, Proficio-MKII-ATU 4.247, Proficio-MKII-PTT 3.246, Ultimus-Legacy 6.237, Ultimus-MKII-ATU 7.247, Ultimus-MKII-PTT 8.246 |
| Keyer firmware | Keyer-MCU-app-20261126 / Keyer-MCU-full-20261126 |

## Install
```

`RELEASE-NOTES.md` has the same first 11 lines and then a blank line. `README.md` LastWriteTime is 2026-12-13T18:57:18.6088165-05:00.

3. The three server exes in `C:\mscc-av` match `source\servers-windows\output` SHA256 and the step 0.7 tags (ms-sdr 3.221, sdrcore-recv 3.161, sdrcore-trans 3.168). Same hashes as the table in step 0.7.

4. After manifest versus `%TEMP%\cmd149-before.csv`: 317 and 317. Six files differ. `MSCC-AV.deps.json` did not differ. No file was added or removed.

```
CHANGED MSCC.Core.dll
CHANGED MSCC-AV.dll
CHANGED MSCC-AV.exe          F52B2CAD831F10072165785792084ED0EA11A335AEFDAC864BC4C7FF8288AFFE  (222720 bytes, 2026-12-13T18:56:41)
CHANGED MSCC-Remote.exe      A632468CE103E6C44902D2463B241AD83A6815A433CD3105F042DF793F387C4F  (50456774 bytes, 2026-12-13T18:56:55)
CHANGED README.md
CHANGED RELEASE-NOTES.md
```

New SHA256 of the other rebuilt files: `MSCC-AV.dll` 3760823A1625A17C63250E6DD7DF13B3BCA23A858856E888BB82E728A812949E, `MSCC.Core.dll` 3033E1129031051D7C8A20D4A95EB9E57D20482B6665D74DFAE028B670C41880.

The three server exes and every file under `PSoC Firmware`, `Keyer Firmware`, `Black Pill Firmware`, `utilities`, `factory`, and `init-files` are identical, including both VC++ x86 installers. Both manifests were deleted after the compare.

5. Present in `C:\mscc-av`: `utilities\vc_redist.x86.exe` (13,767,776), `utilities\vcredist_x86.exe` (8,993,744), `Black Pill Firmware\stm32-bootloader-flash.ps1` (3,861), `factory\README.md` (2,788), `MSCC-Remote.exe` (50,456,774), `mscc-remote.ico` (65,474).

6. Get-Process for the six names printed nothing. `C:\mscc-net9` and `C:\mscc-avalonia` LastWriteTime match step 0. `C:\mscc-av` folder LastWriteTime is still 2026-12-12T15:04:31.2496243-05:00 because deploy overwrote files and removed none. The files inside were written, as the README time above shows. `git status --short` printed nothing after deploy. The five `.aip` lines and the `.aip` LastWriteTime match step 0.9. `git ls-files -v` still starts with `S`.

7. `testing\windows` now:

| Name | Bytes | Time |
|---|---:|---|
| mscc-av-R12-11-0-install.exe | 76516990 | 2026-12-11 17:07:55 |
| mscc-av-R12-11-1-install.exe | 76517014 | 2026-12-11 18:04:50 |
| mscc-av-R12-12-0-install.exe | 76517650 | 2026-12-12 09:35:06 |
| mscc-av-R12-12-1-install.exe | 76520183 | 2026-12-12 14:32:28 |
| mscc-av-R12-12-2-install.exe | 121459189 | 2026-12-12 15:59:57 |

`mscc-av-R12-13-0-install.exe` from step 0 is absent. `Test-Path` is false. The folder LastWriteTime is 2026-12-13 18:50, which is before the PDF write (18:55) and before publish and deploy. No command in this order created, copied, or deleted a file in `testing\windows`.

## Not done, and why

- No push, no pull, no GitHub release. Stew pushes.
- `source/client/Avalonia.aip` was read in step 0.9 and by PathCheck. It was not edited. Stew sets `SetupFileName` and compiles.
- No installer was copied into `releases\` or `testing\`.
- stew-HP (cmd-150) and the Pi (cmd-151) are later orders. No deb was rebuilt.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 70 still says the four Visual C++ redistributables are ignored and are not in the MSCC-AV kit. This order had no anchor for that line, so it was left as it is. cmd-148 put the two x86 installers back in the kit.

## Ask Stew

- The addendum sentence stays as written: "Windows servers 3.221 / 3.161 / 3.168: they now have the Pi features below (FM, session release, SWR over CAT, CW carrier, mic buffer); not yet tested on the air."
- No client commit in `c3c1d07..HEAD -- source/client/src` was left out of the notes.
- `testing\windows\mscc-av-R12-13-0-install.exe` (143,982,507 bytes, 18:26) is already gone. Checklist B says to delete that pre-brief copy before compile. There is no file of that name left to delete. The other five test installers are unchanged.
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 70 still says the VC++ redistributables are ignored and are not in the kit. The kit now has the two x86 installers. Say if a later order should correct that line.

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
