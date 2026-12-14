# cmd-146 -- Windows servers: keep the I/Q streams open across audio switches (recv 3.161, trans 3.168)

> **STOP -- read first.** This brief is for **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` (user `n8vet`, Windows PowerShell 5.1). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 10.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-146-report.md`.
> - **Scope is `source/servers-windows/SDRcore-recv` and `source/servers-windows/SDRcore-trans` only.** Do not touch `ms-sdr-MKII` (it stays 3.221 and is not rebuilt), `source/servers-rpi`, `source/servers-linux`, `source/client/` (except `kit-versions.md`, step 6), `source/firmware/`, or Ron's platforms. Never modify `w4mmp-ron/mscc-station`.
> - **Shack is the radio PC. Never run a server or any MSCC exe: not `mscc-recv.exe`, not `Mscc-trans.exe`, not `ms-sdr-MKII.exe`, not `MSCC-AV.exe`, not `MSCC.Avalonia.exe`, not WPF. Never Connect.** Building, publishing and copying files are allowed. Running is not. Every check of an exe is a static check of its bytes. Stew runs the tests on NEW-HP.
> - **MSCC-AV must be closed before the deploy (step 8).** Check with `Get-Process` (names `MSCC-AV`, `MSCC.Avalonia`, `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`). If any is running, STOP and ask Stew to close it. Do not kill it.
> - **No new protocol commands.** No new client messages, no pop-ups, no new reply fields. **The app version stays 1.8.0.** The kit number is not touched (`kit=` in `kit-versions.md` stays R12-02-0).
> - **Root-cause fix. No workarounds, no fallbacks, no retries, no pop-up warnings.** The I/Q stream opens once and stays open; that is the fix. Do not add a retry loop, a fallback device, a second attempt, or a new message box anywhere. Write no new code beyond what steps 2, 3 and 4 name. (Rate and channel alternatives that already exist in the code stay as they are.)
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Edit only these tracked files:** `source/servers-windows/SDRcore-recv/sources/main.c`, `.../SDRcore-recv/sources/extern.h`, `.../SDRcore-trans/sources/main.c`, `.../SDRcore-trans/sources/udp_thread.c`, `.../SDRcore-trans/sources/extern.h`, and `source/client/kit-versions.md` (the `windows-servers=` line only). Then the report file. Nothing else. No `.vcxproj`, `.sln` or `increment-version.ps1` edit.
> - **Keep each file's line endings.** The two `main.c` files and the two `extern.h` files are LF. `SDRcore-trans/sources/udp_thread.c` is CRLF. Do not convert any file. `git diff --stat` must not show a whole-file rewrite (step 4 gives the expected sizes). The git warning "LF will be replaced by CRLF" is normal.
> - **Destructive git steps (discard, clean, reset, force) need Stew's OK first.** None is planned. If you need one, STOP.
> - **Never commit** `bin/`, `obj/`, `publish/`, `source/servers-windows/output/`, any `.exe`, `.dll`, `.obj`, kit or installer. They are git-ignored. Do not force-add them.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or `source/client/Avalonia.aip.bak-2026-12-11-1706`.** Stew edits `.aip` by hand in Actual Installer. Both show in `git status` (` M` and `??`). Leave them alone and list them in the report. If a change to the `.aip` is ever needed, list it for Stew instead.
> - **Never touch the real `%LocalAppData%`** (reading is fine). `C:\mscc-av` is written only by `deploy-to-working-folder.ps1` in step 9. Do not touch `C:\mscc-net9` or `C:\mscc-avalonia`.
> - **IP rule, Stew's words:** "I don't mind 192.168 being visible but beyond that it needs to be masked." 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN` (Tailscale 100.x, 10.x, public). 127.0.0.1, ::1 and 0.0.0.0 stay as they are.
> - **If the pre-check fails, an edit does not match its anchor, a build has an error or more warnings than the baseline, a check fails, a script refuses, or a program is running from `C:\mscc-av`, STOP.** Write the exact message in the report. Do not work around it. If you stop with edits in the tree, leave them uncommitted, list them with `git status --short` and `git diff --stat` in the report, and say whether `C:\mscc-av` was changed. A stop ends with a stop report written and committed (step 10, item 3).

## What this is

The Pi fix (cmd-144, code commit `df5b62b`) and the Ubuntu fix (cmd-145, code commit `7721997`, report `7af216f`) are done. On both, the radio's I/Q stream now opens once and stays open, and an audio switch closes and opens only the playback stream (recv) or the mic stream (trans). Nothing reopens the radio's USB sound device during a switch. Remote opens no mic. `Sleep(80)` and the "no mic" fallback open after a failed Digital mic open are gone. A failed open is one log line with the device name.

The Windows servers still close and reopen the radio's I/Q stream on every audio switch, and `sdrcore-recv` and `sdrcore-trans` can collide on the radio's USB sound device in the same second (`PA -9999`). This order gives the Windows servers the same design, so Windows, Ubuntu and the Pi behave the same. The freeze itself has not been reproduced on Windows. The Linux collision was an ALSA problem. The port is for identical behavior.

**The fix, definitely:** the I/Q stream opens once at server start and stays open. An audio switch closes and opens only the playback stream (recv) or the mic stream (trans). Remote opens no mic. The full design is in `.mscc-coord/cmd-144-brief.md` ("The design"). Read it.

**The Pi patch does not apply to the Windows files.** On 2026-12-12 `git show df5b62b -- <path>` was rewritten to the Windows paths and `git apply --check` was run for recv `main.c`, trans `main.c` and trans `udp_thread.c`: all three fail. The Windows servers are an older single-stream design: one full-duplex MME stream for the radio plus the audio device (recv: I/Q in and stereo audio out, trans: mic in and I/Q out), with no ring, no resampler and no second stream. So this order does not apply a patch. It replaces whole code regions by hand with code that was written and **compile-checked on 2026-12-12 in a scratch copy** (`MSBuild`, 0 errors, the same warning counts as the unedited tree, versions `3.161` and `3.168` in the exes). Steps 2 and 3 give every region in full.

## What was read on Shack (2026-12-12, before this brief was written)

- Windows `sdrcore-recv` is 3.159 and `sdrcore-trans` is 3.163. They already carry the later Pi changes under their own labels (FM squelch, CTCSS, stored CW carrier, MSCC-VERSION tag, the MSCC-AV data folder), so only the version labels lag. **Versions, definitely:** `sdrcore-recv` **3.159 to 3.161**, `sdrcore-trans` **3.163 to 3.168**, the same numbers the Pi and Ubuntu fixed servers carry. `ms-sdr` stays **3.221** (not rebuilt). The app stays 1.8.0.
- Design of the Windows port (same architecture as the Pi, one difference): **recv** opens the I/Q input stream once (`sdrIqOnlyCallback` runs the receive DSP and writes stereo frames into a ring) and opens a second output-only playback stream (`sdrPlayOnlyCallback` reads the ring). **trans** opens the I/Q output stream once (`sdrIqPlayOnlyCallback` runs the TX DSP) and opens a second input-only mic stream (`sdrMicOnlyCallback` writes the mic ring; the I/Q callback reads it). The ring is the Pi's code verbatim: priming at 64 ms, drift trim of at most 300 ppm with linear interpolation, resync and re-prime after an underrun. **The one difference: there is no resampler.** Both streams run at the I/Q rate (96000 Hz) under MME. A device that does not accept 96000 Hz in MME already failed to open before this order. It now fails to open as one `FAILED` log line.
- The receive DSP, the TX DSP, the AM low-pass, the CW carrier code, the TX mute and the remote mic code are kept verbatim. The Windows mic gain rule is kept: a one-channel mic still goes through `framesToComplex(...,1)` (gain 3.16228); the Linux code passes 2 channels always.
- Log lines added (the checklist at the end greps for them): `manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f`, `manage_stream. PLAY OPEN OK device=... api='...'` (recv), `manage_stream. MIC OPEN OK device=... api='...' channels=%d` (trans), and for failures `manage_stream. I/Q OpenStream FAILED`, `I/Q StartStream FAILED`, `PLAY OpenStream FAILED`, `PLAY StartStream FAILED`, `MIC OpenStream FAILED`, `MIC StartStream FAILED`, each with `device= name= ... PA <code> '<text>' host='<MME text>'`.
- Build and deploy path (the cmd-136 precedent): MSBuild is `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`. The solutions are `source\servers-windows\SDRcore-recv\sdrcore-recv.sln` and `...\SDRcore-trans\sdrcore-trans.sln`. They name their solution platform `x86` (the project inside maps to `MFC|Win32`), so the commands use `/p:Configuration=MFC /p:Platform=x86`. `/p:Platform=Win32` fails with MSB4126. Each project writes straight into `source\servers-windows\output\` (git-ignored): `mscc-recv.exe` and `Mscc-trans.exe`. The servers reach `C:\mscc-av` only through `source\client\build\deploy-to-working-folder.ps1`, which copies the exes from `output\` after `publish-win-x64.ps1` has built the client. Stew then compiles `source\client\Avalonia.aip` in Actual Installer (SourceDir `C:\mscc-av`). That installer is what NEW-HP gets.
- Today's exes (2026-12-11, cmd-136): `mscc-recv.exe` 258048 bytes 16:22:03 (3.159), `Mscc-trans.exe` 270336 bytes 16:22:12 (3.163), `ms-sdr-MKII.exe` 400896 bytes 16:18:37 (3.221). They are identical to the files in `C:\mscc-av`.
- The cmd-136 build counted **32 warnings for recv and 42 for trans**, and the scratch build of the new code gave the same counts as the scratch build of the unedited code. Step 1 records the real baseline; the new build must not exceed it.
- `CMD_GET_SET_MIC_DEVICE` in trans `udp_thread.c` (with `Sleep(50)`) is not changed. recv `udp_thread.c` is not changed. The Remote case in trans `udp_thread.c` changes (step 3d).

## Step 0 -- Pre-check (read-only)

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit, or this order's own later commits on a resume.** On a fresh start `git log -1 --format=%s` prints exactly `cmd-146: brief - port keep-I/Q-open audio switch fix to servers-windows` and `git rev-parse HEAD~1` starts with `7af216f` (`cmd-145: report`). **On a resume only:** the newest entries of `git log --format=%s -4` are, newest first, an optional `cmd-146: stop report`, then an optional `cmd-146: keep I/Q streams open across audio switches (Windows recv 3.161, trans 3.168)`, then the brief subject above, and the commit after the brief starts with `7af216f`. Record `git log --oneline -5` in the report. `git status -sb` shows `## main...origin/main` with `[ahead N]` for this order's commits only and never `behind`. **`git status --short` on a fresh start lists exactly two lines: ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706`.** Anything else (a different modified file) means STOP. On a resume it also lists only the files this order already edited. Do not guess a different base.
3. These exist: `.mscc-coord/cmd-144-brief.md`, `.mscc-coord/cmd-145-report.md`, this brief, `source/servers-windows/SDRcore-recv/sdrcore-recv.sln`, `source/servers-windows/SDRcore-trans/sdrcore-trans.sln`, `source/client/build/publish-win-x64.ps1`, `source/client/build/deploy-to-working-folder.ps1`, `source/client/kit-versions.md`. `git cat-file -t df5b62b` and `git cat-file -t 7721997` print `commit`. STOP if any is missing.
4. Versions in the tree (fresh start): `VERSION_MINOR` is `159` in `SDRcore-recv/sources/extern.h` (line 40) and `163` in `SDRcore-trans/sources/extern.h` (line 37). `ms-sdr-MKII/source/version.h` has `VERSION_MINOR 221`. STOP if any differs.
5. MSBuild exists at the path above (else find it with `vswhere` as in cmd-136). STOP if not. Do not install Visual Studio.
6. Nothing is running: `Get-Process MSCC-AV,MSCC.Avalonia,ms-sdr-MKII,mscc-recv,Mscc-trans -ErrorAction SilentlyContinue` prints nothing. STOP if it prints a process. Do not kill it.
7. Record size, last-write time and SHA256 of `source\servers-windows\output\mscc-recv.exe`, `Mscc-trans.exe`, `ms-sdr-MKII.exe` and of the same three in `C:\mscc-av` (they are the 2026-12-11 build and should be identical to each other).

