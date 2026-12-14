# cmd-128 report — Windows servers into windows-wpf

Date: 2026-11-30. Host: windows-shack. No pull, no push, no merge, no rebase. No installer, no stage.ps1, no GitHub Release. Exes were not run. Nothing was copied to C:\mscc-net9. not started, not Connected, C:\mscc-net9 not touched.

## How

Rebuilt. The uncommitted windows-avalonia exes were not copied.

One official VS 2022 MSBuild of each server. Configuration MFC. 0 errors. MSB8029 (IntDir under TEMP) was the expected warning. Other warnings are the old conversion warnings, plus the existing unreferenced `band` in main-controller.c.

OutDir was not passed on the command line. The vcxproj OutDir was left as `..\..\Release\windows-wpf\` in `ms-sdr.vcxproj`, `SDRcore-recv/SDRcore.vcxproj`, and `SDRcore-trans/SDRcore.vcxproj`. IntDir: `%TEMP%\mscc-128-test\int-recv\`, `int-trans\`, `int-mssdr\`.

| Solution | Platform passed | Landed in |
|---|---|---|
| `SDRcore-recv/sdrcore-recv.sln` | x86 | `mscc-ui/Release/windows-wpf/mscc-recv.exe` |
| `SDRcore-trans/sdrcore-trans.sln` | x86 | `mscc-ui/Release/windows-wpf/Mscc-trans.exe` |
| `ms-sdr-MKII/ms-sdr-MKII.sln` | Win32 | `mscc-ui/Release/windows-wpf/ms-sdr-MKII.exe` |

The ms-sdr prebuild printed `VERSION_MINOR 218 -> 219`. That was the only ms-sdr build. `version.h` was not hand-edited.

## Exes committed

Commit `e48a017d059c99c96e1360696b28f3a0a8c76c6c` (`cmd-128: rebuild Windows servers into windows-wpf`).

| Path | Size | MSCC-VERSION |
|---|---|---|
| `mscc-ui/Release/windows-wpf/ms-sdr-MKII.exe` | 397312 bytes | `MSCC-VERSION ms-sdr 3.219` |
| `mscc-ui/Release/windows-wpf/mscc-recv.exe` | 258048 bytes | `MSCC-VERSION sdrcore-recv 3.158` |
| `mscc-ui/Release/windows-wpf/Mscc-trans.exe` | 270336 bytes | `MSCC-VERSION sdrcore-trans 3.162` |

Committed `mscc-ui/windows-work-tree/ms-sdr-MKII/source/version.h` is `#define VERSION_MINOR 219`. That matches the tag in the windows-wpf `ms-sdr-MKII.exe`.

Recv and trans version headers did not change (still 158 and 162). They were not committed again.

No `.vcxproj` was edited. OutDir in the vcxproj was left as `windows-wpf`.

The post-build xcopy refreshed `pthreadVC2.dll`, `portaudio_x86.dll`, `libusb-1.0.dll`, and the tracked files under `mscc-ui/Release/windows-wpf/factory/`. Git showed no content change on those files, so they were not included. No new untracked files were added. The old installer `.exe` files in `windows-wpf/` were not committed.

## Left uncommitted

- `mscc-ui/Release/windows-avalonia/ms-sdr-MKII.exe`
- `mscc-ui/Release/windows-avalonia/mscc-recv.exe`
- `mscc-ui/Release/windows-avalonia/Mscc-trans.exe`
- `mscc-ui/Release/windows-avalonia/factory/` (untracked)

Those windows-avalonia exes and the factory folder were not committed.

No board-SWR / meter.c work. CW_CARRIER stays off by default.

not started, not Connected, C:\mscc-net9 not touched.

## Stew's check (not executed)

Not started. The windows-wpf tags match the committed version.h: ms-sdr 3.219, recv 3.158, trans 3.162.

- [ ] Close MSCC and the servers before Build runs. This brief does not install to `C:\mscc-net9`.
- [ ] After Stew pushes, `mscc-ui/Release/windows-wpf/` has `ms-sdr-MKII.exe`, `mscc-recv.exe`, and `Mscc-trans.exe` with `MSCC-VERSION` tags 3.219 / 3.158 / 3.162.
- [ ] Ron can pick these up for the next Windows installer. Stew does not build an installer.
- [ ] Ron will test FM mode, session release, and calibration writes on Windows once the exes are in git.
- [ ] Ubuntu FM, session release, and calibration writes stay Stew's (stew-HP). That is not this command.
