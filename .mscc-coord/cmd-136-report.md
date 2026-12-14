# cmd-136 report — Windows servers rebuilt for the MSCC-AV server folder

Shack. Commit only. No push, no pull. The first run stopped at the recv MSBuild. The resume fix rebuilt recv and trans with solution platform `x86`, then finished steps 3-6. No server exe and no MSCC exe was started.

## Pre-check

- `git status -sb` was `## main...origin/main [ahead 7]`. No other change. `source/client/Avalonia.aip` was not modified.
- `git log -1 --oneline` was `85340ff cmd-136: rebuild Windows servers for MSCC-AV brief`. That is later than `35c2c71 cmd-135: report`.
- `.mscc-coord/cmd-136-report.md` did not exist.
- MSBuild exists at `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`.
- No `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, `MSCC-AV`, or `MSCC.Avalonia` process. The same check before the resume builds, and again before this report, also found none.
- Version sources before the edit: `VERSION_MINOR 220`, `158`, `162`. The three `main.c` files contain `"/MSCC-AV/server"`. `git grep MSCC-Avalonia` on those three files had no hit.
- Old exes, same file in `source\servers-windows\output\` and in `C:\mscc-av` before this order's deploy:

| Exe | Size | Last write |
|---|---|---|
| `ms-sdr-MKII.exe` | 400896 | 2026-12-03T14:16:25.7420464-05:00 |
| `mscc-recv.exe` | 258048 | 2026-12-02T14:59:16.1492906-05:00 |
| `Mscc-trans.exe` | 270336 | 2026-12-02T14:59:25.5399854-05:00 |

- `C:\mscc-avalonia\MSCC.Avalonia.exe` SHA256 `F2C4F7EA2EE514A2074B2855B98960E92B594F034C7BBC8BDCE0B6A3E9F0C30C`. File count of `C:\mscc-avalonia` is 331 (files only).
- `kit=R12-02-0`. `gui=1.8.0`.

## Version changes

| Source | Old | New |
|---|---|---|
| `source/servers-windows/ms-sdr-MKII/source/version.h` | `VERSION_MINOR 220` (3.220) | `VERSION_MINOR 221` (3.221). `VERSION_MAJOR` stays 3. |
| `source/servers-windows/SDRcore-recv/sources/extern.h` | `VERSION_MINOR 158` | `VERSION_MINOR 159`, with the 3.159 comment |
| `source/servers-windows/SDRcore-trans/sources/extern.h` | `VERSION_MINOR 162` | `VERSION_MINOR 163`, with the 3.163 comment |

The resume kept these edits. They are in `ea3e1c48e3fc6439ef9989fb6fabef64d8e0a31b`. After the ms-sdr build, `version.h` still says `VERSION_MINOR 221`.

Exact `git diff` of the three version sources (`git show ea3e1c4 --` those three paths):

```
diff --git a/source/servers-windows/SDRcore-recv/sources/extern.h b/source/servers-windows/SDRcore-recv/sources/extern.h
index 11b24ec..719b4c3 100644
--- a/source/servers-windows/SDRcore-recv/sources/extern.h
+++ b/source/servers-windows/SDRcore-recv/sources/extern.h
@@ -37,7 +37,7 @@
 // Release number is in the range of 0 to 9

 #define VERSION_MAJOR 3
-#define VERSION_MINOR 158   /* 3.158 (2026-11-30): Pi catch-up — FM receive filters and squelch, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.157 (2026-11-29): servers create the logs folder before opening the log file */
+#define VERSION_MINOR 159   /* 3.158 (2026-11-30): Pi catch-up — FM receive filters and squelch, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.157 (2026-11-29): servers create the logs folder before opening the log file.  3.159 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename). */
 /* 3.154 (2026-11-13): build-warning fixes, CMD_SET_BW_LOCUT unknown value keeps the low cut */
 #define VERSION_MS_SDRCORE_RECV ((((VERSION_MINOR) << 8) & 0xff00) | ((VERSION_MAJOR) & 0x00ff))

diff --git a/source/servers-windows/SDRcore-trans/sources/extern.h b/source/servers-windows/SDRcore-trans/sources/extern.h
index 5a1e68f..761a594 100644
--- a/source/servers-windows/SDRcore-trans/sources/extern.h
+++ b/source/servers-windows/SDRcore-trans/sources/extern.h
@@ -34,7 +34,7 @@
 // Release number is in the range of 0 to 9

 #define VERSION_MAJOR 3
