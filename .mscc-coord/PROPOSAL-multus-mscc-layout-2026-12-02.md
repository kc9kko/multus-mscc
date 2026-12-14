# Proposal: folder layout for N8VET/multus-mscc

Draft for Stew. Written 2026-12-02 (America/New_York). **Read-only survey** of
`C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on Shack. No folders were
moved, deleted, or committed. This file is the only new file.

The aim is a repo a non-programmer can follow: a short list of top-level
folders with obvious names, finished kits easy to find, and a clear place to
work on code. This is a proposal only. Do not run the moves until Stew says go.

**Updates later the same day (Stew, 2026-12-02, afternoon).** Avalonia stays one
source folder with a small `build/` readme and per-flavor scripts (win-x64,
linux-x64, linux-arm64). The root `installers/` folder becomes `releases/`:
readmes, changelogs, and the small install helper only — kit binaries are
uploaded to GitHub Releases and are not committed. A root `testing/` folder
(Stew already created it: `testing/windows`, `testing/amd64`, `testing/arm64`)
is a scratch area to copy a kit onto a computer for an install test, then
clear. Offline installs must still be possible (a utilities kit comes later).
On Shack today, `installers/` has already been renamed to `releases/` on disk
(not committed); the kit binaries are still sitting in `releases/` and should
not be added to git. This file was updated in place; no source folders were
moved.

**Decisions after reorg 01 (Stew, 2026-12-02, mid-day).**

- **Pi source is Stew's, not a reference copy.** `rpi/` moves in *order 4*
  (with the Linux folder work) to `source/servers-rpi/`. Stew will edit it.
  It is not `reference/rpi/`. Ron may keep working in his own repo on a
  Pi 2W, an Orange Pi, and other side experiments. Those come into this
  repo only when a project is finished and Stew decides to support it.
  Do not fold Ron's experiments into `source/servers-rpi/` as they happen,
  and do not merge `rpi/` into `source/servers-linux/`.
- **Fresh history before the first push.** After order 6 is done and
  checked, and Stew explicitly says go, squash this repo to a **single
  new commit** on `main`, then push once to `N8VET/multus-mscc`. Do not
  push the multi-commit reorg history. Reorg 01 is already two local
  commits and has not been pushed; keep it that way until the squash.
  The squash itself is a later brief, not order 6.
- **SWR meters are two code trees, not one sketch with a switch.** HF
  current source is Ron's R4.2. LF is Stew's R4.1 (behind HF), copied
  from his Arduino folder. Layout and the `releases/` flavor names are
  in section 11 and in reorg 02.
- Reorg 01 is done (cleanup commit `0cdec3f`, report `4d0db3a`). The
  `linux-logs/` delete and the first `archive/` moves already happened.
- Reorg 02 is done (layout `cd60575`, report `a79456b`).

**Decisions after reorg 02 (Stew, 2026-12-02, afternoon) — order 3.**

- Avalonia moves to `source/client/` (one source tree, no amd64/arm64
  source split). Build scripts live in `source/client/build/` for
  win-x64, linux-x64, and linux-arm64. Scratch publish output is
  git-ignored. A finished test kit goes to `testing/windows`,
  `testing/amd64`, or `testing/arm64`. Official kits still go to
  `releases/` only when stable.
- Deploy **always** copies `factory/` and the current PSoC and keyer
  firmware into the working folder so a kit is complete. App version
  stays **1.8.0**. The kit has its own number, starting at **R12-02-0**,
  in `source/client/kit-versions.md`. That file is the source of the
  kit README version table (GUI, Windows servers, Pi servers, Ubuntu
  servers, PSoC firmware, keyer firmware) and of the GitHub Release
  notes table.
- `Avalonia.aip` moves to `source/client/Avalonia.aip`. Ron-repo
  absolute paths are fixed to this repo. `SourceDir=C:\mscc-avalonia`
  stays. A firmware-only utilities kit is later, not part of order 3.
- Brief: `.mscc-coord/reorg-03-avalonia-client.md`.
- Reorg 03 is done (layout `fbd4095`, report `f4fb959`).

**Decisions after reorg 03 (Stew, 2026-12-02, afternoon) — order 4.**

- Linux servers, PortAudio, packaging, and build scripts move to
  `source/servers-linux/` (short inner names: `ms-sdr`, `recv`, `trans`,
  and so on). `rpi/` moves to `source/servers-rpi/` as Stew's own source
  (inner names kept). They are not merged.
- Ubuntu packaging stands alone: the official packager is an **owned
  copy** at `source/servers-linux/packaging/mscc/` (copied from today's
  `rpi/mscc-deb`). The Ubuntu build script must not wrap
  `source/servers-rpi/mscc-deb`. Firmware in that kit comes from
  `radio-psoc-firmware/` and `keyer-buffer/` (plus flash tools under
  `firmware-programmers/`), not the WPF payload. The Solidus bootloader
  path is replaced with `firmware-programmers/debian/psoc-usb-bootload`.
  Those firmware trees stay at the repo root in this order (they move in
  a later order).
- Ubuntu ms-sdr stays 3.216 and Pi ms-sdr stays 3.227. Porting the
  two-meter SWR work is later. Shack does not build `.deb` files;
  verification is path and grep only. Real builds are later on stew-HP
  and the Pi.
- Stale `linux-build` Avalonia-Migration scripts and `drop-installers.sh`
  go to `archive/linux-build-stale/` (not deleted). `portaudio-install/`
  goes to `archive/portaudio-install/`. `keyer-buffer/.ca/build/` is
  untracked and ignored.
- Brief: `.mscc-coord/reorg-04-linux-rpi.md`.
- Reorg 04 is done (layout `5b8358f`, report `f90fd3d`).

**Decisions after reorg 04 (Stew, 2026-12-02, afternoon) — order 5.**

- Windows servers move to `source/servers-windows/`. OutDir becomes
  `source/servers-windows/output/` (`..\output\` in the vcxproj
  files), and that folder is **git-ignored**. Official verification
  builds use the existing **MFC|Win32** configuration, not Release
  x64 (the programs are 32-bit). The ms-sdr PreBuildEvent that
  increments `VERSION_MINOR` is disabled for that verification build
  so Windows ms-sdr stays **3.219**.
- `mscc-remote-audio/` moves with them to
  `source/servers-windows/mscc-remote-audio/`.
- Firmware trees move to `source/firmware/`: `radio-psoc/`, `keyer/`,
  `programmers/`, plus a new canonical `black-pill/` for the shipping
  STM32 images. Those images currently live only in the WPF payload;
  `psoc-replacement-stm32` is gone from this repo. Windows
  `init-files` go to `source/servers-windows/init-files/`. The
  payload `utilities/` folder goes to `source/firmware/utilities/`.
- Every live consumer is retargeted in the same commit (Avalonia
  deploy and stage, Ubuntu and Pi packagers, WPF `stage.ps1` paths
  only). The WPF payload is no longer a source for Stew's kits.
- **WPF client source belongs in `archive/`, not `reference/`.** Ron
  keeps the live WPF client in `mscc-station`. That leftover
  `mscc-ui/` move (WPF source, WPF installer, old `Release/` drops,
  loose notes) is the next order, after servers and firmware have
  left. This repo will not grow a `reference/` folder.
- Brief: `.mscc-coord/reorg-05-windows-servers-firmware.md`.
- Reorg 05 is done (layout `d11d24b`, report `2465694`).

**Decisions after reorg 05 (Stew, 2026-12-02, afternoon) — order 5b.**

- Leftover `mscc-ui/` (WPF client source, WPF installer, old
  `Release/` drops, loose notes) moves to `archive/wpf/`. This repo
  will not grow a `reference/` folder. The root `mscc-ui/` folder
  will be gone after this order. Archived binaries are untracked,
  ignored, and left on disk; they are not deleted.
- `utility-scripts/` moves to `tools/scripts/`. These are live helper
  tools (IQ, audio, USB, calibration), not archive material.
  `pill-diag.exe` under `Windows/dist/` is untracked and ignored.
- Canonical flash tools under `source/firmware/programmers/` stay
  tracked. The three small unique files in
  `source/firmware/utilities/` (`bootloader.exe`,
  `Bootloader_Utils.dll`, `CyUSB.dll`) stay tracked. The four Visual
  C++ redistributable installers in that same folder are untracked,
  ignored, and left on disk.
- The stale `keyer-buffer` path in `KEYER-MEMORY-GUI-GUIDE.md` is
  fixed. `cross-arm64.sh` drops its `mscc-ui/` PortAudio fallback.
- Brief: `.mscc-coord/reorg-05b-mscc-ui-cleanup.md`.
- Reorg 05b is done (layout `ddad717`, report `caf709b`).

**Decisions after reorg 05b (Stew, 2026-12-02, afternoon) — order 6.**

- Rewrite the living docs (`CLAUDE.md`, `AGENTS.md`, `README.md`,
  `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`) for this repo
  (`N8VET/multus-mscc`) and for Stew's ownership. Stew owns Avalonia,
  the Windows / Ubuntu / Pi servers, PSoC and keyer firmware, flash
  tools, SWR HF and LF, and Maximus. Ron stays on the WPF client in
  `mscc-station`. Finished Ron projects come over only if Stew
  chooses.
- Park the current root docs and the obsolete `handoff.md` under
  `archive/docs/` so the old text is not lost. New `AGENTS.md` must
  not require reading `handoff.md`.
- Untrack `archive/Avalonia-Migration/publish/` (leave on disk, ignore).
- Write `docs/NOT-IN-GIT-COPY-LIST.md` from a fresh measurement on
  Shack. It lists every ignored or untracked folder group, with
  path, size, what it is, and whether NEW-HP needs it (needed to
  build, useful as reference, or not needed). Include a refresh
  command (`git status --ignored`). Stew will copy from that list
  by hand.
- Put a later-items list, with a priority on each item, in the
  living docs. The first later item is the Pi 3.227 two-meter SWR
  work and `TO_GUI=1` port to Windows and Ubuntu (Ron flagged this
  urgent). Do not start later items in order 6.
- Brief: `.mscc-coord/reorg-06-docs.md`.
- No squash and no push in order 6. After order 6 is reviewed, a
  later brief covers the squash and the first push. Stew must say
  go before either happens.

## 1. Proposed top-level tree (10 folders)

```
multus-mscc/
  releases/            current *stable* kit of each flavor (docs; meter .bin in git)
    windows-avalonia/    Stew's current Windows kit (Avalonia)
    windows-legacy-wpf/  last WPF Windows kits, kept for history (Ron's client)
    ubuntu-amd64/        Ubuntu servers + Avalonia .deb pair
    pi-arm64/            Raspberry Pi 64-bit kit, when you ship one
    utilities/           offline/utilities kit, later
    swr-meter-hf/        current stable HF meter .bin (tracked)
    swr-meter-lf/        current stable LF meter .bin (tracked)
  testing/             scratch copies for an install test (then clear)
    windows/
    amd64/
    arm64/
  factory/             master calibration files (freq, iq, power)
  swr-meter/           SWR meter project (its own product; talks to MSCC)
    README.md
    HF/HF_SWR_R4_2/      current HF firmware (Arduino folder name = .ino name)
    LF/LF_SWR_R4_1/      current LF firmware (different code, behind HF)
    desktop-app/
    docs/
  docs/                operator guides and how-to notes
    NOT-IN-GIT-COPY-LIST.md   ignored/untracked groups on Shack, for a copy to NEW-HP
  source/              all the MSCC code you work on
    client/              Avalonia (one tree + build/ scripts + kit-versions.md)
    servers-windows/     ms-sdr, recv, trans, mscc-init, remote-audio
      init-files/        Windows kit default INI files
      output/            where a Windows server build lands (git-ignored)
    servers-linux/       Ubuntu servers, packaging, PortAudio, build scripts
    servers-rpi/         Stew's Pi servers (today's rpi/; he will edit these)
    firmware/
      radio-psoc/        PSoC radio firmware
      keyer/             PIC keyer firmware (the one in the radio)
      programmers/       flash tools (PSoC, keyer, STM32)
      black-pill/        shipping STM32 / Black Pill images
      utilities/         Windows bootloader tools (VC++ redistributables stay on disk, untracked)
  tools/               helper scripts only (not Ubuntu packaging)
    scripts/             former utility-scripts (Windows and Pi helpers)
  archive/             parked, not used by a build
    wpf/                 leftover WPF client, WPF installer, old Release drops
    keyer-standalone/
    oboe-main/
    docs/                parked CLAUDE / AGENTS / WHERE-THINGS-LIVE / handoff snapshots
    Avalonia-Migration/
    portaudio-install/
    swr-meter-HF_SWR_R4_1/   Stew's original HF R4.1 snapshot
    remote-audio-thoughts-ron.odt
  .mscc-coord/         notes, briefs, this proposal
  README.md, CLAUDE.md, AGENTS.md, INSTALL-UBUNTU.md, .gitignore
