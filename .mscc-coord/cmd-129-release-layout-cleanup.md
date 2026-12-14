# cmd-129 -- Release-layout cleanup (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`.
> - **Do not pull, merge, rebase, or push.** Stew will pull Ron's `R11-30-3` and push afterwards. Origin is ahead of this tree; leave that alone.
> - **Never edit** `rpi/`, `Solidus/`, `installers/rpi/`, WPF source, or `UiChromeTheme.cs`.
> - No protocol changes. No GitHub release. Do not cut a release and do not run Actual Installer or `stage.ps1`.
> - **Never run `Initialize.bat`.** Never touch `C:\mscc-net9` or any real `%LocalAppData%` folder.
> - **Do not start or run** the server programs, Avalonia, WPF, or Connect. Shack is the radio PC.
> - Leave Ron's installer paths in place: `mscc-ui/Release/windows-wpf/`, `mscc-ui/installer/windows/payload/`, `mscc-ui/installer/windows/MSCC.aip`, and `stage.ps1`. Do not change those Source folders in this command.
> - The map `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` and the note `.mscc-coord/NOTE-FOR-RON-release-layout-2026-11-30.md` are already committed. Do not amend them unless you find a factual error; if you do, say so in the report.

## What this is

Stew has lost track of where programs are built, where finished kits land, and whether an installer has every extra file. This command does the *safe* cleanup on Shack. It does **not** move the folders Ron's Windows or Pi installers already read.

## Design (do this; it is the safer choice)

Keep Ron's paths as they are. Add a new repo-root folder **`releases/`** that *copies* (or lists) the latest finished files so they are easy to find, one level off the repo root:

```
releases/
  README.md
  refresh.ps1          (and a small refresh.sh if you can keep it equivalent)
  verify-release-inputs.ps1
  windows-servers/     (copy of the three windows-wpf server programs, for looking)
  windows-wpf/         (copy of the current official Windows installer .exe, if present)
  windows-avalonia/    (copy of the Avalonia Windows installer .exe, if present)
  ubuntu-amd64/        (copy of the current Ubuntu .debs, if present on this machine)
  pi-arm64/            (copy of the current Pi .debs, if present on this machine)
```

Why this, not a move: `stage.ps1`, the `.vcxproj` OutDir, `CLAUDE.md`, and Ron's Actual Installer project all already point at `mscc-ui/Release/windows-wpf/` and `mscc-ui/installer/windows/payload/`. Moving those now would break his next release. The note for Ron asks him to OK any later path change (especially the `.aip` SourceDir, which today is an absolute path on Ron's computer).

`releases/` is a window, not a second master. The master factory folder stays **repo-root `factory/`**. The master Windows server programs stay in `mscc-ui/Release/windows-wpf/`. Do not commit the copied `.exe` or `.deb` files inside `releases/` — gitignore them.

## Work

### 1. Top-level `releases/` folder

- Add `releases/README.md` in plain words: what each subfolder is, and a pointer to `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`.
- Add `releases/refresh.ps1` that copies, from the real homes, the latest finished files into the subfolders above (skip a source if it is missing; say so). Do not invent files. Do not overwrite anything outside `releases/`.
- Gitignore `releases/**/*.exe`, `releases/**/*.deb`, `releases/**/*.msi` (and a short comment). Keep the README and scripts tracked.

### 2. Verify script

Add `releases/verify-release-inputs.ps1`. It must **read only**, print PASS or FAIL in plain words, and check at least:

- Repo-root `factory/` has the freq / iq / power trees for the six radio lines, and the files are not empty.
- `mscc-ui/Release/windows-wpf/` has `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, plus `portaudio_x86.dll`, `pthreadVC2.dll`, `libusb-1.0.dll`, and a `factory/` tree. Read `MSCC-VERSION` from the three programs (do not run them). Today they should be 3.219 / 3.158 / 3.162, or report the actual tags and FAIL if a file is missing.
- `mscc-ui/installer/windows/payload/` has the same three program names, the same DLLs, `MSCC.Wpf.exe`, `factory/`, `PSoC Firmware`, `Black Pill Firmware`, `Keyer Firmware`, `init-files`, and `Initialize.bat`. If the payload programs are older than the `windows-wpf` programs (they were, at the time of the brief), print a clear FAIL or WARN: "payload servers are behind windows-wpf; run stage.ps1 at the next cut release." Do **not** run `stage.ps1` yourself.
- Say, in plain words, if `C:\mscc-net9` or `C:\mscc-avalonia` exist and whether their server program dates or sizes differ from `windows-wpf`. Look only; do not write there.

Run the script once, put the full output in the report.

### 3. Avalonia deploy should read the same server folder the installer uses

`Avalonia/deploy-to-working-folder.ps1` currently defaults `ServerSource` to `mscc-ui/Release/windows-avalonia`. Change that default to `mscc-ui/Release/windows-wpf`. Do not run the deploy script. Do not touch `C:\mscc-avalonia`. This is Stew's deploy script, not Ron's installer.

### 4. Discard the leftover `windows-avalonia` dirt

After step 3:

- Confirm `mscc-ui/Release/windows-avalonia/factory/` is MD5-identical to repo-root `factory/` (same files, same hashes). If it is, delete that untracked `factory/` folder only. If it is not identical, **stop** and put the differences in the report. Do not delete a mismatch.
- Restore the three tracked leftover programs (they are the old cmd-125 copies; the installer does not use them):

```
git checkout -- mscc-ui/Release/windows-avalonia/ms-sdr-MKII.exe mscc-ui/Release/windows-avalonia/mscc-recv.exe mscc-ui/Release/windows-avalonia/Mscc-trans.exe
```

- Then stop tracking those three programs so they do not keep showing up as dirt, and ignore `mscc-ui/Release/windows-avalonia/*.exe` and `mscc-ui/Release/windows-avalonia/factory/`. Use `git rm --cached` on the three programs (do not delete anything else). Say this clearly in the report.

### 5. Other gitignore fixes

Add only what is needed so ordinary builds stop lighting up `git status`:

- `mscc-ui/Release/windows-avalonia/factory/`
- `mscc-ui/Release/windows-avalonia/*.exe` (after the `git rm --cached` above)
- `releases/**/*.exe`, `releases/**/*.deb`, `releases/**/*.msi`

Do not ignore `mscc-ui/Release/windows-wpf/*.exe` (those are the agreed committed Windows servers). Do not ignore `factory/` at the repo root.

## What to commit (no push)

- `releases/README.md`, `releases/refresh.ps1`, `releases/verify-release-inputs.ps1` (and `refresh.sh` if you added it)
- `.gitignore` (and `Avalonia/deploy-to-working-folder.ps1` if you changed the default)
- the `git rm --cached` of the three `windows-avalonia` programs, if you did that step
- then the report `.mscc-coord/cmd-129-report.md` as its own commit

Do not commit copied installers, do not commit `releases/**/*.exe` or `*.deb`, do not commit anything under `C:\`, and do not touch the four earlier unpushed commits except by adding new commits on top.

## Report and reply

Write `.mscc-coord/cmd-129-report.md` and commit it (message: `cmd-129 report`), no push. Include: the verify script output; the factory MD5 result; confirmation that Ron's paths were not moved; confirmation that `C:\mscc-net9` and `%LocalAppData%` were not touched; the list of commits. Reply in chat with **only** the report commit hash and the path `.mscc-coord/cmd-129-report.md`.

## Stew's check (not executed by Build)

- [ ] Read `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md` once. That is the map.
- [ ] After this is pushed, `releases/README.md` is at the repo root and `releases/refresh.ps1` can be run when you want a fresh local copy of the finished files.
- [ ] `git status` on Shack no longer shows the leftover `windows-avalonia` programs or `factory/` folder.
- [ ] Pull Ron's `R11-30-3` (a merge is expected) and then push, so cmd-128's Windows servers (3.219 / 3.158 / 3.162) and this cleanup reach origin. Do not force-push.
- [ ] `C:\mscc-net9` will still have the older servers until you choose to install or copy. That is expected. This command must not copy them there.
- [ ] Ubuntu tests (FM, session release, calibration writes) are still yours on stew-HP, and are not this command.
