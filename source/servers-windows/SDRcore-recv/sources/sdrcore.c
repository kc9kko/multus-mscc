/**************** CORE DSP FOR HF SDR RECEIVER **************
 *               (1992 - 2018)  James L Barber				*
 *************************************************************/
#include "extern.h"
/*#include <stdlib.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <math.h>
#include "sdrcore.h"
#include "filter.h"
#include "dsputils.h"
#include "wsfirgen.h"
#include "blanker.h"*/

static int i, j;
static float tempflt;
static float gainmult = 1.0f;
static float windowtaps[8192];
static sp_cplx cptmp;
static sp_cplx input_save[2048]; //allocate for max # of filter taps
static int ifShiftSamps = 0.0f;
static int firstentry = 0;
static sp_float hfilt[32768];
static sp_cplx filt[32768];
static sp_cplx samp[32768];
/* NFM discriminator + de-emphasis (~750 µs US amateur) + DC block */
/* S-meter: average power of each block, smoothed in dB (fast rise, slow fall) */
#define METER_RISE_ALPHA 0.5f   // share of an upward step taken per block (about 2 blocks)
#define METER_FALL_SEC   0.3f   // fall time constant, seconds
#define METER_MIN_POWER  1.0e-20f // floor, avoids log10(0) on an all-zero block
static sp_float meter_db = 0.0f;
static int meter_started = 0;
static sp_float fm_prev_i = 0.0f;
static sp_float fm_prev_q = 0.0f;
static sp_float fm_deemp = 0.0f;
static sp_float fm_dc_x1 = 0.0f;
static sp_float fm_dc_y1 = 0.0f;
static int fm_demod_inited = 0;

/*
 * recv 3.159 (2026-11-29, Ron, Pi 884e1219): FM receive audio after the discriminator + de-emphasis:
 * 300 Hz high-pass (repeater CTCSS tone out) and 3 kHz low-pass, 4th order (hiss above speech out),
 * plus a noise squelch. The squelch measures the discriminator output above 5 kHz (only noise
 * lives there: FM voice stops at 3 kHz) and is amplitude independent, so fixed levels work:
 * noise alone reads ~0.33, a station 6 dB over the noise ~0.11 (simulated). Opens below 0.15,
 * closes above 0.20 after a 150 ms hang; 5 ms fade. mscc.ini FM_SQUELCH=0; turns it off.
 */
typedef struct { double b0, b1, b2, a1, a2; double x1, x2, y1, y2; } fm_rx_bq;
static fm_rx_bq fm_rx_hp300, fm_rx_lp3k_a, fm_rx_lp3k_b, fm_sq_hp5k;
static double fm_sq_np = 0.0, fm_sq_gain = 0.0;
static int fm_sq_open = 0, fm_sq_hang = 0, fm_sq_log_count = 0;
int G_fm_squelch_enabled = 1;
#define FM_SQ_OPEN   0.15
#define FM_SQ_CLOSE  0.20
#define FM_SQ_HANG_S 0.150
#define FM_SQ_AVG_S  0.010
#define FM_SQ_FADE_S 0.005

static double fm_rx_bq_run(fm_rx_bq *f, double x)
{
        double y = f->b0 * x + f->b1 * f->x1 + f->b2 * f->x2 - f->a1 * f->y1 - f->a2 * f->y2;
        f->x2 = f->x1; f->x1 = x;
        f->y2 = f->y1; f->y1 = y;
        return y;
}

static void fm_rx_bq_pass(fm_rx_bq *f, int high, double fc, double q, double fs)
{
        double w = TPI * fc / fs, cw = cos(w), al = sin(w) / (2.0 * q), a0 = 1.0 + al;
        fm_rx_bq z;
        memset(&z, 0, sizeof(z));
        *f = z;
        if (high) {
                f->b0 = (1.0 + cw) / 2.0 / a0; f->b1 = -(1.0 + cw) / a0; f->b2 = f->b0;
        } else {
                f->b0 = (1.0 - cw) / 2.0 / a0; f->b1 = (1.0 - cw) / a0;  f->b2 = f->b0;
        }
        f->a1 = -2.0 * cw / a0; f->a2 = (1.0 - al) / a0;
}

static void fm_rx_filters_init(double fs)
{
        fm_rx_bq_pass(&fm_rx_hp300, 1, 300.0, 0.70710678, fs);
        fm_rx_bq_pass(&fm_rx_lp3k_a, 0, 3000.0, 0.54119610, fs);
        fm_rx_bq_pass(&fm_rx_lp3k_b, 0, 3000.0, 1.30656296, fs);
        fm_rx_bq_pass(&fm_sq_hp5k, 1, 5000.0, 0.70710678, fs);
        fm_sq_np = FM_SQ_CLOSE * FM_SQ_CLOSE * 2.0;   /* start closed */
        fm_sq_open = 0; fm_sq_hang = 0; fm_sq_gain = 0.0; fm_sq_log_count = 0;
}

