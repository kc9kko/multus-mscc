# cmd-139 report — Remote audio PortAudio lock, filters follow VFO and band, GEN slot, deb 1.8.0-4

Host: stew-HP-Notebook. Repo: `/home/stew/Documents/GitHub/multus-mscc`. Date: 2026-12-11.

No launch. No Connect. No radio session. No pull, no merge, no rebase, no push. No `.deb` committed. `~/.config` was only read. Servers were not rebuilt. `kit-versions.md` was not edited. `Avalonia.aip` and `Avalonia.aip.bak-*` were not present in `git status` and were not touched. The binary was not run.

## Commits

- Code: `76724e93835997860ccd1c6cfa615ef40566a1fa` `cmd-139: Remote audio PortAudio lock; filters follow VFO and band; GEN off-band filter slot`
- Control: `022c52dffaf7a0cb942468b95b4cdb17b3c46444` `cmd-139: mscc-av deb revision 1.8.0-4`
- Report: this commit

## Pre-check

`git remote -v`: `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log -1 --format=%s`:

```
cmd-139 brief: remote audio PA lock + filters follow VFO/band (GEN slot)
```

`git rev-parse HEAD~1`:

```
c067e792f87f5f26d2cc03781bc98440a77b8bd4
```

`git log --oneline -3`:

```
c89c093 cmd-139 brief: remote audio PA lock + filters follow VFO/band (GEN slot)
c067e79 cmd-138: report
dd9fd65 cmd-138: packaging scripts and launcher executable in git (mode 100755)
```

`git status -sb`: `## main...origin/main [ahead 6]`. `git rev-list --left-right --count origin/main...HEAD` printed `0	6`. `git status --short` was empty.

`.mscc-coord/cmd-138-report.md` and `.mscc-coord/cmd-139-brief.md` exist.

`dpkg -l` before install: `ii mscc 1.0.117 amd64`, `ii mscc-av 1.8.0-3 amd64`, `rc mscc-avalonia 1.8.0-3 amd64`.

Tools: `dotnet` SDKs `9.0.124` and `10.0.115`. `python3` 3.14.4. `dpkg-deb` 1.23.7 (amd64). `pkexec` is `/usr/bin/pkexec`. `pwsh -NoProfile -Command '1+1'` printed `2`. The deb build used `pwsh`.

