# cmd-139 -- Remote audio PortAudio lock, filters follow VFO and band, one GEN (off-band) filter slot, deb 1.8.0-4 (MSCC-AV, stew-HP)

> **STOP -- read first.** This brief is for **stew-HP only**, in `/home/stew/Documents/GitHub/multus-mscc` (Ubuntu amd64). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or any `Avalonia.aip.bak-*` file.** On Shack `Avalonia.aip` carries Stew's local edit and the untracked backup `Avalonia.aip.bak-2026-12-11-1706` sits beside it. This order runs on stew-HP and touches neither. If either shows up in `git status` here, leave it alone and list it in the report.
> - **Do not start MSCC-AV, the servers, MSCC Start, or MSCC Init. Do not Connect. No radio session.** Stew does the launch tests.
> - **Never write Stew's real settings.** Read `~/.config/...` only. Do not create, change, or delete anything under `~/.config/MSCC-AV`, `~/.config/MSCC-Avalonia`, `~/.config/MSCC`, or `~/.local/mscc`. Installing the package runs its `postinst`, which is allowed.
> - **Do not touch** `~/src/mscc-station`, any other tree under `~/src`, Ron's repo `w4mmp-ron/mscc-station`, `archive/`, the Windows folders, or `source/servers-*`.
> - **No new protocol commands.** The app version stays **1.8.0** (do not edit `<Version>` in the csproj). The only version change is the Debian package revision **1.8.0-3 to 1.8.0-4** in `source/client/packaging/mscc-av/DEBIAN/control` (step 5). **Do not change `source/client/kit-versions.md`** (`kit=R12-02-0`). Do not bump any server or firmware version.
> - **Edit only these files:** `source/client/src/MSCC.Avalonia/RemoteAudio/PortAudioNative.cs`, `LinuxPhonePlayer.cs`, `LinuxMicSender.cs`, `source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`, the `control` file above, and the report. **Do not edit** `BandLastUsedStore.cs` (GEN is already in its valid-band list, its key map, and `NormalizeBandKey`), `StartupTune.cs`, `ClientSettingsStore.cs`, `RemoteAfEngine.cs`, any `Windows*` remote-audio file, the `BandNameForFrequency` method, or the build scripts. Windows code paths stay unchanged.
> - **Do not change anything not listed in step 2 and step 3.** Per-band filters stay. VFO A and VFO B keep **separate** filter sets (Stew wants that kept). `SelectBandAsync` keeps its behavior.
> - Never commit `bin/`, `obj/`, `publish/`, `source/client/_build/`, `testing/**`, any `.deb`, exes, or kits. Do not force-add them.
> - Mask every real IP except 192.168.x.x in anything you write (`x.x.x.NNN`). 127.0.0.1, ::1, and 0.0.0.0 stay as they are.
> - **If the pre-check fails, a build fails, `pkexec apt install` fails, a client or server process is running, or any check fails, STOP.** Write the exact message in the report. Do not work around it. Do not kill any process. Do not uninstall or reinstall by hand. A stop still ends with the report written and committed (step 7, item 3 and 4) and a chat reply of the commit hash and path only.
> - Stop after step 7. Write the report, commit it (no push), and reply in chat with only the commit hash and `.mscc-coord/cmd-139-report.md`.

## What this is

Stew's stew-HP test of the cmd-138 deb (1.8.0-3) found a crash and a filter gap. This order fixes both and adds one feature Stew approved on 2026-12-11.

1. **Crash.** Pressing Remote audio crashed MSCC-AV with `SIGABRT` `Assertion 'm->n_waiting > 0' failed at thread-mainloop.c:218`. Two threads were inside `PaPulseAudio_StartStreamCb` at once. The UI thread runs `StartRemoteAf` then `StartRx` (`MainViewModel.cs` about 3441) then `StartMic` (about 3450) then `LinuxMicSender.Start`. The UDP receive thread runs `RemoteAfEngine` `PacketAccepted` (`RemoteAfEngine.cs` about 24-35) then `LinuxPhonePlayer.Start`. PortAudio's Pulse back end cannot start two streams at the same time. One lock fixes it.
2. **Filters do not follow the active VFO or band.** The filters (Lo, Hi, CW) live in one set on screen, and the per-band store keeps a set per band for each VFO (`mscc-lastused.ini` for VFO A, `mscc-lastused-vfob.ini` for VFO B, both under `~/.config/MSCC/`). The band button loads the band's set (`SelectBandAsync`). Four other ways of changing the active VFO's band do not: the VFO A/B switch, A>B, B>A, A<>B, and tuning across a band edge. Tuning across a band edge also saves the old band's filters into the new band's slot, because the 500 ms save timer reads the band when it fires.
3. **Off-band slot.** Stew wants AM broadcast, shortwave, and CB to share one filter set. Any frequency from 10 kHz to 60 MHz that is outside the ham bands becomes the slot `GEN`, saved and loaded like a ham band, per VFO.

