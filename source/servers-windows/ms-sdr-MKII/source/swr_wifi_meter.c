/*
 * WiFi SWR meter ingest for ms-sdr
 *
 * Meter publishes UDP JSON (port 6999 by default). This thread listens near
 * the radio/Pi, parses fwd/ref/swr/fault, and drives the same GUI path as the
 * I2C Mensuro meter (extended opcodes 0x0B / 0x0C / 0x0D).
 *
 * Display / telemetry. Not the Mensuro hard TX foldback (G_swr_shutdown).
 * 2026-11-19 (Pi e6df98a9): a latched meter fault is a separate backstop.
 * ms-sdr drops TX and refuses new TX until the fault clears or the meter
 * goes offline (G_swr_fault_tx_block). See swr-meter/SWR-METER-MSCC-SUMMARY.txt
 * 3.220 (Stew 2026-12-03): two meters (HF/LF) and relay to the client on by default, ported from Pi 3.227.
 */

#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <errno.h>
#include <ctype.h>

#include "extern.h"
#include "usbavrcmd.h"

/* Windows port (2026-11-10, from Pi ms-sdr 3.190): no thread names, and a monotonic ms
 * clock from GetTickCount64 instead of clock_gettime(CLOCK_MONOTONIC). */
#ifdef _WIN32
#define Set_Thread_Name(name) ((void)0)
#ifndef CLOCK_MONOTONIC
#define CLOCK_MONOTONIC 1
static int swr_wifi_clock_gettime(int clk, struct timespec *ts)
{
    ULONGLONG ms = GetTickCount64();
    (void)clk;
    ts->tv_sec = (time_t)(ms / 1000ull);
    ts->tv_nsec = (long)((ms % 1000ull) * 1000000ull);
    return 0;
}
#define clock_gettime swr_wifi_clock_gettime
#endif
#endif

#define SWR_WIFI_DEFAULT_PORT       6999
#define SWR_WIFI_DEFAULT_TIMEOUT_MS 3000
/* Keep GUI meter updates slow — each triple was flooding WPF (KA timeout). */
#define SWR_WIFI_SEND_MIN_MS        500
#define SWR_WIFI_RECV_BUF           1024
#define SWR_WIFI_HTTP_TIMEOUT_SEC   2

/* Config (mscc.ini) — defaults: enabled, port 6999, auto-learn meter IP */
uint8_t G_swr_wifi_enable = 1;
uint16_t G_swr_wifi_port = SWR_WIFI_DEFAULT_PORT;
char G_swr_wifi_meter_ip[64] = {0};   /* empty = accept any source */
int G_swr_wifi_timeout_ms = SWR_WIFI_DEFAULT_TIMEOUT_MS;
uint8_t G_swr_wifi_http_reset = 1;    /* HTTP GET /reset when fault clears */
/* Push F/R/SWR opcodes to GUI. 3.227 (Ron 2026-12-01): default 1 - every client handles them,
 * and the client no longer listens to the meter itself. SWR_METER_TO_GUI=0; = log-only ingest. */
uint8_t G_swr_wifi_to_gui = 1;

/* Live state (for logging / future GUI use) */
double G_swr_wifi_fwd = 0.0;
double G_swr_wifi_ref = 0.0;
double G_swr_wifi_swr = 1.0;
double G_swr_wifi_v = 0.0;
int G_swr_wifi_fault = 0;
uint8_t G_swr_wifi_online = 0;
volatile uint8_t G_swr_fault_tx_block = 0;   /* 2026-11-19: see extern.h */
char G_swr_wifi_learned_ip[64] = {0};

static pthread_t G_swr_wifi_thread;
static int G_swr_wifi_thread_rc = -1;
static int G_swr_wifi_sock = -1;

/* ---- 3.227 (Ron 2026-12-01): two meters, one for HF and one for LF ----
 * mscc.ini SWR_METER_IP_HF= / SWR_METER_IP_LF= (IP or name, e.g. hf-swr-meter.local). When
 * either is set, ms-sdr listens only to the meter for the band in use: LF below 1.8 MHz
 * (G_tune_freq), HF otherwise, and switches by itself on a band change (no reconnect).
 * A band whose meter is not set (or not yet looked up) takes any meter except the other
 * band's one. SWR_METER_IP= still works as before when neither is set; it may now be a
 * name too (before, a name never matched, so every packet was dropped).
 * Names are looked up in their own thread (an mDNS lookup can take seconds; the meter
 * thread must never wait for one), every SWR_WIFI_RESOLVE_MS. */
#define SWR_WIFI_LF_BELOW_HZ   1800000u
#define SWR_WIFI_RESOLVE_MS    30000

char G_swr_wifi_meter_ip_hf[64] = {0};   /* as written in mscc.ini */
char G_swr_wifi_meter_ip_lf[64] = {0};

static pthread_mutex_t swr_wifi_ip_lock = PTHREAD_MUTEX_INITIALIZER;
static char swr_num_single[64];   /* numeric forms of the three settings ("" = not known) */
static char swr_num_hf[64];
static char swr_num_lf[64];

static int swr_wifi_two_meters(void)
{
    return G_swr_wifi_meter_ip_hf[0] || G_swr_wifi_meter_ip_lf[0];
}

/* 1 = LF meter is the active one (band in use below 1.8 MHz) */
static int swr_wifi_band_is_lf(void)
{
    uint32_t f = G_tune_freq;

    return f > 0 && f < SWR_WIFI_LF_BELOW_HZ;
}

static int swr_wifi_is_numeric(const char *s)
{
    struct in_addr a;

    return s[0] && inet_pton(AF_INET, s, &a) == 1;
}

