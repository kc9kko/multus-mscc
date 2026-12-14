# cmd-144 report — Pi servers: I/Q stays open across audio switches

**Done.** This is the resume. The first run stopped at step 0 item 6 because the three servers were not running, and committed `ece2bc3ee139e298c57f90f84a2848ad74bd6af6` (`cmd-144: stop report`). No code was edited on that run. Stew started the servers. This run began again at step 0. HEAD was that stop report, which the pre-check allows.

Host: Raspberry Pi, user `pi`. Repo: `/home/pi/src/multus-mscc`. Date: 2026-12-12.

Installed and running: `mscc` 1.0.117 arm64, `sdrcore-recv` 3.161, `sdrcore-trans` 3.168, `ms-sdr` 3.227. `mscc-av` stays 1.8.0-5. Code commit `df5b62b25c3735ec7e4e6a848096dbf03b66a697`, made before the install.

## Step 0 — pre-check (this resume)

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log -1 --format=%s`:

```
cmd-144: stop report
```

`git log -2 --format=%s`:

```
cmd-144: stop report
cmd-144: brief
```

`git rev-parse HEAD~2`:

```
f9fea15f8933266e4ed87ef7a4b74f0802d46851
```

`git log --oneline -4`:

```
ece2bc3 cmd-144: stop report
0ae4a41 cmd-144: brief
f9fea15 cmd-143: report
031a652 cmd-143: stop report
```

`git status -sb`: `## main...origin/main [ahead 2]`. `git status --short` was empty. HEAD was `ece2bc3ee139e298c57f90f84a2848ad74bd6af6`.

The named files and folders were present, including `source/servers-rpi/mscc-portaudio/mscc-portaudio_19.8.3_arm64.deb` and `$HOME/mscc-arm64-build/pa/usr/local/lib/libportaudio.so.2`. Tree versions before the edit: control `Version: 1.0.116`, recv `VERSION_MINOR 160`, trans `VERSION_MINOR 167`, ms-sdr `VERSION_MINOR 227`.

Radio: `lsusb | grep -i 16c0:05dc` printed `Bus 003 Device 004: ID 16c0:05dc Van Ooijen Technische Informatica shared ID for use with libusb`. `arecord -l` listed `card 3: IQ [Multus IQ], device 0: USB Audio [USB Audio]` (subdevices 0/1, in use) and card 2 Sound Blaster Play! 3. `/proc/asound/cards` card 3 is `IQ` / `USB-Audio - Multus IQ` at `usb-xhci-hcd.1-1`.

Servers before any edit, the installed 1.0.116 binaries:

```
    PID     ELAPSED CMD
  10315       00:44 /home/pi/mscc/sdrcore-recv
  10339       00:43 /home/pi/mscc/sdrcore-trans
  10360       00:42 /home/pi/mscc/ms-sdr
```

`mscc status` first block: `sdrcore-recv: running (pid 10315)`, `sdrcore-trans: running (pid 10339)`, `ms-sdr: running (pid 10360)`. Versions in that report: `mscc: 1.0.116`, `mscc-avalonia: not installed`, `ms-sdr: 3.227`, `sdrcore-recv: 3.160`, `sdrcore-trans: 3.167`. Summary: `MSCC status: OK with 1 WARN`, `FAIL=0  WARN=1  (exit 0)`. The WARN was `mscc 1.0.116: newer available (1.0.119+zero1 in R12-11-0)`. Operator speaker and mic: Sound Blaster Play! 3. Digital speaker VirtualA, digital mic VirtualB.monitor. CAT `/dev/tnt1` PIN=1. `mscc.ini` serial `0904032824220D10`, `MSCC_IP=raspberrypi`, ports 8889/8888.

`pgrep -a 'MSCC.Avalonia|MSCC-AV'` printed nothing.

Tools present: `gcc`, `g++`, `make`, `dpkg-deb`, `readelf`, `pkexec`, `pkg-config`. `libpulse-dev`, `libasound2-dev`, and `libusb-1.0-0-dev` are `install ok installed`. `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` printed `wayland wayland-0`.

