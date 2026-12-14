#ifndef DSP_UTILS_HEADER
#define DSP_UTILS_HEADER

typedef struct {
	sp_float phaseinc;
	sp_float accum;
} cmstate;

void twoToneAudio(sp_cplx *samps, int nframes, int keyed);   /* trans 3.151: 2 TONE */
void initMicProc();
void doMicProc(sp_cplx *samps, int nframes);
void initALC();
void doALC(sp_cplx *samps, int nframes);
void setFilterOffsets(sp_float filterSetLow, sp_float filterSetHigh);
void framesToComplex(sp_float *inframes, sp_cplx *incomplex, sp_cplx *outcomplex, int nframes, int inputchannels);
void tune_modulate(sp_cplx *samps);
void ssb_modulate(sp_cplx *samps);
void am_modulate(sp_cplx *samps);
void fm_modulate(sp_cplx *samps);
void fm_modulate_reset(void);
double fm_ctcss_set(int code);   /* 3.167: 0x40 off, 0x41..0x72 tones */
void null_modulate(sp_cplx *samps);
void jimfft(sp_cplx *samps, int n);

#endif