-#define VERSION_MINOR 162   /* 3.162 (2026-11-30): Pi catch-up — FM/CTCSS, cal files written once (5 s, skip unchanged), QRO cal record 0xF8, remote mic BUFFER_MS, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.161 (2026-11-29): servers create the logs folder before opening the log file */
+#define VERSION_MINOR 163   /* 3.162 (2026-11-30): Pi catch-up — FM/CTCSS, cal files written once (5 s, skip unchanged), QRO cal record 0xF8, remote mic BUFFER_MS, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.161 (2026-11-29): servers create the logs folder before opening the log file.  3.163 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename). */
 #define VERSION_MS_SDRCORE_TRANS ((((VERSION_MINOR) << 8) & 0xff00) | ((VERSION_MAJOR) & 0x00ff))

diff --git a/source/servers-windows/ms-sdr-MKII/source/version.h b/source/servers-windows/ms-sdr-MKII/source/version.h
index cfb84b3..153da59 100644
--- a/source/servers-windows/ms-sdr-MKII/source/version.h
+++ b/source/servers-windows/ms-sdr-MKII/source/version.h
@@ -6,5 +6,5 @@
 // VERSION_MINOR is auto-incremented on every build (PreBuildEvent).
 // Packed wire format: high byte = minor (0-255), low byte = major.
 #define VERSION_MAJOR 3
-#define VERSION_MINOR 220
+#define VERSION_MINOR 221
 #define VERSION_MS_SDRCORE ((((VERSION_MINOR) << 8) & 0xff00) | ((VERSION_MAJOR) & 0x00ff))