```

**Stays at the root on purpose**

- `releases/` — one folder per flavor for the *current stable* release.
  Flow: build, copy into `testing/` (OneDrive sync) and try it, then when
  it is stable put the current kit in the matching `releases/` folder *and*
  upload it to a GitHub Release. MSCC `.exe` / `.deb` kits are **not**
  committed. SWR meter `.bin` files **are** committed under
  `releases/swr-meter-hf/` and `releases/swr-meter-lf/`. Older kits on
  disk can sit in untracked `releases/_old/` (ignored). Work-in-progress
  stays in `testing/`.
- `swr-meter/` — its own product. HF and LF are different meters / different
  code (HF is R4.2, LF is R4.1 and behind). Arduino requires the `.ino`
  name to match the folder name, so the trees are `HF/HF_SWR_R4_2/` and
  `LF/LF_SWR_R4_1/`.
- `testing/` — already created. Copy a kit here, install from it (including
  offline, with every `.deb` or `.exe` the machine needs sitting in that
  folder), then clear it. Do not commit the copies.
- `factory/` — the master cal trees. Every kit should keep taking a copy of
  this folder.
- `docs/` — manuals you open, not code you compile.
- `.mscc-coord/` — working notes, already a name you know.

**Deleted (not moved):** `linux-logs/` (three old stdout files, nothing uses them).

**Not extra product folders:** Windows server build output stays under
`source/servers-windows/output/`. Ubuntu build scripts and PortAudio source
live inside `source/servers-linux/` (see section 10), not as extra top-level
folders.

## 2. How you would use it day to day

| What you want | Where to look |
|---|---|
| The current stable kit of each flavor | `releases/windows-avalonia`, `releases/windows-legacy-wpf`, `releases/ubuntu-amd64`, `releases/pi-arm64`, `releases/utilities`, `releases/swr-meter-hf`, `releases/swr-meter-lf` |
| A kit you are about to install and try | `testing/windows`, `testing/amd64`, or `testing/arm64` (then clear) |
| SWR meter source (HF and LF are separate) | `swr-meter/` (root; see section 11) |
| Calibration files that must be inside those kits | `factory/` (copied into the kit; do not edit copies inside a kit) |
| Avalonia client source and flavor build scripts | `source/client/` (plus `source/client/build/`) |
| Windows server source | `source/servers-windows/` |
| Fresh Windows server programs after a build | `source/servers-windows/output/` (git-ignored) |
| Ubuntu servers, packaging, PortAudio, build scripts | `source/servers-linux/` (one folder; see section 10) |
| Pi servers (Stew's working tree) | `source/servers-rpi/` (moved in order 4) |
| PSoC, keyer, Black Pill images, and flash tools | `source/firmware/` |
| WPF source (not Stew's live client; parked) | `archive/wpf/` (order 5b) |
| Old trees you do not want to trip over | `archive/` |

The Avalonia Windows installer still packs whatever is in the live folder
`C:\mscc-avalonia` (that path does not change). **Decided:** deploy always
copies `factory/` and the current PSoC and keyer firmware into that folder
so the kit is complete. A firmware-only utilities kit is a later item.

## 3. Move table (current → new)

Use `git mv` when the time comes, so history is kept. Paths are from the repo
root.

| Current path | New path | Notes |
|---|---|---|
| `Avalonia/` | `source/client/` | Your client. Done in order 3. `kit-versions.md` and `build/` scripts live here. |
| `Avalonia.aip` | `source/client/Avalonia.aip` | Order 3: fix SetupFolder / IconFile / Readme to this repo (relative). Keep `SourceDir=C:\mscc-avalonia`. SetupFolder is `testing/windows`. |
| `mscc-ui/windows-work-tree/ms-sdr-MKII/` | `source/servers-windows/ms-sdr-MKII/` | |
| `mscc-ui/windows-work-tree/SDRcore-recv/` | `source/servers-windows/SDRcore-recv/` | |
| `mscc-ui/windows-work-tree/SDRcore-trans/` | `source/servers-windows/SDRcore-trans/` | |
| `mscc-ui/windows-work-tree/mscc-init/` | `source/servers-windows/mscc-init/` | |
| `mscc-remote-audio/` | `source/servers-windows/mscc-remote-audio/` | Includes `MsccRemotePhones`. |
| `mscc-ui/Release/windows-wpf/*.exe` and `windows-avalonia/*.exe` (server programs and DLLs only) | seed then rebuild into `source/servers-windows/output/` | After OutDir is retargeted, a new `MFC|Win32` build fills `output/`. That folder is git-ignored. Do not commit the rebuilt programs. Do not copy the old R9 installer `.exe` files or `.pdb` files. Untrack the old `Release/` binaries and leave them on disk. |
| `linux/` | `source/servers-linux/` | See section 10 for the inner layout. Done in order 4. |
| `radio-psoc-firmware/` | `source/firmware/radio-psoc/` | Order 5. |
| `keyer-buffer/` | `source/firmware/keyer/` | Order 5. Keep `Release/*.hex`. |
| `swr-meter/` | stays at repo root, rearranged (see section 11 and reorg 02) | HF and LF are separate trees (`HF/HF_SWR_R4_2/`, `LF/LF_SWR_R4_1/`). Original HF R4.1 goes to `archive/`. |
| `firmware-programmers/` | `source/firmware/programmers/` | Order 5. |
| `mscc-ui/installer/windows/payload/Black Pill Firmware/*.bin` (the three shipping images) | `source/firmware/black-pill/` | Order 5. The `psoc-replacement-stm32` source tree is gone from this repo. Flash tools stay under `programmers/windows/stm32-flash/`. |
| `mscc-ui/installer/windows/payload/utilities/` | `source/firmware/utilities/` | Order 5. Avalonia still does not ship the four VC++ redistributable exes. |
| `mscc-ui/installer/windows/payload/init-files/` | `source/servers-windows/init-files/` | Order 5. Windows kit defaults, not firmware. |
| `linux-build/` (Ubuntu server scripts only) | `source/servers-linux/build/` | Do not leave a separate top-level or `tools/linux-build` folder. Every script's `ROOT=` must be retargeted to the repo root (they will sit two or three levels down). High risk if missed. Stale Avalonia-Migration scripts in this folder are retired (section 10). |
| `utility-scripts/` | `tools/scripts/` | Order 5b. `pill-diag.exe` is untracked and left on disk. |
| `portaudio/` | `source/servers-linux/portaudio/` | Vendored source used to build `mscc-portaudio`. |
| `portaudio-install/` | `archive/portaudio-install/` | Not used by the current package build. |
| `rpi/` | `source/servers-rpi/` | **Order 4**, with the Linux moves. This is Stew's Pi tree; he will edit it. Retarget Ubuntu scripts that still call `rpi/` in the same order. Do not put Ron's Pi 2W / Orange Pi experiments here unless Stew later chooses to support them. |
| `mscc-ui/windows-work-tree/mscc-mscc/` | `archive/wpf/windows-work-tree/mscc-mscc/` | WPF source. **Order 5b.** Belongs in `archive/`, not `reference/`. Ron keeps the live WPF client in `mscc-station`. |
| `mscc-ui/installer/windows/` | `archive/wpf/installer/windows/` | **Order 5b.** Payload binaries are untracked and left on disk. |
| `mscc-ui/windows-work-tree/CLAUDE.md` and README | moved to `source/servers-windows/` in order 5 (server notes) | Loose WPF notes under `mscc-ui/` go to `archive/wpf/` in order 5b. |
| `keyer-standalone/` | `archive/keyer-standalone/` | |
| `oboe-main/` | `archive/oboe-main/` | |
| `mscc-ui/Avalonia-Migration/` | `archive/Avalonia-Migration/` | |
| `remote audio thoughts ron.odt` | `archive/remote-audio-thoughts-ron.odt` | |
| `linux-logs/` | *(delete)* | `git rm -r linux-logs` |
| `handoff.md` | `.mscc-coord/handoff.md` | Old planning note. |
| `MSCC-FACTORY-CAL-NUMBERS.md`, `MSCC-POLISH-AND-FACTORY-PLAN.md` | `docs/` | |
| Loose notes under `mscc-ui/` (`README.md`, punch lists, images) | `archive/wpf/` | Order 5b. Historical WPF notes, not current operator guides. |
| `installers/` (already renamed; reorg 01 tracked the docs) | `releases/` with named flavor folders (reorg 02) | `windows-avalonia/`, `windows-legacy-wpf/`, `ubuntu-amd64/`, `pi-arm64/`, `utilities/`, `swr-meter-hf/`, `swr-meter-lf/`. MSCC kits are not committed; meter `.bin` files are. |
| `testing/` | *(already created; no move)* | Empty subfolders `windows/`, `amd64/`, `arm64/`. Leave untracked or gitignore the contents. |
| `factory/` | *(no move)* | |
| `docs/` | *(no move, other notes may join it)* | |
| `.mscc-coord/` | *(no move)* | |
| `CLAUDE.md`, `AGENTS.md`, `README.md`, `INSTALL-UBUNTU.md`, `.gitignore` | *(no move; text inside must be updated)* | |

**Do not move leftover kits into `releases/` or commit them:** old debs under
`mscc-ui/Release/avalonia/` and `Avalonia-Migration/`, the old R9 installer
copies in `windows-wpf/`, and the binaries already sitting in `releases/`
(for example `mscc_1.0.102_amd64.deb` and the R11 Windows installers). Those
are leftovers. If you want one current kit on hand for an offline test, copy
it into `testing/` instead.

After the moves, the empty `mscc-ui/` folder should be removed.

## 4. WPF goes to `archive/` (decided) and the Pi tree (done in order 4)

**Pi is done:** `rpi/` is `source/servers-rpi/`. Stew will modify it. It is
not a reference copy. Ubuntu packaging is an owned copy under
`source/servers-linux/packaging/mscc/` and does not wrap the Pi tree.
Ron's Pi 2W, Orange Pi, and other side work stay in *his* repo until a
project is finished and Stew decides to support it here.

**WPF is decided:** the WPF client source in this repo is a snapshot, not
Stew's live work. Ron keeps the live WPF client in `mscc-station`. The
copy here belongs in `archive/wpf/`, not in a `reference/` folder. This
repo will not grow a `reference/` folder.

Order 5 has taken the Windows servers and the firmware trees out.
Order 5b moves leftover `mscc-ui/` (WPF source, WPF installer, old
`Release/` drops, loose notes) to `archive/wpf/` and moves
`utility-scripts/` to `tools/scripts/`.

## 5. Path references that would break, and how risky the fix is

Risk: **High** = a missed edit and a build or installer is wrong or empty.
**Medium** = build may still run but from the wrong tree, or a helper script
fails. **Low** = docs or comments only.

### Must fix in the same change as the moves (High)

| File | Lines (today) | What it points at | Fix | Risk |
|---|---|---|---|---|
| `mscc-ui/windows-work-tree/ms-sdr-MKII/ms-sdr.vcxproj` | 38, 69 | OutDir `..\..\Release\windows-wpf\`; also xcopies `$(ProjectDir)..\..\..\factory` | After the move, set OutDir to `..\output\` (i.e. `source/servers-windows/output/`). Factory xcopy becomes `$(ProjectDir)..\..\..\factory`. | **High.** These OutDir values are *relative*, not absolute. If we move the projects and leave them alone, Visual Studio will write into the wrong folder (likely `source/Release/windows-wpf/`). |
| `.../mscc-init/SDRcore.vcxproj` | 40 | Same OutDir `..\..\Release\windows-wpf\` | Same `..\output\`. | **High.** |
| `.../SDRcore-recv/SDRcore.vcxproj` | 40 | Same | Same. | **High.** |
| `.../SDRcore-trans/SDRcore.vcxproj` | 89 | Same | Same. | **High.** |
| `mscc-ui/installer/windows/stage.ps1` | 10–16, 52–94 | Finds repo root via `mscc-ui`, then `Release\windows-wpf`, WPF client bins, repo-root `factory/`, `firmware-programmers\`, `keyer-buffer\Release`, `radio-psoc-firmware\<tree>\Release`, and `psoc-replacement-stm32\` (that last tree is not in this repo). | Order 5 retargets this script to `source/servers-windows/output/` and `source/firmware/` (Black Pill from `black-pill/`, not the missing `psoc-replacement-stm32` tree) but does not run it. The leftover WPF installer moves to `archive/wpf/installer/` in the next order. | **High.** This is the script that gathers servers + factory + firmware for a Windows kit. |
| `linux-build/build-mscc-deb-amd64.sh` | 15, 26, 29, 30, 62, 90, 98 | `ROOT` is parent of `linux-build/`. `RPI="$ROOT/rpi"`. **Broken today:** `BOOTLOADER_SRC="$ROOT/Solidus/servers/psoc-usb-bootload-linux"` (Solidus is already gone). Builds from `$ROOT/linux/$t`. Copies firmware from `$ROOT/mscc-ui/installer/windows/payload/`. Writes the kit to `$ROOT/installers/linux`. | Set `ROOT` to the repo root (`$HERE/../..` after the script moves to `tools/linux-build`). Point bootloader at `source/firmware/programmers/debian/psoc-usb-bootload`. Point servers at `source/servers-linux`. Copy firmware from `source/firmware/...` (same idea as `build-mscc-firmware-deb.sh`), not from the WPF payload. Point `RPI` at `source/servers-rpi` (order 4, same change). Do not write kits into git; write to a work folder or `testing/amd64/`, then the current kit to `releases/ubuntu-amd64/`. | **High.** This is the Ubuntu servers package. The Solidus path is already a break, even with no reorg. |
| `linux-build/build-mscc-firmware-deb.sh` | 16–18, 21 | `PKG_SRC="$ROOT/linux/mscc-firmware-deb/packaging"`, `OUT_DIR="$ROOT/linux/mscc-firmware-deb"`, `FW_ROOT="$ROOT/radio-psoc-firmware"`. Comment cites `stage.ps1`. | New `ROOT`; `source/servers-linux/mscc-firmware-deb`; `source/firmware/radio-psoc`. | **High.** |
| `linux-build/build-mscc-portaudio-amd64.sh` | 8–11 | `PA_SRC="$ROOT/portaudio"`, output and packaging under `$ROOT/linux/mscc-portaudio`. | `tools/portaudio` and `source/servers-linux/mscc-portaudio`. Plus the `ROOT` depth fix. | **High.** |
| `linux-build/drop-installers.sh` | 10–11, 54–81 | Copies newest debs from `linux/`, `rpi/`, `mscc-ui/Release/avalonia/`, `mscc-ui/Avalonia-Migration`, and a WPF installer from `mscc-ui/Release/windows-wpf/mscc-net9-R*-install.exe`. Destination `installers/` is already correct. | Update sources to `source/servers-linux`, `source/servers-rpi`, `source/client`. For Windows, copy Stew's Avalonia installer rather than looking for `mscc-net9-R*` under the old WPF drop folder. Destination is `testing/` then `releases/…`, not a git-tracked kits folder. | **High** if you still use this script. |
| `linux-build/mscc-linux.sh` | 115–117 | Builds `$LINUX/$t`; special case `firmware-programmers/debian/psoc-usb-bootload`. | New paths; `ROOT` depth. | **High.** |
| `linux-build/cross-arm64.sh` | ~165 | Same bootloader special case under `firmware-programmers/rpi/`. Compiles `rpi/` sources, not `linux/`. | `source/servers-rpi` and `source/firmware/programmers/rpi`. `ROOT` depth. | **High** only if you still cross-build Pi binaries from this repo. |
| `Avalonia/deploy-to-working-folder.ps1` | 6, 14, 48–49 | Default target `C:\mscc-avalonia` (leave that). Default `ServerSource` was `mscc-ui\Release\windows-avalonia`. Order 3 already computes `$Repo` from the repo root (`source/client/build/`) and copies `factory/` plus PSoC / keyer firmware. Order 5 changes the default `ServerSource` to `source/servers-windows/output/` and stops reading Black Pill, utilities, and init-files from the WPF payload. Do not point ServerSource at `windows-wpf`. | **High.** A missed `$Repo` fix after the move ships missing servers. |
| `Avalonia.aip` | 41, 43, 44, 107 | `SetupFolder=C:\Users\n8vet\OneDrive\Documents\github\mscc-station\installers\windows` — **Ron's repo**. `IconFile` and `Readme` also point into `mscc-station`. `SourceDir=C:\mscc-avalonia` is the live working folder and should stay. | Set `SetupFolder` to this repo's `installers\windows`. Point `IconFile` / `Readme` at `source/client\...`. Leave `SourceDir` as `C:\mscc-avalonia`. | **High.** Even with no folder reorg, a new Avalonia installer would be written into Ron's tree if you opened this project as-is. |

### Fix in the same change (Medium)

| File | Lines (today) | What it points at | Fix | Risk |
|---|---|---|---|---|
| `linux-build/mscc-ui-x64.sh` | 12, 59–66 | `AVA="$ROOT/mscc-ui/Avalonia-Migration"` | `source/client`. This script is already stale. | **Medium.** Wrong tree or a missing path. Prefer `source/client` or retire the script in favor of `source/client/build-mscc-avalonia-deb.ps1`. |
| `linux-build/mscc-ui-arm64.sh` | 9 | Same Avalonia-Migration path. | Same. | **Medium.** |
| `linux-build/run-avalonia.sh` | 8–9 | `mscc-ui/Avalonia-Migration/src/...` | `source/client/src/...`. | **Medium.** |
| `linux-build/build-mscc-ui-deb-amd64.sh` and `...-arm64.sh` | 11, 76–79 (amd64); similar on arm64 | `RELEASE="$ROOT/mscc-ui/Release/avalonia/x86_64"` (or `arm64`). Source UI is the old Migration tree. | Write the deb next to `source/client` or straight to `installers/linux`. | **Medium.** Stale, but still referenced by `drop-installers.sh`. |
| `linux/mscc-init-linux/SDRcore.vcxproj` and `linux/SDRcore-trans-linux/SDRcore.vcxproj` | 40 and 89 | OutDir `..\..\Release\` (today that is the *repo-root* `Release\`, almost certainly unused; Ubuntu builds use `make`). | Leave them, or point at a local unused folder. Do not treat these as the Ubuntu build. | **Medium** only if someone opens the `.sln` after the move and wonders where the `.exe` went. |
| `mscc-ui/installer/windows/MSCC.aip` | 44–47 | `SetupFolder=..\..\..\installers\windows` (relative — good). `SourceDir=payload` (relative — good if the `.aip` stays next to `payload/`). | If the folder later moves to `archive/wpf/installer/`, recount the `..\` depth to reach repo-root `releases/windows-legacy-wpf/`. Not part of order 5. | **Medium** if you still build a WPF installer from this repo; otherwise Low. |
| `Avalonia/publish-for-windows.ps1` | 5–17 | Uses `$Root` = the Avalonia folder, writes `publish\win-x64-sc`. | No repo-root paths. Works after the folder move if you run it from `source/client/`. | **Low–Medium** (docs and shortcuts that say `Avalonia\publish-for-windows.ps1` must be updated). |
| `Avalonia/publish-for-pi.ps1`, `build-mscc-avalonia-deb.ps1`, `stage-avalonia-installer.ps1` | relative to the Avalonia folder | Same pattern. `stage-avalonia-installer.ps1` also opens repo-root `Avalonia.aip`. | Update the `.aip` path to `source/client/Avalonia.aip`. | **Medium.** |
| WPF `MSCC.Wpf.csproj` / `MSCC.Remote.csproj` | 57–66 and 27–29 | Absolute post-build copy to `C:\mscc-net9`. | Leave this. WPF is going to `archive/`, not being developed here. Do not retarget it at `C:\mscc-avalonia`. | **Low** for your work; **High** if a Build ever compiled WPF without noticing. |
| `radio-psoc-firmware/copy-release.py` and `*/copy-release.bat` | comments | They talk about `radio-psoc-firmware\copy-release.py`. Scripts themselves are relative to the firmware tree. | Update comments; check the `.py` still locates trees as siblings. | **Low–Medium.** |

Debian `control` / `postinst` files use install paths such as `/usr/share/mscc`,
not repo paths. No change needed there.

`.csproj` project references inside Avalonia (`..\MSCC.Core\...`) stay valid
because the two projects move together.

### Docs and maps (Low, but do them in the same change so you are not reading old paths)

| File | What to update |
|---|---|
| `CLAUDE.md` | Lines 5–6, 40–48, 79–102, 119, 150–157: `rpi/`, `mscc-ui/windows-work-tree`, `Avalonia/`, `mscc-ui/installer/windows/stage.ps1`, OutDir `mscc-ui/Release/windows-wpf/`. Also still describes Ron's "cut release" and Ron's GitHub — rewrite for this repo. |
| `AGENTS.md` | Lines 40, 61–74, 133: same old paths and "Ron owns rpi / Solidus". |
| `README.md` | Still clones `w4mmp-ron/mscc-station`. Replace with this repo's URL and the new folder table. |
| `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` | Whole map (sections 1–8 especially). Written 2026-11-30 for the shared repo. Needs a Stew-repo edition: `installers/` still at the root; servers output becomes `source/servers-windows/output/`; Avalonia is `source/client/`; factory still at the root; note that this repo *does* track `installers/`. |
| `linux-build/README.md`, `installers/README.md`, `INSTALL-UBUNTU.md` | Script paths become `tools/linux-build/...`; drop Avalonia-Migration and `mscc-ui/Release/avalonia`. |
| Nested README / CLAUDE under `rpi/`, `mscc-ui/`, firmware trees | Path mentions in passing; update if the file is still used. |

## 6. Windows server OutDir — leave it alone for v1?

**No. If the server projects move, OutDir cannot be left as-is.**

What people call an "absolute path" in those Visual Studio projects is actually
relative:

```
<OutDir>..\..\Release\windows-wpf\</OutDir>
```

From `mscc-ui/windows-work-tree/ms-sdr-MKII/` that correctly lands in
`mscc-ui/Release/windows-wpf/`. From the new
`source/servers-windows/ms-sdr-MKII/` the same text would land in
`source/Release/windows-wpf/`, which will not exist, and `stage` / deploy
would not see the new programs.

Recommendation:

- In the *same* change as the move, set all four Windows server OutDir values
  to `..\output\` (`source/servers-windows/output/`).
- `output/` is **git-ignored**. Do not commit the rebuilt programs. Seed
  the folder from today's `mscc-ui/Release/windows-avalonia/` drop (the
  eight files deploy already copies, including `msvcr100.dll` and
  `vcruntime140.dll`, which the vcxproj post-build does not copy), then
  rebuild with **MFC|Win32**. Do not use Release x64.
- The ms-sdr project runs `increment-version.ps1` as a PreBuildEvent.
  A verification build must disable that event so Windows ms-sdr stays
  3.219.
- Do not point OutDir at `releases/` or `installers/`. Those folders are
  for finished kits, not compiler output.
- Leave the live-PC folders alone: `C:\mscc-net9` (WPF install) and
  `C:\mscc-avalonia` (Avalonia working folder). Those are not in the repo.

The only true absolute paths in the installer/client projects are:

- `Avalonia.aip` → Ron's `mscc-station` folder (must fix).
- `Avalonia.aip` `SourceDir=C:\mscc-avalonia` (keep).
- WPF post-build copy to `C:\mscc-net9` (keep, if WPF stays reference-only).

The "safer v1" idea of leaving the Windows server trees in `mscc-ui/` is
withdrawn. Order 5 moves them, and changes OutDir in the same commit.

## 7. How to do the work: two commands, not one

Do **not** move folders in one command and fix scripts in a later command.
In between, nothing would build.

Recommended split:

1. **Reorganize command (moves + path fixes, no compile required).**
   Create the new folders; `git mv` according to the table; delete
   `linux-logs/`; retarget every High and Medium item above, including
   OutDir, the Solidus bootloader path, `deploy-to-working-folder.ps1`
   server source, `Avalonia.aip` `SetupFolder` / icon / readme, Ubuntu
   firmware copy (stop using the WPF payload), and `ROOT=.../../..` in
   every script that moves to `tools/linux-build`. Update `CLAUDE.md`,
   `AGENTS.md`, `README.md`, and `MSCC-WHERE-THINGS-LIVE.md`. Extend the
   Avalonia deploy (or add a small stage script) so `C:\mscc-avalonia`
   gets `factory/` and firmware. Do not commit until command 2 is green,
   unless you want a checkpoint commit on a branch.

2. **Verify command (build and path checks only, no more moves).**
   - MSBuild the three Windows servers (MFC; ms-sdr Win32, recv/trans x86)
     and confirm the programs landed in `source/servers-windows/output/`.
   - Confirm `factory/` was copied next to them (ms-sdr already does this
     in the project).
   - Run `git check-ignore` / a path-exists check: every path in the
     rewritten `stage` / deploy / linux-build scripts actually exists.
   - `bash -n` the `tools/linux-build` scripts (syntax only, on Shack or
     Ubuntu).
   - Optional: `publish-for-windows.ps1` from `source/client/` (does not
     need to deploy if you are not ready to touch `C:\mscc-avalonia`).

Ubuntu packaging already stands alone after order 4 (owned copy under
`source/servers-linux/packaging/mscc/`). Leftover `mscc-ui/` (WPF) moves
to `archive/wpf/` in order 5b. This repo will not grow a `reference/`
folder.

## 8. First push: one fresh commit, after order 6

Do **not** push after each reorg order. After order 6 is finished and
reviewed, and Stew explicitly says go, a later brief will squash the
local history to a **single commit** on `main` (new tree, current
`.gitignore`, layout, scripts, and docs, including
`docs/NOT-IN-GIT-COPY-LIST.md`). Then push that one commit to
`https://github.com/N8VET/multus-mscc.git`. Confirm `origin` is that
URL. Do not push to Ron's repo (`w4mmp-ron/mscc-station`). Do not
include leftover kits or build junk in that squash.

