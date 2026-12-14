# cmd-130 report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed. No release, no installer, no compile, and the meter was not flashed. The HF source in `swr-meter/HF/HF_SWR_R4_3/` was not edited.

## Commits

- `203a7ff97bf2848a8c1119bd9493ee034adc489d` — `HF meter R4.3 (Ron 2026-12-01) replaces R4.2`
- `11c927a2a5b68b344f48fb6f66eeae39cfdce1bf` — `LF meter R4.3 source (Ron's R4.3 with LF toggle) replaces R4.1`
- Report: this commit — `cmd-130: report`

`releases/swr-meter-hf/README.md` now names `HF_SWR_R4_3.ino.bin` (R4.3, file dated 2026-12-01) and `swr-meter/HF/HF_SWR_R4_3/`. `releases/swr-meter-lf/LF_SWR_R4_1.ino.bin` and `releases/swr-meter-lf/README.md` were left alone. `swr-meter/HF/README.md` still names R4.2. The brief did not include that file.

## LF source

`swr-meter/LF/LF_SWR_R4_3/` is a copy of `swr-meter/HF/HF_SWR_R4_3/`. The sketch is `LF_SWR_R4_3.ino`. The six headers match the HF copies byte for byte. The sketch differs only in the toggle and one header comment:

```
// LF build (2026-12-03): Ron's R4.3 with the LF toggle; no other changes.
#define VERSION_LF       // 630m/2200m
#undef VERSION_HF
```

`swr-meter/LF/LF_SWR_R4_1/` was removed. Git history keeps it. No `.bin` was added or changed for LF.

## LF branches

`VERSION_HF` is undefined, so each test below takes the LF side.

| Check | Lines | LF side |
|---|---|---|
| Display title | `LF_SWR_R4_3.ino` 1198-1201 | line 1201, `LONGWAVE SWR METER` |
| Web page title | `LF_SWR_R4_3.ino` 2336-2339 | line 2339, `LONGWAVE SWR METER` |
| Wi-Fi hostname | `LF_SWR_R4_3.ino` 1901-1904 | line 1904, `LF-SWR-METER` |
| mDNS name | `LF_SWR_R4_3.ino` 2043-2046 | line 2046, `lf-swr-meter` |
| Range switch | `LF_SWR_R4_3.ino` 931-936 | up above 210 W at line 932, back below 200 W at line 936 |
| LF power tables | `powerTables.h` 5-85 | `#ifndef VERSION_HF` block |
| KS9A splash | `KS9A.h` 84-87 | line 87, `LONGWAVE SWR METER` |

Ron's HF-only changes stay in the HF branches. The 345 W / 390 W thresholds are `LF_SWR_R4_3.ino` lines 922 and 926, inside `#ifdef VERSION_HF` (line 921), before the LF `#else` at line 931. The HF 30 W table fix is `powerTables.h` from line 86 (`#else`, HF tables), including the 2026-11-19 notes at lines 88-90. Nothing LF-specific was missing. Nothing was fixed.

The tune API, the Wi-Fi join retry, PEAK/AVG, and the 100 ms fault repeat are not inside a `VERSION_HF` block, so the LF build has them. The version string on the LF side is `LF R4.3` at line 50.

## Flash checklist for Stew (after the command)

- [ ] Open `swr-meter/LF/LF_SWR_R4_3/LF_SWR_R4_3.ino` in the Arduino IDE and upload it to the LF meter.
- [ ] The display and web page title read LONGWAVE SWR METER.
- [ ] The meter rejoins Wi-Fi on its own after a power cycle.
- [ ] `http://lf-swr-meter.local` opens the web page.
- [ ] On the meter's UDP setup page, the target is the network's broadcast address (for example 192.168.1.255) and port 6999.
- [ ] FWD and REF read correctly on 630 m and 2200 m at low power.
- [ ] The range switches up above 210 W and back below 200 W.
- [ ] PEAK and AVG both work.
- [ ] With the Pi as host, the MSCC client shows the LF meter's readings (clear `SWR_LF_IP` in the client settings if a stale IP is there).
- [ ] TUNE from MSCC reaches the LF meter.
