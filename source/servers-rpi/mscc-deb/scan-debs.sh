#!/bin/bash
# Virus check of the Pi packages before a release (Ron 2026-11-30), in any Linux shell
# with dpkg-deb (WSL, Ubuntu, a Pi):
#   bash source/servers-rpi/mscc-deb/scan-debs.sh testing/arm64/mscc_VER_arm64.deb
# Needs ClamAV (sudo apt install clamav; definitions: sudo freshclam). Scans each .deb as it is,
# then every file unpacked from it. Prints "no threats" and exits 0, or names what it found and
# exits 1 (then do not release; tell the owner). Nothing is uploaded anywhere.
set -euo pipefail
command -v clamscan >/dev/null || { echo "ERROR: clamscan not installed (sudo apt install clamav)" >&2; exit 2; }
[[ $# -ge 1 ]] || { echo "usage: scan-debs.sh <file.deb> [...]" >&2; exit 2; }
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
clamscan --version
bad=0
for deb in "$@"; do
    [[ -f "$deb" ]] || { echo "ERROR: no such file: $deb" >&2; exit 2; }
    name="$(basename "$deb")"
    dpkg-deb -R "$deb" "$work/$name"
    count="$(find "$work/$name" -type f | wc -l)"
    if clamscan --infected --no-summary "$deb" && clamscan --infected --no-summary -r "$work/$name"; then
        echo "$name: no threats ($count files)"
    else
        echo "$name: THREAT FOUND (see above)"
        bad=1
    fi
done
exit $bad
