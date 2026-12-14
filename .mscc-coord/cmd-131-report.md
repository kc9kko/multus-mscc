# cmd-131 report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed. No GitHub release. `stage-avalonia-installer.ps1` and Actual Installer were not run. Servers, Avalonia, WPF, and Connect were not started. `C:\mscc-net9` and `%LocalAppData%` were not touched. The only write under `C:\mscc-avalonia` was step 13 (`deploy-to-working-folder.ps1 -NoShortcut`).

Pre-check: tree was clean. `git log -1` was `846cb80 cmd-132: Ubuntu meter servers and client debs brief` on `main`. MSBuild and a 9.x SDK were present. No `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, or `MSCC.Avalonia` process was running. `version.h` was `VERSION_MINOR 219`. Both publish and deploy scripts were present.

## Commits

- `31ff25b062afd30e1e020ca15e8abcb02eb3de2f` — `Windows ms-sdr 3.220: meter relay to client on by default, HF/LF meters (port of Pi 3.227)`
- `6492ed5f67d28f6b2e15a258f6578aece001dba4` — `Avalonia: remove SWR meter box, IP filter and auto-fill; FM button grayed out (app stays 1.8.0)`
- Report: this commit — `cmd-131: report`

`git mv` was used for `SwrMeterHostResolver.cs` to `SwrFaultPolicy.cs`. The commit records a delete and an add because the resolver class was removed and the remaining file is short. The namespace `MSCC.Avalonia.Services` stayed so `SwrFaultPolicy` still compiles. The two `System.Net` usings went with the deleted class.

## Step 2 — diff against the Pi file

`git diff --no-index --ignore-space-at-eol` of `source/servers-rpi/ms-sdr-linux/source/swr_wifi_meter.c` against `source/servers-windows/ms-sdr-MKII/source/swr_wifi_meter.c`: 58 insertions, 3 deletions. The only hunks left are the ones the brief allows:

- Header comment (Windows text, plus the 3.220 port line).
- The `_WIN32` shim (`Set_Thread_Name`, `clock_gettime`).
- The resolver wait: `Sleep(200)` under `_WIN32`, `usleep(200000)` otherwise.
- Inside `swr_wifi_bind`: `WSAStartup`, the `socket FAILED: WSA error` text, and the `#else` `DWORD tv_ms = 200` receive timeout.
- The comment next to the meter-offline path (Windows wording that keeps the millisecond count).

`closesocket` is the same in both files, so it is not a hunk. The fault-edge comment in `Swr_wifi_meter_main` matches the Pi file. The old Windows wording of that comment would have been an extra hunk, so it was taken from the Pi file. No other difference is left. The Pi file was not edited.

## Step 4 — built exe

`version.h` `git diff` is only `VERSION_MINOR 219` to `VERSION_MINOR 220`.

`source/servers-windows/output/ms-sdr-MKII.exe`:

- Size 400896 bytes.
- Last write 2026-12-03 14:16:25 Eastern Standard Time (UTC-05:00), `2026-12-03T14:16:25.7420464-05:00`.
- `findstr` finds `MSCC-VERSION ms-sdr 3.220`.
- The exe contains `MSCC-Avalonia/server` and does not contain `MSCC-NET9`.
- The exe was not run.

MSBuild `MFC|Win32` with `PreBuildEventUseInBuild=false` succeeded. 0 errors. 1 warning, and it does not point at `swr_wifi_meter.c`: `main-controller.c(605)` warning C4101 `band` unreferenced. `kit-versions.md` `windows-servers=` records ms-sdr 3.220 and that last-write time. `kit=` and `gui=` were left at R12-02-0 and 1.8.0. recv stays 3.158. trans stays 3.162. The app stays 1.8.0.

`docs/manuals/MSCC-Software-Versions-Addendum.md` was not edited. Line 25 still says Windows ms-sdr 3.219. Line 29 still says Windows servers 3.219 / 3.158 / 3.162 and still describes the gap: Windows readings return when the Windows ms-sdr sends them by default.

## Step 9 — lines as edited

`MainWindow.axaml` FM button is lines 1888-1892: `IsEnabled="False"`, `ToolTip.ShowOnDisabled="True"`, tip `FM coming in a later release`. `Command`, `CommandParameter`, and `Classes.mscc-selected` stayed. The FM Power slider and the Simplex checkbox were not edited.

`MainViewModel.cs`:

- `NoFm` is lines 8048-8050, after `CanonicalMode`.
- `SetModeAsync` is line 7769. After `string m = mode.Trim();`, lines 7773-7776 set `wanted`, call `NoFm`, and log when the mode changes.
- `PushVfo` line 7755: `SetModeAsync(NoFm(mode, hz))`.
- Favorite recall lines 4684 and 4687: `NoFm(fav.Mode, fav.FrequencyHz)`.
- `RetuneIfIllegalForRadioPersonalityAsync` lines 8249 and 8253: `NoFm(mode, target)`.
- VFO B restore line 8587: `NoFm(s.LastVfoBMode.Trim(), _vfoBFrequencyHz)`.

