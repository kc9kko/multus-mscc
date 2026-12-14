# swr-meter

This is its own project. It talks to MSCC (ms-sdr) over the network.

HF and LF are different meters with different code. This repo does not build them as one program with a switch.

HF current source is `HF/HF_SWR_R4_3/` (R4.3). Build it in the Arduino IDE by opening that folder. The stable image is `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin`.

LF current source is `LF/LF_SWR_R4_3/` (R4.3). Build it the same way. The stable image is `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`.

The desktop helper is `desktop-app/swr-meter-json.pyw`. More detail is in `docs/SWR-METER-MSCC-SUMMARY.txt`.

## Setup

- On the meter, set the UDP target to the network broadcast address (for example 192.168.1.255) or to the host that runs the servers, port 6999.
- The client has no meter settings box. The server accepts any meter when no IP is set (`SWR_METER_IP` empty), and picks the HF or LF meter by band and radio.
- When building meter firmware in the Arduino IDE, pin **LVGL 9.4.0** and **ESP32 core 3.3.12**. LVGL 9.6.0 moves `dsc` to the first field of `lv_font_t` and breaks the designated initializer in `montserrat_64_swr.h`. The trees already ship `lv_conf.h` for v9.4.0 (`swr-meter/HF/HF_SWR_R4_3/lv_conf.h` and `swr-meter/LF/LF_SWR_R4_3/lv_conf.h`).
