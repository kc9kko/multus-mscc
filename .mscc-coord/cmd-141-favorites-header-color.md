# cmd-141 -- Favorites column header text color matches the saved rows (Shack, Windows MSCC-AV)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do Step 0 (pre-check) before anything else.** If any part of Step 0 differs, STOP. Do not edit, build, publish, or deploy. Write the stop report and commit it.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **The only code change is the eight `Foreground` values in Step 1** of `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml` (lines 905-912). Do not change any other line, file, style, or brush. Do not change `App.axaml` or `SkinManager.cs`.
> - **`source/client/Avalonia.aip` has a local modification by Stew.** **Never modify, stage, revert, restore, stash, or commit it.** Never pass `-SyncAip`. Never run `stage-mscc-av-installer.ps1` or Actual Installer. The untracked file `source/client/Avalonia.aip.bak-2026-12-11-1706` is Stew's backup: never stage, move, or delete it.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`. This order commits two files: the XAML file in the code commit, then the report.
> - **Shack is the radio PC.** Do not start `MSCC-AV.exe`, `MSCC.Avalonia.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `mscc-init.exe`, or WPF. Do not Connect. Building, publishing, and copying files are allowed. Running is not. Stew tests on NEW-HP.
> - **Do not touch the real `%LocalAppData%`.** Do not read, write, or delete anything under `%LocalAppData%\MSCC-AV`, `%LocalAppData%\MSCC-Avalonia`, or `%LocalAppData%\MSCC-NET9`. Do not touch `C:\mscc-net9` or the retired `C:\mscc-avalonia`. The only folder this order writes outside the repo is `C:\mscc-av`, and only through `deploy-to-working-folder.ps1 -NoShortcut`.
> - **Do not touch `w4mmp-ron/mscc-station`** or any folder of Ron's. Do not touch `source/servers-rpi` or `source/servers-linux`. Do not edit `archive/`.
> - **No new protocol commands.** The client app version stays **1.8.0**. **Do not change `source/client/kit-versions.md`.** Do not bump any server or firmware version. **Do not rebuild the Windows servers** (see "Servers" below). Do not build any `.deb`.
> - Never commit `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, `testing/`, exes, `.deb` files, or kits.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - Do not touch history: `archive/`, earlier `.mscc-coord/cmd-*.md` briefs and reports, `releases/`.
> - **If the build has an error, a script refuses, a program is running from `C:\mscc-av`, or a check fails, STOP.** Report the exact message. Do not work around it. Do not kill any process. Do not pass `-AllowPreRenameServers`.
> - Stop after the report step. Write the report, commit it (no push), and reply in chat with only the commit hash and the report path.

## What this is

