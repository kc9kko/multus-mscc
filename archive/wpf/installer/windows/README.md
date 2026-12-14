# Windows installer

Actual Installer (10.8) project for MSCC on Windows. Replaces building from `C:\mscc-net9`.

- `MSCC.aip`: the project (the only one). Its paths are relative to this folder (SourceDir = `payload`,
  SetupFolder = `..\..\..\installers\windows`, Readme = `settings-note.rtf`), so it builds on any PC.
- `payload\`: exactly what gets installed to `<SystemDrive>\mscc-net9`.
- `stage.ps1`: copies the build outputs (servers, client, remote, deploy scripts, factory) into `payload\`.

## Release steps
1. Build the client (`dotnet build -c Release`) and the Windows servers.
2. `pwsh installer\windows\stage.ps1`
3. Open `MSCC.aip` in Actual Installer, set AppVersion / SetupFileName, build
   (or `"C:\Program Files (x86)\Actual Installer\actinst.exe" /S MSCC.aip`, from PowerShell).
   If no .exe appears and actinst sits at 0 % CPU, it is showing a hidden "subscribe to our
   newsletter?" box (2026-11-12): answer No and the build carries on.
4. Publish (2026-11-10, Ron): installers are **not committed** (`.gitignore`). Put the new
   `.exe` and the current Pi `.deb` files on a GitHub Release, e.g.
   `gh release create R11-10-14 installers/windows/*.exe installers/rpi/*.deb --title "..." --notes-file notes.md`.
   Users download from <https://github.com/w4mmp-ron/mscc-station/releases>.

## payload sources
| Files | Source |
|---|---|
| ms-sdr-MKII, mscc-recv, Mscc-trans, MsccRemotePhones, portaudio_x86, pthreadVC2, libusb-1.0 (ms-sdr 3.214+, WinUSB) | `source\servers-windows\output\` (stage.ps1; not run in reorg-05) |
| MSCC.Wpf, MSCC.Core, CommunityToolkit, NAudio, System.IO.Ports, runtimes\ | client Release build (stage.ps1) |
| MSCC-Remote.* | MSCC.Remote Release build (stage.ps1) |
| Start-MsccServers.bat, runhidden.vbs | `mscc-new\deploy\` (stage.ps1) |
| factory\ | `worktrees\factory` (stage.ps1) |
| init-files\ | `source\servers-windows\init-files` (stage.ps1; not run in reorg-05). Initialize.bat and the boot scripts stay with the WPF client tree. |
| PSoC Firmware\ (one folder per radio) | newest `<Radio>-<major>.<minor>.hex/.cyacd` from each `source\firmware\radio-psoc\<tree>\Release\` (stage.ps1; old files in the folder are removed) |
| Black Pill Firmware\ (stm32-app-flash, dfu-util, ST-Link scripts + 25 MHz bins) | bins from `source\firmware\black-pill` plus tools from `source\firmware\programmers\windows\stm32-flash` (stage.ps1) |
| Keyer Firmware\ (keyer-flash.exe, keyer-flash-gui.exe + newest Keyer-MCU-app / -full-<date>.hex) | `source\firmware\programmers\windows\keyer-flash` (built by `source\firmware\programmers\keyer-flash\build-exe.cmd`) + `source\firmware\keyer\Release` (stage.ps1). Start-menu shortcut "Keyer Firmware Update" in MSCC.aip |

(25 MHz board only; the 8 MHz build is not shipped.)
| utilities\ (PSoC bootloader, vc_redist) | `source\firmware\utilities` (stage.ps1). The four VC++ redistributable exes are not shipped. |

Seeded from `C:\mscc-net9` on 2026-11-10. Old firmware folders left out:
`Geminus MKII`, `Proficio`, `Proficio-MKII`, `Profico MKII` (duplicates of the per-radio folders).