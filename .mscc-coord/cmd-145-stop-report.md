# cmd-145 stop report — log check at step 9

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-12.

**STOP at step 9.** The servers are up and the I/Q stream opened once in each log. Playback opened twice, and the mic opened twice. The brief requires one `PLAY OPEN OK` line and one `MIC OPEN OK` line. `FAILED` is 0 in both logs. No workaround was applied. The servers were not stopped.

This file replaces the earlier stop text. That earlier stop remains commit `36cc88dbf1923af0f25b43079a101aa886dc2510` (`cmd-145: stop report`): the direct run of `build-servers-deb.sh` exited 126, `Permission denied`.

## What failed

After `mscc start` (exit 0), the three step 9 checks:

`grep -n 'I/Q OPEN OK\|PLAY OPEN OK' ~/.local/mscc/sdrcore-recv.log`

```
75:[12:18:41:52][73] manage_stream. I/Q OPEN OK device=2 name='Multus IQ: USB Audio (hw:2,0)' rate=96000
79:[12:18:41:52][77] manage_stream. PLAY OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
120:[12:18:41:58][118] manage_stream. PLAY OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
```

`grep -c 'I/Q OPEN OK'` on that file printed `1`. `grep -c 'PLAY OPEN OK'` printed `2`.

`grep -n 'I/Q OPEN OK\|MIC OPEN OK' ~/.local/mscc/sdrcore-trans.log`

```
67:[12:18:41:53][67] manage_stream. I/Q OPEN OK device=2 name='Multus IQ: USB Audio (hw:2,0)' rate=96000
70:[12:18:41:53][70] manage_stream. MIC OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
176:[12:18:41:58][176] manage_stream. MIC OPEN OK device=1 name='HD-Audio Generic: ALC3227 Analog (hw:1,0)' rate=44100
```

`grep -c 'I/Q OPEN OK'` on that file printed `1`. `grep -c 'MIC OPEN OK'` printed `2`.

`grep -c 'FAILED' ~/.local/mscc/sdrcore-recv.log ~/.local/mscc/sdrcore-trans.log`

```
/home/stew/.local/mscc/sdrcore-recv.log:0
/home/stew/.local/mscc/sdrcore-trans.log:0
```

The second playback open and the second mic open are the startup `CMD_SET_AUDIO_DEVICE` from ms-sdr (opcode 1, operator). Recv log lines 112-121: it stops the playback stream and opens it again, then `CMD_SET_AUDIO_DEVICE OPERATOR done`. Trans log lines 172-177: it stops the mic stream and opens it again, then `CMD_SET_AUDIO_DEVICE OPERATOR done`. There is no second `I/Q OPEN OK` in either log.

## Servers right now

Running. Not stopped after the check.

```
56797 /home/stew/mscc/sdrcore-recv
56819 /home/stew/mscc/sdrcore-trans
56841 /home/stew/mscc/ms-sdr
```

`pgrep -a 'MSCC.Avalonia|MSCC-AV'` printed nothing. No client was started. No Connect.

Before the install, `mscc status` and `pgrep -a 'ms-sdr|sdrcore'` showed no server running. That step recorded "no server was running".

`mscc start` printed those three pids and exited 0. The following `mscc status` printed `mscc 1.0.118`, `mscc-av 1.8.0-5`, `ms-sdr 3.217`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`, and all three servers running. Its summary text was `FAIL=2` (`Operator speaker` and `Operator mic`: no PortAudio device matches `HD-Audio Generic: ALC3227 Analog`). The shell exit of that `mscc status` was 0. The open lines above name that same ALC3227 device and did not log `FAILED`.

## git status --short

Empty. The six source files are committed. No mode change on `source/servers-linux/build/build-portaudio-deb.sh` (`100644`, worktree `-rw-r--r--`).

## Resume that got this far

HEAD at the start of the resume was `36cc88d` `cmd-145: stop report`. `HEAD~1` was `483e8ed` `cmd-145: brief - port keep-I/Q-open audio switch fix to servers-linux`. `git status -sb` was `## main...origin/main [ahead 2]` and not behind. The six edited files were the only dirty paths.

