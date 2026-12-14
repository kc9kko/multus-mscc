# cmd-145 report — Ubuntu servers keep the I/Q streams open

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-12.

The servers are still running. They were not stopped after step 9. Step 9 is a pass: one `I/Q OPEN OK` in each log, and `FAILED` is 0 in both. The second `PLAY OPEN OK` and the second `MIC OPEN OK` are ms-sdr's startup `CMD_SET_AUDIO_DEVICE` and are expected.

Two earlier stops are in git. `36cc88dbf1923af0f25b43079a101aa886dc2510` stopped because a direct run of `build-servers-deb.sh` exited 126 (`Permission denied`; the script is mode 644). `f1dee85a44762ba701a4ed7961208837b0cf3c08` stopped on the literal "one PLAY / one MIC" count. This resume accepted that count and finished steps 10 and 11.

## Commits

- Code: `77219970f1a92947ce38fd5764c2c1d53559590a` `cmd-145: keep I/Q streams open across audio switches (Ubuntu recv 3.161, trans 3.168, mscc 1.0.118)`
- Report: this commit

## Pre-check

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log -1 --format=%s` at the start of the order:

```
cmd-145: brief - port keep-I/Q-open audio switch fix to servers-linux
```

`git rev-parse HEAD~1`:

```
24ccc280101ad07970a23a27f14966f4141ff134
```

`git log --oneline -5` at the start:

```
483e8ed cmd-145: brief - port keep-I/Q-open audio switch fix to servers-linux
24ccc28 cmd-144: report
df5b62b cmd-144: keep I/Q streams open across audio switches (recv 3.161, trans 3.168, mscc 1.0.117)
ece2bc3 cmd-144: stop report
0ae4a41 cmd-144: brief
```

`git status -sb` was `## main...origin/main [ahead 1]`. `git rev-list --left-right --count origin/main...HEAD` printed `0	1`. `git status --short` was empty. `git cat-file -t df5b62b` printed `commit`. The required files and `releases/_old/` existed.

Versions in the tree before the edits: control `Version: 1.0.117`, recv `VERSION_MINOR 158`, trans `VERSION_MINOR 164`, ms-sdr `VERSION_MINOR 217`.

Tools: gcc 15.2.0, g++ 15.2.0, GNU Make 4.4.1, dpkg-deb 1.23.7 (amd64), readelf 2.46, pkexec 127, python3 3.14.4, pkg-config 2.5.1. `uname -m` printed `x86_64`. `libpulse-dev`, `libasound2-dev`, and `libusb-1.0-0-dev` were installed. `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` printed `wayland wayland-0`.

`pgrep -a 'MSCC.Avalonia|MSCC-AV'` printed nothing. `ps -o pid,etime,cmd -C ms-sdr,sdrcore-recv,sdrcore-trans` printed only the header. No server was running. The radio was plugged in: `lsusb` showed `16c0:05dc`, and `arecord -l` listed card `IQ [Multus IQ]`.

`dpkg-query` before the install:

```
mscc 1.0.117 amd64 install ok installed
mscc-av 1.8.0-5 amd64 install ok installed
mscc-avalonia 1.8.0-3 amd64 deinstall ok config-files
```

`strings` on the installed binaries before the install: `@MSCC-VERSION sdrcore-recv 3.158`, `@MSCC-VERSION sdrcore-trans 3.164`, `MSCC-VERSION ms-sdr 3.217`.

`ls -la --time-style=full-iso` (read only; the same listing after the install):

