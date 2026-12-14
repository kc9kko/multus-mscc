# MSCC on Ubuntu Desktop (x86_64)

**This is not the Raspberry Pi kit.** Pi operators: [`releases/pi-arm64/INSTALL.md`](releases/pi-arm64/INSTALL.md).

Verified on **Ubuntu 26.04.1**, kernel `7.0.0-31-generic` (`stew-HP-Notebook`).

Pi source in this repo is **`source/servers-rpi/`** (Stew edits it here).  
Ubuntu working copy is **`source/servers-linux/`**. Scripts: [`source/servers-linux/build/`](source/servers-linux/build/).

**Share kit:** [`releases/ubuntu-amd64/`](releases/ubuntu-amd64/) — the files in that folder today are `mscc_1.0.118_amd64.deb` and `mscc-av_1.8.0-5_amd64.deb` (mscc-av replaces mscc-avalonia on install). Operators who just want to run MSCC: use [`releases/ubuntu-amd64/INSTALL.md`](releases/ubuntu-amd64/INSTALL.md); this page is the build-from-source path. Changes: [`releases/ubuntu-amd64/CHANGELOG.md`](releases/ubuntu-amd64/CHANGELOG.md).  
Ubuntu kits: [`releases/ubuntu-amd64/`](releases/ubuntu-amd64/) (stable) and [`testing/amd64/`](testing/amd64/) (test).

Do **not** `apt install` an `*_arm64.deb` on this PC. Do **not** install `pulseaudio` (PipeWire is already the audio server). Do **not** copy `$HOME/mscc` binaries into `source/servers-rpi/mscc-binaries/` (that folder is AArch64 for the Pi `.deb`). The Ubuntu `mscc` servers kit replaces the old `mscc-init-gui` package.

---

## 1. Prerequisites

```bash
sudo apt update
sudo apt install -y \
  build-essential g++ git dpkg-dev \
  libusb-1.0-0-dev \
  libhidapi-dev \
  libhidapi-libusb0 \
  pkg-config \
  libportaudio2 \
  portaudio19-dev \
  pulseaudio-utils \
  python3-tk \
  python3-pyaudio \
  python3-usb \
  linux-headers-generic

sudo usermod -aG dialout,audio "$USER"
```

Log out and back in. `id -nG` must include `dialout`, `audio`, and `plugdev`.

Check: `pactl info` should say **PulseAudio (on PipeWire …)**.

The current Ubuntu kit folder is [`releases/ubuntu-amd64/`](releases/ubuntu-amd64/). A separate PortAudio `.deb` is not in that folder today. Do **not** install the Pi `*_arm64` PortAudio package.

---

## 2. Build servers (x86_64)

From the repo root:

```bash
./source/servers-linux/build/install-local.sh all
```

That compiles `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `mscc-init`, and `psoc-bootloader` into **`$HOME/mscc`**, copies start/stop helpers, and installs user menu entries (Start / Stop / Status / Firmware). Audio link is `PORTAUDIO=mscc` (rpath `/usr/local`). Shack does not run this script.

Details: [`source/servers-linux/README.md`](source/servers-linux/README.md).

Seed config only if `~/.local/mscc` is missing or empty:

```bash
mkdir -p "$HOME/.local/mscc"
cp -a source/servers-linux/init-files/. "$HOME/.local/mscc/"
```

Enable digi sinks:

```bash
mkdir -p "$HOME/.config/systemd/user"
cat > "$HOME/.config/systemd/user/mscc-virtual-audio.service" << 'EOF'
[Unit]
Description=MSCC virtual digi audio (Pulse/PipeWire VirtualA/B)
After=pipewire.service pipewire-pulse.service sound.target
Wants=pipewire.service

[Service]
Type=oneshot
ExecStart=%h/mscc/mscc-virtual-audio.sh
RemainAfterExit=yes

[Install]
WantedBy=default.target
EOF
systemctl --user daemon-reload
systemctl --user enable --now mscc-virtual-audio.service
pactl list short sinks | grep Virtual
```

---

## 3. tty0tty, udev, PATH, Init GUI (root)

Skip the Pi AudioInjector `dtoverlay`. Build tty0tty in `/tmp` so the repo stays clean.

```bash
sudo bash -s << 'EOF'
set -euo pipefail
MSCC="$(pwd)"                    # run from this repo (multus-mscc)
USER_MSCC="/home/${SUDO_USER:-$USER}/mscc"

STAGE=/tmp/tty0tty-mscc-$$
cp -a "$MSCC/source/servers-linux/tty0tty/module" "$STAGE"
make -C "$STAGE"
make -C "$STAGE" install
rm -rf "$STAGE"

install -m 644 "$MSCC/source/servers-linux/udev/99-proficio.rules" \
  /etc/udev/rules.d/99-proficio.rules
udevadm control --reload-rules
udevadm trigger

mkdir -p /usr/local/bin
ln -sfn "$USER_MSCC/mscc.sh"                /usr/local/bin/mscc
ln -sfn "$USER_MSCC/mscc-init"              /usr/local/bin/mscc-init
ln -sfn "$USER_MSCC/psoc-bootloader"             /usr/local/bin/psoc-bootloader
ln -sfn "$USER_MSCC/psoc-bootloader.gui"         /usr/local/bin/psoc-bootloader.gui
ln -sfn "$USER_MSCC/mscc-virtual-audio.sh"  /usr/local/bin/mscc-virtual-audio
EOF
```

`/dev/tnt0` should be `crw-rw---- root dialout`.

---

## 4. Install MSCC-AV (amd64 `.deb`)

```bash
sudo apt install -y ./releases/ubuntu-amd64/mscc-av_1.8.0-5_amd64.deb
```

Menu **MSCC UI**, or `mscc-ui`. Default host **127.0.0.1** port **8888**.

Rebuild later (does not touch the Pi arm64 UI):

```bash
pwsh -NoProfile -File source/client/build/publish-linux-x64.ps1
pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64
```

Needs a user-local **.NET 9** SDK at `$HOME/.dotnet` (Ubuntu 26.04 apt has SDK 10; the project stays net9.0).

---

## 5. First run

1. **MSCC Init** (`mscc-init-gui`) — pick **this PC’s** speaker and mic. Digi stays VirtualA / VirtualB.monitor. Pulse or ALSA operator devices both work; Proficio I/Q stays on the radio USB device.
2. **MSCC Start**
3. **MSCC UI** — Connect `127.0.0.1:8888`
4. **MSCC Status** if something fails — logs: `~/.local/mscc/*.log`

Everyday:

```bash
mscc start
mscc status
mscc stop
```

---

## Pi path

On the Pi (`source/servers-rpi/`):

```bash
cd source/servers-rpi/SDRcore-recv-linux && make clean && make
# … trans, ms-sdr
```

Optional: build Pi binaries **on an Ubuntu laptop** without replacing `$HOME/mscc` (do not run this on Shack):

```bash
./source/servers-rpi/build/cross-arm64.sh prereqs --install
./source/servers-rpi/build/cross-arm64.sh build
./source/servers-rpi/build/cross-arm64.sh stage
./source/servers-rpi/build/cross-arm64.sh deb
```

`source/servers-rpi/mscc-deb/build-deb.sh` refuses non-AArch64 server ELFs. Test kits go to `testing/arm64/`.
