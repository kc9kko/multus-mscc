#!/usr/bin/env bash
# Ubuntu x86_64 (this laptop) — special audio + icon install.
#
# Ron on the Pi does NOT use this. On the Pi:  cd TREE && make
# (default PORTAUDIO=mscc, rpath /usr/local).
#
# Cross-build Pi binaries on an Ubuntu laptop:
#   ./source/servers-rpi/build/cross-arm64.sh
#
#   ./source/servers-linux/build/install-local.sh all
#
# Audio:  PORTAUDIO=mscc  (rpath /usr/local — Ubuntu mscc-portaudio amd64)
# Icons:  ~/.local/share/applications
# Output: $HOME/mscc   (x86_64 — never copy these into source/servers-rpi/mscc-binaries/)
# Do not run this on Shack.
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
# Ubuntu x86 sources. Pi sources stay in source/servers-rpi.
LINUX="$REPO/source/servers-linux"
PORTAUDIO="mscc"
PA_PREFIX="/usr/local"
PA_RPATH="/usr/local/lib"
ICONS="user"
BINDIR="${MSCC_DIR:-$HOME/mscc}"
CLEAN=1
CMD=()

usage() {
  cat <<'EOF'
Usage: source/servers-linux/build/install-local.sh [options] <command...>

Ubuntu x86_64 only. Compiles source/servers-linux. Pi sources are separate.

Commands:
  show      print audio/icon parameters
  build     compile into $HOME/mscc (x86_64)
  helpers   copy mscc.sh, status-report, virtual-audio, desktop-ctl, psoc-bootloader.gui
  icons     user desktop Start / Stop / Status / Firmware
  all       build + helpers + icons
  package   build mscc_*_amd64.deb into testing/amd64/

Options:
  --portaudio distro|mscc   default: mscc (rpath /usr/local)
  --pa-prefix DIR           PortAudio prefix (default /usr/local)
  --pa-rpath DIR            rpath (default /usr/local/lib)
  --icons user|system       default: user
  --bindir DIR              default: $HOME/mscc
  --no-clean

Pi / arm64 (source/servers-rpi, not this script):
  On the Pi:  cd source/servers-rpi/SDRcore-recv-linux && make
  Cross:      ./source/servers-rpi/build/cross-arm64.sh
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --target)
      case "${2:-}" in
        ubuntu|x86|x86_64|amd64) shift 2 ;;
        pi|arm64)
          echo "ERROR: this script is Ubuntu x86 only." >&2
          echo "  Pi (Ron):  cd TREE && make" >&2
          echo "  arm64 on an Ubuntu laptop:  ./source/servers-rpi/build/cross-arm64.sh" >&2
          exit 2
          ;;
        *) echo "Unknown --target $2" >&2; exit 2 ;;
      esac
      ;;
    --portaudio) PORTAUDIO="${2:-}"; shift 2 ;;
    --pa-prefix) PA_PREFIX="${2:-}"; shift 2 ;;
    --pa-rpath) PA_RPATH="${2:-}"; shift 2 ;;
    --icons) ICONS="${2:-}"; shift 2 ;;
    --bindir) BINDIR="${2:-}"; shift 2 ;;
    --no-clean) CLEAN=0; shift ;;
    -h|--help) usage; exit 0 ;;
    show|build|helpers|icons|all) CMD+=("$1"); shift ;;
    package)
      echo "Packaging Ubuntu amd64 .deb into testing/amd64 (not the Pi binaries)." >&2
      exec "$HERE/build-servers-deb.sh"
      ;;
    *) echo "Unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
done

