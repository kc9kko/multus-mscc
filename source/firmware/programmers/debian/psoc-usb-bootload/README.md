# psoc-usb-bootload-linux (Ubuntu x86_64 copy)

Guide original: [`../../rpi/psoc-usb-bootload/`](../../rpi/psoc-usb-bootload/). Edit **this** tree for Ubuntu; do not change the Pi copy for laptop fixes.

`psoc-bootloader.gui` is the **GUI**. `psoc-bootloader` is the **C CLI** (`make`); it is gitignored and CPU-specific (x86-64 here, aarch64 on the Pi).

Upload Proficio / Omnia **application** firmware (`.cyacd`) over USB HID.

Same job as Windows `bootloader.exe`, simplified: **BOOT jumper + one command**.

| | |
|--|--|
| Device mode | BOOT jumper → Morse **LOADER** → HID **`04b4:b71d`** |
| File | Creator **`.cyacd`** |
| Binary | `./psoc-bootloader` |

## Build (Ubuntu x86_64)

```bash
sudo apt-get install -y build-essential libhidapi-dev libusb-1.0-0-dev
cd firmware-programmers/debian/psoc-usb-bootload   # from this repo root
make clean && make
```

`./source/servers-linux/build/install-local.sh all` also builds this CLI and installs it as `$HOME/mscc/psoc-bootloader`. Do not run that on Shack.

If link fails: `make LIBS="-lhidapi-hidraw -lusb-1.0"`

## Use

**CLI**

```bash
# 1. BOOT jumper on, power on (LOADER)
# 2. Stop ms-sdr
./psoc-bootloader /path/to/Proficio-MKII-PTT-YYYYMMDD.cyacd
# 3. Power off, remove jumper, power on
```

**GUI** (Windows USBBootloaderHost-style; needs `python3-tk`)

```bash
./psoc-bootloader.gui
# or after mscc install:  psoc-bootloader.gui
```

Load File → `.cyacd`, wait for **Connected** (`04b4:b71d`), Program.

Optional package **`mscc-firmware`** installs shipping `.cyacd`/`.hex` under `/usr/share/mscc/firmware/<RadioName>/`. Load File opens there when that folder exists; otherwise the status log warns and the dialog still works. Browse anywhere. Do not Program unless the BOOT jumper is on (LOADER `04b4:b71d`).

Optional udev (no sudo):

```text
# /etc/udev/rules.d/99-proficio-bootloader.rules
SUBSYSTEM=="usb", ATTR{idVendor}=="04b4", ATTR{idProduct}=="b71d", MODE="0666"
```

`sudo udevadm control --reload-rules && sudo udevadm trigger`

## License

- `cybootloaderutils/*` — Cypress Semiconductor (Creator EULA)
- `src/*`, `Makefile`, this README — project / Omnia-MSCC use
