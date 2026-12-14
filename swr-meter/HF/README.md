# HF

Open `HF_SWR_R4_3/` in the Arduino IDE to build the HF meter (R4.3).

The current stable image is `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin`.

When building meter firmware in the Arduino IDE, pin **LVGL 9.4.0** and **ESP32 core 3.3.12**. LVGL 9.6.0 moves `dsc` to the first field of `lv_font_t` and breaks the designated initializer in `montserrat_64_swr.h`. The trees already ship `lv_conf.h` for v9.4.0 (`swr-meter/HF/HF_SWR_R4_3/lv_conf.h` and `swr-meter/LF/LF_SWR_R4_3/lv_conf.h`).
