# cmd-140 -- Rebuild and deploy the Windows MSCC-AV client with the cmd-139 filter fixes (Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do Step 0 (pre-check) before anything else.** If any part of Step 0 differs, STOP. Do not build, publish, or deploy. Write the stop report and commit it.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **No code changes in this order.** Do not edit any source file. This order only builds, publishes, deploys, and reports.
> - **`source/client/Avalonia.aip` has a local modification by Stew.** **Never modify, stage, revert, restore, stash, or commit it.** Never pass `-SyncAip`. Never run `stage-mscc-av-installer.ps1` or Actual Installer. The untracked file `source/client/Avalonia.aip.bak-2026-12-11-1706` is Stew's backup: never stage, move, or delete it.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`. In this order the only file committed is the report.
> - **Shack is the radio PC.** Do not start `MSCC-AV.exe`, `MSCC.Avalonia.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `mscc-init.exe`, or WPF. Do not Connect. Building, publishing, and copying files are allowed. Running is not. Stew tests on NEW-HP.
> - **Do not touch the real `%LocalAppData%`.** Do not read, write, or delete anything under `%LocalAppData%\MSCC-AV`, `%LocalAppData%\MSCC-Avalonia`, or `%LocalAppData%\MSCC-NET9`. Do not touch `C:\mscc-net9` or the retired `C:\mscc-avalonia`. The only folder this order writes outside the repo is `C:\mscc-av`, and only through `deploy-to-working-folder.ps1 -NoShortcut`.
> - **Do not touch `w4mmp-ron/mscc-station`** or any folder of Ron's. Do not touch `source/servers-rpi` or `source/servers-linux`. Do not edit `archive/`.
> - **No new protocol commands.** The client app version stays **1.8.0**. **Do not change `source/client/kit-versions.md`** (same rule as cmd-137). Do not bump any server or firmware version. **Do not rebuild the Windows servers** (see "Servers" below). Do not build any `.deb`.
> - Never commit `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, `testing/`, exes, `.deb` files, or kits.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - Do not touch history: `archive/`, earlier `.mscc-coord/cmd-*.md` briefs and reports, `releases/`.
> - **If the build has an error, a script refuses, a program is running from `C:\mscc-av`, or a check fails, STOP.** Report the exact message. Do not work around it. Do not kill any process. Do not pass `-AllowPreRenameServers`.
> - Stop after the report step. Write the report, commit it (no push), and reply in chat with only the commit hash and the report path.

## What this is

cmd-139 (code commit `76724e9`, on stew-HP, now pushed and pulled to Shack) changed client code only:

- `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`: filters follow the VFO A/B switch, A>B / B>A / A<>B, and band-edge tuning; one GEN (off-band) filter slot per VFO for 10 kHz to 60 MHz; favorites save the current filters before jumping.
- `source/client/src/MSCC.Avalonia/RemoteAudio/LinuxMicSender.cs`, `LinuxPhonePlayer.cs`, `PortAudioNative.cs`: the Linux-only Remote audio PortAudio lock fix.

Stew tested cmd-139 on stew-HP (Linux, deb 1.8.0-4) and it works. The Windows `C:\mscc-av` on Shack still holds the cmd-137 build (`MSCC-AV.exe` dated 2026-12-11 17:32, product version `1.8.0+abdf9be`). This order rebuilds, publishes, and deploys the Windows MSCC-AV client so `C:\mscc-av` matches `975ef34`. Stew then compiles `source\client\Avalonia.aip` in Actual Installer and tests on NEW-HP.

## Servers -- no server rebuild, on purpose

