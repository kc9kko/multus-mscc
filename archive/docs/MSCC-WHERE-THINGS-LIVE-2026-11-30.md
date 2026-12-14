Historical snapshot from before the Stew-repo docs rewrite (reorg-06).
Paths and rules in this file may name `mscc-station` and the old layout.

# Where MSCC things live

A plain map for Stew (and anyone following along). Last surveyed 2026-11-30 (America/New_York), on Shack and stew-HP, without pulling or changing anything.

**The short version:** finished kits that we publish live under the repo-root folder `installers/`. The programs we build live a little deeper in the repo, or in a working folder on the computer. A new top-level `releases/` folder (cmd-129) is meant to *copy* the latest finished files up next to the repo root so you can find them without digging. It does not replace the paths Ron's Windows and Pi installers already use.

GitHub Releases (https://github.com/w4mmp-ron/mscc-station/releases) are what users download. The `.exe` and `.deb` files are **not** kept in git (see `.gitignore`).

## Push and pull rules

- Work on **one computer at a time**.
- **Pull before you start** new work, so you have Ron's latest commits.
- **Commit, then push**, before you switch to the other computer.
- If you and Ron both have new commits, pull first (git will merge), then push. Do not force-push.
- Never commit temporary build junk: `bin/`, `obj/`, `publish/`, Visual Studio `.tlog` / `.iobj` files, or log files.
- Never commit installer `.exe` or `.deb` files. People get those from the GitHub Release page.
- Windows server programs (ms-sdr, recv, trans) build into `source/servers-windows/output/`. That folder is git-ignored. Do not commit the rebuilt programs.

## 1. Windows WPF client (Ron's)

| | |
|---|---|
| **Source** | `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/` (the WPF project). |
| **How to build** | Visual Studio / `dotnet build` of `MSCC.Wpf.csproj`, Release, .NET 9. Ron's "cut release" notes are in repo-root `CLAUDE.md`. |
| **Where the build lands** | `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/bin/Release/net9.0-windows/`. After a full install or a copy, the live copy on the PC is `C:\mscc-net9`. |
| **Which installer** | Actual Installer project `archive/wpf/installer/windows/MSCC.aip`. First run `pwsh archive/wpf/installer/windows/stage.ps1`, which copies the client, the Windows servers, factory files, firmware and tools into `archive/wpf/installer/windows/payload/`. Then Actual Installer is run on that `.aip`. |
| **Extra files packed** | Windows servers and their DLLs (`portaudio_x86.dll`, `pthreadVC2.dll`, `libusb-1.0.dll`), `MsccRemotePhones`, `MSCC-Remote`, `Initialize.bat` and start scripts, `factory/`, Black Pill firmware and flash tools, Keyer firmware and flash tools, PSoC radio firmware, `init-files/`, `utilities/`. |
| **Finished installer** | `installers/windows/mscc-net9-R<month>-<day>-<n>-install.exe`. Not kept in git. Uploaded to the GitHub Release. |

### How to update and release the WPF client (Ron, or whoever cuts the release)

- [ ] Pull first.
- [ ] Build the WPF client once for this R number (the client number must match the R number).
- [ ] Make sure the Windows servers in `source/servers-windows/output/` are the ones that should ship (Stew builds them; that folder is not committed).
- [ ] Run `pwsh archive/wpf/installer/windows/stage.ps1`.
- [ ] Check `git status archive/wpf/installer/windows/payload` — only this release's files should change.
- [ ] Set the version and file name in `archive/wpf/installer/windows/MSCC.aip`, then run Actual Installer from **PowerShell**.
- [ ] Scan the new `.exe` with Windows Defender (see `CLAUDE.md`).
- [ ] Update the Software Versions Addendum and `installers/windows/CHANGELOG.md` / `INSTALL.md`.
- [ ] This is part of the shared "cut release" (one GitHub Release with Windows + Pi, and Ubuntu when Stew ships it). **Avalonia is not attached** to that release (Ron, 2026-11-30).

## 2. Windows Avalonia client (Stew's)

| | |
|---|---|
| **Source** | `source/client/` (the single Avalonia tree). Version in the project file stays 1.8.0 unless we agree to bump it. Kit number is in `source/client/kit-versions.md` (R12-02-0). |
| **How to build** | `powershell -ExecutionPolicy Bypass -File .\source\client\build\publish-win-x64.ps1`. |
| **Where the build lands** | `source/client/publish/win-x64/` (needs .NET 9 on the PC) and `source/client/publish/win-x64-sc/` (self-contained, the one we use). `deploy-to-working-folder.ps1 -NoShortcut` can copy that into **`C:\mscc-avalonia`**. A test kit target is `testing/windows`. Windows servers come from `source/servers-windows/output/`. |
| **Which installer** | `source/client/Avalonia.aip`. Source folder `C:\mscc-avalonia`, setup name `mscc-avalonia-R12-02-0-install`, output folder `testing/windows`. This is Stew's Avalonia installer, **not** part of Ron's official "cut release". |
| **Extra files packed** | Whatever is in `C:\mscc-avalonia` at install time (the Avalonia program, plus the servers and DLLs that were copied there, plus firmware / factory / utilities if they were deployed). |
| **Finished installer** | `testing/windows/mscc-avalonia-R12-02-0-install.exe` when built. Not kept in git. Not attached to the official GitHub Release. The older `releases/windows-avalonia/mscc-avalonia-1.8.0-install.exe` is the kit already on disk. |

### How to update the Windows Avalonia client

- [ ] Pull first.
- [ ] Change the Avalonia source. Do not bump the program version unless we agreed to.
- [ ] Commit the source.
- [ ] Run `source/client/build/publish-win-x64.ps1`, then `source/client/build/deploy-to-working-folder.ps1 -NoShortcut`, so `C:\mscc-avalonia` matches the commit. Do not point that deploy at `C:\mscc-net9`. A layout order that must not write `C:\mscc-avalonia` uses `-PathCheck` or `-Target testing\windows`.
- [ ] Smoke-test from `C:\mscc-avalonia` when you are ready (not during a Build that was told not to Connect).
- [ ] Only build `source/client/Avalonia.aip` if you want a fresh Avalonia installer for yourself. It still does not go in the official GitHub Release.

## 3. Windows servers (ms-sdr, recv, trans) — Stew's

| | |
|---|---|
| **Source** | `source/servers-windows/ms-sdr-MKII/`, `source/servers-windows/SDRcore-recv/`, `source/servers-windows/SDRcore-trans/`. |
| **How to build** | Visual Studio, Configuration **MFC**, Platform **Win32**. |
| **Where the build lands** | `source/servers-windows/output/` (git-ignored). The project `OutDir` is `..\output\`. |
| **Which installer** | The WPF installer still uses `archive/wpf/installer/windows/stage.ps1`, which now copies these three programs and their DLLs from `source/servers-windows/output/`. Avalonia deploy and stage read the same folder. |
| **Finished form** | The three `.exe` files in `source/servers-windows/output/`. They are not committed. |

Current committed programs (cmd-128, not yet on origin at the time of this survey): ms-sdr **3.219**, recv **3.158**, trans **3.162**.

### How to update and ship the Windows servers

- [ ] Pull first.
- [ ] Change the Windows server source (and keep Ubuntu / Pi in step when the change belongs in all three).
- [ ] One official MFC|Win32 build of each server into `source/servers-windows/output/` (do not override the output folder).
- [ ] Confirm the version text inside the programs (`MSCC-VERSION ...`) matches `version.h` (ms-sdr auto-bumps on every build unless the pre-build event is turned off for that build).
- [ ] Commit the matching `version.h` when the minor changed. Do not commit `source/servers-windows/output/`.
- [ ] Push. Ron puts them in the next Windows installer as they are (he does not rebuild them). You do not build the installer.

## 4. Ubuntu servers package (`mscc` .deb) — Stew's

| | |
|---|---|
| **Source** | `source/servers-linux/ms-sdr/`, `source/servers-linux/recv/`, `source/servers-linux/trans/`. Package version comes from the owned control file `source/servers-linux/packaging/mscc/packaging/DEBIAN/control` (1.0.114; do not bump it in a layout change). |
| **How to build** | On stew-HP (amd64): `./source/servers-linux/build/build-servers-deb.sh`. Shack does not build debs. |
| **Where the build lands** | `testing/amd64/mscc_<version>_amd64.deb`. After `sudo apt install ./that.deb`, the live programs are in **`$HOME/mscc`**. Settings stay in `~/.local/mscc` (the installer does not overwrite existing settings). |
| **What the package includes** | The three servers, PortAudio (Pulse + ALSA) for `/usr/local`, start/stop scripts, desktop menu entries, virtual audio helpers, tty0tty, firmware files, flash tools, MSCC Init and Volume. |
| **Finished package** | Copy a stable kit to `releases/ubuntu-amd64/`. The kit on disk there today is `mscc_1.0.102_amd64.deb`. Not kept in git. Goes in the official GitHub Release only when Stew is ready to ship Ubuntu. |

### How to update and ship the Ubuntu servers package

- [ ] Pull first (on stew-HP).
- [ ] Change `source/servers-linux/` (keep versions in step with the Windows / Pi trees when the change belongs in all three).
- [ ] `./source/servers-linux/build/build-servers-deb.sh`.
- [ ] Confirm `mscc status` versions after install (do not Connect during a Build that was told not to).
- [ ] Update `releases/ubuntu-amd64/CHANGELOG.md` and `INSTALL.md` when a stable kit is copied there.
- [ ] Push the source and notes (not the `.deb`). The `.deb` is attached at "cut release" when you ship Ubuntu.

## 5. Ubuntu Avalonia package (`mscc-avalonia` .deb) — Stew's

| | |
|---|---|
| **Source** | The same `source/client/` tree. |
| **How to build** | On stew-HP: put `$HOME/.dotnet` (SDK 9) first on `PATH`, then `pwsh -NoProfile -File source/client/build/build-mscc-avalonia-deb.ps1 -Arch amd64`. |
| **Where the build lands** | `testing/amd64/mscc-avalonia_<version>_amd64.deb` (control file today 1.8.0-1). After install: **`/opt/mscc-avalonia`**, launcher `/usr/bin/mscc-avalonia`, settings in `~/.config/MSCC-Avalonia/`. |
| **Finished package** | The `.deb` above. Not kept in git. **Not** attached to the official GitHub Release (no Avalonia in a release). |

### How to update the Ubuntu Avalonia package

- [ ] Pull first on stew-HP.
- [ ] Build with the command above, using the .NET 9 SDK in `$HOME/.dotnet` (the Ubuntu system `dotnet` is 10).
- [ ] Install with `sudo apt install ./testing/amd64/mscc-avalonia_*.deb` (a same-version package needs a Debian revision such as 1.8.0-1, or `--reinstall`).
- [ ] Do not commit the `.deb` or `source/client/publish/`.

## 6. Raspberry Pi package (`mscc` arm64) — Stew's source in this repo

| | |
|---|---|
| **Source** | `source/servers-rpi/ms-sdr-linux/`, `source/servers-rpi/SDRcore-recv-linux/`, `source/servers-rpi/SDRcore-trans-linux/`. Inner names stay as they are. |
| **How to build** | On the Pi: `make` in each tree (programs go to `~/mscc`). Copy the programs into `source/servers-rpi/mscc-binaries/`, bump `Version:` in `source/servers-rpi/mscc-deb/packaging/DEBIAN/control`, run `source/servers-rpi/mscc-deb/build-deb.sh`. A Zero 2 W package is `source/servers-rpi/mscc-zero/make-zero-deb.sh` (output `testing/arm64/` until a Zero kit is shipped). Shack does not build debs. |
| **Test kits** | `testing/arm64/`. Not kept in git. |
| **Finished packages** | Copy a stable kit to `releases/pi-arm64/`. Attached to the official GitHub Release when shipped. |
| **Do not** | Copy Ubuntu (`$HOME/mscc`) programs into `source/servers-rpi/mscc-binaries/`. Those are the wrong CPU. |

## 7. Firmware, keyer, and flash tools

| | |
|---|---|
| **PSoC radio firmware** | Source trees under `source/firmware/radio-psoc/`. `stage.ps1` copies the newest `.hex` / `.cyacd` from there. The Pi / Ubuntu packages also carry firmware under `/usr/share/mscc/firmware/`. |
| **Black Pill** | Shipping images in `source/firmware/black-pill/`. Flash tools in `source/firmware/programmers/windows/stm32-flash/`. |
| **Keyer (PIC)** | Images in `source/firmware/keyer/Release/`. Tools in `source/firmware/programmers/windows/keyer-flash/`. |
| **Do not** | Invent new firmware paths. `stage.ps1` is the list the Windows installer actually uses. |

## 8. Factory calibration files (the master copy)

| | |
|---|---|
| **Master copy** | Repo-root **`factory/`** (freq, iq, and power, one folder per radio line). This is the copy to edit. |
| **How it is used** | `stage.ps1` copies it into the Windows installer payload. The Windows server build also copies it into `source/servers-windows/output/factory/` (git-ignored). Ubuntu / Pi packages seed factory files for a new install only. |
| **Copies you will also see** | Leftover copies from before this move: `archive/wpf/Release/windows-wpf/factory/`, `archive/wpf/installer/windows/payload/factory/`, and `archive/wpf/Release/windows-avalonia/factory/`. Do not edit those. The master is repo-root `factory/`. The Windows server build writes `source/servers-windows/output/factory/`. |

## Live folders on the computers (not in git)

These are where the programs *run*, not where we publish them.

| Folder | What it is | What was there on 2026-11-30 evening |
|---|---|---|
| `C:\mscc-net9` | WPF + servers after a Windows install (or a manual copy). Never let a Build write here unless the brief says so. | Servers are still the mid-November ones (before cmd-125 / cmd-128). The new 3.219 / 3.158 / 3.162 programs are in the repo `windows-wpf` folder, not yet in this live folder. Older backup copies of servers are also sitting here. |
| `C:\mscc-avalonia` | Daily Avalonia folder. Filled by `source/client/build/deploy-to-working-folder.ps1 -NoShortcut` when a brief says to update it. | Avalonia client from 2026-11-30 11:09, and the cmd-125 servers (3.218) from 13:41. |
| `$HOME/mscc` (stew-HP) | Ubuntu servers after `apt install` of the `mscc` package. | 1.0.112, programs dated 2026-11-30 14:34–14:35 (ms-sdr 3.216, recv 3.158, trans 3.164). |
| `/opt/mscc-avalonia` (stew-HP) | Ubuntu Avalonia after `apt install`. | Package `mscc-avalonia` 1.8.0-1. |
| `~/.local/mscc` (stew-HP) | Server settings and calibration. The package must not overwrite these. | Intact as of the cmd-127 review. |

## Clutter and risks noticed in this survey

- **One Windows server drop.** Avalonia deploy, Avalonia stage, and WPF `stage.ps1` all read `source/servers-windows/output/`. That folder is git-ignored. The old `archive/wpf/Release/windows-wpf/` and `windows-avalonia/` trees are archived leftovers, untracked and left on disk.
- **The WPF installer payload is not refreshed by this layout.** `archive/wpf/installer/windows/payload/` still holds older copies. `stage.ps1` paths now point at the new homes, and the script was not run. The payload is only refreshed when someone runs `stage.ps1`.
- **Several Actual Installer project files.** The one Ron uses is `archive/wpf/installer/windows/MSCC.aip`. On this tree it points at a folder on *Ron's* computer (`C:\Users\Ron\.grok\worktrees\...`). The repo-root `MSCC.aip` and `archive/wpf/MSCC.aip` look like older leftovers (they still say R11-16-0 and R9-6-1, and they point at `C:\mscc-net9`).
- **`installers/` still holds old local `.exe` / `.deb` files** on the machines (they are gitignored). The `installers/README.md` is also a bit behind: it still talks about Avalonia in the official kits, and about some retired Ubuntu packages.
- **Factory master is repo-root `factory/`.** The Windows server post-build copies it into `source/servers-windows/output/factory/` (git-ignored). Older copies under `archive/wpf/Release/` are leftovers.
- **Shack and origin have diverged.** At this survey Shack is 4 commits ahead (Maximus note, cmd-128 brief, Windows server programs, cmd-128 report) and **1 commit behind** Ron's `R11-30-3` (21:42). That release says "Windows servers unchanged" because cmd-128 had not been pushed yet. stew-HP is 2 commits behind origin and has a clean tree. **Pull and merge (Stew, not a Build) before pushing.** Do not force-push.
