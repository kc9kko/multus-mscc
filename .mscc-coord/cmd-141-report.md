# cmd-141 report — Favorites column headers use the row text color

Shack. Commit only. No push, no pull. No exe was started. No Connect. `%LocalAppData%` was not touched. `source/client/Avalonia.aip` and `source/client/Avalonia.aip.bak-2026-12-11-1706` were not modified, staged, moved, or deleted.

## First run

The first run stopped before any edit. `MSCC-AV.exe` was running from `C:\mscc-av` (ProcessId 26612). That stop report is `1b3ac022c7930642e3cc58ec1ab1b96cb4d8ee4b`. Stew stopped MSCC and said to try again. This report is the retry. No process was running from `C:\mscc-av` on the retry.

## Step 0 (retry)

```
git log --oneline -5
1b3ac02 cmd-141: report
f382221 cmd-141 brief: Favorites header text color
8b5809d cmd-140: report
981d434 cmd-140 brief: Windows MSCC-AV rebuild + deploy (cmd-139 filter fixes)
975ef34 cmd-139: report

git log -1 --format=%s
cmd-141: report

git rev-parse HEAD~1
f3822213ffa5b7bee55029d9189677617866fe88

git status -sb
## main...origin/main [ahead 4]
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706

git status --short
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

HEAD was the stop report, so the subject, `HEAD~1`, and the ahead count were not the values the brief listed for a first start. The parent is the cmd-141 brief `f382221`, which contains `8b5809d`. The working tree still showed only Stew's two `.aip` lines. `MainWindow.axaml` lines 905-912 were still the eight Favorites header `TextBlock`s with `UiFaceTextBrush`.

Server check:

```
git diff --stat 975ef34 HEAD -- source/servers-windows
```

It printed nothing.

Before values (the cmd-140 deploy):

| File | Length | LastWriteTime | FileVersion | ProductVersion |
|---|---|---|---|---|
| `C:\mscc-av\MSCC-AV.exe` | 222720 | 2026-12-12T08:54:30.7245910-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |
| `C:\mscc-av\MSCC-AV.dll` | 1700352 | 2026-12-12T08:54:30.6222879-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |
| `C:\mscc-av\ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | | |
| `C:\mscc-av\mscc-recv.exe` | 258048 | 2026-12-11T16:22:03.0502569-05:00 | | |
| `C:\mscc-av\Mscc-trans.exe` | 270336 | 2026-12-11T16:22:12.0491544-05:00 | | |

## The change

Lines 905-912. `UiFaceTextBrush` became `UiInputTextBrush` on the eight header `TextBlock`s. `Grid.Column`, `Text`, `FontWeight="Bold"`, and `FontSize="11"` stayed. The file stayed LF.

`git diff --stat` showed `MainWindow.axaml` with 8 insertions and 8 deletions, plus Stew's `Avalonia.aip` line. The XAML diff:

```
diff --git a/source/client/src/MSCC.Avalonia/Views/MainWindow.axaml b/source/client/src/MSCC.Avalonia/Views/MainWindow.axaml
index 77fc7b4..72c04b6 100644
--- a/source/client/src/MSCC.Avalonia/Views/MainWindow.axaml
+++ b/source/client/src/MSCC.Avalonia/Views/MainWindow.axaml
@@ -902,14 +902,14 @@
                   <!-- Column headers -->
                   <Grid DockPanel.Dock="Top" ColumnDefinitions="*,48,52,100,52,72,72,72"
                         Margin="6,4" Background="{DynamicResource UiInputFillBrush}">
-                    <TextBlock Grid.Column="0" Text="Name" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="1" Text="VFO" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="2" Text="Band" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="3" Text="Frequency" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="4" Text="Mode" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="5" Text="Low" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="6" Text="High" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
-                    <TextBlock Grid.Column="7" Text="CW" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="0" Text="Name" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="1" Text="VFO" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="2" Text="Band" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="3" Text="Frequency" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="4" Text="Mode" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="5" Text="Low" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="6" Text="High" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
+                    <TextBlock Grid.Column="7" Text="CW" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
```