`pgrep -a` for `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, and `MSCC-AV` matched nothing (exit 1).

Line counts before the edit:

| File | Lines |
|---|---:|
| `PortAudioNative.cs` | 217 |
| `LinuxPhonePlayer.cs` | 161 |
| `LinuxMicSender.cs` | 300 |
| `MainViewModel.cs` | 10118 |

`ls -la --time-style=full-iso` of `~/.config/MSCC`, `~/.config/MSCC-AV`, and `~/.config/MSCC-Avalonia` is the same listing as after install, copied under step 6. All three folders existed.

## Builds

Baseline `dotnet build source/client/MSCC.Avalonia.sln -c Release`: succeeded. 9 warnings, 0 errors. The nine are the same set as cmd-135 and cmd-138 (eight in `MSCC.Core`, plus `MainViewModel.cs(75,18)` CS0414 `_suppressAlcCommand`).

After the edit, the same Release build succeeded. 9 warnings, 0 errors. Same nine lines. No new warning in the four edited files.

## Diff summary

`git diff --stat` before the code commit: the four files only, 254 insertions, 111 deletions.

### `PortAudioNative.cs`

`internal static readonly object Gate` at line 196, next to `_ref` (195). `AddRef` (198-212) and `Release` (214-224) wrap the existing bodies in `lock (Gate)`. `Pa_Initialize` and `Pa_Terminate` run inside that lock.

### `LinuxPhonePlayer.cs`

- `ListPlayDevices`: `lock (PortAudioNative.Gate)` at 44 around `AddRef` and the device loop.
- `Start`: `Stop()` stays first and outside the lock. The lock at 73 runs from `AddRef` through `errStart()` (116). That includes `Pa_GetDefaultOutputDevice`, `Info`, `Pa_OpenStream`, `Pa_StartStream`, and the rollback in `errStart` (`Pa_CloseStream` and `Release`). `_run = true`, the thread, and `Log` stay outside.
- `Stop`: `_run = false` and `Join` stay outside. The lock at 161 covers `Pa_StopStream`, `Pa_CloseStream`, `_stream = IntPtr.Zero`, and `Release`.
- `PlayLoop` `Pa_WriteStream` (148) is not locked.

### `LinuxMicSender.cs`

- `ListCaptureDevices`: lock at 49 around `AddRef` and the device loop.
- `Start`: `Stop()`, the host check, and the `UdpClient` setup stay outside. The lock at 80 runs from `AddRef` through the `Pa_StartStream` failure block (`Pa_CloseStream`, `_stream = IntPtr.Zero`, `Release`). `_run = true`, the capture thread, and `Log` stay outside.
- `Stop`: `_run = false` and `Join` stay outside. The lock at 281 covers `Pa_StopStream`, `Pa_CloseStream`, `_stream = IntPtr.Zero`, and `Release`. The `UdpClient` dispose stays outside.
- `CaptureLoop` `Pa_ReadStream` (151) is not locked.

### `MainViewModel.cs`

- `FilterBandKey` (8087): `BandNameForFrequency` when that is not `"—"`, otherwise `"GEN"` for 10 kHz through 60 MHz, otherwise `""`. `BandNameForFrequency` itself is unchanged.
- `LoadFiltersForActiveBand` (8098): loads the active VFO's slot and calls `ApplyFilterIndices(..., send: CanOperate())` when any stored index is `>= 0`. An empty key, or a slot with no stored filters, leaves the screen alone.
- `SaveLastUsedBand` (8116): writes one named slot for the active VFO and logs `SaveLastUsed:`. Returns when the band or the mode is empty.
- `SaveLastUsedForCurrentBand` (8128): band is `FilterBandKey(hz)` only (8137). Returns when that is empty. The `"gen"` return and the `BandText` mismatch block are gone. The other guards, the `Save` call, and the log line stay.
- `ApplyFrequencyAsync` (7401): records `oldHz` / `oldKey` before the frequency fields change. After `BandText` is set, when the key changes, `oldKey` is not empty, connected, not suppressed, not calibration or IQ, and `ReasonSkipsFilterBandChange` (7499) is false: stop `_lastUsedSaveTimer`, `SaveLastUsedBand`, `LoadFiltersForActiveBand` (7426-7436). `ScheduleSaveLastUsed` stays where it was. The skip list is `band `, `fw-personality`, `qrp-cal`, `amp-cal`, `tx-iq`, and `rx-iq`. `"gen "` is not in that list.
- `SelectVfoAsync`: the outgoing `SaveLastUsedForCurrentBand` (7820) stays. After `PushActiveVfoToRadioAsync`, when not calibration or IQ, stop the timer and `LoadFiltersForActiveBand` (7827-7830).
- `CopyVfoAToB` (7549): follows filters only when `UseVfoA` is false. Save runs before `VfoBModeText = ModeText`. Load runs after that assignment.
- `CopyVfoBToA` (7598): follows filters only when `UseVfoA` is true. Save runs before `ModeText = VfoBModeText`. Load runs after `NotifyModeFlags`.
- `SwapVfos` (7648): always follows. Both frequencies are assigned first, the old band is saved while the mode texts are still the old ones, then both mode texts are assigned, then the new filters load.
- `RecallFavoriteAsync` (4690): when connected and not calibration or IQ, `SaveLastUsedForCurrentBand` (4700) runs before `_frequencyHz = fav.FrequencyHz`. The favorite's own `ApplyFilterIndices` is unchanged.
- `SendStartupTuneOnceAsync`: line 8436 is `string band = FilterBandKey(target.FrequencyHz);`. The rest of the method is unchanged. `fw-personality` is in the skip list, so 3.3 does not also run there.

## GEN guard list

`grep -n -i 'gen' MainViewModel.cs` and `grep -rn '"GEN"' source/client/src --include=*.cs`.

Changed (filters):

- The `"gen"` return in `SaveLastUsedForCurrentBand` is removed. The band now comes from `FilterBandKey`, which returns `"GEN"` at 8093.
- `SendStartupTuneOnceAsync` line 8436 uses `FilterBandKey` instead of `BandNameForFrequency`.

Left alone (not filters):

- `_onGenBand` (121) and its resets in `ApplyFrequencyAsync` (7422-7424) and `SelectBandAsync` (8054).
- `ShouldUpdateLastUsed` still returns false for reason `"gen "` (7523). That still skips only the 500 ms timer. The 3.3 band change still runs for a GEN preset.
- GEN button, presets, and rotation: `GenOptionsProficio` (145), `GenOptionsGeminus` (158), `SelectGen` (8521), `ApplyGenAsync` (8526), `SyncGenButtonForRadioModel` (8566), `GenButtonText` / `GenButtonTip` (1246-1252), `BandText = "gen"` (8548 and 8558), indexes (122-123, 8529-8538, 8569-8574, 8718-8720, 9066-9067).
- Radio-model strings and the band-list entry `"gen"` (1136), `BandIsGen` (1104, 1540), favorite/IQ `"gen"` / `"general"` checks (4579, 5729, 5844), and the `DefaultModeForFrequency` comment (10130).
- `BandLastUsedStore.cs` `"GEN"` at lines 17 and 47. That file was not edited.

Behavior note: `ShouldKeepDigUOnUsbReport` (8196) still loads the per-band mode by `BandText` (8202-8210). When `BandText` is `"gen"`, `BandLastUsedStore.Load` normalizes that to `GEN`, so a saved `GEN_MODE` is what decides. Not changed.

Known limit: the Proficio GEN preset WWV1 is 5_000_000 Hz (`GenOptionsProficio` line 147). `BandNameForFrequency` maps that range to `60m`, so `FilterBandKey` returns `60m`, not `GEN`. Not special-cased.

## Step 2 item 8 (not fixed)

When `Start` throws after `AddRef` and before a successful `Pa_StartStream` (no device, bad device, `Pa_OpenStream` failure), the reference count is not released. `ListPlayDevices` and `ListCaptureDevices` never release their `AddRef`. Both leave `Pa_Terminate` uncalled. Left as they were.

## Where the code differed from the brief

- `CopyVfoAToB`, `CopyVfoBToA`, and `SwapVfos` were at 7520, 7550, and 7581 before the edit. The brief's hints were 7518, 7545, and 7578. The edits follow the method bodies.
- `SwapVfos` used to write `ModeText` before it finished assigning the other VFO's frequency. The old-band save has to see the old mode, and the new key has to see the new frequency, so both frequencies are assigned, the old band is saved, then both mode texts are assigned.
- `SaveLastUsedBand` returns on an empty band and does not log. `ApplyFrequencyAsync` already requires a non-empty old key. Copy and swap can hand it an empty key; the store would drop that save.
- `ReasonSkipsFilterBandChange` is the six prefixes from step 3.3, in one place. `errStart` stays its own method. `Start` holds `Gate` across the call, and `Release` inside `errStart` locks `Gate` again. The brief says that nesting is safe.
- `SelectVfoAsync`'s incoming load is after `PushActiveVfoToRadioAsync`, as step 3.4 says. Copy and swap load after the mode assignment and before the existing radio push. The save is before the mode write.

## Deb

`pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64` exited 0.

File: `testing/amd64/mscc-av_1.8.0-4_amd64.deb`. Size `45059488` bytes. `sha256sum`:

```
28f2024ba403fe0ec721ad98ae80e1579372cff4a2389fea696318aa60553a58
```

`dpkg-deb -f`:

```
Package: mscc-av
Version: 1.8.0-4
Architecture: amd64
Replaces: mscc-avalonia
Conflicts: mscc-avalonia
Provides: mscc-avalonia
```

`dpkg-deb -c`: `-rwxr-xr-x` on `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`. `dpkg-deb -e` into `/tmp/cmd139-ctrl`: `postinst` and `postrm` were `-rwxr-xr-x`, `control` was `-rw-r--r--`. `/tmp/cmd139-ctrl` was deleted.

`pkexec apt install -y` of that deb exited 0. apt upgraded `mscc-av` from 1.8.0-3 to 1.8.0-4. debconf had no tty and fell back to Noninteractive. `apt autoremove` was not run.

`dpkg-query -W -f='${Package} ${Version} ${Status}\n'`:

```
mscc 1.0.117 install ok installed
mscc-av 1.8.0-4 install ok installed
mscc-avalonia 1.8.0-3 deinstall ok config-files
```

`mscc-avalonia` is the same `rc` entry cmd-138 left. This install did not purge it.

- `ls -l` of `/usr/bin/mscc-av`, `/opt/mscc-av/MSCC-AV`, and `/usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`.
- Desktop grep: `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` printed `enabled`.
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` printed `1528`. The binary was not run.
- `strings ~/mscc/ms-sdr | grep MSCC-VERSION` printed `MSCC-VERSION ms-sdr 3.217`.
- The same `pgrep -a` matched nothing after install (exit 1).
- The three `~/.config` listings match the pre-check, including every full-iso timestamp:

```
/home/stew/.config/MSCC:
total 24
drwxrwxr-x  2 stew stew 4096 2026-09-28 13:14:36.475881085 -0400 .
drwx------ 25 stew stew 4096 2026-12-11 18:52:00.544944764 -0500 ..
-rw-rw-r--  1 stew stew 2270 2026-11-13 12:16:04.189202223 -0500 mscc-avalonia.ini
-rw-rw-r--  1 stew stew  194 2026-10-07 10:58:07.665499787 -0400 mscc-favorites.ini
-rw-rw-r--  1 stew stew  448 2026-12-11 18:58:18.583516969 -0500 mscc-lastused-vfob.ini
-rw-rw-r--  1 stew stew 1066 2026-12-11 18:58:20.435659396 -0500 mscc-lastused.ini

/home/stew/.config/MSCC-AV:
total 24
drwxrwxr-x  4 stew stew 4096 2026-12-11 18:52:02.997968340 -0500 .
drwx------ 25 stew stew 4096 2026-12-11 18:52:00.544944764 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-11 18:56:33.569845241 -0500 host
-rw-rw-r--  1 stew stew   75 2026-12-11 18:52:02.997968340 -0500 migrated-from-MSCC-Avalonia.txt
-rw-rw-r--  1 stew stew 2822 2026-12-11 18:58:20.837537771 -0500 mscc-av.ini
drwxrwxr-x  2 stew stew 4096 2026-12-11 18:52:02.994821420 -0500 skins

/home/stew/.config/MSCC-Avalonia:
total 20
drwxrwxr-x  4 stew stew 4096 2026-11-28 14:31:57.767052071 -0500 .
drwx------ 25 stew stew 4096 2026-12-11 18:52:00.544944764 -0500 ..
drwxrwxr-x  2 stew stew 4096 2026-12-03 15:09:00.195471525 -0500 host
-rw-rw-r--  1 stew stew 2823 2026-12-03 15:13:15.380447079 -0500 mscc-avalonia.ini
drwxrwxr-x  2 stew stew 4096 2026-11-30 16:02:30.325229168 -0500 skins
```

