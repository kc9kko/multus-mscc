# Note for Ron — test list after cmd-125 and cmd-126 (2026-11-30)

From Stew.

cmd-125 and cmd-126 caught the Windows and Ubuntu servers up to your Pi server list in `.mscc-coord/NOTE-FOR-STEW-PI-SERVER-CHANGES-NOT-ON-WINDOWS-2026-11-18.md`.

- cmd-125 (Windows servers, Shack): ms-sdr 3.218, recv 3.158, trans 3.162. Commits `5cf8bd63` through `7ef98318`. Report: `.mscc-coord/cmd-125-report.md` (`65b7fe53`).
- cmd-126 (Ubuntu servers, stew-HP): ms-sdr 3.216, recv 3.158, trans 3.164. Report: `.mscc-coord/cmd-126-report.md` (`42f0705d`).

Stew smoke-tested on Shack and on stew-HP (Ubuntu debs from cmd-127: `mscc` 1.0.112, `mscc-avalonia` 1.8.0-1). Basic Connect works. An SWR trip refuses TX until RESET — this is now also server-side, via `G_swr_fault_tx_block`. CW sounds normal. Initial testing is good.

He is not covering FM mode, session release, or calibration writes. Please test those on Windows and on Ubuntu:

- [ ] FM mode on Windows
- [ ] FM mode on Ubuntu
- [ ] Session release on Windows
- [ ] Session release on Ubuntu
- [ ] Calibration writes on Windows
- [ ] Calibration writes on Ubuntu

`CW_CARRIER` stays off by default on Windows and on Ubuntu until TX IQ balance is worked out, as Stew told you weeks ago.

Known follow-up: with no Wi-Fi SWR meter, the CAT `RM` fallback on Windows reads 1.0. A proper board-SWR fallback is a candidate fix.

The earlier note about the SWR meter following the radio in use is still open: `.mscc-coord/NOTE-FOR-RON-swr-meter-per-radio-2026-11-30.md`.