`git diff --cached --name-only` listed only `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`.

Code commit: `888fa4bc9306173c41eecdad4db5fe03bd1a44ed`

```
cmd-141: Favorites column headers use the row text color (UiInputTextBrush)
```

After that commit, `git status --short` showed only the two `.aip` lines.

## Build

From `source\client`:

```
dotnet build .\MSCC.Avalonia.sln -c Release
```

Build succeeded. Time Elapsed 00:00:14.97. 9 Warning(s), 0 Error(s). The log prints each warning twice. Unique set, all in the expected nine. No new warning. No `AVLN` error.

```
UdpRadioService.cs(386,32): warning CS8602: Dereference of a possibly null reference.
UdpRadioService.cs(445,9): warning CS8602: Dereference of a possibly null reference.
UdpRadioTransport.cs(292,22): warning CS8625: Cannot convert null literal to non-nullable reference type.
UdpRadioService.cs(1789,21): warning CS0162: Unreachable code detected
UdpRadioService.cs(1845,25): warning CS0162: Unreachable code detected
UdpRadioService.cs(2387,25): warning CS0162: Unreachable code detected
UdpRadioService.cs(144,34): warning CS0067: The event 'UdpRadioService.AmpTempReported' is never used
UdpRadioService.cs(145,31): warning CS0067: The event 'UdpRadioService.AmpCurrentReported' is never used
MainViewModel.cs(75,18): warning CS0414: The field 'MainViewModel._suppressAlcCommand' is assigned but its value is never used
```

## Publish and deploy

From `source\client`. No `-AllowPreRenameServers`, no `-Target`, no `-SyncAip`, no `-DryRun` on the real run. No process was running from `C:\mscc-av`.

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

Exit 0. The log reprinted only `MainViewModel.cs(75,18): warning CS0414`. Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

`-PathCheck -NoShortcut` exit 0. It wrote nothing. Full output:

```
repo=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc exists=True
client=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client exists=True
publish-source=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc exists=True
publish-exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc\MSCC-AV.exe exists=True
ServerSource=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output exists=True
server:ms-sdr-MKII.exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\ms-sdr-MKII.exe exists=True
server:mscc-recv.exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\mscc-recv.exe exists=True
server:Mscc-trans.exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\Mscc-trans.exe exists=True
server:libusb-1.0.dll=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\libusb-1.0.dll exists=True
server:portaudio_x86.dll=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\portaudio_x86.dll exists=True
server:pthreadVC2.dll=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\pthreadVC2.dll exists=True
server:msvcr100.dll=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\msvcr100.dll exists=True
server:vcruntime140.dll=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\output\vcruntime140.dll exists=True
factory=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\factory exists=True
psoc:Geminus-legacy:Geminus-Legacy-5.154.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Geminus-Legacy\release\Geminus-Legacy-5.154.hex exists=True
psoc:Geminus-legacy:Geminus-Legacy-5.154.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Geminus-Legacy\release\Geminus-Legacy-5.154.cyacd exists=True
psoc:Geminus-MKII:Geminus-MKII-2.156.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Geminus-MKII\release\Geminus-MKII-2.156.hex exists=True
psoc:Geminus-MKII:Geminus-MKII-2.156.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Geminus-MKII\release\Geminus-MKII-2.156.cyacd exists=True
psoc:Proficio-legacy:Proficio-Legacy-1.237.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release\Proficio-Legacy-1.237.hex exists=True
psoc:Proficio-legacy:Proficio-Legacy-1.237.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release\Proficio-Legacy-1.237.cyacd exists=True
psoc:Proficio-MKII-ATU:Proficio-MKII-ATU-4.247.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release\Proficio-MKII-ATU-4.247.hex exists=True
psoc:Proficio-MKII-ATU:Proficio-MKII-ATU-4.247.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release\Proficio-MKII-ATU-4.247.cyacd exists=True
psoc:Proficio-MKII-PTT:Proficio-MKII-PTT-3.246.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release\Proficio-MKII-PTT-3.246.hex exists=True
psoc:Proficio-MKII-PTT:Proficio-MKII-PTT-3.246.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release\Proficio-MKII-PTT-3.246.cyacd exists=True
psoc:Ultimus-Legacy:Ultimus-Legacy-6.237.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release\Ultimus-Legacy-6.237.hex exists=True
psoc:Ultimus-Legacy:Ultimus-Legacy-6.237.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-Legacy\Release\Ultimus-Legacy-6.237.cyacd exists=True
psoc:Ultimus-MKII-ATU:Ultimus-MKII-ATU-7.247.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release\Ultimus-MKII-ATU-7.247.hex exists=True
psoc:Ultimus-MKII-ATU:Ultimus-MKII-ATU-7.247.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-ATU\Release\Ultimus-MKII-ATU-7.247.cyacd exists=True
psoc:Ultimus-MKII-PTT:Ultimus-MKII-PTT-8.246.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release\Ultimus-MKII-PTT-8.246.hex exists=True
psoc:Ultimus-MKII-PTT:Ultimus-MKII-PTT-8.246.cyacd=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\radio-psoc\Proficio-Ultimus-MKII-PTT\Release\Ultimus-MKII-PTT-8.246.cyacd exists=True
keyer:Keyer Firmware\Keyer-MCU-app-20261126.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\keyer\Release\Keyer-MCU-app-20261126.hex exists=True
keyer:Keyer Firmware\Keyer-MCU-full-20261126.hex=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\keyer\Release\Keyer-MCU-full-20261126.hex exists=True
keyer:Keyer Firmware\keyer-flash.exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\programmers\windows\keyer-flash\keyer-flash.exe exists=True
keyer:Keyer Firmware\keyer-flash-gui.exe=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\programmers\windows\keyer-flash\keyer-flash-gui.exe exists=True
payload:Black Pill Firmware=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\black-pill exists=True
payload:Black Pill Firmware=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\programmers\windows\stm32-flash exists=True
payload:utilities=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\firmware\utilities exists=True
payload:init-files=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\servers-windows\init-files exists=True
host:Start-MsccServers.bat=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\windows-host\Start-MsccServers.bat exists=True
host:runhidden.vbs=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\windows-host\runhidden.vbs exists=True
host:Install-MsccServers-AtBoot.bat=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\windows-host\Install-MsccServers-AtBoot.bat exists=True
host:Start-MsccServers-README.txt=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\windows-host\Start-MsccServers-README.txt exists=True
kit-versions.md=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\kit-versions.md exists=True
csproj=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\src\MSCC.Avalonia\MSCC.Avalonia.csproj exists=True
Avalonia.aip=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\Avalonia.aip exists=True
aip:SetupFolder=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\testing\windows exists=True
aip:IconFile=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\src\MSCC.Avalonia\Assets\mscc-avalonia.ico exists=True
aip:Readme=C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\installer\settings-note.rtf exists=True
aip:SourceDir=C:\mscc-av exists=True
aip:SetupFileName=mscc-av-R12-11-0-install
aip:SourceDir is not written by -PathCheck
WARNING: Avalonia.aip still has mscc-av-R12-11-0-install; Stew edits it by hand
target=C:\mscc-av (not written)
shortcut=skipped
PathCheck: PASS
```

The `SetupFileName` warning is recorded and was not fixed.

Deploy (`-NoShortcut` only) exit 0. No `WARNING` line and no `pre-rename` line. Summary:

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

## After

`C:\mscc-av\MSCC-AV.exe` was not started.

