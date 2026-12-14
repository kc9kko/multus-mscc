# cmd-137 report — per-band filter save

Shack. Commit only. No push, no pull. No server exe and no MSCC exe was started. No Connect. `%LocalAppData%` was not touched. `source/client/Avalonia.aip` and `source/client/Avalonia.aip.bak-2026-12-11-1706` were not modified, staged, or deleted.

## Pre-check

```
abdf9be cmd-137: per-band filter save fix brief
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`abdf9be` contains `761123e cmd-136: report` (it is the next commit). No other file was changed or untracked. No process was running from `C:\mscc-av`.

The brief's line numbers matched the file before the edit: `PrepareForCloseAsync` 2532, the `if (IsConnected)` block 2542-2552, `CycleLowCut` 2872 with `ScheduleSaveClientSettings()` at 2878, `CycleHighCut` 2915 / 2923, `CycleCwFilter` 2931 / 2936, `SendStartupTuneOnceAsync` 8279, and the startup-tune `try` body 8325-8334.

## Edits

Only `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`. After the edit:

| Change | Line |
|---|---|
| `SaveLastUsedForCurrentBand();` first inside `PrepareForCloseAsync`'s `if (IsConnected)`, before `ForceTxOffAsync` | 2544 |
| `ScheduleSaveLastUsed();` in `CycleLowCut` (method at 2873), after `ScheduleSaveClientSettings()` | 2880 |
| `ScheduleSaveLastUsed();` in `CycleHighCut` (method at 2917) | 2926 |
| `ScheduleSaveLastUsed();` in `CycleCwFilter` (method at 2934) | 2940 |
| `ApplyFilterIndices(..., send: false, ...)` in `SendStartupTuneOnceAsync` (method at 8283), before `SetModeAsync` at 8340 | 8333-8338 |

The `send: true, sendWhileBusy: true` call stays after `SetModeAsync`. `CoerceHighCutForMode`, the step button, Disconnect, and the `!IsConnected` guard in `SaveLastUsedForCurrentBand` were not changed. The `Dispose` call at 10086 stays.

`git diff -- source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`:

```
diff --git a/source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs b/source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs
index 2b5a555..959d18d 100644
--- a/source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs
+++ b/source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs
@@ -2541,6 +2541,7 @@ public partial class MainViewModel : ViewModelBase, IDisposable
             try { StopRemoteAf(closeWindow: true); } catch { /* ignore */ }
             if (IsConnected)
             {
+                SaveLastUsedForCurrentBand();
                 try { ForceTxOffAsync().GetAwaiter().GetResult(); } catch { /* ignore */ }
                 ForceStopPowerCal("close");
                 ForceStopAmpCal("close");
@@ -2876,6 +2877,7 @@ public partial class MainViewModel : ViewModelBase, IDisposable
         int hz = LowCutHzValues[_lowCutIndex];
         RefreshSpectrumFilterOverlay();
         ScheduleSaveClientSettings();
+        ScheduleSaveLastUsed();
         if (CanOperate())
             _ = SendFilterLowAsync(hz);
         else
@@ -2921,6 +2923,7 @@ public partial class MainViewModel : ViewModelBase, IDisposable
         int hz = HighCutHzValues[_highCutIndex];
         RefreshSpectrumFilterOverlay();
         ScheduleSaveClientSettings();
+        ScheduleSaveLastUsed();
         if (CanOperate())
             _ = SendFilterHighAsync(hz);
         else
@@ -2934,6 +2937,7 @@ public partial class MainViewModel : ViewModelBase, IDisposable
         CwFilterLabel = CwFilterLabels[_cwFilterIndex];
         RefreshSpectrumFilterOverlay();
         ScheduleSaveClientSettings();
+        ScheduleSaveLastUsed();
         if (CanOperate())
             _ = SendCwFilterAsync(_cwFilterIndex);
         else
@@ -8325,6 +8329,14 @@ public partial class MainViewModel : ViewModelBase, IDisposable
         try
         {
             await _radio.SetFrequencyAsync(target.FrequencyHz).ConfigureAwait(true);
+            // The save inside SetModeAsync writes the screen filters to the per-band entry.
+            // Put the stored filters on the screen first so that save writes the right values.
+            if (sendFilters)
+            {
+                ApplyFilterIndices(
+                    filters.Low, filters.High, filters.Cw,
+                    send: false, modeForHi: target.Mode);
+            }
             await SetModeAsync(target.Mode).ConfigureAwait(true);
             if (sendFilters)
             {
```

## Build, publish, deploy

From `source\client`:

```
dotnet build .\MSCC.Avalonia.sln -c Release
```

Build succeeded. Time Elapsed 00:00:14.84. 9 Warning(s), 0 Error(s). The nine are the existing ones (the log prints them again in the summary):

```
UdpRadioService.cs(386,32): warning CS8602: Dereference of a possibly null reference.
UdpRadioService.cs(445,9): warning CS8602: Dereference of a possibly null reference.
UdpRadioTransport.cs(292,22): warning CS8625: Cannot convert null literal to non-nullable reference type.
UdpRadioService.cs(1789,21): warning CS0162: Unreachable code detected
UdpRadioService.cs(1845,25): warning CS0162: Unreachable code detected
UdpRadioService.cs(2387,25): warning CS0162: Unreachable code detected
UdpRadioService.cs(144,34): warning CS0067: The event 'UdpRadioService.AmpTempReported' is never used
UdpRadioService.cs(145,31): warning CS0067: The event 'UdpRadioService.AmpCurrentReported' is never used
MainViewModel.cs(75,18): warning CS0414: The field 'MainViewModel._suppressAlcCommand' is assigned but its value is never used
```

No new warning.

```
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```

Publish exit 0. `MSCC.Core` was already built, so the log reprinted only `MainViewModel.cs(75,18): warning CS0414`. Last lines:

```
Done.
  Framework-dependent: C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64      (needs .NET 9)
  Self-contained:      C:\Users\n8vet\OneDrive\Documents\github\multus-mscc\source\client\publish\win-x64-sc   (larger; copy the whole folder)
Next: powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```

PathCheck (`-PathCheck -NoShortcut`) exit 0. No refusal and no `pre-rename` line. Last lines:

```
WARNING: Avalonia.aip still has mscc-av-R12-11-0-install; Stew edits it by hand
target=C:\mscc-av (not written)
shortcut=skipped
PathCheck: PASS
```

Deploy (`-NoShortcut` only) exit 0. No `WARNING` line and no `pre-rename` line. Last lines:

```
Wrote: README.md
Wrote: RELEASE-NOTES.md
Shortcut: skipped.
Files copied: 311
Files removed: 0
Bytes freed: 0
Kit: R12-02-0
GUI: 1.8.0
Target: C:\mscc-av
```

`C:\mscc-av\MSCC-AV.exe` was not started.

| | Length | LastWriteTime |
|---|---|---|
| Before deploy | 222720 | 2026-12-11T16:22:59.8869440-05:00 |
| After deploy | 222720 | 2026-12-11T17:32:55.1800986-05:00 |

The time is the deploy time. SHA256 of `C:\mscc-av\MSCC-AV.exe` matches `source\client\publish\win-x64\MSCC-AV.exe`: `A53697319E13DF4D222B0FD8B30715B5B3812D9CBC1FD5F6042029687E13B982`. `MSCC-AV.dll` matches the same way (length 1699328, time 2026-12-11T17:32:55.1114297-05:00, SHA256 `8377483B77C586E54047CDFBCF675ADFDD0A3F1AAD4E86F742465A4F73A93FD3`).

## Avalonia.aip

Before staging, `git diff --cached --name-only` was empty. `git status --short` still shows Stew's two lines, and neither is staged:

```
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`kit-versions.md` was not changed. App version stays 1.8.0. The deploy printed `Kit: R12-02-0` and `GUI: 1.8.0`.

## Release note text (for the next kit notes)

```
- MSCC-AV: Lo cut, Hi cut, and CW filter are saved per band when you press the buttons and when you close the window. After close, reopen, and Connect, the filter stays as you set it on that band. App version stays 1.8.0.
```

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
