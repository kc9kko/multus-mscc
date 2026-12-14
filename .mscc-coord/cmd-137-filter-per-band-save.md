# cmd-137 -- Fix the per-band filter save so Lo / Hi / CW filter stay after close, reopen, and Connect (MSCC-AV, Shack)

> **STOP -- read first.** This brief is for **Shack only**. Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **`source/client/Avalonia.aip` has a local modification by Stew** (his installer fix: new GUID and AppName MSCC-AV). **Never modify, stage, revert, restore, stash, or commit it.** Never pass `-SyncAip`. Never run `stage-mscc-av-installer.ps1` or Actual Installer. The untracked file `source/client/Avalonia.aip.bak-2026-12-11-1706` is Stew's backup: never stage, move, or delete it.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Shack is the radio PC.** Do not start `MSCC-AV.exe`, `MSCC.Avalonia.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `mscc-init.exe`, or WPF. Do not Connect. Building, publishing, and copying files are allowed. Running is not. Stew tests on NEW-HP.
> - **Do not touch the real `%LocalAppData%`.** Do not read, write, or delete anything under `%LocalAppData%\MSCC-AV`, `%LocalAppData%\MSCC-Avalonia`, or `%LocalAppData%\MSCC-NET9`. Do not touch `C:\mscc-net9` or the retired `C:\mscc-avalonia`. The only folder this order writes outside the repo is `C:\mscc-av`, and only through `deploy-to-working-folder.ps1 -NoShortcut`.
> - **Do not touch `w4mmp-ron/mscc-station`** or any folder of Ron's. Do not edit `archive/`.
> - **No new protocol commands.** The client app version stays **1.8.0**. **Do not change `source/client/kit-versions.md`** (the `kit=` line stays as it is). Do not bump any server or firmware version. Do not rebuild the Windows servers. Do not build any `.deb`.
> - **Client code only.** Edit only `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`, plus the report. Do not edit `BandLastUsedStore.cs`, `StartupTune.cs`, `ClientSettingsStore.cs`, or any server source.
> - **No other behavior change.** Per-band filters stay. Do not make filters global. Do not change band recall (`SelectBandAsync`), the server default reports (0xDC / 0xDD / 0xDE), or `CoerceHighCutForMode`.
> - Never commit `bin/`, `obj/`, `publish/`, `installer-stage/`, `source/servers-windows/output/`, exes, `.deb` files, or kits.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - Do not touch history: `archive/`, earlier `.mscc-coord/cmd-*.md` briefs and reports, `releases/`.
> - **If the build has an error, a script refuses, a program is running from `C:\mscc-av`, or a check fails, STOP.** Report the exact message. Do not work around it. Do not kill any process.
> - Stop after the report step. Write the report, commit it, and reply in chat with only the commit hash and the report path.

## What this is

Stew reported: "filter setting are/not saved. I set filter Lo and Hi. close mscc and reopen. before connecting is shows correct filter setting but once it connects it changes settings."

The client keeps Lo / Hi / CW filter in two files:

- **Global:** `LOW_CUT_INDEX`, `HIGH_CUT_INDEX`, `CW_FILTER_INDEX` in `mscc-av.ini`. The Lo / Hi / CW buttons write this file (`ScheduleSaveClientSettings()`). It is loaded before Connect, so the screen is right before Connect.
- **Per-band:** `<band>_LOWCUT`, `<band>_HIGHCUT`, `<band>_CWFILTER` in `mscc-lastused.ini` (`BandLastUsedStore`).

On Connect, `SendStartupTuneOnceAsync` loads the per-band entry for the start band and applies it to the screen and the radio (`MainViewModel.cs` 8318-8334). A stored per-band index of 0 or more beats the screen value (`StartupTune.FilterIndices`). The per-band entry goes stale because:

1. **The Lo / Hi / CW buttons never save the per-band entry.** `CycleLowCut` (2872-2883), `CycleHighCut` (2915-2928), and `CycleCwFilter` (2931-2941) call only `ScheduleSaveClientSettings()` (2878, 2923, 2936). The per-band entry is written only by retune, mode change, band select, VFO switch, and close.
2. **The close-time per-band save never runs.** `PrepareForCloseAsync` sets `IsConnected = false` at 2551. `MainWindow.OnClosed` then calls `vm.Dispose()` (`Views/MainWindow.axaml.cs` 835), and `Dispose` calls `SaveLastUsedForCurrentBand()` at 10074. `SaveLastUsedForCurrentBand` returns at 8001 because `IsConnected` is false.
3. **A second clobber at Connect.** In the startup tune, `SetModeAsync` (8328) runs `SaveLastUsedForCurrentBand()` at 7854 **before** the stored filters are applied (8331). That writes the old screen values into the per-band entry.