## Step 1 -- Read the code sites and record the baseline (build the untouched tree once)

1. Read `.mscc-coord/cmd-144-brief.md` ("The design"), `git show df5b62b` and `git show 7721997`. They are the model. This order is the same design written for the Windows single-stream code.
2. In `SDRcore-recv/sources/main.c` (726 lines) confirm: line 133 is `static int sdrAudioCallback(const void *inputBuffer, void *outputBuffer,`; line 140 is `static int gNumNoInputs = 0;`; line 280 is the closing `}` of `maybe_mute_local_phones`; line 282 is `void Print_Message_Box(`; line 318 is `static int manage_stream_locked(int start_stop, int device, int channels);`; line 426 is the closing `}` of `manage_stream_locked`; line 428 starts `/*void Get_Pulse_Devices() {`; the line with `recv %d.%d (TX mute` is 602; line 721 is `manage_stream(0, 0, 2);`. STOP if a line differs by more than 3.
3. In `SDRcore-trans/sources/main.c` (785 lines) confirm: line 89 starts `static int sdrAudioCallback(` (prototype, ends line 93); line 95 is `static int gNumNoInputs = 0;`; line 131 starts `/* This routine will be called by the PortAudio engine`; line 281 is the closing `}` of `sdrAudioCallback`; line 296 is `int trans_null_flush_done(void) {`; line 300 is `static int manage_stream_locked(int start_stop, int device, int channels);`; line 444 is the closing `}` of `manage_stream_locked`; line 446 is `/* Create %LocalAppData%\MSCC-AV, then ...\server.`; the line with `alc dB)` is 547; lines 747 to 758 are the shutdown block that ends with `Sleep(100);` at 759. STOP if a line differs by more than 3.
4. In `SDRcore-trans/sources/udp_thread.c` confirm that `case DIGITAL:`, `case OPERATOR:` and `case REMOTE_AUDIO:` / `case REMOTE_DIGITAL_AUDIO:` of `CMD_SET_AUDIO_DEVICE` are at about lines 499 to 545 (step 3d names them).
5. **Baseline build of the untouched tree.** Run these two commands once and record the Error and Warning counts at the end of each:

```powershell
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild source\servers-windows\SDRcore-recv\sdrcore-recv.sln /p:Configuration=MFC /p:Platform=x86 /m
& $msbuild source\servers-windows\SDRcore-trans\sdrcore-trans.sln /p:Configuration=MFC /p:Platform=x86 /m
```

Expected 0 errors, **32 warnings for recv and 42 for trans** (cmd-136). The numbers you record are the baseline; use them in step 5. The exes in `output\` are rebuilt by this step with the same source, so nothing is lost. Do not build `ms-sdr-MKII`. STOP on any error.

## Step 2 -- Edit recv (`SDRcore-recv/sources/main.c` and `extern.h`)

Do the edits from the bottom of the file to the top so the line numbers above stay valid. Use the exact text below.

**2a. Shutdown (line 721).** Replace `manage_stream(0, 0, 2);` with `manage_stream_close_all();` (the line stays inside the same block; the `Sleep(100);` and `Pa_Terminate();` after it stay).

**2b. Version log line (line 602).** In the `fprintf` whose text starts `main -> recv %d.%d (TX mute w/o stream stop,` insert `I/Q stream kept open across audio switches, ` right after the opening parenthesis, so the text reads `main -> recv %d.%d (I/Q stream kept open across audio switches, TX mute w/o stream stop, AM lowpass + DC block, noise blanker fix, RX IQ from radio)\n`. Nothing else on the line changes.

**2c. Stream functions (lines 318 to 426).** Replace everything from the line `static int manage_stream_locked(int start_stop, int device, int channels);` (318) through the closing `}` of `manage_stream_locked` (426) with exactly this block. It holds the new `pa_host_text`, `play_close_locked`, `manage_stream_close_all`, `iq_open_locked`, `play_open_locked`, the `manage_stream` wrapper and the new `manage_stream_locked`. The `/*void Get_Pulse_Devices() {` comment at line 428 stays right after it, with one blank line between.

```c
/* Text of the last host (MME) error, for the FAILED log lines. */
static const char *pa_host_text(void)
{
    const PaHostErrorInfo *h = Pa_GetLastHostErrorInfo();
    return (h && h->errorText) ? h->errorText : "";
}

static void play_close_locked(void)
{
    if (stream_out != NULL) {
        Pa_StopStream(stream_out);
        Pa_CloseStream(stream_out);
        stream_out = NULL;
    }
    g_play_open = 0;
}

/* Shutdown only: playback first, then the I/Q stream. */
static void manage_stream_close_all(void)
{
    play_close_locked();
    if (stream != NULL) {
        Pa_StopStream(stream);
        Pa_CloseStream(stream);
        stream = NULL;
    }
    g_iq_open = 0;
}

static int iq_open_locked(void)
{
    double iq_rate = (double)mystate.samplerate;
    const PaDeviceInfo *idi;
    PaError err;
    const char *dev_name;
    PaStreamParameters in_only;

    if (g_iq_open && iq_rate == g_iq_open_rate &&
        inputParameters.device == g_iq_open_dev)
        return 0;

    if (g_iq_open) {
        /* Rate or device changed: playback first, then the I/Q stream. */
        play_close_locked();
        if (stream != NULL) {
            Pa_StopStream(stream);
            Pa_CloseStream(stream);
            stream = NULL;
        }
        g_iq_open = 0;
    }

    idi = Pa_GetDeviceInfo(inputParameters.device);
    if (idi == NULL) {
        print_time();
        fprintf(G_fp_logfile, "[%d] manage_stream. invalid I/Q input device %d\n",
            line_number++, (int)inputParameters.device);
        return paInvalidDevice;
    }
    dev_name = idi->name ? idi->name : "?";

    in_only = inputParameters;
    in_only.hostApiSpecificStreamInfo = NULL;
    in_only.suggestedLatency = idi->defaultLowInputLatency;
    digi_ring_reset();
    err = Pa_OpenStream(&stream, &in_only, NULL, iq_rate, mystate.frames, 0,
        sdrIqOnlyCallback, NULL);
    if (err != paNoError) {
        stream = NULL;
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s' host='%s'\n",
            line_number++, (int)inputParameters.device, dev_name, iq_rate,
            err, Pa_GetErrorText(err), pa_host_text());
        return err;
    }
    err = Pa_StartStream(stream);
    if (err != paNoError) {
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s' host='%s'\n",
            line_number++, (int)inputParameters.device, dev_name, iq_rate,
            err, Pa_GetErrorText(err), pa_host_text());
        Pa_CloseStream(stream);
        stream = NULL;
        return err;
    }

    g_iq_open = 1;
    g_iq_open_rate = iq_rate;
    g_iq_open_dev = inputParameters.device;
    print_time();
    fprintf(G_fp_logfile,
        "[%d] manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f\n",
        line_number++, (int)inputParameters.device, dev_name, iq_rate);
    return 0;
}

