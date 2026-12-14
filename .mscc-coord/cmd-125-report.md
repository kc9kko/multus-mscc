# cmd-125 report — Windows servers Pi catch-up

Date: 2026-11-30. Host: windows-shack. No pull, no push, no merge, no rebase. No installer, no stage.ps1, no GitHub Release. Exes were not run. Nothing was copied to C:\mscc-net9. not started, not installed.

## Commits

| Group | Hash | What |
|---|---|---|
| 1 | `5cf8bd6300af7023bcc0ba83446a7293067df36e` | SWR fault TX block, session release, CAT RM/SM. Pi `e6df98a9`, `0e53e025`. |
| 2 | `a429284a8d178c8d12b8b377fc7d52d9d0ac94ba` | FM transmit chain, CTCSS, receive filters and squelch. Pi `884e1219`. |
| 3 | `b155799cc842e8145fc0746fb1f74906466da054` | Cal writes, QRO store, RX resync, version tags, 0xAD reserved. Pi `c9c22429`, `e6df98a9` (QRO), `f3fa796d`, `fb60810e`, `52b8a1f2`. |
| 4 | `920512bef688fbc186d8bf35ddd070bae0532eab` | Remote mic BUFFER_MS and CW_CARRIER. Pi `419408e3`, `0991a328`. |
| link fix | `7ef98318016454c8bb13189177533b30dca71c2d` | `double SWR = 0.0` in comm-port.c so ms-sdr links. |

## Versions

| Server | Source | Built exe tag |
|---|---|---|
| ms-sdr | working tree `version.h` VERSION_MINOR **218** (not committed) | `MSCC-VERSION ms-sdr 3.218` |
| recv | VERSION_MINOR **158** | `MSCC-VERSION sdrcore-recv 3.158` |
| trans | VERSION_MINOR **162** | `MSCC-VERSION sdrcore-trans 3.162` |

The brief expected ms-sdr 3.217 from one prebuild. The first link failed (`_SWR` unresolved) after the prebuild had already moved 216 to 217. That minor was kept. The fix was committed, and the rebuild moved 217 to 218. The built exe is 3.218. `version.h` is dirty in the working tree and is not in this report commit. Another ms-sdr build on this tree will prebuild 218 to 219.

Recv and trans were not auto-incremented. Their catch-up comments list FM, the version tag, and (group 4) CW_CARRIER; trans also lists cal writes, QRO 0xF8, and BUFFER_MS.

## Build

VS 2022 MSBuild, Configuration MFC. 0 errors. MSB8029 (IntDir under TEMP) was the expected warning. Other warnings are the old conversion warnings, plus one existing unreferenced `band` in main-controller.c.