The server is not the cause. The default reports 0xDC / 0xDD / 0xDE only set the RX/TX default-filter controls (9375-9399). They never move the live Lo / Hi.

Stew's decision: **keep per-band filters, fix the save.** This order makes the three fixes below and nothing else.

## Pre-check (read-only)

From the repo root `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`:

```
git log --oneline -1
git status --short
```

- HEAD is `761123e cmd-136: report`, or a later commit that contains it. If HEAD is different, STOP and report.
- `git status --short` shows exactly these two lines:
  ```
   M source/client/Avalonia.aip
  ?? source/client/Avalonia.aip.bak-2026-12-11-1706
  ```
  Both are Stew's. Leave both alone. If any other file is changed or untracked, STOP and report the list.
- Confirm the line numbers below against the file. If a line moved, use the method name to find it, and write the real line numbers in the report.

## Fix 1 -- The Lo / Hi / CW buttons also save the per-band entry

File: `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`

- `CycleLowCut` (2872): directly after `ScheduleSaveClientSettings();` at **2878**, add `ScheduleSaveLastUsed();`.
- `CycleHighCut` (2915): directly after `ScheduleSaveClientSettings();` at **2923**, add `ScheduleSaveLastUsed();`.
- `CycleCwFilter` (2931): directly after `ScheduleSaveClientSettings();` at **2936**, add `ScheduleSaveLastUsed();`.

`ScheduleSaveLastUsed()` (8031) is the 500 ms debounce that calls `SaveLastUsedForCurrentBand()`. That method already returns when not connected (8001), during calibration or IQ sessions, and on the GEN band. Do not change those guards. A button press while not connected still changes only the global ini, as today.

Do not add the call to `CoerceHighCutForMode` (2899) or to the step button.

## Fix 2 -- Apply the stored filters before `SetModeAsync` in the startup tune

File: same `MainViewModel.cs`, `SendStartupTuneOnceAsync` (8279-8342).

Today, lines 8325-8334 are:

```
        try
        {
            await _radio.SetFrequencyAsync(target.FrequencyHz).ConfigureAwait(true);
            await SetModeAsync(target.Mode).ConfigureAwait(true);
            if (sendFilters)
            {
                ApplyFilterIndices(
                    filters.Low, filters.High, filters.Cw,
                    send: true, modeForHi: target.Mode, sendWhileBusy: true);
            }
```

Change them to:

```
        try
        {
            await _radio.SetFrequencyAsync(target.FrequencyHz).ConfigureAwait(true);
            // The save inside SetModeAsync writes the screen filters to the per-band entry.
            // Put the stored filters on the screen first so that save writes the right values.
            if (sendFilters)
            {
                ApplyFilterIndices(
                    filters.Low, filters.High, filters.Cw,
                    send: false, modeForHi: target.Mode);
            }
            await SetModeAsync(target.Mode).ConfigureAwait(true);
            if (sendFilters)
            {
                ApplyFilterIndices(
                    filters.Low, filters.High, filters.Cw,
                    send: true, modeForHi: target.Mode, sendWhileBusy: true);
            }
```

- `ApplyFilterIndices` (4613-4631) returns before any send when `send` is false, so the new call changes the screen only. It sends nothing.
- Keep the existing `send: true ... sendWhileBusy: true` call after `SetModeAsync`. The wire order stays freq, mode, lo, hi, CW filter.
- Do not change lines 8318-8323 (the per-band load and `StartupTune` calls) or anything else in the method.

## Fix 3 -- Make the close-time per-band save run

**Chosen option (smallest correct): save in `PrepareForCloseAsync` while still connected.** Do not change the `!IsConnected` guard in `SaveLastUsedForCurrentBand` (8001). That guard stops the idle start-up screen from writing 40m / USB over DIG-U last-used (comment at 8000), so it stays.

File: same `MainViewModel.cs`, `PrepareForCloseAsync` (2532-2559). Today lines 2542-2552 are:

```
            if (IsConnected)
            {
                try { ForceTxOffAsync().GetAwaiter().GetResult(); } catch { /* ignore */ }
                ForceStopPowerCal("close");
                ForceStopAmpCal("close");
                LeaveRxIqSession("close");
                ForceStopTxIqSession("close");
                ForceStopFreqCal("close");
                DisposeRadio();
                IsConnected = false;
            }
```

Add one line as the first statement inside that `if (IsConnected)` block, before `ForceTxOffAsync`:

```
                SaveLastUsedForCurrentBand();
```

