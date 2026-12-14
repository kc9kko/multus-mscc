# Note for Ron — a findable release layout, without breaking your installers (2026-11-30)

From Stew.

Stew has been losing track of where programs are built, where finished kits land, and whether an installer has every extra file. He wants one place near the repo root he can look at, and a cleaner push/pull. We surveyed Shack and stew-HP this evening (read-only) and wrote a plain map in `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`.

## What we will do without waiting (cmd-129, Shack)

We are **not** moving any path your Windows installer or Pi package already uses:

- `mscc-ui/Release/windows-wpf/` (Windows server programs; `stage.ps1` already reads this)
- `mscc-ui/installer/windows/payload/`
- `mscc-ui/installer/windows/MSCC.aip`
- `stage.ps1`, the Pi trees, or `installers/rpi/`

Instead we will add a repo-root `releases/` folder that *copies* the latest finished files (Windows installer, Ubuntu `.deb`, Pi `.deb` if present, and the current Windows server programs) so they are easy to find. The copies will be gitignored. The master factory folder stays repo-root `factory/`, which `stage.ps1` already copies into the payload.

We will also point Stew's Avalonia deploy script at `windows-wpf/` (it currently pulls servers from `windows-avalonia/`, which is what has been leaving leftover programs and a spare `factory/` folder as dirty files on Shack). That script never writes to `C:\mscc-net9`.

A small verify script will check that `factory/`, `windows-wpf/`, and the payload each have the required programs, DLLs, and factory files, and will say so in plain words.

## Please tell us if you are OK with these later path changes

We will not do these until you agree:

1. **`MSCC.aip` SourceDir.** On this tree, `mscc-ui/installer/windows/MSCC.aip` has `SourceDir=C:\Users\Ron\.grok\worktrees\mscc-ui\installer\windows\payload`. That is a folder on your computer. If we change it to a path relative to the project (the repo `payload` folder), Actual Installer would work the same way on Shack and on your machine. Are you OK with that?

2. **Older `.aip` files.** Repo-root `MSCC.aip` still says R11-16-0 and points at `C:\mscc-net9`. `mscc-ui/MSCC.aip` still says R9-6-1 and also points at `C:\mscc-net9`. If those are leftovers, we would like to remove them or mark them clearly so nobody runs the wrong one. Are you OK with that?

3. **Any later move** of `windows-wpf/` or the payload into `releases/`. We do not want to do this unless you want it. The copy-window in `releases/` is enough for Stew.

## One shipping note

cmd-128 rebuilt the Windows servers into `mscc-ui/Release/windows-wpf/`: ms-sdr 3.219, recv 3.158, trans 3.162, with matching `version.h`. Those commits were not on origin when you cut **R11-30-3** (your notes correctly say "Windows servers unchanged"). After Stew pulls R11-30-3 and pushes, those programs will be in git for the next Windows installer. He will not build the installer.

The earlier note about the SWR meter following the radio is still open: `.mscc-coord/NOTE-FOR-RON-swr-meter-per-radio-2026-11-30.md`.

73,
Stew