static int play_open_locked(int device)
{
    const PaDeviceInfo *odi = Pa_GetDeviceInfo((PaDeviceIndex)device);
    const PaHostApiInfo *out_api;
    double iq_rate = (double)mystate.samplerate;
    PaError err;
    const char *dev_name;
    const char *api_name;
    PaStreamParameters out_only;

    if (odi == NULL) {
        print_time();
        fprintf(G_fp_logfile, "[%d] manage_stream. invalid output device %d\n",
            line_number++, device);
        return paInvalidDevice;
    }
    dev_name = odi->name ? odi->name : "?";
    out_api = Pa_GetHostApiInfo(odi->hostApi);
    api_name = (out_api && out_api->name) ? out_api->name : "?";

    out_only.device = device;
    /* The play callback always writes two samples per frame. */
    out_only.channelCount = 2;
    out_only.sampleFormat = PA_SAMPLE_TYPE;
    out_only.suggestedLatency = odi->defaultLowOutputLatency;
    out_only.hostApiSpecificStreamInfo = NULL;
    outputParameters = out_only;

    digi_ring_reset_reader();
    err = Pa_OpenStream(&stream_out, NULL, &out_only, iq_rate, mystate.frames, 0,
        sdrPlayOnlyCallback, NULL);
    if (err != paNoError) {
        stream_out = NULL;
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. PLAY OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s' host='%s'\n",
            line_number++, device, dev_name, api_name, iq_rate,
            (unsigned long)mystate.frames, err, Pa_GetErrorText(err), pa_host_text());
        return err;
    }
    err = Pa_StartStream(stream_out);
    if (err != paNoError) {
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. PLAY StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s' host='%s'\n",
            line_number++, device, dev_name, api_name, iq_rate,
            (unsigned long)mystate.frames, err, Pa_GetErrorText(err), pa_host_text());
        play_close_locked();
        return err;
    }

    g_play_open = 1;
    print_time();
    fprintf(G_fp_logfile,
        "[%d] manage_stream. PLAY OPEN OK device=%d name='%s' api='%s' rate=%.0f\n",
        line_number++, device, dev_name, api_name, iq_rate);
    return 0;
}

static int manage_stream_locked(int start_stop, int device, int channels);

/* cw-carrier (Pi 0991a328): every stream open / close holds g_stream_lock
 * (CW_Carrier_RX_thread stops / starts the same receive stream during transmit). */
int manage_stream(int start_stop, int device, int channels) {
    int status;
    pthread_mutex_lock(&g_stream_lock);
    status = manage_stream_locked(start_stop, device, channels);
    pthread_mutex_unlock(&g_stream_lock);
    return status;
}

/*
 * manage_stream(1, device, ch): open the I/Q stream if it is not open, then the playback
 * stream on "device". manage_stream(0, ...): close the playback stream only. The I/Q
 * stream is closed only at shutdown (manage_stream_close_all).
 */
static int manage_stream_locked(int start_stop, int device, int channels)
{
    int status;

    if (channels > 2) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. Device %d. Channel Number: %d greater than 2. Setting channels to 2.\n",
                line_number++, device, channels);
        channels = 2;
    }

    if (start_stop == TRUE) {
        status = iq_open_locked();
        if (status != 0)
            return status;
        if (g_play_open) {
            print_time();
            fprintf(G_fp_logfile, "[%d] manage_stream. start: playback already open\n",
                line_number++);
            return 0;
        }
        return play_open_locked(device);
    }

    if (g_play_open) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. Stopping playback stream. New device: %d, New Channels %d\n",
            line_number++, device, channels);
        play_close_locked();
    } else {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. start_stop: %d, playback not open\n",
                line_number++, start_stop);
    }
    return 0;
}
```

**2d. Callbacks, ring and DSP (lines 133 to 280).** Replace everything from the line `static int sdrAudioCallback(const void *inputBuffer, void *outputBuffer,` (133) through the closing `}` of `maybe_mute_local_phones` (280) with exactly this block. It holds the prototypes, the ring (the Pi's code verbatim, copied from `df5b62b` without the resampler), `log_pa_glitch`, `process_iq_to_stereo` (the old receive DSP, unchanged apart from the TX-mute block writing zeros), `sdrIqOnlyCallback`, `maybe_mute_local_phones` and `sdrPlayOnlyCallback`. The blank line and `void Print_Message_Box(` stay after it.

```c
static int sdrIqOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData);
static int sdrPlayOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData);
static void maybe_mute_local_phones(float *out, unsigned long frames);

static int gNumNoInputs = 0;

/*
 * recv 3.161 (as the Pi and Ubuntu recv 3.161): I/Q input and playback are two PortAudio
 * streams. The I/Q stream opens once at start and stays open. An audio switch closes and
 * opens only the playback stream, so nothing reopens the radio's USB audio device on a
 * switch. The I/Q callback runs the DSP and writes stereo AF into a ring; the playback
 * callback reads the ring. Both streams run at the I/Q rate (mystate.samplerate).
 */
#define DIGI_RING_FRAMES 16384
static float g_digi_ring[DIGI_RING_FRAMES * 2];
static volatile unsigned g_digi_w = 0;
static volatile unsigned g_digi_r = 0;
static PaStream *stream_out = NULL; /* playback; "stream" is the I/Q input */
static int g_iq_open = 0;
static double g_iq_open_rate = 0.0;
static PaDeviceIndex g_iq_open_dev = paNoDevice;
static int g_play_open = 0;

/*
 * Ring reader: the I/Q (radio) clock writes, the play device clock reads.
 * Prime to DIGI_RING_TARGET before reading, trim the read rate by at most
 * +/-300 ppm (linear interpolation) to follow clock drift, skip back to the
 * target if too much builds up, re-prime on underrun. Without this the ring
 * ran empty or full every few minutes (~21 ms dropout).
 */
#define DIGI_RING_TARGET      6144u   /* 64 ms @ 96 kHz: 3 I/Q blocks */
#define DIGI_RING_RESYNC_HIGH 13000u
#define DIGI_TRIM_MAX         300e-6f
#define DIGI_TRIM_GAIN        1500e-6f
#define DIGI_LEVEL_ALPHA      0.005f

static int g_digi_priming = 1;
static float g_digi_level_f;
static float g_digi_step = 1.0f;
static float g_digi_frac;
static float g_digi_h0[2], g_digi_h1[2];

static void digi_ring_reset(void)
{
    g_digi_w = 0;
    g_digi_r = 0;
    g_digi_priming = 1;
    g_digi_level_f = 0.0f;
    g_digi_step = 1.0f;
    g_digi_frac = 0.0f;
    g_digi_h0[0] = g_digi_h0[1] = 0.0f;
    g_digi_h1[0] = g_digi_h1[1] = 0.0f;
}

/* Main thread only, and only while no playback stream is open. Does not write g_digi_w. */
static void digi_ring_reset_reader(void)
{
    g_digi_r = g_digi_w;
    g_digi_priming = 1;
    g_digi_level_f = 0.0f;
    g_digi_step = 1.0f;
    g_digi_frac = 0.0f;
    g_digi_h0[0] = g_digi_h0[1] = 0.0f;
    g_digi_h1[0] = g_digi_h1[1] = 0.0f;
}

static unsigned digi_ring_level(void)
{
    unsigned w = g_digi_w, r = g_digi_r;
    return (w + DIGI_RING_FRAMES - r) % DIGI_RING_FRAMES;
}

/* Once per play callback: prime / resync / rate trim. */
static void digi_ring_begin_block(void)
{
    unsigned occ = digi_ring_level();
    float trim;

    if (g_digi_priming && occ >= DIGI_RING_TARGET) {
        g_digi_priming = 0;
        g_digi_level_f = (float)occ;
    }
    if (!g_digi_priming && occ > DIGI_RING_RESYNC_HIGH) {
        g_digi_r = (g_digi_r + (occ - DIGI_RING_TARGET)) % DIGI_RING_FRAMES;
        occ = DIGI_RING_TARGET;
        g_digi_level_f = (float)occ;
    }
    g_digi_level_f += DIGI_LEVEL_ALPHA * ((float)occ - g_digi_level_f);
    trim = DIGI_TRIM_GAIN * (g_digi_level_f - (float)DIGI_RING_TARGET) / (float)DIGI_RING_TARGET;
    if (trim > DIGI_TRIM_MAX)
        trim = DIGI_TRIM_MAX;
    if (trim < -DIGI_TRIM_MAX)
        trim = -DIGI_TRIM_MAX;
    g_digi_step = 1.0f + trim;
}

