#!/usr/bin/env bash
# Build mscc_<version>_amd64.deb for Ubuntu / Debian PCs.
#
#   ./source/servers-linux/build/build-servers-deb.sh
#   -> testing/amd64/mscc_<version>_amd64.deb
#
# The packager is the owned copy in source/servers-linux/packaging/mscc/.
# This script compiles the Ubuntu servers and applies the amd64 substitutions
# to a work copy of that packager. It does not call the Pi tree.
# Shack does not run this. Build it on an x86_64 Ubuntu machine.
# version.h is not bumped. Package Version stays the control file's number.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
REPO="$HERE"
while [[ "$REPO" != "/" && -n "$REPO" ]]; do
  if [[ -d "$REPO/.git" && -d "$REPO/factory" ]]; then
    break
  fi
  REPO="$(dirname "$REPO")"
done
if [[ ! -d "$REPO/.git" || ! -d "$REPO/factory" ]]; then
  echo "ERROR: repo root not found from $HERE" >&2
  exit 1
fi

SERVERS="$REPO/source/servers-linux"
PKG_DIR="$SERVERS/packaging/mscc"
PKG_SCRIPT="$PKG_DIR/build-deb.sh"
PKG_CONTROL="$PKG_DIR/packaging/DEBIAN/control"
BOOTLOADER_SRC="$REPO/source/firmware/programmers/debian/psoc-usb-bootload"
OUT_DIR="$REPO/testing/amd64"

[[ "$(uname -m)" == "x86_64" ]] || { echo "ERROR: build the amd64 package on an x86_64 PC" >&2; exit 1; }
for t in dpkg-deb python3 make gcc readelf; do
  command -v "$t" >/dev/null || { echo "ERROR: $t missing" >&2; exit 1; }
done

VERSION="$(sed -n 's/^Version:[[:space:]]*//p' "$PKG_CONTROL" | head -1 | tr -d '\r')"
[[ -n "$VERSION" ]] || { echo "ERROR: no Version in $PKG_CONTROL" >&2; exit 1; }
mkdir -p "$OUT_DIR"
OUT="$OUT_DIR/mscc_${VERSION}_amd64.deb"

WORK="$(mktemp -d "${TMPDIR:-/tmp}/mscc-deb-amd64-XXXXXX")"
trap 'rm -rf "$WORK"' EXIT
BIN="$WORK/binaries"
mkdir -p "$BIN" "$WORK/src" "$WORK/pa"

echo "=== mscc amd64 .deb (owned packager, control $VERSION) ==="
echo "  work: $WORK"
echo "  out:  $OUT"

echo "--- PortAudio"
MSCC_PA_OUT_DIR="$WORK/pa" "$HERE/build-portaudio-deb.sh" > "$WORK/portaudio.log" 2>&1 \
  || { tail -30 "$WORK/portaudio.log" >&2; echo "ERROR: PortAudio build failed" >&2; exit 1; }
PA_DEB="$(ls -1 "$WORK/pa"/mscc-portaudio_*_amd64.deb | tail -1)"
PA_ROOT="$WORK/pa/root"
dpkg-deb -x "$PA_DEB" "$PA_ROOT"
echo "  $(basename "$PA_DEB")"

echo "--- servers"
for t in ms-sdr recv trans; do
  cp -a "$SERVERS/$t" "$WORK/src/"
  make -C "$WORK/src/$t" BINDIR="$BIN" clean > /dev/null 2>&1 || true
done
# Build the ms-sdr target directly so bump-version does not run.
make -C "$WORK/src/ms-sdr" BINDIR="$BIN" "$BIN/ms-sdr" > "$WORK/ms-sdr.log" 2>&1 \
  || { tail -30 "$WORK/ms-sdr.log" >&2; exit 1; }
for t in recv trans; do
  make -C "$WORK/src/$t" PORTAUDIO=mscc PORTAUDIO_PREFIX="$PA_ROOT/usr/local" \
       PORTAUDIO_RPATH=/usr/local/lib BINDIR="$BIN" > "$WORK/$t.log" 2>&1 \
    || { tail -30 "$WORK/$t.log" >&2; exit 1; }