The squash brief is not written yet. When it is, it must require:

- Stew's explicit go, after this order 6 review
- one new commit on `main`, not a push of the multi-commit reorg history
- no tracked kit `.exe` or `.deb`, no `source/servers-windows/output/`,
  no `publish/` under `archive/`, no secrets, radio IPs masked
- `git ls-files -ci --exclude-standard` empty
- no tracked file over 100 MiB
- origin is `https://github.com/N8VET/multus-mscc.git` only

Until then, keep committing locally only.

## 9. Open questions (Stew)

1. *(Decided.)* `rpi/` is `source/servers-rpi/` (order 4). WPF client
   source belongs in `archive/wpf/`, not `reference/`. That leftover
   `mscc-ui/` move is order 5b. Stew does not develop WPF here;
   Ron keeps the live WPF client in `mscc-station`.
2. *(Decided.)* `source/servers-windows/output/` is the name, and it is
   git-ignored. Programs Visual Studio just built are not committed.
3. *(Decided.)* Deploy always copies `factory/` and PSoC / keyer firmware
   into the working folder. App stays 1.8.0; the kit number starts at
   R12-02-0 (`source/client/kit-versions.md`). A firmware-only utilities
   kit is later.
4. *(Done in reorg 01.)* `linux-logs/` deleted; `keyer-standalone`,
   `oboe-main`, and `Avalonia-Migration` are under `archive/`.