| | Length | LastWriteTime | FileVersion | ProductVersion |
|---|---|---|---|---|
| `MSCC-AV.exe` before | 222720 | 2026-12-12T08:54:30.7245910-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |
| `MSCC-AV.exe` after | 222720 | 2026-12-12T09:28:50.8702727-05:00 | 1.8.0.0 | 1.8.0+888fa4bc9306173c41eecdad4db5fe03bd1a44ed |
| `MSCC-AV.dll` before | 1700352 | 2026-12-12T08:54:30.6222879-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |
| `MSCC-AV.dll` after | 1700352 | 2026-12-12T09:28:50.7977542-05:00 | 1.8.0.0 | 1.8.0+888fa4bc9306173c41eecdad4db5fe03bd1a44ed |

FileVersion is `1.8.0.0`. ProductVersion starts with `1.8.0+` and names the Step 1 code commit `888fa4bc9306173c41eecdad4db5fe03bd1a44ed`.

SHA256:

| Path | SHA256 |
|---|---|
| `source\client\publish\win-x64-sc\MSCC-AV.exe` | `815B1E7A0CC6089A190817C1171B3190B263B37829D54B33D4C4FFEE32BD1117` |
| `C:\mscc-av\MSCC-AV.exe` | `815B1E7A0CC6089A190817C1171B3190B263B37829D54B33D4C4FFEE32BD1117` |
| `source\client\publish\win-x64-sc\MSCC-AV.dll` | `CA93ECBDCE0D5E1BC5B512083D0CA8559D1CBD94021ADA8D9B83685A7E2E1FFB` |
| `C:\mscc-av\MSCC-AV.dll` | `CA93ECBDCE0D5E1BC5B512083D0CA8559D1CBD94021ADA8D9B83685A7E2E1FFB` |

The two exe hashes match. The two dll hashes match.

Server exes in `C:\mscc-av` after the copy (same length and LastWriteTime as before; not rebuilt):

| File | Length | LastWriteTime |
|---|---|---|
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 |
| `mscc-recv.exe` | 258048 | 2026-12-11T16:22:03.0502569-05:00 |
| `Mscc-trans.exe` | 270336 | 2026-12-11T16:22:12.0491544-05:00 |

## Git status after deploy, before this report commit

```
git status -sb
## main...origin/main [ahead 5]
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706

git status --short
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`git diff --cached --name-only` was empty. `Avalonia.aip` and the `.bak` were not touched.

## Confirmation

Nothing was run from `C:\mscc-av`. No Connect. No pull, merge, rebase, or push. No servers rebuilt. The only code change is the eight header lines. `kit-versions.md` was not edited. The app version stays 1.8.0 (`GUI: 1.8.0`, FileVersion `1.8.0.0`).

## Stew next

- Push the cmd-141 commits from Shack.
- Compile `source\client\Avalonia.aip` in Actual Installer. `SourceDir` is `C:\mscc-av`. No `.aip` edit is needed for this order; the setup name is Stew's call.
- Install the setup on NEW-HP and check the Favorites headers there, not on Shack.
- stew-HP picks up this fix in the next Linux deb build.

## Printable test checklist for Stew (NEW-HP, Windows)

- [ ] Install the new setup on NEW-HP and start MSCC-AV. Open the FAVORITES tab.
- [ ] With the **Classic** skin: the column headers Name, VFO, Band, Frequency, Mode, Low, High, CW are white, the same color as the saved rows, and easy to read.
- [ ] Switch to the **Steel** skin: the headers are still white and readable.
- [ ] Switch to the **Dark** skin: the headers are still white and readable.
- [ ] Switch to the **Olive** skin: the headers are still white and readable.
- [ ] Switch back to the skin you normally use.
- [ ] SAVE, RECALL, and DELETE still work on a favorite. The rows are unchanged.
- [ ] The Band and Name labels next to the Band combo are unchanged.

- [ ] Build runs this brief (cmd-141). Commit only. No push.
- [ ] Review the report. Push the cmd-141 commits.
- [ ] Compile the installer in Actual Installer. Install on NEW-HP and run this checklist.
- [ ] Next Linux deb build on stew-HP includes this fix.