done
cp -a "$BOOTLOADER_SRC" "$WORK/src/psoc-bootloader"
make -C "$WORK/src/psoc-bootloader" clean > /dev/null 2>&1 || true
make -C "$WORK/src/psoc-bootloader" > "$WORK/psoc-bootloader.log" 2>&1 \
  || { tail -30 "$WORK/psoc-bootloader.log" >&2; exit 1; }
install -m 755 "$WORK/src/psoc-bootloader/psoc-bootloader" "$BIN/psoc-bootloader"
for f in mscc.sh mscc-status-report; do
  tr -d '\r' < "$SERVERS/helpers/$f" > "$BIN/$f"
  chmod 755 "$BIN/$f"
done
for b in ms-sdr recv trans; do
  echo "  $b: $(grep -c 'warning:' "$WORK/$b.log" || true) warnings"
done
for b in sdrcore-recv sdrcore-trans; do
  readelf -d "$BIN/$b" | grep -qE '(RPATH|RUNPATH).*/usr/local/lib' \
    || { echo "ERROR: $b has no rpath /usr/local/lib" >&2; exit 1; }
done
MS_VER="$(awk '$2=="VERSION_MAJOR"{a=$3} $2=="VERSION_MINOR"{b=$3} END{print a"."b}' "$SERVERS/ms-sdr/source/version.h")"
echo "  ms-sdr version (not bumped): $MS_VER"

# Payload-shaped folder for the packager.
# PSoC, keyer, and Black Pill come from source/firmware/.
PAYLOAD="$WORK/payload"
mkdir -p "$PAYLOAD"
FW="$REPO/source/firmware/radio-psoc"
copy_radio() {
  local product="$1" tree="$2" prefix="$3" rel=""
  if [[ -d "$FW/$tree/release" ]]; then
    rel="$FW/$tree/release"
  elif [[ -d "$FW/$tree/Release" ]]; then
    rel="$FW/$tree/Release"
  else
    echo "ERROR: no release folder for $tree" >&2
    exit 1
  fi
  local dest="$PAYLOAD/PSoC Firmware/$product"
  mkdir -p "$dest"
  install -m 644 "$rel/${prefix}.cyacd" "$rel/${prefix}.hex" "$dest/"
}
copy_radio "Geminus-legacy" "Geminus-Legacy" "Geminus-Legacy-5.154"
copy_radio "Geminus-MKII" "Geminus-MKII" "Geminus-MKII-2.156"
copy_radio "Proficio-legacy" "Proficio-Ultimus-Legacy" "Proficio-Legacy-1.237"
copy_radio "Ultimus-Legacy" "Proficio-Ultimus-Legacy" "Ultimus-Legacy-6.237"
copy_radio "Proficio-MKII-ATU" "Proficio-Ultimus-MKII-ATU" "Proficio-MKII-ATU-4.247"
copy_radio "Ultimus-MKII-ATU" "Proficio-Ultimus-MKII-ATU" "Ultimus-MKII-ATU-7.247"
copy_radio "Proficio-MKII-PTT" "Proficio-Ultimus-MKII-PTT" "Proficio-MKII-PTT-3.246"
copy_radio "Ultimus-MKII-PTT" "Proficio-Ultimus-MKII-PTT" "Ultimus-MKII-PTT-8.246"
mkdir -p "$PAYLOAD/Keyer Firmware"
install -m 644 \
  "$REPO/source/firmware/keyer/Release/Keyer-MCU-app-20261126.hex" \
  "$REPO/source/firmware/keyer/Release/Keyer-MCU-full-20261126.hex" \
  "$PAYLOAD/Keyer Firmware/"
mkdir -p "$PAYLOAD/Black Pill Firmware"
cp -a "$REPO/source/firmware/black-pill/"*.bin "$PAYLOAD/Black Pill Firmware/"
find "$PAYLOAD" -type f \( -name '*.cyacd' -o -name '*.hex' \) -print0 |
  while IFS= read -r -d '' f; do
    sed -i 's/\r$//; s/$/\r/' "$f"
  done