## Findings from the read-only check (2026-12-11, stew-HP; lines can shift, verify each yourself)

- `BandNameForFrequency` (`MainViewModel.cs` about 9999) returns the em dash string `"—"` for every off-band frequency. It never returns `GEN`. The only `BandText` of `"gen"` comes from the GEN button (`ApplyGenAsync` about 8416-8450).
- `SaveLastUsedForCurrentBand` (about 8000-8032) reads `BandText`; returns on `"—"` (so off-band is never saved); returns when `BandText` is `"gen"` (the GEN guard, about 8014); if `BandText` disagrees with the band of the frequency, it logs and saves under the frequency's band and sets `BandText`. It also returns when not `IsConnected`, when calibration or IQ is active, and when `_suppressLastUsedSave` is set.
- `ScheduleSaveLastUsed` (about 8035-8050) restarts one 500 ms `DispatcherTimer` (`_lastUsedSaveTimer`, field at about 128). The timer's tick calls `SaveLastUsedForCurrentBand`, which reads `BandText` **at fire time**. `ApplyFrequencyAsync` (about 7399) has already set `BandText` to the new band by then. That is the band-edge overwrite.
- `BandLastUsedStore.Save` accepts `GEN` and frequencies 10 kHz to 60 MHz. `Load("GEN")` works. Nothing calls it today.
- `SendStartupTuneOnceAsync` (about 8312-8360, the cmd-137 fix) loads the per-band filters with `BandNameForFrequency(target.FrequencyHz)` (about 8322).
- `ApplyFrequencyAsync` callers: click-to-tune, wheel, digit, Set, +step, -step, `CAT FA`, favorites (`fav ...`), `qrp-cal`, `amp-cal`, `tx-iq`, `band ...` (from `SelectBandAsync`), `fw-personality` (startup), and `gen ...` (GEN button).
- `RecallFavoriteAsync` (about 4690) sets the frequency and filters locally **before** it calls `ApplyFrequencyAsync`, so inside `ApplyFrequencyAsync` the old and new bands are equal for a favorite.
- `SelectVfoAsync` (about 7718-7748) saves the outgoing VFO (about 7738) and never loads the incoming VFO's filters.
- The Pi and Windows share this code. This order builds and installs only the stew-HP amd64 deb. The Pi kit and the Windows build are later orders.

## Step 0 -- Pre-check (read-only)

1. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit.** Run `git log -1 --format=%s`. It prints exactly `cmd-139 brief: remote audio PA lock + filters follow VFO/band (GEN slot)`. Run `git rev-parse HEAD~1`. It starts with `c067e79` (the cmd-138 report). Run `git log --oneline -3`. Newest first: the cmd-139 brief commit, `c067e79 cmd-138: report`, `dd9fd65 cmd-138: packaging scripts and launcher executable in git (mode 100755)`. `git status -sb` shows `main...origin/main [ahead 6]` and nothing behind. `git status --short` is empty. STOP if any of this differs. Do not guess a different base. Write the stop report with the exact output.
3. `.mscc-coord/cmd-138-report.md` and this brief exist.
4. Record `dpkg -l mscc mscc-av mscc-avalonia`. Expected: `mscc` 1.0.117 `ii`, `mscc-av` 1.8.0-3 `ii`, `mscc-avalonia` gone or `rc`.
5. Tools: `dotnet` (SDK 9.x), `python3`, `dpkg-deb`, `pkexec`. PowerShell: `pwsh -NoProfile -Command '1+1'` prints `2`, or else `/snap/powershell/current/opt/powershell/pwsh -NoProfile -Command '1+1'` prints `2`. STOP if neither works.
6. No `ms-sdr`, `sdrcore-recv`, `sdrcore-trans`, `MSCC.Avalonia`, or `MSCC-AV` process runs (`pgrep -a`). STOP if one does. Stew stops it.
7. Record the line counts of the four client files in step 2 and step 3 (before the edit), and `ls -la --time-style=full-iso ~/.config/MSCC ~/.config/MSCC-AV ~/.config/MSCC-Avalonia` (read only; a folder that does not exist is recorded as absent).