/* name or IP -> numeric IP in out ("" when it can't be looked up). Blocking: resolver only. */
static void swr_wifi_lookup(const char *name, char *out, size_t n)
{
    struct addrinfo hints, *res = NULL;
    struct sockaddr_in *sa;

    out[0] = '\0';
    if (!name[0])
        return;
    if (swr_wifi_is_numeric(name)) {
        snprintf(out, n, "%s", name);
        return;
    }
    memset(&hints, 0, sizeof(hints));
    hints.ai_family = AF_INET;
    hints.ai_socktype = SOCK_DGRAM;
    if (getaddrinfo(name, NULL, &hints, &res) == 0 && res) {
        sa = (struct sockaddr_in *)res->ai_addr;
        if (!inet_ntop(AF_INET, &sa->sin_addr, out, (socklen_t)n))
            out[0] = '\0';
    }
    if (res)
        freeaddrinfo(res);
}

/* Look up one setting and store it; keeps the last good address if a lookup fails.
 * "not found" is logged once per setting (a meter that is off would otherwise log every
 * 30 s, SD card wear). */
static int swr_warn_single, swr_warn_hf, swr_warn_lf;

static void swr_wifi_update_one(const char *label, const char *cfg, char *num, int *warned)
{
    char got[64];
    char old[64];

    swr_wifi_lookup(cfg, got, sizeof(got));
    pthread_mutex_lock(&swr_wifi_ip_lock);
    snprintf(old, sizeof(old), "%s", num);
    if (got[0])
        snprintf(num, 64, "%s", got);
    pthread_mutex_unlock(&swr_wifi_ip_lock);
    if (got[0] && strcmp(old, got) != 0) {
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi. %s meter %s = %s\n", line_number++, label, cfg, got);
    } else if (!got[0] && !old[0] && !*warned) {
        *warned = 1;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi. %s meter %s: not found yet (trying every 30 s, logged once)\n",
            line_number++, label, cfg);
    }
}

static void swr_wifi_resolve_all(void)
{
    if (G_swr_wifi_meter_ip[0])
        swr_wifi_update_one("SWR_METER_IP", G_swr_wifi_meter_ip, swr_num_single, &swr_warn_single);
    if (G_swr_wifi_meter_ip_hf[0])
        swr_wifi_update_one("HF", G_swr_wifi_meter_ip_hf, swr_num_hf, &swr_warn_hf);
    if (G_swr_wifi_meter_ip_lf[0])
        swr_wifi_update_one("LF", G_swr_wifi_meter_ip_lf, swr_num_lf, &swr_warn_lf);
}

static int swr_wifi_any_name(void)
{
    return (G_swr_wifi_meter_ip[0] && !swr_wifi_is_numeric(G_swr_wifi_meter_ip))
        || (G_swr_wifi_meter_ip_hf[0] && !swr_wifi_is_numeric(G_swr_wifi_meter_ip_hf))
        || (G_swr_wifi_meter_ip_lf[0] && !swr_wifi_is_numeric(G_swr_wifi_meter_ip_lf));
}

static void *swr_wifi_resolver_thread(void *arg)
{
    int waited;

    (void)arg;
    Set_Thread_Name("swr-resolve");
    while (G_all_threads_run) {
        swr_wifi_resolve_all();
        for (waited = 0; waited < SWR_WIFI_RESOLVE_MS && G_all_threads_run; waited += 200)
#ifdef _WIN32
            Sleep(200);
#else
            usleep(200000);
#endif
    }
    return NULL;
}

/* Should this packet (from src_ip) be used? Also says which band is active. */
static int swr_wifi_take(const char *src_ip)
{
    char active[64], other[64];
    int lf;

    if (!src_ip[0])
        return 1;
    pthread_mutex_lock(&swr_wifi_ip_lock);
    if (!swr_wifi_two_meters()) {
        snprintf(active, sizeof(active), "%s", swr_num_single);
        other[0] = '\0';
    } else {
        lf = swr_wifi_band_is_lf();
        snprintf(active, sizeof(active), "%s", lf ? swr_num_lf : swr_num_hf);
        snprintf(other, sizeof(other), "%s", lf ? swr_num_hf : swr_num_lf);
    }
    pthread_mutex_unlock(&swr_wifi_ip_lock);

    if (active[0])
        return strcmp(active, src_ip) == 0;
    if (other[0] && strcmp(other, src_ip) == 0)
        return 0;      /* the other band's meter */
    return 1;          /* active meter not set / not looked up yet: any other meter */
}

/* Numeric IP of the active meter from mscc.ini ("" if unknown), for HTTP reset / tune. */
static void swr_wifi_cfg_num(char *out, size_t n)
{
    pthread_mutex_lock(&swr_wifi_ip_lock);
    if (!swr_wifi_two_meters())
        snprintf(out, n, "%s", swr_num_single);
    else
        snprintf(out, n, "%s", swr_wifi_band_is_lf() ? swr_num_lf : swr_num_hf);
    pthread_mutex_unlock(&swr_wifi_ip_lock);
}

/* ---- minimal JSON number extractors (no libjson dependency) ---- */

static const char *json_find_key(const char *json, const char *key)
{
    char pat[48];
    const char *p;
    size_t klen;

    if (!json || !key)
        return NULL;
    klen = strlen(key);
    if (klen + 3 >= sizeof(pat))
        return NULL;
    pat[0] = '"';
    memcpy(pat + 1, key, klen);
    pat[klen + 1] = '"';
    pat[klen + 2] = '\0';

    p = strstr(json, pat);
    if (!p)
        return NULL;
    p += klen + 2;
    while (*p && (*p == ' ' || *p == '\t' || *p == '\r' || *p == '\n'))
        p++;
    if (*p != ':')
        return NULL;
    p++;
    while (*p && (*p == ' ' || *p == '\t' || *p == '\r' || *p == '\n'))
        p++;
    return p;
}