## 10. Linux: what is needed, what is old, and how to make it one folder

Surveyed 2026-12-02 afternoon (America/New_York) on Shack, read-only. This
answers Stew's question about the many Linux-related folders, including
PortAudio.

### Short answer

You do need Ubuntu server *code*, Ubuntu *packaging*, the *build scripts*,
and the *PortAudio source* that those scripts compile. You do not need five
separate top-level folders for that. Fold them into **one** place:
`source/servers-linux/`.

The `rpi/` tree is a close cousin of `linux/`, not the same copy of the code.
It becomes Stew's working Pi tree at `source/servers-rpi/` (order 4).
Do not mix it into the Ubuntu
folder until you have ported any Pi-only fixes you still want (the two-meter
SWR work in Pi ms-sdr 3.227 is the obvious one).

The Avalonia *client* for Linux does not go in this folder. It stays in
`source/client/` with the other flavor build scripts (`linux-x64`,
`linux-arm64`).

### Folder / what it is / needed? / where it goes

| Folder today | What it is | Needed for Ubuntu? | Where it goes |
|---|---|---|---|
| `linux/ms-sdr-linux`, `SDRcore-recv-linux`, `SDRcore-trans-linux`, `mscc-init-linux`, `mscc-init-files-linux` | The Ubuntu server programs (and init files). This is the code a Ubuntu kit compiles. | **Yes.** The official amd64 servers script builds these three programs from `linux/`. | `source/servers-linux/ms-sdr`, `recv`, `trans`, `mscc-init`, `init-files` |
| `linux/helpers`, `linux/udev` | Start/stop scripts, virtual-audio helper, udev rules. Used by a local `~/mscc` install (`mscc-linux.sh`). The official `.deb` currently takes `mscc.sh` from Ron's Pi binaries folder, not from here. | **Yes, keep** (and, when packaging stands alone, use these instead of borrowing Pi copies). | `source/servers-linux/helpers`, `udev` |
| `linux/tty0tty-master` | Kernel module for the virtual serial ports the kit installs. | **Yes** (the package still ships it). | `source/servers-linux/tty0tty` |
| `linux/mscc-portaudio/packaging` | The Debian control files for the Ubuntu `mscc-portaudio` package. | **Yes** (templates). The old `.deb` files next to them are leftovers. | `source/servers-linux/packaging/portaudio` |
| `linux/mscc-firmware-deb/packaging` | Templates for the `mscc-firmware` all-architecture package. Script reads `radio-psoc-firmware/`. | **Yes** (templates). Old `mscc-firmware_1.0.x_all.deb` files next to them are leftovers. | `source/servers-linux/packaging/firmware` |
| `linux/mscc-deb/` | An older Ubuntu packaging tree (control still says **Version 1.0.53**) plus old `mscc_1.0.42`–`1.0.53` debs. | **No, not as-is.** The official Ubuntu servers script does *not* use this folder. It wraps Ron's `rpi/mscc-deb/build-deb.sh` and the Pi control file (today **Version 1.0.114**). | In order 4: archive this 1.0.53 tree. Start `source/servers-linux/packaging/mscc/` as a copy of the Pi packager, then own it. Do not wrap `source/servers-rpi/mscc-deb`. Leave the old `.deb` files untracked on disk. |
| `linux-build/build-mscc-deb-amd64.sh` | The official Ubuntu servers + PortAudio kit builder. | **Yes**, after path fixes. Already broken: bootloader still points at removed `Solidus/`. Also still copies firmware from the WPF payload and writes to `installers/linux/`. | `source/servers-linux/build/` |
| `linux-build/build-mscc-portaudio-amd64.sh` | Compiles PortAudio from `portaudio/` and packs `mscc-portaudio_*_amd64.deb`. | **Yes.** | `source/servers-linux/build/` |
| `linux-build/build-mscc-firmware-deb.sh` | Packs PSoC `.hex`/`.cyacd` into `mscc-firmware_*_all.deb`. | **Yes.** | `source/servers-linux/build/` |
| `linux-build/mscc-linux.sh` | Installs Ubuntu servers into `$HOME/mscc` without a `.deb` (useful for development). | **Yes**, as a helper. | `source/servers-linux/build/` |
| `linux-build/drop-installers.sh` | Copies newest packages into `installers/`. | Rewrite or retire. Kits no longer belong in git. A later helper can copy a built kit into `testing/amd64/` and remind you to upload it to GitHub Releases. | `source/servers-linux/build/` (rewritten) |
| `linux-build/cross-arm64.sh` | Cross-compiles *Ron's Pi sources* and Pi packages, not Ubuntu. | **Not** for Ubuntu. Only if you still build Pi kits from this repo. | Stay with `source/servers-rpi/` or leave unused. |
| `linux-build/mscc-ui-x64.sh`, `mscc-ui-arm64.sh`, `build-mscc-ui-deb-*.sh`, `run-avalonia.sh` | Old Avalonia *client* scripts. They still point at `mscc-ui/Avalonia-Migration`. | **No. Stale.** The current client packager is `Avalonia/build-mscc-avalonia-deb.ps1` (and the new `source/client/build/` scripts). | Delete or `archive/`. |
| `linux-build/desktop/*.desktop.in` | Desktop shortcut templates for a local install / old UI scripts. | Keep the server ones if `mscc-linux.sh` still uses them. The `mscc-ui.desktop.in` belongs with the client. | Server templates with the Linux folder; UI template with `source/client/`. |
| `portaudio/` | Upstream PortAudio source (the library MSCC compiles with Pulse + ALSA). | **Yes.** This is the source for `mscc-portaudio`. | `source/servers-linux/portaudio/` |
| `portaudio-install/` | A leftover prebuilt copy of the library (`include/`, `lib/libportaudio.so*`). | **No, not for a current build.** The official script builds from `portaudio/`. Some old scripts still *fall back* to `$HOME/portaudio-install` if the package is missing. | `archive/portaudio-install/` |
| `rpi/` (whole tree) | Ron's Pi servers, Pi packaging, Pi binaries, Zero kit, volume, init-gui. | **Not as Ubuntu source.** The Ubuntu `.deb` *does* still call `rpi/mscc-deb/build-deb.sh`, read the Pi control file, and copy `rpi/mscc-binaries/mscc.sh`. That is a coupling to remove. | `source/servers-rpi/` in order 4. Update Ubuntu packaging paths in the same change. Longer term, Ubuntu packaging should stand alone so it does not depend on the Pi tree. Ron's Pi 2W / Orange Pi experiments stay in his repo until Stew decides to support them here. |
| `linux-logs/` | Three stdout captures from 2026-09-05. Nothing references the folder. | **No.** | **Delete.** |
| `mscc-ui/Avalonia-Migration/`, `mscc-ui/Release/avalonia/**/*.deb` | Old client tree and a pile of `mscc-ui_0.6.x` debs. | **No.** | Archive the tree; do not keep the debs in git. |
| `firmware-programmers/debian/` | Ubuntu PSoC USB bootloader source (the replacement for Solidus). | **Yes**, for the bootloader that goes in the servers kit. | Stays with firmware: `source/firmware/programmers/debian/`. Not inside the Linux servers folder. |
| `firmware-programmers/rpi/` | The same kind of tools, built for the Pi. | Not for Ubuntu. | `source/firmware/programmers/rpi/`. |
| `utility-scripts/Pi/` | Helper scripts (`pi-volts.sh`, IQ tools, `audio-stats.py`). | **No** for the Ubuntu package itself. Handy as tools. | `tools/scripts/pi/` |
| `INSTALL-UBUNTU.md` | How to build/install on Ubuntu. Out of date (still says `installers/`, old package numbers, `libportaudio2` from apt as a prerequisite in a way that mixes two eras). | **Yes**, rewrite. | Stay at repo root, or live next to `source/servers-linux/README.md` with a short pointer from the root. |
| `Avalonia/build-mscc-avalonia-deb.ps1` and `Avalonia/packaging/mscc-avalonia/` | Current way to build the Ubuntu/Pi *client* `.deb`. | **Yes**, but it belongs with the client, not with the servers. | `source/client/build/` and `source/client/packaging/`. A test `.deb` goes to `testing/amd64` or `testing/arm64`, not into git. |

