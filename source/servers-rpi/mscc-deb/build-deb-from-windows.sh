#!/bin/bash
# Build the Pi mscc .deb from a Windows checkout, in WSL (Ron's PC).
#
# The package itself is made by build-deb.sh (same folder). This wrapper is only needed on
# Windows: it copies what build-deb.sh reads to /tmp (real Linux file modes), takes the CR out
# of text files (never firmware images: a CRLF postinst fails on the Pi), runs build-deb.sh
# there and copies the .deb back.
#
# On Linux (Pi, Ubuntu) just run ./build-deb.sh in this folder; no wrapper needed.
# Do not run this on Shack.
#
# Run from Windows:  wsl bash <repo>/source/servers-rpi/mscc-deb/build-deb-from-windows.sh [outdir]
# outdir (Linux path) defaults to <repo>/testing/arm64. An existing .deb is never overwritten.
set -euo pipefail

SCRIPT="$(cd "$(dirname "$0")" && pwd)"
# Repo root is the directory that contains .git and factory/.
W="$SCRIPT"
while [[ "$W" != "/" && -n "$W" ]]; do
  if [[ -d "$W/.git" && -d "$W/factory" ]]; then
    break
  fi
  W="$(dirname "$W")"
done
if [[ ! -d "$W/.git" || ! -d "$W/factory" ]]; then
  echo "ERROR: repo root not found from $SCRIPT" >&2
  exit 1
fi
OUTDIR="${1:-$W/testing/arm64}"
S=/tmp/mscc-src
PI="$W/source/servers-rpi"

rm -rf "$S"
mkdir -p "$S/source/servers-rpi/mscc-deb" "$S/source/firmware/programmers/rpi" "$S/source/firmware/keyer"
for d in mscc-binaries mscc-init-files-linux tty0tty-master mscc-portaudio mscc-init-gui mscc-volume; do
  cp -r "$PI/$d" "$S/source/servers-rpi/"
done
cp -r "$PI/mscc-deb/packaging" "$PI/mscc-deb/build-deb.sh" "$S/source/servers-rpi/mscc-deb/"
cp -r "$W/factory" "$S/"
cp -r "$W/source/firmware/programmers/rpi/stm32-flash" "$S/source/firmware/programmers/rpi/"
cp -r "$W/source/firmware/programmers/keyer-flash" "$S/source/firmware/programmers/"
cp -r "$W/source/firmware/radio-psoc" "$S/source/firmware/"
cp -r "$W/source/firmware/black-pill" "$S/source/firmware/"
cp -r "$W/source/firmware/keyer/Release" "$S/source/firmware/keyer/"

# strip CR from text files only (grep -I skips binaries; .hex / .cyacd left as they are)
grep -rIl --exclude=*.hex --exclude=*.cyacd $'\r' "$S" | while read -r f; do sed -i 's/\r$//' "$f"; done || true

(cd "$S/source/servers-rpi/mscc-deb" && bash ./build-deb.sh)

DEB="$(ls "$S"/testing/arm64/mscc_*_arm64.deb)"
mkdir -p "$OUTDIR"
if [[ -e "$OUTDIR/$(basename "$DEB")" ]]; then
  echo "NOT copied: $OUTDIR/$(basename "$DEB") already exists (bump Version in packaging/DEBIAN/control,"
  echo "or move the old file aside). Built file: $DEB"
  exit 1
fi
cp -v "$DEB" "$OUTDIR/"