Versions before the install: `mscc 1.0.116 arm64 install ok installed`, `mscc-av 1.8.0-5 arm64 install ok installed`. `strings` on the running binaries: `@MSCC-VERSION sdrcore-recv 3.160`, `@MSCC-VERSION sdrcore-trans 3.167`.

PipeWire, read only. Card `#800`, name `alsa_card.usb-www.multus-sdr.com_Multus_IQ_0904032824220D10-01`, `api.alsa.card = "3"`, `Active Profile: output:analog-stereo+input:analog-stereo`.

`releases/pi-arm64/` held `INSTALL.md`, `README.md`, `mscc_1.0.116_arm64.deb` (998996 bytes, 2026-12-02 20:21:34.496556086 -0500), and `mscc-av_1.8.0-5_arm64.deb` (43066824 bytes, 2026-12-12 10:05:03.707723040 -0500). `releases/_old/` held `mscc-avalonia_1.8.0-2_arm64.deb` and `mscc-avalonia_1.8.0-3_arm64.deb`.

## Step 1 — line numbers before the edit (HEAD `ece2bc3`)

recv `main.c`:

- `sdrAudioCallback` prototype 103, definition 405
- `sdrIqOnlyCallback` prototype 108, definition 430
- `sdrPlayOnlyCallback` prototype 113, definition 449
- `digi_ring_reset` 156
- `manage_stream_close_all` 503
- `manage_stream_locked` prototype 520, definition 532
- startup log `Opening FULL-DUPLEX stream` 1213
- startup `manage_stream(1, ...)` 1224
- shutdown `manage_stream_close_all()` 1244

trans `main.c`:

- `sdrAudioCallback` prototype 89, definition 440
- `sdrMicOnlyCallback` prototype 94, definition 486
- `sdrIqPlayOnlyCallback` prototype 99, definition 512
- `mic_ring_reset` 172
- `mic_ring_begin_block` 191
- `manage_stream_close_all` 545
- `open_start_stream_once` 569
- `manage_stream_locked` prototype 853, definition 872
- startup `manage_stream(1, -1, 2)` 1292, operator mic `manage_stream(1, ...)` 1326, existing failed-mic `manage_stream(1, -1, 2)` 1334
- shutdown `Pa_CloseStream(stream)` 1356

trans `udp_thread.c`: `CMD_SET_AUDIO_DEVICE` 516, Digital fail log 583, Remote `manage_stream(1, G_input_devices[op_idx]...)` 646, `CMD_SET_MAIN_MODE` 1388, voice + R-DIGITAL log 1476 and its `manage_stream` 1478.

`stream` outside `main.c`: the only live users are `cw_carrier_rx.c` and `cw_carrier.c` (`Pa_IsStreamActive`, `Pa_StopStream`, `Pa_StartStream` under `g_stream_lock`). `stream_out` appears only in recv `main.c`. `stream_mic` appears only in trans `main.c`. Other `stream` hits were comments, commented-out calls, or log text. No extra user. Recv `udp_thread.c` was left unchanged.

## Code commit

`git diff --stat` of the commit:

```
 .../SDRcore-recv-linux/sources/extern.h            |   2 +-
 .../servers-rpi/SDRcore-recv-linux/sources/main.c  | 544 +++++++++----------
 .../SDRcore-trans-linux/sources/extern.h           |   2 +-
 .../servers-rpi/SDRcore-trans-linux/sources/main.c | 590 +++++++++------------
 .../SDRcore-trans-linux/sources/udp_thread.c       |  11 +-
 .../servers-rpi/mscc-deb/packaging/DEBIAN/control  |   2 +-
 6 files changed, 501 insertions(+), 650 deletions(-)
```

Hash: `df5b62b25c3735ec7e4e6a848096dbf03b66a697`

Message: `cmd-144: keep I/Q streams open across audio switches (recv 3.161, trans 3.168, mscc 1.0.117)`

`udp_thread.c` is 4 insertions and 7 deletions. `control` is the one `Version:` line, `1.0.116` to `1.0.117`.

