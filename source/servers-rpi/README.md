# Pi servers (arm64)

This is Stew's Pi source. He will edit it. Ron's Pi 2W / Orange Pi work is pulled over only when it is finished and Stew decides.

Current ms-sdr is 3.227. Inner folder names stay as they are (`ms-sdr-linux`, `mscc-deb`, `mscc-binaries`, and the rest). Do not fold this tree into `source/servers-linux/`.

Test kits go to `testing/arm64/`. Copy a stable kit to `releases/pi-arm64/` later. There is no Zero kit folder yet; a Zero build also writes `testing/arm64/` until one is shipped.

Shack does not build debs.

| Path | Role |
|------|------|
| `ms-sdr-linux/` | Command hub |
| `SDRcore-recv-linux/` / `SDRcore-trans-linux/` | RX / TX DSP |
| `mscc-deb/` / `mscc-binaries/` | `mscc_*_arm64.deb` (AArch64 ELFs) |
| `mscc-zero/` | Zero 2 W package helper |
| `mscc-init-gui/` / `mscc-init-linux/` / `mscc-init-files-linux/` | Init |
| `mscc-portaudio/` | Pulse+ALSA PortAudio for the Pi |
| `tty0tty-master/` | CAT null-modem |
| `build/cross-arm64.sh` | Cross-build on an Ubuntu laptop (do not run on Shack) |

On the Pi:

```bash
cd source/servers-rpi/SDRcore-recv-linux && make clean && make
cd ../SDRcore-trans-linux && make clean && make
cd ../ms-sdr-linux && make clean && make
```

Longer checklist: [`mscc-deb/BUILD-SERVERS-ON-PI.md`](mscc-deb/BUILD-SERVERS-ON-PI.md).