## Step 1 -- Baseline build (read-only)

`dotnet build source/client/MSCC.Avalonia.sln -c Release` from the repo root. Record the result and the warning count. This is the baseline for the report. STOP if it fails.

## Step 2 -- Fix A: one PortAudio lock (the Remote audio crash)

Edit `PortAudioNative.cs`, `LinuxPhonePlayer.cs`, `LinuxMicSender.cs` (all in `source/client/src/MSCC.Avalonia/RemoteAudio/`).

1. In `PortAudioNative.cs` add one `internal static readonly object Gate = new();` next to `_ref` (about line 195). Use the C# `lock (PortAudioNative.Gate)` statement everywhere below (`Monitor` is re-entrant, so nesting is safe).
2. `PortAudioNative.AddRef()` and `PortAudioNative.Release()` (about 197-222): wrap the whole body in `lock (Gate)`. `Pa_Initialize` and `Pa_Terminate` run inside it.
3. `LinuxPhonePlayer.Start` (about 61-106): hold `lock (PortAudioNative.Gate)` from `PortAudioNative.AddRef()` (about 68) through the end of `errStart()` (about 95), which includes `Pa_GetDefaultOutputDevice`, `Info`, `Pa_OpenStream`, `Pa_StartStream`, and the rollback inside `errStart` (`Pa_CloseStream` and `Release`). The `Stop()` call at the top of `Start` stays **outside** the lock. `_run = true`, the `new Thread`, `_thread.Start()`, and the `Log?.Invoke` stay **outside** the lock.
4. `LinuxMicSender.Start` (about 66-125): hold the same lock from `PortAudioNative.AddRef()` (about 75) through the end of the `Pa_StartStream` failure block (about 114). The `Stop()` call at the top, the `UdpClient` setup before `AddRef`, `_run = true`, the capture thread start, and the `Log?.Invoke` stay outside the lock.
5. The Stop pairs: in `LinuxPhonePlayer.Stop` (about 146-158) and `LinuxMicSender.Stop` (about 266-280), the `Pa_StopStream`, `Pa_CloseStream`, `_stream = IntPtr.Zero`, and `Release()` run inside `lock (PortAudioNative.Gate)`. The `_run = false` and `_thread?.Join(400)` lines stay **outside** the lock, so a join never waits while holding it. The UDP dispose in `LinuxMicSender.Stop` stays outside.
6. `LinuxPhonePlayer.ListPlayDevices` (about 39-59) and `LinuxMicSender.ListCaptureDevices` (about 44-64): hold the lock around the `AddRef` and the device enumeration loop (`Pa_GetDeviceCount`, `Info`, `DeviceName`, `HostApiName`).
7. The play and capture loops (`Pa_WriteStream`, `Pa_ReadStream`) are **not** locked.
8. Observation to put in the report, **not** to fix in this order (stability freeze): when `Start` throws between `AddRef` and `errStart` (no device, bad device, `Pa_OpenStream` failure), the reference count is not released, and `List*Devices` never releases its `AddRef`. Both leave `Pa_Terminate` uncalled, which does no harm. Do not change them.

## Step 3 -- Fix B: filters follow the active VFO and band (`MainViewModel.cs`)

Verify every line number yourself before editing. They can shift.

**3.1 Two new private members** near `SaveLastUsedForCurrentBand` (about 7998):

- `private static string FilterBandKey(long hz)`: returns `BandNameForFrequency(hz)` when that is not the em dash string. Otherwise returns `"GEN"` when `hz` is from 10_000 to 60_000_000 (the range `BandLastUsedStore.Save` accepts). Otherwise returns `""`. `BandNameForFrequency` itself stays unchanged, because power cal, the band buttons, and `BandText` depend on its em dash result.
- `private void LoadFiltersForActiveBand()`: `long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;` `string key = FilterBandKey(hz);` return when `key` is empty. `var (_, _, lo, hi, cw) = BandLastUsedStore.Load(key, forVfoB: !UseVfoA);`. If `lo >= 0 || hi >= 0 || cw >= 0`, call `ApplyFilterIndices(lo >= 0 ? lo : _lowCutIndex, hi >= 0 ? hi : _highCutIndex, cw >= 0 ? cw : _cwFilterIndex, send: CanOperate())`. This is the same rule `SelectBandAsync` uses (about 7980-7986). If nothing is stored for that key, the filters on screen stay as they are.