- At that point the client is still connected, the calibration and IQ sessions have not been stopped yet, and `_frequencyHz`, the mode, and the filter indices are the live values. `SaveLastUsedForCurrentBand` keeps its own skips for calibration / IQ sessions, `_suppressLastUsedSave`, and the GEN band.
- The call in `Dispose` at 10074 stays as it is. It is still a no-op on close because `IsConnected` is false by then.
- Disconnect (2245) is not changed.

## Release note

There is no client changelog file for MSCC-AV in this tree (`releases/windows-mscc-av/` has only a README; the changelogs under `releases/` are kit history and are not edited). Put this text in the report under the heading **Release note text (for the next kit notes)**. Do not create a new file and do not bump any version:

```
- MSCC-AV: Lo cut, Hi cut, and CW filter are saved per band when you press the buttons and when you close the window. After close, reopen, and Connect, the filter stays as you set it on that band. App version stays 1.8.0.
```

## Build, publish, deploy

Run from `source\client`:

1. Release build of the client solution, 0 errors. The same **9 existing warnings** are expected (listed in `.mscc-coord/cmd-136-report.md` around lines 197-205). A new warning is reported, not ignored.
   ```
   dotnet build .\MSCC.Avalonia.sln -c Release
   ```
2. Publish and deploy:
   ```
   powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
   powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
   powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
   ```
   No `-AllowPreRenameServers`, no `-Target`, no `-SyncAip`.
3. Confirm `C:\mscc-av\MSCC-AV.exe` is updated: record its LastWriteTime and length before and after the deploy. After the deploy the time is the deploy time. Do not start it.
4. Confirm `git status --short` still shows ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706` unchanged, and that neither is staged (`git diff --cached --name-only` is empty before you stage).

## Commit and report

- Write the full report to `.mscc-coord/cmd-137-report.md`. Include: pre-check output, the diff of `MainViewModel.cs` (`git diff -- source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`), the real line numbers used, build / publish / deploy results with warning counts, the `C:\mscc-av\MSCC-AV.exe` times, the `Avalonia.aip` status, the release note text, and the printable checklist below (copied as written, with the boxes).
- Commit the code and the report by named path:
  ```
  git add -- source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs .mscc-coord/cmd-137-report.md
  git commit -m "cmd-137: per-band filter save fix (buttons, startup tune order, close save)"
  ```
  Two commits (code, then report) are also fine. Named paths only.
- Reply in chat with only the commit hash and `.mscc-coord/cmd-137-report.md`.

## After deploy (Stew)

Stew rebuilds the installer in Actual Installer from `source\client\Avalonia.aip` after the deploy. **No `.aip` edit is needed this time.** Stew's local `.aip` change stays as it is.

## Printable test checklist for Stew (NEW-HP, not Shack)

Put the new `C:\mscc-av` build on NEW-HP first (installer or copy). Test there.

**Note:** the first Connect after this fix uses the per-band values saved by the old build. If those are old, the filter changes once on that first Connect. After that, the per-band values follow the buttons, and the filter stays.

- [ ] Start MSCC-AV on NEW-HP. Connect. Tune to 20M (for example 14.074 MHz), mode USB.
- [ ] On 20M, press Lo and Hi until they show values different from before. Write them down: Lo ______  Hi ______
- [ ] Close MSCC-AV with the X. Reopen it. Before Connect, Lo / Hi show the values you wrote down.
- [ ] Connect. Lo / Hi stay at the values you wrote down. (On the very first Connect after the fix, an old value is allowed once. Repeat this step: the second time they stay.)
- [ ] Switch to 40M with the band button. 40M shows 40M's own Lo / Hi, which are the values last used on 40M.
- [ ] On 40M, set Lo / Hi to values different from 20M. Write them down: Lo ______  Hi ______
- [ ] Close MSCC-AV. Reopen it. It opens on 40M. Before Connect, Lo / Hi show the 40M values.
- [ ] Connect. Lo / Hi stay at the 40M values.
- [ ] Switch to 20M. Lo / Hi show the 20M values from the first step.
- [ ] DIG-U: select DIG-U, set Hi cut to 1.4k or 1.0k (the DIG-U only values). Close, reopen, Connect. Hi cut stays. Switch to USB: Hi cut goes to the highest USB value, as before.
- [ ] CW filter: select CW, change the CW filter. Close, reopen, Connect. The CW filter stays.
- [ ] Change Lo / Hi, then Disconnect, then close. Reopen and Connect. Write down what Lo / Hi show: ______ (Disconnect is not changed by this order.)
- [ ] Frequency, mode, and power at Connect behave as before.