static int json_get_double(const char *json, const char *key, double *out)
{
    const char *p = json_find_key(json, key);
    char *end = NULL;
    double v;

    if (!p || !out)
        return 0;
    v = strtod(p, &end);
    if (end == p)
        return 0;
    *out = v;
    return 1;
}

static int json_get_int(const char *json, const char *key, int *out)
{
    const char *p = json_find_key(json, key);
    char *end = NULL;
    long v;

    if (!p || !out)
        return 0;
    v = strtol(p, &end, 10);
    if (end == p)
        return 0;
    *out = (int)v;
    return 1;
}

/* Same packing as meter.c Send_data() */
static uint32_t pack_power_milli(double watts)
{
    uint32_t frac_part;
    uint32_t int_part;
    float decimal_part_float;
    unsigned int decimal_part_int;

    if (watts < 0.0)
        watts = 0.0;
    if (watts > 999999.0)
        watts = 999999.0;

    frac_part = (uint32_t)watts;
    decimal_part_float = (float)(watts - (double)frac_part);
    decimal_part_float *= 1000.0f;
    int_part = frac_part * 1000u;
    decimal_part_int = (unsigned int)decimal_part_float;
    return int_part + (uint32_t)decimal_part_int;
}

static void swr_wifi_send_to_gui(double fwd, double ref, double swr)
{
    uint8_t swr_send;
    uint32_t forward_send;
    uint32_t reverse_send;
    byte extended_data[16];

    if (!G_swr_wifi_to_gui)
        return;
    if (!(G_Remote_GUI_Attached == TRUE && G_MSCC_Initialized == TRUE))
        return;

    if (swr < 1.0)
        swr = 1.0;
    if (swr > 9.9)
        swr = 9.9;

    swr_send = (uint8_t)(swr * 10.0 + 0.5);
    memcpy(&extended_data[0], &swr_send, sizeof(swr_send));
    Gui_send_param_extended(CMD_SET_SWR, extended_data, (int)sizeof(swr_send));

    forward_send = pack_power_milli(fwd);
    memcpy(&extended_data[0], &forward_send, sizeof(forward_send));
    Gui_send_param_extended(CMD_SET_FORWARD_POWER, extended_data, (int)sizeof(forward_send));
    /* Optional core power path — skip when GUI off; keep light when on */
    SDRcore_trans_send_param(CMD_SET_FOWARD_POWER_VALUE, (int)forward_send);

    reverse_send = pack_power_milli(ref);
    memcpy(&extended_data[0], &reverse_send, sizeof(reverse_send));
    Gui_send_param_extended(CMD_SET_REVERSE_POWER, extended_data, (int)sizeof(reverse_send));
}

/* 3.188: meter fault / online state to the client (extended sub CMD_SET_SWR_FAULT).
 * Not gated by SWR_METER_TO_GUI: a fault is a safety state, and an old client simply
 * ignores the unknown sub. The meter IP lets the client send its HTTP fault reset. */
static void swr_wifi_send_fault(int fault, int online)
{
    byte data[6];
    struct in_addr a;
    char ip[64];

    if (!(G_Remote_GUI_Attached == TRUE && G_MSCC_Initialized == TRUE))
        return;
    if (G_swr_wifi_learned_ip[0])
        snprintf(ip, sizeof(ip), "%s", G_swr_wifi_learned_ip);
    else
        swr_wifi_cfg_num(ip, sizeof(ip));

    data[0] = (byte)(fault ? 1 : 0);
    data[1] = (byte)(online ? 1 : 0);
    memset(&data[2], 0, 4);
    if (ip[0] && inet_pton(AF_INET, ip, &a) == 1)
        memcpy(&data[2], &a.s_addr, 4);   /* network order: a.b.c.d as sent */
    Gui_send_param_extended(CMD_SET_SWR_FAULT, data, (int)sizeof(data));
}

static void swr_wifi_zero_gui(void)
{
    G_swr_wifi_fwd = 0.0;
    G_swr_wifi_ref = 0.0;
    G_swr_wifi_swr = 1.0;
    swr_wifi_send_to_gui(0.0, 0.0, 1.0);
    swr_wifi_send_fault(0, 0);
}

/* 3.190: one HTTP GET to the meter's web server (port 80). Returns the number of answer bytes
 * read into resp (NUL-terminated), or -1 when there is no connection. timeout_ms caps the
 * connect, the send and each read (Linux applies SO_SNDTIMEO to connect too). */
static int swr_wifi_http_get(const char *meter_ip, const char *path, int timeout_ms,
                             char *resp, int resp_size)
{
    SOCKET s;
    struct sockaddr_in addr;
    char req[256];
    int n, got;

    if (resp_size < 1)
        return -1;
    resp[0] = '\0';
    s = socket(AF_INET, SOCK_STREAM, 0);
    if (s == INVALID_SOCKET)
        return -1;

#if defined(__linux__) || defined(__APPLE__)
    {
        struct timeval tv;
        tv.tv_sec = timeout_ms / 1000;
        tv.tv_usec = (timeout_ms % 1000) * 1000;
        setsockopt(s, SOL_SOCKET, SO_RCVTIMEO, (const char *)&tv, sizeof(tv));
        setsockopt(s, SOL_SOCKET, SO_SNDTIMEO, (const char *)&tv, sizeof(tv));
    }
#endif

    memset(&addr, 0, sizeof(addr));
    addr.sin_family = AF_INET;
    addr.sin_port = htons(80);
    if (inet_pton(AF_INET, meter_ip, &addr.sin_addr) != 1 ||
        connect(s, (struct sockaddr *)&addr, sizeof(addr)) != 0) {
        closesocket(s);
        return -1;
    }

    snprintf(req, sizeof(req),
        "GET %s HTTP/1.0\r\nHost: %s\r\nConnection: close\r\n\r\n",
        path, meter_ip);
    if ((int)send(s, req, (int)strlen(req), 0) <= 0) {
        closesocket(s);
        return -1;
    }

    /* Read the whole answer (status line + JSON); the meter closes the connection */
    got = 0;
    while (got < resp_size - 1 &&
           (n = (int)recv(s, resp + got, resp_size - 1 - got, 0)) > 0)
        got += n;
    resp[got] = '\0';
    closesocket(s);
    return got;
}

