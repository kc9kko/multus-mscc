MSCC-AV backend server launcher
======================================

These files live in the same folder as the server exes (C:\mscc-av).
MSCC-AV on Windows does not start the servers: its Launch Servers switch works on Linux only.
On Windows the servers are started with MSCC-Remote.exe or with Start-MsccServers.bat.
A radio PC that serves a client on another PC needs one of them.

MSCC-Remote.exe
  A window with Start servers, Stop servers, Restart servers and Status buttons,
  and Legacy CW / external keyer and MKII internal keyer buttons (same as
  legacy and mkii below). It starts Mscc-trans.exe, mscc-recv.exe and
  ms-sdr-MKII.exe from its own folder, in that order, and stops them.
  Closing the window leaves the servers running.
  With an argument (start, stop, restart, status, legacy, mkii, keyer) it runs
  that command with no window and prints nothing. Use that for Task Scheduler.

Start-MsccServers.bat
  Menu, or a silent start and stop. Commands:
    start, stop, restart, status
    legacy    sets PROFICIO-MKII=0 and restarts (legacy radio / external keyer)
    mkii      sets PROFICIO-MKII=1 and restarts (MKII internal keyer)
    keyer     shows the current PROFICIO-MKII line
  The client never writes the host mscc.ini. On Windows, legacy and mkii
  are the only way to set PROFICIO-MKII.

runhidden.vbs
  Helper used by Start-MsccServers.bat.

Install-MsccServers-AtBoot.bat
  One-click logon task so the servers start when this user signs in.
  Double-click to install. Commands: remove, status.

Settings folder
  %LocalAppData%\MSCC-AV\server
  ms-sdr reads mscc.ini there when the process starts.
These scripts start and stop the three server programs in this folder.
