# MSCC wish list and leftovers

Checked on Shack against tree `c3c1d07` on 2026-12-03 (America/New_York).
Only show-stoppers get a Build order now. Everything else waits for a later
release, about every month or two.

## Leftovers from 2026-12-03

Docs and small cleanup. None of these is a show-stopper.

### Meter setup instructions

The published meter docs still describe the old setup (client IP boxes, HF R4.2 / LF R4.1). Update them to the current path:

- On the meter, set the UDP target to the network broadcast address (for example 192.168.1.255) or to the host that runs the servers, port 6999.
- The client has no meter settings box. The server accepts any meter when no IP is set, and picks HF or LF by band and radio.
- When building meter firmware in the Arduino IDE, pin **LVGL 9.4.0** and **ESP32 core 3.3.12**. LVGL 9.6.0 moves `dsc` to the first field of `lv_font_t` and breaks the designated initializer in `montserrat_64_swr.h`. The trees already ship `lv_conf.h` for v9.4.0 (`swr-meter/HF/HF_SWR_R4_3/lv_conf.h` and the matching LF copy).

Files that are still wrong (verified in the tree):

- [x] `swr-meter/README.md` — still says HF source is `HF/HF_SWR_R4_2/` (Ron's R4.2) and LF source is `LF/LF_SWR_R4_1/` (Stew's R4.1).
- [x] `swr-meter/HF/README.md` — still says open `HF_SWR_R4_2/` and points at `releases/swr-meter-hf/HF_SWR_R4_2.ino.bin`.
- [x] `swr-meter/LF/README.md` — still says open `LF_SWR_R4_1/` and points at `releases/swr-meter-lf/LF_SWR_R4_1.ino.bin`.
- [x] `releases/swr-meter-lf/README.md` — still names `LF_SWR_R4_1.ino.bin` (the file in that folder is `LF_SWR_R4_3.ino.bin`; `releases/swr-meter-hf/README.md` is already R4.3).
- [x] `swr-meter/docs/SWR-METER-MSCC-SUMMARY.txt` — still describes a local GUI talking to the meter and does not mention the broadcast address or the Arduino pin.
- [x] Repo-root `CLAUDE.md` layout table — still says `HF/HF_SWR_R4_2` and `LF/LF_SWR_R4_1`.
- [x] `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` SWR meters table (lines 84-85) — still lists HF R4.2 and LF R4.1. The versions line at the top is a separate kit/server list.

### Software versions addendum

- [x] `docs/manuals/MSCC-Software-Versions-Addendum.md` (and the PDF if that is rebuilt from it) is still titled **Release R12-01-1**, dated 2026-12-01, and points at Ron's `w4mmp-ron/mscc-station` releases. It lists Windows ms-sdr **3.219**, Ubuntu ms-sdr **3.215** (not 3.216), WPF 12.1.1, and no MSCC-AV kit. Update it to the current kit (R12-03-0 once that release is cut) and to the current numbers in `source/client/kit-versions.md`.

### Empty LF R4.1 folder

- [x] Delete the empty untracked folder `swr-meter/LF/LF_SWR_R4_1/` on disk. It exists (dated 2026-12-03 12:37 on Shack) and contains 0 files. It is not in git. Do not delete `swr-meter/LF/LF_SWR_R4_3/`.

### servers-linux init `mscc.ini` comment

- [x] `source/servers-linux/init-files/mscc.ini` line 11 still says:

      `# SWR_METER_TO_GUI=0;         # default off: log-only (avoids flooding WPF before opcodes ready)`

      The default is now on (`SWR_METER_TO_GUI` defaults to 1). Fix that comment. Line 12 still reads as if `SWR_METER_TO_GUI=1` is an optional switch "when client handles them"; update that too.

- [x] The packaging copy `source/servers-linux/packaging/mscc/packaging/usr/share/mscc/init-files/mscc.ini` is only 7 lines and has no SWR block. Confirm the package actually ships the `init-files/` copy, and fix or drop the stub in the same docs pass.

### Ubuntu install script

- [x] `releases/ubuntu-amd64/install-mscc.sh` is already marked "STALE for kit R12-02-0". It only installs the servers `.deb`. Rewrite or retire it when the docs pass happens. Do not just change the kit number in the STALE line.

### Other stale release-folder docs (found while checking)

- [x] `releases/windows-mscc-av/README.md` still says the current file is `mscc-avalonia-1.8.0-install.exe`. After R12-03-0 it should name `mscc-avalonia-R12-03-0-install.exe` (renamed mscc-av from the next kit).
- [x] `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` Ubuntu section still says `kit-versions.md` records Ubuntu servers as `mscc 1.0.102` and `mscc-av 1.7.08`. The Pi section still says "Pi servers are none shipped yet." Both are wrong today (`mscc` 1.0.117 / 1.0.116 and `mscc-avalonia` 1.8.0-3).

### Remote mic hostname retry

- [ ] Remote mic host lookup does one `Dns.GetHostAddresses` call and throws if it fails. There is no retry. Code: `source/client/src/MSCC.Avalonia/RemoteAudio/Windows/WindowsMicSender.cs`, `ResolveHost`, around lines 277-306. The same pattern is in `source/servers-windows/mscc-remote-audio/MsccRemotePhones/Audio/RemoteMicSender.cs`. This is a later fix, not a show-stopper. There is no written brief for it in the tree.