/* mscc.ini FM_SQUELCH=0; = squelch off (default on). Read once at start-up (main.c).
 * Windows path is My_getenv("HOME")/mscc.ini (the server settings folder), not the Pi ~/.local/mscc. */
void fm_squelch_read_ini(void)
{
        char path[PATH_MAX];
        char line[256];
        const char *home = My_getenv("HOME");
        FILE *fp;
        if (!home || !home[0])
                return;
        snprintf(path, sizeof(path), "%s/mscc.ini", home);
        fp = fopen(path, "r");
        if (fp) {
                while (fgets(line, sizeof(line), fp)) {
                        if (strncmp(line, "FM_SQUELCH=", 11) == 0)
                                G_fm_squelch_enabled = (atoi(line + 11) != 0);
                }
                fclose(fp);
        }
        print_time();
        fprintf(G_fp_logfile, "[%d] FM squelch %s (mscc.ini FM_SQUELCH)\n", line_number++,
                G_fm_squelch_enabled ? "ON" : "OFF");
}
/* recv 3.150: AM envelope DC block: removes the carrier level (0.999 = -3 dB at ~15 Hz at 96 kHz) */
#define AM_DC_BLOCK_A 0.999f
static sp_float am_dc_x1 = 0.0f;
static sp_float am_dc_y1 = 0.0f;
static int am_demod_inited = 0;

/******* External C&C structs, defined in sdrcore-recv.c *******/
extern state mystate;
extern calstate mycalstate;
extern panadapter_buffer panbuffer;
extern cs_state csstate;
extern blanker_state nbstate;

void initDSP()
{

        if (firstentry == 0) {
                firstentry = 1; // only this block at startup!

                // Calculate FFT length order (what power of 2)
                mystate.fftOrder = log((sp_float) mystate.nfft) / log(2.0f);

                // allocate memory for panadapter window coefficients
                panbuffer.winbuf = calloc(mystate.nfft, sizeof(sp_float));

                // Init window for panadapter data
                wHamming(panbuffer.winbuf, mystate.nfft);

                // Init full complex mixer NCO's
                csstate.loFreq = 12000.0f;
                csstate.phaseInc = TPI / (mystate.samplerate / csstate.loFreq);
                csstate.phaseAccum = 0.0f;

                // Init AGC struct
                initAGC(1000.0f);

                // Init noise blanker
                initBlanker(FALSE, 0, 0, 0); // Set noise blanker to default values
        }

        /*  Generate "IF" filter using limits set in state struct
                Note this will run at startup, and any time initDSP is called therafter. 
         */
        memset(hfilt, 0, sizeof(sp_cplx) * mystate.nfft);
        memset(filt, 0, sizeof(sp_cplx) * mystate.nfft);

        /* recv 3.150 (Ron, Pi c9850ca): AM: lowpass 0..high cut. The bandpass (low..high)
         * blocks 0 Hz, where the AM carrier is; without it the envelope detector rectifies
         * the sidebands. */
        if (mystate.opmode == MODE_AM)
                wsfirLP(hfilt, mystate.filtertaps, W_HANNING, mystate.lastHRFiltHigh / mystate.samplerate);
        else
                wsfirBP(hfilt, mystate.filtertaps, W_HANNING, mystate.lastHRFiltLow / mystate.samplerate,
                        mystate.lastHRFiltHigh / mystate.samplerate);

        tempflt = 1.0f / mystate.nfft;

        for (i = 0; i < mystate.filtertaps; i++)
                filt[i].real = tempflt * hfilt[i];

        //fft(filt, mystate.fftOrder);
        jimfft(filt, mystate.nfft);
        mystate.initDSPflag = FALSE;

}

