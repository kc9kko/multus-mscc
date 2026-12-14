# cmd-127 -- Ubuntu stew-HP debs: install the client and the servers (BCMC-30)

> **STOP -- read first.**
> - **stew-HP only, amd64.** **Do not pull. Do not push.** Do not merge or rebase. Stew pulls first when origin has moved; he already did that for this tree. If origin has moved again, stop and tell Stew. Do not pull it yourself.
> - Follow repo-root `CLAUDE.md` and `AGENTS.md`.
> - **Never edit** `rpi/`, `Solidus/`, `installers/rpi/`, WPF, or `UiChromeTheme.cs`. `rpi/` and `Solidus/servers/psoc-usb-bootload-linux` are read-only inputs to the official amd64 servers-deb script.
> - **No version bump to Avalonia.** `Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj` stays `<Version>1.8.0</Version>`. A Debian package revision bump (for example `1.8.0-1` in `Avalonia/packaging/mscc-avalonia/DEBIAN/control` only) is OK if `apt` would otherwise skip a same-version install.
> - **No GitHub release.** Do not run `gh release`, do not edit the Software Versions Addendum, do not "cut release".
> - **Never commit a `.deb` or publish output** (`Avalonia/publish/`, `Avalonia/mscc-avalonia_*.deb`, `installers/linux/*.deb`). Those files may be written; they stay untracked.
> - Do not Connect, and do not key the radio. Stew does the smoke test after you finish.
> - If `.mscc-coord/status/ubuntu-stew.md` is dirty, leave it alone.

## What this is

Install today's MSCC on stew-HP — the Avalonia client and the Ubuntu servers — so Stew can smoke-test cmd-126 (and the cmd-124 Linux SWR ini writer) against the installed kit, not against `/tmp/mscc-126-test`.

cmd-126 already ported the Pi catch-up into `linux/` (ms-sdr **3.216**, recv **3.158**, trans **3.164**). Those versions are not yet installed. The live kit is still **mscc 1.0.102** with ms-sdr 3.215, recv 3.157, trans 3.163, and **mscc-avalonia 1.8.0** from 2026-11-28 (before cmd-124).

## State when this brief was written (2026-11-30, America/New_York)