**3.2 `SaveLastUsedForCurrentBand` (about 8000-8032):** the band comes from the frequency only.

- Replace the `BandText`-based band choice with `string band = FilterBandKey(hz);`. Return when `band` is empty.
- **Remove the GEN guard** (about 8014, the `string.Equals(band, "gen", ...)` check and its `return`). With it, off-band filters are never saved.
- Remove the `BandText` vs frequency mismatch block (about 8018-8025), including its `BandText = freqBand` line. The save no longer writes `BandText`.
- Keep every other guard (`_suppressLastUsedSave`, calibration or IQ, `!IsConnected`, `hz <= 0`, empty mode) and the `BandLastUsedStore.Save(...)` call and its log line as they are.

**3.3 Band-edge tuning (`ApplyFrequencyAsync` about 7399-7430).** At the top, before the lines that update `_frequencyHz` or `_vfoBFrequencyHz`, record `long oldHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;` and `string oldKey = FilterBandKey(oldHz);`. After the frequency is stored and `BandText` is set, compute `string newKey = FilterBandKey(hz);`. When all of these hold, run the band change:

- `oldKey != newKey` and `oldKey` is not empty;
- `IsConnected`;
- `!_suppressLastUsedSave` and `!IsCalibrationOrIqSessionActive()`;
- `reason` does not start with `"band "` (`SelectBandAsync` saves before and loads after by itself), `"fw-personality"` (startup), `"qrp-cal"`, `"amp-cal"`, `"tx-iq"`, or `"rx-iq"`.