### What a current Ubuntu kit actually reads

There is no `mscc_1.0.112` in this fork. The files in `releases/linux/` today (reorg 02 moves them to
`releases/ubuntu-amd64/`) are older: `mscc_1.0.102_amd64.deb` and
`mscc-avalonia_1.7.08_amd64.deb`.
The 1.0.112 / Avalonia 1.8.0-1 kits were built on the Ubuntu machine earlier
and were not copied here. The *scripts* that would build a new Ubuntu servers
kit, if you ran them now, would use:

1. **Compile from** `linux/ms-sdr-linux`, `linux/SDRcore-recv-linux`,
   `linux/SDRcore-trans-linux` (a stage copy, so `version.h` in the repo is
   not bumped).
2. **Build PortAudio from** `portaudio/`, using templates in
   `linux/mscc-portaudio/packaging`, via `linux-build/build-mscc-portaudio-amd64.sh`.
3. **Link** recv and trans with `PORTAUDIO=mscc` and
   `rpath /usr/local/lib` — that is the vendored MSCC PortAudio, **not** the
   Ubuntu apt package `libportaudio2` as the library they load. (There is a
   Makefile switch `PORTAUDIO=distro` for apt, but the official kit builder
   does not use it.)
4. **Package** by wrapping `rpi/mscc-deb/build-deb.sh` and the Pi
   `control` file (Version **1.0.114** today). It also copies `mscc.sh` from
   `rpi/mscc-binaries/`.
