#!/bin/bash
# Install the Ubuntu kit from this folder: the servers package (mscc_*_amd64.deb)
# and the MSCC-AV client package (mscc-av_*_amd64.deb; mscc-av replaces
# mscc-avalonia on install). INSTALL.md describes the same two apt lines.
#
# apt's _apt user cannot read files under a typical $HOME, so this script copies
# the .deb files to a world-readable temp folder first. That avoids the notice
#   "Download is performed unsandboxed as root as file ... couldn't be accessed by user '_apt'".
#
# Usage (from this folder, as your normal user, not root):
#   chmod +x install-mscc.sh
#   ./install-mscc.sh                 # install both packages
#   ./install-mscc.sh --reinstall     # same versions again: run the post-install step again
#   ./install-mscc.sh --servers-only  # skip the client package
#
set -euo pipefail

REINSTALL=0
SERVERS_ONLY=0
for a in "$@"; do
  case "$a" in
    --reinstall|-r) REINSTALL=1 ;;
    --servers-only) SERVERS_ONLY=1 ;;
    -h|--help) echo "Usage: $0 [--reinstall] [--servers-only]" >&2; exit 0 ;;
    *) echo "ERROR: unknown argument: $a" >&2; exit 1 ;;
  esac
done

if [[ "$(id -u)" -eq 0 ]]; then
  echo "ERROR: run as your normal user (not root). The script uses sudo." >&2
  exit 1
fi

newest() {
  ls -1 $1 2>/dev/null | sort -V | tail -1 || true
}

SERVERS_DEB="$(newest 'mscc_*_amd64.deb')"
CLIENT_DEB="$(newest 'mscc-av_*_amd64.deb')"
if [[ -z "$CLIENT_DEB" ]]; then
  CLIENT_DEB="$(newest 'mscc-avalonia_*_amd64.deb')"
fi
if [[ -z "$SERVERS_DEB" ]]; then
  echo "ERROR: no mscc_*_amd64.deb in $(pwd). Run this script from the kit folder." >&2
  exit 1
fi
if [[ "$SERVERS_ONLY" -eq 0 && -z "$CLIENT_DEB" ]]; then
  echo "ERROR: no mscc-av_*_amd64.deb in $(pwd). Use --servers-only to skip the client." >&2
  exit 1
fi

STAGING="$(mktemp -d /tmp/mscc-apt-install-XXXXXX)"
cleanup() { rm -rf "$STAGING"; }
trap cleanup EXIT
chmod 755 "$STAGING"

FILES=("$STAGING/$(basename "$SERVERS_DEB")")
cp -f "$SERVERS_DEB" "${FILES[0]}"
if [[ "$SERVERS_ONLY" -eq 0 ]]; then
  FILES+=("$STAGING/$(basename "$CLIENT_DEB")")
  cp -f "$CLIENT_DEB" "${FILES[1]}"
fi
chmod 644 "${FILES[@]}"

echo "mscc kit installer"
echo "  servers: $SERVERS_DEB"
if [[ "$SERVERS_ONLY" -eq 0 ]]; then echo "  client:  $CLIENT_DEB"; fi
echo "  reinstall: $REINSTALL"
echo

sudo apt update
if [[ "$REINSTALL" -eq 1 ]]; then
  sudo apt install --reinstall -y "${FILES[@]}"
else
  sudo apt install -y "${FILES[@]}"
fi

echo
echo "Install finished. Next steps (in order):"
echo "  1. Log out and back in (or reboot): this enables the groups and the virtual digi audio service."
echo "  2. Run MSCC Init: digi speaker = VirtualA, digi mic = VirtualB.monitor."
echo "  3. mscc start"
echo "  4. Start MSCC-AV and Connect to 127.0.0.1 port 8888."