The three Windows servers did not change between `c71b54a` and `975ef34`. `git diff --stat c71b54a 975ef34 -- source/servers-windows` printed nothing when this brief was written. The servers in `C:\mscc-av` are the cmd-136 build (3.221 / 3.159 / 3.163, 2026-12-11 16:18-16:22). **No server rebuild in this order.** This is skipped on purpose because no server source changed, not forgotten. `deploy-to-working-folder.ps1` copies the existing server exes from `source\servers-windows\output\` into `C:\mscc-av` again; that is a copy, not a rebuild, and it is fine.

## Step 0 -- Pre-check (read-only)

From the repo root `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`:

```
git log --oneline -3
git log -1 --format=%s
git rev-parse HEAD~1
git status -sb
git status --short
```

All of these must be true:

1. `git log -1 --format=%s` prints exactly:
   ```
   cmd-140 brief: Windows MSCC-AV rebuild + deploy (cmd-139 filter fixes)
   ```
2. `git rev-parse HEAD~1` starts with `975ef34` (the cmd-139 report).
3. `git status -sb` shows `main...origin/main [ahead 1]` and nothing behind. `git log --oneline -3` shows, newest first: the cmd-140 brief commit, `975ef34 cmd-139: report`, `022c52d cmd-139: mscc-av deb revision 1.8.0-4`.
4. `git status --short` shows exactly these two lines, both Stew's:
   ```
    M source/client/Avalonia.aip
   ?? source/client/Avalonia.aip.bak-2026-12-11-1706
   ```
5. `.mscc-coord/cmd-139-report.md` and this brief exist. `.mscc-coord/cmd-140-report.md` does not exist yet.

**STOP** if any of this differs. Do not guess a different base. Do not pull. Write the stop report with the exact output.

Server check (read-only):

```
git diff --stat c71b54a 975ef34 -- source/servers-windows
```

It prints nothing. **STOP** and report if it prints anything.

Record the "before" values of `C:\mscc-av\MSCC-AV.exe` and `C:\mscc-av\MSCC-AV.dll`: LastWriteTime, Length, and the exe's FileVersion and ProductVersion. Record the LastWriteTime of the three server exes in `C:\mscc-av` (`ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`).

## Step 1 -- Release build

From `source\client`:

```
dotnet build .\MSCC.Avalonia.sln -c Release
```

- 0 errors. The same **9 existing warnings** are expected (the set recorded in the cmd-137 and cmd-139 reports: eight in `MSCC.Core`, plus `MainViewModel.cs` CS0414 `_suppressAlcCommand`). Report the warning count and list any warning that is not in that set. A new warning is reported, not ignored. An error is a STOP.

## Step 2 -- Publish and deploy

From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

- `-PathCheck` only prints resolved paths and writes nothing. Record its output, including any `WARNING: Avalonia.aip ...` line about `SetupFileName` (it compares against `kit=` in `kit-versions.md`). A warning from `-PathCheck` is reported, not fixed. Do not edit the `.aip` or `kit-versions.md`.
- No `-AllowPreRenameServers`, no `-Target`, no `-SyncAip`, no `-DryRun` on the real run.
- If the deploy refuses because a program is running from `C:\mscc-av`, STOP. Do not close or kill it. Report it.
- Record the publish and deploy output summaries (exit code, "Done.", files copied).

## Step 3 -- Verify C:\mscc-av

Do not start anything.

1. `C:\mscc-av\MSCC-AV.exe` LastWriteTime is the time of this publish/deploy (2026-12-12), not 2026-12-11 17:32. Record LastWriteTime and Length before and after.
2. FileVersion of `C:\mscc-av\MSCC-AV.exe` is `1.8.0.0`. ProductVersion starts with `1.8.0+` and names a commit at or after `975ef34`. Record both.
3. SHA256, which must match between the publish output and `C:\mscc-av`:
   ```
   Get-FileHash source\client\publish\win-x64-sc\MSCC-AV.exe, C:\mscc-av\MSCC-AV.exe, source\client\publish\win-x64-sc\MSCC-AV.dll, C:\mscc-av\MSCC-AV.dll -Algorithm SHA256
   ```
   (The main app assembly is `MSCC-AV.dll`; there is no `MSCC.Avalonia.dll` in the publish output.) The two `MSCC-AV.exe` hashes are equal, and the two `MSCC-AV.dll` hashes are equal.
4. The three server exes in `C:\mscc-av` still have the cmd-136 content (record LastWriteTime and Length; they are copied again, not rebuilt). Report the values.
5. `git status --short` still shows only ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706`. `git diff --cached --name-only` is empty.

## Step 4 -- Report and commit

Write the full report to `.mscc-coord/cmd-140-report.md` with:

- Step 0 pre-check output (all commands) and the server check output.
- Before values from Step 0.
- Build result with the warning count and any new warning.
- Publish and deploy results, including the `-PathCheck` output.
- After values: `C:\mscc-av\MSCC-AV.exe` time, length, FileVersion, ProductVersion; the SHA256 table.
- Server exe times in `C:\mscc-av`.
- Final `git status -sb` and `git status --short`, and confirmation that `Avalonia.aip` and the `.bak` were not touched.
- Confirmation: nothing was run from `C:\mscc-av`, no Connect, no pull / merge / rebase / push, no servers rebuilt, no code changed, `kit-versions.md` not edited, app version stays 1.8.0.
- The "Stew next" section and the printable checklist below, copied as written, with the boxes.

Commit the report by named path:

```
git add -- .mscc-coord/cmd-140-report.md
git commit -m "cmd-140: report"
```

Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-140-report.md`.

If you stop at any step, write the stop report to `.mscc-coord/cmd-140-report.md` with the exact output, commit it the same way (`cmd-140: report`), and reply with only the hash and path.

## Stew next

- Compile `source\client\Avalonia.aip` in Actual Installer. `SourceDir` is `C:\mscc-av`. `SetupFileName` is `mscc-av-R12-11-0-install`. Changing the setup name to a new date, for example `mscc-av-R12-12-0-install`, is Stew's call. No other `.aip` edit is needed for this order.
- Install the setup on NEW-HP and test there, not on Shack.
- The Pi I/Q-reopen waterfall freeze seen on stew-HP (spectrum and waterfall stop after an audio switch, and picking another audio path brings it back) is a known wish-list item in the server, not a regression from cmd-139 or cmd-140.

## Printable test checklist for Stew (NEW-HP, Windows)

Before you start: install the new setup on NEW-HP. Write the starting filters for 40m (VFO A): Lo ______ Hi ______.

**VFO A and VFO B keep their own filters**
- [ ] Start MSCC-AV on NEW-HP and Connect.
- [ ] VFO A on 40m: set Lo ______ Hi ______ (write them down).
- [ ] Click VFO B and tune it to 20m. Set different filters: Lo ______ Hi ______.
- [ ] Click VFO A. It shows the 40m filters you wrote down.
- [ ] Click VFO B. It shows the 20m filters.
- [ ] Put VFO B on 40m too (same band as A). Set B's 40m filters to something different, then click VFO A. A still shows its own 40m filters. Click VFO B. B shows its own.

**Off-band (AM broadcast, shortwave, CB) shares one filter set**
- [ ] On VFO A, with the 40m filters set as above, tune to AM broadcast (1000 kHz). The Lo / Hi on screen stay as they were the first time (nothing is stored for off-band yet on Windows).
- [ ] Set off-band filters: Lo ______ Hi ______.
- [ ] Tune to shortwave (9.600 MHz). The same off-band Lo / Hi show.
- [ ] Tune to CB (27.185 MHz). The same off-band Lo / Hi show.
- [ ] Tune back into 40m. The 40m filters are back and were not overwritten by the off-band values.
- [ ] Tune back to shortwave. The off-band filters are back.
- [ ] Tune across a ham-band edge by wheel or digit (7.299 MHz up to 7.301 MHz and back). The right band's filters show on each side, and neither band's set changes.

**A>B, B>A, A<>B**
- [ ] VFO B active on 20m with its own filters. Press A>B while A is on 40m. B moves to 40m and shows B's 40m filters.
- [ ] Press B>A and A<>B with the two VFOs on different bands. The active VFO shows its own saved filters for its new band each time.
- [ ] Favorites: set filters on 40m, pick a favorite on another band, then go back to 40m. The 40m filters are as you set them.

**Persist (the cmd-137 check)**
- [ ] Set filters on one band, close MSCC-AV, reopen. Before Connect the filters are right. After Connect they stay.
- [ ] Do the same on an off-band frequency (start on 1000 kHz or 27.185 MHz). Filters stay.
- [ ] Switch to VFO B, close, reopen, Connect. Both VFOs show their saved filters when selected.

- [ ] Build runs this brief (cmd-140). Commit only. No push.
- [ ] Review the report. Push the cmd-140 commits.
- [ ] Compile the installer in Actual Installer. Install on NEW-HP and run this checklist.