5. **Firmware in the servers kit** is copied from
   `mscc-ui/installer/windows/payload/` (PSoC, Keyer, Black Pill folders).
   That should be retargeted to `source/firmware/` + `factory/`.
6. **Bootloader** is supposed to come from
   `Solidus/servers/psoc-usb-bootload-linux`, which is already gone. The live
   source is `firmware-programmers/debian/psoc-usb-bootload`.
7. **The Avalonia client `.deb`** is a separate build:
   `source/client/build/build-mscc-avalonia-deb.ps1 -Arch amd64`, from
   `source/client/packaging/mscc-avalonia/`.

The firmware-only package is separate:
`linux-build/build-mscc-firmware-deb.sh` reads
`linux/mscc-firmware-deb/packaging` and `radio-psoc-firmware/<tree>/Release`
(or `release/`).

Debian `Depends` is a bit messy right now. The stale Ubuntu control in
`linux/mscc-deb` says the servers package depends on **`mscc-portaudio`**.
The *live* builder copies the Pi control, which depends on **`libportaudio2`**
(the apt library) plus several other Pi-oriented packages. The programs
themselves are still linked with an rpath to `/usr/local/lib`. When Ubuntu
packaging stands alone, the servers package should depend on `mscc-portaudio`
(and `mscc-portaudio` should keep depending on `libasound` and `libpulse`),
so an offline install is: copy those `.deb` files into `testing/amd64/` and
`sudo apt install ./*.deb` with no network.