- Branch `main`, **0 ahead / 0 behind** `origin/main`. HEAD `d1acabbc` (Stew's merge). origin already has cmd-125 (Windows) and cmd-126 (Ubuntu). Stew does not need to pull again before this command, unless someone has pushed since.
- Uncommitted: `linux/ms-sdr-linux/source/version.h` is **216** in the work tree, **215** in HEAD (cmd-126's official `make` bumped it and did not commit it). Also dirty: `.mscc-coord/status/ubuntu-stew.md` (leave it).
- `/tmp/mscc-126-test/` still has the cmd-126 ELFs: ms-sdr 3.216, recv 3.158, trans 3.164. The installed `$HOME/mscc` ELFs are the old 3.215 / 3.157 / 3.163.
- Servers and client were stopped.
- `sudo` on this machine **requires a password**. You will not be able to `apt install` yourself. Stop and give Stew the exact commands (see below).
- Tools: `pwsh` 7.7.0 (`/snap/bin/pwsh`). Distro `dotnet` is **10.0.115** (`/usr/bin/dotnet`). The net9.0 SDK is `$HOME/.dotnet` (**9.0.318**). You must put `$HOME/.dotnet` first on `PATH` and set `DOTNET_ROOT` so the Avalonia publish uses 9, not 10. The project stays `net9.0`.

## Versions the installed kit must show

- Package `mscc`: **1.0.112**. The official script reads `Version:` from `rpi/mscc-deb/packaging/DEBIAN/control` (currently 1.0.112) and writes `installers/linux/mscc_1.0.112_amd64.deb`. Do not edit the Pi control. Do not invent a different package number.
- Servers inside that package: **ms-sdr 3.216**, **recv 3.158**, **trans 3.164**.
- Package `mscc-avalonia`: **1.8.0**, or **1.8.0-1** if you use a Debian revision. The client `<Version>` stays 1.8.0.

`installers/linux/CHANGELOG.md` still says the shipped servers package is 1.0.105, and `INSTALL.md` tells people to install 1.0.105, but this machine has **1.0.102** installed and there is no `mscc_1.0.105_amd64.deb` in `installers/linux/`. After a successful build, update those two files to 1.0.112 and the new server numbers. Do not edit the Addendum.

## Build paths (use these; do not invent new ones)

### 1. Servers deb, from `linux/`

```bash
./linux-build/build-mscc-deb-amd64.sh
# -> installers/linux/mscc_1.0.112_amd64.deb
```

It stages copies of `linux/*-linux`, so it does not bump `version.h` in the repo, and it skips `bump-version` on ms-sdr. It therefore packages whatever `VERSION_MINOR` is in the work tree. **Before you run it, `linux/ms-sdr-linux/source/version.h` must be 216.** Commit that file as part of this command (cmd-126 left it uncommitted). If it has been reverted to 215, set it back to 216 and commit it. Do not run a repo-tree `make` that would bump it to 217.

Do **not** run `./linux-build/mscc-linux.sh all` or `./linux-build/mscc-linux.sh build` (those write `$HOME/mscc`). Do not copy `/tmp/mscc-126-test` into `$HOME/mscc`. The installed binaries must come from the `.deb`.

The script's substitution strings still matched the Pi `control` and `rpi/mscc-deb/build-deb.sh` when this brief was written. If the script later stops because one of those files changed, update **only** `linux-build/build-mscc-deb-amd64.sh`. Keep Ubuntu PortAudio as the mscc-portaudio build with rpath `/usr/local`. Do not edit `rpi/` or `Solidus/`.

### 2. Avalonia amd64 deb, from the single `Avalonia/` source

There is no current native `.sh` for `mscc-avalonia`. Do not use the stale `linux-build/mscc-ui-x64.sh`, `linux-build/mscc-ui-arm64.sh`, `linux-build/build-mscc-ui-deb-amd64.sh`, `linux-build/build-mscc-ui-deb-arm64.sh`, or `linux-build/run-avalonia.sh` scripts; they build the retired `mscc-ui` 0.6.x package into `$HOME/mscc-ui`. Leave those scripts alone unless one of them actually blocks the build (they are not on the paths above). Document any you skip in the report.

Fix or retire only what is needed to build from the single `Avalonia/` source (for example, passing `-p:MsccWindowsAudio=false`, or making the script see the .NET 9 SDK).

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet --version    # must print 9.0.318, not 10.0.115
cd Avalonia
pwsh -NoProfile -File ./build-mscc-avalonia-deb.ps1 -Arch amd64
# -> Avalonia/mscc-avalonia_<Version>_amd64.deb
```

The script's `dotnet publish` does not currently pass `-p:MsccWindowsAudio=false`. On Linux the csproj already defaults that property to false, but add `-p:MsccWindowsAudio=false` to the publish line if it is needed so this build uses the Linux path of the single `Avalonia/` source. Only change the script (or a wrapper) if that is required to pass the property or to pick the .NET 9 SDK. Do not change client behavior, and do not touch `UiChromeTheme.cs`.

`mscc-avalonia` 1.8.0 is already installed (files dated 2026-11-28, America/New_York). That build is older than cmd-124. A same-version `sudo apt install ./mscc-avalonia_1.8.0_amd64.deb` will be skipped as "already the newest version." Either bump only the Debian `Version:` to `1.8.0-1`, or tell Stew to use `sudo apt install --reinstall ./Avalonia/mscc-avalonia_1.8.0_amd64.deb`. Prefer the revision bump so `dpkg` records the new package. The csproj `<Version>` stays 1.8.0.

## Stop, install, verify

3. Before you stop anything, record a snapshot of `~/.local/mscc` (names, sizes, mtimes of `mscc.ini`, `remote-mic.ini`, `cal/`, and the other ini and cal files). You will compare after the install. A listing is enough; do not use a copied folder as the only proof.

4. Stop the running servers and client the normal way:

```bash
mscc stop
mscc-desktop-ctl stop
```

If `mscc-avalonia` / `MSCC.Avalonia` is still running, quit it the normal way (do not `kill -9`). When this brief was written they were already stopped; check again.

5. Install both debs:

```bash
sudo apt install ./installers/linux/mscc_1.0.112_amd64.deb
sudo apt install ./Avalonia/mscc-avalonia_1.8.0-1_amd64.deb
# or, if you did not bump the Debian revision:
sudo apt install --reinstall ./Avalonia/mscc-avalonia_1.8.0_amd64.deb
```

Run the commands from the repo root so the relative paths work, or give Stew the full paths.

**`sudo` needs a password on stew-HP.** If `sudo -n true` fails (it did when this brief was written), **STOP.** Do not try to bypass it. Give Stew the exact commands, including the full paths, and wait. Do not invent a root path.

6. Verify the installed versions and that the cal and ini files in `~/.local/mscc` survived. Then stop. Do not `mscc start`, do not launch the client, do not Connect, do not key the radio.

```bash
dpkg -l mscc mscc-avalonia
mscc status
strings $HOME/mscc/ms-sdr | grep MSCC-VERSION
strings $HOME/mscc/sdrcore-recv | grep MSCC-VERSION
strings $HOME/mscc/sdrcore-trans | grep MSCC-VERSION
```

Expect `mscc` 1.0.112, `mscc-avalonia` 1.8.0 or 1.8.0-1, and the three server tags 3.216 / 3.158 / 3.164. Confirm `~/.local/mscc` cal and ini files are still there with the same sizes (postinst seeds only when the folder is missing or empty; it must not overwrite Stew's files). If a file is missing or was replaced, stop and say so in the report.

## Report and reply

Write `.mscc-coord/cmd-127-report.md` and commit it with no push. Also commit, with no push: this brief, `linux/ms-sdr-linux/source/version.h` at 216, and any allowed script / Debian-revision / `installers/linux/CHANGELOG.md` / `INSTALL.md` edits. Reply in chat with **only** the report commit hash and the path `.mscc-coord/cmd-127-report.md`.

The report includes: servers and Avalonia deb paths and package versions; the `mscc status` Versions section (mask IPs); confirmation that `~/.local/mscc` survived; any script you had to fix and any stale script you skipped; "not Connected, radio not keyed"; and the printable checklist below.

## Stew's check (not executed by Build)

Mask IPs in any log you paste (LF meter x.x.x.96, HF x.x.x.99). Do not start this list until the report is in and the installed versions are ms-sdr 3.216, recv 3.158, trans 3.164, and Avalonia 1.8.0 (or 1.8.0-1).

cmd-126 servers:

- [ ] Settings SWR meter on, Connect, TUN into a bad match: ms-sdr itself drops TX and refuses a new PTT/TUN/CAT key until RESET. Log: `TX refused: SWR meter fault not reset`.
- [ ] `CW_CARRIER` left unset (off). CW sounds as it does today.
- [ ] WSJT-X CAT still keys the radio (TUNE / FT8 as you usually do).

cmd-124 Linux SWR ini writer:

- [ ] First, open `~/.local/mscc/mscc.ini`. If it has `SWR_METER=0;`, change it to `SWR_METER=1;` or delete the line (this client no longer writes `SWR_METER=`). Today's file already has `SWR_METER=1;`.
- [ ] On Connect with Launch Servers, `~/.local/mscc/mscc.ini` has `SWR_METER_TO_GUI=1;` and `SWR_METER_IP=<ip>;` (the resolved IP, not the hostname). No `SWR_METER=0;` is left over. Other keys stay (`SWR_METER=1;` if it was already there, `SWR_METER_PORT`, and the rest of the file).