/* One stereo frame at the ring rate (x step). Silence while priming. */
static void digi_ring_next_frame(float frame[2])
{
    if (!g_digi_priming) {
        while (g_digi_frac >= 1.0f) {
            unsigned r = g_digi_r;
            g_digi_h0[0] = g_digi_h1[0];
            g_digi_h0[1] = g_digi_h1[1];
            if (r == g_digi_w) {
                /* Underrun (or I/Q stopped for TX): silence and re-prime. */
                g_digi_h0[0] = g_digi_h0[1] = 0.0f;
                g_digi_h1[0] = g_digi_h1[1] = 0.0f;
                g_digi_frac = 0.0f;
                g_digi_priming = 1;
                break;
            }
            g_digi_h1[0] = g_digi_ring[r * 2u];
            g_digi_h1[1] = g_digi_ring[r * 2u + 1u];
            g_digi_r = (r + 1u) % DIGI_RING_FRAMES;
            g_digi_frac -= 1.0f;
        }
    }
    frame[0] = g_digi_h0[0] + (g_digi_h1[0] - g_digi_h0[0]) * g_digi_frac;
    frame[1] = g_digi_h0[1] + (g_digi_h1[1] - g_digi_h0[1]) * g_digi_frac;
    if (!g_digi_priming)
        g_digi_frac += g_digi_step;
}

static void digi_ring_write(const SAMPLE *stereo, unsigned long frames)
{
    unsigned long i;
    for (i = 0; i < frames; i++) {
        unsigned next = (g_digi_w + 1u) % DIGI_RING_FRAMES;
        if (next == g_digi_r)
            break; /* full — drop rest */
        g_digi_ring[g_digi_w * 2u] = stereo[i * 2u];
        g_digi_ring[g_digi_w * 2u + 1u] = stereo[i * 2u + 1u];
        g_digi_w = next;
    }
}

static void digi_ring_read(SAMPLE *stereo, unsigned long frames)
{
    unsigned long i;
    for (i = 0; i < frames; i++)
        digi_ring_next_frame(&stereo[i * 2u]);
}


/* Rate-limited PortAudio glitch log - helps diagnose "buffer reset" audio. */
static void log_pa_glitch(PaStreamCallbackFlags statusFlags, const char *which)
{
    if (statusFlags & (paInputOverflow | paOutputUnderflow | paOutputOverflow | paInputUnderflow)) {
        static unsigned long pa_glitch_log_skip = 0;
        if (pa_glitch_log_skip == 0 && G_fp_logfile) {
            print_time();
            fprintf(G_fp_logfile,
                "[%d] PortAudio statusFlags=0x%lx (overflow/underflow) stream=%s mode=%d\n",
                line_number++, (unsigned long) statusFlags, which, mystate.opmode);
            pa_glitch_log_skip = 50;
        } else if (pa_glitch_log_skip > 0) {
            pa_glitch_log_skip--;
        }
    }
}

/* DSP: I/Q stereo in -> stereo audio out (interleaved L/R). Runs in the I/Q callback. */
static void process_iq_to_stereo(const SAMPLE *in, SAMPLE *out, unsigned long framesPerBuffer)
{
    unsigned int i;

    /*
     * recv 3.149: TX mute without stopping the stream. recv used to call
     * Pa_StopStream() at TX on (and Pa_StartStream() at TX off) when MONITOR was off.
     * The RX input is on the same radio USB audio device that trans sends TX I/Q to,
     * and stopping it interrupted the TX stream for ~100 ms twice in the first
     * ~0.6 s of every over. Any speech in that window was chopped, which showed as
     * broadband splatter (seen with trans 3.149-TXDBG3: callback gaps of 75-140 ms
     * with output underflow; gone with MONITOR on). Now the stream keeps running and
     * the output is silent while transmitting. The DSP (and AGC) is skipped, as when
     * the stream was stopped. CW keeps its own tone-stream path in udp_thread.c.
     */
    if (G_tx_mode == TRUE && G_Monitor == 0 && G_mode != 'C') {
        static float rx_tx_silence[4096 * 2]; /* zero-initialised */
        for (i = 0; i < framesPerBuffer * 2u; i++)
            out[i] = 0; /* L and R silent */
        if (remote_phones_enabled() && framesPerBuffer <= 4096u)
            remote_phones_feed(rx_tx_silence, framesPerBuffer);
        return;
    }

    {
        inbuffer = (sp_float*) in;
        outbuffer = (sp_float*) out;
        /*
                Mux samples into complex struct array. The "custom" typedef is to avoid consistency issues
                across compilers with COMPLEX. 
         */
        framesToComplex(inbuffer, incplx, outcplx, framesPerBuffer);

        /**************************** IF SHIFT -12000 Hz *********************************/
        //ifShiftDown(incplx, framesPerBuffer);
        complex_shift(incplx, framesPerBuffer);

        /********************** Run calibration DSP, if engaged *************************/
        if (mycalstate.calStart == TRUE) doRxCalibrate(incplx, framesPerBuffer);

        /**************************** DO THE RADIO THING *********************************/
        fastconv(incplx, outcplx, (int) framesPerBuffer);

        /********************** Run AGC *************************************************/
        /* FM discr is amplitude-independent; SSB AGC on quiet FM → gain=max → surges. */
        if (!AGC_Initializing && mystate.opmode != MODE_FM)
            doAGC(outcplx, (int) framesPerBuffer);

        /********************** Run noise reduction *************************************/
        if (nrstate.enabled) denoise(outcplx, (int) framesPerBuffer);

        /********************** Run auto-notch *****************************************/
        if (anstate.enabled) anotch(outcplx, (int) framesPerBuffer);

        /*
         * Remote phones: post-DSP AF before local volume (Windows controls gain).
         * Build interleaved float stereo for the feeder (L=R from real).
         */
        if (remote_phones_enabled()) {
            static float rp_tmp[4096 * 2];
            if (framesPerBuffer <= 4096u) {
                for (i = 0; i < framesPerBuffer; i++) {
                    rp_tmp[i * 2u] = outcplx[i].real;
                    rp_tmp[i * 2u + 1u] = outcplx[i].real;
                }
                remote_phones_feed(rp_tmp, framesPerBuffer);
            }
        }

        /*
                De-mux samples back into packed I-Q-I-Q-I-Q format. In case there's any question,
                Q should lead I by 90 degrees.
         */

        for (i = 0; i < framesPerBuffer; i++) {
            outcplx[i].real *= G_volumeLevel;
            *outbuffer = outcplx[i].real;
            outbuffer++;
            outcplx[i].imag *= G_volumeLevel;
            *outbuffer = outcplx[i].imag;
            outbuffer++;
        }
    }
}

/* I/Q capture only (radio USB). The only writer of the play ring. */
static int sdrIqOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData) {
    static SAMPLE tmp[4096 * 2];
    (void) outputBuffer;
    (void) timeInfo;
    (void) userData;

    log_pa_glitch(statusFlags, "iq");
    if (inputBuffer == NULL || framesPerBuffer > 4096u) {
        gNumNoInputs += 1;
        return paContinue;
    }
    process_iq_to_stereo((const SAMPLE *) inputBuffer, tmp, framesPerBuffer);
    digi_ring_write(tmp, framesPerBuffer);
    return paContinue;
}

/*
 * Mute local play while remote RX is on and MONITOR=0.
 * R-Phones: operator speaker. R-Digital: VirtualA. Local Digital (0) never muted.
 */
static void maybe_mute_local_phones(float *out, unsigned long frames)
{
    unsigned long n;
    if (!out || frames == 0)
        return;
    if (!remote_phones_mute_local())
        return;
    if (G_recv_audio_mode == DIGITAL_AUDIO)
        return;
    n = frames * 2u;
    while (n--)
        *out++ = 0.f;
}

/* Playback only (operator speaker or VirtualA). Reads the ring the I/Q callback fills. */
static int sdrPlayOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData) {
    (void) inputBuffer;
    (void) timeInfo;
    (void) userData;

    log_pa_glitch(statusFlags, "play");
    if (outputBuffer == NULL)
        return paContinue;
    digi_ring_begin_block();
    digi_ring_read((SAMPLE *) outputBuffer, framesPerBuffer);
    maybe_mute_local_phones((float *) outputBuffer, framesPerBuffer);
    return paContinue;
}
```

**2e. Version (`SDRcore-recv/sources/extern.h` line 40).** Replace the whole `#define VERSION_MINOR 159 ...` line with exactly this one line. Change nothing else in the file, including its ending.

```c
#define VERSION_MINOR 161   /* 3.161 (2026-12-12): the I/Q input stream opens once at start and stays open; an audio switch closes and opens only the playback stream, so nothing reopens the radio's USB audio device on a switch. Playback open failures are logged with the device name. Same design as Pi and Ubuntu recv 3.161. 3.159 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename). 3.158 (2026-11-30): Pi catch-up — FM receive filters and squelch, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.157 (2026-11-29): servers create the logs folder before opening the log file.  */
```

## Step 3 -- Edit trans (`SDRcore-trans/sources/main.c`, `udp_thread.c`, `extern.h`)

From the bottom of each file to the top.

