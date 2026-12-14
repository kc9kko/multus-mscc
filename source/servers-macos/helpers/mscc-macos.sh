#!/bin/bash
# Start/stop MSCC servers on macOS. Installed as ~/mscc/mscc.sh, which MSCC-AV's
# Launch checkbox runs (LocalServerLauncher.ResolveMscc).
#   mscc.sh [start|stop|status|restart]
# Start order: sdrcore-recv, sdrcore-trans, ms-sdr.  Stop order: the reverse.
# Differences from the Linux mscc.sh: no LD_LIBRARY_PATH (rpath to Homebrew is
# baked in), no ALSA/amixer levels (Core Audio keeps device volume), pgrep -l
# instead of pgrep -a (on macOS -a means "ancestors"), and bash 3.2 safe.
set -e

if [[ -z "${HOME:-}" || "$HOME" == "/" ]]; then
  echo "ERROR: HOME is not set to a normal user home directory." >&2
  exit 1
fi
MSCC_DIR="${MSCC_DIR:-$HOME/mscc}"
LOG_DIR="${LOG_DIR:-$MSCC_DIR/logs}"
mkdir -p "$LOG_DIR"
cd "$MSCC_DIR"

SERVERS_START=(sdrcore-recv sdrcore-trans ms-sdr)
SERVERS_STOP=(ms-sdr sdrcore-trans sdrcore-recv)

need() {
  if [[ ! -x "$MSCC_DIR/$1" ]]; then
    echo "ERROR: missing executable: $MSCC_DIR/$1" >&2
    echo "Build it with: make -C source/servers-macos install" >&2
    exit 1
  fi
}

is_running() { pgrep -x "$1" >/dev/null 2>&1; }

start_one() {
  local name="$1"
  if is_running "$name"; then
    echo "$name already running (pid $(pgrep -x "$name" | xargs echo))"
    return 0
  fi
  echo "Starting $name ..."
  nohup "$MSCC_DIR/$name" >>"$LOG_DIR/$name.stdout" 2>&1 &
  local pid=$!
  sleep 0.3
  if kill -0 "$pid" 2>/dev/null || is_running "$name"; then
    echo "  $name started (pid ${pid})"
  else
    echo "  WARNING: $name may have exited - check $LOG_DIR/$name.stdout and ~/*.log" >&2
  fi
}

stop_one() {
  local name="$1" i
  if ! is_running "$name"; then
    echo "$name not running"
    return 0
  fi
  echo "Stopping $name (pid $(pgrep -x "$name" | xargs echo)) ..."
  pkill -x "$name" 2>/dev/null || true
  for i in 1 2 3 4 5 6 7 8 9 10; do
    if ! is_running "$name"; then echo "  $name stopped"; return 0; fi
    sleep 0.2
  done
  echo "  $name still running - sending SIGKILL"
  pkill -9 -x "$name" 2>/dev/null || true
}

list_running() {
  pgrep -l -x sdrcore-recv || true
  pgrep -l -x sdrcore-trans || true
  pgrep -l -x ms-sdr || true
}

do_start() {
  need sdrcore-recv; need sdrcore-trans; need ms-sdr
  echo "MSCC start - $MSCC_DIR"
  local s
  for s in "${SERVERS_START[@]}"; do start_one "$s"; sleep 0.5; done
  echo; echo "Running:"; list_running
  echo; echo "Stdout logs: $LOG_DIR/"
  echo "App logs:    ~/sdrcore-recv.log  ~/sdrcore-trans.log  ~/ms-sdr.log"
  if [[ -L "$HOME/ms-sdr-cat" ]]; then
    echo "Kenwood CAT: point WSJT-X / fldigi at $HOME/ms-sdr-cat"
  fi
}

do_stop() {
  echo "MSCC stop - $MSCC_DIR"
  local s
  for s in "${SERVERS_STOP[@]}"; do stop_one "$s"; done
  echo; echo "Still running (if any):"; list_running
}

do_status() {
  echo "MSCC status - $MSCC_DIR"
  local s
  for s in sdrcore-recv sdrcore-trans ms-sdr; do
    if is_running "$s"; then
      echo "  $s: running (pid $(pgrep -x "$s" | xargs echo))"
    else
      echo "  $s: stopped"
    fi
  done
  echo "  config: $HOME/.local/mscc ($(ls "$HOME/.local/mscc" 2>/dev/null | wc -l | tr -d ' ') files)"
  system_profiler SPUSBDataType 2>/dev/null | grep -iE "proficio|multus|geminus|ultimus" | sed 's/^ */  USB: /' || true
}

case "${1:-start}" in
  start)   do_start ;;
  stop)    do_stop ;;
  status)  do_status ;;
  restart) do_stop; sleep 0.5; do_start ;;
  -h|--help|help) echo "Usage: $0 [start|stop|status|restart]" ;;
  *) echo "Unknown option: $1" >&2; exit 1 ;;
esac
