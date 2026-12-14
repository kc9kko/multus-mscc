# Note for Ron — Linux SWR ini writer (2026-11-30)

Stew approved a narrow exception to your 2026-11-05 rule that this client never writes the host's mscc.ini.

Avalonia on Linux now writes two SWR keys into `~/.local/mscc/mscc.ini`, the same way Windows already does in `WindowsSwrIniSync` (cmd-121, tightened in cmd-124):

- `SWR_METER_TO_GUI=1;`
- `SWR_METER_IP=<resolved IPv4, or empty>;`

It never writes `SWR_METER=`. That line is left as it is (missing still means on). To turn the meter link off, set `SWR_METER=0;` by hand.

When: only when this client is about to launch the local servers (`mscc-desktop-ctl start` or `mscc start`). The write is immediately before that start. If the servers are already running, Connect is connect-only and the file is not touched. A missing `mscc.ini` is not created.

Why: Stew does not want operators to edit those two keys by hand. The client already holds the meter hostname or IP in its own settings, so it writes the resolved IP (or an empty IP if the name could not be looked up) before ms-sdr starts and reads the file.

Code: `Avalonia/src/MSCC.Avalonia/Services/LinuxSwrIniSync.cs`, called from `EnsureLocalServersAsync`. Commit `7c815f67` (cmd-124). The Linux path will be smoke-tested on ubuntu-stew in cmd-125.