The band change is, in this order:
1. Stop `_lastUsedSaveTimer` (null-check it).
2. Save the **old** band's filters now, under the old band: `BandLastUsedStore.Save(oldKey, oldHz, <active VFO's mode string>, _lowCutIndex, _highCutIndex, _cwFilterIndex, forVfoB: !UseVfoA)`, using the same mode and guards as `SaveLastUsedForCurrentBand` (mode not empty). Log it with `AppendLog` in the style of the existing `SaveLastUsed:` line. Put this in a small helper so the copy/swap code in 3.5 reuses it.
3. `LoadFiltersForActiveBand()` loads the new band's set.

The existing `ScheduleSaveLastUsed()` call (about 7428) stays. After the band change, the timer saves the new band's set under the new band. The GEN button (`reason` starts with `"gen "`) goes through this band change too: pressing GEN from 40m saves 40m's filters, then loads the `GEN` slot when the preset frequency is off-band. Rotating GEN presets inside the off-band range changes nothing.

**3.4 VFO switch (`SelectVfoAsync` about 7718-7748).** After `await PushActiveVfoToRadioAsync(force: false)` (about 7744), when `!IsCalibrationOrIqSessionActive()`: stop `_lastUsedSaveTimer`, then `LoadFiltersForActiveBand()`. The outgoing save (about 7738) stays as it is. The incoming VFO always gets its own saved set for its band, even when both VFOs are on the same band. Do not copy filters from one VFO's store to the other.

**3.5 A>B, B>A, A<>B (`CopyVfoAToB` about 7518, `CopyVfoBToA` about 7545, `SwapVfos` about 7578).** Only the **active** VFO's band matters here, because the filters on screen belong to the active VFO.
- `CopyVfoAToB` changes the active VFO only when `UseVfoA` is false. `CopyVfoBToA` changes it only when `UseVfoA` is true. `SwapVfos` always changes it.
- At the top of each (after the existing "Set VFO ..." checks, before the frequency fields are assigned) record `oldHz` and `oldKey` of the active VFO, as in 3.3. After the fields are assigned, compute `newKey` for the active VFO. When `oldKey != newKey`, `IsConnected`, and no calibration or IQ session is active: stop `_lastUsedSaveTimer`, save the old band's filters with the helper from 3.3 using `oldHz` and the active VFO's mode **before** the mode text is overwritten, then `LoadFiltersForActiveBand()`. When the key is the same, the filters stay as they are.
- The mode of the active VFO is overwritten in these methods (`ModeText = VfoBModeText` and similar). The old-band save must run before that line, with the old mode.

**3.6 Favorites (`RecallFavoriteAsync` about 4690).** A favorite keeps its own stored filters (`ApplyFilterIndices` at about 4708), exactly as today. Add one thing: at the top, before `_frequencyHz = fav.FrequencyHz`, when `IsConnected` and no calibration or IQ session is active, call `SaveLastUsedForCurrentBand()` so the band being left keeps its filters (same as `SelectBandAsync` does at about 7947).

**3.7 Startup (`SendStartupTuneOnceAsync` about 8312-8360).** Change only `string band = BandNameForFrequency(target.FrequencyHz);` (about 8322) to `FilterBandKey(target.FrequencyHz)` so an off-band start frequency loads the `GEN` slot. Everything else in that method (the order: `ApplyFrequencyAsync "fw-personality"`, filters to screen, `SetModeAsync`, filters to the radio) stays exactly as cmd-137 left it. The `fw-personality` reason is excluded from 3.3, so the band change does not run there.

**3.8 GEN guards.** Run `grep -n -i 'gen' source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs` and `grep -rn '"GEN"' source/client/src --include=*.cs`. Classify every hit in the report:
- **Changed (filters):** the `"gen"` return in `SaveLastUsedForCurrentBand` (3.2); the `BandNameForFrequency` use in `SendStartupTuneOnceAsync` (3.7).
- **Left alone (not filters):** `_onGenBand` and its resets in `ApplyFrequencyAsync` and `SelectBandAsync`; `ShouldUpdateLastUsed` returning false for reason `"gen "` (it only stops the 500 ms timer for the GEN preset itself; the 3.3 band change still runs for it); the GEN button, presets, and rotation (`ApplyGenAsync`, `GenOptions*`, `SyncGenButtonForRadioModel`); `BandText = "gen"` (button highlight); the radio-model strings. Do not edit them.
- `ShouldKeepDigUOnUsbReport` (about 8085) loads the per-band mode by `BandText`. After this order, when `BandText` is `"gen"` the lookup finds the saved `GEN_MODE`. List this in the report as a behavior note. Do not change it.
- Known limit, list it in the report: the GEN preset WWV 5.000 MHz is inside the 60m range, so it uses the `60M` slot, not `GEN`. Do not special-case it.

## Step 4 -- Build and commit the code

1. `dotnet build source/client/MSCC.Avalonia.sln -c Release`. STOP on any error. Record the warning count and compare it with step 1. No new warnings in the files you edited.
2. Read your own diff once: `git diff -- <the four files>`. Check against steps 2 and 3. Confirm nothing else changed.
3. `git add -- source/client/src/MSCC.Avalonia/RemoteAudio/PortAudioNative.cs source/client/src/MSCC.Avalonia/RemoteAudio/LinuxPhonePlayer.cs source/client/src/MSCC.Avalonia/RemoteAudio/LinuxMicSender.cs source/client/src/MSCC.Avalonia/ViewModels/MainViewModel.cs`. `git diff --cached --stat` shows exactly those four files.
4. `git commit -m "cmd-139: Remote audio PortAudio lock; filters follow VFO and band; GEN off-band filter slot"`. Record the hash.

## Step 5 -- Bump the deb revision and build the amd64 deb

1. In `source/client/packaging/mscc-av/DEBIAN/control` change the line `Version: 1.8.0-3` to `Version: 1.8.0-4`. Change nothing else in the file. (cmd-138 kept -3 because it was the first MSCC-AV deb. The builder reads the version from this line.)
2. From the repo root, with the PowerShell found in step 0: `pwsh -NoProfile -File source/client/build/build-mscc-av-deb.ps1 -Arch amd64`. **`-Arch amd64` is required** (the default is arm64). Output: `testing/amd64/mscc-av_1.8.0-4_amd64.deb`. STOP if the publish fails or the file is missing.
3. Check it without installing: `dpkg-deb -f testing/amd64/mscc-av_1.8.0-4_amd64.deb Package Version Architecture Replaces Conflicts Provides` shows `mscc-av`, `1.8.0-4`, `amd64`, and the three `mscc-avalonia` lines. `dpkg-deb -c ...` shows `-rwxr-xr-x` on `usr/bin/mscc-av`, `opt/mscc-av/MSCC-AV`, and `usr/share/mscc-av/bin/mscc-av-remote-audio.sh`. `dpkg-deb -e` into `/tmp/cmd139-ctrl`: `postinst` and `postrm` are `-rwxr-xr-x`. Delete `/tmp/cmd139-ctrl` afterwards. STOP if any field or mode is wrong. Do not edit the builder.
4. Record the size and `sha256sum`.

## Step 6 -- Install and verify (the standing stew-HP rule)

`pkexec apt install -y /home/stew/Documents/GitHub/multus-mscc/testing/amd64/mscc-av_1.8.0-4_amd64.deb`

`pkexec` shows Stew a GUI password prompt. STOP if the install fails. Verify yourself (do not ask Stew to):
- `dpkg-query -W -f='${Package} ${Version} ${Status}\n' mscc mscc-av mscc-avalonia`: `mscc-av 1.8.0-4 install ok installed`; `mscc` still 1.0.117; `mscc-avalonia` absent.
- `ls -l /usr/bin/mscc-av /opt/mscc-av/MSCC-AV /usr/share/mscc-av/bin/mscc-av-remote-audio.sh`: all `-rwxr-xr-x`.
- `grep -E '^(Name|Exec|Icon)=' /usr/share/applications/mscc-av.desktop`: `Name=MSCC-AV`, `Exec=mscc-av`, `Icon=mscc-av`.
- `systemctl --global is-enabled mscc-av-remote-audio.service` prints `enabled`.
- `strings /opt/mscc-av/MSCC-AV.dll | grep -c 'MSCC-AV'` is more than 0. Do not run the binary.
- `strings ~/mscc/ms-sdr | grep MSCC-VERSION` still shows `ms-sdr 3.217`.
- No client or server process runs. The `~/.config` folders you recorded in step 0 are unchanged (`ls -la --time-style=full-iso`, read only).

## Step 7 -- Put the deb where Ubuntu packages live, commit the control bump, report

1. Move `releases/ubuntu-amd64/mscc-av_1.8.0-3_amd64.deb` into `releases/_old/`. Copy `testing/amd64/mscc-av_1.8.0-4_amd64.deb` into `releases/ubuntu-amd64/`. Check both copies have the same `sha256sum`. Leave the scratch copy in `testing/amd64/`. Do not `git add` any `.deb`. Do not edit `README.md`, `INSTALL.md`, or `CHANGELOG.md` in `releases/ubuntu-amd64/` (they name the older deb). List "Ubuntu kit docs, `kit-versions.md` package lines, and the Pi kit still name 1.8.0-3 and need the release update" as a release to-do.
2. `git add -- source/client/packaging/mscc-av/DEBIAN/control`. `git diff --cached` shows one line changed (`Version:`). `git commit -m "cmd-139: mscc-av deb revision 1.8.0-4"`. Record the hash.
3. Write `.mscc-coord/cmd-139-report.md` with:
   - the pre-check results (step 0) with the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, and which PowerShell command worked
   - the baseline build result and warning count; the final build result and warning count
   - a diff summary per file (what changed, with the final line numbers)
   - the GEN guard list from 3.8: changed, left alone, and the two notes (`GEN_MODE` lookup, WWV 5.000 MHz)
   - the observation from step 2 item 8
   - any place where the code differed from this brief and what you did (also any place where a line hint was wrong)
   - the deb name, size, `sha256`, the `dpkg-deb -f` output, the installed versions from `dpkg-query`, and every item verified in step 6
   - where the deb went and what moved to `releases/_old/`
   - the commit hashes: code commit, control commit, report commit
   - confirmation: no launch, no Connect, no radio session, no pull, no push, no `.deb` committed, `~/.config` only read, servers not rebuilt, `kit-versions.md` not edited, `Avalonia.aip` and `Avalonia.aip.bak-*` untouched
   - the release to-do (kit docs) and the follow-up to-do: the Windows publish and deploy for these fixes, and the Pi arm64 kit, are later orders
   - the Stew test checklist below, copied as written
4. `git add -- .mscc-coord/cmd-139-report.md`, `git commit -m "cmd-139: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-139-report.md`.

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