/* Fault clear: HTTP GET http://{ip}/api?action=reset (the meter firmware's only reset route).
 * 3.190: was "/reset" first, then "/api?action=reset". The firmware (HF_SWR_R4_1) has no /reset
 * page, so it answered 404 and ms-sdr took any answer as success: the second path was never
 * tried and the meter was never reset. Now one path, and success is read from the meter's
 * answer: it returns its status JSON, and "fault":0 means the fault is clear.
 * Note: the meter only resets with no RF (FWD < 0.1 W); during TX it answers "fault":1.
 * Non-fatal on fail (logged). */
static void swr_wifi_http_reset(const char *meter_ip)
{
    char resp[1024];
    const char *path = "/api?action=reset";
    int got;

    if (!meter_ip || !meter_ip[0] || !G_swr_wifi_http_reset)
        return;

    got = swr_wifi_http_get(meter_ip, path, SWR_WIFI_HTTP_TIMEOUT_SEC * 1000, resp, (int)sizeof(resp));
    print_time(0);
    if (got < 0) {
        fprintf(G_fp_logfile, "[%d] swr_wifi_http_reset. FAILED for %s (no connection)\n",
            line_number++, meter_ip);
    } else if (strstr(resp, " 200") != NULL && strstr(resp, "\"fault\":0") != NULL) {
        fprintf(G_fp_logfile, "[%d] swr_wifi_http_reset. OK %s on %s: fault clear\n",
            line_number++, path, meter_ip);
    } else if (strstr(resp, "\"fault\":1") != NULL) {
        fprintf(G_fp_logfile, "[%d] swr_wifi_http_reset. %s on %s: meter still faulted "
            "(it resets only with no RF)\n", line_number++, path, meter_ip);
    } else {
        fprintf(G_fp_logfile, "[%d] swr_wifi_http_reset. %s on %s: unexpected answer (%d bytes): %.60s\n",
            line_number++, path, meter_ip, got, resp);
    }
}

/* 3.190: TUNE flag to the meter (Ron 2026-11-01). The meter's "Tune Allowance" (our firmware
 * swr-meter/ron/HF_SWR_R4_1) ignores high SWR while the tuner searches, but only while this flag
 * is set; every other transmission keeps the fast trip. The meter trips after ~58 ms of high SWR
 * (Trip Count 24 x ~2.4 ms), so tune=1 must arrive BEFORE RF:
 *   on = 1: sent and the answer awaited here, BEFORE Tune_button keys the radio, at most
 *           SWR_WIFI_TUNE_TIMEOUT_MS (normally a few ms on the LAN).
 *   on = 0: sent after unkeying, in a short detached thread (nothing waits for it).
 * Skipped when the meter is off, offline or its IP is unknown. A meter with Stew's firmware
 * ignores the "tune" argument (it just answers its status): harmless. If the flag never
 * arrives, the tune simply gets no allowance (may trip as before); protection is never lost.
 * The meter also clears the flag itself after the allowance time. */
#define SWR_WIFI_TUNE_TIMEOUT_MS 300

/* Meter IP for HTTP: the one heard (learned), else the active one from mscc.ini. */
static void swr_wifi_ip(char *out, size_t n)
{
    if (G_swr_wifi_learned_ip[0])
        snprintf(out, n, "%s", G_swr_wifi_learned_ip);
    else
        swr_wifi_cfg_num(out, n);
}

static void swr_wifi_send_tune(int on, int timeout_ms)
{
    char resp[512];
    char ip[64];
    int got;
    const char *path = on ? "/api?tune=1" : "/api?tune=0";

    swr_wifi_ip(ip, sizeof(ip));
    if (!ip[0])
        return;
    got = swr_wifi_http_get(ip, path, timeout_ms, resp, (int)sizeof(resp));
    print_time(0);
    if (got < 0)
        fprintf(G_fp_logfile, "[%d] Swr_wifi_tune. %s to %s FAILED (no connection, no allowance)\n",
            line_number++, path, ip);
    else if (strstr(resp, on ? "\"tune\":1" : "\"tune\":0") != NULL)
        fprintf(G_fp_logfile, "[%d] Swr_wifi_tune. %s to %s OK\n", line_number++, path, ip);
    else
        fprintf(G_fp_logfile, "[%d] Swr_wifi_tune. %s to %s: meter has no tune flag (old firmware?)\n",
            line_number++, path, ip);
}

static void *swr_wifi_tune_off_thread(void *arg)
{
    (void)arg;
    swr_wifi_send_tune(0, SWR_WIFI_HTTP_TIMEOUT_SEC * 1000);
    return NULL;
}

