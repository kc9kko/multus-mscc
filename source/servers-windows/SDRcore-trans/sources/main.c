/********************** SDRdemo *************************
 *	SDR Demo using Multus SDR LLC Hardware				*
 *	SDRcore engine inclusions provided under license	*
 *	from James L Barber, AKA Silicon Pixels, Spokane	*
 *	Radio et al											*
 *********************************************************/
#ifndef RON   /* the Pi Makefile already passes -DRON */
#define RON
#endif
#include "extern.h"
#include "remote_mic.h"
#include "cw_carrier.h"
//#include "sdrcoretx.h"
//#include "dsputils.h"
//#include "commands.h"


#define PA_SAMPLE_TYPE      paFloat32
#define NO_INPUT_DEVICE 100
#define MAX_NULL 38
typedef float SAMPLE;
int modeChanged = FALSE;
int inputchannels = 0;
int myAudioAPItype = 0;
sp_float *inbuffer, *outbuffer;
sp_float wold = 0;
sp_cplx incplx[4097];
sp_cplx outcplx[4096];
float volumeLevel = -0.0f; //Start with the volume muted.

char G_l_path[MAX_PATH] = { 0 };

state mystate;
PaStream *stream;
alc_state alcstate;
micproc_state micstate;

const PaDeviceInfo* lpInfo;
PaStreamParameters inputParameters, outputParameters;

#ifdef RON
#define MAX_INPUT_DEVICES 50
//For the UDP_Thread
pthread_t p_UDP_thread;
int UDP_thread_rc;

//For the flusher Thread
pthread_t p_Flusher_thread;
int Flusher_thread_rc;

int G_all_threads_run = 0;
uint8_t G_network_initialized = 0;

pthread_t p_Overdriven_thread;
int Overdriven_thread_rc;


pthread_t p_ALC_Meter_thread;
int ALC_Meter_thread_rc;

pthread_t p_Drive_thread;
pthread_t p_CW_Carrier_thread;   /* cw-carrier (Pi 0991a328) */
int Drive_thread_rc;

FILE *G_fp_logfile;
int line_number = 0;
int G_input_device_index = NO_INPUT_DEVICE;
int G_digital_input_device_index = NO_INPUT_DEVICE;
struct input_devices G_input_devices[MAX_INPUT_DEVICES];
struct input_devices G_digital_input_devices[MAX_INPUT_DEVICES];

sp_float G_mic_volume = 0.5f;
uint16_t G_VU_value = 0;
sp_float G_peak = 0.0f;
sp_float iMult = 1.0f;
sp_float qMult = 1.0f;
sp_float iqPhaseSin = 0.0f;   /* trans 3.150: TX I/Q phase correction, 0 deg = no change */
sp_float iqPhaseCos = 1.0f;
uint8_t G_DSP_Busy = FALSE;
int G_null_count = 0;
volatile int G_tx_mic_gate_samples = 0;
volatile int G_tx_mic_fade_samples = 0;   /* trans 3.153: fade-in after the gate */
uint8_t transmit = TRUE;
#endif

/****** NOTE: Declared external in other modules and used as a global ******/
state mystate;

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

static int gNumNoInputs = 0;

/*
 * trans 3.149: TX audio low-pass before the AM/SSB modulator.
 * ssb_modulate() mixes the mic audio to the 12 kHz IF as double sideband and the IF filter
 * then keeps one side. The side that becomes the RF image comes from mic audio at
 * 12 kHz + IF offset: about 21-24 kHz for LSB (IF 9.3-11.9 kHz) and 24-27 kHz for USB.
 * Nothing removed that audio, and a 48 kHz mic resampled to 96 kHz has hiss up to ~23.5 kHz,
 * so LSB showed an image almost as strong as the signal (40 m, 10-30). 8th-order Butterworth
 * low-pass, fc 6 kHz at fs 96 kHz: -0.9 dB at 5.5 kHz, -100 dB at 21.3 kHz. Simulated image
 * rejection without/with: LSB 1.3 / 105 dB, USB 11 / 126 dB.
 */