### recv

`iq_open_locked` keeps the radio input open. If `stream` is already open at the same sample rate and the same input device, it returns 0. If the rate or the device differs, it closes playback, then closes the I/Q stream, and opens again. A fresh open resets the play ring, opens `stream` with `sdrIqOnlyCallback`, and starts it. A failed start closes that stream inside `iq_open_locked`.

`play_open_locked` picks the speaker rate, builds a resampler when that rate differs from the I/Q rate, resets only the ring reader, then opens and starts `stream_out` with `sdrPlayOnlyCallback`. It does not open or close the I/Q stream. A failure closes only playback.

`play_close_locked` stops and closes `stream_out` when it is open, then destroys the resampler and clears the playback-open flag. The I/Q stream stays running. There is no sleep.

`manage_stream(1)` opens the I/Q stream if needed, and if playback is already open it returns 0. Otherwise it opens playback. `manage_stream(0)` closes only playback. `manage_stream_close_all` closes playback, then the I/Q stream, and main calls it only at shutdown.

Log lines:

- `manage_stream. invalid I/Q input device %d`
- `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. PLAY resampler create FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. PLAY OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. PLAY StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. PLAY OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. start: playback already open`
- `Main Thread. manage_stream. STARTED.  Device: %d, Channels %d`
- `Main Thread. manage_stream. Stopping Stream. New device: %d, New Channels %d (play_rate=%.0f resample=%d)`
- `Main Thread. manage_stream. start_stop: %d, started: %d`
- `main. Opening I/Q stream and speaker stream:`

### trans

`iq_open_locked` is the same rule on the radio output. Same rate and device: return 0. A different rate or device closes the mic, then the I/Q stream, then opens again. A fresh open resets the mic ring, opens `stream` with `sdrIqPlayOnlyCallback`, and starts it. A failed start closes that stream inside `iq_open_locked`.

`mic_open_locked` validates the mic, picks the rate, builds a resampler when needed, asks the I/Q callback to flush the ring, and opens `stream_mic` with `sdrMicOnlyCallback`. The existing `alt_rates` loop stays. An intermediate rate that fails and a later rate that succeeds logs `manage_stream. dual: mic retry OK rate=%.0f` and does not log `OpenStream FAILED`. `OpenStream FAILED` is logged only when the open is returned as a failure. A failure closes only the mic. The I/Q stream is left running.

`mic_close_locked` stops and closes `stream_mic`, destroys the resampler, asks for a ring flush, and clears the mic-open flag. The main thread does not write the reader's ring state. The I/Q callback applies the flush on its next block.

`manage_stream(1)` opens the I/Q stream if needed. `device < 0` sets no mic and returns 0. If the mic is already open it returns 0. Otherwise it opens the mic, and the existing one-channel retry (`manage_stream. retry open with 2 channels`) still calls `mic_open_locked` again with 2 channels. `manage_stream(0)` closes only the mic. `manage_stream_close_all` returns the I/Q `Pa_CloseStream` result. Shutdown calls it and keeps `main. stop: Pa_CloseStream error %d (%s), exiting anyway` when that result is not `paNoError`.

The three `udp_thread.c` edits: Remote audio and the Remote-digital voice path call `manage_stream(1, -1, 2)`. The voice log is `MODE voice + R-DIGITAL: I/Q + MSA1, no mic`. A failed digital mic open keeps that error in `stream_status` and logs `digital mic open FAILED (status %d); I/Q keeps running, no mic`. The old second `manage_stream(1, -1, 2)` after that failure is gone. The `Sleep(50)` in `CMD_GET_SET_MIC_DEVICE` stays.

Log lines:

- `manage_stream. invalid Pa output device %d`
- `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'`
- `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. invalid Pa input device %d`
- `manage_stream. MIC resampler create FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. MIC OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. MIC StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'`
- `manage_stream. MIC OPEN OK device=%d name='%s' rate=%.0f`
- `manage_stream. start: I/Q only, no mic`
- `manage_stream. start: mic already open`
- `manage_stream. retry open with 2 channels`
- `manage_stream. dual: mic retry OK rate=%.0f`
- `manage_stream. WARNING: stream not active after Start`
- `Main Thread. manage_stream. Stopping Stream. device: %d, channels %d`
- `Main Thread. manage_stream. stop: already stopped`
- `UDP Thread. CMD_SET_AUDIO_DEVICE DIGITAL digital mic open FAILED (status %d); I/Q keeps running, no mic`
- `UDP Thread. MODE voice + R-DIGITAL: I/Q + MSA1, no mic`

## Build (scratch `$HOME/mscc-arm64-build/bin`)

All three `make` runs exited 0. Warning lines: recv 0, trans 0, ms-sdr 0. A build of the unedited tree was also 0 warnings for recv and 0 for trans. No new warning.

| binary | bytes | sha256 |
|---|---:|---|
| sdrcore-recv | 697704 | `f43019cd783598c89e5e782b691680bcece66122393d49296adde64a467b4827` |
| sdrcore-trans | 703040 | `a7e5787bbd9036f2f55d803cc0475d542944101709b39cd985293c24df8c392e` |
| ms-sdr | 566488 | `4321fcaa493dc897275a37ca34b544146dda991da61c15d7cec512c95408d14a` |

`readelf -h` on all three: ELF64, DYN, Machine AArch64. `readelf -d` RUNPATH for recv and trans: `/usr/local/lib`.