void Swr_wifi_tune(int on)
{
    pthread_t t;
    char ip[64];

    swr_wifi_ip(ip, sizeof(ip));
    if (!G_swr_wifi_enable || !G_swr_wifi_online || !ip[0])
        return;
    if (on) {
        swr_wifi_send_tune(1, SWR_WIFI_TUNE_TIMEOUT_MS);
    } else if (pthread_create(&t, NULL, swr_wifi_tune_off_thread, NULL) == 0) {
        pthread_detach(t);
    }
}

/* ms-sdr 3.189: client RESET button through ms-sdr (CMD_SWR_METER_RESET 0x2E, data ignored).
 * The client's own HTTP /reset only works on the meter's network; a remote client (internet,
 * VPN, other subnet) can't reach a meter on the Pi's network, so it asks ms-sdr. The HTTP call
 * can block up to ~8 s (2 paths x 2 s connect + 2 s read) when the meter is gone, so it runs in
 * its own detached thread, not in the client UDP thread. An explicit RESET is sent even with
 * HTTP_RESET=0 (that setting is for the automatic reset). One at a time: a press while one is
 * running is logged and dropped. Result is in the log only; the meter's next update (0x0F)
 * tells the client whether the fault cleared. */
static volatile int swr_wifi_reset_busy = 0;

static void *swr_wifi_reset_thread(void *arg)
{
    char ip[64];
    uint8_t saved = G_swr_wifi_http_reset;

    (void)arg;
    swr_wifi_ip(ip, sizeof(ip));
    if (ip[0]) {
        G_swr_wifi_http_reset = 1;      /* explicit request: not gated by the auto setting */
        swr_wifi_http_reset(ip);
        G_swr_wifi_http_reset = saved;
    } else {
        print_time(0);
        fprintf(G_fp_logfile,
            "[%d] Swr_wifi_client_reset. no meter IP known (no update received, METER_IP unset)\n",
            line_number++);
    }
    swr_wifi_reset_busy = 0;
    return NULL;
}

void Swr_wifi_client_reset(void)
{
    pthread_t t;
    char ip[64];

    swr_wifi_ip(ip, sizeof(ip));
    print_time(0);
    fprintf(G_fp_logfile, "[%d] Swr_wifi_client_reset. CMD_SWR_METER_RESET from client (meter %s)\n",
        line_number++, ip[0] ? ip : "unknown");
    if (swr_wifi_reset_busy) {
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi_client_reset. reset already running, ignored\n",
            line_number++);
        return;
    }
    swr_wifi_reset_busy = 1;
    if (pthread_create(&t, NULL, swr_wifi_reset_thread, NULL) != 0) {
        swr_wifi_reset_busy = 0;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi_client_reset. pthread_create FAILED\n", line_number++);
        return;
    }
    pthread_detach(t);
}

static int swr_wifi_bind(uint16_t port)
{
    struct sockaddr_in addr;
    int yes = 1;

#ifdef _WIN32
    /* 2026-11-16: this thread starts before the command thread's WSAStartup, so on
     * Windows socket() failed ("socket FAILED: No error"), the listener exited, the
     * meter was never online and MSCC never sent it the tune flag (meter tripped on
     * TUNE). WSAStartup is counted, so calling it here as well is safe. */
    {
        WSADATA wsa;
        int wr = WSAStartup(MAKEWORD(2, 2), &wsa);
        if (wr != 0) {
            print_time(0);
            fprintf(G_fp_logfile, "[%d] Swr_wifi. WSAStartup FAILED: %d\n", line_number++, wr);
            return -1;
        }
    }
#endif

    G_swr_wifi_sock = (int)socket(AF_INET, SOCK_DGRAM, 0);
    if (G_swr_wifi_sock < 0) {
        print_time(0);
#ifdef _WIN32
        fprintf(G_fp_logfile, "[%d] Swr_wifi. socket FAILED: WSA error %d\n",
            line_number++, WSAGetLastError());
#else
        fprintf(G_fp_logfile, "[%d] Swr_wifi. socket FAILED: %s\n",
            line_number++, strerror(errno));
#endif
        return -1;
    }

    if (setsockopt(G_swr_wifi_sock, SOL_SOCKET, SO_REUSEADDR,
            (const char *)&yes, sizeof(yes)) < 0) {
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi. SO_REUSEADDR warn: %s\n",
            line_number++, strerror(errno));
    }

#if defined(__linux__) || defined(__APPLE__)
    {
        struct timeval tv;
        tv.tv_sec = 0;
        tv.tv_usec = 200000; /* 200 ms poll so thread can exit cleanly */
        setsockopt(G_swr_wifi_sock, SOL_SOCKET, SO_RCVTIMEO,
            (const char *)&tv, sizeof(tv));
    }
#else
    {
        /* 2026-11-16: same 200 ms poll on Windows (milliseconds as a DWORD), so the
         * "meter offline" timeout also works when the meter stops sending. */
        DWORD tv_ms = 200;
        setsockopt(G_swr_wifi_sock, SOL_SOCKET, SO_RCVTIMEO,
            (const char *)&tv_ms, sizeof(tv_ms));
    }
#endif

    memset(&addr, 0, sizeof(addr));
    addr.sin_family = AF_INET;
    addr.sin_addr.s_addr = htonl(INADDR_ANY);
    addr.sin_port = htons(port);

    if (bind(G_swr_wifi_sock, (struct sockaddr *)&addr, sizeof(addr)) < 0) {
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi. bind port %u FAILED: %s\n",
            line_number++, (unsigned)port, strerror(errno));
        closesocket(G_swr_wifi_sock);
        G_swr_wifi_sock = -1;
        return -1;
    }

    print_time(0);
    fprintf(G_fp_logfile, "[%d] Swr_wifi. listening UDP 0.0.0.0:%u\n",
        line_number++, (unsigned)port);
    return 0;
}