OutDir (actual, not the vcxproj default): `mscc-ui/Release/windows-avalonia/`. The vcxproj OutDir is still `windows-wpf` and was not edited. IntDir: `%TEMP%\mscc-125-test\int-recv\`, `int-trans\`, `int-mssdr\`.

| Solution | Platform passed | Project config it builds |
|---|---|---|
| `SDRcore-recv/sdrcore-recv.sln` | x86 | MFC\|Win32 |
| `SDRcore-trans/sdrcore-trans.sln` | x86 | MFC\|Win32 |
| `ms-sdr-MKII/ms-sdr-MKII.sln` | Win32 | MFC\|Win32 |

Exes (not committed, not run):

- `mscc-ui/Release/windows-avalonia/ms-sdr-MKII.exe` — 397312 bytes — tag 3.218
- `mscc-ui/Release/windows-avalonia/mscc-recv.exe` — 258048 bytes — tag 3.158
- `mscc-ui/Release/windows-avalonia/Mscc-trans.exe` — 270336 bytes — tag 3.162

The post-build step also copied pthread/portaudio/libusb DLLs and `factory\` into that OutDir. Those files were not committed.

## Windows-only collisions kept

- Set_PTT still uses the 1-byte WinUSB PTT read. Tune_button still calls Swr_wifi_tune before SetModeRxTx.
- Meter-offline log keeps the Windows timeout line and adds the Pi release line.
- CAT RM uses the meter-board `SWR` when the WiFi meter is offline. `meter.c` is not in the vcxproj and `Start_meter_thread()` is commented out (Linux I2C wattmeter). The link had no `SWR`. It is now defined as 0.0 in comm-port.c, so an offline WiFi meter reports 1.0 (0 dots). A live board reading does not exist in this build.
- FM squelch ini is `%s/mscc.ini` under the Windows server folder (`My_getenv("HOME")`), not the Pi `~/.local/mscc/mscc.ini`. That function was not called in the desk test.
- Session release keeps Windows socket types (`int` slen).
- Amplifier cal rename stays `MoveFileExA` / `GetLastError`.
- No `Set_Thread_Name`. No gcc `__attribute__((used))`. The version tag is logged so it stays in the exe.
- 0xAD is `CMD_SERVER_REPORT` only. No Zero send path. 0xF8 is `CMD_SET_AMPLIFIER_CAL_RECORD`. `FILTER_NO_BAND` 0xF8 in master-switch-controler.c was left alone. `stew/usbavrcmd.h` was left alone.
- `CMD_SET_IO` and `CMD_MFC_SET_BAND` were the old names for 0x15. They are not called by the built server. They are commented out. `CMD_SET_CW_CARRIER` is 0x15.
- Recv 3.149 silences RX audio during TX and leaves the stream running, because stopping that stream chopped the shared USB TX. The CW_CARRIER recv thread can stop the stream, but only after ms-sdr sends value 1. Default is off, so today's path is unchanged.
- CW time base is `GetTickCount64`. The send-failure log uses `WSAGetLastError`. `slen` stays `int`.
- The Pi startup log still says "needs pill 3.90+". The gate is the radio status bit (and "not a Black Pill"), not a minor >= 25 compare. A PSoC is not written. An older pill that does not set bit 0 is not written.
- BUFFER_MS is also logged when `remote-mic.ini` is missing, so the value is logged at start.

## Desk tests

Ran `%TEMP%\mscc-125-test\desk.exe` (compiled from `desk.c` with the VS 2022 x64 `cl`). Result: `DESK_OK`. It uses the same formulas as the sources. It does not link the servers and does not call `My_getenv`. Temp file only: `%TEMP%\mscc-125-test\file-same.txt`.

Passed: SM dots at -54, -51, -48, 0, +60, +80, and 0 while PTT. RM dots at 1.0, 1.25, 1.5, 2.0, 3.0, 10, 12; receive stays 0; WiFi value wins over the board; board 2.0 with WiFi offline is 8 dots; board 0.0 is 0 dots. BUFFER_MS clamp 0/50/100/300/400 -> 50/50/100/300/300. Frames 4800/9600/14400. Resync margin 7200 (100 ms target + margin = 250 ms). 0xD3: 0..3 stored as the TX filter; 0x40..0x72 are trans CTCSS (index 0 and 49); 0x80/0x81 are recv squelch; each core ignores the other's range. CW_CARRIER missing or `=0` stays off; `=1` and `=2` turn the flag on. `File_content_same` matches, rejects a different string, and rejects a missing file.

The 50 CTCSS Hz lines in Windows `SDRcore-trans/sources/dsputils.c` match the Pi file (same five lines, 67.0 through 254.1). `FM_CTCSS_LEVEL` is 0.12.

Not run, because they need a radio, a CAT port, or a live ini under the real settings folder:

- SWR fault dropping TX, and the refuse log.
- Live `SM0;` / `RM;`.
- FM tone and squelch audio, and `FM_SQUELCH=0;` at startup.
- Remote Disconnect session release and a second client.
- QRO cal USB read/write, and the 5 s cal-file write.
- "RECEIVE FIXED ITSELF".
- `CW_CARRIER=1` on a Black Pill.
- A live remote-mic link at BUFFER_MS other than 100.

## Stew's check (not executed)

- [ ] Close MSCC and the servers before Build runs. After Build, the new exes are in `mscc-ui/Release/windows-wpf/` until you choose to copy them; this brief does not install to `C:\mscc-net9`.
- [ ] Settings SWR meter on, Connect, TUN into a bad match: ms-sdr itself drops TX and refuses a new PTT/TUN/CAT key until RESET. Log: `TX refused: SWR meter fault not reset`. The client's popup can still appear, but the block is in the server.
- [ ] WSJT-X or N1MM CAT: while receiving, `SM0;` returns a live S-meter; while transmitting with the WiFi meter on, `RM;` follows the real SWR, not a fixed 1.1.
- [ ] FM: WPF TONE and SQL under SIMPLEX change the tone and squelch (a repeater with a tone if you can). `FM_SQUELCH=0;` in the server mscc.ini turns squelch off at the next start.
- [ ] Remote Disconnect: server log shows session release and `GUI sends stopped; recv remote RX off`. A second client can then attach.
- [ ] QRP/QRO cal: drag a slider and stop; `power_cal.ini` / `amplifier_cal.ini` are written once after about 5 s, and not rewritten when Connect sends the same values (`Unchanged, not written`).
- [ ] `CW_CARRIER` left unset (off). CW sounds as it does today. Optional later: `CW_CARRIER=1;` on a Black Pill 3.25+.

Build note for that first box: this build wrote the exes to `mscc-ui/Release/windows-avalonia/`, not `windows-wpf`. They were not copied to `C:\mscc-net9`.

not started, not installed.