/******************* IF shift, opposite sideband suppression, demo etc ****************/
void fastconv(sp_cplx *in, sp_cplx *out, int frames)
{
        float tmp;
        int isamps = 0;
        int osamps = 0;
        int sbcut = 0;
        static int meterblocks = 0;
        sp_float magaccum = 0.0f;
        sp_float mag;
        sp_float fsbcut = 0.0f;
        sp_float powaccum = 0.0f;
        sp_float blockpow;
        sp_float blockdb;
        sp_float blocksec;

        // re-init DSP if requested
        if (mystate.initDSPflag) initDSP();

        /* do FFT of samples */
        jimfft(samp, mystate.nfft); // No dynamic allocation in this version of the FFT

        /**************** IF SHIFTER **************************************/
        ifShiftSamps = mystate.nfft / 4; // 1/4 of FFT size @ 4096, shift 1/4 or 12 kHz @ Fs = 48K

        /********** FFT masks for unwanted sideband removal *********/
        fsbcut = (mystate.filtHighHz / mystate.samplerate) * (sp_float) mystate.nfft;
        sbcut = (int) fsbcut + 50;

        // remove the opposite sideband
        if (mystate.opmode == MODE_USB) {
                for (i = sbcut; i < mystate.nfft; i++) {
                        samp[i].real = 0.0f;
                        samp[i].imag = 0.0f;
                }
        }

        // remove the opposite sideband
        if ((mystate.opmode == MODE_LSB)) {
                for (i = 0; i < sbcut; i++) {
                        samp[i].real = 0.0f;
                        samp[i].imag = 0.0f;
                }

                for (i = sbcut * 2; i < mystate.nfft / 2; i++) {
                        samp[i].real = 0.0f;
                        samp[i].imag = 0.0f;
                }
        }

        /* Multiply the two transformed sequences */
        /* swap the real and imag outputs to allow a forward FFT instead of inverse FFT */

        for (i = 0; i < mystate.nfft; i++) {
                tempflt = samp[i].real * filt[i].real
                        - samp[i].imag * filt[i].imag;
                samp[i].real = samp[i].real * filt[i].imag
                        + samp[i].imag * filt[i].real;
                samp[i].imag = tempflt;
        }

        /* Inverse fft the multiplied sequences */
        jimfft(samp, mystate.nfft);
        /* Write the result out. because a forward FFT was used for the inverse FFT, the output is in the imag part */

        osamps = 0;
        for (i = mystate.filtertaps; i < mystate.nfft; i++) {
                mag = sqrt((samp[i].real * samp[i].real) + (samp[i].imag * samp[i].imag));
                magaccum += (mag * 100000.0f);

                // sum the power for the s-meter (average, not peak: a peak reads noise high)
                powaccum += mag * mag;

                // AM: envelope detector + DC block (carrier level out)
                if (mystate.opmode == MODE_AM) {
                        sp_float af;
                        if (!am_demod_inited) {
                                am_dc_x1 = mag;
                                am_dc_y1 = 0.0f;
                                am_demod_inited = 1;
                        }
                        af = mag - am_dc_x1 + AM_DC_BLOCK_A * am_dc_y1;
                        am_dc_x1 = mag;
                        am_dc_y1 = af;
                        samp[i].real = af;
                        samp[i].imag = af;
                }

                /* NFM: atan2 discr + 750 µs de-emphasis + DC block.
                 * Amplitude-independent (no AGC needed after). Fixed AF scale ~SSB loudness. */
                if (mystate.opmode == MODE_FM) {
                        sp_float ii = samp[i].real;
                        sp_float qq = samp[i].imag;
                        sp_float disc;
                        sp_float alpha;
                        sp_float af;
                        double sq_n, sq_rms, fsr = (double)mystate.samplerate;
                        if (!fm_demod_inited) {
                                fm_prev_i = ii;
                                fm_prev_q = qq;
                                fm_deemp = 0.0f;
                                fm_dc_x1 = 0.0f;
                                fm_dc_y1 = 0.0f;
                                fm_rx_filters_init(fsr);
                                fm_demod_inited = 1;
                        }
                        disc = atan2f(fm_prev_i * qq - fm_prev_q * ii,
                                      fm_prev_i * ii + fm_prev_q * qq);
                        fm_prev_i = ii;
                        fm_prev_q = qq;
                        /* ~5 kHz NFM at 48 kHz → |disc|~0.65 peak; scale for speaker level. */
                        disc *= 0.85f;
                        if (disc > 1.0f) disc = 1.0f;
                        if (disc < -1.0f) disc = -1.0f;
                        /* 3.159 noise squelch: noise above 5 kHz, 10 ms average */
                        sq_n = fm_rx_bq_run(&fm_sq_hp5k, (double)disc);
                        fm_sq_np += (sq_n * sq_n - fm_sq_np) / (FM_SQ_AVG_S * fsr);
                        sq_rms = sqrt(fm_sq_np);
                        if (!G_fm_squelch_enabled || sq_rms < FM_SQ_OPEN) {
                                fm_sq_open = 1;
                                fm_sq_hang = (int)(FM_SQ_HANG_S * fsr);
                        } else if (sq_rms > FM_SQ_CLOSE) {
                                if (fm_sq_hang > 0) fm_sq_hang--;
                                else fm_sq_open = 0;
                        }
                        fm_sq_gain += ((fm_sq_open ? 1.0 : 0.0) - fm_sq_gain) / (FM_SQ_FADE_S * fsr);
                        if (++fm_sq_log_count >= (int)(5.0 * fsr)) {
                                fm_sq_log_count = 0;
                                print_time();
                                fprintf(G_fp_logfile, "[%d] FM squelch: noise %.3f (open < %.2f, close > %.2f) %s%s\n",
                                        line_number++, sq_rms, FM_SQ_OPEN, FM_SQ_CLOSE,
                                        fm_sq_open ? "OPEN" : "closed", G_fm_squelch_enabled ? "" : " (squelch off)");
                        }
                        alpha = 1.0f / (1.0f + (mystate.samplerate * 750.0e-6f));
                        fm_deemp += alpha * (disc - fm_deemp);
                        /* DC block (R≈0.995) — stops slow bias that AGC used to chase. */
                        af = fm_deemp - fm_dc_x1 + 0.995f * fm_dc_y1;
                        fm_dc_x1 = fm_deemp;
                        fm_dc_y1 = af;
                        /* 3.159: 300 Hz high-pass + 3 kHz low-pass, then the squelch fade */
                        {
                                double a = fm_rx_bq_run(&fm_rx_hp300, (double)af);
                                a = fm_rx_bq_run(&fm_rx_lp3k_a, a);
                                a = fm_rx_bq_run(&fm_rx_lp3k_b, a);
                                af = (sp_float)(a * fm_sq_gain);
                        }
                        if (af > 1.0f) af = 1.0f;
                        if (af < -1.0f) af = -1.0f;
                        samp[i].real = af;
                        samp[i].imag = af;
                }

                out[osamps].real = samp[i].real;
                out[osamps].imag = samp[i].real;
                osamps++;
        }

        if (mystate.opmode != MODE_FM)
                fm_demod_inited = 0;
        if (mystate.opmode != MODE_AM)
                am_demod_inited = 0;

        meterblocks++;
        if (meterblocks >= 2) {
                magaccum /= ((sp_float) mystate.nfft - mystate.filtertaps);
                mystate.avgRxSignalMag = magaccum;
                magaccum = 0.0f;
                meterblocks = 0;
        }

        /* overlap the last FILTER_LENGTH-1 input data points in the next FFT */
        for (i = 0; i < mystate.filtertaps; i++) {
                samp[i].real = input_save[i].real;
                samp[i].imag = input_save[i].imag;
        }

        isamps = 0;
        for (; i < mystate.nfft - mystate.filtertaps; i++) {
                samp[i].real = in[isamps].real * gainmult;
                samp[i].imag = in[isamps].imag * gainmult;
                isamps++;

                if (mystate.iqReversed) // <----- reverse I/Q input channels if reverse flag set.
                {
                        tmp = samp[i].real;
                        samp[i].real = samp[i].imag;
                        samp[i].imag = tmp;
                }

        }

        /* save the last FILTER_LENGTH points for next time */
        for (j = 0; j < mystate.filtertaps; j++, i++) {
                samp[i].real = in[isamps].real * gainmult;
                samp[i].imag = in[isamps].imag * gainmult;
                isamps++;

                if (mystate.iqReversed) // <----- reverse I/Q input channels if reverse flag set.
                {
                        tmp = samp[i].real;
                        samp[i].real = samp[i].imag;
                        samp[i].imag = tmp;
                }

                input_save[j].real = samp[i].real;
                input_save[j].imag = samp[i].imag;
        }

        /* S-meter. Average power of this block in dB; a steady carrier reads the same as
         * the old peak did (same -20 constant). Smoothed in dB: up fast, down slowly. */
        blockpow = powaccum / ((sp_float) mystate.nfft - mystate.filtertaps);
        if (blockpow < METER_MIN_POWER) blockpow = METER_MIN_POWER;
        blockdb = 10.0f * (sp_float) log10(blockpow) - 20.0f;
        if (!meter_started) {
                meter_db = blockdb;
                meter_started = 1;
        } else if (blockdb > meter_db) {
                meter_db += (blockdb - meter_db) * METER_RISE_ALPHA;
        } else {
                blocksec = ((sp_float) mystate.nfft - mystate.filtertaps) / mystate.samplerate;
                meter_db += (blockdb - meter_db) * (blocksec / (METER_FALL_SEC + blocksec));
        }
        mystate.peakRxSignalDbm = meter_db;

}