**3a. Shutdown (`main.c`, old lines 747 to 758).** Replace this block:

```c
    /* trans 3.158 (Ron 2026-11-10, same on the Pi): a normal stop just closes the stream and
     * exits 0. A close error is logged only; the "AUDIO START FAILED" error path is for
     * start-up failures. */
    if (stream != NULL) {
        err = Pa_CloseStream(stream);
        if (err != paNoError) {
            print_time();
            fprintf(G_fp_logfile, "[%d] main. stop: Pa_CloseStream error %d (%s), exiting anyway\n",
                line_number++, err, Pa_GetErrorText(err));
            fflush(G_fp_logfile);
        }
    }
```

with this block (the closing is now one call that closes the mic stream first, then the I/Q stream, and returns the first error):

```c
    /* trans 3.158 (Ron 2026-11-10, same on the Pi): a normal stop just closes the stream and
     * exits 0. A close error is logged only; the "AUDIO START FAILED" error path is for
     * start-up failures. */
    err = manage_stream_close_all();
    if (err != paNoError) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. stop: Pa_CloseStream error %d (%s), exiting anyway\n",
            line_number++, err, Pa_GetErrorText(err));
        fflush(G_fp_logfile);
    }
```

**3b. Version log line (`main.c`, line 547).** In the `Main Thread - sdrcore-trans. starting.` `fprintf`, change `alc dB)\n` to `alc dB, I/Q stream kept open across audio switches)\n`. Nothing else on the line changes.

**3c. Stream functions (`main.c`, lines 300 to 444).** Replace everything from the line `static int manage_stream_locked(int start_stop, int device, int channels);` (300) through the closing `}` of `manage_stream_locked` (444) with exactly this block. `trans_null_flush_done` (line 296) and `mic_dev` stay above it. The `/* Create %LocalAppData%\MSCC-AV, then ...\server.` comment at line 446 stays after it, with one blank line between.

```c
/* Text of the last host (MME) error, for the FAILED log lines. */
static const char *pa_host_text(void)
{
    const PaHostErrorInfo *h = Pa_GetLastHostErrorInfo();
    return (h && h->errorText) ? h->errorText : "";
}

static void mic_close_locked(void)
{
    if (stream_mic != NULL) {
        Pa_StopStream(stream_mic);
        Pa_CloseStream(stream_mic);
        stream_mic = NULL;
    }
    mic_ring_request_flush();
    g_mic_open = 0;
}

/* Shutdown only: mic first, then the I/Q stream. */
static PaError manage_stream_close_all(void)
{
    PaError err = paNoError;

    mic_close_locked();
    if (stream != NULL) {
        Pa_StopStream(stream);
        err = Pa_CloseStream(stream);
        stream = NULL;
    }
    g_iq_open = 0;
    return err;
}

static int iq_open_locked(void)
{
    double iq_rate = (double)mystate.samplerate;
    const PaDeviceInfo *outInfo;
    PaError err;
    const char *dev_name;

    if (g_iq_open && iq_rate == g_iq_open_rate &&
        outputParameters.device == g_iq_open_dev)
        return 0;

    if (g_iq_open) {
        /* Rate or device changed: mic first, then the I/Q stream. */
        mic_close_locked();
        if (stream != NULL) {
            Pa_StopStream(stream);
            Pa_CloseStream(stream);
            stream = NULL;
        }
        g_iq_open = 0;
    }

    outInfo = Pa_GetDeviceInfo(outputParameters.device);
    if (outInfo == NULL) {
        print_time();
        fprintf(G_fp_logfile, "[%d] manage_stream. invalid I/Q output device %d\n",
            line_number++, (int)outputParameters.device);
        return paInvalidDevice;
    }
    dev_name = outInfo->name ? outInfo->name : "?";

    mic_ring_reset();
    err = Pa_OpenStream(&stream, NULL, &outputParameters, iq_rate,
        mystate.frames, 0, sdrIqPlayOnlyCallback, NULL);
    if (err != paNoError) {
        stream = NULL;
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. I/Q OpenStream FAILED device=%d name='%s' rate=%.0f PA %d '%s' host='%s'\n",
            line_number++, (int)outputParameters.device, dev_name, iq_rate,
            err, Pa_GetErrorText(err), pa_host_text());
        return err;
    }
    err = Pa_StartStream(stream);
    if (err != paNoError) {
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. I/Q StartStream FAILED device=%d name='%s' rate=%.0f PA %d '%s' host='%s'\n",
            line_number++, (int)outputParameters.device, dev_name, iq_rate,
            err, Pa_GetErrorText(err), pa_host_text());
        Pa_CloseStream(stream);
        stream = NULL;
        return err;
    }
    g_iq_open = 1;
    g_iq_open_rate = iq_rate;
    g_iq_open_dev = outputParameters.device;
    print_time();
    fprintf(G_fp_logfile,
        "[%d] manage_stream. I/Q OPEN OK device=%d name='%s' rate=%.0f\n",
        line_number++, (int)outputParameters.device, dev_name, iq_rate);
    return 0;
}

static int mic_open_locked(int device, int channels)
{
    const PaDeviceInfo *inInfo = Pa_GetDeviceInfo((PaDeviceIndex)device);
    const PaHostApiInfo *in_api;
    double iq_rate = (double)mystate.samplerate;
    PaError err;
    const char *dev_name;
    const char *api_name;

    if (inInfo == NULL) {
        print_time();
        fprintf(G_fp_logfile, "[%d] manage_stream. invalid mic input device %d\n",
            line_number++, device);
        return paInvalidDevice;
    }
    dev_name = inInfo->name ? inInfo->name : "?";
    in_api = Pa_GetHostApiInfo(inInfo->hostApi);
    api_name = (in_api && in_api->name) ? in_api->name : "?";

    inputParameters.device = device;
    inputParameters.channelCount = channels;
    inputParameters.sampleFormat = PA_SAMPLE_TYPE;
    inputParameters.suggestedLatency = Pa_GetDeviceInfo(outputParameters.device)->defaultLowOutputLatency;
    inputParameters.hostApiSpecificStreamInfo = NULL;
    inputchannels = channels;

    mic_ring_request_flush();
    stream_mic = NULL;
    err = Pa_OpenStream(&stream_mic, &inputParameters, NULL, iq_rate, mystate.frames, 0,
        sdrMicOnlyCallback, NULL);
    if (err != paNoError) {
        stream_mic = NULL;
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. MIC OpenStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s' host='%s'\n",
            line_number++, device, dev_name, api_name, iq_rate,
            (unsigned long)mystate.frames, err, Pa_GetErrorText(err), pa_host_text());
        return err;
    }
    err = Pa_StartStream(stream_mic);
    if (err != paNoError) {
        print_time();
        fprintf(G_fp_logfile,
            "[%d] manage_stream. MIC StartStream FAILED device=%d name='%s' api='%s' rate=%.0f frames=%lu PA %d '%s' host='%s'\n",
            line_number++, device, dev_name, api_name, iq_rate,
            (unsigned long)mystate.frames, err, Pa_GetErrorText(err), pa_host_text());
        mic_close_locked();
        return err;
    }
    g_mic_open = 1;
    print_time();
    fprintf(G_fp_logfile,
        "[%d] manage_stream. MIC OPEN OK device=%d name='%s' api='%s' rate=%.0f channels=%d\n",
        line_number++, device, dev_name, api_name, iq_rate, channels);
    return 0;
}

static int manage_stream_locked(int start_stop, int device, int channels);

/* cw-carrier (Pi 0991a328): every stream open / close holds g_stream_lock
 * (CW_Carrier_thread starts / stops the same stream). */
int manage_stream(int start_stop, int device, int channels) {
    int status;
    pthread_mutex_lock(&g_stream_lock);
    status = manage_stream_locked(start_stop, device, channels);
    pthread_mutex_unlock(&g_stream_lock);
    return status;
}

/*
 * manage_stream(1, device, ch): open the I/Q output stream if it is not open, then the mic
 * stream on "device"; device < 0 means I/Q only, no mic. manage_stream(0, ...): close the mic
 * stream only. The I/Q stream is closed only at shutdown (manage_stream_close_all).
 */
static int manage_stream_locked(int start_stop, int device, int channels) {
    PaError err = 0;

    if (device >= 0) {
        if (channels < 1)
            channels = 1;
        if (channels > 2) {
            print_time();
            fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. Device %d. Channel Number: %d greater than 2. Setting channels to 2.\n",
                line_number++, device, channels);
            channels = 2;
        }
    }
    if (start_stop == TRUE) {
        err = iq_open_locked();
        if (err != paNoError)
            return err;
        if (device < 0) {
            inputchannels = 0;
            print_time();
            fprintf(G_fp_logfile, "[%d] manage_stream. start: I/Q only, no mic\n", line_number++);
            return 0;
        }
        if (g_mic_open) {
            print_time();
            fprintf(G_fp_logfile, "[%d] manage_stream. start: mic already open\n", line_number++);
            return 0;
        }
        return mic_open_locked(device, channels);
    }

    if (g_mic_open) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. Stopping mic stream. device: %d, channels %d\n",
            line_number++, device, channels);
        mic_close_locked();
    } else {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. manage_stream. stop: mic already stopped\n", line_number++);
    }
    return 0;
}
```