### Untrack committed binaries

`git ls-files` still has binary-like files (`*.exe`, `*.deb`, `*.bin`, `*.dll`, `*.zip`, plus the `.aip` installer projects). The map in `MSCC-WHERE-THINGS-LIVE.md` says firmware programmers, firmware utilities, Black Pill images, and the current meter `.bin` files **stay tracked**. Kit `.exe` and `.deb` files are already not in git.

Review and untrack (leave on disk if still useful) only the leftovers:

- [x] `source/servers-windows/ms-sdr-MKII/source/stew.zip`
- [x] `source/servers-windows/SDRcore-recv/libs - Copy/pthreadVC2.dll`
- [x] `source/servers-windows/SDRcore-trans/libs - Copy/pthreadVC2.dll`
- [ ] Windows DLLs sitting in Linux/Pi trees: `source/servers-linux/mscc-init/libs/pthreadVC2.dll`, `source/servers-linux/trans/libs/portaudio_x86.dll`, `source/servers-linux/trans/libs/pthreadVC2.dll`, `source/servers-rpi/mscc-init-linux/libs/pthreadVC2.dll`
- [ ] `archive/wpf/windows-work-tree/mscc-mscc/mscc-initialize/original/mscc-init/libs/pthreadVC2.dll`

Leave tracked unless a later order says otherwise:

- `releases/swr-meter-hf/HF_SWR_R4_3.ino.bin` and `releases/swr-meter-lf/LF_SWR_R4_3.ino.bin`
- `source/firmware/black-pill/*.bin`
- `source/firmware/programmers/**` (including `proficio-flash-tools_1.0.5_all.deb` and the Windows flash `.exe` / `.dll` files)
- `source/firmware/utilities/bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll`
- Live Windows server libs under `source/servers-windows/**/libs/` (`pthreadVC2.dll`, `portaudio_x86.dll`, `libusb-1.0.dll`)
- `source/client/Avalonia.aip` and `archive/wpf/installer/windows/MSCC.aip` (installer projects, not kits)
- `tools/scripts/Windows/libusb-1.0.dll`

### WPF FM button

- [ ] WPF still has an active FM button at `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/MainWindow.xaml` line 2527 (`Command="{Binding SelectModeCommand}" CommandParameter="FM"`, no `IsEnabled="False"`). Comments on lines 2435 and 2496 still say the button is reserved or disabled, but the button itself is wired and SelectMode handles FM. The live WPF client is Ron's, in `mscc-station`. This snapshot is outside the plan unless Stew asks.

## Wish list (later release)

- [ ] Meter auto-broadcast: have the meter firmware default its UDP target to the network broadcast address so the operator does not have to type it. Wish list only. Not a show-stopper.
- [ ] RADE digital voice (FreeDV Radio Autoencoder) in MSCC-AV: port Ron's WPF work from `w4mmp-ron/mscc-station` (read only). Ron's steps: WPF 12.6.0 / R12-06-0 (RADE V2 in Remote Digital, `mscc_rade.dll` C shim over librade, end of over on PTT release, Pi ms-sdr 3.232 foot switch end of over via `0xBC`), WPF 12.7.0 / R12-07-0 (FreeDV Reporter, qso.freedv.org), WPF 12.7.1 / R12-07-1 (V1 / V2 choice, V1 callsign sent and shown as heard, sync counter line). UI is a RADE voice tick box with a V1 / V2 box in the Remote window, plus a REPORTER button; no setup tab. Ship the RADE, Opus and freedv-backend licence texts with the DLL. Goal: Ohio to Virginia RADE sked with Ron at 100 W. Wish list only. Not a show-stopper.
- [ ] MSCC-Remote shares the MSCC-AV runtime (Stew's pick, 2026-12-13, first after the clean MSCC-AV release): `MSCC-Remote.exe` (48.1 MB) is a self-contained single file that carries its own copy of the .NET runtime. Publish it framework-dependent on the same runtime and folder as `MSCC-AV.exe` in `C:\mscc-av` so the Windows installer drops by about 40 MB (137 MB at R12-12-2 plus cmd-148). Both programs then have to stay on the same .NET version. Wish list only. Not a show-stopper.
- [ ] Smaller Windows update package (later, down the road): a second installer with only the parts that change between kits (`MSCC-AV.exe` and app DLLs, the three servers, firmware, configs), estimated under 10 MB, installed over an existing `C:\mscc-av`. The full installer stays for first installs. Any kit that changes the .NET or Avalonia version ships full only, and the update checks for that and warns instead of installing. Wish list only. Not a show-stopper.

Other later items already listed in `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` (utilities / offline kit, Ubuntu vs Pi server drift, the Pi `mscc-portaudio` packager, Ubuntu `build-deb` still copying some files from the Pi tree, Ubuntu FM / session / cal tests, the client build stamp) stay there. Do not start them from a leftovers pass.

## Open replies

- [ ] Ron's bug note reply is still open. A "hold off" draft was offered and nothing was sent. No copy of the original note, and no draft reply, is in this tree (searched `.mscc-coord/NOTE-FOR-RON*` and related leftovers docs). Confirm the text with Stew before anything goes out.
