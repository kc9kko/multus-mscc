#include <math.h>
#include<string.h> //memset
#include<stdlib.h> //exit(0);
#include <stdint.h>
#include <stdio.h>
#include "extern.h"
#include "dsputils.h"

#define KEY 8
#define KEY_UP 1
#define KEY_DOWN 0
#define PA_SAMPLE_TYPE      paFloat32
typedef float SAMPLE;

extern state mystate;

typedef struct {
    float left_phase;
    float right_phase;
}
paTestData;

PaStream* t_stream;
PaStreamParameters t_inputParameters, t_outputParameters;

float G_side_tone_pitch = 600.0f;
uint8_t G_Pitch_changed = 0;
uint8_t G_key = KEY_UP;
float G_t_volumeLevel = 0.1f;
float call_back_volume = 0.0f;
int beenhere = 0, active = 0, rampdir = 0;
float ramp, level, myfreq, oldfreq = 0.0f, phaseinc, phaseaccum;
float myramp;
float ramptimems = 10.0f; // keying up/down ramp time in ms
float txsamplerate;
int j;

/*void *Read_Key_thread(void *t) {
    uint8_t reported = 0;
    uint8_t key = 0;
    int first_key_count = 0;

    print_time();
    fprintf(G_fp_logfile, "[%d] Read_Key_thread -> Started\n", line_number++);
    G_key = KEY_UP;
    call_back_volume = 0.0f;
    while (G_all_threads_run) {
        if (G_mode == 'C' && G_tx_mode == TRUE) {
            if (reported == 0) {
                print_time();
                fprintf(G_fp_logfile, "[%d] Read_Key_thread -> G_mode: %c, G_tx_mode: %d \n",
                        line_number++, G_mode, G_tx_mode);
                reported = 1;
            }
            usleep(10);
            key = digitalRead(KEY);
            if (first_key_count++ > 1000) {
                if (key == KEY_DOWN) {
                    call_back_volume = G_t_volumeLevel;
                }else{
                    call_back_volume = 0.0f;
                }
            }
        } else {
            call_back_volume = 0.0f;
            reported = 0;
            G_key = KEY_UP;
            first_key_count = 0;
            Sleep(1);
        }
    }
    pthread_exit(0);
    return (NULL);
}*/