static const double tx_lpf_sos[4][5] = {    /* b0 b1 b2 a1 a2, fs = 96 kHz */
    { 8.881993221155e-07, 1.776398644231e-06, 8.881993221155e-07, -1.343502062906e+00, 4.541961539664e-01 },
    { 1.0, 2.0, 1.0, -1.401739933120e+00, 5.172323704475e-01 },
    { 1.0, 2.0, 1.0, -1.523789873410e+00, 6.493382738637e-01 },
    { 1.0, 2.0, 1.0, -1.719392914169e+00, 8.610574795347e-01 },
};
static double tx_lpf_z[4][2];

static void tx_audio_lowpass(sp_cplx *samps, int n) {
    int k, s;
    for (k = 0; k < n; k++) {
        double x = samps[k].real;
        for (s = 0; s < 4; s++) {   /* direct form II transposed */
            const double *c = tx_lpf_sos[s];
            double y = c[0] * x + tx_lpf_z[s][0];
            tx_lpf_z[s][0] = c[1] * x - c[3] * y + tx_lpf_z[s][1];
            tx_lpf_z[s][1] = c[2] * x - c[4] * y;
            x = y;
        }
        samps[k].real = (sp_float) x;
        samps[k].imag = (sp_float) x;   /* framesToComplex() feeds the same audio to both */
    }
}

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

/* Valid record → PortAudio device, else -1 (output-only I/Q). */
int mic_dev(const struct input_devices *t, int idx, int *ch) {
    if (idx < 0 || idx >= MAX_INPUT_DEVICES || t[idx].num_channels < 1) {
        *ch = 0;
        return -1;
    }
    *ch = t[idx].num_channels;
    return t[idx].device_index;
}

/* cw-carrier (Pi 0991a328): the null-modulated flush after transmit (MAX_NULL callbacks) is done.
 * The stream runs until then, so the flush stays after transmit and the next transmit
 * doesn't start with it. */
int trans_null_flush_done(void) {
    return (G_mode == 'T') || (G_null_count > MAX_NULL);
}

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

/* Create %LocalAppData%\MSCC-AV, then ...\server. Once per process. */
static void Ensure_config_dir(void) {

    static int done = 0;
    char parent[MAX_PATH];
    size_t len;
    size_t cut;
    const char suffix[] = "/server";

    if (done)
        return;

    len = strlen(G_l_path);
    cut = sizeof(suffix) - 1;
    if (len <= cut || (len - cut) >= sizeof(parent))
        return;
    if (strcmp(G_l_path + (len - cut), suffix) != 0)
        return;

    memcpy(parent, G_l_path, len - cut);
    parent[len - cut] = '\0';

    done = 1;
    if (CreateDirectoryA(parent, NULL) == 0 && GetLastError() != ERROR_ALREADY_EXISTS)
        return;
    if (CreateDirectoryA(G_l_path, NULL) == 0 && GetLastError() != ERROR_ALREADY_EXISTS)
        return;
}

char* My_getenv(char* myenv) {

    //FILE* Multus_ini;
    WCHAR path[MAX_PATH] = { 0 };
    PWSTR lpPath = path;
    int lenght = 0;

    memset(G_l_path, 0, sizeof(G_l_path));
    //printf("My_getenv \n");
    HRESULT hr = SHGetKnownFolderPath(&FOLDERID_LocalAppData, 0, NULL, &lpPath);
    //fprintf("get_serial_number -> Get folder path \n");
    if (SUCCEEDED(hr)) {
        WideCharToMultiByte(CP_ACP, WC_COMPOSITECHECK, lpPath, -1, G_l_path, sizeof(G_l_path), NULL, NULL);
        strcat(G_l_path, "/MSCC-AV/server");
        //printf("getenv: %s\n", G_l_path);
    }
    //$HOME = G_l_path;
    Ensure_config_dir();
    return G_l_path;
}

/************************************* MAIN *********************************************/
/* 2026-11-19 (Pi fb60810e): version tag for mscc status, which reads it from the file.
 * Same text in the log. */
#define MSCC_VSTR_(x) #x
#define MSCC_VSTR(x) MSCC_VSTR_(x)
static const char mscc_version_tag[] =
    "MSCC-VERSION sdrcore-trans " MSCC_VSTR(VERSION_MAJOR) "." MSCC_VSTR(VERSION_MINOR);

