# cmd-144 -- Pi servers: keep the I/Q streams open across audio switches (recv 3.161, trans 3.168, mscc 1.0.117)

> **STOP -- read first.** This brief is for the **Raspberry Pi only**, in `/home/pi/src/multus-mscc` (user `pi`). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 11.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-144-report.md`.
> - **The radio must be connected.** Step 0 checks `lsusb` for `16c0:05dc` and `arecord -l` for `Multus IQ`. **STOP** if either is missing. Step 0 also checks that `sdrcore-recv`, `sdrcore-trans` and `ms-sdr` are running. **STOP** if any is not. Step 9 checks the same after the install. **STOP** if any server is not running then.
> - **Stew has closed MSCC-AV on Shack before this order starts.** No client is connected to the Pi servers while Build works.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Edit only these tracked files.** Nothing else. In `source/servers-rpi/`: `SDRcore-recv-linux/sources/main.c`, `SDRcore-recv-linux/sources/extern.h`, `SDRcore-trans-linux/sources/main.c`, `SDRcore-trans-linux/sources/udp_thread.c`, `SDRcore-trans-linux/sources/extern.h`, and `mscc-deb/packaging/DEBIAN/control` (the `Version:` line only). Then the report file.
> - **Do not change `source/servers-linux/` or `source/servers-windows/` in this order.** Porting the fix there is a later order.
> - **Never modify `w4mmp-ron/mscc-station` or `~/src/mscc-station`.** Read only. Leave Solidus and Ron's other platforms alone.
> - **No new protocol commands.** No new client messages, no pop-ups, no new reply fields. Do not touch the client (`source/client/`). If the existing reply path already carries an open status back to the client, leave it exactly as it is.
> - **No workarounds, no fallbacks, no retries.** Do not add a retry loop, a fallback device, or a second attempt anywhere in this order. A failed playback or mic open is logged with the device name and the PortAudio error and returned as the same status the code returns today. Nothing else happens. Leave the existing mic channel and mic rate negotiation (`retry open with 2 channels`, the `alt_rates` loop) exactly as it is.
> - **Do not change any PipeWire, PulseAudio, WirePlumber, ALSA or systemd setting.** Read only. Disabling the radio's card-3 profile in PipeWire is a separate decision for Stew, not part of this order.
> - **The app version stays 1.8.0.** The kit number is not touched (`kit-versions.md` stays as it is). Package `mscc-av` stays 1.8.0-5 and is not rebuilt or reinstalled.
> - **Do not touch `~/.config`** (read only). Do not create, change, or delete anything in `~/.local/mscc` by hand; the servers write their own logs there.
> - **Never write into `~/mscc` by hand.** The only way a new server binary reaches `~/mscc` is the deb install in step 8. Always build into the scratch folder `$HOME/mscc-arm64-build/bin` (`BINDIR`). A `make` without `BINDIR` writes into `~/mscc` and is forbidden.
> - **Never run `make bump-version`.** The version edits are the exact ones named in steps 2, 3 and 4.
> - **Never commit** `bin/`, `obj/`, `publish/`, `_build/`, `testing/**`, any `.deb`, any ELF, any `.o`. They are git-ignored. Do not force-add them. After packaging, restore `source/servers-rpi/mscc-binaries/` with `git checkout -- source/servers-rpi/mscc-binaries` (this restore of the three stale tracked ELF files is allowed and expected; it is the only checkout allowed).
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or any `Avalonia.aip.bak-*` file.** If either shows in `git status` here, leave it alone and list it in the report.
> - **IP rule:** 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **Destructive git steps (discard, clean, reset, force) need Stew's OK first.** None is planned except the `mscc-binaries` restore above.
> - **The `pkexec` password prompt needs Stew at the Pi desktop.** Run the order from a terminal inside that desktop session (`echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`). If no prompt can appear, **STOP**. Do not fall back to `sudo`, do not edit polkit.
> - **Servers are started and stopped only with `mscc stop` and `mscc start`.** No `kill`, `pkill`, or `systemctl` on any MSCC process. **Do not start MSCC-AV. Do not Connect. No radio session.** Stew runs the tests.
> - **If the pre-check fails, a build fails, a check fails, `mscc stop` or `mscc start` fails, or `pkexec apt install` fails, STOP.** Write the exact message in the report. Do not work around it. Do not uninstall or reinstall by hand. If you stop with edits in the tree, leave them uncommitted, list them with `git status --short` and `git diff --stat` in the report, and say whether the servers are stopped or running right now. A stop ends with a stop report written and committed (step 11, item 3).

## What this is

Today, every audio switch (Local phones, Remote, Digital) makes `sdrcore-recv` and `sdrcore-trans` close the radio's USB sound device (`Multus IQ: USB Audio (hw:3,0)`, 96000 Hz) and open it again, both in the same second. One of the two reopens sometimes fails with `PA -9999 'Unanticipated host error'`. From the 2026-12-12 logs (times UTC):

- recv failed at 15:55:23, 15:55:26, 15:55:28, 15:58:26, 16:01:41, 16:01:44, and 16:01:46. Each time trans reopened its half fine. A failed recv reopen stops the I/Q input, so the spectrum and waterfall freeze until the next good switch.
- trans failed at 15:55:39 and 15:55:42. Each time recv reopened fine. A failed trans reopen leaves transmit with no I/Q output until the next good switch.

One server fails while the other succeeds each time, so the two reopen at once and collide on hw:3,0. Both servers also close the whole stream, including the radio half, on every mode change in Digital and on every mic change.

**The fix (Stew's decision, no retry, no fallback):** the radio's I/Q stream is opened **once** and stays open and running. An audio switch closes and opens only the audio stream that changes: the **playback** stream in recv, the **mic** stream in trans. Neither server touches hw:3,0 during a switch, so nothing can collide.

**When an I/Q stream opens and closes, definitively:** recv's I/Q input stream and trans's I/Q output stream each open once at server start. They close only at server shutdown, or when the I/Q sample rate or the I/Q device changes. Both are set once at server start today (`mystate.samplerate` and the I/Q device are assigned before the first stream opens and never again), so in these servers the only I/Q open is the start and the only I/Q close is the shutdown. The code still records the open rate and device and does a full I/Q close and reopen if `manage_stream(1, ...)` ever finds either one different. An audio switch, a Digital mode change, a CW or TUNE transmit, a mic change, and a failed playback or mic open never close an I/Q stream.

## How the code works today (read from the Pi tree, 2026-12-12)

All paths are in `source/servers-rpi/`. Line numbers are as of HEAD `f9fea15` and may differ by a few lines.

**recv (`SDRcore-recv-linux/sources/main.c`).** `manage_stream(start_stop, device, channels)` takes `g_stream_lock` and calls `manage_stream_locked()` (about line 532). Start with the static `started` false opens either one full-duplex stream (same host API, same rate, callback `sdrAudioCallback`) or, when the output is on another host API (PulseAudio) or at another rate, two streams ("dual"): `stream` = ALSA I/Q input with `sdrIqOnlyCallback` (about line 668), and `stream_out` = playback with `sdrPlayOnlyCallback` (about line 677). The I/Q callback runs the DSP and writes stereo audio into a ring (`g_digi_ring`, 16384 frames, writer `digi_ring_write`). The play callback reads the ring (`digi_ring_read`, or through the resampler `g_play_resampler` when the play rate is not 96000). Start when already started does nothing. Stop calls `manage_stream_close_all()` (about line 503), which stops and closes **both** streams, resets the ring, destroys the resampler, then `Sleep(80)` (about line 773). In `udp_thread.c`, `CMD_SET_AUDIO_DEVICE` (about line 750) calls `manage_stream(0, ...)` then `manage_stream(1, ...)`; so do `Reopen_Current_Output()` and the CW transmit on/off code (about lines 957 and 982). `cw_carrier_rx.c` stops and starts `stream` (the I/Q input) under `g_stream_lock` when the opt-in `CW_CARRIER` is on; it only needs `stream` to stay non-NULL. On the Pi, every output goes through PulseAudio, so every open today is the dual path.

**trans (`SDRcore-trans-linux/sources/main.c`).** Same shape. `manage_stream_locked()` (about line 872) with the static `stream_running`. `open_start_stream_once()` (about line 570) opens output-only I/Q (`device < 0`, callback `sdrAudioCallback`), full duplex (same host API and rate), or dual: `stream_mic` = mic capture with `sdrMicOnlyCallback` (about line 719) and `stream` = I/Q output to the radio with `sdrIqPlayOnlyCallback` (about line 763). The mic callback writes a ring (`g_mic_ring`, writer `mic_ring_write` or `mic_ring_put_frame` through the resampler `g_mic_resampler`); the I/Q play callback reads it (`mic_ring_read`). Stop calls `manage_stream_close_all()` (about line 545): closes both, `mic_ring_reset()`, destroys the resampler, then `Sleep(80)` (about line 933). `udp_thread.c`: `CMD_SET_AUDIO_DEVICE` (about line 516) and `CMD_SET_MAIN_MODE` (about line 1445, Digital with TUNE/CW) call `manage_stream(0, ...)` then `manage_stream(1, ...)`. The `device < 0` form means "no mic". `cw_carrier.c` stops and starts `stream` (the I/Q output) under `g_stream_lock` when the opt-in `CW_CARRIER` is on. The shutdown code (about line 1356) closes `stream` only.

## The design (implement exactly this)

Neither server's `manage_stream()` signature or return type changes. The meaning of the two calls becomes:

- `manage_stream(1, device, channels)`: make sure the I/Q stream is open and running (open it if it is not), then open the audio stream (recv: playback on `device`; trans: mic on `device`, or no mic when `device < 0`). If that audio stream is already open, do nothing and return 0, exactly as today. Return the PortAudio error of the open that failed, or 0.
- `manage_stream(0, device, channels)`: close **only** the audio stream (recv: playback; trans: mic). **The I/Q stream stays open and running.** No `Sleep`.
- A new `manage_stream_close_all()` closes the audio stream first, then the I/Q stream. It is called only at shutdown (recv main about line 1244; trans main, replacing the `Pa_CloseStream(stream)` block about line 1356).

All of it stays inside `g_stream_lock`, as today. `stream` keeps its name and global declaration, because `cw_carrier_rx.c` and `cw_carrier.c` use it; it is non-NULL from the I/Q open until the shutdown.

### recv (3.160 to 3.161)

1. **State.** Replace the static `started` with `static int g_iq_open`, `static double g_iq_open_rate`, `static PaDeviceIndex g_iq_open_dev`, and `static int g_play_open`. `stream` is the I/Q input. `stream_out` is playback.
2. **Always two streams.** Delete the full-duplex branch and `sdrAudioCallback` (and `gNumNoInputs`, `g_split_streams` and the log text that uses them). The only I/Q callback is `sdrIqOnlyCallback`, the only play callback is `sdrPlayOnlyCallback`. When the play rate equals the I/Q rate the play callback reads the ring directly with no resampler ("ring bypass", as the dual branch does today). On the Pi every output already takes this path; an output that used to take the full-duplex path now goes through the ring too.
3. **`iq_open_locked()`** (new, static). If `g_iq_open` and `mystate.samplerate` equals `g_iq_open_rate` and `inputParameters.device` equals `g_iq_open_dev`: return 0. If `g_iq_open` but the rate or device differs: close the playback stream, close the I/Q stream, then continue. Otherwise open `stream` with `Pa_OpenStream(&stream, &in_only, NULL, iq_rate, mystate.frames, 0, sdrIqOnlyCallback, NULL)` (the same parameters the dual branch uses today, `in_only.suggestedLatency = idi->defaultLowInputLatency`), call `digi_ring_reset()` before the open (no playback exists at that moment), then `Pa_StartStream(stream)`. On success set `g_iq_open`, `g_iq_open_rate`, `g_iq_open_dev` and log `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`. On failure set `stream = NULL`, log `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'` and return the error. This is the only place that opens `stream`.
4. **`play_open_locked(device, channels)`** (new, static). Take the existing code that picks the play rate, computes `play_frames`, creates the resampler, and opens and starts `stream_out`, without any I/Q open and without the full-duplex branch. Order: pick the play rate, create the resampler if the rates differ, call the new `digi_ring_reset_reader()` (below), open `stream_out`, start it. On any failure close **only** the playback stream (stop, close, `stream_out = NULL`, `play_resampler_destroy()`, `g_play_open = 0`), log `manage_stream. PLAY OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'` (the same text with `resampler create FAILED` or `StartStream FAILED` in place of `OpenStream FAILED` for those two failures; each line contains `FAILED` and the device name), and return the error. On success set `g_play_open = 1`, set `g_play_is_digital` as the code does today, and log `manage_stream. PLAY OPEN OK device=%d name='%s' rate=%.0f`. The I/Q stream is not touched on a failure.
5. **`play_close_locked()`** (new, static). If `stream_out` is not NULL: `Pa_StopStream`, `Pa_CloseStream`, `stream_out = NULL`. Then `play_resampler_destroy()` and `g_play_open = 0`. Order matters: the play stream is closed first, so its callback has finished before the resampler is destroyed.
6. **Ring and resampler during a swap.** The I/Q callback is the only writer of `g_digi_w` and keeps writing while no playback stream exists; when the ring is full the writer drops the rest of the block (the code already does this). The play callback is the only reader of `g_digi_r` and the resampler. Add `digi_ring_reset_reader()`: it sets `g_digi_r = g_digi_w` (empty ring), `g_digi_priming = 1`, and zeroes `g_digi_level_f`, `g_digi_step` (to 1.0), `g_digi_frac`, `g_digi_h0`, `g_digi_h1`. It does **not** write `g_digi_w`. It runs on the main thread only while no playback stream is open, so the reader has no concurrent owner. The existing `digi_ring_reset()` (writes both) is called only from `iq_open_locked()`, when no stream is running. The resampler is created before the new play stream starts and destroyed after the old one is closed, so the play callback never sees it change.
7. **While no playback exists** the I/Q stream keeps running, the I/Q callback keeps running the DSP, keeps feeding `remote_phones_feed()` and the panadapter, so the spectrum and waterfall keep updating. The play ring is simply full and unread.
8. **`manage_stream_locked()` becomes:** start: `iq_open_locked()`, return the error if any; if `g_play_open` log `manage_stream. start: playback already open` and return 0; else `play_open_locked()` and return its error; stop: `play_close_locked()` if `g_play_open` (log the stop as today), else log the "stop: already stopped" line as today; no `Sleep`. Delete the `Sleep(80)` at about line 773.
9. **`manage_stream_close_all()`** (about line 503) becomes: `play_close_locked()`, then close the I/Q stream (`Pa_StopStream`, `Pa_CloseStream`, `stream = NULL`, `g_iq_open = 0`). Main shutdown (about line 1244) keeps calling it. Failure paths inside `play_open_locked()` call `play_close_locked()`, never `manage_stream_close_all()`.
10. **Startup** (main, about line 1224) still calls `manage_stream(1, operator speaker, ...)`: it opens the I/Q stream and the playback stream. A failure there still ends in `Audio_Device_Error()` exactly as today. Change only the log text that says "Opening FULL-DUPLEX stream" to "Opening I/Q stream and speaker stream".
11. **`udp_thread.c` in recv is not changed.** Every caller already does `manage_stream(0, ...)` then `manage_stream(1, ...)`. CW transmit on/off keeps calling the same pair, which now closes and reopens only the playback stream (the receiver is silent during CW transmit exactly as today; the I/Q keeps running and the spectrum stays live).
12. **Version:** `extern.h` `VERSION_MINOR 160` becomes `161`, and a new entry goes first in the comment, same style as the others: `3.161 (2026-12-12): the I/Q input stream opens once at start and stays open; an audio switch closes and opens only the playback stream, so nothing reopens the radio's USB device on a switch (no more I/Q OpenStream -9999 freeze). Playback open failures are logged with the device name.` Do not change `VERSION_MAJOR`.

### trans (3.167 to 3.168)

1. **State.** Replace the static `stream_running` with `static int g_iq_open`, `static double g_iq_open_rate`, `static PaDeviceIndex g_iq_open_dev`, and `static int g_mic_open`. `stream` is the I/Q output to the radio. `stream_mic` is the mic.
2. **One I/Q callback, one mic callback.** Delete the output-only and full-duplex branches and `sdrAudioCallback` (and `g_split_streams` and the log text that uses it). The I/Q output callback is always `sdrIqPlayOnlyCallback`; the mic callback is always `sdrMicOnlyCallback`. With no mic open, the I/Q callback reads an empty ring and sends silence, and TUNE, CW and Remote already bypass the ring; so "output-only I/Q" is now simply "I/Q open, no mic open". On the Pi every mic already takes the ring path; a mic that used to take the full-duplex path now goes through the ring too.
3. **`iq_open_locked()`** (new, static). Same rule as recv: return 0 if open with the same rate and device; close the mic stream and the I/Q stream first if the rate or device differs; otherwise `Pa_OpenStream(&stream, NULL, &outputParameters, iq_rate, mystate.frames, 0, sdrIqPlayOnlyCallback, NULL)`, `Pa_StartStream(stream)`, with the `outputParameters` the code uses today, and a direct reset of the mic ring before the open (no stream is running). Logs: `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f` and `manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s'` (also `StartStream FAILED` with the device name). On failure `stream = NULL` and return the error. This is the only place that opens `stream`.
4. **`mic_open_locked(device, channels)`** (new, static). Take the existing code of the dual branch that validates `device`, sets `inputParameters` and `inputchannels`, picks the mic rate, computes `mic_frames`, creates the resampler, calls `mic_ring_request_flush()` (below), opens `stream_mic` with `sdrMicOnlyCallback` (keeping the existing channel and rate negotiation), and starts it. No I/Q open, no full-duplex branch. On failure close **only** the mic stream (stop, close, `stream_mic = NULL`, `mic_resampler_destroy()`, `g_mic_open = 0`), log `manage_stream. MIC OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s'` (the same text with `resampler create FAILED` or `StartStream FAILED` for those failures; each line contains `FAILED` and the device name), and return the error. On success set `g_mic_open = 1` and log `manage_stream. MIC OPEN OK device=%d name='%s' rate=%.0f`. The I/Q stream is not touched on a failure.
5. **`mic_close_locked()`** (new, static). Close the mic stream first (stop, close, `stream_mic = NULL`), then `mic_resampler_destroy()`, then `mic_ring_request_flush()`, then `g_mic_open = 0`. The resampler is used only by the mic callback, so it is destroyed only after that callback is gone.
6. **Ring during a swap (the roles are the reverse of recv).** The mic callback is the only writer of `g_mic_w`. The I/Q callback is the only reader of `g_mic_r` and the priming state, and it keeps running through the swap. So the main thread never writes the reader's state. Add `static volatile int g_mic_flush`. `mic_ring_request_flush()` sets it to 1. `mic_ring_begin_block()` (called once per I/Q block by `mic_ring_read()`) starts with: if `g_mic_flush` is set, do `g_mic_r = g_mic_w`, `g_mic_priming = 1`, zero `g_mic_level_f`, `g_mic_step` (to 1.0), `g_mic_frac`, `g_mic_h0`, `g_mic_h1`, then clear `g_mic_flush`. The old mic's leftover audio is discarded at the next I/Q block and the new mic primes from empty. `mic_ring_reset()` (writes both) is called only from `iq_open_locked()`.
7. **While no mic exists** the I/Q output stream keeps running and sends silence (or the TUNE/CW carrier, or the Remote mic audio). The radio's USB output is never interrupted, so a switch no longer interrupts the I/Q to the radio at all.
8. **`manage_stream_locked()` becomes:** start: `iq_open_locked()`, return the error if any; if `device < 0` log `manage_stream. start: I/Q only, no mic` and return 0; if `g_mic_open` log `manage_stream. start: mic already open` and return 0; else `mic_open_locked(device, channels)` and return its error. The existing "retry open with 2 channels" logic for a mono mic stays as it is. Stop: `mic_close_locked()` if `g_mic_open`, else the existing "already stopped" line; no `Sleep`. Delete the `Sleep(80)` at about line 933. The `Sleep(50)` in `udp_thread.c` `CMD_GET_SET_MIC_DEVICE` stays.
9. **`manage_stream_close_all()`** (about line 545) becomes: `mic_close_locked()`, then close the I/Q stream (`Pa_StopStream`, `Pa_CloseStream`, `stream = NULL`, `g_iq_open = 0`). In main, replace the `if (stream != NULL) { Pa_CloseStream(stream) ... }` shutdown block (about line 1356) with one call to `manage_stream_close_all()` and keep its "exiting anyway" error log wording if a close error is reported. Failure paths inside `mic_open_locked()` call `mic_close_locked()`, never `manage_stream_close_all()`.
10. **Startup** (main, about lines 1292 to 1340) is unchanged: it calls `manage_stream(1, -1, 2)` (no operator mic) or `manage_stream(0, mic, ...)` then `manage_stream(1, mic, ...)`. The existing fallback after a failed startup mic open (the `manage_stream(1, -1, 2)` call and its pop-up message) is existing code; leave it as it is.
11. **`udp_thread.c` (three small edits).**
    - Remote audio opens no mic. In the `REMOTE_AUDIO` / `REMOTE_DIGITAL_AUDIO` case of `CMD_SET_AUDIO_DEVICE` (about line 646), replace `manage_stream(1, G_input_devices[op_idx].device_index, G_input_devices[op_idx].num_channels)` with `manage_stream(1, -1, 2)`. In `CMD_SET_MAIN_MODE`, in the `REMOTE_DIGITAL_AUDIO` voice branch (about line 1478), make the same replacement and change its log line to say "I/Q + MSA1, no mic". The mic callback already ignores the mic in both Remote modes and the I/Q callback takes its audio from the remote mic path, so no audio path changes; the Remote switch simply stops opening a device it never uses.
    - In the Digital case of `CMD_SET_AUDIO_DEVICE` (about line 579), delete the fallback re-call `stream_status = manage_stream(1, -1, 2);` that follows a failed digital mic open, and change the log text from "stream failed (%d) -- output-only I/Q" to "digital mic open FAILED (status %d); I/Q keeps running, no mic". `stream_status` then keeps the real open error and the existing "DIGITAL done ... stream_status=%d" line reports it.
    - No other change in `udp_thread.c`. Do not add any message to the client.
12. **Version:** `extern.h` `VERSION_MINOR 167` becomes `168`, with a new first entry in the comment in the same style: `3.168 (2026-12-12): the I/Q output stream opens once at start and stays open; an audio or mode switch closes and opens only the mic stream (none for Remote, TUNE and CW), so nothing reopens the radio's USB device on a switch. Mic open failures are logged with the device name.` Do not change `VERSION_MAJOR`.

### Failure logging (both servers)

Every failed open prints one line that contains `OpenStream FAILED` (or `StartStream FAILED` / `resampler create FAILED`), the device index, the device name, and the PortAudio error number and text. After this order a playback or mic open that fails is visible in the log on that line, and the I/Q stream keeps running. The return value is the same `PaError` the function returns today, so whatever the existing reply or log path does with it stays exactly as it is. No retry, no second device, no client message is added.

## Step 0 -- Pre-check (read-only)

1. `cd /home/pi/src/multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit, or this brief's stop report on a resume.** `git log -1 --format=%s` prints exactly `cmd-144: brief` and `git rev-parse HEAD~1` starts with `f9fea15` (`cmd-143: report`). **Or, on a resume only:** `git log -1 --format=%s` prints `cmd-144: stop report`, `git log -2 --format=%s` shows `cmd-144: brief` as the second line, and `git rev-parse HEAD~2` starts with `f9fea15`. `git log --oneline -4` is recorded in the report. `git status -sb` shows `## main...origin/main` with at most `[ahead 2]` and never `behind`. `git status --short` is empty on a fresh start (on a resume it lists only the files this order has already edited). STOP if any of this differs. Do not guess a different base. Write the stop report with the exact output.
3. These exist: `.mscc-coord/cmd-143-report.md`, `.mscc-coord/pi-r12-02-0-debs.md`, this brief, `source/servers-rpi/mscc-deb/build-deb.sh`, `source/servers-rpi/mscc-deb/packaging/DEBIAN/control`, `source/servers-rpi/mscc-binaries/mscc.sh`, `source/servers-rpi/mscc-portaudio/mscc-portaudio_19.8.3_arm64.deb` (git-ignored, left from the Dec 2 build), `$HOME/mscc-arm64-build/pa/usr/local/lib/libportaudio.so.2`, the folders `releases/pi-arm64/` and `releases/_old/`, and `releases/pi-arm64/mscc_1.0.116_arm64.deb`. STOP if any is missing. If only the `mscc-portaudio` deb or the `pa` folder is missing, STOP and say so; do not rebuild PortAudio in this order.
4. Versions in the tree: `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` says `Version: 1.0.116`. `VERSION_MINOR` is `160` in `SDRcore-recv-linux/sources/extern.h` and `167` in `SDRcore-trans-linux/sources/extern.h`. `source/servers-rpi/ms-sdr-linux/source/version.h` has `VERSION_MINOR 227`. STOP if any differs.
5. **The radio is connected.** `lsusb | grep -i 16c0:05dc` prints the radio. `arecord -l` lists a card named `Multus IQ`. `cat /proc/asound/cards` is recorded. STOP if either is missing.
6. **The servers are running:** `mscc status` and `ps -o pid,etime,cmd -C ms-sdr,sdrcore-recv,sdrcore-trans` show all three. STOP if any is not running. Record the pids and elapsed times and the `mscc status` line for each.
7. `pgrep -a 'MSCC.Avalonia|MSCC-AV'` prints nothing. STOP if a client is running on the Pi.
8. Tools: `gcc`, `g++`, `make`, `dpkg-deb`, `readelf`, `pkexec`, `pkg-config` exist. `dpkg -s libpulse-dev libasound2-dev libusb-1.0-0-dev` shows all three installed. `echo $XDG_SESSION_TYPE $WAYLAND_DISPLAY` prints `wayland wayland-0`. STOP if any is missing. Do not apt-install anything.
9. Record, read only: `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av` (expected `mscc 1.0.116 arm64` and `mscc-av 1.8.0-5 arm64`, both installed), `strings ~/mscc/sdrcore-recv | grep MSCC-VERSION` (3.160) and `strings ~/mscc/sdrcore-trans | grep MSCC-VERSION` (3.167), `pactl list cards` filtered to the card whose name contains `Multus_IQ` with its `Active Profile` line (record only; do not change it), and `ls -la --time-style=full-iso releases/pi-arm64 releases/_old`.
10. Record that `git status --short` is empty (the `.o` files and ELF files are git-ignored).

## Step 1 -- Read the code sites (read-only)

Open the sites named in the design and record the actual line numbers in the report: recv `main.c` (`manage_stream_close_all`, `manage_stream_locked`, the ring helpers, the three callbacks, main startup and shutdown), trans `main.c` (same, plus `open_start_stream_once`), trans `udp_thread.c` (`CMD_SET_AUDIO_DEVICE`, `CMD_SET_MAIN_MODE`). Run `grep -n 'stream\b' SDRcore-recv-linux/sources/*.c SDRcore-trans-linux/sources/*.c` (excluding `portaudio.h`) and confirm that the only users of `stream` outside `main.c` are `cw_carrier_rx.c` and `cw_carrier.c` (Pa_IsStreamActive, Pa_StopStream, Pa_StartStream under `g_stream_lock`). STOP if a user of `stream` or `stream_out` or `stream_mic` exists that this brief does not name; write what you found.

## Step 2 -- Edit recv

Make the recv edits above (items 1 to 12) in `SDRcore-recv-linux/sources/main.c` and `extern.h`. Nothing else.

## Step 3 -- Edit trans

Make the trans edits above (items 1 to 12) in `SDRcore-trans-linux/sources/main.c`, `udp_thread.c` and `extern.h`. Nothing else.

## Step 4 -- Package version

In `source/servers-rpi/mscc-deb/packaging/DEBIAN/control` change `Version: 1.0.116` to `Version: 1.0.117`. No other line changes.

## Step 5 -- Build the three servers into the scratch folder (the running servers are not touched)

```
export BINDIR=$HOME/mscc-arm64-build/bin
P=$HOME/mscc-arm64-build/pa/usr/local
make -C source/servers-rpi/SDRcore-recv-linux clean
make -C source/servers-rpi/SDRcore-recv-linux -j4 BINDIR=$BINDIR PORTAUDIO_PREFIX=$P PORTAUDIO_RPATH=/usr/local/lib
make -C source/servers-rpi/SDRcore-trans-linux clean
make -C source/servers-rpi/SDRcore-trans-linux -j4 BINDIR=$BINDIR PORTAUDIO_PREFIX=$P PORTAUDIO_RPATH=/usr/local/lib
make -C source/servers-rpi/ms-sdr-linux clean
make -C source/servers-rpi/ms-sdr-linux -j4 BINDIR=$BINDIR
```

Use `make` target `all` only. If the trans or ms-sdr Makefile does not accept `PORTAUDIO_PREFIX`, drop it for that one; do not edit a Makefile. **STOP** on a compile or link error and write the exact error. Record the warning count for recv and trans (the edits must add no new warning compared with a build of the unedited tree; if the count is higher, list the new warnings). Then:

- `readelf -h` on all three: Machine AArch64. `readelf -d $BINDIR/sdrcore-recv | grep -i -E 'rpath|runpath'` shows `/usr/local/lib` (same for trans).
- `strings` gives `MSCC-VERSION ms-sdr 3.227`, `MSCC-VERSION sdrcore-recv 3.161`, `MSCC-VERSION sdrcore-trans 3.168`. STOP if any differs.
- **Static audit (record each result):**
  - recv `main.c`: `grep -n 'Pa_OpenStream(&stream,' ...` shows exactly one hit (inside `iq_open_locked`). `grep -n 'Pa_CloseStream(stream)' ...` shows hits only in the I/Q close code (`manage_stream_close_all` and the rate or device change path of `iq_open_locked`), none in `manage_stream_locked` or `play_close_locked`. `grep -n 'sdrAudioCallback\|Sleep(80)' ...` shows nothing.
  - trans `main.c`: same checks for `Pa_OpenStream(&stream,` (exactly one hit), `Pa_CloseStream(stream)` (I/Q close code only), `sdrAudioCallback` and `Sleep(80)` (none).
  - `grep -n 'retry\|fallback' ` on the lines you added shows nothing you added (the pre-existing `retry open with 2 channels` and the `alt_rates` loop stay).
- `git status --short` lists only the six files named in the STOP notes (no `.o`, no ELF).

## Step 6 -- Build the servers deb

1. Copy the three new ELF files from `$BINDIR` over `source/servers-rpi/mscc-binaries/ms-sdr`, `sdrcore-recv`, `sdrcore-trans`. Keep `mscc.sh`, `mscc-init`, `psoc-bootloader`, `audio-setup`, `mscc-status-report` as they are.
2. Run `source/servers-rpi/mscc-deb/build-deb.sh`. It writes `testing/arm64/mscc_1.0.117_arm64.deb` (git-ignored scratch). It must print `arch: AArch64 OK`.
3. Check without installing: `dpkg-deb -f testing/arm64/mscc_1.0.117_arm64.deb Package Version Architecture` gives `mscc`, `1.0.117`, `arm64`. `dpkg-deb -c` lists `usr/share/mscc/binaries/ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `psoc-bootloader`, `mscc.sh`, `usr/local/lib/libportaudio.so.2`. Extract to `/tmp/cmd144-x` (`dpkg-deb -x`), run the three `strings ... MSCC-VERSION` checks on the packed files (3.227, 3.161, 3.168), then delete `/tmp/cmd144-x`. Record the size and `sha256sum` of the deb.
4. **Restore the tracked files:** `git checkout -- source/servers-rpi/mscc-binaries`. `git status --short` must list only the six edited files. STOP if `mscc-binaries` still shows a change.
5. Commit the code now, before the install: `git add -- source/servers-rpi/SDRcore-recv-linux/sources/main.c source/servers-rpi/SDRcore-recv-linux/sources/extern.h source/servers-rpi/SDRcore-trans-linux/sources/main.c source/servers-rpi/SDRcore-trans-linux/sources/udp_thread.c source/servers-rpi/SDRcore-trans-linux/sources/extern.h source/servers-rpi/mscc-deb/packaging/DEBIAN/control`, then `git commit -m "cmd-144: keep I/Q streams open across audio switches (recv 3.161, trans 3.168, mscc 1.0.117)"`. No push. Record the hash.

## Step 7 -- Stop the servers

```
mscc stop
mscc status
pgrep -a 'ms-sdr|sdrcore|MSCC.Avalonia|MSCC-AV'
```

Record the exact output. `pgrep` must print nothing afterwards. STOP if any server is still running (do not `kill` it). Do this step right before step 8 so the servers are down for as short a time as possible.

## Step 8 -- Install and verify (the standing Pi rule)

Tell Stew in chat before you run it: "The password prompt is coming up on the Pi desktop." Then:

```
pkexec apt install -y /home/pi/src/multus-mscc/testing/arm64/mscc_1.0.117_arm64.deb
```

Use the **absolute** path. Install **only** this deb. Stew types the password in the GUI prompt. Record the exact time the prompt was shown and the exit code. STOP if the install fails. Verify yourself (do not ask Stew to):

- `dpkg-query -W -f='${Package} ${Version} ${Architecture} ${Status}\n' mscc mscc-av`: `mscc 1.0.117 arm64 install ok installed` and `mscc-av 1.8.0-5 arm64 install ok installed`.
- `strings` (do not execute) on `/usr/share/mscc/binaries/` and `$HOME/mscc/` for all three: `MSCC-VERSION ms-sdr 3.227`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`. `sha256sum` of `$HOME/mscc/sdrcore-recv` equals `/usr/share/mscc/binaries/sdrcore-recv` (same for trans).
- `ldd $HOME/mscc/sdrcore-recv | grep portaudio` shows `/usr/local/lib` (same for trans).
- `ls -la --time-style=full-iso ~/.config/MSCC ~/.config/MSCC-Avalonia ~/.config/MSCC-AV` matches nothing changed by you (read only; record it).

## Step 9 -- Start the servers and check them

```
mscc start
mscc status
pgrep -a 'ms-sdr|sdrcore'
```

All three servers (`sdrcore-recv`, `sdrcore-trans`, `ms-sdr`) are running. Record the output and pids. STOP if a server does not stay up (check `$HOME/mscc/logs/<name>.stdout`; quote the last 10 lines; do not retry in a loop). Then read the new logs (read only; the logs are rewritten at every server start, so everything in them is from this start):

- `grep -n 'I/Q OPEN OK\|PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log`: one `I/Q OPEN OK` line and one `PLAY OPEN OK` line.
- `grep -n 'I/Q OPEN OK\|MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log`: one `I/Q OPEN OK` line, and one `MIC OPEN OK` line if an operator mic is configured.
- `grep -c 'OpenStream FAILED' ~/.local/mscc/sdrcore-recv.log ~/.local/mscc/sdrcore-trans.log`: 0 in both.
- STOP if any of these three checks differs. Write the lines.

**Do not launch MSCC-AV and do not Connect.** Do not send any command to the servers. Stew runs the audio-switch tests.

## Step 10 -- Put the deb where Pi packages live

1. Move only `releases/pi-arm64/mscc_1.0.116_arm64.deb` into `releases/_old/`. Leave `releases/pi-arm64/mscc-av_1.8.0-5_arm64.deb` and the `README.md` and `INSTALL.md` where they are.
2. Copy `testing/arm64/mscc_1.0.117_arm64.deb` into `releases/pi-arm64/`. Leave the scratch copy in `testing/arm64/`.
3. `sha256sum` and `cmp` the official copy against the scratch copy. `dpkg-deb -f` on it shows `mscc`, `1.0.117`, `arm64`. Record the sha256.
4. `git status --ignored releases/` shows the `.deb` files as ignored. `git status --short` is empty. Do not `git add` any `.deb`.
5. **Do not edit** `releases/pi-arm64/README.md`, `releases/pi-arm64/INSTALL.md`, `source/client/kit-versions.md`, `CHANGELOG.md`, or any other doc. List them as a release to-do.

## Step 11 -- Report and commit

1. Write `.mscc-coord/cmd-144-report.md` with:
   - the pre-check (step 0): the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, `git log --oneline -4`, the radio check (`lsusb` line and `arecord -l` card line), the server pids and elapsed times before, the versions before
   - the step 1 line numbers and the `stream` user check
   - the `git diff --stat` of the code commit and the code commit hash
   - for each of recv and trans: a short plain description of what the new `iq_open_locked`, audio open and close functions do, in your own words, and the exact log lines they print
   - the build result for the three servers: warning counts (recv, trans) and any new warning, sizes, `sha256`, `readelf` Machine, rpath, and the `MSCC-VERSION` strings
   - the static audit results (step 5)
   - the deb: name, size, `sha256`, `dpkg-deb -f` output, the `strings` versions of the packed files, the `mscc-binaries` restore result
   - the `mscc stop` and `mscc status` output (step 7), the exact time the password prompt was shown, the install exit code, and every verification of step 8
   - the `mscc start`, `mscc status` and `pgrep` output (step 9) and the final server pids, and the log lines from the step 9 log checks
   - where the deb went, and that `mscc_1.0.116_arm64.deb` moved to `releases/_old/`
   - the card-3 PipeWire profile as read in step 0 (read only), and the line: "Disabling the PipeWire profile on the radio's card 3 (the radio's sound device that PipeWire holds open and idle) is a separate decision for Stew. This order changed no PipeWire, PulseAudio, WirePlumber, ALSA or systemd setting."
   - the open items: `source/servers-linux` (Ubuntu) and `source/servers-windows` have the same close-and-reopen design and are not changed; porting this fix to them is a later order. The Pi kit docs, `kit-versions.md` (`pi-servers=`), the kit number, and the GitHub Release upload of `mscc_1.0.117_arm64.deb` from the Pi are decided and done at release.
   - confirmation: no launch of MSCC-AV, no Connect, no radio session, no command sent to the servers, no pull, no merge, no rebase, no push, no `.deb`, ELF, or `.o` committed, `~/.config` only read, nothing written into `~/mscc` by hand (the deb install put the binaries there), only the six named source files edited, `servers-linux` and `servers-windows` untouched, the client untouched, no PipeWire change, no new protocol command, no retry or fallback added, `Avalonia.aip` and `Avalonia.aip.bak-*` untouched, no `kill`, `pkill`, or `systemctl` on any MSCC process, `mscc-station` and `~/src` untouched
   - the Stew test checklist below, copied as written
2. `git add -- .mscc-coord/cmd-144-report.md`, `git commit -m "cmd-144: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-144-report.md`.
3. **If you stopped:** write the stop report to the same path (what failed, the exact output, which steps are done, `git status --short`, and whether the servers are running or stopped right now) and commit only that file with `git add -- .mscc-coord/cmd-144-report.md` and `git commit -m "cmd-144: stop report"`. Reply in chat with only the commit hash and path.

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

## Paste-ready prompt for Stew (paste into Grok Build on the Pi)

```
Read .mscc-coord/cmd-144-brief.md and follow it exactly. Report per the brief.
```