On the FAVORITES tab of MSCC-AV, the column headers of the favorites list (**Name, VFO, Band, Frequency, Mode, Low, High, CW**) are black bold text on the dark gray list background (#444444), so they are hard to read. The saved rows under them (for example "FT8 A 40m 7.074000 DIG-U 100 3.0k 1.8k") are white. Stew wants the headers the same color as the row text. Stew sees the same thing on stew-HP (Linux), where the list background is a lighter gray, so it is less hard to see there.

Stew tested cmd-140 on NEW-HP and all tests passed. This is the one small bug he reported after that.

## Root cause

File: `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`, lines 905-912 (checked at `8b5809d`).

The favorites list sits in a `Border` (line 900) and a header `Grid` (lines 903-904), both painted with `UiInputFillBrush`. The saved rows (lines 921-929) use `Foreground="{DynamicResource UiInputTextBrush}"`. The eight header `TextBlock`s (lines 905-912) use `Foreground="{DynamicResource UiFaceTextBrush}"`.

- `UiInputFillBrush` (#FF444444) and `UiInputTextBrush` (#FFFFFFFF) are the **fixed input palette**. `App.axaml` line 137 says they are skin-independent, and `SkinManager` never changes them. So the list background is always dark gray and the rows are always white.
- `UiFaceTextBrush` is the **skin's face text**. `SkinManager.cs` line 196 sets it from `skin.Text`. Steel, Dark, and Olive have light face text (#EEF2F6, #E6E6E6, #F2EEDC). **Classic has black face text (#000000, `SkinManager.cs` line 384)** on a light gray face (#D4D0C8).

So with the Classic skin, the headers are black on the dark gray list. The fix uses the same brush the rows use, `UiInputTextBrush`, which is white on every skin.

This is shared XAML. Windows and Linux build the same `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`, so this one change covers Shack/NEW-HP and stew-HP. stew-HP gets it in the next Linux deb build.

## Other tabs -- checked, not changed

- The CW tab lists (KEYER MODE, SPACING, PADDLE, WEIGHT, PITCH) and the RX/TX tab lists (LOW, HIGH, CW, TX, TX BW) have their labels **above** the list, on the faceplate, where face text is correct on every skin. Those lists have no header row inside the list.
- The Debug Log window list has no header row.
- No other `.axaml` in `source/client/src` has a face-text `TextBlock` inside a `UiInputFillBrush` container.

No other tab shares this problem. The cause is local to the Favorites header row, not a shared style. **Change only the Favorites header row.**

## Servers -- no server rebuild, on purpose

No server source changed since the cmd-139 report `975ef34`. `git diff --stat 975ef34 HEAD -- source/servers-windows` printed nothing when this brief was written. **No server rebuild in this order.** `deploy-to-working-folder.ps1` copies the existing server exes from `source\servers-windows\output\` into `C:\mscc-av` again; that is a copy, not a rebuild, and it is fine.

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
   cmd-141 brief: Favorites header text color
   ```
2. `git rev-parse HEAD~1` starts with `8b5809d` (the cmd-140 report).
3. `git status -sb` shows `main...origin/main [ahead 3]` and nothing behind. `git log --oneline -3` shows, newest first: the cmd-141 brief commit, `8b5809d cmd-140: report`, `981d434 cmd-140 brief: Windows MSCC-AV rebuild + deploy (cmd-139 filter fixes)`.
4. `git status --short` shows exactly these two lines, both Stew's:
   ```
    M source/client/Avalonia.aip
   ?? source/client/Avalonia.aip.bak-2026-12-11-1706
   ```
5. `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml` lines 905-912 are the eight Favorites header `TextBlock`s, each with `UiFaceTextBrush`. This brief exists. `.mscc-coord/cmd-141-report.md` does not exist yet.

**STOP** if any of this differs. Do not guess a different base. Do not pull. Write the stop report with the exact output.

Server check (read-only):

```
git diff --stat 975ef34 HEAD -- source/servers-windows
```

It prints nothing. **STOP** and report if it prints anything.

Record the "before" values of `C:\mscc-av\MSCC-AV.exe` and `C:\mscc-av\MSCC-AV.dll`: LastWriteTime, Length, and the exe's FileVersion and ProductVersion. Record the LastWriteTime and Length of the three server exes in `C:\mscc-av` (`ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`).

## Step 1 -- The change

In `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`, lines 905-912, change `UiFaceTextBrush` to `UiInputTextBrush` in each of the eight Favorites header `TextBlock`s. Change nothing else on those lines (keep `Grid.Column`, `Text`, `FontWeight="Bold"`, `FontSize="11"`).

Before:

```
                    <TextBlock Grid.Column="0" Text="Name" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="1" Text="VFO" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="2" Text="Band" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="3" Text="Frequency" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="4" Text="Mode" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="5" Text="Low" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="6" Text="High" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="7" Text="CW" Foreground="{DynamicResource UiFaceTextBrush}" FontWeight="Bold" FontSize="11"/>
```

After:

```
                    <TextBlock Grid.Column="0" Text="Name" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="1" Text="VFO" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="2" Text="Band" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="3" Text="Frequency" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="4" Text="Mode" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="5" Text="Low" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="6" Text="High" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
                    <TextBlock Grid.Column="7" Text="CW" Foreground="{DynamicResource UiInputTextBrush}" FontWeight="Bold" FontSize="11"/>
```

Do not use a fixed color such as `White`. Use the `UiInputTextBrush` resource, the same one the rows use on lines 921-929.

Then check the diff. From the repo root:

```
git diff --stat
git diff -- source/client/src/MSCC.Avalonia/Views/MainWindow.axaml
```

`git diff --stat` shows `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml` with 8 insertions and 8 deletions, plus Stew's `source/client/Avalonia.aip` line. The XAML diff shows exactly the eight lines above. If line numbers differ from 905-912 but the eight lines are the same eight header `TextBlock`s under the `<!-- Column headers -->` comment at line 902, change those eight lines and report the actual line numbers. If anything else differs, STOP.

Keep the file's existing encoding and line endings.

### Code commit

```
git add -- source/client/src/MSCC.Avalonia/Views/MainWindow.axaml
git diff --cached --name-only
git commit -m "cmd-141: Favorites column headers use the row text color (UiInputTextBrush)"
```

`git diff --cached --name-only` lists only `source/client/src/MSCC.Avalonia/Views/MainWindow.axaml`. Record the code commit hash. `git status --short` shows only the two `.aip` lines again.

## Step 2 -- Release build

From `source\client`:

```
dotnet build .\MSCC.Avalonia.sln -c Release
```

- 0 errors. The same **9 existing warnings** are expected (the set recorded in the cmd-137, cmd-139, and cmd-140 reports: eight in `MSCC.Core`, plus `MainViewModel.cs` CS0414 `_suppressAlcCommand`). Report the warning count and list any warning that is not in that set. A new warning is reported, not ignored. An error is a STOP. An Avalonia XAML compile error (for example `AVLN`) is a STOP.

## Step 3 -- Publish and deploy

From `source\client`:

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

- `-PathCheck` only prints resolved paths and writes nothing. Record its output, including any `WARNING: Avalonia.aip ...` line about `SetupFileName`. A warning from `-PathCheck` is reported, not fixed. Do not edit the `.aip` or `kit-versions.md`.
- No `-AllowPreRenameServers`, no `-Target`, no `-SyncAip`, no `-DryRun` on the real run.
- If the deploy refuses because a program is running from `C:\mscc-av`, STOP. Do not close or kill it. Report it.
- Record the publish and deploy output summaries (exit code, "Done.", files copied).

## Step 4 -- Verify C:\mscc-av

Do not start anything.

1. `C:\mscc-av\MSCC-AV.exe` LastWriteTime is the time of this publish/deploy. Record LastWriteTime and Length before and after.
2. FileVersion of `C:\mscc-av\MSCC-AV.exe` is `1.8.0.0`. ProductVersion starts with `1.8.0+` and names the Step 1 code commit. Record both for the exe and the dll.
3. SHA256, which must match between the publish output and `C:\mscc-av`:
   ```
   Get-FileHash source\client\publish\win-x64-sc\MSCC-AV.exe, C:\mscc-av\MSCC-AV.exe, source\client\publish\win-x64-sc\MSCC-AV.dll, C:\mscc-av\MSCC-AV.dll -Algorithm SHA256
   ```
   (The main app assembly is `MSCC-AV.dll`.) The two `MSCC-AV.exe` hashes are equal, and the two `MSCC-AV.dll` hashes are equal.
4. Optional read-only check that the deployed XAML carries the change: the compiled XAML is inside `MSCC-AV.dll`, so the hash match in item 3 is the proof. Do not decompile or start the app.
5. The three server exes in `C:\mscc-av` have the same content as before (record LastWriteTime and Length; they are copied again, not rebuilt). Report the values.
6. `git status --short` still shows only ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706`. `git diff --cached --name-only` is empty.

## Step 5 -- Report and commit

Write the full report to `.mscc-coord/cmd-141-report.md` with:

- Step 0 pre-check output (all commands) and the server check output.
- Before values from Step 0.
- The XAML diff and the code commit hash.
- Build result with the warning count and any new warning.
- Publish and deploy results, including the `-PathCheck` output.
- After values: `C:\mscc-av\MSCC-AV.exe` and `MSCC-AV.dll` time, length, FileVersion, ProductVersion; the SHA256 table.
- Server exe times and lengths in `C:\mscc-av`.
- Final `git status -sb` and `git status --short`, and confirmation that `Avalonia.aip` and the `.bak` were not touched.
- Confirmation: nothing was run from `C:\mscc-av`, no Connect, no pull / merge / rebase / push, no servers rebuilt, only the eight header lines changed, `kit-versions.md` not edited, app version stays 1.8.0.
- The "Stew next" section and the printable checklist below, copied as written, with the boxes.

Commit the report by named path:

```
git add -- .mscc-coord/cmd-141-report.md
git commit -m "cmd-141: report"
```

Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-141-report.md`.

If you stop at any step, write the stop report to `.mscc-coord/cmd-141-report.md` with the exact output, commit it the same way (`cmd-141: report`), and reply with only the hash and path.

## Stew next

- Push the cmd-141 commits from Shack.
- Compile `source\client\Avalonia.aip` in Actual Installer. `SourceDir` is `C:\mscc-av`. No `.aip` edit is needed for this order; the setup name is Stew's call.
- Install the setup on NEW-HP and check the Favorites headers there, not on Shack.
- stew-HP picks up this fix in the next Linux deb build.

## Printable test checklist for Stew (NEW-HP, Windows)

- [ ] Install the new setup on NEW-HP and start MSCC-AV. Open the FAVORITES tab.
- [ ] With the **Classic** skin: the column headers Name, VFO, Band, Frequency, Mode, Low, High, CW are white, the same color as the saved rows, and easy to read.
- [ ] Switch to the **Steel** skin: the headers are still white and readable.
- [ ] Switch to the **Dark** skin: the headers are still white and readable.
- [ ] Switch to the **Olive** skin: the headers are still white and readable.
- [ ] Switch back to the skin you normally use.
- [ ] SAVE, RECALL, and DELETE still work on a favorite. The rows are unchanged.
- [ ] The Band and Name labels next to the Band combo are unchanged.

- [ ] Build runs this brief (cmd-141). Commit only. No push.
- [ ] Review the report. Push the cmd-141 commits.
- [ ] Compile the installer in Actual Installer. Install on NEW-HP and run this checklist.
- [ ] Next Linux deb build on stew-HP includes this fix.