int main(int argc, char **argv) {

    PaError err;
    int key = 0;
    float temp;
    int status;
    long t = 0;
    int log_status;
    int sound_ini_status = 0;
    int power_ini_status = 0;
    int ini_status = 0;
    int j = 0;
    /************ DSP parameters *****************/
    mystate.overdriven = 0; // TX overdriven flag
    mystate.nfft = 2048; // # of FFT bins
    mystate.filtertaps = 1000; // # of taps in IF filterl
    mystate.samplerate = SAMPLERATE;
    mystate.frames = mystate.nfft - mystate.filtertaps; // frames per buffer
    mystate.opmode = MODE_LSB;
    mystate.txPower = 1.0f; // TX power 0-1.0 = 0-100%
    mystate.lo1_freq = 12000.0f; // MUST be set before setFilterOffsets() is called
    setFilterOffsets(75.0f, 2700.0f); // Set default TX filter parms
    mystate.iqReversed = TRUE; // Yes Virginia, we're reversed...
    mystate.amCarrier = 0.25f; // Starting value for AM carrier
    temp = 0.0f;

    //************** SET # OF CHANNELS TO USE ON TX HERE **************//
    inputchannels = 1;

    /******* Init DSP ******/
    initDSP(TRUE); // 1st-time startup

    log_status = Open_log_file();
    if (log_status) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. SDRcore Log file opened\n", line_number++);
    } else {
        MessageBox(NULL, L"Log file open failed. SDRcore-trans is terminating", L"SDRcore-recv", MB_OK);
        G_all_threads_run = 0;
        exit(1);
    }
    G_all_threads_run = 1;
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread - sdrcore-trans. starting. Compile Date %s, Compile Time %s (digital line 2.5, mic 1.3, USB=TUNE, remote lerp, alc dB, I/Q stream kept open across audio switches)\n", line_number++,
            COMPILE_DATE, COMPILE_TIME);
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread - %s\n", line_number++, mscc_version_tag);

    power_ini_status = check_for_power_ini_file();
    if (power_ini_status == 1) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. power.ini file exists\n", line_number++);
    } else {
        //Power.ini does not exist. create it.
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. power.ini file does not exist. File will be created\n", line_number++);
        build_power_levels();
        Update_Proficio_User_Power_ini();
    }
       
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread.  Starting UDP Thread\n", line_number++);
    UDP_thread_rc = pthread_create(&p_UDP_thread, NULL, UDP_Thread, (void *) t);
    if (UDP_thread_rc) {
        print_time();
        fprintf(G_fp_logfile, "[%d} Main Thread. Start up of UDP thread failed, return code from pthread_create() is %d\n", line_number++, UDP_thread_rc);
    }
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread. SDRcore Starting Flusher Thread\n", line_number++);
    Flusher_thread_rc = pthread_create(&p_Flusher_thread, NULL, Flusher_thread, (void *) t);
    if (Flusher_thread_rc) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. Start up of Flusher thread failed, return code from pthread_create() is %d\n", line_number++, Flusher_thread_rc);
    }
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread. SDRcore Starting Overdriven Thread\n", line_number++);
    Overdriven_thread_rc = pthread_create(&p_Overdriven_thread, NULL, Overdriven_thread, (void *) t);
    if (Overdriven_thread_rc) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. Start up of Overdriven thread failed, return code from pthread_create() is %d\n", line_number++, Flusher_thread_rc);
    }
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread. SDRcore Starting VU Thread\n", line_number++);
    ALC_Meter_thread_rc = pthread_create(&p_ALC_Meter_thread, NULL, ALC_Meter_thread, (void *) t);
    if (ALC_Meter_thread_rc) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. Start up of VU thread failed, return code from pthread_create() is %d\n", line_number++, Flusher_thread_rc);
    }
    print_time();
    fprintf(G_fp_logfile, "[%d] Main Thread. SDRcore Starting Drive_Manager Thread\n", line_number++);
    /* cw-carrier (Pi 0991a328): idle until ms-sdr sends CMD_SET_CW_CARRIER 1 */
    if (pthread_create(&p_CW_Carrier_thread, NULL, CW_Carrier_thread, NULL) != 0) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. Start up of CW_Carrier thread failed\n", line_number++);
    }
    Drive_thread_rc = pthread_create(&p_Drive_thread, NULL, Drive_Manager, (void *) t);
    if (Drive_thread_rc) {
        print_time();
        fprintf(G_fp_logfile, "[%d] Main Thread. Start up of Drive_Manager thread failed, return code from pthread_create() is %d\n", line_number++, Flusher_thread_rc);
    }
    
    Get_Operator_Sound_Device();
    Get_Digital_Sound_Device();

    /******************************************************************/
    err = Pa_Initialize();
    if (err != paNoError) return -1; //goto error;

    // Get # of host API's supported on THIS machine at THIS time.
    const PaHostApiInfo* lpApiInfo;
    PaHostApiIndex hostApiCount;
    int apiTypeMME = 9999;
    int apiTypeDSOUND = 9999;
    int apiTypeWDMKS = 9999;
    int apiTypeWASAPI = 9999;
    int apiTypeASIO = 9999;
    int apiTypeALSA = 9999;

    hostApiCount = Pa_GetHostApiCount();

    for (j = 0; j < hostApiCount; j++) {
        lpApiInfo = Pa_GetHostApiInfo(j);
        if (!strncmp("MME", lpApiInfo->name, 3)) {
            apiTypeMME = j;
        }
    }

    /***** Set audio API type here. Eventually this should be abstracted to a choice on the GUI *****/
    //myAudioAPItype = apiTypeALSA;

    PaDeviceIndex devCount = Pa_GetDeviceCount();

    PaDeviceIndex recordDevice = 0;
    PaDeviceIndex playDevice = 0;

    // Get device count, go through devices looking for desired output device
    for (int j = 0; j < devCount; j++) {
        lpInfo = Pa_GetDeviceInfo((PaDeviceIndex) j);
        if (lpInfo->hostApi == apiTypeMME) {
            //print_time();
            //fprintf(G_fp_logfile, "[%d] main. Pa_GetDeviceInfo. j: %d, name: %s, channels: %d\n",
            //    line_number++, j, lpInfo->name, lpInfo->maxInputChannels);
            build_input_devices((PaDeviceIndex)j);
            build_digital_input_devices((PaDeviceIndex)j);
        }
        if (strstr(lpInfo->name, "Multus")) {
            if (lpInfo->maxOutputChannels >= 2) {
                if (lpInfo->hostApi == apiTypeMME) {
                    print_time();
                    fprintf(G_fp_logfile, "[%d] main. Proficio found: %s\n", line_number++, lpInfo->name);
                    playDevice = (PaDeviceIndex) j;
#ifndef RON

                    break;
#endif
                }
            }
        }
    }

    if (playDevice == 0) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. Mark II NOT FOUND (0).\n", line_number++);
        fflush(G_fp_logfile);
        Core_Send_Message("TRANSCEIVER I/Q AUDIO DEVICE NOT FOUND\nIS THE TRANSCEIVER ON?", 1);   /* trans 3.158 (as Pi) */
        MessageBoxA(NULL, "THE TRANSCEIVER I/Q AUDIO DEVICE HAS NOT BEEN FOUND \
							\r\nIs the Transceiver Powered ON? \
							\r\nHas the Transceiver been power cycled? \
							\r\nCheck the USB Connection \
							\r\nThen restart MSCC \r\n",
        					"SDRcore-trans", MB_OK | MB_ICONEXCLAMATION);
        goto error;
    }

    inputParameters.device = Pa_GetDefaultInputDevice(); /* default input device */
    if (inputParameters.device == paNoDevice) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. NO DEFAULT MICROPHONE DEVICE FOUND.\n", line_number++);
    }

    inputParameters.channelCount = inputchannels;
    inputParameters.sampleFormat = PA_SAMPLE_TYPE;
    inputParameters.suggestedLatency = 0.025f; // Pa_GetDeviceInfo(inputParameters.device)->defaultLowInputLatency;
    inputParameters.hostApiSpecificStreamInfo = NULL;

    outputParameters.device = playDevice;
    if (outputParameters.device == paNoDevice) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. Proficio Not found (2).\n", line_number++);
        MessageBoxA(NULL, "NO DEFAULT MICROPHONE DEVICE FOUND \r\n",
        					"SDRcore-trans", MB_OK | MB_ICONEXCLAMATION);
        goto error;
    }
    outputParameters.channelCount = 2;
    outputParameters.sampleFormat = PA_SAMPLE_TYPE;
    outputParameters.suggestedLatency = 0.025f; // Pa_GetDeviceInfo(outputParameters.device)->defaultLowOutputLatency;
    outputParameters.hostApiSpecificStreamInfo = NULL;

    /* trans 3.158 (as Pi): a missing digital mic falls back to the operator mic (mic_dev in
     * udp_thread.c); say so once. */
    if (G_digital_input_device_index == NO_INPUT_DEVICE && G_input_device_index != NO_INPUT_DEVICE) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. Digital mic not found - digital modes use the operator mic\n", line_number++);
        Core_Send_Message("DIGITAL MIC NOT FOUND (digital-microphone.ini)\nDIGITAL MODES WILL USE THE OPERATOR MIC", 0);
    }
    //Initialize the output devices structure
    //Now Start the audio stream
    if (G_input_device_index == NO_INPUT_DEVICE) {
        print_time();
        fprintf(G_fp_logfile, "[%d] main. No operator mic set: TX voice off\n", line_number++);
        Core_Send_Message("OPERATOR MIC NOT FOUND (operator-microphone.ini)\nVOICE TX WITH THE LOCAL MIC WILL NOT WORK", 0);   /* trans 3.158 (as Pi) */
        status = manage_stream(1, -1, 0);
        if (status) {
            err = status;
            goto error;
        }
    } else {
        int mic_ch = 0;
        int mic = mic_dev(G_input_devices, G_input_device_index, &mic_ch);
        status = manage_stream(0, mic, mic_ch);
        status = manage_stream(1, mic, mic_ch);
        if (status) {
            print_time();
            fprintf(G_fp_logfile,
                "[%d] main. operator mic open failed (%d) — OUTPUT-ONLY I/Q (no mic)\n",
                line_number++, status);
            Core_Send_Message("OPERATOR MIC FAILED TO OPEN\nVOICE TX WITH THE LOCAL MIC WILL NOT WORK", 0);   /* trans 3.158 (as Pi) */
            status = manage_stream(1, -1, 0);
            if (status) {
                err = status;
                goto error;
            }
        }
    }
    /* A missing power_cal.ini stays missing. ms-sdr writes factory/power/<line>/
     * and the network INITIALIZE reloads it. Init_Power_All uses the built-in
     * table only until that reload. */
    Init_Power_All();
    remote_mic_init();
    while (G_all_threads_run) {
        Sleep(100);
    }
    remote_mic_shutdown();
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
    Sleep(100);
    Pa_Terminate();
    exit(0);

error:
    /* trans 3.158 (as Pi): fatal audio init. Log, tell the client (pop-up via ms-sdr), exit 1. */
    G_all_threads_run = 0;
    if (G_fp_logfile != NULL) {
        print_time();
        fprintf(G_fp_logfile, "[%d] An error occured while using the portaudio stream\n", line_number++);
        print_time();
        fprintf(G_fp_logfile, "[%d] Error number: %d\n", line_number++, err);
        print_time();
        fprintf(G_fp_logfile, "[%d] Error message: %s\n", line_number++,
            err != paNoError ? Pa_GetErrorText(err) : "(no PortAudio error - missing device)");
        print_time();
        fprintf(G_fp_logfile, "[%d] sdrcore-trans terminating (audio init failed)\n", line_number++);
        fflush(G_fp_logfile);
    }
    Core_Send_Message("AUDIO START FAILED, STOPPING\nSEE sdrcore-trans.log (MSCC-AV server folder)", 1);
    MessageBoxA(NULL, "SDRcore-trans initialization FAILED.  Send logs to Multus SDR, LLC", "SDRcore-trans",
        MB_OK | MB_ICONEXCLAMATION);
    remote_mic_shutdown();
    Pa_Terminate();
    exit(1);
}