```
/home/stew/.local/mscc/*.ini
-rw-r--r-- 1 stew stew  878 2026-09-09 10:51:41.053630691 -0400 Multus_mscc.ini
-rw-r--r-- 1 stew stew  257 2026-09-09 10:51:41.054458517 -0400 amp-cal-status.ini
-rw-r--r-- 1 stew stew  391 2026-10-07 11:01:47.068621879 -0400 amplifier.ini
-rw-rw-r-- 1 stew stew  388 2026-11-27 09:39:31.673327351 -0500 amplifier_cal.ini
-rw-r--r-- 1 stew stew  119 2026-12-02 19:43:01.726906479 -0500 comm-port.ini
-rw-r--r-- 1 stew stew  226 2026-12-02 19:43:01.726357203 -0500 cw.ini
-rw-r--r-- 1 stew stew   16 2026-12-02 19:43:01.727955626 -0500 digital-microphone.ini
-rw-r--r-- 1 stew stew    8 2026-12-02 19:43:01.727425645 -0500 digital-speaker.ini
-rw-rw-r-- 1 stew stew   57 2026-09-27 18:00:15.667402951 -0400 freq_cal.ini
-rw-r--r-- 1 stew stew  152 2026-12-02 19:43:01.725828887 -0500 i2c.ini
-rw-rw-r-- 1 stew stew  486 2026-12-12 09:55:40.549134538 -0500 iq.ini
-rw-r--r-- 1 stew stew   97 2026-09-09 10:51:41.054630700 -0400 mfc_controller.ini
-rw-r--r-- 1 stew stew  243 2026-12-02 19:43:01.725119360 -0500 mscc.ini
-rw-r--r-- 1 stew stew   32 2026-12-02 19:43:01.728994711 -0500 operator-microphone.ini
-rw-r--r-- 1 stew stew   32 2026-12-02 19:43:01.728468979 -0500 operator-speaker.ini
-rw-r--r-- 1 stew stew   79 2026-11-30 16:03:21.347816918 -0500 power.ini
-rw-rw-r-- 1 stew stew  385 2026-12-03 15:09:03.814328673 -0500 power_cal.ini
-rw-r--r-- 1 stew stew  352 2026-10-07 11:05:31.895245331 -0400 recv-iq.ini
-rw-r--r-- 1 stew stew  436 2026-09-09 10:51:41.055630710 -0400 remote-mic.ini
-rw-r--r-- 1 stew stew  356 2026-11-02 17:30:44.062317116 -0500 remote-phones.ini
-rw-r--r-- 1 stew stew 1571 2026-09-09 10:51:41.055630710 -0400 sdrcore_recv.ini
-rw-r--r-- 1 stew stew   27 2026-12-12 09:57:21.459485676 -0500 startup.ini
-rw-r--r-- 1 stew stew  857 2026-12-12 09:57:32.463082779 -0500 user_controls.ini

/home/stew/.config/MSCC:
drwxrwxr-x  2 stew stew 4096 2026-09-28 13:14:36.475881085 -0400 .
drwx------ 25 stew stew 4096 2026-12-11 20:00:20.809183725 -0500 ..
-rw-rw-r--  1 stew stew 2270 2026-11-13 12:16:04.189202223 -0500 mscc-avalonia.ini
-rw-rw-r--  1 stew stew  194 2026-10-07 10:58:07.665499787 -0400 mscc-favorites.ini
-rw-rw-r--  1 stew stew  446 2026-12-12 09:56:08.092367910 -0500 mscc-lastused-vfob.ini
-rw-rw-r--  1 stew stew 1130 2026-12-12 09:57:21.879993109 -0500 mscc-lastused.ini

/home/stew/.config/MSCC-AV:
drwxrwxr-x  4 stew stew 4096 2026-12-11 18:52:02.997968340 -0500 .
drwx------ 25 stew stew 4096 2026-12-11 20:00:20.809183725 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-12 09:55:07.382578328 -0500 host
-rw-rw-r--  1 stew stew   75 2026-12-11 18:52:02.997968340 -0500 migrated-from-MSCC-Avalonia.txt
-rw-rw-r--  1 stew stew 2811 2026-12-12 09:58:59.722822125 -0500 mscc-av.ini
drwxrwxr-x  2 stew stew 4096 2026-12-11 18:52:02.994821420 -0500 skins
```

## Step 1

Sites before the patch.

