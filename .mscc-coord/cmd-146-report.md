# cmd-146 report — Windows servers keep the I/Q streams open

Shack. Commit only. No push, no pull. No server exe and no MSCC exe was started. No Connect. `source/client/Avalonia.aip` and `source/client/Avalonia.aip.bak-2026-12-11-1706` were not touched. `%LocalAppData%` was not touched. `C:\mscc-av` was written only by `deploy-to-working-folder.ps1`.

## Step 0

```
git log -1 --format=%s
cmd-146: brief - port keep-I/Q-open audio switch fix to servers-windows

git rev-parse HEAD~1
7af216fe921e3a9400f4929061f8e685595c0e34

git log --oneline -5
8f678b0 cmd-146: brief - port keep-I/Q-open audio switch fix to servers-windows
7af216f cmd-145: report
f1dee85 cmd-145: stop report
7721997 cmd-145: keep I/Q streams open across audio switches (Ubuntu recv 3.161, trans 3.168, mscc 1.0.118)
36cc88d cmd-145: stop report

git status --short
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`git remote -v` is `https://github.com/N8VET/multus-mscc.git`. `git status -sb` was `## main...origin/main [ahead 1]`. `git cat-file -t df5b62b` and `git cat-file -t 7721997` printed `commit`. The named briefs, solutions, scripts, and `kit-versions.md` exist. MSBuild exists at `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`. `Get-Process` printed nothing.

Versions before the edit: recv `VERSION_MINOR` 159 at `extern.h` line 40, trans `VERSION_MINOR` 163 at line 37, ms-sdr `VERSION_MINOR` 221.