```

## MSBuild

`$msbuild` is `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`. Configuration is MFC. ms-sdr was built once, with `PreBuildEventUseInBuild=false`, and was not rebuilt on the resume.

```
& $msbuild source\servers-windows\ms-sdr-MKII\ms-sdr-MKII.sln /p:Configuration=MFC /p:Platform=Win32 /p:PreBuildEventUseInBuild=false /m
```

ms-sdr: Build succeeded. Started 12/11/2026 16:18:28. Time Elapsed 00:00:09.70. 1 Warning(s), 0 Error(s). The warning line is in the log twice (compile and summary). It is the expected one:

```
main-controller.c(605,9): warning C4101: 'band': unreferenced local variable
```

`source\servers-windows\output\ms-sdr-MKII.exe` last write `2026-12-11T16:18:37.4133867-05:00`, size 400896.

Resume commands (solution platform `x86`; the project inside maps to `MFC|Win32`):

```
& $msbuild source\servers-windows\SDRcore-recv\sdrcore-recv.sln /p:Configuration=MFC /p:Platform=x86 /m
& $msbuild source\servers-windows\SDRcore-trans\sdrcore-trans.sln /p:Configuration=MFC /p:Platform=x86 /m
```

recv: Build succeeded. Started 12/11/2026 16:21:54. Time Elapsed 00:00:08.84. 32 Warning(s), 0 Error(s). Each warning is printed twice in the log. Unique counts: C4244 26, C4305 5, C4101 1 (`dsputils.c(156,18): warning C4101: 'Y': unreferenced local variable`). Exe last write `2026-12-11T16:22:03.0502569-05:00`, size 258048.

trans: Build succeeded. Started 12/11/2026 16:22:03. Time Elapsed 00:00:08.79. 42 Warning(s), 0 Error(s). Each warning is printed twice in the log. Unique counts: C4244 29, C4305 11, C4101 2 (`dsputils.c(46,9)` and `dsputils.c(236,9)`, both `'j': unreferenced local variable`). Exe last write `2026-12-11T16:22:12.0491544-05:00`, size 270336.

These are the expected conversion and unreferenced-variable warnings. The exes were not rebuilt to clear them.

## First run

The first recv command used `/p:Platform=Win32`. Build FAILED. 0 Warning(s), 1 Error(s). Trans was not started. Exact message:

```
C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\SDRcore-recv\sdrcore-recv.sln.metaproj : error MSB4126: The specified solution configuration "MFC|Win32" is invalid. Please specify a valid solution configuration using the Configuration and Platform properties (e.g. MSBuild.exe Solution.sln /p:Configuration=Debug /p:Platform="Any CPU") or leave those properties blank to use the default solution configuration.
```

`sdrcore-recv.sln` and `sdrcore-trans.sln` name the solution platform `MFC|x86` and map the project to `MFC|Win32`. The first run stopped there, wrote the stop report (`0a788e9`), and left the version edits uncommitted. It did not deploy and did not edit the recorded-version docs. The resume fix is the corrected platform, not a change to the solutions.

## Static checks

No exe was started. Byte search, on each file under `source\servers-windows\output\`:

```
$bytes = [System.IO.File]::ReadAllBytes($path)
$s = [System.Text.Encoding]::ASCII.GetString($bytes)
$s.IndexOf("/MSCC-AV/server", [StringComparison]::Ordinal)
$s.IndexOf("MSCC-Avalonia", [StringComparison]::Ordinal)
$s.IndexOf("MSCC-NET9", [StringComparison]::Ordinal)
```

`IndexOf` result `-1` means the text is absent.

| Exe | Size | Last write | `/MSCC-AV/server` | `MSCC-Avalonia` | `MSCC-NET9` | findstr |
|---|---|---|---|---|---|---|
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | 341468 | -1 | -1 | `MSCC-VERSION ms-sdr 3.221` exit 0 |
| `mscc-recv.exe` | 258048 | 2026-12-11T16:22:03.0502569-05:00 | 198544 | -1 | -1 | `MSCC-VERSION sdrcore-recv 3.159` exit 0 |
| `Mscc-trans.exe` | 270336 | 2026-12-11T16:22:12.0491544-05:00 | 210036 | -1 | -1 | `MSCC-VERSION sdrcore-trans 3.163` exit 0 |

findstr commands:

```
findstr /C:"MSCC-VERSION ms-sdr 3.221" source\servers-windows\output\ms-sdr-MKII.exe
findstr /C:"MSCC-VERSION sdrcore-recv 3.159" source\servers-windows\output\mscc-recv.exe
findstr /C:"MSCC-VERSION sdrcore-trans 3.163" source\servers-windows\output\Mscc-trans.exe
```

The same three findstr commands on `C:\mscc-av\` also exited 0. `git status --short` shows nothing under `source/servers-windows/output/` (that folder is git-ignored).

## Recorded versions

`kit=` stayed `R12-02-0`. `gui=` stayed `1.8.0`. Ubuntu 217 and Pi 227 stayed. The edited lines:

`source/client/kit-versions.md`:

```
windows-servers=no VERSIONINFO; source/servers-windows/output/; ms-sdr 3.221; ms-sdr-MKII.exe 2026-12-11 16:18:37; mscc-recv.exe 2026-12-11 16:22:03; Mscc-trans.exe 2026-12-11 16:22:12; recv 3.159, trans 3.163
```

`CLAUDE.md`:

```
- Windows ms-sdr `VERSION_MINOR` **221** in `source/servers-windows/ms-sdr-MKII/source/version.h`
```

`AGENTS.md`:

```
Do not bump a version unless the order says so. Today: Windows ms-sdr **3.221**, Ubuntu ms-sdr **3.217**, Pi ms-sdr **3.227**, MSCC-AV app **1.8.0**, kit **R12-02-0**.
```

`README.md`:

```
| [`source/servers-windows/`](source/servers-windows/) | Windows servers. Build drop is `output/` and is not in git. ms-sdr **3.221**. |
```

`.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` line 7:

```
Versions today, from the tree and from `source/client/kit-versions.md`: Windows ms-sdr **3.221**, Ubuntu ms-sdr **3.217**, Pi ms-sdr **3.227**, MSCC-AV app **1.8.0**, kit **R12-02-0**.
```

Windows servers table:

```
| Build | Visual Studio, configuration **MFC**, platform **Win32**. ms-sdr `VERSION_MINOR` is 221. |
```

## Publish and deploy

From `source\client`. No `-AllowPreRenameServers`, no `-Target`, no servers path.

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

Publish exit 0. Compiler warnings, all from the existing client (nine lines):

```
source\client\src\MSCC.Core\Services\UdpRadioService.cs(386,32): warning CS8602: Dereference of a possibly null reference.
source\client\src\MSCC.Core\Services\UdpRadioService.cs(445,9): warning CS8602: Dereference of a possibly null reference.
source\client\src\MSCC.Core\Protocol\UdpRadioTransport.cs(292,22): warning CS8625: Cannot convert null literal to non-nullable reference type.
source\client\src\MSCC.Core\Services\UdpRadioService.cs(1789,21): warning CS0162: Unreachable code detected
source\client\src\MSCC.Core\Services\UdpRadioService.cs(1845,25): warning CS0162: Unreachable code detected
source\client\src\MSCC.Core\Services\UdpRadioService.cs(2387,25): warning CS0162: Unreachable code detected
source\client\src\MSCC.Core\Services\UdpRadioService.cs(144,34): warning CS0067: The event 'UdpRadioService.AmpTempReported' is never used
source\client\src\MSCC.Core\Services\UdpRadioService.cs(145,31): warning CS0067: The event 'UdpRadioService.AmpCurrentReported' is never used
source\client\src\MSCC.Avalonia\ViewModels\MainViewModel.cs(75,18): warning CS0414: The field 'MainViewModel._suppressAlcCommand' is assigned but its value is never used
```

Publish last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

PathCheck printed the two expected `.aip` warnings and no refusal. Last lines:

```
WARNING: Avalonia.aip still has C:\mscc-avalonia; Stew edits it by hand
WARNING: Avalonia.aip still has mscc-avalonia-R12-03-0-install; Stew edits it by hand
target=C:\mscc-av (not written)
shortcut=skipped
PathCheck: PASS
```

Deploy printed no `WARNING` line and no `pre-rename` line. Last lines:

```
Wrote: README.md
Wrote: RELEASE-NOTES.md
Shortcut: skipped.

