# cmd-115 -- Avalonia on Windows: Remote audio (phones RX and mic TX, digital pair for WSJT-X, remote CAT on a COM port)

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/`. **Do not edit** `rpi/`, `Solidus/`, `installers/rpi/`, `linux/`, any server source, the WPF client or its Core (`mscc-ui/windows-work-tree/...`, read-only reference: you may copy code out of it into `Avalonia/`), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`.** **No new radio protocol commands.** Remote RX on/off and the audio-device opcodes the client already sends are unchanged. No firmware. Never commit bin/obj/publish, scratch files, or `.mscc-coord/status/*`. Keep each file's existing line endings (`core.autocrlf=true`) and touch only the lines you change. Stew pushes.
>
> **Hardware safety (Shack is the radio PC).** **Do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, or `Mscc-trans.exe`. Do not click Connect and do not connect to stew-HP. Do not open any audio device (no WaveOut, no WaveIn) and do not open any COM port.** Do not touch `%LocalAppData%\MSCC-NET9`. Stew does every live test.
>
> **Stop and report (do not work around):** a package will not restore; OneDrive locks `bin`/`obj` (report it, do not move the repo); `git fetch` shows origin moved (behind); the work needs a server change or a new protocol command; the Linux-path build in section 8 fails.
>
> **Time box.** One implementation pass, one verification pass (builds + the %TEMP% receiver test). One screenshot pass at 1024x600 of the Remote audio window (Phones and Digital paths), deleted afterward. No test projects or scratch files in the repo.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack at `2ed89c9e` (cmd-114 Build; ahead 4, behind 0). Follows cmd-114.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Backend | **NAudio 2.2.1, `NAudio.WinMM` package only** (pulls `NAudio.Core`; both are `netstandard2.0`, so `net9.0` needs no `-windows` TFM). It is the same library and version WPF ships and tests, it is already in Shack's NuGet cache, and WPF's capture path (`OrderedWaveIn`, built on NAudio's `WaveInBuffer`) can be copied as is. Raw winmm P/Invoke was rejected: it means rewriting buffer queues WPF already solved. No WASAPI package. |
| Device API | **MME only** (winmm), the same index and name space the cmd-113 Settings card already uses (`WindowsAudioConfig.GetOutputDevices/GetInputDevices`). WPF used WASAPI for non-default devices; Avalonia does not, so there is one index space and no mapping code. MME names are 31 characters; matching reuses `WindowsAudioConfig.ToMatchKey`. |
| Packaging | The package and the Windows-only files build **only when the MSBuild host is Windows**. Linux builds and the .deb do not see NAudio, so **Linux packaging is unchanged**. |
| Remote CAT on Windows | **A COM port, not a PTY**, exactly as WPF: ms-sdr's TS-2000 end is the **COM port chosen in the cmd-113 card** (`WindowsCommPortConfig`), opened with Win32 `CreateFile` (`NativeComPort`), and WSJT-X uses the **other end of a virtual pair** (Stew's pair is COM5 and COM15). The pair itself is a prerequisite Stew already has (Eltima; com0com also works). It is **not** installed or created by this cmd. If the port will not open, log it and show a one-line status warning; **Remote audio still works and nothing is locked out.** Bundling or detecting a virtual pair is a later cmd. |
| Source filter | `UdpAudioReceiver` ignores audio from any IP other than the connected host, same rule as cmd-114. `UdpRadioTransport` is **not** touched (it just passed review); the rule is copied into a small Core helper. |
| Turn Remote RX off before leaving | Unchanged (`MainViewModel.cs` Disconnect, around lines 2044-2052). |

## What I found (read-only)