Step 0.7. The three exes in `source\servers-windows\output\` matched the three in `C:\mscc-av`.

| Exe | Length | LastWriteTime | SHA256 |
|---|---|---|---|
| `mscc-recv.exe` | 258048 | 2026-12-11T16:22:03.0502569-05:00 | `5DFA234C9D2CC0A7AAC6AE33D77AD822F8A454D243E2B9C8CF78CBB77D955854` |
| `Mscc-trans.exe` | 270336 | 2026-12-11T16:22:12.0491544-05:00 | `3B9EC5AECC31E64B5DB1169B7E437889039B259A8F0145C6C22AFF61024F01EB` |
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | `DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A` |

## Step 1 anchors and baseline

Recv `main.c` is 726 lines. These lines matched the brief exactly: 133 `sdrAudioCallback`, 140 `gNumNoInputs`, 280 `}`, 282 `Print_Message_Box`, 318 `manage_stream_locked` prototype, 426 `}`, 428 `/*void Get_Pulse_Devices()`, 602 the `recv %d.%d (TX mute` fprintf, 721 `manage_stream(0, 0, 2);`.

Trans `main.c` is 785 lines. These matched exactly: 89 `sdrAudioCallback` prototype through line 93, 95 `gNumNoInputs`, 131 the PortAudio comment, 281 `}`, 296 `trans_null_flush_done`, 300 the prototype, 444 `}`, 446 the `%LocalAppData%\MSCC-AV` comment, 547 the `alc dB)` fprintf, 747-758 the shutdown block, 759 `Sleep(100);`.

Trans `udp_thread.c`: `CMD_SET_AUDIO_DEVICE` is at line 499. The cases are `DIGITAL_AUDIO` (504), `OPERATOR_AUDIO` (518), and `REMOTE_AUDIO` / `REMOTE_DIGITAL_AUDIO` (526-542). They sit in the 499-545 range. The Windows names are `DIGITAL_AUDIO` and `OPERATOR_AUDIO`.

The two prescribed MSBuild commands on the untouched tree printed `All outputs are up-to-date`, Build succeeded, 0 Warning(s), 0 Error(s). They did not recompile, so they did not produce the cmd-136 warning count. A Rebuild of that same untouched tree was then run so step 5 had a real compile baseline. That Rebuild succeeded: recv 32 Warning(s), 0 Error(s); trans 42 Warning(s), 0 Error(s). Same counts as cmd-136.

## What the new code does

Recv. `iq_open_locked` opens the radio I/Q input once, input only, at `mystate.samplerate`, and starts `sdrIqOnlyCallback`. If that stream is already open at the same rate and device, it returns 0. A rate or device change closes playback first, then the I/Q stream, then opens again. A failed open or start is one log line and the error return. The I/Q callback runs the old receive DSP and writes stereo frames into a ring. `play_open_locked` opens a second output-only stream on the chosen device, two channels, same rate, and `sdrPlayOnlyCallback` reads the ring. `play_close_locked` stops and closes only that playback stream. `manage_stream(1, ...)` makes sure I/Q is open, then opens playback if it is not already open. `manage_stream(0, ...)` closes playback only. `manage_stream_close_all` closes playback, then I/Q, and is used at shutdown.

The ring primes to 64 ms (6144 frames at 96 kHz), trims the read rate by at most 300 ppm with linear interpolation, skips back to the target if the ring grows past 13000 frames, and goes silent and re-primes after an underrun. There is no resampler. Both streams run at the I/Q rate under MME.

Trans. `iq_open_locked` opens the radio I/Q output once and starts `sdrIqPlayOnlyCallback`, which reads the mic ring and runs the old TX DSP. `mic_open_locked` opens a second input-only mic stream. `mic_close_locked` closes only the mic. `manage_stream(1, device, ...)` opens I/Q if needed, then the mic; `device < 0` leaves I/Q running with no mic. `manage_stream(0, ...)` closes the mic only. Shutdown calls `manage_stream_close_all`, mic first, then I/Q. A one-channel mic still reaches `framesToComplex` as one channel (the left sample is kept). Remote opens no mic. The same 64 ms ring, without a resampler, sits between the mic clock and the I/Q clock.

New log lines, each also carrying `PA <code> '<text>' host='<MME text>'` on a failure:

- `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f ...`
- `manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f ...`
- recv: `manage_stream. PLAY OPEN OK device=%d name='%s' api='%s' rate=%.0f`
- recv: `manage_stream. PLAY OpenStream FAILED ...` and `PLAY StartStream FAILED ...`
- trans: `manage_stream. MIC OPEN OK device=%d name='%s' api='%s' rate=%.0f channels=%d`
- trans: `manage_stream. MIC OpenStream FAILED ...` and `MIC StartStream FAILED ...`
- trans UDP: `CMD_SET_AUDIO_DEVICE DIGITAL digital mic open FAILED (status %d); I/Q keeps running, no mic`
- trans UDP: `CMD_SET_AUDIO_DEVICE OPERATOR operator mic open FAILED (status %d); I/Q keeps running, no mic`

Compared with the Pi commit `df5b62b`: this port has no resampler and no ring-bypass path, because Windows had one full-duplex MME stream and both new streams stay at the I/Q rate. Failure lines add the MME host text. `play_open_locked` takes the device only. Recv `udp_thread.c` is unchanged. Trans `udp_thread.c` changes only `CMD_SET_AUDIO_DEVICE` (Remote opens no mic; Digital and Operator log a failed mic open and leave I/Q running). `CMD_SET_MAIN_MODE` and `CMD_GET_SET_MIC_DEVICE` (including its `Sleep(50)`) are unchanged. The Windows one-channel mic still uses a one-channel `framesToComplex` call.

## Step 4 audit

`git diff --numstat` of the code commit:

| File | Insertions | Deletions |
|---|---|---|
| recv `main.c` | 385 | 119 |
| recv `extern.h` | 1 | 1 |
| trans `main.c` | 433 | 178 |
| trans `udp_thread.c` | 15 | 5 |
| trans `extern.h` | 1 | 1 |

The brief's prototype was recv `main.c` 385/120 and trans `main.c` 433/179. Each is one deletion inside the 10-line tolerance. `udp_thread.c` is 15/5. The `.c` numstat is not a whole-file rewrite. Recv and trans `main.c` and both `extern.h` stayed LF (0 CR). `udp_thread.c` stayed CRLF (CR count equals LF count, 1481).

String counts matched the prototype: `Sleep(80)` 0, `I/Q OPEN OK` 1, `PLAY OPEN OK` 1 on recv, `MIC OPEN OK` 1 on trans, `Pa_OpenStream(` 2, `Pa_CloseStream(` 4, `manage_stream_close_all(` 2, `retry` 0, `fallback` 0, in each `main.c`.

`mic_dev(` remains in the Digital case (two calls: digital device, then the operator device if that index is missing), the Operator case (one call), and the unchanged `CMD_GET_SET_MIC_DEVICE` case (line 1135). The Remote case does not call it. `manage_stream(1, -1, 2)` appears once, in the Remote case, with the comment `I/Q stays open, no mic`.

## Step 5 build

The same two MSBuild commands, after the edits. Both succeeded. Recv 32 Warning(s), 0 Error(s). Trans 42 Warning(s), 0 Error(s). Neither count is above the rebuild baseline. No warning line names `main.c` or `udp_thread.c`. `ms-sdr-MKII` was not built.

`findstr` exit 0 on all of these, in `source\servers-windows\output\`:

- `MSCC-VERSION sdrcore-recv 3.161` in `mscc-recv.exe`
- `MSCC-VERSION sdrcore-trans 3.168` in `Mscc-trans.exe`
- `MSCC-VERSION ms-sdr 3.221` in `ms-sdr-MKII.exe`
- `MSCC-AV/server` in recv and trans
- `I/Q OPEN OK` in recv and trans
- `PLAY OPEN OK` in recv
- `MIC OPEN OK` in trans

| Exe | Length | LastWriteTime | SHA256 |
|---|---|---|---|
| `mscc-recv.exe` | 260608 | 2026-12-12T14:29:12.0832035-05:00 | `227F477E72DC501EF528D393F9961BC3FE83C97FC0DFB7E14ADC361918BC21C0` |
| `Mscc-trans.exe` | 273408 | 2026-12-12T14:29:21.9492362-05:00 | `35AA0242A96E1DA13252C8E5E84D3431FA5D500F13DB43A9C414AC9292E63C3A` |
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 | `DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A` |

## kit-versions.md

The `windows-servers=` line, as committed. `kit=` stays `R12-02-0`. `gui=` stays `1.8.0`. The Ubuntu and Pi lines were not edited.

```
windows-servers=no VERSIONINFO; source/servers-windows/output/; ms-sdr 3.221; ms-sdr-MKII.exe 2026-12-11 16:18:37; mscc-recv.exe 2026-12-12 14:29:12; Mscc-trans.exe 2026-12-12 14:29:21; recv 3.161, trans 3.168
```

## Code commit

`6203b57e883ae197574f12031beaa2e754bd11eb`

```
cmd-146: keep I/Q streams open across audio switches (Windows recv 3.161, trans 3.168)
```

`git diff --stat` of that commit: 6 files changed, 836 insertions, 305 deletions. After it, `git status --short` listed only the two `Avalonia.aip` lines.

## Publish and deploy

From `source\client`. Publish exit 0. No `: error` line. Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

`git status --short` after publish was still only the two `.aip` lines. `Get-Process` printed nothing.

`-PathCheck -NoShortcut` exit 0, `PathCheck: PASS`. It wrote nothing. One warning, not two:

```
WARNING: Avalonia.aip still has mscc-av-R12-11-0-install; Stew edits it by hand
```

The cmd-136 pair was two lines (`C:\mscc-avalonia` and the old setup name). This run printed only the setup-name line. No `pre-rename` line. The `.aip` was not edited.

Deploy (`-NoShortcut` only, no `-AllowPreRenameServers`) exit 0. No `WARNING` line and no `pre-rename` line.

```
Files copied: 311
Files removed: 0
Bytes freed: 0
Kit: R12-02-0
GUI: 1.8.0
Target: C:\mscc-av
```

`C:\mscc-av` hashes match `source\servers-windows\output\`. Recv and trans match the step 5 hashes. `ms-sdr-MKII.exe` matches the step 0.7 hash. `findstr` of the three `MSCC-VERSION` tags on the `C:\mscc-av` copies exited 0.

| Exe in `C:\mscc-av` | Length | LastWriteTime |
|---|---|---|
| `mscc-recv.exe` | 260608 | 2026-12-12T14:29:12.0832035-05:00 |
| `Mscc-trans.exe` | 273408 | 2026-12-12T14:29:21.9492362-05:00 |
| `ms-sdr-MKII.exe` | 400896 | 2026-12-11T16:18:37.4133867-05:00 |

`Get-Process` after the deploy printed nothing.

## Open items

The freeze has not been reproduced on Windows. The Linux collision was ALSA. The first test of this port on Windows hardware is Stew's NEW-HP run below. The Windows servers now run two MME streams at 96000 Hz with a 64 ms ring, about 64 ms more latency on playback and on the mic path, the same as the Pi. The kit number, the kit docs, and the installer compile are Stew's at release. The Ubuntu and Pi lines of `kit-versions.md` were not touched.

## Confirmation

No server or MSCC exe was run on Shack. No Connect. No pull, merge, rebase, or push. No `gh`. No exe or dll was committed. Only the six named files were edited. `ms-sdr` was not rebuilt. No `.vcxproj` and no `.sln` was edited. The client source was not edited. `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` were not touched. The real `%LocalAppData%` was not touched. `C:\mscc-av` was written only by the deploy script. No new protocol command. No retry and no fallback was added. `mscc-station` was not touched.

## Printable test checklist for Stew (after Build finishes)

**Setup.** Host: **NEW-HP** (not Shack) with the radio plugged in and the spectrum analyzer on the radio's RF output. Client: MSCC-AV on NEW-HP, connected to the NEW-HP servers (127.0.0.1), plus, for the Remote phones tests, MSCC-AV on a second PC connected to NEW-HP by its 192.168 address. Logs on NEW-HP: `%LocalAppData%\MSCC-AV\server\logs\sdrcore-recv.log` and `...\sdrcore-trans.log` (rewritten at each server start, so they cover this run only).

**Before you start (on Shack and NEW-HP)**
- [ ] Shack: compile `source\client\Avalonia.aip` in Actual Installer (SourceDir `C:\mscc-av`). The installer is `testing\windows\mscc-av-<kit>-install.exe`.
- [ ] NEW-HP: close MSCC-AV and stop the servers (`C:\mscc-av\Start-MsccServers.bat stop` if the old build is installed). Run the installer.
- [ ] NEW-HP, PowerShell, the three versions are in the installed exes. This prints three tags: `ms-sdr 3.221`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`:
  `[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes('C:\mscc-av\ms-sdr-MKII.exe')) | Select-String -AllMatches 'MSCC-VERSION [A-Za-z-]+ [0-9.]+' | % { $_.Matches.Value }` (repeat with `mscc-recv.exe` and `Mscc-trans.exe`)
- [ ] Plug in the radio. Start MSCC-AV, Launch Servers (or `C:\mscc-av\Start-MsccServers.bat start`). The logs begin clean at each server start.

**Connect and baseline**
- [ ] Connect. The spectrum and waterfall are moving.
- [ ] Audio is heard on the path you normally start on.

**Rapid switching (the main test)**
- [ ] Switch audio between **Local phones**, **Remote phones** and **Digital** about 30 times, fast, in no fixed order (click again as soon as the last switch lands). Include Remote to Digital, Digital to Local, and Local to Remote several times.
- [ ] **The spectrum and waterfall never freeze,** at any point during the 30 switches.
- [ ] After the last switch the spectrum is still moving. Wait 30 seconds. It keeps moving.

**Audio on each path**
- [ ] **Local phones:** audio comes out of the local speaker or headset. Level and quality sound the same as before.
- [ ] **Remote phones:** audio comes out on the remote client.
- [ ] **Digital:** audio reaches the digital path (the VirtualA input of your digital program, or the meter you normally watch).
- [ ] Audio is present on all three **after** the 30 switches, not only before.

**Transmit after switches (this covers the trans side)**
- [ ] Switch to **Local phones**, then do a few more quick switches ending on Local phones. Key **voice TX** into the SA: RF appears and the modulation follows your voice, with the mic level where it was before. Unkey.
- [ ] Switch to **Remote phones** and do voice TX from the remote client: RF appears and the modulation follows the voice. Unkey.
- [ ] Switch to **Digital** and transmit your digital signal as you normally do (or TUNE): RF appears on the analyzer. Unkey.
- [ ] After each TX the spectrum is still moving and RX audio comes back.

**CW and TUNE**
- [ ] Switch to CW mode and key CW TX into the SA: the carrier appears on the analyzer. Unkey.
- [ ] Press TUN: the carrier appears on the analyzer. Release.
- [ ] After CW and TUN the spectrum has kept moving, RX audio returns, and switching audio paths still works.

**Log checks (PowerShell on NEW-HP, after the tests)**

```powershell
$d = "$env:LOCALAPPDATA\MSCC-AV\server\logs"
@(Select-String -Path "$d\sdrcore-recv.log"  -SimpleMatch 'FAILED').Count       # expect 0
@(Select-String -Path "$d\sdrcore-trans.log" -SimpleMatch 'FAILED').Count       # expect 0
@(Select-String -Path "$d\sdrcore-recv.log"  -SimpleMatch 'I/Q OPEN OK').Count  # expect 1
@(Select-String -Path "$d\sdrcore-trans.log" -SimpleMatch 'I/Q OPEN OK').Count  # expect 1
Select-String -Path "$d\sdrcore-recv.log"  -SimpleMatch 'PLAY OPEN OK' | Select -Last 5
Select-String -Path "$d\sdrcore-trans.log" -SimpleMatch 'MIC OPEN OK'  | Select -Last 5
```

- [ ] Both **FAILED** counts print **0**.
- [ ] Both **I/Q OPEN OK** counts print **1** (the I/Q stream opened once, at server start, and never again).
- [ ] **PLAY OPEN OK** shows a fresh line for each recent switch (one more is normal: ms-sdr sends the audio device at startup). **MIC OPEN OK** shows lines for the Local and Digital switches (Remote opens no mic).
- [ ] If the log folder is empty or missing: `Get-ChildItem "$env:LOCALAPPDATA\MSCC-AV\server" -Recurse -Filter sdrcore-*.log` shows where the servers wrote them.
- [ ] If any test above fails, keep both logs for Build Commander: `Get-Content "$d\sdrcore-recv.log" -Tail 60` and `Get-Content "$d\sdrcore-trans.log" -Tail 60`. A failed playback or mic open now shows as one line with `FAILED`, the device name, the PortAudio error and the MME text, and the spectrum keeps running.

**Then**
- [ ] Release to-do (not now): the kit number, the kit docs, the installer file name, the GitHub Release upload. The Ubuntu and Pi lines of `kit-versions.md` are separate.