void *Swr_wifi_meter_main(void *param)
{
    Set_Thread_Name("swr-meter");
    char buf[SWR_WIFI_RECV_BUF];
    struct sockaddr_in src;
    socklen_t src_len;
    int n;
    double fwd = 0.0, ref = 0.0, swr = 1.0, v = 0.0;
    int fault = 0;
    int prev_fault = 0;
    int have_data = 0;
    int zero_sent = 0;
    int first_good = 1;
    int first_bad = 1;
    unsigned long long pkt_count = 0;
    unsigned long long pkt_since_log = 0;
    unsigned long long last_pkt_ms = 0;
    unsigned long long last_send_ms = 0;
    unsigned long long now_ms;
    char src_ip[64];
    char message[256];
    struct timespec ts;
    int side, last_side = -1;   /* 0 = one meter, 1 = HF meter active, 2 = LF meter active */

    (void)param;

    print_time(0);
    fprintf(G_fp_logfile,
        "[%d] Swr_wifi_meter_main STARTED. enable=%u port=%u filter_ip=%s hf=%s lf=%s timeout_ms=%d to_gui=%u\n",
        line_number++,
        (unsigned)G_swr_wifi_enable,
        (unsigned)G_swr_wifi_port,
        G_swr_wifi_meter_ip[0] ? G_swr_wifi_meter_ip : "(any)",
        G_swr_wifi_meter_ip_hf[0] ? G_swr_wifi_meter_ip_hf : "-",
        G_swr_wifi_meter_ip_lf[0] ? G_swr_wifi_meter_ip_lf : "-",
        G_swr_wifi_timeout_ms,
        (unsigned)G_swr_wifi_to_gui);

    if (swr_wifi_bind(G_swr_wifi_port) != 0) {
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Swr_wifi_meter_main. bind failed — thread exit\n",
            line_number++);
        pthread_exit(0);
        return NULL;
    }

    while (G_all_threads_run) {
        src_len = sizeof(src);
        n = (int)recvfrom(G_swr_wifi_sock, buf, sizeof(buf) - 1, 0,
            (struct sockaddr *)&src, &src_len);

        clock_gettime(CLOCK_MONOTONIC, &ts);
        now_ms = (unsigned long long)ts.tv_sec * 1000ull
            + (unsigned long long)ts.tv_nsec / 1000000ull;

        /* 3.227: two meters - the band in use picks the meter. On a switch, start fresh:
         * the old meter's readings, fault and TX block don't carry over (the new band's
         * meter protects it; going back, a still-latched fault blocks TX again at once). */
        side = swr_wifi_two_meters() ? (swr_wifi_band_is_lf() ? 2 : 1) : 0;
        if (side != last_side) {
            if (last_side != -1) {
                print_time(0);
                fprintf(G_fp_logfile, "[%d] Swr_wifi. band now %s: using the %s meter (%s)%s\n",
                    line_number++, side == 2 ? "LF" : "HF", side == 2 ? "LF" : "HF",
                    side == 2 ? (G_swr_wifi_meter_ip_lf[0] ? G_swr_wifi_meter_ip_lf : "any but HF's")
                              : (G_swr_wifi_meter_ip_hf[0] ? G_swr_wifi_meter_ip_hf : "any but LF's"),
                    G_swr_fault_tx_block ? "; old meter's TX block released" : "");
                G_swr_fault_tx_block = 0;
                G_swr_wifi_online = 0;
                G_swr_wifi_fault = 0;
                G_swr_wifi_learned_ip[0] = '\0';
                prev_fault = 0;
                last_pkt_ms = 0;
                last_send_ms = 0;
                first_good = 1;
                swr_wifi_zero_gui();
                zero_sent = 1;
            }
            last_side = side;
        }

        if (n > 0) {
            buf[n] = '\0';
            if (!inet_ntop(AF_INET, &src.sin_addr, src_ip, sizeof(src_ip)))
                src_ip[0] = '\0';

            /* IP filter from mscc.ini (one meter, or the active band's meter) */
            if (!swr_wifi_take(src_ip))
                continue;

            if (src_ip[0]) {
                if (strcmp(G_swr_wifi_learned_ip, src_ip) != 0) {
                    strncpy(G_swr_wifi_learned_ip, src_ip, sizeof(G_swr_wifi_learned_ip) - 1);
                    G_swr_wifi_learned_ip[sizeof(G_swr_wifi_learned_ip) - 1] = '\0';
                    print_time(0);
                    fprintf(G_fp_logfile, "[%d] Swr_wifi. meter source IP: %s\n",
                        line_number++, G_swr_wifi_learned_ip);
                }
            }

            /* Require at least one power/SWR field */
            have_data = 0;
            if (json_get_double(buf, "fwd", &fwd))
                have_data = 1;
            if (json_get_double(buf, "ref", &ref))
                have_data = 1;
            if (json_get_double(buf, "swr", &swr))
                have_data = 1;
            (void)json_get_double(buf, "v", &v);
            if (!json_get_int(buf, "fault", &fault))
                fault = 0;

            if (!have_data) {
                /* Something arrived but not our JSON — log once + sample */
                if (first_bad) {
                    print_time(0);
                    fprintf(G_fp_logfile,
                        "[%d] Swr_wifi. UDP from %s (%d bytes) but no fwd/ref/swr keys. sample: %.80s\n",
                        line_number++, src_ip[0] ? src_ip : "?", n, buf);
                    first_bad = 0;
                }
                continue;
            }

            if (fwd < 0.0) fwd = 0.0;
            if (ref < 0.0) ref = 0.0;
            if (swr < 1.0) swr = 1.0;
            if (swr > 25.0) swr = 25.0;

            G_swr_wifi_fwd = fwd;
            G_swr_wifi_ref = ref;
            G_swr_wifi_swr = swr;
            G_swr_wifi_v = v;
            G_swr_wifi_fault = fault;
            G_swr_wifi_online = 1;
            last_pkt_ms = now_ms;
            zero_sent = 0;
            pkt_count++;
            pkt_since_log++;

            /* Prove the pipe without a client: first good packet only (SD card wear) */
            if (first_good) {
                print_time(0);
                fprintf(G_fp_logfile,
                    "[%d] Swr_wifi. RX from %s  fwd=%.2f ref=%.2f swr=%.2f fault=%d  "
                    "pkts=%llu (+%llu)  gui=%s\n",
                    line_number++,
                    src_ip[0] ? src_ip : "?",
                    fwd, ref, swr, fault,
                    (unsigned long long)pkt_count,
                    (unsigned long long)pkt_since_log,
                    (G_Remote_GUI_Attached == TRUE && G_MSCC_Initialized == TRUE)
                        ? "ready" : "not-ready");
                first_good = 0;
                pkt_since_log = 0;
            }

            /* Fault edge: the meter protects the radio; ms-sdr tells the client at once
             * (3.188: CMD_SET_SWR_FAULT, so the client can force RX and offer RESET). */
            if (fault && !prev_fault) {
                /* 2026-11-19 (Ron): ms-sdr is the backstop. Drop TX whoever keyed it (client,
                 * CAT from WSJT-X on the Pi, footswitch, tune) and refuse new TX until the
                 * fault clears. Before, only the client dropped TX, so CAT TX kept going. */
                int was_ptt = G_PTT, was_tune = G_Tune;

                G_swr_fault_tx_block = 1;
                print_time(0);
                fprintf(G_fp_logfile,
                    "[%d] Swr_wifi. FAULT latched. fwd=%.2f ref=%.2f swr=%.2f. TX blocked (PTT %d, tune %d)\n",
                    line_number++, fwd, ref, swr, was_ptt, was_tune);
                if (was_tune)
                    Tune_button(FALSE, FALSE);
                if (was_ptt)
                    Set_PTT(FALSE, FALSE);
                if (was_ptt || was_tune)
                    Gui_send_param(CMD_SET_TX_SET_BY_SERVER, 0);
                snprintf(message, sizeof(message),
                    "SWR METER FAULT\nSWR=%.2f  FWD=%.1fW  REF=%.1fW\n"
                    "Transmit stopped and blocked until the fault is reset.",
                    swr, fwd, ref);
                Gui_Add_Message(message);
            }
            /* Falling edge: optional HTTP reset already done by user/app;
             * we only log recovery. 2026-11-19: TX allowed again. */
            if (!fault && prev_fault) {
                G_swr_fault_tx_block = 0;
                print_time(0);
                fprintf(G_fp_logfile, "[%d] Swr_wifi. fault cleared. TX allowed again\n", line_number++);
            }

            /* Throttle GUI traffic; always allow first after silence. A fault change
             * goes out at once, with the readings that caused it. */
            if (last_send_ms == 0 || fault != prev_fault
                || (now_ms - last_send_ms) >= (unsigned long long)SWR_WIFI_SEND_MIN_MS) {
                swr_wifi_send_to_gui(fwd, ref, swr);
                swr_wifi_send_fault(fault, 1);
                last_send_ms = now_ms;
            }
            prev_fault = fault;
        }

        /* Offline timeout → zero meters once */
        if (G_swr_wifi_online && last_pkt_ms != 0
            && (now_ms - last_pkt_ms) > (unsigned long long)G_swr_wifi_timeout_ms) {
            print_time(0);
            fprintf(G_fp_logfile,
                "[%d] Swr_wifi. meter offline (timeout %d ms)\n",
                line_number++, G_swr_wifi_timeout_ms);
            G_swr_wifi_online = 0;
            G_swr_wifi_fault = 0;
            prev_fault = 0;
            /* 2026-11-19: an offline meter doesn't block TX (a dead meter can't be reset).
             * The timeout line above is the Windows wording (keeps the ms count). */
            if (G_swr_fault_tx_block) {
                G_swr_fault_tx_block = 0;
                print_time(0);
                fprintf(G_fp_logfile, "[%d] Swr_wifi. meter offline: TX block released\n", line_number++);
            }
            if (!zero_sent) {
                swr_wifi_zero_gui();
                zero_sent = 1;
            }
        }
    }

    if (G_swr_wifi_sock >= 0) {
        closesocket(G_swr_wifi_sock);
        G_swr_wifi_sock = -1;
    }

    print_time(0);
    fprintf(G_fp_logfile, "[%d] Swr_wifi_meter_main NORMAL EXIT\n", line_number++);
    pthread_exit(0);
    return NULL;
}