- **WPF** (`MSCC.Wpf/RemoteAudio/`, `RemotePhonesLauncher.cs`, `ViewModels/MainViewModel.cs` 726-1200): `RemoteAfEngine` ties `UdpAudioReceiver` to `RemotePhonePlayer` (NAudio `WaveOutEvent` or WASAPI, fed by `NetworkWaveProvider` from the `JitterBuffer`) and `RemoteMicSender` (`OrderedWaveIn` capture, 48 kHz mono S16, MSA1 packets to host port 9101). Digital path: play device defaults to the Settings Digital Speaker (CABLE Input), mic to the Settings Digital Mic (CABLE Output), then any VAC; Phones: saved device name. Digital TX guard: `ApplyDigitalGuard(inDigital, keyed)`. CAT: `KenwoodCatPort` + `NativeComPort` on the `comm-port.ini` COM port, baud from the ini, PTT line from `PIN`.
- **Avalonia Linux** (`Avalonia/src/MSCC.Avalonia/RemoteAudio/`): same engine shape with `LinuxPhonePlayer` and `LinuxMicSender` (PortAudio push loops), `KenwoodCatPort` on a PTY (`System.IO.Ports`, fixed 38400), `LinuxDigitalIni`. `JitterBuffer.cs` and `PlaybackEq.cs` are identical to WPF's except the namespace, so WPF's `NetworkWaveProvider` ports as is. `RemoteAfWindow` and the MainViewModel remote flow (lines 3192-3440) are already shared code.
- **The only Windows gate** is `MainViewModel.IsRemoteAudioAllowed` (line 628: returns false on Windows) and the tip text `RemoteAudioTip` (line 643). The Remote button binds `IsRemoteAudioAllowed` (`Views/MainWindow.axaml` line 126).
- **`UdpAudioReceiver.cs`** (lines 24-45, 62-75) binds `0.0.0.0:9100` and never uses the sender address.

## Do this (Avalonia only)

### 1. Packaging (`MSCC.Avalonia.csproj`)

- Add property `MsccWindowsAudio` = `true` when `'$(MsccWindowsAudio)'==''` and `$([MSBuild]::IsOSPlatform('Windows'))`; it can be forced with `-p:MsccWindowsAudio=false`.
- When true: `<PackageReference Include="NAudio.WinMM" Version="2.2.1" />` and `<DefineConstants>$(DefineConstants);MSCC_WINDOWS_AUDIO</DefineConstants>`.
- When not true: `<Compile Remove="RemoteAudio\Windows\**" />`.
- No other csproj change. `Avalonia/publish-for-windows.ps1` needs no change.

### 2. Windows backend (new folder `Avalonia/src/MSCC.Avalonia/RemoteAudio/Windows/`)

Copy from WPF `MSCC.Wpf/RemoteAudio/`, change the namespace to `MSCC.Avalonia.RemoteAudio`, and mark each class `[System.Runtime.Versioning.SupportedOSPlatform("windows")]`:

- `NetworkWaveProvider.cs` as is (uses the existing Avalonia `JitterBuffer` and `PlaybackEq`).
- `OrderedWaveIn.cs` as is. If `using NAudio.CoreAudioApi` is unused, delete it. If it is truly needed, stop and report (do not add a WASAPI package).
- `NativeComPort.cs` as is.
- `WindowsPhonePlayer.cs` from `RemotePhonePlayer.cs`: **WaveOutEvent only** (`DeviceNumber` = the MME index, -1 = default, `DesiredLatency` = `Math.Clamp(jitterMs, 50, 200)`, `NumberOfBuffers` 3). Delete the WASAPI branch and `MMDeviceEnumerator`. `ListPlayDevices()` returns the tuple shape the engine already uses, `(int Index, string Name, string HostApi, int InCh, int OutCh)`, built from `WindowsAudioConfig.GetOutputDevices()` with `HostApi = "MME"`, plus first row `(-1, "Default Windows playback device", "", 0, 0)`.
- `WindowsMicSender.cs` from `RemoteMicSender.cs`: capture by MME index (default = device 0, as WPF), 48 kHz mono then stereo fallback, 10 ms buffers x 8, MSA1 to host port 9101. Delete the `MMDeviceEnumerator` name matching; `ListCaptureDevices()` returns the same tuple shape from `WindowsAudioConfig.GetInputDevices()` (`HostApi = "MME"`), first row `(-1, "Default Windows recording device", "", 0, 0)`. Add the Avalonia surface the engine calls: `DigitalPath` (bool) and `SetTxGuard(bool keyed)`, implemented with WPF's guard exactly: when not Digital call `CancelTxSilenceDump()` and `CancelLevelRamp()`; on a rising key-down while Digital call `BeginTxSilenceDump()`; `SetIdleSilence(DigitalPath && !keyed)`.
- `WindowsKenwoodCat.cs`: the Windows open path of WPF `KenwoodCatPort` (lines 26-73 and its read loop and PTT-line poll), wired to `WindowsCommPortConfig.Load()` (port name, baud from `BaudRates[BaudRateIndex]`, `Pin`) and `NativeComPort`. It exposes the same members Avalonia `KenwoodCatPort` has (`Engine`, `Log`, `IsOpen`, `PortName`, `PttPin`, `Stop`). If the stored port name is blank or looks like a PTY or `/dev/`, log `CAT skip: no COM port set in SETTINGS` and return.