### PortAudio in one paragraph

Think of it as "our audio library, compiled our way." We do **not** want
the program to pick up a random Ubuntu `libportaudio2` if that build has no
Pulse support. So we keep the PortAudio *source* in the repo, compile it
with Pulse + ALSA, ship it as `mscc-portaudio_*.deb` into `/usr/local/lib`,
and point the servers at that path. `portaudio-install/` is just an old
prebuilt copy of the same idea and can be archived.

### Ron's `rpi/` vs Stew's `linux/`: same family, not the same files

They started as the same programs (ms-sdr, recv, trans, init). They have
drifted.

- **ms-sdr:** Ubuntu `version.h` is **3.216**. Pi is **3.227**. 22 source
  files differ. The big one you already know: Pi `swr_wifi_meter.c` has the
  two-meter support (`SWR_METER_IP_HF` / `SWR_METER_IP_LF`,
  `SWR_METER_TO_GUI` default 1). Ubuntu still has the older single-meter
  code, and also a pile of leftover `.bak` / "Copy" files that should not be
  in the working tree. There is no file that exists only on the Pi side of
  this folder; Ubuntu has extras, mostly backups.
- **recv:** same file list, **14 files different** (filter, IQ, UDP,
  panadapter, and others).
- **trans:** **21 files different**, and the Ubuntu tree also has leftover
  Windows project files and libraries that do not belong in a Linux folder.
- **mscc-init:** almost the same (one file, `sources/main.c`, differs).
- **init-files:** identical (23 files).

So: do not delete `linux/` in favor of `rpi/`, and do not blindly overwrite
one with the other. Keep Ubuntu code in `source/servers-linux/`. Keep the Pi code in
`source/servers-rpi/`. Port the 3.227 two-meter SWR
change — and any other recv/trans fixes you still want — into the Ubuntu
tree as a normal work item, not as a folder merge.

### Proposed tree inside the one Linux folder

```
source/servers-linux/
  README.md                 how to build a Ubuntu kit, in plain language
  ms-sdr/
  recv/                     from SDRcore-recv-linux
  trans/                    from SDRcore-trans-linux
  mscc-init/
  init-files/
  helpers/                  mscc.sh and friends
  udev/
  tty0tty/
  portaudio/                vendored PortAudio source (from repo-root portaudio/)
  packaging/
    mscc/                   owned copy of the packager (from rpi/mscc-deb; do not wrap the Pi tree)
    portaudio/              from linux/mscc-portaudio/packaging
    firmware/               from linux/mscc-firmware-deb/packaging
  build/
    build-servers-deb.sh    today's build-mscc-deb-amd64.sh, fixed and standalone
    build-portaudio-deb.sh
    build-firmware-deb.sh
    install-local.sh        today's mscc-linux.sh ($HOME/mscc)
```

The flash-tool source stays under `source/firmware/programmers/debian/`.
The Avalonia Linux `.deb` stays under `source/client/`.

### Every script path that must change

Do these in the same change as the moves (High unless noted).

| Script | Today's paths to retarget |
|---|---|
| `linux-build/build-mscc-deb-amd64.sh` | `ROOT` (will be deeper than `$HERE/..`). `RPI=`, `BOOTLOADER_SRC` (Solidus → `source/firmware/programmers/debian/psoc-usb-bootload`). `$ROOT/linux/$t` → `source/servers-linux/...`. Firmware copy from `mscc-ui/installer/windows/payload` → firmware trees. `OUT_DIR` was `installers/linux` — do not write kits into git; write to a work folder or `testing/amd64/`. Stop wrapping `rpi/mscc-deb/build-deb.sh` once `packaging/mscc/` exists. `rpi/mscc-binaries` scripts → `source/servers-linux/helpers`. |
| `linux-build/build-mscc-portaudio-amd64.sh` | `PA_SRC="$ROOT/portaudio"` → `source/servers-linux/portaudio`. Packaging and default output under `source/servers-linux/`. |
| `linux-build/build-mscc-firmware-deb.sh` | `PKG_SRC` / `OUT_DIR` under `linux/mscc-firmware-deb` → `source/servers-linux/packaging/firmware`. `FW_ROOT="$ROOT/radio-psoc-firmware"` → `source/firmware/radio-psoc`. Drop path `installers/linux` or `installers/rpi`. |
| `linux-build/mscc-linux.sh` | `$LINUX` and `firmware-programmers/debian/psoc-usb-bootload`. |
| `linux-build/drop-installers.sh` | Every `installers/`, `linux/`, `rpi/`, `mscc-ui/Release/avalonia`, and `mscc-net9-R*` path. Rewrite for `testing/` + GitHub Releases, or retire. |
| `linux-build/cross-arm64.sh` | Only if kept; `rpi/` and `firmware-programmers/rpi/`. |
| `linux-build/mscc-ui-x64.sh`, `mscc-ui-arm64.sh`, `build-mscc-ui-deb-amd64.sh`, `build-mscc-ui-deb-arm64.sh`, `run-avalonia.sh` | All still say `mscc-ui/Avalonia-Migration`. **Retire.** Replace with `source/client/build/` scripts. |
| `source/client/build/build-mscc-avalonia-deb.ps1` | After order 3, relative to `source/client/`. Write a test `.deb` to `testing/amd64` or `testing/arm64`. Do not drop it into `releases/` in git. |
| `INSTALL-UBUNTU.md` | `installers/`, `linux-build/`, `rpi/`, `linux/`, old package names, `mscc-ui/Release/avalonia/`. |
| `linux-build/README.md`, `releases/README.md` (currently still the old installers text), `CLAUDE.md`, `AGENTS.md`, `README.md`, `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` | Same folder names. |
| `linux/helpers/mscc.sh` (and the Pi copies) | May keep a fallback to `$HOME/portaudio-install` for old machines; new installs should use `/usr/local` from `mscc-portaudio`. |

`.gitignore` should ignore `testing/**` contents (keep the three empty flavor
folders if you want) and must not ignore `releases/**/*.md` or
`releases/**/*.sh`. It should ignore `*.deb` / `*.exe` everywhere, including
under `releases/`.

### Suggested order, when you say go

This is order 4 (brief: `.mscc-coord/reorg-04-linux-rpi.md`). On Shack:
move the trees, make Ubuntu packaging an owned copy, fix paths, and
verify with path and grep checks only. Do not merge `rpi/` into the
Ubuntu folder. A real `.deb` build and offline install is later, on
stew-HP and the Pi.


## 11. SWR meter: its own root folder (Stew, 2026-12-02 11:27)

Surveyed read-only on Shack the same afternoon. The meter is a separate
product that talks to MSCC (UDP JSON to ms-sdr on port 6999). It does not
go under `source/firmware/`. `stage.ps1` does not copy meter firmware into
the Windows MSCC installer; nothing in the packaging scripts ships it.
References are comments and notes (`swr-meter/SWR-METER-MSCC-SUMMARY.txt`,
`swr_wifi_meter.c`, `.mscc-coord` notes, `rpi/CLAUDE.md`).