int Start_swr_wifi_meter_thread(void)
{
    int status = 1;
    long t = 0;

    if (!G_swr_wifi_enable) {
        print_time(0);
        fprintf(G_fp_logfile,
            "[%d] Start_swr_wifi_meter_thread SKIPPED (SWR_METER=0)\n",
            line_number++);
        return 1;
    }

    /* 3.227: meter addresses. Numbers only: set now. Any name: looked up in its own thread. */
    if (swr_wifi_any_name()) {
        pthread_t rt;

        if (pthread_create(&rt, NULL, swr_wifi_resolver_thread, NULL) == 0) {
            pthread_detach(rt);
        } else {
            print_time(0);
            fprintf(G_fp_logfile, "[%d] Swr_wifi. name lookup thread FAILED; names not used\n",
                line_number++);
        }
    } else {
        swr_wifi_resolve_all();
    }

    print_time(0);
    fprintf(G_fp_logfile, "[%d] main. Starting Swr_wifi_meter thread\n", line_number++);
    G_swr_wifi_thread_rc = pthread_create(&G_swr_wifi_thread, NULL,
        Swr_wifi_meter_main, (void *)t);
    if (G_swr_wifi_thread_rc) {
        print_time(0);
        fprintf(G_fp_logfile,
            "[%d] main. Swr_wifi_meter thread failed rc=%d\n",
            line_number++, G_swr_wifi_thread_rc);
        status = -1;
    } else {
        print_time(0);
        fprintf(G_fp_logfile,
            "[%d] main. Swr_wifi_meter thread Started\n", line_number++);
    }
    return status;
}

