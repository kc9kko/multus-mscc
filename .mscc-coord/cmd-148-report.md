# cmd-148 report

Shack. Commit only. No push.

## Step 0 pre-check

`git remote get-url origin`

```
https://github.com/N8VET/multus-mscc.git
```

`git log -1 --format=%s` (HEAD before this order's commits):

```
cmd-148: brief - restore MSCC-AV package files, docs pass, cleanup
```

`git rev-parse HEAD~1` at that point:

```
0e1505f1ecede39a449a86da8fe0d8108198db09
```

`git log --oneline -6`:

```
70dfd97 cmd-148: brief - restore MSCC-AV package files, docs pass, cleanup
0e1505f Add Apache 2.0 LICENSE and NOTICE (Copyright Multus SDR, LLC and contributors)
5b4fcce Move license note for Ron to mscc-station
69f67ad Note for Ron: Apache 2.0 license for multus-mscc, OK requested
e64c4f6 cmd-147: report
159677a cmd-147: add MSCC-Remote server start/stop window to the MSCC-AV Windows package
```

`git status -sb`: `## main...origin/main [ahead 1]`. Not behind. `git status --short` was empty. `git diff --stat -- source/client/Avalonia.aip` was empty. No MSCC-AV, MSCC.Avalonia, MSCC-Remote, ms-sdr-MKII, mscc-recv, or Mscc-trans process.

Step 0.6 records, before publish:

| Path | Size | Time | SHA256 |
|---|---:|---|---|
| `C:\mscc-av\MSCC-AV.exe` | 222720 | 2026-12-12T15:03:59.9905023-05:00 | 4930F8908AF14F1E2236C252727F9E08E06379339EC91C37C93B270FF7B44746 |
| `C:\mscc-av\MSCC-Remote.exe` | 50456775 | 2026-12-12T15:04:14.8438946-05:00 | A172975DF13865766B7C57F11974C5D7FC4CD65DD8F14AA98000DB46EBEF2328 |
| `C:\mscc-av\ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A |
| `C:\mscc-av\mscc-recv.exe` | 260608 | 2026-12-12T14:29:12.0832035-05:00 | 227F477E72DC501EF528D393F9961BC3FE83C97FC0DFB7E14ADC361918BC21C0 |
| `C:\mscc-av\Mscc-trans.exe` | 273408 | 2026-12-12T14:29:21.9492362-05:00 | 35AA0242A96E1DA13252C8E5E84D3431FA5D500F13DB43A9C414AC9292E63C3A |

`C:\mscc-av` then: 313 files, 190889782 bytes. The four restored paths were absent. `C:\mscc-net9\MSCC-Remote.exe`: 222208 bytes, 2026-10-31 15:13:30.

`source/client/Avalonia.aip` (read only, unchanged by this order):

```
SetupFileName=mscc-avalonia-R12-03-0-install
SourceDir=C:\mscc-avalonia
SourceDirFiles=331
SourceDirSize=163476809
```

`source/servers-linux/packaging/mscc/build-deb.sh` was read before the stub was removed. Line 28 is `INIT_SRC="$SERVERS/init-files"`. Lines 84-87 remove the package `init-files` directory and recreate it. Line 370 is `cp -a "$INIT_SRC/." "$PKG/usr/share/mscc/init-files/"`. The packaging stub is not what the package ships.

## Three commits

1. `89d291bff09f44be887bf0da80ffbfbd60efa856` `cmd-148: restore VC++ x86 runtimes, Black Pill bootloader script and factory README in the MSCC-AV Windows package`

```
 source/client/build/README.md                    |  2 ++
 source/client/build/deploy-to-working-folder.ps1 | 15 ++++++++----
 source/client/build/stage-mscc-av-installer.ps1  | 29 ++++++++++--------------
 source/client/installer/README.md                |  1 +
 4 files changed, 26 insertions(+), 21 deletions(-)
```

2. `511350527bd0f20cd9bece84b09808ecb9e9c31e` `cmd-148: docs pass - MSCC-AV names, current versions, meter setup, Apache 2.0 line`

```
 .mscc-coord/MSCC-WHERE-THINGS-LIVE.md              |   8 +-
 .mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md        |  34 +++---
 AGENTS.md                                          |   2 +-
 CLAUDE.md                                          |   2 +-
 INSTALL-UBUNTU.md                                  |   4 +-
 README.md                                          |   4 +-
 docs/manuals/MSCC-Software-Versions-Addendum.md    |  26 +++--
 docs/manuals/MSCC-Software-Versions-Addendum.pdf   | Bin 104463 -> 104662 bytes
 docs/manuals/README.md                             |   3 +-
 factory/README.md                                  |   8 +-
 releases/R12-03-0-NOTES.md                         |  16 +--
 releases/swr-meter-lf/README.md                    |   4 +-
 releases/ubuntu-amd64/INSTALL.md                   |   2 +-
 releases/ubuntu-amd64/README.md                    |   2 +-
 releases/ubuntu-amd64/install-mscc.sh              | 120 +++++++++------------
 releases/windows-legacy-wpf/INSTALL.md             |   2 +-
 releases/windows-mscc-av/README.md                 |  14 ++-
 source/client/README.md                            |   2 +-
 source/client/TESTING.md                           |   6 +-
 source/servers-linux/README.md                     |   2 +-
 source/servers-linux/init-files/mscc.ini           |   4 +-
 .../packaging/usr/share/mscc/init-files/mscc.ini   |   7 --
 source/servers-windows/README.md                   |   2 +-
 swr-meter/HF/README.md                             |   6 +-
 swr-meter/LF/README.md                             |   6 +-
 swr-meter/README.md                                |  10 +-
 swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt          |  26 ++---
 27 files changed, 159 insertions(+), 163 deletions(-)
```

3. `7b63ac6109a03429277662a05f662226f0275c47` `cmd-148: remove leftover binaries and copies`

```
 17 files changed, 0 insertions(+), 0 deletions(-)
```

Seventeen `D` lines: `source/servers-windows/ms-sdr-MKII/source/stew.zip` (15744 bytes) and the eight files in each of `source/servers-windows/SDRcore-recv/libs - Copy` and `source/servers-windows/SDRcore-trans/libs - Copy` (`libpthreadGC2.a`, `libpthreadGCE2.a`, `portaudio_static_x86.lib`, `portaudio_x86.lib`, `pthreadVC2.dll`, `pthreadVC2.lib`, `pthreadVCE2.lib`, `pthreadVSE2.lib`). `git status --short` after the three commits was empty.

## Part 1 lines changed

Both scripts parsed with 0 errors. Working-tree endings stayed LF.

`deploy-to-working-folder.ps1`:

- Header comment added: `The kit also ships utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.`
- PathCheck shows `utility:vc_redist.x86.exe`, `utility:vcredist_x86.exe`, and `blackpill-script`.
- Before `Read-KitMap`, the script throws if either x86 installer is missing from `source\firmware\utilities`.
- The factory copy loop no longer returns on `README.md`.
- `Test-ForbiddenPayloadName` now forbids only `vcredist_x64.exe` and `vc_redist.x64.exe`, forbids `*.ps1` except `stm32-bootloader-flash.ps1`, and still forbids `*.pdb` and `README.md`. The x64 `Add-Removal` lines were left.

`stage-mscc-av-installer.ps1`:

- Header comment added: `The stage includes utilities\vc_redist.x86.exe, utilities\vcredist_x86.exe, Black Pill Firmware\stm32-bootloader-flash.ps1 and factory\README.md.`
- `Test-ForbiddenName` no longer forbids the two x86 installers. `*.ps1` is forbidden except `stm32-bootloader-flash.ps1`. `README.md` stays forbidden. The two x64 names stay forbidden.
- `Add-Planned` skips the forbidden-name walk when the relative path is `factory\README.md`.
- `Add-Tree` no longer skips `factory\README.md`.
- The audit allows `Black Pill Firmware\stm32-bootloader-flash.ps1` and `factory\README.md`, and the final scan does the same.

`source/client/build/README.md`: one paragraph before the kit-versions sentence. It names the two x86 installers, `stm32-bootloader-flash.ps1`, and `factory\README.md`, and says the x64 installers and all other scripts stay out.

`source/client/installer/README.md`: one bullet added: `` `utilities\vc_redist.x86.exe`, `utilities\vcredist_x86.exe`, `Black Pill Firmware\stm32-bootloader-flash.ps1` and `factory\README.md`. ``

Left as they were, and now beside that bullet: the same file still says "No redistributable setup is staged or run", "The four VC++ redistributable exes in `utilities\` are not staged", and "without `factory\README.md`". `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 70 still says the four Visual C++ redistributables are ignored and are not in the MSCC-AV kit. This order did not name those sentences.

## Part 2 (D1-D18)

Each item was done. `bash` was not on PATH, so `bash -n` was not run. `install-mscc.sh` is LF only (zero byte 13). `git ls-files --eol` shows `i/lf w/lf` for it.

- D1 `swr-meter/README.md`: HF and LF sources are `HF/HF_SWR_R4_3/` and `LF/LF_SWR_R4_3/`, images are the R4.3 bins, and a Setup section has the three meter points. Done.
- D2 `swr-meter/HF/README.md`: open `HF_SWR_R4_3/`, image `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin`, plus the Arduino pin sentence. Done.
- D3 `swr-meter/LF/README.md`: same pattern for `LF_SWR_R4_3` and `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`. Done.
- D4 `releases/swr-meter-lf/README.md`: current file `LF_SWR_R4_3.ino.bin` (R4.3), dated 2026-12-03 from the bin's LastWriteTime, source `swr-meter/LF/LF_SWR_R4_3/`. HF release README left as it was. Done.
- D5 `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt`: context, the GUI-direct line, the meter-setup lines, and the bottom line now say UDP JSON on port 6999, ms-sdr ingest, no client meter box, and the three setup points. `SWR_METER_TO_GUI` says default 1, 0 = log only. Opcode tables, JSON fields, and the key list stayed. CRLF kept. Done.
- D6 `CLAUDE.md`, `AGENTS.md`, `README.md`: `HF/HF_SWR_R4_2` became `HF/HF_SWR_R4_3` and `LF/LF_SWR_R4_1` became `LF/LF_SWR_R4_3`. `source/servers-rpi/CLAUDE.md` was not edited. Done.
- D7 `docs/manuals/MSCC-Software-Versions-Addendum.md`: title `**Kit R12-02-0** · 2026-12-13`, downloads URL is the N8VET releases page, installers and program numbers match `kit-versions.md` (Windows 3.221 / 3.161 / 3.168, Pi 3.227 / 3.160 / 3.167, Ubuntu 3.217 / 3.158 / 3.164, client MSCC-AV 1.8.0), Pi Zero row and the "Ubuntu packages: not in this release" line removed, Windows paragraph rewritten, file paths are `C:\mscc-av`. Radio firmware and keyer rows left. CRLF kept. Done.
- D8 `factory/README.md`: three `%LocalAppData%\MSCC-NET9\` became `%LocalAppData%\MSCC-AV\server\`, `C:\mscc-net9\factory\` became `C:\mscc-av\factory\`, `(WPF and Avalonia)` became `(MSCC-AV)`. `Select-String` for `NET9|mscc-net9|WPF|Avalonia` printed nothing. CRLF kept. Done.
- D9 `releases/windows-mscc-av/README.md`: rewritten to the brief text. The installer name stays the placeholder `mscc-av-<kit>-install.exe`. Done.
- D10 `releases/windows-legacy-wpf/INSTALL.md` line 7: `Windows MSCC-AV: [`../windows-mscc-av/`](../windows-mscc-av/).` Done.
- D11 `docs/manuals/README.md`: added the MSCC-AV Windows install row and renamed the existing row to the legacy WPF kit. Done.
- D12 `source/servers-linux/init-files/mscc.ini` lines 11-12: the two `SWR_METER_TO_GUI` comments now say the default is 1 and 0 is log only. Lines 8-10 and 13-15 stayed, including `SWR_METER_IP=192.168.1.50`. CRLF kept. Done.
- D13 `releases/ubuntu-amd64/install-mscc.sh`: rewritten to install both debs, with the world-readable staging directory, `--reinstall`, and `--servers-only`. LF only. `INSTALL.md` section 2 now says to run `./install-mscc.sh` or the two apt lines (`mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.8.0-3_amd64.deb`). `README.md` last sentence names `install-mscc.sh` as installing both packages. Done. `bash -n` was not run because `bash` is not on PATH.
- D14 `INSTALL-UBUNTU.md` and `source/servers-linux/README.md`: `mscc_1.0.102_amd64.deb` became `mscc_1.0.117_amd64.deb` and `mscc-avalonia_1.7.08_amd64.deb` became `mscc-avalonia_1.8.0-3_amd64.deb`. Done.
- D15 `releases/R12-03-0-NOTES.md`: Avalonia product wording became MSCC-AV, the Windows installer name became `mscc-av-R12-03-0-install.exe` (three places), and `C:\mscc-avalonia` became `C:\mscc-av`. Package name `mscc-avalonia` and kit `R12-03-0` stayed. The `releases/windows-avalonia/README.md` link on line 42 was not in this item and was left. Done.
- D16 `source/client/README.md` heading is `# MSCC-AV on Linux (Stew's notes)`. `source/client/TESTING.md`: the three full `MSCC-Grok-Build\Avalonia Migration` paths became `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client`. Line 106 still says `` `Avalonia Migration\publish\linux-arm64\` ``. `source/servers-windows/README.md` line 5 says MSCC-AV is `source/client/`. Done.
- D17 `README.md`: after the archive/docs sentence, `Licensed under Apache 2.0, see [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE).` Done.
- D18 `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`: SWR rows are R4.3, Ubuntu line is `mscc 1.0.117` and `mscc-avalonia 1.8.0-3` (renamed mscc-av from the next kit), Pi line is `mscc 1.0.116` and `mscc-avalonia 1.8.0-3`. `.mscc-coord/MSCC-WISH-LIST-AND-LEFTOVERS.md`: ticked the seven meter files, the addendum, the empty LF R4.1 folder, the `mscc.ini` comment and stub, the Ubuntu install script, `releases/windows-mscc-av/README.md`, the two WHERE-THINGS-LIVE lines, `stew.zip`, and the two `libs - Copy` items. The Linux/Pi DLL items and the archive DLL item stayed unticked. Done.

The packaging stub `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/init-files/mscc.ini` was removed in this commit (`git rm`), not during the ini edit.

Grep after D1-D18, each printed nothing (exit 1):

- `git grep -n -i "MSCC-NET9\|mscc-net9" -- factory/README.md releases/windows-mscc-av/README.md releases/ubuntu-amd64`
- `git grep -n "HF_SWR_R4_2\|LF_SWR_R4_1" -- swr-meter README.md CLAUDE.md AGENTS.md releases`
- `git grep -n "3\.219\|3\.215" -- docs/manuals/MSCC-Software-Versions-Addendum.md`

Addendum PDF was rebuilt. `python -c "import markdown"` printed `markdown-ok`. `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` exists. The x64 Edge path does not. `python docs\manuals\make-addendum-pdf.py` wrote `docs/manuals/MSCC-Software-Versions-Addendum.pdf` (104463 bytes to 104662 bytes). It was staged with the markdown file.

## Part 3

`git grep -n -i "libs - Copy\|stew\.zip" -- . ":(exclude).mscc-coord"` printed nothing.

Removed in commit 3 (paths above). Neighbouring `libs` folders stayed.

`swr-meter/LF/LF_SWR_R4_1` held 0 files and was removed with `Remove-Item` and no `-Recurse`. `swr-meter/LF/LF_SWR_R4_3` is still there.

### Ask Stew

Tracked `* - Copy.*` files, not removed:

- `archive/wpf/windows-work-tree/mscc-mscc/mscc-initialize/original/mscc-init/sources/main - Copy.c`
- `archive/wpf/windows-work-tree/mscc-mscc/mscc-initialize/original/mscc-init/sources/panadapter - Copy.c`
- `source/firmware/keyer/main - Copy.c`
- `source/servers-linux/ms-sdr/source/comm-port - Copy.c`
- `source/servers-linux/ms-sdr/source/display - Copy.c`
- `source/servers-linux/mscc-init/sources/main - Copy.c`
- `source/servers-linux/mscc-init/sources/panadapter - Copy.c`
- `source/servers-linux/trans/sources/vu - Copy.c`
- `source/servers-rpi/mscc-init-linux/sources/main - Copy.c`
- `source/servers-rpi/mscc-init-linux/sources/panadapter - Copy.c`
- `source/servers-windows/SDRcore-recv/sources/panadapter - Copy.c`
- `source/servers-windows/SDRcore-trans/sources/vu - Copy.c`
- `source/servers-windows/ms-sdr-MKII/source/comm-port - Copy.c`
- `source/servers-windows/ms-sdr-MKII/source/display - Copy.c`
- `source/servers-windows/ms-sdr-MKII/source/old/main - Copy.c`
- `source/servers-windows/mscc-init/sources/main - Copy.c`
- `source/servers-windows/mscc-init/sources/panadapter - Copy.c`

Tracked `*.bak` and `*.bak-*` files, not removed:

- `.mscc-coord/COMMANDS.yaml.bak-20260921-101428` (2234533 bytes)
- `source/firmware/radio-psoc/Proficio-Ultimus-Legacy/Proficio-Legacy.cydsn/cw.c.bak-pre-legacy-din-key`
- `source/servers-linux/ms-sdr/Makefile.bak`
- `source/servers-linux/ms-sdr/source/comm-port.c.bak-pre-md-set`
- `source/servers-linux/ms-sdr/source/extern.h.bak-pre-cw-push`
- `source/servers-linux/ms-sdr/source/extern.h.bak-pre-headless-init`
- `source/servers-linux/ms-sdr/source/main-controller.c.bak-pre-headless-init`
- `source/servers-linux/ms-sdr/source/main-controller.c.bak-pre-single-send`
- `source/servers-linux/ms-sdr/source/main-controller.c.bak-pre-startup-freq`
- `source/servers-linux/ms-sdr/source/main-controller.c.bak-pre-startup-mode`
- `source/servers-linux/ms-sdr/source/main-controller.c.bak-with-cw-push`
- `source/servers-linux/ms-sdr/source/main.c.bak-pre-headless-init`
- `source/servers-linux/ms-sdr/source/main.c.bak-pre-ptt-headless`
- `source/servers-linux/ms-sdr/source/main.c.bak-pre-startup-mode`
- `source/servers-linux/ms-sdr/source/user_controls.c.bak-pre-headless-init`
- `source/servers-linux/trans/Makefile.bak-pre-oboe-resample-20260731-104705`
- `source/servers-linux/trans/sources/input-devices.c.bak-pre-dual-stream`
- `source/servers-linux/trans/sources/main.c.bak-pre-always-dual`
- `source/servers-linux/trans/sources/main.c.bak-pre-dual-stream`
- `source/servers-linux/trans/sources/main.c.bak-pre-oboe-resample-20260731-104705`

Tracked `init.tar`, 92160 bytes each, not removed:

- `source/servers-linux/ms-sdr/init/init.tar`
- `source/servers-rpi/ms-sdr-linux/init/init.tar`
- `source/servers-windows/ms-sdr-MKII/init/init.tar`

Windows DLLs in Linux, Pi, and archive trees, all still tracked, not removed:

- `source/servers-linux/mscc-init/libs/pthreadVC2.dll`
- `source/servers-linux/trans/libs/portaudio_x86.dll`
- `source/servers-linux/trans/libs/pthreadVC2.dll`
- `source/servers-rpi/mscc-init-linux/libs/pthreadVC2.dll`
- `archive/wpf/windows-work-tree/mscc-mscc/mscc-initialize/original/mscc-init/libs/pthreadVC2.dll`

Tracked paths whose name contains a `bin/` segment. These are package scripts and a portaudio bindings makefile, not compiler `bin`/`obj` output. No tracked `obj/`, `publish/`, or `output/` path showed up. Not removed:

- `archive/Avalonia-Migration/packaging/mscc-ui/usr/bin/mscc-ui`
- `archive/linux-mscc-deb-1.0.53/packaging/usr/share/mscc/bin/mscc-status-window.sh`
- `archive/linux-mscc-deb-1.0.53/packaging/usr/share/mscc/bin/mscc-virtual-audio.sh`
- `source/client/packaging/mscc-av/usr/bin/mscc-av`
- `source/client/packaging/mscc-av/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-desktop-ctl.sh`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-status-report`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-tty0tty-kernel`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/mscc-virtual-audio.sh`
- `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/bin/psoc-bootloader.gui`
- `source/servers-linux/portaudio/bindings/cpp/bin/Makefile.am`
- `source/servers-linux/portaudio/bindings/cpp/bin/Makefile.in`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-desktop-ctl.sh`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-status-report`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-tty0tty-kernel`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/mscc-virtual-audio.sh`
- `source/servers-rpi/mscc-deb/packaging/usr/share/mscc/bin/psoc-bootloader.gui`

## Publish and deploy

No MSCC process was running before publish, before deploy, or after.

`publish-win-x64.ps1` exit 0. Expected compiler warnings, and no others: UdpRadioService.cs CS8602 (386, 445), UdpRadioTransport.cs CS8625 (292), UdpRadioService.cs CS0162 (1789, 1845, 2387), CS0067 AmpTempReported and AmpCurrentReported, MainViewModel.cs CS0414 `_suppressAlcCommand`. The self-contained build reused that compile.

`deploy-to-working-folder.ps1 -PathCheck -NoShortcut` exit 0. It printed `utility:vc_redist.x86.exe` exists=True, `utility:vcredist_x86.exe` exists=True, and `blackpill-script` exists=True. It also printed the two known lines:

```
WARNING: Avalonia.aip still has C:\mscc-avalonia; Stew edits it by hand
WARNING: Avalonia.aip still has mscc-avalonia-R12-03-0-install; Stew edits it by hand
```

`deploy-to-working-folder.ps1 -NoShortcut` exit 0. No `-AllowPreRenameServers`. Copied lines:

```
Copied: factory\README.md
Copied: Black Pill Firmware\stm32-bootloader-flash.ps1
Copied: utilities\vcredist_x86.exe
Copied: utilities\vc_redist.x86.exe
```

No `Removed:` line names one of those four. Deploy summary: Files copied 317 (that counter includes the two `Wrote:` files), Files removed 0, Kit R12-02-0, GUI 1.8.0, Shortcut skipped. It also printed `runtimes removed: source has no runtimes folder and System.IO.Ports.dll is in the source root.` That line is not a WARNING. The deploy run itself printed no `WARNING:` line. `Wrote: README.md` and `Wrote: RELEASE-NOTES.md`.

`stage-mscc-av-installer.ps1 -PathCheck` exit 0 (`PathCheck: PASS`). `-DryRun` exit 0 (`Audit: PASS`). DryRun skipped forbidden (5): `Black Pill Firmware\README.md`, `libHarfBuzzSharp.pdb`, `libSkiaSharp.pdb`, `utilities\vc_redist.x64.exe`, `utilities\vcredist_x64.exe`. None of the four restored files is in that list. The only `.ps1` in the payload trees is `stm32-bootloader-flash.ps1`, so no other `.ps1` appears in the skip list. DryRun also printed `Warning: Start-MsccServers-README.txt matches WPF|MSCC-NET9|mscc-net9|MSCC.Wpf|MSCC-Remote.` Exit code stayed 0. Both stage runs printed the same two Avalonia.aip WARNING lines. `source\client\installer-stage` already existed (newest write 2026-12-01 09:52:35, 345 entries). This order did not create it and did not change it.

## Step 6 verification

The four restored files match their sources. `C:\mscc-av\factory\README.md` contains no `NET9`.

| File | Size | SHA256 | Match |
|---|---:|---|---|
| `utilities\vc_redist.x86.exe` | 13767776 | FDD1E1F0DCAE2D0AA0720895EFF33B927D13076E64464BB7C7E5843B7667CD14 | yes |
| `utilities\vcredist_x86.exe` | 8993744 | 99DCE3C841CC6028560830F7866C9CE2928C98CF3256892EF8E6CF755147B0D8 | yes |
| `Black Pill Firmware\stm32-bootloader-flash.ps1` | 3861 | 7DE439EC14724BB116B1595794093EB1BC28994D29806DD8630D6913D7B5B2C7 | yes |
| `factory\README.md` | 2788 | 61A4DAA2839F150C30A59C3AC33E84131AFCE7D11E4652ACDC916C7AE580A376 | yes |

| Tree | Files | Bytes |
|---|---:|---:|
| `C:\mscc-av` before | 313 | 190889782 |
| `C:\mscc-av` after | 317 | 213657947 |
| `C:\mscc-avalonia` (reference, 2026-12-13, read only) | 331 | 163476809 |

Formula: 190889782 + 13767776 + 8993744 + 3861 + 2788 = 213657951. Actual total is 213657947, four bytes less. That four bytes is `MSCC-Remote.exe` (50456775 before, 50456771 after). The publish rebuilt it. `C:\mscc-av\README.md` is 1089 bytes and `RELEASE-NOTES.md` is 768 bytes. They were rewritten by the deploy and do not account for the four-byte gap. No files were removed. The four restored files are the additions.

Still absent, as required: `utilities\vc_redist.x64.exe`, `utilities\vcredist_x64.exe`, any `*.pdb`, `Black Pill Firmware\README.md`, Black Pill 3.16 and 3.17 bins, keyer `20261112` hex files, root `power.ini`.

Still present: `MSCC-Remote.exe`, `mscc-remote.ico` (65474 bytes). Eight `PSoC Firmware` folders, each with one `.hex` and one `.cyacd`: Geminus-legacy, Geminus-MKII, Proficio-legacy, Proficio-MKII-ATU, Proficio-MKII-PTT, Ultimus-Legacy, Ultimus-MKII-ATU, Ultimus-MKII-PTT. `Keyer Firmware` holds `Keyer-MCU-app-20261126.hex`, `Keyer-MCU-full-20261126.hex`, `keyer-flash.exe`, and `keyer-flash-gui.exe`.

Server exes after deploy match step 0.6, size, time, and SHA256. Publish produced a different `MSCC-AV.exe` (same size, new hash) and a different `MSCC-Remote.exe` (4 bytes smaller, new hash). No client source was edited.

| File | After size | After time | After SHA256 |
|---|---:|---|---|
| `MSCC-AV.exe` | 222720 | 2026-12-13T18:14:55.9947267-05:00 | 8DDC08BD0D18DE37C1BE1E88279A429E333B8E315269823A96FF029541AB84D7 |
| `MSCC-Remote.exe` | 50456771 | 2026-12-13T18:15:09.9172780-05:00 | 6E4235CE00B2DF13BB5DC6C5D092D52A299CF81ED14183430DB0C2970E3BA035 |
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A |
| `mscc-recv.exe` | 260608 | 2026-12-12T14:29:12.0832035-05:00 | 227F477E72DC501EF528D393F9961BC3FE83C97FC0DFB7E14ADC361918BC21C0 |
| `Mscc-trans.exe` | 273408 | 2026-12-12T14:29:21.9492362-05:00 | 35AA0242A96E1DA13252C8E5E84D3431FA5D500F13DB43A9C414AC9292E63C3A |

`C:\mscc-net9\MSCC-Remote.exe` is still 222208 bytes, 2026-10-31 15:13:30. `Get-Process` for the six names printed nothing. `git status --short` printed nothing.

`Avalonia.aip` again, unchanged:

```
SetupFileName=mscc-avalonia-R12-03-0-install
SourceDir=C:\mscc-avalonia
SourceDirFiles=331
SourceDirSize=163476809
```

## Open items

The `.aip` edits are Stew's. The installer-size estimate of about 139 MB has to be confirmed by Stew's compile. `stage-mscc-av-installer.ps1` is not used for the installer. The `mscc-avalonia` Debian package names and the kit numbers `R12-02-0` / `R12-03-0` were left alone on purpose. `kit-versions.md` says `R12-02-0` while the release notes and the `.aip` say `R12-03-0`.

Also left, because this order did not name them: the three older sentences in `source/client/installer/README.md` (see Part 1), `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 70, `source/client/TESTING.md` line 106, and the `releases/windows-avalonia/README.md` link in `releases/R12-03-0-NOTES.md` line 42.

## Confirmation

No server or MSCC exe was run on Shack. No Connect. No pull, merge, rebase, or push. No `gh`. No exe, dll, deb, or kit was committed. No server or client source was changed. `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` were untouched. The real `%LocalAppData%` was untouched. `C:\mscc-net9` and `C:\mscc-avalonia` were untouched. `mscc-station` was untouched. `C:\mscc-av` was written only by the deploy script. No new protocol command. App version 1.8.0. Kit unchanged.

## Printable checklist for Stew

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