Deploy summary
Files copied: 311
Files removed: 0
Bytes freed: 0
Kit: R12-02-0
GUI: 1.8.0
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-av
```

## Step 6 hash comparison

`Get-FileHash -Algorithm SHA256`. Each pair matches. The `C:\mscc-av` copies therefore have the same `/MSCC-AV/server` index, and the same absence of `MSCC-Avalonia` and `MSCC-NET9`, as the output copies above.

| Exe | SHA256 |
|---|---|
| `ms-sdr-MKII.exe` | `DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A` |
| `mscc-recv.exe` | `5DFA234C9D2CC0A7AAC6AE33D77AD822F8A454D243E2B9C8CF78CBB77D955854` |
| `Mscc-trans.exe` | `3B9EC5AECC31E64B5DB1169B7E437889039B259A8F0145C6C22AFF61024F01EB` |

- `C:\mscc-av\MSCC-AV.exe` exists. `C:\mscc-av\MSCC.Avalonia.exe` does not.
- `C:\mscc-avalonia\MSCC.Avalonia.exe` SHA256 is still `F2C4F7EA2EE514A2074B2855B98960E92B594F034C7BBC8BDCE0B6A3E9F0C30C`. File count of `C:\mscc-avalonia` is still 331.
- After the deploy, `git status --short` listed only the eight version and doc files. It showed no exe, no `.pdb`, no `output/`, no `publish/`, no `Release/`, and no `Avalonia.aip` change.

## Left unchanged

- `source/client/Avalonia.aip` was not edited, staged, or committed.
- `kit=` is still `R12-02-0`. The app version is still 1.8.0.
- No `.vcxproj` and no `.sln` was edited. `increment-version.ps1` was not edited. The ms-sdr pre-build event did not run.
- No exe was run. `%LocalAppData%` was not touched. `C:\mscc-avalonia` was not written. `C:\mscc-net9` was not touched.

## Not done, and why

- ms-sdr was not rebuilt on the resume. The resume fix says the 16:18:37 exe already stands, with `version.h` still at 221.
- The failed `MFC|Win32` recv command was not tried again. The solutions were not edited. The `.vcxproj` files were not built in place of the solutions.
- The conversion warnings were left as built.
- No `.deb`. `mscc-init` was not built. Firmware versions were not bumped.
- No push and no pull.
- The first run's content commit was not made then. The resume made it as `ea3e1c48e3fc6439ef9989fb6fabef64d8e0a31b` with message `cmd-136: Windows servers 3.221 / 3.159 / 3.163 for MSCC-AV server folder` (eight paths: the three version sources, `kit-versions.md`, `CLAUDE.md`, `AGENTS.md`, `README.md`, `MSCC-WHERE-THINGS-LIVE.md`).

## Stew's steps after this order (printable)

- [ ] Close MSCC and the three servers before Build starts.
- [ ] Build runs this brief (cmd-136). Commit only. No push.
- [ ] Review the report. Push the cmd-135 and cmd-136 commits.
- [ ] Edit `source\client\Avalonia.aip` by hand in Actual Installer (the field table is at the end of `.mscc-coord/cmd-135-rename-mscc-av.md`): `AppName` and `AppDescription` `MSCC-AV`, `SetupFileName` `mscc-av-<kit>-install`, `SourceDir` `C:\mscc-av`, `InstallDir` `<SystemDrive>\mscc-av`, `MainExe` `<InstallDir>\MSCC-AV.exe`, the two `MSCC Avalonia Folder` shortcuts `MSCC-AV Folder`.
- [ ] Compile `Avalonia.aip`. Output goes to `testing\windows\mscc-av-<kit>-install.exe`.
- [ ] Test the installer on NEW-HP or another PC, not Shack:
      - [ ] Installs to `C:\mscc-av`. Shortcuts say MSCC-AV. The exe is `MSCC-AV.exe`.
      - [ ] Title bar reads `MSCC-AV   ·   MSCC: 1.8.0 ...`.
      - [ ] With an old `%LocalAppData%\MSCC-Avalonia` present, the first start copies it to `%LocalAppData%\MSCC-AV`, and the old folder is still there.
      - [ ] The servers write into `%LocalAppData%\MSCC-AV\server`. The server versions shown are ms-sdr 3.221, recv 3.159, trans 3.163.
      - [ ] The brushed-metal face and the band plan still show.
- [ ] Kit number is decided at the next release (`kit=` still says R12-02-0).