**3d. Callbacks, mic ring and TX DSP (`main.c`, lines 131 to 281).** Replace everything from the comment `/* This routine will be called by the PortAudio engine when audio is needed.` (131) through the closing `}` of `sdrAudioCallback` (281) with exactly this block. It holds the design comment, the mic ring (the Pi's code verbatim, without the resampler), `process_mic_to_iq` (the old TX DSP, unchanged), `sdrMicOnlyCallback` and `sdrIqPlayOnlyCallback`. `mic_dev` (the `/* Valid record` comment, old line 283) stays right after it.

```c
/*
 * trans 3.168 (as the Pi and Ubuntu trans 3.168): the radio's I/Q output and the mic are two
 * PortAudio streams. The I/Q output stream opens once at start and stays open. An audio or
 * mode switch closes and opens only the mic stream (none for Remote), so nothing reopens
 * the radio's USB audio device on a switch. The mic callback writes stereo frames into a
 * ring; the I/Q callback reads the ring and runs the TX DSP. Both streams run at the I/Q
 * rate (mystate.samplerate).
 */
#define MIC_RING_FRAMES 16384
static float g_mic_ring[MIC_RING_FRAMES * 2];
static volatile unsigned g_mic_w = 0;
static volatile unsigned g_mic_r = 0;
static PaStream *stream_mic = NULL; /* mic capture; "stream" is the I/Q output */
static int g_iq_open = 0;
static double g_iq_open_rate = 0.0;
static PaDeviceIndex g_iq_open_dev = paNoDevice;
static volatile int g_mic_open = 0;
static volatile int g_mic_flush = 0;

/*
 * Ring reader: the mic clock writes, the radio I/Q clock reads.
 * Prime to MIC_RING_TARGET before reading, trim the read rate by at most
 * +/-300 ppm (linear interpolation) to follow clock drift, skip back to the
 * target if too much builds up (e.g. after TUNE), re-prime on underrun.
 * Without this the ring ran empty or full every few minutes (TX audio gap).
 */
#define MIC_RING_TARGET      6144u   /* 64 ms @ 96 kHz */
#define MIC_RING_RESYNC_HIGH 13000u
#define MIC_TRIM_MAX         300e-6f
#define MIC_TRIM_GAIN        1500e-6f
#define MIC_LEVEL_ALPHA      0.005f

static int g_mic_priming = 1;
static float g_mic_level_f;
static float g_mic_step = 1.0f;
static float g_mic_frac;
static float g_mic_h0[2], g_mic_h1[2];

static void mic_ring_reset(void)
{
    g_mic_w = 0;
    g_mic_r = 0;
    g_mic_priming = 1;
    g_mic_level_f = 0.0f;
    g_mic_step = 1.0f;
    g_mic_frac = 0.0f;
    g_mic_h0[0] = g_mic_h0[1] = 0.0f;
    g_mic_h1[0] = g_mic_h1[1] = 0.0f;
    g_mic_flush = 0;
}

/* Main thread asks; the I/Q callback applies it. Does not write the reader. */
static void mic_ring_request_flush(void)
{
    g_mic_flush = 1;
}

static unsigned mic_ring_level(void)
{
    unsigned w = g_mic_w, r = g_mic_r;
    return (w + MIC_RING_FRAMES - r) % MIC_RING_FRAMES;
}

/* Once per I/Q callback: prime / resync / rate trim. */
static void mic_ring_begin_block(void)
{
    unsigned occ;
    float trim;

    if (g_mic_flush) {
        g_mic_r = g_mic_w;
        g_mic_priming = 1;
        g_mic_level_f = 0.0f;
        g_mic_step = 1.0f;
        g_mic_frac = 0.0f;
        g_mic_h0[0] = g_mic_h0[1] = 0.0f;
        g_mic_h1[0] = g_mic_h1[1] = 0.0f;
        g_mic_flush = 0;
    }
    occ = mic_ring_level();

    if (g_mic_priming && occ >= MIC_RING_TARGET) {
        g_mic_priming = 0;
        g_mic_level_f = (float)occ;
    }
    if (!g_mic_priming && occ > MIC_RING_RESYNC_HIGH) {
        g_mic_r = (g_mic_r + (occ - MIC_RING_TARGET)) % MIC_RING_FRAMES;
        occ = MIC_RING_TARGET;
        g_mic_level_f = (float)occ;
    }
    g_mic_level_f += MIC_LEVEL_ALPHA * ((float)occ - g_mic_level_f);
    trim = MIC_TRIM_GAIN * (g_mic_level_f - (float)MIC_RING_TARGET) / (float)MIC_RING_TARGET;
    if (trim > MIC_TRIM_MAX)
        trim = MIC_TRIM_MAX;
    if (trim < -MIC_TRIM_MAX)
        trim = -MIC_TRIM_MAX;
    g_mic_step = 1.0f + trim;
}

/* One stereo frame at the ring rate (x step). Silence while priming. */
static void mic_ring_next_frame(float frame[2])
{
    if (!g_mic_priming) {
        while (g_mic_frac >= 1.0f) {
            unsigned r = g_mic_r;
            g_mic_h0[0] = g_mic_h1[0];
            g_mic_h0[1] = g_mic_h1[1];
            if (r == g_mic_w) {
                g_mic_h0[0] = g_mic_h0[1] = 0.0f;
                g_mic_h1[0] = g_mic_h1[1] = 0.0f;
                g_mic_frac = 0.0f;
                g_mic_priming = 1; /* underrun: silence and re-prime */
                break;
            }
            g_mic_h1[0] = g_mic_ring[r * 2u];
            g_mic_h1[1] = g_mic_ring[r * 2u + 1u];
            g_mic_r = (r + 1u) % MIC_RING_FRAMES;
            g_mic_frac -= 1.0f;
        }
    }
    frame[0] = g_mic_h0[0] + (g_mic_h1[0] - g_mic_h0[0]) * g_mic_frac;
    frame[1] = g_mic_h0[1] + (g_mic_h1[1] - g_mic_h0[1]) * g_mic_frac;
    if (!g_mic_priming)
        g_mic_frac += g_mic_step;
}

static void mic_ring_write(const SAMPLE *stereo, unsigned long frames, int ch)
{
    unsigned long i;
    for (i = 0; i < frames; i++) {
        unsigned next = (g_mic_w + 1u) % MIC_RING_FRAMES;
        if (next == g_mic_r)
            break;
        if (ch >= 2) {
            g_mic_ring[g_mic_w * 2u] = stereo[i * 2u];
            g_mic_ring[g_mic_w * 2u + 1u] = stereo[i * 2u + 1u];
        } else {
            g_mic_ring[g_mic_w * 2u] = stereo[i];
            g_mic_ring[g_mic_w * 2u + 1u] = stereo[i];
        }
        g_mic_w = next;
    }
}

static void mic_ring_read(SAMPLE *stereo, unsigned long frames)
{
    unsigned long i;
    mic_ring_begin_block();
    for (i = 0; i < frames; i++)
        mic_ring_next_frame(&stereo[i * 2u]);
}

/* TX DSP: mic (or silence) in, I/Q out. Runs in the I/Q callback. */
static void process_mic_to_iq(const SAMPLE *in, SAMPLE *out, unsigned long framesPerBuffer, int mic_channels)
{
    int two_tone;       /* trans 3.155 */
    unsigned int i;

    inbuffer = (sp_float*) in;
    outbuffer = (sp_float*) out;
    /*
            Mux samples into complex struct array. The "custom" typedef is to avoid consistency issues
            across compilers with COMPLEX.
     */
    framesToComplex(inbuffer, incplx, outcplx, framesPerBuffer, mic_channels);
    /*
     * Local key-up gate. Unmute is immediate, but the VAC buffer still holds
     * pre-tone samples. Drop whole callbacks until the sample budget is spent.
     * Remote audio is filled above and is not gated.
     */
    if (G_tx_mic_gate_samples > 0 &&
        (G_audio_mode == DIGITAL_AUDIO || G_audio_mode == OPERATOR_AUDIO)) {
        int gate = G_tx_mic_gate_samples;
        int left = gate - (int) framesPerBuffer;
        if (left < 0)
            left = 0;
        for (i = 0; i < framesPerBuffer; i++) {
            incplx[i].real = 0.0f;
            incplx[i].imag = 0.0f;
        }
        if (G_tx_mic_gate_samples == gate)
            G_tx_mic_gate_samples = left;
    } else if (G_tx_mic_fade_samples > 0 &&
        (G_audio_mode == DIGITAL_AUDIO || G_audio_mode == OPERATOR_AUDIO)) {
        /* trans 3.153: linear fade-in over TX_MIC_FADE_MS after the gate */
        int total = (int) ((TX_MIC_FADE_MS / 1000.0f) * mystate.samplerate);
        int left = G_tx_mic_fade_samples;
        if (total < 1)
            total = 1;
        for (i = 0; i < framesPerBuffer; i++) {
            sp_float g = 1.0f;
            if (left > 0) {
                g = 1.0f - (sp_float) left / (sp_float) total;
                if (g < 0.0f) g = 0.0f;
                left--;
            }
            incplx[i].real *= g;
            incplx[i].imag *= g;
        }
        G_tx_mic_fade_samples = left;
    }
    /* trans 3.155: 2 TONE (client 0x88 = 1, USB / LSB only) replaces the mic audio here, so it
     * takes the voice path below: audio LPF, SSB modulator, drive and ALC. No speech processor. */
    two_tone = mystate.twoToneFlag && ((mystate.opmode == MODE_USB) || (mystate.opmode == MODE_LSB));
    if (two_tone) {
        twoToneAudio(incplx, (int) framesPerBuffer, G_tx_mode == TRUE);
    } else if ((mystate.opmode == MODE_AM) || (mystate.opmode == MODE_LSB) ||
        (mystate.opmode == MODE_USB) || (mystate.opmode == MODE_FM)) {
        doMicProc(incplx, framesPerBuffer);
    }
    //if ((G_tx_mode == 1) || G_QSK) {
    if (mystate.opmode != MODE_FM)
        fm_modulate_reset();   /* 3.166: FM filters start clean on the next FM block */
    if (G_mode != 'T' && G_null_count++ < MAX_NULL) {
        null_modulate(incplx); // no mode, zero out IQ stream for no output
        fastconv(incplx, outcplx, (int) framesPerBuffer);
    } else if (mystate.opmode == MODE_FM) {
        /*
         * NFM: modulate then send I/Q directly. The SSB overlap-save FIR
         * (fastconv) amplitude-modulates/phase-scrambles FM and made the
         * SA look like a carrier/SSB instead of Bessel FM.
         */
        fm_modulate(incplx);
        for (i = 0; i < framesPerBuffer; i++) {
            outcplx[i].real = incplx[i].real * mystate.txPower;
            outcplx[i].imag = incplx[i].imag * mystate.txPower;
        }
    } else {
        /**************************** AM and SSB modulators *********************************/
        /* trans 3.149: remove mic audio that would land in the opposite (image) sideband */
        if ((mystate.opmode == MODE_AM) || (mystate.opmode == MODE_LSB) || (mystate.opmode == MODE_USB))
            tx_audio_lowpass(incplx, (int) framesPerBuffer);
        if (mystate.opmode == MODE_AM) am_modulate(incplx);
        if (mystate.opmode == MODE_LSB) ssb_modulate(incplx);
        if (mystate.opmode == MODE_USB) ssb_modulate(incplx);
        if (mystate.opmode == MODE_TUNE) tune_modulate(incplx);
        if (mystate.opmode == MODE_CW) tune_modulate(incplx);
        fastconv(incplx, outcplx, (int) framesPerBuffer);
    }

    /*
            De-mux samples back into packed I-Q-I-Q-I-Q format. In case there's any question,
            Q should lead I by 90 degrees.
     */
    for (i = 0; i < framesPerBuffer; i++) {
        sp_float oi = outcplx[i].real * iMult;
        /* trans 3.150: Q turned by the per-band phase correction (Ron, Pi dcdebbc) */
        sp_float oq = (outcplx[i].imag * iqPhaseCos + outcplx[i].real * iqPhaseSin) * qMult;
        *outbuffer = oi;
        outbuffer++;
        *outbuffer = oq;
        outbuffer++;
    }
    /* cw-carrier (Pi 0991a328): steady CW carrier (not the null-modulated start) -> 96-frame ring */
    if (mystate.opmode == MODE_CW && !(G_mode != 'T' && G_null_count <= MAX_NULL))
        cw_carrier_capture((const float *)out, framesPerBuffer);
}

/* Mic capture only. The only writer of the mic ring. */
static int sdrMicOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData) {
    (void) outputBuffer;
    (void) timeInfo;
    (void) statusFlags;
    (void) userData;

    /* Remote / R-Digital: the I/Q callback pulls MSA1; do not mix the local mic. */
    if (G_audio_mode == REMOTE_AUDIO || G_audio_mode == REMOTE_DIGITAL_AUDIO)
        return paContinue;
    if (inputBuffer == NULL || framesPerBuffer > 4096u)
        return paContinue;
    mic_ring_write((const SAMPLE *) inputBuffer, framesPerBuffer, inputchannels > 0 ? inputchannels : 2);
    return paContinue;
}

/* Radio I/Q output. The mic comes from the ring (or MSA1 for Remote, or silence with no mic). */
static int sdrIqPlayOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData) {
    static SAMPLE micbuf[4096 * 2];
    static SAMPLE zero_in[4096 * 2]; /* zero-initialised: TUNE/CW still make I/Q */
    const SAMPLE *in;
    SAMPLE *out = (SAMPLE*) outputBuffer;
    int mic_channels;
    unsigned int i;
    (void) inputBuffer;
    (void) timeInfo;
    (void) statusFlags;
    (void) userData;

    if (outputBuffer == NULL)
        return paContinue;
    if (framesPerBuffer > 4096u) {
        for (i = 0; i < framesPerBuffer; i++) {
            *out++ = 0; /* left - silent */
            *out++ = 0; /* right - silent */
        }
        gNumNoInputs += 1;
        return paContinue;
    }

    G_DSP_Busy = TRUE;
    /*
     * REMOTE_AUDIO (2) / REMOTE_DIGITAL_AUDIO (3) -> MSA1 UDP mic.
     * Digital (0) uses PortAudio digi capture; Phones (1) local mic.
     */
    if ((G_audio_mode == REMOTE_AUDIO || G_audio_mode == REMOTE_DIGITAL_AUDIO) &&
        remote_mic_ready()) {
        remote_mic_fill_stereo_96k(micbuf, (unsigned) framesPerBuffer);
        in = micbuf;
        mic_channels = 2;
    } else if (g_mic_open) {
        /* Read the ring in every mode (also TUNE and CW) so it never fills up. */
        mic_ring_read(micbuf, framesPerBuffer);
        if (inputchannels == 1) {
            for (i = 0; i < framesPerBuffer; i++)
                micbuf[i] = micbuf[i * 2u]; /* mono mic: keep the left sample, as the mono stream did */
            mic_channels = 1;
        } else {
            mic_channels = 2;
        }
        in = micbuf;
    } else {
        in = zero_in;
        mic_channels = 1;
    }
    process_mic_to_iq(in, out, framesPerBuffer, mic_channels);
    G_DSP_Busy = FALSE;
    return paContinue;
}
```

**3e. Prototype (`main.c`, lines 89 to 93).** Replace the five-line `sdrAudioCallback` prototype (`static int sdrAudioCallback(const void *inputBuffer, void *outputBuffer,` through `void *userData);`) with exactly this:

```c
static int sdrMicOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData);
static int sdrIqPlayOnlyCallback(const void *inputBuffer, void *outputBuffer,
        unsigned long framesPerBuffer,
        const PaStreamCallbackTimeInfo* timeInfo,
        PaStreamCallbackFlags statusFlags,
        void *userData);
```

**3f. `udp_thread.c` (CRLF; keep CRLF).** In `CMD_SET_AUDIO_DEVICE`, three edits, in this order from the bottom up:

1. Remote case (`case REMOTE_AUDIO:` / `case REMOTE_DIGITAL_AUDIO:`). Three changes inside this case, and nothing else in it:
   - Replace the comment line `/* I/Q + MSA1. No local mic → output-only. The callback fills from UDP. */` with `/* I/Q + MSA1. Remote opens no mic: the I/Q stream stays open and the callback fills from UDP. */`.
   - Delete the two lines `int ch = 0;` and `int dev = mic_dev(G_input_devices, G_input_device_index, &ch);`.
   - Keep `G_audio_mode = t_opcode_data;` and `remote_mic_reset_stream();` as they are. Replace the two lines `stream_status = manage_stream(0, dev, ch);` and `stream_status = manage_stream(1, dev, ch);` that follow them with:

```c
                stream_status = manage_stream(0, 0, 2);   /* stop only: closes the mic stream, ignores the device */
                stream_status = manage_stream(1, -1, 2);  /* I/Q stays open, no mic */
```

   The `print_time();` and the log `fprintf` after them stay as they are.

2. Operator case (`case OPERATOR:`). Right after the line `stream_status = manage_stream(1, dev, ch);` and before `break;` insert:

```c
                if (stream_status != 0) {
                    print_time();
                    fprintf(G_fp_logfile,
                        "[%d] UDP Thread. CMD_SET_AUDIO_DEVICE OPERATOR operator mic open FAILED (status %d); I/Q keeps running, no mic\n",
                        line_number++, stream_status);
                }
```

3. Digital case (`case DIGITAL:`). Right after the line `stream_status = manage_stream(1, dev, ch);` and before the `print_time();` that follows it insert:

```c
                if (stream_status != 0) {
                    print_time();
                    fprintf(G_fp_logfile,
                        "[%d] UDP Thread. CMD_SET_AUDIO_DEVICE DIGITAL digital mic open FAILED (status %d); I/Q keeps running, no mic\n",
                        line_number++, stream_status);
                }
```

**3g. Version (`SDRcore-trans/sources/extern.h` line 37).** Replace the whole `#define VERSION_MINOR 163 ...` line with exactly this one line. Change nothing else.

```c
#define VERSION_MINOR 168   /* 3.168 (2026-12-12): the I/Q output stream opens once at start and stays open; an audio or mode switch closes and opens only the mic stream (none for Remote), so nothing reopens the radio's USB audio device on a switch. Mic open failures are logged with the device name. Same design as Pi and Ubuntu trans 3.168. 3.163 (2026-12-11): server data folder %LocalAppData%\MSCC-AV\server (MSCC-AV rename). 3.162 (2026-11-30): Pi catch-up — FM/CTCSS, cal files written once (5 s, skip unchanged), QRO cal record 0xF8, remote mic BUFFER_MS, stored CW carrier (off unless CW_CARRIER=1), MSCC-VERSION tag. 3.161 (2026-11-29): servers create the logs folder before opening the log file.  */
```

## Step 4 -- Static audit (read-only)

1. `git diff --stat -- source/servers-windows` shows exactly the five files. Expected sizes (the prototype's; each within about 10 lines): recv `main.c` +385 / -120, recv `extern.h` 1 / 1, trans `main.c` +433 / -179, trans `udp_thread.c` +15 / -5, trans `extern.h` 1 / 1. A very different number means a wrong paste: STOP.
2. `git diff --numstat` on `udp_thread.c` and the `.c` files shows no whole-file rewrite (a CRLF/LF change would show every line changed).
3. Counts of lines that contain the text (`Select-String -SimpleMatch -Pattern '<text>' <file> | Measure-Object`), from the prototype:
   - recv `main.c`: `Sleep(80)` 0, `I/Q OPEN OK` 1, `PLAY OPEN OK` 1, `Pa_OpenStream(` 2, `Pa_CloseStream(` 4, `manage_stream_close_all(` 2, `retry` 0, `fallback` 0.
   - trans `main.c`: `Sleep(80)` 0, `I/Q OPEN OK` 1, `MIC OPEN OK` 1, `Pa_OpenStream(` 2, `Pa_CloseStream(` 4, `manage_stream_close_all(` 2, `retry` 0, `fallback` 0.
4. The trans Remote case no longer calls `mic_dev` (`Select-String -SimpleMatch 'mic_dev(' udp_thread.c` shows the DIGITAL and OPERATOR calls only). The old fallback `manage_stream(1, -1, 2)` after a failed Digital mic open is gone (it exists only in the Remote case, where it means "I/Q only, no mic").
5. Read the diff of both `main.c` files once, top to bottom, against the "What this is" design. Record any difference from the Pi's `df5b62b` in the report in plain words.

## Step 5 -- Build

Run the same two commands as step 1.5. Expected: 0 errors, the warning count of each build **not above the baseline of step 1.5** (the prototype gave the same count as the unedited tree). If a count is higher, list every new warning from `main.c` or `udp_thread.c` (`Select-String 'main.c|udp_thread.c'` on the log) and STOP. Do not rebuild `ms-sdr-MKII`. Then check the exes statically (do not run them):

- `findstr /C:"MSCC-VERSION sdrcore-recv 3.161" source\servers-windows\output\mscc-recv.exe` finds the tag. `findstr /C:"MSCC-VERSION sdrcore-trans 3.168" source\servers-windows\output\Mscc-trans.exe` finds the tag. `findstr /C:"MSCC-VERSION ms-sdr 3.221" source\servers-windows\output\ms-sdr-MKII.exe` finds the unchanged tag.
- `findstr /C:"MSCC-AV/server"` finds a match in `mscc-recv.exe` and in `Mscc-trans.exe` (the data folder name from cmd-135 is still in).
- `findstr /C:"I/Q OPEN OK"` finds a match in both new exes, `findstr /C:"PLAY OPEN OK"` in `mscc-recv.exe`, `findstr /C:"MIC OPEN OK"` in `Mscc-trans.exe`.
- Record the size, last-write time and SHA256 of both new exes. The last-write times are used in step 6.

## Step 6 -- Version record

Edit `source/client/kit-versions.md`, the `windows-servers=` line only, to (use the real last-write times of step 5, format `yyyy-MM-dd HH:mm:ss`; `ms-sdr-MKII.exe` keeps its 2026-12-11 16:18:37):

```
windows-servers=no VERSIONINFO; source/servers-windows/output/; ms-sdr 3.221; ms-sdr-MKII.exe 2026-12-11 16:18:37; mscc-recv.exe <recv time>; Mscc-trans.exe <trans time>; recv 3.161, trans 3.168
```

Do not change `kit=`, `gui=`, the `ubuntu-servers=` or `pi-servers=` lines, `CLAUDE.md`, `AGENTS.md`, `README.md` or `MSCC-WHERE-THINGS-LIVE.md` (they name only the ms-sdr number, which does not change). If the `kit-versions.md` line is not exactly the 2026-12-11 text quoted in "What was read" (`windows-servers=no VERSIONINFO; ... recv 3.159, trans 3.163`), STOP.

## Step 7 -- Commit the code (before publish and deploy)

`git add -- source/servers-windows/SDRcore-recv/sources/main.c source/servers-windows/SDRcore-recv/sources/extern.h source/servers-windows/SDRcore-trans/sources/main.c source/servers-windows/SDRcore-trans/sources/udp_thread.c source/servers-windows/SDRcore-trans/sources/extern.h source/client/kit-versions.md`, then `git commit -m "cmd-146: keep I/Q streams open across audio switches (Windows recv 3.161, trans 3.168)"`. No push. Record the hash. `git status --short` afterwards lists only the two `Avalonia.aip` lines.

## Step 8 -- Publish the client

From `source\client` (`cd` there):

```powershell
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

Record the exit code and the last lines of its output. Expected exit 0. STOP on an error. Check `Get-Process` again as in step 0.6 (nothing running) before step 9. `git status --short` afterwards still lists only the two `Avalonia.aip` lines (STOP if a tracked file changed; the script's output folders are git-ignored).

## Step 9 -- Deploy to `C:\mscc-av`

From `source\client`:

```powershell
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

Do not use `-AllowPreRenameServers`. Expected: exit 0 and the two known `Avalonia.aip` warnings of cmd-136. Any other warning: list it in the report. Then verify:

- For each of `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`: `Get-FileHash -Algorithm SHA256 C:\mscc-av\<exe>` equals the hash of `source\servers-windows\output\<exe>`. The recv and trans hashes equal the new hashes of step 5. The `ms-sdr-MKII.exe` hash equals the one recorded in step 0.7 (unchanged).
- `findstr /C:"MSCC-VERSION sdrcore-recv 3.161" C:\mscc-av\mscc-recv.exe` and `findstr /C:"MSCC-VERSION sdrcore-trans 3.168" C:\mscc-av\Mscc-trans.exe` and `findstr /C:"MSCC-VERSION ms-sdr 3.221" C:\mscc-av\ms-sdr-MKII.exe` each find the tag.
- Record size and last-write time of the three exes in `C:\mscc-av`.
- Nothing was started: `Get-Process` as in step 0.6 prints nothing.

## Step 10 -- Report and commit

1. Write `.mscc-coord/cmd-146-report.md` with:
   - the pre-check (step 0): the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, `git log --oneline -5`, the `git status --short` output, the versions before, and the step 0.7 sizes, times and hashes
   - the step 1 line-anchor results and the baseline build counts (errors, warnings) for recv and trans
   - the `git diff --stat` of the code commit and the code commit hash
   - for each of recv and trans: a short plain description, in your own words, of what the new `iq_open_locked`, the audio open and close functions and the ring do, the exact new log lines, and any difference from the Pi's `df5b62b` (at least: the Windows port has no resampler, both streams run at the I/Q rate under MME)
   - the build result: warning counts against the baseline and any new warning, the `MSCC-VERSION` strings, the `findstr` checks of step 5, size, time and SHA256 of both new exes
   - the static audit results (step 4)
   - the `kit-versions.md` line as committed
   - the publish and deploy exit codes, the warnings of the deploy, the step 9 hash and version checks, and the size and time of the three exes in `C:\mscc-av`
   - the open items: the freeze has not been reproduced on Windows (the Linux collision was ALSA); the first test of the port on Windows hardware is Stew's NEW-HP run below; the Windows servers now run two MME streams at 96000 Hz with a 64 ms ring (about 64 ms more latency on the playback and on the mic path, the same as the Pi); the kit number, the kit docs and the installer compile are Stew's at release; the Ubuntu and Pi lines of `kit-versions.md` are not touched by this order
   - confirmation: no server or MSCC exe was run on Shack, no Connect, no pull, no merge, no rebase, no push, no `gh`, no exe or dll committed, only the six named files edited, `ms-sdr` not rebuilt, `.vcxproj` and `.sln` untouched, the client source untouched, `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` untouched, the real `%LocalAppData%` untouched, `C:\mscc-av` written only by the deploy script, no new protocol command, no retry or fallback added, `mscc-station` untouched
   - the Stew test checklist below, copied as written
2. `git add -- .mscc-coord/cmd-146-report.md`, `git commit -m "cmd-146: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-146-report.md`.
3. **If you stopped:** write the stop report to `.mscc-coord/cmd-146-stop-report.md` (what failed, the exact output, which steps are done, `git status --short`, and whether `C:\mscc-av` was changed) and commit only that file with `git add -- .mscc-coord/cmd-146-stop-report.md` and `git commit -m "cmd-146: stop report"`. Reply in chat with only the commit hash and path.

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
