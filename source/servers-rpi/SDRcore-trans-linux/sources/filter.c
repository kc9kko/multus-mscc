#include "extern.h"
//#include "sdrcoretx.h"
//#include "version.h"

/**************************************************************************

FILTER.C - Source code for PC version of filter functions:

    fir_filter         FIR filter floats sample by sample (real time)
    iir_filter         IIR filter floats sample by sample (real time)
    gaussian           Generate Gaussian noise
    fft                Radix 2 FFT

 *************************************************************************/

/**************************************************************************

fir_filter - Perform fir filtering sample by sample on floats

Requires array of filter coefficients and pointer to history.
Returns one output sample for each input sample.

float fir_filter(float input,float *coef,int n,float *history)

    float input        new float input sample
    float *coef        pointer to filter coefficients
    int n              number of coefficients in filter
    float *history     history array pointer

Returns float value giving the current output.

 *************************************************************************/

/**************************************************************************

iir_filter - Perform IIR filtering sample by sample on floats

Implements cascaded direct form II second order sections.
Requires arrays for history and coefficients.
The length (n) of the filter specifies the number of sections.
The size of the history array is 2*n.
The size of the coefficient array is 4*n + 1 because
the first coefficient is the overall scale factor for the filter.
Returns one output sample for each input sample.

float iir_filter(float input,float *coef,int n,float *history)

    float input        new float input sample
    float *coef        pointer to filter coefficients
    int n              number of sections in filter
    float *history     history array pointer

Returns float value giving the current output.

 *************************************************************************/

/**************************************************************************

gaussian - generates zero mean unit variance Gaussian random numbers

Returns one zero mean unit variance Gaussian random numbers as a double.
Uses the Box-Muller transformation of two uniform random numbers to
Gaussian random numbers.

float gaussian()

 *************************************************************************/

/**************************************************************************

fft - In-place radix 2 decimation in time FFT

Requires pointer to sp_cplx array, x and power of 2 size of FFT, m
(size of FFT = 2**m).  Places FFT output on top of input sp_cplx array.

void fft(sp_cplx *x, int m)

 *************************************************************************/