Build, from the repo root, the three lines named for this resume:

```
chmod u+x source/servers-linux/build/build-portaudio-deb.sh
bash ./source/servers-linux/build/build-servers-deb.sh
chmod 644 source/servers-linux/build/build-portaudio-deb.sh
```

The script exited 0. Warning lines: `ms-sdr: 8 warnings`, `recv: 18 warnings`, `trans: 19 warnings`. `arch: x86-64 OK`. Output: `testing/amd64/mscc_1.0.118_amd64.deb`, size `1265968` bytes, sha256 `daaa97df05e08551de4d67b6ba07ec0d29632316d8ba1d1781a4ca84a32703f4`.

`dpkg-deb -f`: `mscc`, `1.0.118`, `amd64`. Packed `strings`: `MSCC-VERSION ms-sdr 3.217`, `@MSCC-VERSION sdrcore-recv 3.161`, `@MSCC-VERSION sdrcore-trans 3.168`. `readelf -h` Machine on all three: `Advanced Micro Devices X86-64`. `readelf -d` on recv and trans: `RUNPATH` `/usr/local/lib`. `/tmp/cmd145-x` was deleted. `git status --short` after the build was still only the six source files.

Code commit: `77219970f1a92947ce38fd5764c2c1d53559590a` `cmd-145: keep I/Q streams open across audio switches (Ubuntu recv 3.161, trans 3.168, mscc 1.0.118)`. `git diff --stat`: 6 files, 501 insertions, 650 deletions. Control change is `Version: 1.0.117` to `Version: 1.0.118` only.

Password prompt shown: `2026-12-12 13:37:55 EST`. `pkexec apt install -y` of `/home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc_1.0.118_amd64.deb` exited 0. apt upgraded `mscc` from 1.0.117 to 1.0.118. debconf had no tty and fell back to Noninteractive. `apt autoremove` was not run. The package `postinst` reported servers were not running, left `~/.local/mscc` untouched, and ran its own virtual-audio setup.

After install:

```
mscc 1.0.118 amd64 install ok installed
mscc-av 1.8.0-5 amd64 install ok installed
```

`strings` on `/usr/share/mscc/binaries/` and on `$HOME/mscc/` for all three: `MSCC-VERSION ms-sdr 3.217`, `sdrcore-recv 3.161`, `sdrcore-trans 3.168`. sha256 of `$HOME/mscc/sdrcore-recv` equals `/usr/share/mscc/binaries/sdrcore-recv` (`69ead43d048e9040d1a3a254548d33cc5f8189391d70beed8a60c560e4c32b23`). Same for trans (`84dbc8bfe67b32b8a633ce3be48825147a41919430a1e145fcd27563eee68723`). `ldd` on both shows `libportaudio.so.2 => /usr/local/lib/libportaudio.so.2`.

The step 8 `ls -la --time-style=full-iso` of `~/.local/mscc/*.ini`, `~/.config/MSCC`, and `~/.config/MSCC-AV` matched the step 0 listing, including every timestamp. `pactl list cards short` (read only):

```
59	alsa_card.pci-0000_00_01.1	alsa
60	alsa_card.pci-0000_00_14.2	alsa
632	alsa_card.usb-www.multus-sdr.com_Multus_IQ_0904032824220D10-01	alsa
```

The radio was present (`lsusb` `16c0:05dc`, `arecord -l` card `IQ [Multus IQ]`), so the servers were started.

## Not done

Step 10. `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` is still there. `testing/amd64/mscc_1.0.118_amd64.deb` was not copied into `releases/ubuntu-amd64/`. No `.deb` was `git add`ed. `README.md`, `INSTALL.md`, `CHANGELOG.md`, and `kit-versions.md` were not edited.

No pull, no merge, no rebase, no push. No MSCC-AV launch. No Connect. No command sent to the servers by hand. `~/mscc` was written only by the deb install and by `mscc start`. No `kill`, `pkill`, or `systemctl` from this order on an MSCC process.
