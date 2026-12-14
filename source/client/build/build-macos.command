#!/bin/bash
# Double-click in Finder (or run in Terminal): builds the MSCC servers and MSCC-AV for this Mac.
#   1. brew packages   2. servers -> ~/mscc   3. MSCC-AV.app + DMG under source/client/publish/
set -euo pipefail
BUILD="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$BUILD/../../.." && pwd)"
ARCH=$( [[ "$(uname -m)" == arm64 ]] && echo arm64 || echo x64 )
echo "multus-mscc macOS build ($ARCH) in $REPO"
command -v brew >/dev/null || { echo "Install Homebrew first: https://brew.sh" >&2; exit 1; }
brew list libusb >/dev/null 2>&1 || brew install libusb
brew list portaudio >/dev/null 2>&1 || brew install portaudio
brew list pkg-config >/dev/null 2>&1 || brew list pkgconf >/dev/null 2>&1 || brew install pkg-config
command -v dotnet >/dev/null || brew install --cask dotnet-sdk
make -C "$REPO/source/servers-macos" install
"$BUILD/publish-osx.sh" "$ARCH"
"$BUILD/package-macos-app.sh" "$ARCH"
open "$REPO/source/client/publish/macos-$ARCH/"