`strings`: `MSCC-VERSION ms-sdr 3.227`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`.

### Static audit

recv `main.c`: `Pa_OpenStream(&stream,` one hit, line 547, inside `iq_open_locked`. `Pa_CloseStream(stream)` at 503 (`manage_stream_close_all`), 526 (rate or device change in `iq_open_locked`), and 560 (StartStream failure in `iq_open_locked`). None in `manage_stream_locked` or `play_close_locked`. `sdrAudioCallback` and `Sleep(80)`: none.

trans `main.c`: `Pa_OpenStream(&stream,` one hit, line 576, inside `iq_open_locked`. `Pa_CloseStream(stream)` at 536 (`manage_stream_close_all`), 558 (rate or device change), and 590 (StartStream failure). `sdrAudioCallback` and `Sleep(80)`: none.

Added lines matching `retry` or `fallback` are the two strings that already existed and moved with the rewrite: `manage_stream. dual: mic retry OK rate=%.0f` and `manage_stream. retry open with 2 channels`.

After the audit, `git status --short` listed only the six named source files.

## Deb

`source/servers-rpi/mscc-deb/build-deb.sh` exited 0 and printed `arch: AArch64 OK`.

Scratch and official name: `mscc_1.0.117_arm64.deb`. Size 995092 bytes. sha256 `20d64c1c30622fa7c4033dbe54e366bfc8ef33a29699d893e4cbbb5a1a916713`.

`dpkg-deb -f`:

```
Package: mscc
Version: 1.0.117
Architecture: arm64
```

`dpkg-deb -c` lists `./usr/share/mscc/binaries/ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `psoc-bootloader`, `mscc.sh`, and `./usr/local/lib/libportaudio.so.2`.

Extracted to `/tmp/cmd144-x`, then deleted. Packed `strings`: `MSCC-VERSION ms-sdr 3.227`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`.

`git checkout -- source/servers-rpi/mscc-binaries` restored the three tracked ELF files. `git status --short` then listed only the six edited source files. Those six were committed. The binaries were not committed.

## Step 7 — stop

2026-12-12T12:14:14-05:00. `mscc stop` exit 0:

```
MSCC stop — /home/pi/mscc
Stopping ms-sdr (pid 10360) ...
  ms-sdr stopped
Stopping sdrcore-trans (pid 10339) ...
  sdrcore-trans stopped
Stopping sdrcore-recv (pid 10315) ...
  sdrcore-recv stopped
```

`mscc status` first block: `sdrcore-recv: stopped`, `sdrcore-trans: stopped`, `ms-sdr: stopped`. Summary still `OK with 1 WARN`, `FAIL=0  WARN=1  (exit 0)`, the same newer-available WARN, versions still 1.0.116 / 3.227 / 3.160 / 3.167. `pgrep -a 'ms-sdr|sdrcore|MSCC.Avalonia|MSCC-AV'` printed nothing (exit 1). `ps` printed a header and no processes.

## Step 8 — install

Session still `wayland wayland-0`. Password prompt shown at 2026-12-12T12:14:25-05:00. Command: `pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/mscc_1.0.117_arm64.deb`. Install exit 0. Finished 2026-12-12T12:15:44-05:00. apt upgraded `mscc` from 1.0.116 to 1.0.117. The package postinst copied binaries to `/home/pi/mscc`, left `/home/pi/.local/mscc` untouched, and ran its existing virtual-audio setup. No extra `systemctl` or `pactl` command was run.

`dpkg-query`:

```
mscc 1.0.117 arm64 install ok installed
mscc-av 1.8.0-5 arm64 install ok installed
```

`strings` on `/usr/share/mscc/binaries/` and on `$HOME/mscc/`: `MSCC-VERSION ms-sdr 3.227`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`.

sha256 of `$HOME/mscc/sdrcore-recv` equals `/usr/share/mscc/binaries/sdrcore-recv`: `f43019cd783598c89e5e782b691680bcece66122393d49296adde64a467b4827`. sha256 of `$HOME/mscc/sdrcore-trans` equals `/usr/share/mscc/binaries/sdrcore-trans`: `a7e5787bbd9036f2f55d803cc0475d542944101709b39cd985293c24df8c392e`.

`ldd $HOME/mscc/sdrcore-recv | grep portaudio` and the same for trans: `libportaudio.so.2 => /usr/local/lib/libportaudio.so.2`.

`~/.config` was read only. Timestamps after the install match the listing taken immediately before `pkexec`:

- `~/.config/MSCC` directory 2026-09-09 12:51:26.508205306 -0400; `mscc-avalonia.ini` 2026-10-05 11:30:41.100381124 -0400; `mscc-lastused.ini` 2026-12-12 10:40:46.084738891 -0500; `mscc-lastused-vfob.ini` 2026-12-12 10:38:56.808153462 -0500
- `~/.config/MSCC-AV` directory 2026-12-12 10:36:54.847489846 -0500; `host` 2026-12-12 10:40:37.236209117 -0500; `migrated-from-MSCC-Avalonia.txt` 2026-12-12 10:36:54.847489846 -0500; `mscc-av.ini` 2026-12-12 10:49:09.539364721 -0500; `skins` 2026-12-12 10:36:54.847489846 -0500
- `~/.config/MSCC-Avalonia` directory 2026-12-03 17:15:41.398056241 -0500; `host` 2026-12-03 15:36:43.205559707 -0500; `mscc-avalonia.ini` 2026-12-03 20:48:06.766001722 -0500; `skins` 2026-12-03 17:17:49.083669161 -0500

Card 3 read again after the install: `Card #800`, `Active Profile: output:analog-stereo+input:analog-stereo`.

## Step 9 — start

2026-12-12T12:16:04-05:00. `mscc start` exit 0:

```
Starting sdrcore-recv ...
  sdrcore-recv started (pid 13215)
Starting sdrcore-trans ...
  sdrcore-trans started (pid 13238)
Starting ms-sdr ...
  ms-sdr started (pid 13259)
```

`mscc status` first block: all three running at those pids. Versions: `mscc: 1.0.117`, `mscc-av: 1.8.0-5`, `mscc-avalonia: not installed`, `ms-sdr: 3.227`, `sdrcore-recv: 3.161`, `sdrcore-trans: 3.168`. Servers block: `OK` for all three. Summary: `MSCC status: OK with 1 WARN`, `FAIL=0  WARN=1  (exit 0)`. The WARN text is `mscc 1.0.117: newer available (1.0.119+zero1 in R12-11-0)`, and the next line is `mscc-av 1.8.0-5: not attached to R12-11-0 (an unchanged package can be on an older release)`.

`pgrep -a 'ms-sdr|sdrcore'`:

```
13215 /home/pi/mscc/sdrcore-recv
13238 /home/pi/mscc/sdrcore-trans
13259 /home/pi/mscc/ms-sdr
```

`pgrep -a 'MSCC.Avalonia|MSCC-AV'` printed nothing.

Log lines from this start (`~/.local/mscc/sdrcore-recv.log`):

```
83:[12:17:16:05][81] manage_stream. I/Q OPEN OK device=3 name='Multus IQ: USB Audio (hw:3,0)' rate=96000
87:[12:17:16:05][85] manage_stream. PLAY OPEN OK device=12 name='alsa_output.usb-Creative_Technology_Ltd_Sound_Blaster_Play__3_YDSB1730537000523Y-00.analog-stereo' rate=48000
```

`~/.local/mscc/sdrcore-trans.log`:

```
72:[12:17:16:05][72] manage_stream. I/Q OPEN OK device=2 name='Multus IQ: USB Audio (hw:3,0)' rate=96000
75:[12:17:16:05][75] manage_stream. MIC OPEN OK device=22 name='alsa_input.usb-Creative_Technology_Ltd_Sound_Blaster_Play__3_YDSB1730537000523Y-00.analog-stereo' rate=48000
```

`grep -c 'OpenStream FAILED'`: recv 0, trans 0. One I/Q open and one playback open on recv. One I/Q open and one mic open on trans. The same three pids were still running after the log check (2026-12-12T12:16:10-05:00).

## Where the deb went

`releases/pi-arm64/mscc_1.0.116_arm64.deb` moved to `releases/_old/mscc_1.0.116_arm64.deb`. `testing/arm64/mscc_1.0.117_arm64.deb` was copied to `releases/pi-arm64/mscc_1.0.117_arm64.deb`. The scratch copy remains in `testing/arm64/`. `sha256sum` of both 1.0.117 copies is `20d64c1c30622fa7c4033dbe54e366bfc8ef33a29699d893e4cbbb5a1a916713`. `cmp` matched. `dpkg-deb -f` on the official copy shows `mscc`, `1.0.117`, `arm64`.

`releases/pi-arm64/` still has `README.md`, `INSTALL.md`, and `mscc-av_1.8.0-5_arm64.deb`. `git status --ignored releases/` shows `releases/_old/`, `releases/pi-arm64/mscc-av_1.8.0-5_arm64.deb`, and `releases/pi-arm64/mscc_1.0.117_arm64.deb` as ignored. `git status --short` was empty before this report file was written. No `.deb` was staged.

## PipeWire

Card `#800`, name `alsa_card.usb-www.multus-sdr.com_Multus_IQ_0904032824220D10-01`, `api.alsa.card = "3"`, `Active Profile: output:analog-stereo+input:analog-stereo`. The same Active Profile line was read again after the install.

Disabling the PipeWire profile on the radio's card 3 (the radio's sound device that PipeWire holds open and idle) is a separate decision for Stew. This order changed no PipeWire, PulseAudio, WirePlumber, ALSA or systemd setting.

## Open items

`source/servers-linux` (Ubuntu) and `source/servers-windows` have the same close-and-reopen design and are not changed. Porting this fix to them is a later order. The Pi kit docs, `kit-versions.md` (`pi-servers=`), the kit number, and the GitHub Release upload of `mscc_1.0.117_arm64.deb` from the Pi are decided and done at release. Docs left unedited: `releases/pi-arm64/README.md`, `releases/pi-arm64/INSTALL.md`, `source/client/kit-versions.md`, `CHANGELOG.md`.

## Confirmation

No launch of MSCC-AV. No Connect. No radio session. No command sent to the servers. No pull, no merge, no rebase, no push. No `.deb`, ELF, or `.o` committed. `~/.config` was only read. Nothing was written into `~/mscc` by hand; the deb install put the binaries there. Only the six named source files were edited, plus this report. `servers-linux` and `servers-windows` were untouched. The client was untouched. No PipeWire change. No new protocol command. No retry or fallback was added. `Avalonia.aip` and `Avalonia.aip.bak-*` were untouched (`git status --short` on them was empty). No `kill`, `pkill`, or `systemctl` on any MSCC process. `mscc-station` and `~/src` were untouched.

Servers at the end of step 9, and still those processes when the deb was placed: pid 13215 `sdrcore-recv`, pid 13238 `sdrcore-trans`, pid 13259 `ms-sdr`.

## Printable test checklist for Stew (after Build finishes)

**Setup.** Client: MSCC-AV on Shack (Windows). Host: the Pi, by its 192.168 address (not a name). The spectrum analyzer is on the radio's RF output. Run these on the Pi in a terminal for the log checks. Logs: `~/.local/mscc/sdrcore-recv.log` and `~/.local/mscc/sdrcore-trans.log` (rewritten at each server start, so they cover this run only).

Before you start: `dpkg -l mscc` shows `1.0.117` and `mscc status` shows the three servers running.

**Connect and baseline**
- [ ] Start MSCC-AV on Shack and Connect to the Pi. The spectrum and waterfall are moving.
- [ ] Audio is heard on the path you normally start on.

**Rapid switching (the main test)**
- [ ] Switch audio between **Local phones**, **Remote** and **Digital** about 30 times, fast, in no fixed order (click again as soon as the last switch lands). Include Remote to Digital, Digital to Local, and Local to Remote several times.
- [ ] **The spectrum and waterfall never freeze,** at any point during the 30 switches.
- [ ] After the last switch the spectrum is still moving. Wait 30 seconds. It keeps moving.

**Audio on each path**
- [ ] **Local phones:** audio comes out of the Pi's Sound Blaster (headset or speaker).
- [ ] **Remote:** audio comes out on Shack.
- [ ] **Digital:** audio reaches the digital path (the VirtualA input of your digital program on the Pi, or the meter you normally watch).
- [ ] Audio is present on all three **after** the 30 switches, not only before.

**Transmit after switches (this covers the trans failure)**
- [ ] Switch to **Local phones**, then do a few more quick switches ending on Local phones. Key **voice TX** into the SA: RF appears on the analyzer and the modulation follows your voice (the mic works). Unkey.
- [ ] Switch to **Remote** and do voice TX with the Shack mic: RF appears and the modulation follows your voice. Unkey.
- [ ] Switch to **Digital** and transmit your digital signal (or TUNE) as you normally do: RF appears on the analyzer. Unkey.
- [ ] After each TX the spectrum is still moving and RX audio comes back.

**CW**
- [ ] Switch to CW mode and key CW TX (or CW tune) into the SA: the carrier appears on the analyzer. Unkey.
- [ ] After the CW TX the spectrum has kept moving, RX audio returns, and switching audio paths still works.

**Log checks (on the Pi, after the tests)**
- [ ] `grep -c 'OpenStream FAILED' ~/.local/mscc/sdrcore-recv.log` prints **0**.
- [ ] `grep -c 'OpenStream FAILED' ~/.local/mscc/sdrcore-trans.log` prints **0**.
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-recv.log` prints **1** (the I/Q input opened once, at server start, and never again).
- [ ] `grep -c 'I/Q OPEN OK' ~/.local/mscc/sdrcore-trans.log` prints **1**.
- [ ] `grep 'PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log | tail -5` shows a fresh line for each recent switch, and `grep 'MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log | tail -5` shows lines for the Local and Digital switches (Remote opens no mic).
- [ ] If any test above fails, copy the last 60 lines of both logs for Build Commander: `tail -60 ~/.local/mscc/sdrcore-recv.log` and `tail -60 ~/.local/mscc/sdrcore-trans.log`. A failed playback or mic open now shows as one line with `FAILED`, the device name and the PortAudio error, and the spectrum keeps running.

**Then**
- [ ] Release to-do (not now): Ubuntu and Windows servers port of this fix, the Pi kit docs, `kit-versions.md`, the kit number, and the GitHub Release upload of `mscc_1.0.117_arm64.deb` from the Pi.
