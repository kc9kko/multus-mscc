# MSCC-AV installer

Actual Installer Free 10.10 project for MSCC-AV. The setup installs to `C:\mscc-av`. `%LocalAppData%` settings are not touched.

`Avalonia.aip` is `source/client/Avalonia.aip`. Stew edits that file by hand. `SourceDir` is `C:\mscc-av`. `SetupFolder` is `..\..\testing\windows`. `IconFile` stays `src\MSCC.Avalonia\Assets\mscc-avalonia.ico`. `Readme` is `installer\settings-note.rtf`. The setup file name is `mscc-av-<kit>-install` (the kit number is decided at release). The app version stays 1.8.0.

## What it ships

- Self-contained `MSCC-AV` from `source/client/publish/win-x64-sc`
- `MSCC-Remote.exe` (self-contained, single file) and `mscc-remote.ico` from `source/client/publish/win-x64-remote`. It is the window that starts and stops the three servers. Stew adds its Start Menu and Desktop shortcuts by hand in Actual Installer.
- `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans` and their DLLs from `source\servers-windows\output`
- `msvcr100.dll` and `vcruntime140.dll` (x86) beside those servers. They are the app-local C runtime. No redistributable setup is staged or run.
- The four `windows-host` scripts (`Start-MsccServers.bat`, `runhidden.vbs`, `Install-MsccServers-AtBoot.bat`, `Start-MsccServers-README.txt`)
- `Import-FromMsccNet9.ps1` and `Add-MsccFirewall.ps1` live in `source/client/tools/` for developers. They are not shipped and not copied to `C:\mscc-av`.
- `init-files` (including `init-files\power.ini`) from `source\servers-windows\init-files`. `Black Pill Firmware` bins from `source\firmware\black-pill` plus tools from `source\firmware\programmers\windows\stm32-flash`. `utilities` from `source\firmware\utilities`. The four VC++ redistributable exes in `utilities\` are not staged. `bootloader.exe`, `Bootloader_Utils.dll` and `CyUSB.dll` stay.
- `PSoC Firmware` shipping `.hex` and `.cyacd` from `source\firmware\radio-psoc\` `release` or `Release` folders. `Keyer Firmware` from `source\firmware\keyer\Release\` plus `source\firmware\programmers\windows\keyer-flash\`.
- `factory` from the repo-root `factory` folder, without `factory\README.md`
- `utilities\vc_redist.x86.exe`, `utilities\vcredist_x86.exe`, `Black Pill Firmware\stm32-bootloader-flash.ps1` and `factory\README.md`.

A loose `power.ini` at the stage root is excluded. `init-files\power.ini` is included. Uninstall removes only the files the installer put in `C:\mscc-av`. `%LocalAppData%\MSCC-AV` is kept.

## Release steps

From the repo root:

```
powershell -ExecutionPolicy Bypass -File .\source\client\build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File .\source\client\build\stage-mscc-av-installer.ps1 -PathCheck
powershell -ExecutionPolicy Bypass -File .\source\client\build\stage-mscc-av-installer.ps1 -DryRun
```

Then build, from the repo root:

```
& 'C:\Users\n8vet\AppData\Roaming\Actual Installer\actinst.exe' /S source\client\Avalonia.aip
```

Or open `source/client/Avalonia.aip` and use Compile. Output is `testing\windows\mscc-av-<kit>-install.exe`. That exe is gitignored. A GitHub Release is a later step. Do not run Actual Installer as part of a layout-only order.

If actinst sits at 0% CPU, a hidden "subscribe to our newsletter?" box may be waiting. Answer No.

`-SyncAip` on the stage script sets `SetupFileName` from `kit-versions.md`. It does not change `AppVersion`. The app version stays 1.8.0. This order does not run `-SyncAip`. Stew edits `Avalonia.aip` by hand.

## Stew in Actual Installer

1. Close MSCC. Open `source/client/Avalonia.aip` in Actual Installer (File, Open).
2. Files: the source folder is `C:\mscc-av` and the staged file list is `source/client/installer-stage`. No `.ps1` files.
3. General: App Name `MSCC-AV`, App Description `MSCC-AV`, version 1.8.0, setup file `mscc-av-<kit>-install` in `testing\windows`.
4. Installation: install folder `<SystemDrive>\mscc-av`; main exe `<InstallDir>\MSCC-AV.exe`.
5. Shortcuts: Desktop and Start menu follow `<AppName>` (`MSCC-AV`). Desktop and program group `MSCC-AV Folder`. Keyer Firmware Update stays in the program group.
6. Uninstall: uninstaller on; Add/Remove Programs on; nothing selected under settings or registry cleanup.
7. Prerequisites: nothing ticked. The VC++ DLLs are app-local beside the servers.
8. System requirements: if there is a 64-bit only option, tick it.
9. Build (Compile). If a newsletter box appears, answer No.
10. Save the project. File-count and size lines in `Avalonia.aip` may change. Tell the coordinator if anything else changed.

`IconFile` stays `src\MSCC.Avalonia\Assets\mscc-avalonia.ico`. `Readme` stays `installer\settings-note.rtf`. `GUID` and `ProgramGroup=<AppName>` stay. `SourceDirFiles` and `SourceDirSize` are refreshed by Actual Installer. `AppVersion` is read from the exe.
