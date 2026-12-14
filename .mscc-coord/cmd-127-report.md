# cmd-127 report — Ubuntu debs built, not installed

Host: stew-HP (ubuntu-stew). HEAD when this started: `d1acabbc` (same as `origin/main`; no pull, no push). Packaging commit: `cbf794e6` (brief, `version.h` 216, Debian revision, CHANGELOG, INSTALL).

Not Connected. Radio not keyed. Servers were not started. The client was not launched.

## Packages (built, not installed)

| Package | File | Version | Inside |
|---------|------|---------|--------|
| `mscc` | `/home/stew/Documents/GitHub/mscc-station/installers/linux/mscc_1.0.112_amd64.deb` (1,263,444 bytes) | 1.0.112 amd64 | ms-sdr 3.216, sdrcore-recv 3.158, sdrcore-trans 3.164. recv and trans RUNPATH `/usr/local/lib`. |
| `mscc-avalonia` | `/home/stew/Documents/GitHub/mscc-station/Avalonia/mscc-avalonia_1.8.0-1_amd64.deb` (45,047,966 bytes) | 1.8.0-1 amd64 | Program `<Version>` stays 1.8.0. Debian revision only. |

Checked with `dpkg-deb -f` and by unpacking the servers deb to `/tmp` and reading `MSCC-VERSION` with `strings`. The ELFs were not executed. `linux/ms-sdr-linux/source/version.h` is still 216 (the pack script printed `ms-sdr version (not bumped): 3.216`).

The debs and `Avalonia/publish/` are untracked (gitignored). They were not committed.

## Install was not done

`sudo -n true` failed: `sudo: interactive authentication is required`. No apt install was run. No bypass.

Still installed, from `dpkg -l` and `mscc status` after the build:

```
=== Versions ===
        mscc: 1.0.102
        mscc-avalonia: 1.8.0
        ms-sdr: 3.215
        sdrcore-recv: 3.157
        sdrcore-trans: 3.163
```

`$HOME/mscc` binaries were not replaced (sizes and mtimes unchanged: ms-sdr 755592 / 1795113638, sdrcore-recv 748504 / 1795113659, sdrcore-trans 777072 / 1795113680). `strings` on those files still say 3.215 / 3.157 / 3.163.

`mscc status` also said both servers stopped, PortAudio linked to `/usr/local/lib/libportaudio.so.2`, config dir present, and two WARNs (no Proficio/Multus PortAudio name, control USB 16c0:05dc not seen). No meter IPs were in that output. FAIL=0.

Processes were already stopped. `mscc stop` and `mscc-desktop-ctl stop` both reported ms-sdr, sdrcore-trans, and sdrcore-recv not running. No `MSCC.Avalonia` process. Nothing was killed with `kill -9`.

## Commands for Stew (one at a time)

From any directory:

```bash
sudo apt install -y /home/stew/Documents/GitHub/mscc-station/installers/linux/mscc_1.0.112_amd64.deb
```

```bash
sudo apt install -y /home/stew/Documents/GitHub/mscc-station/Avalonia/mscc-avalonia_1.8.0-1_amd64.deb
```

`/home/stew` is mode 750. If apt says user `_apt` cannot read the file, the install usually continues as root. If it stops, copy that one deb to `/tmp` and `sudo apt install -y` the `/tmp` copy.

After both installs, still do not start the radio session until the versions match. Then:

```bash
dpkg -l mscc mscc-avalonia
mscc status
strings $HOME/mscc/ms-sdr | grep MSCC-VERSION
strings $HOME/mscc/sdrcore-recv | grep MSCC-VERSION
strings $HOME/mscc/sdrcore-trans | grep MSCC-VERSION
```

Expect package `mscc` 1.0.112, package `mscc-avalonia` 1.8.0-1, and tags 3.216 / 3.158 / 3.164. Compare `~/.local/mscc` with the snapshot below. Sizes must match. Postinst seeds only when the folder is missing or empty. This compare was not run, because the install was not run.

## `~/.local/mscc` before stop (install not done, so survival is pending)

Taken before `mscc stop`. Nothing in this folder was written. Columns: size, unix mtime, path.

