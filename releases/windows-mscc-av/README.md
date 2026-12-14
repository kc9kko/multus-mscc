# windows-mscc-av

Stew's current MSCC-AV Windows installer goes here. Only the current kit stays in this folder. The installer is not committed.

Current file: `mscc-av-R12-13-0-install.exe` (kit R12-13-0, MSCC-AV 1.8.0). Earlier kits in this folder (`mscc-avalonia-R12-02-0-install.exe` and `mscc-avalonia-R12-03-0-install.exe` and any `mscc-av-*` test installers) move to `releases/_old/`.

Older kits are moved to `releases/_old/`, not deleted.

## What the installer puts in C:\mscc-av

- `MSCC-AV.exe`: the client (app version 1.8.0).
- `MSCC-Remote.exe`: a window that starts and stops the three Windows servers. `Start-MsccServers.bat` does the same from a command line.
- The Windows servers `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe` and their DLLs. The two Visual C++ DLLs the servers need (`msvcr100.dll`, `vcruntime140.dll`) sit next to them, so a PC runs them without installing anything.
- `utilities\`: `bootloader.exe`, `Bootloader_Utils.dll`, `CyUSB.dll` and the two Visual C++ x86 runtime installers `vc_redist.x86.exe` and `vcredist_x86.exe` (for a PC that needs the full runtime).
- `PSoC Firmware\`, `Keyer Firmware\`, `Black Pill Firmware\`: the radio, keyer and Black Pill firmware with their flash tools.
- `factory\`: the factory calibration tables (`README.md` explains them).
- `init-files\`: default server settings.

Settings and calibration are stored in `%LocalAppData%\MSCC-AV\`. The installer does not touch them.