### 3. Engine seam (shared code; keep Linux behavior identical)

- Add `IRemotePhonePlayer` and `IRemoteMicSender` interfaces (members the engine and window use today: `Start`, `Stop`, `Volume`, `Muted`, `TxSilence`, `Eq`, `BufferedMs`, `IsRunning`, `DigitalPath`, `SetTxGuard`, `Log`). `LinuxPhonePlayer` and `LinuxMicSender` get `: IRemotePhonePlayer` / `: IRemoteMicSender` and **no body change**.
- `RemoteAfEngine` holds the interfaces. One small factory file picks the backend: `#if MSCC_WINDOWS_AUDIO` and `OperatingSystem.IsWindows()` returns the Windows classes; otherwise the Linux classes. The static `PlayDevices` / `MicDevices` follow the same switch.
- `KenwoodCatPort` stays Linux-only. `MainViewModel.StartRemoteCat` (line 3260) uses the Windows CAT class on Windows under the same `#if`.
- In `MainViewModel` check the PortAudio-specific spots for Windows safety and fix only what breaks there: lines 3314-3316 (`LoadedLibraryPath` log), 3416, and 3495-3497 (`IsPulseApi` / `IsAlsaApi` labels). `HostApi` `"MME"` must flow through without exceptions.

### 4. Device defaults on Windows (`MainViewModel.ResolveRemotePlayDevice` / `ResolveRemoteMicDevice`, lines 3331-3366)

- **Digital:** saved name, then the card's Digital Out / Digital In (`WindowsAudioConfig.Load().DigitalSpeaker` / `.DigitalMic`, matched with WPF's `FindNamedAfDevice` rule, WPF `MainViewModel.cs` 1145-1161), then any VAC by WPF's `FindVacAfDevice` hints (1164-1178). This replaces the Linux `MSCC_Remote_RX` names and `LinuxDigitalIni` on Windows only.
- **Phones:** saved name, then the card's Phones Out / Phones Mic (`OperatorSpeaker` / `OperatorMic`), then the default device (-1). (WPF has no card fallback; this is an addition.)
- Picks made in the Remote audio window are saved by name as today (`SaveRemoteDeviceChoice`). Nothing writes `%LocalAppData%\MSCC-NET9`; the card remains the only writer.

### 5. Source filter in `UdpAudioReceiver`

- Add a Core helper `MSCC.Core.Protocol.HostSourceFilter` with `bool Accept(IPAddress sender)`. Rule exactly as `UdpRadioTransport.AcceptSender` (cmd-114): sender equals the configured host IP (map IPv4-mapped IPv6 to IPv4), or both the host and the sender are this computer (loopback or a local NIC unicast address; interface list built once, rebuilt only after a miss when older than 30 s). **IP only, not port.** Do not edit `UdpRadioTransport`.
- `UdpAudioReceiver.Start(int port)` gains a host argument (`Start(int port, string host)`); `RemoteAfEngine.StartRx` passes the connected host (MainViewModel passes `Host`). Use the sender endpoint from `Receive` (currently `remote`, line 64-69); drop non-matching datagrams before header parsing; count them in a new `DroppedPackets`; log once per distinct sender IP, up to 16: `Audio: ignored packets from {ip} (not the connected host {host})`.
- This applies on Linux too (shared file). Linux behavior with a single server is unchanged.