`ModeReported` was not changed. A mode the server reports is shown as reported.

WPF still has its own FM button at `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/MainWindow.xaml` line 2527. That file was not edited.

## Step 10 — compile and search

`dotnet build source\client\src\MSCC.Avalonia\MSCC.Avalonia.csproj -c Release` succeeded. 0 errors. 9 warnings (the count the build printed): CS8602 at `UdpRadioService.cs` 386 and 445, CS8625 at `UdpRadioTransport.cs` 292, CS0162 at `UdpRadioService.cs` 1789, 1845, and 2387, CS0067 for `AmpTempReported` and `AmpCurrentReported`, CS0414 for `MainViewModel._suppressAlcCommand`.

Search of `source/client/src` (not `bin`, not `obj`) for `SwrEnabled`, `SwrHfIp`, `SwrLfIp`, `SwrUdpPort`, `SwrMeterIpFilter`, `SwrMeterHostResolver`, `SwrStatusText`, `ApplySwrMeterSettings`, `SwrServersOnThisPc`, and `_swrMeter`: no hits. `SwrMeterService.cs` does not contain those names. The old-key comment is `ClientSettingsStore.cs` line 882: `SWR_ENABLE, SWR_UDP_PORT, SWR_HF_IP, SWR_LF_IP: old keys, ignored (the server relays the meter).`

## Publish and deploy

`publish-win-x64.ps1` succeeded. Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

`publish/` was not committed.

`deploy-to-working-folder.ps1 -PathCheck -NoShortcut` ended with `PathCheck: PASS`. No `-Target` and no servers path were passed.

`deploy-to-working-folder.ps1 -NoShortcut` succeeded. Last lines:

```
Deploy summary
Files copied: 311
Files removed: 0
Bytes freed: 0
Kit: R12-02-0
GUI: 1.8.0
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-avalonia
```

`findstr` on `C:\mscc-avalonia\ms-sdr-MKII.exe` finds `MSCC-VERSION ms-sdr 3.220`. The exe was not run. Shortcut was skipped.

## Not done

- No pull, push, release, or installer. Stew compiles `source\client\Avalonia.aip`.
- `docs/manuals/` was not edited (see the Addendum note above).
- WPF, the Pi tree, the Ubuntu tree, `Protocol/Opcodes.cs`, `usbavrcmd.h`, recv, trans, and every `.vcxproj` were not edited.
- recv, trans, and mscc-init were not built. ms-sdr was built once.
- The smoke list below was not run. FM was not exercised except by the source change that grays the button.

## Smoke checklist for Stew (after the command; FM is not tested except the button)

Before you start: close MSCC and the servers. Then compile `source\client\Avalonia.aip` in Actual Installer (or run `C:\mscc-avalonia` as it is for a first pass).

- [ ] Settings tab shows "SWR METER" with only the note. No checkbox, no port box, no IP boxes.
- [ ] The FM button is gray. Clicking it does nothing. Hovering shows "FM coming in a later release". LSB, USB, DIG-U, CW and AM still work.
- [ ] Windows host and Shack client on the same PC, meter set to the broadcast address (192.168.1.255) port 6999: FWD, REF and SWR show on the face during TX (TUN is fine).
- [ ] Same setup, TUN into a bad match: one SWR METER FAULT popup, red RESET on the face. RESET clears the fault (the reset goes through the server). TX works again.
- [ ] Windows host, remote client on another PC: the remote client shows the same meter readings. No IP is typed anywhere.
- [ ] Pi host, Shack client: still works as before.
- [ ] A client settings file that still has `SWR_HF_IP=` or `SWR_LF_IP=`: MSCC starts, shows the meter, and does not write those lines back.
- [ ] `%LocalAppData%\MSCC-Avalonia\server\mscc.ini` has `SWR_METER_TO_GUI=1;` and an empty `SWR_METER_IP=;` after a launch from the client. Any `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` lines you added are still there.
- [ ] The server log line `Swr_wifi_meter_main STARTED` shows `to_gui=1`.
- [ ] The client log no longer fills with `SWR meter (ms-sdr 0x0F)` lines.
- [ ] Optional, two meters: put `SWR_METER_IP_HF=hf-swr-meter.local;` and `SWR_METER_IP_LF=lf-swr-meter.local;` in the server `mscc.ini`, restart the servers, and switch between a Proficio band and an LF band. The server log says `band now LF` / `band now HF` and the face follows the right meter. (If a `.local` name does not resolve on Windows, use the meter's 192.168.x.x address instead.)
