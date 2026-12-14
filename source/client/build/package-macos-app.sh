#!/bin/bash
# Wrap a publish-osx.sh output into MSCC-AV.app, sign it, and make a DMG.
#   ./package-macos-app.sh [arm64|x64]
# Env (optional):
#   SIGN_ID="Developer ID Application: ... (TEAMID)"   default: first Developer ID in keychain, else ad-hoc
#   NOTARY_PROFILE=<notarytool keychain profile>          set to notarize and staple the DMG
#   BUNDLE_ID=com.kc9kko.MSCC-AV
set -Eeuo pipefail
trap 'echo "package-macos-app.sh: FAILED at line $LINENO: $BASH_COMMAND" >&2' ERR
ARCH="${1:-arm64}"
BUILD="$(cd "$(dirname "$0")" && pwd)"
CLIENT="$(dirname "$BUILD")"
PUB="$CLIENT/publish/osx-$ARCH-sc"
[[ -x "$PUB/MSCC-AV" ]] || { echo "Run ./publish-osx.sh $ARCH first ($PUB/MSCC-AV missing)" >&2; exit 1; }
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$CLIENT/src/MSCC.Avalonia/MSCC.Avalonia.csproj" | head -1)
KIT=$(sed -n 's/^kit=//p' "$CLIENT/kit-versions.md" | head -1)
BUNDLE_ID="${BUNDLE_ID:-com.kc9kko.MSCC-AV}"
OUTDIR="$CLIENT/publish/macos-$ARCH"
APP="$OUTDIR/MSCC-AV.app"
rm -rf "$OUTDIR"; mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

echo "== copy app ($VERSION, kit $KIT)"
cp -R "$PUB/." "$APP/Contents/MacOS/"

echo "== bundle PortAudio"
PA=""
for p in /opt/homebrew/opt/portaudio/lib/libportaudio.2.dylib /usr/local/opt/portaudio/lib/libportaudio.2.dylib; do
  [[ -e "$p" ]] && { PA="$p"; break; }
done
if [[ -n "$PA" ]]; then
  cp -L "$PA" "$APP/Contents/MacOS/libportaudio.2.dylib"
  chmod u+w "$APP/Contents/MacOS/libportaudio.2.dylib"
  install_name_tool -id @loader_path/libportaudio.2.dylib "$APP/Contents/MacOS/libportaudio.2.dylib"
else
  echo "  WARNING: brew install portaudio - Remote Audio needs libportaudio.2.dylib" >&2
fi

echo "== icon"
# macOS icon (1024 px: meter, VFO and waterfall); falls back to the shared artwork.
ICON_SRC="$CLIENT/packaging/mscc-av/icons/mscc-av-256.png"
[[ -e "$CLIENT/src/MSCC.Avalonia/Assets/mscc-ui.png" ]] && ICON_SRC="$CLIENT/src/MSCC.Avalonia/Assets/mscc-ui.png"
[[ -e "$BUILD/macos/MSCC-AV-icon-1024.png" ]] && ICON_SRC="$BUILD/macos/MSCC-AV-icon-1024.png"
ISET="$OUTDIR/MSCC-AV.iconset"; mkdir -p "$ISET"
for s in 16 32 128 256 512; do
  sips -z $s $s "$ICON_SRC" --out "$ISET/icon_${s}x${s}.png" >/dev/null
  sips -z $((s*2)) $((s*2)) "$ICON_SRC" --out "$ISET/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$ISET" -o "$APP/Contents/Resources/MSCC-AV.icns" && rm -rf "$ISET"

echo "== Info.plist"
cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>MSCC-AV</string>
  <key>CFBundleDisplayName</key><string>MSCC-AV</string>
  <key>CFBundleIdentifier</key><string>$BUNDLE_ID</string>
  <key>CFBundleExecutable</key><string>MSCC-AV</string>
  <key>CFBundleIconFile</key><string>MSCC-AV</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>CFBundleGetInfoString</key><string>MSCC-AV $VERSION (kit $KIT) for Multus SDR radios</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSMicrophoneUsageDescription</key><string>MSCC-AV sends your microphone to the radio (Remote Audio) and the MSCC servers capture radio I/Q from the USB audio device.</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