### What is in `swr-meter/` today

| Path | What it is | Dates |
|---|---|---|
| `swr-meter/HF_SWR_R4_1/` | Stew's original sketch (R4.1). Ron left this copy untouched. | Files dated 2026-08-21. Added to the repo 2026-11-01. |
| `swr-meter/HF_SWR_R4_1/build/` | A full Arduino build tree, including a large `.elf` and `.map` (~18–19 MB each) plus `.bin`. Tracked in git today. | Same date. |
| `swr-meter/ron/HF_SWR_R4_2/` | Ron's working copy, started from Stew's R4.1, then renamed to R4.2 on 2026-11-21 so the build file name matches the version. | Source and `.bin` dated 2026-11-24. |
| `swr-meter/ron/build/HF_SWR_R4_2.ino.bin` | The file Ron OTA-loads at `http://hf-swr-meter.local/update` (~1.5 MB). This is the only Ron build output that is meant to be kept. | 2026-11-24. |
| `swr-meter/swr-meter-json.pyw` | Python desktop helper for talking to the meter. | 2026-09-03. |
| `swr-meter/SWR-METER-MSCC-SUMMARY.txt` | How the meter and MSCC work together. | Updated 2026-12-01. |

There is **no separate LF source folder or LF-only `.ino`** in the repo
*today* (before reorg 02). Both sketches still have a `VERSION_HF` /
`VERSION_LF` toggle at the top:

```
#undef VERSION_LF
#define VERSION_HF       // 160m-10m
```

To build LF you flip that toggle (`#undef VERSION_HF` and `#define VERSION_LF`).
That switches the power tables (`powerTables.h`), the on-screen version
string ("HF R4.2" vs "LF R4.2"), the Wi-Fi hostname (`HF-SWR-METER` vs
`LF-SWR-METER`), and — in Ron's copy — the mDNS name (`hf-swr-meter.local`
vs `lf-swr-meter.local`). Both copies already have this switch. No LF image
is in the tree today; the checked-in `.bin` files are HF builds
(`VERSION_HF` is defined as checked in). Stew's LF R4.1 source and
`.bin` live outside the repo, in his Arduino folder
(`C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1`). Reorg 02
copies that source (`.ino` / `.h` only) into `swr-meter/LF/LF_SWR_R4_1/`
and the stable `.bin` into `releases/swr-meter-lf/`. The Arduino folder
itself is left untouched.

### Which sketch is current: R4.1 or R4.2?

**R4.2 (Ron's folder) is the newer firmware.** R4.1 (Stew's folder) is the
original, left as a snapshot.

R4.1 has a simple peak-hold (the timer is 600 ms, though a comment says
5 s) and no mDNS. It does not include `ESPmDNS.h`.

R4.2 has the work described in
`.mscc-coord/NOTE-FOR-STEW-SWR-METER-FIRMWARE-CHANGES-2026-11-06.md`, plus
later fixes:

- Tune allowance (so auto-tune is not tripped as a fault)
- mDNS: `hf-swr-meter.local` / `lf-swr-meter.local`
- Wi-Fi keeps retrying if the first join fails
- Real peak-hold, adjustable 0.5–5 s (default 2 s), FWD and REF each with
  their own timer (the 11-06 "PEAK HOLD" change)
- AVG mode on the PEAK / VOLTS button
- R4.2 itself (2026-11-21): after the hold, the peak falls to 0 in 1 s;
  FWD and REF stay together; the scale does not jump
- 30 W table tweak (2026-11-20), committed under the older R4_1 name and
  carried into R4.2

**Layout decision (Stew, after reorg 01):** HF and LF are treated as
different meters with different code in this repo, not one shared sketch
with a switch. HF current source is Ron's R4.2. LF current source is
Stew's R4.1 (behind HF). Bring LF up to the later HF features later, as
ordinary work, if Stew wants that.

UDP: the meter sends JSON to a configured address on port 6999. It is not
hard-wired to "the local broadcast address," but the stock default address
in the sketch ends in `.255` (`192.168.1.255`). You set the real target on
the meter's UDP page.

### Proposed `swr-meter/` tree (reorg 02)

Arduino requires the `.ino` filename to match its folder name, so each
meter lives in a named sketch folder. HF and LF are separate trees.

```
swr-meter/
  README.md
  HF/HF_SWR_R4_2/           current HF firmware (git mv of swr-meter/ron/HF_SWR_R4_2)
  LF/LF_SWR_R4_1/           current LF firmware (copy of Arduino LF_SWR_R4_1 .ino/.h only)
  desktop-app/
    swr-meter-json.pyw
  docs/
    SWR-METER-MSCC-SUMMARY.txt
```

### What to do with the existing copies

| Today | Action (reorg 02) |
|---|---|
| `swr-meter/ron/HF_SWR_R4_2/` plus `ron/build/HF_SWR_R4_2.ino.bin` | `git mv` the source to `swr-meter/HF/HF_SWR_R4_2/`. Copy the stable HF `.bin` to `releases/swr-meter-hf/` (tracked). Leave `ron/build/` on disk, untracked. |
| `C:\Users\n8vet\OneDrive\Documents\Arduino\LF_SWR_R4_1\` | Copy `.ino` and `.h` only into `swr-meter/LF/LF_SWR_R4_1/`. Copy the stable `.bin` to `releases/swr-meter-lf/` (tracked). Do not write into the Arduino folder. |
| `swr-meter/HF_SWR_R4_1/` (your original HF R4.1) | `archive/swr-meter-HF_SWR_R4_1/` — a snapshot, not the working tree. |
| `swr-meter/HF_SWR_R4_1/build/` (`.elf`, `.map`, merged `.bin`, …) | **Do not keep in git.** Ignore `swr-meter/**/build/`. These files are huge and can be rebuilt. Do not delete the binaries from disk. |

### `releases/` for the meters, and `.gitignore`

When an HF or LF build is stable:

- `releases/swr-meter-hf/` — the current HF `.bin` (the file you OTA-load)
  and a one-page note (version, date, "this is HF").
- `releases/swr-meter-lf/` — the current LF `.bin` (copied from the
  Arduino build folder in reorg 02).

`.gitignore` should ignore all meter *work* output:

```
# SWR meter Arduino/esp32 build leftovers (stable .bin lives in releases/)
swr-meter/**/build/
swr-meter/**/*.elf
swr-meter/**/*.map
```

Do not ignore `releases/swr-meter-hf/` or `releases/swr-meter-lf/`. Those
folders hold the current stable images on purpose.

### Scripts and docs that mention today's paths

No build or installer script will break if the folder is rearranged, but
these comments and notes should be updated in the same cleanup (Low risk):

- `linux/ms-sdr-linux/source/swr_wifi_meter.c` and the Windows / Pi copies
  (comments cite `swr-meter/SWR-METER-MSCC-SUMMARY.txt` and
  `swr-meter/ron/HF_SWR_R4_1`)
- `linux/ms-sdr-linux/RESUME.md`, `rpi/ms-sdr-linux/RESUME.md`
- `rpi/CLAUDE.md` (still describes `swr-meter/ron/HF_SWR_R4_2/` as Ron's
  working copy and Stew's R4.1 as read-only)
- `README.md` (one-line folder table)
- `.mscc-coord` SWR notes and `mscc-ui/SWR-METER-MSCC-SUMMARY.txt` (a
  second copy of the summary)

`stage.ps1` has no SWR-meter paths. Meter firmware stays a meter release,
not something folded into the MSCC Windows/Ubuntu installer.

### Questions in this section — decided

1. **HF current source is Ron's R4.2.** Stew's original HF R4.1 is archived.
2. **LF source exists outside the repo** in Stew's Arduino folder
   (`LF_SWR_R4_1`, dated 2026-09-22). Reorg 02 copies it in. LF is behind
   HF; they stay separate trees.

## 12. Reorg order (after Stew approved the plan)

Orders 1, 2, 3, 4, 5, and 5b are done. Remaining:

6. Rewrite the living docs for the new layout and for Stew's
   ownership; archive the old root docs; untrack archived publish
   output; write `docs/NOT-IN-GIT-COPY-LIST.md` for the copy to
   NEW-HP (brief: `.mscc-coord/reorg-06-docs.md`).
   After that review, and only after Stew says go: **squash to one
   commit, then the first push** (a later brief; not written yet).