```
257	1788965501.0544585170	amp-cal-status.ini
388	1795790371.6733273510	amplifier_cal.ini
391	1791385307.0686218790	amplifier.ini
388	1793656266.1045547190	cal/geminus-mkii/amplifier_cal.ini
360	1793656266.1041900660	cal/geminus-mkii/iq.ini
386	1793656266.1044125220	cal/geminus-mkii/power_cal.ini
14	1795970094.4630002400	cal/LAST_LINE.txt
388	1791483050.7520502250	cal/proficio-mkii/amplifier_cal.ini
353	1791483050.7516147790	cal/proficio-mkii/iq.ini
386	1791483050.7518927500	cal/proficio-mkii/power_cal.ini
388	1794860840.0286926160	cal/ultimus-legacy/amplifier_cal.ini
489	1794864455.7838202880	cal/ultimus-legacy/iq.ini
357	1794864455.7836652720	cal/ultimus-legacy/iq.ini.bak
384	1794864455.7846297730	cal/ultimus-legacy/power_cal.ini
384	1794864455.7844632780	cal/ultimus-legacy/power_cal.ini.bak
388	1794860840.0265603600	cal/ultimus-mkii/amplifier_cal.ini
388	1794860840.0260900330	cal/ultimus-mkii/amplifier_cal.ini.bak
483	1795790371.6707941620	cal/ultimus-mkii/iq.ini
483	1795790371.6703051910	cal/ultimus-mkii/iq.ini.bak
384	1794860840.0244900150	cal/ultimus-mkii/power_cal.ini
384	1794860840.0241721930	cal/ultimus-mkii/power_cal.ini.bak
32	1790950010.3822828120	.cmd060-live-marker
119	1795117751.6158311190	comm-port.ini
267	1795795341.2132606090	cw.ini
16	1795117751.6169336300	digital-microphone.ini
8	1795117751.6164044930	digital-speaker.ini
57	1790546415.6674029510	freq_cal.ini
152	1795117751.6147009110	i2c.ini
486	1795970098.5944306370	iq.ini
97	1788965501.0546307000	mfc_controller.ini
228	1795117751.6139409470	mscc.ini
36291	1795970334.9792024830	ms-sdr.log
878	1788965501.0536306910	Multus_mscc.ini
2	1795117751.8270698840	operator-alsa-cards.txt
32	1795117751.6180106680	operator-microphone.ini
32	1795117751.6174938370	operator-speaker.ini
386	1795970105.0917089610	power_cal.ini
78	1795912590.4528298370	power.ini
352	1791385531.8952453310	recv-iq.ini
436	1788965501.0556307100	remote-mic.ini
356	1793658644.0623171160	remote-phones.ini
1571	1788965501.0556307100	sdrcore_recv.ini
22170	1795970334.9492021310	sdrcore-recv.log
51424	1795970334.9492021310	sdrcore-trans.log
28	1795970125.4862749640	startup.ini
856	1795970333.4208385540	user_controls.ini
```

Directories present: `cal`, `cal/geminus-mkii`, `cal/proficio-mkii`, `cal/ultimus-legacy`, `cal/ultimus-mkii`.

## Scripts

No script was changed. `linux-build/build-mscc-deb-amd64.sh` substitutions against the Pi control and `rpi/mscc-deb/build-deb.sh` matched. PortAudio stayed the mscc-portaudio build (soname `libportaudio.so.2`, rpath `/usr/local/lib`). `rpi/` and `Solidus/` were not edited.

Avalonia publish used `$HOME/.dotnet` SDK 9.0.318 (`DOTNET_ROOT` and `PATH`). `-p:MsccWindowsAudio=false` was not added. On Linux the csproj already defaults that property to false, and the publish succeeded. `Avalonia/build-mscc-avalonia-deb.ps1` was not changed. `UiChromeTheme.cs` was not touched. csproj `<Version>` is still 1.8.0.

Stale scripts skipped (left as they are): `linux-build/mscc-ui-x64.sh`, `linux-build/mscc-ui-arm64.sh`, `linux-build/build-mscc-ui-deb-amd64.sh`, `linux-build/build-mscc-ui-deb-arm64.sh`, `linux-build/run-avalonia.sh`. `linux-build/mscc-linux.sh` was not run. `/tmp/mscc-126-test` was not copied into `$HOME/mscc`.

No GitHub release. The Software Versions Addendum was not edited. `.mscc-coord/status/ubuntu-stew.md` was left dirty and unstaged.

## Stew's check (not executed by Build)

Do not start this list until the installed versions are ms-sdr 3.216, recv 3.158, trans 3.164, and Avalonia 1.8.0-1.

cmd-126 servers:

- [ ] Settings SWR meter on, Connect, TUN into a bad match: ms-sdr itself drops TX and refuses a new PTT/TUN/CAT key until RESET. Log: `TX refused: SWR meter fault not reset`.
- [ ] `CW_CARRIER` left unset (off). CW sounds as it does today.
- [ ] WSJT-X CAT still keys the radio (TUNE / FT8 as you usually do).

cmd-124 Linux SWR ini writer:

- [ ] First, open `~/.local/mscc/mscc.ini`. If it has `SWR_METER=0;`, change it to `SWR_METER=1;` or delete the line (this client no longer writes `SWR_METER=`). Today's file already has `SWR_METER=1;`.
- [ ] On Connect with Launch Servers, `~/.local/mscc/mscc.ini` has `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=<ip>;` (the resolved IP, not the hostname). No `SWR_METER=0;` is left over. Other keys stay (`SWR_METER=1;` if it was already there, `SWR_METER_PORT`, and the rest of the file).