if [[ ${#CMD[@]} -eq 0 ]]; then
  CMD=(show)
fi

HOST="$(uname -m)"
if [[ "$HOST" != "x86_64" ]]; then
  echo "ERROR: mscc-linux.sh is for Ubuntu x86_64 (this machine is $HOST)." >&2
  echo "  On the Pi use:  make" >&2
  exit 1
fi

MAKE_PA=(PORTAUDIO="$PORTAUDIO" PORTAUDIO_PREFIX="$PA_PREFIX" PORTAUDIO_RPATH="$PA_RPATH" BINDIR="$BINDIR")
log() { echo "mscc-linux: $*"; }

cmd_show() {
  echo "host:       Ubuntu x86_64 (special path)"
  echo "cpu:        $HOST"
  echo "bindir:     $BINDIR"
  echo "audio:      PORTAUDIO=$PORTAUDIO  prefix=$PA_PREFIX  rpath=$PA_RPATH"
  echo "icons:      $ICONS"
  echo "repo:       $REPO"
  echo "sources:    $LINUX"
}

cmd_build() {
  mkdir -p "$BINDIR/logs"
  local t d
  for t in recv trans ms-sdr mscc-init psoc-usb-bootload; do
    log "build $t"
    d="$LINUX/$t"
    # Ubuntu PSoC flasher lives in source/firmware/programmers/ (2026-10-25)
    if [[ "$t" == psoc-usb-bootload ]]; then d="$REPO/source/firmware/programmers/debian/psoc-usb-bootload"; fi
    [[ "$CLEAN" -eq 1 ]] && make -C "$d" clean
    case "$t" in
      psoc-usb-bootload)
        make -C "$d"
        install -m 755 "$d/psoc-bootloader" "$BINDIR/psoc-bootloader"
        ;;
      ms-sdr)
        make -C "$LINUX/$t" BINDIR="$BINDIR"
        ;;
      *)
        make -C "$LINUX/$t" "${MAKE_PA[@]}"
        ;;
    esac
  done
  log "built x86_64 into $BINDIR"
  file "$BINDIR/ms-sdr"
  ldd "$BINDIR/sdrcore-recv" | grep -i portaudio || true
}

cmd_helpers() {
  mkdir -p "$BINDIR"
  local src="$LINUX/helpers"
  install -m 755 "$src/mscc.sh" "$BINDIR/mscc.sh"
  install -m 755 "$src/mscc-status-report" "$BINDIR/mscc-status-report"
  install -m 755 "$src/mscc-virtual-audio.sh" "$BINDIR/mscc-virtual-audio.sh"
  install -m 755 "$src/mscc-desktop-ctl.sh" "$BINDIR/mscc-desktop-ctl.sh"
  install -m 755 "$src/psoc-bootloader.gui" "$BINDIR/psoc-bootloader.gui"
  cat > "$BINDIR/mscc-status-window.sh" << EOF
#!/bin/bash
set +e
"$BINDIR/mscc-desktop-ctl.sh" status
echo
read -r -p "Press Enter to close… "
EOF
  chmod 755 "$BINDIR/mscc-status-window.sh"
  log "helpers in $BINDIR"
}

install_icons_user() {
  local dest="$HOME/.local/share/applications"
  mkdir -p "$dest" "$HOME/.local/share/desktop-directories" \
           "$HOME/.config/menus/applications-merged"
  local f
  for f in mscc-start mscc-stop mscc-status mscc-bootloader; do
    sed "s|@BINDIR@|$BINDIR|g" "$HERE/desktop/$f.desktop.in" > "$dest/$f.desktop"
  done
  cat > "$HOME/.local/share/desktop-directories/mscc.directory" << 'EOF'
[Desktop Entry]
Type=Directory
Name=MSCC
Comment=Multus / Proficio MSCC controls
Icon=applications-other
Encoding=UTF-8
EOF
  cat > "$HOME/.config/menus/applications-merged/mscc.menu" << 'EOF'
<!DOCTYPE Menu PUBLIC "-//freedesktop//DTD Menu 1.0//EN"
  "http://www.freedesktop.org/standards/menu-spec/menu-1.0.dtd">
<Menu>
  <Name>Applications</Name>
  <Menu>
    <Name>MSCC</Name>
    <Directory>mscc.directory</Directory>
    <Include>
      <And>
        <Category>X-MSCC</Category>
      </And>
    </Include>
  </Menu>
</Menu>
EOF
  command -v update-desktop-database >/dev/null && \
    update-desktop-database "$dest" 2>/dev/null || true
  log "icons (user) → $dest"
}

cmd_icons() {
  cmd_helpers
  case "$ICONS" in
    user) install_icons_user ;;
    system)
      echo "ERROR: system icons are the Pi .deb layout. This laptop uses --icons user." >&2
      exit 2
      ;;
    *) echo "ERROR: --icons user" >&2; exit 2 ;;
  esac
}

for c in "${CMD[@]}"; do
  case "$c" in
    show) cmd_show ;;
    build) cmd_build ;;
    helpers) cmd_helpers ;;
    icons) cmd_icons ;;
    all) cmd_show; cmd_build; cmd_helpers; cmd_icons ;;
  esac
done