/* KEY=value; -> dst (trimmed, "" when empty). Only when KEY= is in this record. */
static void swr_wifi_parse_str(const char *record, const char *key, char *dst, size_t n)
{
    const char *start = strstr(record, key);
    const char *end;
    size_t len;

    if (!start)
        return;
    start += strlen(key);
    end = strchr(start, ';');
    if (!end)
        end = start + strlen(start);
    while (start < end && isspace((unsigned char)*start))
        start++;
    while (end > start && isspace((unsigned char)end[-1]))
        end--;
    len = (size_t)(end - start);
    if (len >= n)
        len = n - 1;
    memcpy(dst, start, len);
    dst[len] = '\0';
    print_time(0);
    fprintf(G_fp_logfile, "[%d] Parse_mscc_record. %s %s\n", line_number++, key, dst[0] ? dst : "(not set)");
}

void Parse_swr_wifi_record(const char *record)
{
    const char *parameter;
    int length;
    int cmd_value;
    char *field_start;
    char *field_end;
    size_t ncopy;

    if (!record)
        return;

    parameter = strstr(record, "SWR_METER=");
    if (parameter != NULL) {
        length = (int)strlen("SWR_METER=");
        cmd_value = atoi(&parameter[length]);
        G_swr_wifi_enable = (cmd_value != 0) ? 1 : 0;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER: %d\n",
            line_number++, (int)G_swr_wifi_enable);
    }

    parameter = strstr(record, "SWR_METER_PORT=");
    if (parameter != NULL) {
        length = (int)strlen("SWR_METER_PORT=");
        cmd_value = atoi(&parameter[length]);
        if (cmd_value > 0 && cmd_value < 65536)
            G_swr_wifi_port = (uint16_t)cmd_value;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER_PORT: %u\n",
            line_number++, (unsigned)G_swr_wifi_port);
    }

    parameter = strstr(record, "SWR_METER_IP=");
    if (parameter != NULL) {
        field_start = strstr(record, "SWR_METER_IP=");
        field_end = strstr(field_start, ";");
        G_swr_wifi_meter_ip[0] = '\0';
        if (field_end && field_end > field_start + 13) {
            ncopy = (size_t)(field_end - (field_start + 13));
            if (ncopy >= sizeof(G_swr_wifi_meter_ip))
                ncopy = sizeof(G_swr_wifi_meter_ip) - 1;
            memcpy(G_swr_wifi_meter_ip, field_start + 13, ncopy);
            G_swr_wifi_meter_ip[ncopy] = '\0';
            /* trim trailing spaces */
            while (ncopy > 0 && isspace((unsigned char)G_swr_wifi_meter_ip[ncopy - 1])) {
                G_swr_wifi_meter_ip[--ncopy] = '\0';
            }
        }
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER_IP: %s\n",
            line_number++,
            G_swr_wifi_meter_ip[0] ? G_swr_wifi_meter_ip : "(any)");
    }

    /* 3.227: two meters (HF / LF), IP or name each; see swr_wifi_two_meters() */
    swr_wifi_parse_str(record, "SWR_METER_IP_HF=", G_swr_wifi_meter_ip_hf, sizeof(G_swr_wifi_meter_ip_hf));
    swr_wifi_parse_str(record, "SWR_METER_IP_LF=", G_swr_wifi_meter_ip_lf, sizeof(G_swr_wifi_meter_ip_lf));

    parameter = strstr(record, "SWR_METER_TIMEOUT=");
    if (parameter != NULL) {
        length = (int)strlen("SWR_METER_TIMEOUT=");
        cmd_value = atoi(&parameter[length]);
        if (cmd_value >= 500 && cmd_value <= 60000)
            G_swr_wifi_timeout_ms = cmd_value;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER_TIMEOUT: %d\n",
            line_number++, G_swr_wifi_timeout_ms);
    }

    parameter = strstr(record, "SWR_METER_HTTP_RESET=");
    if (parameter != NULL) {
        length = (int)strlen("SWR_METER_HTTP_RESET=");
        cmd_value = atoi(&parameter[length]);
        G_swr_wifi_http_reset = (cmd_value != 0) ? 1 : 0;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER_HTTP_RESET: %d\n",
            line_number++, (int)G_swr_wifi_http_reset);
    }

    /* SWR_METER_TO_GUI=0 → ingest/log only (default 1: push 0x0B/0x0C/0x0D to client, 3.227) */
    parameter = strstr(record, "SWR_METER_TO_GUI=");
    if (parameter != NULL) {
        length = (int)strlen("SWR_METER_TO_GUI=");
        cmd_value = atoi(&parameter[length]);
        G_swr_wifi_to_gui = (cmd_value != 0) ? 1 : 0;
        print_time(0);
        fprintf(G_fp_logfile, "[%d] Parse_mscc_record. SWR_METER_TO_GUI: %d\n",
            line_number++, (int)G_swr_wifi_to_gui);
    }
}