recv `main.c`: `sdrAudioCallback` prototype 103, definition 405; `gNumNoInputs` 119; `g_split_streams` 131; `stream_out` 132; `digi_ring_reset` 156; `sdrIqOnlyCallback` 430; `sdrPlayOnlyCallback` 449; `manage_stream_close_all` 506; `manage_stream_locked` 535 with `static int started` at 538; full-duplex branch 711-750; `Sleep(80)` 776; startup log `Opening FULL-DUPLEX stream` 1219; shutdown `manage_stream_close_all()` 1250.

trans `main.c`: `g_split_streams` 148; `stream_mic` 149; `mic_ring_reset` 172; `mic_ring_begin_block` 191; `sdrAudioCallback` 440; `sdrMicOnlyCallback` 486; `sdrIqPlayOnlyCallback` 512; `manage_stream_close_all` 545; `open_start_stream_once` 569; `manage_stream_locked` 872 with `static int stream_running` at 875; `Sleep(80)` 933; startup block 1290-1343; shutdown `Pa_CloseStream(stream)` 1359.

trans `udp_thread.c`: Digital fallback `manage_stream(1, -1, 2)` at 588; Remote `manage_stream` calls 647-650; `CMD_SET_MAIN_MODE` Digital branch 1462-1492, R-DIGITAL voice `manage_stream` at 1482.

Outside `main.c`, after leaving out comment lines and the unbuilt `sdrcore-trans.c`, the only users of the `stream` variable are `recv/sources/cw_carrier_rx.c` and `trans/sources/cw_carrier.c`. No other user of `stream`, `stream_out`, or `stream_mic` was found.

`git apply --check -v` exited 0 on all three. recv `main.c`: offsets 3, 3, 3, and 6. trans `main.c`: offset 3. trans `udp_thread.c`: offsets 3, 3, and 4. Each later `git apply -v` printed `Applied patch ... cleanly.`

## Code commit

```
 .../packaging/mscc/packaging/DEBIAN/control        |   2 +-
 source/servers-linux/recv/sources/extern.h         |   2 +-
 source/servers-linux/recv/sources/main.c           | 544 +++++++++----------
 source/servers-linux/trans/sources/extern.h        |   2 +-
 source/servers-linux/trans/sources/main.c          | 590 +++++++++------------
 source/servers-linux/trans/sources/udp_thread.c    |  11 +-
 6 files changed, 501 insertions(+), 650 deletions(-)
```

Hash: `77219970f1a92947ce38fd5764c2c1d53559590a`. The control diff is `Version: 1.0.117` to `Version: 1.0.118` and nothing else.

### recv

`iq_open_locked` leaves the radio's capture stream alone when it is already open on the same device and rate. A rate or device change closes playback first, then closes and reopens `stream` as capture-only (`sdrIqOnlyCallback`). `play_open_locked` opens only `stream_out` (`sdrPlayOnlyCallback`), at the speaker rate, with a resampler when that rate is not the I/Q rate. `play_close_locked` stops and closes `stream_out` only. `manage_stream(1, ...)` opens the I/Q stream if it is closed, then the playback stream. `manage_stream(0, ...)` closes only playback. Shutdown calls `manage_stream_close_all`, which closes playback and then the I/Q stream.

Log lines:

- `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. PLAY OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. PLAY resampler create FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. PLAY OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. PLAY StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`

### trans

`iq_open_locked` leaves the radio's playback stream alone when it is already open on the same device and rate. A change closes the mic first, then closes and reopens `stream` as output-only (`sdrIqPlayOnlyCallback`). `mic_open_locked` opens only `stream_mic` (`sdrMicOnlyCallback`). The old `alt_rates` loop and the "retry open with 2 channels" path stay. `mic_close_locked` stops and closes `stream_mic` only, and asks the I/Q callback to flush the mic ring. `manage_stream(1, device < 0, ...)` opens the I/Q stream and no mic. `manage_stream(0, ...)` closes only the mic. Shutdown calls `manage_stream_close_all`, which closes the mic and then the I/Q stream. Remote audio, and the Remote-digital voice path, call `manage_stream(1, -1, 2)`. A failed Digital mic open does not open a second "no mic" stream.

Log lines:

- `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. MIC OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. MIC resampler create FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. MIC OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. MIC StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `UDP Thread. CMD_SET_AUDIO_DEVICE DIGITAL digital mic open FAILED (status %d); I/Q keeps running, no mic`

## Static audit

`git status --short` before the commit listed exactly the six named files. recv `Pa_OpenStream(&stream,` is one hit, line 550, inside `iq_open_locked`. `Pa_CloseStream(stream)` is lines 506, 529, and 563, all in `manage_stream_close_all` or `iq_open_locked`. trans `Pa_OpenStream(&stream,` is one hit, line 576, inside `iq_open_locked`. `Pa_CloseStream(stream)` is lines 536, 558, and 590. `sdrAudioCallback` and `Sleep(80)` are gone from both `main.c` files. Added lines matching `retry` or `fallback` are only the two strings that already existed: `manage_stream. dual: mic retry OK rate=%.0f` and `manage_stream. retry open with 2 channels`.

## Build

The build that produced the deb, from the repo root:

```
chmod u+x source/servers-linux/build/build-portaudio-deb.sh
bash ./source/servers-linux/build/build-servers-deb.sh
chmod 644 source/servers-linux/build/build-portaudio-deb.sh
```

Exit 0. `ms-sdr: 8 warnings`. `recv: 18 warnings`. `trans: 19 warnings`. Recv 18 and trans 19 match the unedited tree. No new recv or trans warning. `arch: x86-64 OK`. `ms-sdr version (not bumped): 3.217`. After `chmod 644`, `git status --short` showed no mode change.

Packed file `testing/amd64/mscc_1.0.118_amd64.deb`. Size `1265968` bytes. sha256 `daaa97df05e08551de4d67b6ba07ec0d29632316d8ba1d1781a4ca84a32703f4`.

`dpkg-deb -f`:

```
Package: mscc
Version: 1.0.118
Architecture: amd64
```

Packed `strings`: `MSCC-VERSION ms-sdr 3.217`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`. `readelf -h` Machine on all three: `Advanced Micro Devices X86-64`. `readelf -d` on recv and trans: `RUNPATH` `/usr/local/lib`. `/tmp/cmd145-x` was deleted.

## Install

Step 7, right before the install: `mscc status` showed `sdrcore-recv`, `sdrcore-trans`, and `ms-sdr` stopped, package `mscc 1.0.117`, recv 3.158, trans 3.164, ms-sdr 3.217, summary `FAIL=0` exit 0. `pgrep -a 'ms-sdr|sdrcore'` printed nothing. No server was running, so `mscc stop` was not run.

Password prompt shown: `2026-12-12 13:37:55 EST`.

`pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc_1.0.118_amd64.deb` exited 0. apt upgraded `mscc` from 1.0.117 to 1.0.118. debconf had no tty and fell back to Noninteractive. `apt autoremove` was not run. The package `postinst` reported the servers were not running, left `~/.local/mscc` untouched, and ran its own virtual-audio setup.

After install:

```
mscc 1.0.118 amd64 install ok installed
mscc-av 1.8.0-5 amd64 install ok installed
```

`strings` on `/usr/share/mscc/binaries/` and on `$HOME/mscc/` for all three: `MSCC-VERSION ms-sdr 3.217`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`. sha256 of `$HOME/mscc/sdrcore-recv` equals `/usr/share/mscc/binaries/sdrcore-recv` (`69ead43d048e9040d1a3a254548d33cc5f8189391d70beed8a60c560e4c32b23`). Same for trans (`84dbc8bfe67b32b8a633ce3be48825147a41919430a1e145fcd27563eee68723`). `ldd` on both shows `libportaudio.so.2 => /usr/local/lib/libportaudio.so.2`.

The step 8 directory listing matched the step 0 listing above, including every timestamp.

`pactl list cards short` (read only):

```
59	alsa_card.pci-0000_00_01.1	alsa
60	alsa_card.pci-0000_00_14.2	alsa
632	alsa_card.usb-www.multus-sdr.com_Multus_IQ_0904032824220D10-01	alsa
```

## Step 9

The radio was present, so `mscc start` ran. Exit 0. `mscc status` then showed `mscc 1.0.118`, `mscc-av 1.8.0-5`, `ms-sdr 3.217`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`, and all three servers running. Its printed summary also said `FAIL=2` because the status scan did not match the ALC3227 name; the logs below opened that device and did not log `FAILED`. The shell exit of that `mscc status` was 0.

recv:

```
75:[12:18:41:52][73] manage_stream. I/Q OPEN OK device=2 name='Multus IQ: USB Audio (hw:2,0)' rate=96000
79:[12:18:41:52][77] manage_stream. PLAY OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
120:[12:18:41:58][118] manage_stream. PLAY OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
```

trans:

```
67:[12:18:41:53][67] manage_stream. I/Q OPEN OK device=2 name='Multus IQ: USB Audio (hw:2,0)' rate=96000
70:[12:18:41:53][70] manage_stream. MIC OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
176:[12:18:41:58][176] manage_stream. MIC OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
```

`grep -c 'I/Q OPEN OK'` printed 1 in each log. `grep -c 'FAILED'` printed 0 in each log. The second playback line and the second mic line are the startup `CMD_SET_AUDIO_DEVICE` (opcode 1, operator) from ms-sdr. Accepted.

Servers left running:

```
56797 /home/stew/mscc/sdrcore-recv
56819 /home/stew/mscc/sdrcore-trans
56841 /home/stew/mscc/ms-sdr
```

Those same three pids were still running after the releases move. No client process.

## Where the deb went

Moved `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` to `releases/_old/mscc_1.0.117_amd64.deb`.

Copied `testing/amd64/mscc_1.0.118_amd64.deb` to `releases/ubuntu-amd64/mscc_1.0.118_amd64.deb`. `cmp` was clean. Both sha256 values are `daaa97df05e08551de4d67b6ba07ec0d29632316d8ba1d1781a4ca84a32703f4`. `dpkg-deb -f` on the official copy: `mscc`, `1.0.118`, `amd64`. The scratch copy remains in `testing/amd64/`. `mscc-av_1.8.0-5_amd64.deb`, `install-mscc.sh`, `README.md`, `INSTALL.md`, and `CHANGELOG.md` stayed in `releases/ubuntu-amd64/`.

`git status --ignored --short releases/` shows `!! releases/_old/`, `!! releases/ubuntu-amd64/mscc-av_1.8.0-5_amd64.deb`, and `!! releases/ubuntu-amd64/mscc_1.0.118_amd64.deb`. `git status --short` was empty. No `.deb` was `git add`ed.

## Open items

`source/servers-windows` still has the close-and-reopen design and was not changed. Porting this fix there is a later order. The Ubuntu kit docs, `kit-versions.md` (`ubuntu-servers=` now mscc 1.0.118; ms-sdr 3.217, recv 3.161, trans 3.168), the kit number, and the GitHub Release upload of `mscc_1.0.118_amd64.deb` are decided and done at release. The `mic_open_locked` hang (a mic open that blocks trans while holding the lock) is not changed by this order.

`releases/ubuntu-amd64/README.md`, `INSTALL.md`, `CHANGELOG.md`, `source/client/kit-versions.md`, and `source/servers-linux/README.md` were not edited.

## Confirmation

- MSCC-AV was not launched. No Connect. No client test.
- No protocol command was sent to the servers. The only server control was `mscc start`, because the radio was plugged in. The servers were left running.
- No pull, no merge, no rebase, no reset, no clean, no stash, no push. No `gh`. No GitHub release.
- No `.deb`, ELF, or `.o` was committed.
- `~/.config` and `~/.local/mscc` were only read by this order. The package `postinst` and the running servers wrote their own files. Nothing was written into `~/mscc` by hand. The deb install put the binaries there, and `mscc start` started them.
- Only the six named source files were edited, plus this report. `servers-rpi` and `servers-windows` were not touched. The client was not touched.
- No PipeWire, PulseAudio, ALSA, or systemd setting was changed by this order. The package `postinst` ran its own virtual-audio setup.
- No new protocol command. No retry or fallback was added.
- `Avalonia.aip` and `Avalonia.aip.bak-*` were not in `git status` and were not touched.
- No `kill`, `pkill`, or `systemctl` from this order on any MSCC process.
- `mscc-station` and `~/src` were not touched.

## Printable test checklist for Stew (after Build finishes)

**Setup.** Host: stew-HP, with the radio plugged in and the spectrum analyzer on the radio's RF output. Client: MSCC-AV 1.8.0-5 on stew-HP, connected to the stew-HP servers (or a Windows client connected to stew-HP by its 192.168 address, not a name). Logs: `~/.local/mscc/sdrcore-recv.log` and `~/.local/mscc/sdrcore-trans.log` (rewritten at each server start, so they cover this run only).

Before you start: `dpkg -l mscc` shows `1.0.118`. Plug in the radio if it is not. Run `mscc stop` then `mscc start` so the logs begin clean (skip this if Build already started the servers and said so). `mscc status` shows the three servers running, with sdrcore-recv 3.161 and sdrcore-trans 3.168.

**Connect and baseline**
- [ ] Start MSCC-AV and Connect. The spectrum and waterfall are moving.
- [ ] Audio is heard on the path you normally start on.

**Rapid switching (the main test)**
- [ ] Switch audio between **Local phones**, **Remote phones** and **Digital** about 30 times, fast, in no fixed order (click again as soon as the last switch lands). Include Remote to Digital, Digital to Local, and Local to Remote several times.
- [ ] **The spectrum and waterfall never freeze,** at any point during the 30 switches.
- [ ] After the last switch the spectrum is still moving. Wait 30 seconds. It keeps moving.

**Audio on each path**
- [ ] **Local phones:** audio comes out of the laptop speaker or headset.
- [ ] **Remote phones:** audio comes out on the remote client.
- [ ] **Digital:** audio reaches the digital path (the VirtualA input of your digital program, or the meter you normally watch).
- [ ] Audio is present on all three **after** the 30 switches, not only before.

**Transmit after switches (this covers the trans side)**
- [ ] Switch to **Local phones**, then do a few more quick switches ending on Local phones. Key **voice TX** into the SA: RF appears and the modulation follows your voice. Unkey.
- [ ] Switch to **Remote phones** and do voice TX from the remote client: RF appears and the modulation follows the voice. Unkey.
- [ ] Switch to **Digital** and transmit your digital signal as you normally do (or TUNE): RF appears on the analyzer. Unkey.
- [ ] After each TX the spectrum is still moving and RX audio comes back.

**CW and TUNE**
- [ ] Switch to CW mode and key CW TX into the SA: the carrier appears on the analyzer. Unkey.
- [ ] Press TUN: the carrier appears on the analyzer. Release.
- [ ] After CW and TUN the spectrum has kept moving, RX audio returns, and switching audio paths still works.

**Log checks (in a terminal on stew-HP, after the tests)**
- [ ] `grep -c 'FAILED' ~/.local/mscc/sdrcore-recv.log` prints **0**.
- [ ] `grep -c 'FAILED' ~/.local/mscc/sdrcore-trans.log` prints **0**.
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-recv.log` prints **1** (the I/Q input opened once, at server start, and never again).
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-trans.log` prints **1**.
- [ ] `grep 'PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log | tail -5` shows a fresh line for each recent switch, and `grep 'MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log | tail -5` shows lines for the Local and Digital switches (Remote opens no mic).
- [ ] If any test above fails, keep both logs for Build Commander: `tail -60 ~/.local/mscc/sdrcore-recv.log` and `tail -60 ~/.local/mscc/sdrcore-trans.log`. A failed playback or mic open now shows as one line with `FAILED`, the device name and the PortAudio error, and the spectrum keeps running.

**Then**
- [ ] Release to-do (not now): the Windows servers port of this fix, the Ubuntu and Pi kit docs, `kit-versions.md`, the kit number, and the GitHub Release upload of `mscc_1.0.118_amd64.deb`.
