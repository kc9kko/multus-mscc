# cmd-140 report — Windows MSCC-AV rebuild and deploy

Shack. Commit only. No push, no pull. No code change. No server rebuild. No exe was started. No Connect. `%LocalAppData%` was not touched. `source/client/Avalonia.aip` and `source/client/Avalonia.aip.bak-2026-12-11-1706` were not modified, staged, moved, or deleted.

## Step 0

```
git log --oneline -3
981d434 cmd-140 brief: Windows MSCC-AV rebuild + deploy (cmd-139 filter fixes)
975ef34 cmd-139: report
022c52d cmd-139: mscc-av deb revision 1.8.0-4

git log -1 --format=%s
cmd-140 brief: Windows MSCC-AV rebuild + deploy (cmd-139 filter fixes)

git rev-parse HEAD~1
975ef3458a842474d78924f51364685a076b46e1

git status -sb
## main...origin/main [ahead 1]
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706

git status --short
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`.mscc-coord/cmd-139-report.md` exists. `.mscc-coord/cmd-140-windows-mscc-av-rebuild.md` exists. `.mscc-coord/cmd-140-report.md` did not exist. No process was running from `C:\mscc-av`.

Server check:

```
git diff --stat c71b54a 975ef34 -- source/servers-windows
```

It printed nothing.

Before values:

| File | Length | LastWriteTime | FileVersion | ProductVersion |
|---|---|---|---|---|
| `C:\mscc-av\MSCC-AV.exe` | 222720 | 2026-12-11T17:32:55.1800986-05:00 | 1.8.0.0 | 1.8.0+abdf9be3a937f1a84d3923ec42607b60e0c62e50 |
| `C:\mscc-av\MSCC-AV.dll` | 1699328 | 2026-12-11T17:32:55.1114297-05:00 | 1.8.0.0 | 1.8.0+abdf9be3a937f1a84d3923ec42607b60e0c62e50 |
| `C:\mscc-av\ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | | |
| `C:\mscc-av\mscc-recv.exe` | 258048 | 2026-12-11T16:22:03.0502569-05:00 | | |
| `C:\mscc-av\Mscc-trans.exe` | 270336 | 2026-12-11T16:22:12.0491544-05:00 | | |

## Build

From `source\client`:

```
dotnet build .\MSCC.Avalonia.sln -c Release
```

Build succeeded. Time Elapsed 00:00:22.82. 9 Warning(s), 0 Error(s). The log prints each warning twice. Unique set, all in the expected nine (eight in `MSCC.Core`, plus `MainViewModel.cs` CS0414). No new warning.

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

From `source\client`. No `-AllowPreRenameServers`, no `-Target`, no `-SyncAip`, no `-DryRun` on the real run.

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

Exit 0. `MSCC.Core` was already built, so the log reprinted only `MainViewModel.cs(75,18): warning CS0414`. Last lines:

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

The `SetupFileName` warning is recorded and was not fixed. The `.aip` and `kit-versions.md` were not edited.

No program was running from `C:\mscc-av`. Deploy (`-NoShortcut` only) exit 0. No `WARNING` line and no `pre-rename` line. Summary:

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
| `MSCC-AV.exe` before | 222720 | 2026-12-11T17:32:55.1800986-05:00 | 1.8.0.0 | 1.8.0+abdf9be3a937f1a84d3923ec42607b60e0c62e50 |
| `MSCC-AV.exe` after | 222720 | 2026-12-12T08:54:30.7245910-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |
| `MSCC-AV.dll` after | 1700352 | 2026-12-12T08:54:30.6222879-05:00 | 1.8.0.0 | 1.8.0+981d4344874fbd45f6977d21f3f37ed836b98b17 |

FileVersion is `1.8.0.0`. ProductVersion starts with `1.8.0+` and names `981d434`, which is this brief's commit and is after `975ef34` (`975ef34` is an ancestor of `981d434`).

SHA256:

| Path | SHA256 |
|---|---|
| `source\client\publish\win-x64-sc\MSCC-AV.exe` | `C2C6C18337D254E1856A884544B8A59DE5EB3706D767BC076C56A04240CF5216` |
| `C:\mscc-av\MSCC-AV.exe` | `C2C6C18337D254E1856A884544B8A59DE5EB3706D767BC076C56A04240CF5216` |
| `source\client\publish\win-x64-sc\MSCC-AV.dll` | `0D84615E73F04DBDD7FA88A06A7748F6B5B5033E4E3A1AF400C29006A537828E` |
| `C:\mscc-av\MSCC-AV.dll` | `0D84615E73F04DBDD7FA88A06A7748F6B5B5033E4E3A1AF400C29006A537828E` |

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
## main...origin/main [ahead 1]
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706

git status --short
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`git diff --cached --name-only` was empty. `Avalonia.aip` and the `.bak` were not touched.

## Confirmation

Nothing was run from `C:\mscc-av`. No Connect. No pull, merge, rebase, or push. No servers rebuilt. No code changed. `kit-versions.md` was not edited. The app version stays 1.8.0 (`GUI: 1.8.0`, FileVersion `1.8.0.0`).

## Stew next

- Compile `source\client\Avalonia.aip` in Actual Installer. `SourceDir` is `C:\mscc-av`. `SetupFileName` is `mscc-av-R12-11-0-install`. Changing the setup name to a new date, for example `mscc-av-R12-12-0-install`, is Stew's call. No other `.aip` edit is needed for this order.
- Install the setup on NEW-HP and test there, not on Shack.
- The Pi I/Q-reopen waterfall freeze seen on stew-HP (spectrum and waterfall stop after an audio switch, and picking another audio path brings it back) is a known wish-list item in the server, not a regression from cmd-139 or cmd-140.

## Printable test checklist for Stew (NEW-HP, Windows)

Before you start: install the new setup on NEW-HP. Write the starting filters for 40m (VFO A): Lo ______ Hi ______.

**VFO A and VFO B keep their own filters**
- [ ] Start MSCC-AV on NEW-HP and Connect.
- [ ] VFO A on 40m: set Lo ______ Hi ______ (write them down).
- [ ] Click VFO B and tune it to 20m. Set different filters: Lo ______ Hi ______.
- [ ] Click VFO A. It shows the 40m filters you wrote down.
- [ ] Click VFO B. It shows the 20m filters.
- [ ] Put VFO B on 40m too (same band as A). Set B's 40m filters to something different, then click VFO A. A still shows its own 40m filters. Click VFO B. B shows its own.

**Off-band (AM broadcast, shortwave, CB) shares one filter set**
- [ ] On VFO A, with the 40m filters set as above, tune to AM broadcast (1000 kHz). The Lo / Hi on screen stay as they were the first time (nothing is stored for off-band yet on Windows).
- [ ] Set off-band filters: Lo ______ Hi ______.
- [ ] Tune to shortwave (9.600 MHz). The same off-band Lo / Hi show.
- [ ] Tune to CB (27.185 MHz). The same off-band Lo / Hi show.
- [ ] Tune back into 40m. The 40m filters are back and were not overwritten by the off-band values.
- [ ] Tune back to shortwave. The off-band filters are back.
- [ ] Tune across a ham-band edge by wheel or digit (7.299 MHz up to 7.301 MHz and back). The right band's filters show on each side, and neither band's set changes.

**A>B, B>A, A<>B**
- [ ] VFO B active on 20m with its own filters. Press A>B while A is on 40m. B moves to 40m and shows B's 40m filters.
- [ ] Press B>A and A<>B with the two VFOs on different bands. The active VFO shows its own saved filters for its new band each time.
- [ ] Favorites: set filters on 40m, pick a favorite on another band, then go back to 40m. The 40m filters are as you set them.

**Persist (the cmd-137 check)**
- [ ] Set filters on one band, close MSCC-AV, reopen. Before Connect the filters are right. After Connect they stay.
- [ ] Do the same on an off-band frequency (start on 1000 kHz or 27.185 MHz). Filters stay.
- [ ] Switch to VFO B, close, reopen, Connect. Both VFOs show their saved filters when selected.

- [ ] Build runs this brief (cmd-140). Commit only. No push.
- [ ] Review the report. Push the cmd-140 commits.
- [ ] Compile the installer in Actual Installer. Install on NEW-HP and run this checklist.
