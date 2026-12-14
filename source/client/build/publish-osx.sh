#!/bin/bash
# Publish MSCC-AV for macOS (self-contained). Modeled on publish-linux-arm64.ps1.
#   ./publish-osx.sh            # arm64 (Apple Silicon)
#   ./publish-osx.sh x64        # Intel Mac
# Output (git-ignored): source/client/publish/osx-<arch>-sc
set -euo pipefail
ARCH="${1:-arm64}"
case "$ARCH" in arm64|x64) ;; *) echo "arch must be arm64 or x64" >&2; exit 1 ;; esac
BUILD="$(cd "$(dirname "$0")" && pwd)"
CLIENT="$(dirname "$BUILD")"
cd "$CLIENT"
command -v dotnet >/dev/null || { echo "Install the .NET 9 SDK: brew install --cask dotnet-sdk" >&2; exit 1; }
OUT="$CLIENT/publish/osx-$ARCH-sc"
echo "Building self-contained osx-$ARCH -> $OUT"
# MsccWindowsAudio=false: NAudio / RemoteAudio\Windows stay out; PortAudio path is used.
dotnet publish src/MSCC.Avalonia/MSCC.Avalonia.csproj \
  -c Release -r "osx-$ARCH" --self-contained true \
  -p:MsccWindowsAudio=false -p:UseAppHost=true \
  -o "$OUT"
echo "Done: $OUT"
echo "Next: ./package-macos-app.sh $ARCH"