</dict></plist>
PLIST

echo "== sign"
ENT="$BUILD/macos/MSCC-AV.entitlements"
if [[ -z "${SIGN_ID:-}" ]]; then
  IDS=$(security find-identity -v -p codesigning 2>/dev/null || true)
  SIGN_ID=$(printf '%s\n' "$IDS" | sed -n 's/.*"\(Developer ID Application:[^"]*\)".*/\1/p' | sed -n 1p)
fi
if [[ -n "${SIGN_ID:-}" ]]; then
  echo "  identity: $SIGN_ID"
  echo "  (if macOS shows a keychain prompt for codesign, enter your login password and click Always Allow)"
  # Inside-out: EVERY file in MacOS/ (dylibs and the .NET .dll/.json files too: codesign treats
  # them as subcomponents of the main executable), then the executable, then the bundle.
  echo "  signing $(find "$APP/Contents/MacOS" -type f ! -name MSCC-AV | wc -l | tr -d ' ') files ..."
  find "$APP/Contents/MacOS" -type f ! -name MSCC-AV -print0 |
    while IFS= read -r -d '' f; do
      out=$(codesign --force --timestamp --options runtime --entitlements "$ENT" -s "$SIGN_ID" "$f" 2>&1) \
        || { echo "$out" >&2; echo "codesign failed: $f" >&2; exit 1; }
    done
  codesign --force --timestamp --options runtime --entitlements "$ENT" -s "$SIGN_ID" "$APP/Contents/MacOS/MSCC-AV"
  codesign --force --timestamp --options runtime --entitlements "$ENT" -s "$SIGN_ID" "$APP"
else
  echo "  no Developer ID found - ad-hoc signing (runs on this Mac only)"
  codesign --force --deep -s - "$APP"
fi
codesign --verify --deep --strict --verbose=1 "$APP"

echo "== DMG"
DMG="$OUTDIR/MSCC-AV-$VERSION-$KIT-macos-$ARCH.dmg"
STAGE="$OUTDIR/dmg"; mkdir -p "$STAGE"; cp -R "$APP" "$STAGE/"; ln -s /Applications "$STAGE/Applications"
# Sanitized documents only (docs/macos/). Full copies live in docs/macos/private/ (git-ignored).
REPO="$(cd "$CLIENT/../.." && pwd)"
PUBDOCS="$REPO/docs/macos"
PATTERNS="$PUBDOCS/private/redact-patterns.txt"
for doc in README-First.md multus-mscc.pdf; do
  if [[ ! -f "$PUBDOCS/$doc" ]]; then
    echo "  WARNING: $PUBDOCS/$doc missing - not in the DMG" >&2
    continue
  fi
  if [[ "$doc" == *.md && -s "$PATTERNS" ]] && grep -n -F -f "$PATTERNS" "$PUBDOCS/$doc" >&2; then
    echo "  ERROR: $doc still contains a private identifier (lines above) - not packaging" >&2
    exit 1
  fi
  cp "$PUBDOCS/$doc" "$STAGE/$doc"
  echo "  added $doc (sanitized copy)"
done
hdiutil create -volname "MSCC-AV $VERSION" -srcfolder "$STAGE" -ov -format UDZO "$DMG" >/dev/null
rm -rf "$STAGE"
[[ -n "${SIGN_ID:-}" ]] && codesign --force --timestamp -s "$SIGN_ID" "$DMG"
if [[ -n "${NOTARY_PROFILE:-}" && -n "${SIGN_ID:-}" ]]; then
  echo "== notarize"
  xcrun notarytool submit "$DMG" --keychain-profile "$NOTARY_PROFILE" --wait
  xcrun stapler staple "$DMG"
fi
echo
echo "App: $APP"
echo "DMG: $DMG"