## Where the deb went

Moved `releases/ubuntu-amd64/mscc-av_1.8.0-3_amd64.deb` to `releases/_old/mscc-av_1.8.0-3_amd64.deb` (45058534 bytes). Left `releases/ubuntu-amd64/mscc_1.0.117_amd64.deb` in place.

Copied `testing/amd64/mscc-av_1.8.0-4_amd64.deb` to `releases/ubuntu-amd64/mscc-av_1.8.0-4_amd64.deb`. Both copies share the sha256 above. The scratch copy remains in `testing/amd64/`. Neither deb was `git add`ed. `README.md`, `INSTALL.md`, and `CHANGELOG.md` in `releases/ubuntu-amd64/` were not edited.

## Confirmation

- MSCC-AV, the servers, MSCC Start, and MSCC Init were not started. No Connect. No radio session.
- No pull, no merge, no rebase, no reset, no clean, no stash, no push. No `gh`. No GitHub release.
- No `.deb`, `testing/`, `publish/`, or `_build/` was committed.
- `~/.config` was only read. Nothing was created, changed, or deleted there.
- Ubuntu servers were not rebuilt. Installed `ms-sdr` is still `3.217`. `mscc` is still `1.0.117`.
- `source/client/kit-versions.md` was not edited. App version stays 1.8.0. The Debian package revision is 1.8.0-4. No new protocol command.
- `Avalonia.aip` and `Avalonia.aip.bak-*` were not touched.