python3 - "$PKG_CONTROL" "$WORK/control" <<'EOF'
import sys
s = open(sys.argv[1], encoding="utf-8").read().replace("\r\n", "\n")
subs = [
    ("Architecture: arm64", "Architecture: amd64"),
    ("linux-headers-rpi-v8 | linux-headers-rpi-2712", "linux-headers-generic"),
    ("Description: MSCC stack for Multus/Proficio on Raspberry Pi OS (64-bit)",
     "Description: MSCC stack for Multus/Proficio on Ubuntu / Debian PC (amd64)"),
    (" Supported platform: Raspberry Pi OS 64-bit on Pi 4 / Pi 5 only.\n Not intended for other Linux distributions.\n",
     " Supported platform: Ubuntu / Debian on x86-64 PCs. Same contents and version as\n the Raspberry Pi package mscc_<version>_arm64.deb, built for amd64.\n"),
    (" Kernel headers (linux-headers-rpi-v8 or rpi-2712) needed for tty0tty.",
     " Kernel headers (linux-headers-generic) needed for tty0tty."),
]
for a, b in subs:
    if s.count(a) != 1:
        sys.exit(f"ERROR: control file changed, update build-servers-deb.sh: {a[:60]!r}")
    s = s.replace(a, b)
open(sys.argv[2], "w", encoding="utf-8").write(s)
EOF

python3 - "$PKG_SCRIPT" "$WORK/build-deb-amd64.sh" <<'EOF'
import sys
s = open(sys.argv[1], encoding="utf-8").read().replace("\r\n", "\n")
subs = [
    ('ROOT="$(cd "$(dirname "$0")" && pwd)"', 'ROOT="$MSCC_PKG_DIR"'),
    ("grep -qi 'AArch64\\|ARM aarch64'", "grep -qi 'X86-64\\|x86-64'"),
    ('echo "  arch:    AArch64 OK"', 'echo "  arch:    x86-64 OK"'),
    ('need_file "$STAGE/pa/usr/local/lib/libportaudio.so.19.8"',
     'need_file "$STAGE/pa/usr/local/lib/libportaudio.so.2"'),
    ('PKG="$STAGE/packaging"\n', 'PKG="$STAGE/packaging"\ncp "$MSCC_AMD64_CONTROL" "$PKG/DEBIAN/control"\n'),
]
for a, b in subs:
    if s.count(a) != 1:
        sys.exit(f"ERROR: owned packager changed, update build-servers-deb.sh: {a[:60]!r}")
    s = s.replace(a, b)
open(sys.argv[2], "w", encoding="utf-8").write(s)
EOF
chmod 755 "$WORK/build-deb-amd64.sh"

echo "--- package (owned build-deb.sh)"
export MSCC_PKG_DIR="$PKG_DIR"
export MSCC_AMD64_BIN="$BIN"
export MSCC_AMD64_OUT="$OUT"
export MSCC_AMD64_PA_DEB="$PA_DEB"
export MSCC_AMD64_CONTROL="$WORK/control"
export MSCC_PAYLOAD="$PAYLOAD"
export TMPDIR="$WORK"
bash "$WORK/build-deb-amd64.sh" > "$WORK/package.log" 2>&1 \
  || { tail -40 "$WORK/package.log" >&2; echo "ERROR: package build failed" >&2; exit 1; }
grep -E '^  (firmware|keyer|portaudio|mscc-init|mscc-volume|flash-tools|arch):' "$WORK/package.log" || true

[[ "$(dpkg-deb -f "$OUT" Architecture)" == "amd64" ]] || { echo "ERROR: package is not amd64" >&2; exit 1; }
echo
echo "OK: $OUT ($(du -h "$OUT" | cut -f1))"
echo "Install:  sudo apt install -y ./testing/amd64/mscc_${VERSION}_amd64.deb"