### 6. Enable Remote on Windows

- `IsRemoteAudioAllowed` (line 628): delete the Windows early return. Rule becomes: Host non-empty and not a local host (`IsLocalHost`). Launch Servers on with a local host stays blocked as today.
- `RemoteAudioTip` (line 643): one text for both platforms (the existing non-Windows text), with `Disabled if Server is this PC (local servers own audio and CAT).` Remove the "not in the Windows build yet" text.
- Remote audio window at 1024x600: no layout change expected; verify with the screenshot pass.

### 7. Warnings, not lockouts

- CAT open failure (pair missing or the port held by another program): log it and set the status line `Remote CAT not open: <port> (virtual COM pair needed for WSJT-X)`. Audio keeps running.
- Windows Firewall: the first Remote ON may prompt for inbound UDP 9100. That prompt is expected; Stew allows it on Private networks.

### 8. Verify (no servers, no devices, no COM ports)

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings from your edits.
- **Linux-path build:** `dotnet build Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj -c Release -p:MsccWindowsAudio=false`: 0 errors, and `NAudio.WinMM` not in the output folder. This proves Linux packaging has no new dependency.
- Throwaway PowerShell script in `%TEMP%` (not in the repo) that loads the built `MSCC.Core.dll` and checks `HostSourceFilter` only: host `127.0.0.1` accepts `127.0.0.1`; host `x.x.x.10` rejects `127.0.0.1`; host = this PC's LAN IPv4 accepts `127.0.0.1`; host `x.x.x.10` accepts `x.x.x.10`. Delete the script afterward.
- List the Windows play and capture devices with the new list functions only (names, no opening). Do not call `Start` on any player, sender, or CAT class.
- Confirm no `ms-sdr`, `mscc-recv`, `Mscc-trans`, or `MSCC.Avalonia` process is left running and `%LocalAppData%\MSCC-NET9` is unchanged.

### 9. Commit

Commit only. Message: `Avalonia: Windows remote audio (NAudio WinMM, COM-port CAT, source filter)`. Stage only your changed and new files under `Avalonia/`. No bin/obj.

## Report back to Stew

Commit hash; files changed and added; the two build results; the filter test results; the device lists found; the answers to the PortAudio spots in section 3; confirmation that no device or COM port was opened and no servers started.

## Later (not in this cmd)

Bundling or detecting a virtual COM pair (com0com / Eltima); WASAPI shared or exclusive output; per-app volume; sharing the host filter with `UdpRadioTransport`.

## Stew's check (printable; Shack, stew-HP servers running, WSJT-X set up as with WPF remote digital)

- [ ] Host = stew-HP, Launch Servers off, Connect. The **Remote** button is enabled. With Host 127.0.0.1 it is disabled.
- [ ] Click **Remote** (Phones): the Remote audio window opens and fits 1024x600. Play = your speakers, Mic = your headset. RX audio from stew-HP plays. The log shows `Remote AF started`.
- [ ] Phones TX (dummy load, low power): speak, the radio transmits your voice; release PTT returns to RX.
- [ ] Switch the window to **Digital**: Play defaults to CABLE Input, Mic to CABLE Output (or your saved picks). WSJT-X decodes the received audio.
- [ ] Remote CAT: the log shows `CAT TS-2000 on COM5` (your pair). WSJT-X on COM15 reads and sets frequency; Tune and PTT key the radio; no stuck PTT on stop.
- [ ] If the pair is not present the log and status say CAT is not open, and audio still works.
- [ ] Turn **Remote** off, then Disconnect: the log shows Remote RX off, stew-HP stops sending audio, the COM port is released, WSJT-X shows the port gone.
- [ ] With Remote on, change Host to 127.0.0.1 after Disconnect and connect locally (Launch Servers on): no remote audio is heard, the log may show `ignored packets from ... (not the connected host)`.
- [ ] Windows Firewall prompt on first Remote ON: allow on Private.
- [ ] On stew-HP after the pull: Linux builds, Remote audio (PortAudio + PTY CAT) works as before.