## Release to-do

Ubuntu kit docs, `kit-versions.md` package lines, and the Pi kit still name 1.8.0-3 and need the release update. The installed file on stew-HP is `releases/ubuntu-amd64/mscc-av_1.8.0-4_amd64.deb`.

## Follow-up to-do

The Windows publish and deploy for these fixes, and the Pi arm64 kit, are later orders.

## Printable test checklist for Stew (stew-HP)

Before you start: `dpkg -l mscc-av` shows 1.8.0-4 installed. Write the starting filters for 40m (VFO A): Lo ______ Hi ______.

**Remote audio crash**
- [ ] Start MSCC-AV from the menu and Connect.
- [ ] Press Remote audio on. It stays running.
- [ ] Press Remote audio off, then on, five times in a row. No crash.
- [ ] Leave Remote audio on for one minute with RX audio playing. No crash.

**VFO A and VFO B keep their own filters**
- [ ] VFO A on 40m: set Lo ______ Hi ______ (write them down).
- [ ] Click VFO B and tune it to 20m. Set different filters: Lo ______ Hi ______.
- [ ] Click VFO A. It shows the 40m filters you wrote down.
- [ ] Click VFO B. It shows the 20m filters.
- [ ] Put VFO B on 40m too (same band as A). Set B's 40m filters to something different, then click VFO A. A still shows its own 40m filters. Click VFO B. B shows its own.

**Off-band (AM broadcast, shortwave, CB) shares one filter set**
- [ ] On VFO A, with the 40m filters set as above, tune to AM broadcast (for example 1000 kHz). The Lo / Hi on screen stay as they were the first time (nothing is stored for off-band yet).
- [ ] Set off-band filters: Lo ______ Hi ______.
- [ ] Tune to shortwave (for example 9.600 MHz). The same off-band Lo / Hi show.
- [ ] Tune to CB (27.185 MHz). The same off-band Lo / Hi show.
- [ ] Tune back into 40m. The 40m filters are back and were not overwritten by the off-band values.
- [ ] Tune back to shortwave. The off-band filters are back.
- [ ] Tune across a ham-band edge by wheel or digit (for example 7.299 MHz up to 7.301 MHz and back). The right band's filters show on each side, and neither band's set changes.

**A>B, B>A, A<>B**
- [ ] VFO B active on 20m with its own filters. Press A>B while A is on 40m. B moves to 40m and shows B's 40m filters.
- [ ] Press B>A and A<>B with the two VFOs on different bands. The active VFO shows its own saved filters for its new band each time.

**Persist (the cmd-137 check)**
- [ ] Set filters on one band, close MSCC-AV, reopen. Before Connect the filters are right. After Connect they stay.
- [ ] Do the same on an off-band frequency (start on 1000 kHz or 27.185 MHz). Filters stay.
- [ ] Switch to VFO B, close, reopen, Connect. Both VFOs show their saved filters when selected.
