# cmd-118 -- Avalonia on Windows uses only its own folders: settings in %LocalAppData%\MSCC-Avalonia, servers in C:\mscc-avalonia

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/` (including Avalonia's own `Avalonia/src/MSCC.Core`) plus the new files under `Avalonia/`. **Do not edit** `mscc-ui/Release/windows-wpf/`, the WPF client or its tree (`mscc-ui/windows-work-tree/mscc-mscc/...`; read-only: you may copy files out of it), `mscc-ui/installer/`, the server sources, `mscc-init`, `rpi/`, `Solidus/`, `installers/` (any), `linux/`, or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`.** **No new protocol commands.** The Linux behavior of every Avalonia file stays identical (guard each Windows change with `OperatingSystem.IsWindows()`). Never commit publish output, bin/obj, pdb, scratch files, or `.mscc-coord/status/*`. Keep each file's existing line endings (`core.autocrlf=true`) and touch only the lines you change. Stew pushes.
>
> **Hardware and config safety (Shack is the radio PC).** **Do not start any server exe, do not click Connect, do not launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, do not open any COM port or audio device.** **Never run `Initialize.bat`. Never run `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write, not even `-WhatIf` against them). Every test of the seeder and of `Import-FromMsccNet9.ps1` uses folders you create under `%TEMP%\mscc-118-test\`. The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script in section 6. **Stew must run `Import-FromMsccNet9.ps1` before the first launch after this cmd** (section 7), or the seeder fills the new folder with generic defaults first.
>
> **Stop and report (do not work around):** a package will not restore; OneDrive locks `bin`/`obj` (report it, do not move the repo); a process is running from `C:\mscc-avalonia` (name it; never kill it); the deploy script refuses a guard (stale publish, old servers); a build fails for a reason outside the files named here; the work needs a server change.
>
> **Time box.** One implementation pass, one verification pass (two builds, the temp-folder seeder and import tests, the deploy dry run), then the final step. No test projects or scratch files in the repo.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack on top of cmd-117 Build `48e89060`. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so. Follows cmd-117. Run scripts with `powershell -ExecutionPolicy Bypass -File ...`.

## Why

Stew's decision (2026-11-29): Windows Avalonia is fully standalone from WPF. A fresh Avalonia PC creates only Avalonia folders, and nothing reads `%LocalAppData%\MSCC-NET9` or `C:\mscc-net9`. cmd-117 built servers that keep their settings in `%LocalAppData%\MSCC-Avalonia\server` (`mscc-ui/Release/windows-avalonia/`). This cmd makes the Avalonia side match, carries Stew's calibration over once (copy, never move), and deploys the new servers into `C:\mscc-avalonia`.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Folders | Settings and cal: `%LocalAppData%\MSCC-Avalonia\server` (the folder the servers read). Avalonia's own files stay in `%LocalAppData%\MSCC-Avalonia\` (`mscc-avalonia.ini`, `skins\`, `logs\`, `host\`). The Windows favorites and last-used inis move from `%LocalAppData%\MSCC\` to `%LocalAppData%\MSCC-Avalonia\` (same file names). Linux paths do not change. |
| Test override | `MSCC_HOST_CONFIG_DIR` stays as the test-only override in the audio and COM writers (cmd-116 save test uses it). Default changes only. |
| Seeding | `WindowsConfigSeeder` seeds `%LocalAppData%\MSCC-Avalonia\server` **only from `<exe folder>\init-files`**. Same rules as now (copy if missing, never overwrite, skip the four cal inis and `MSCC_INIT_COMPLETE.flag`, loopback rewrite only on files it seeded). Own flag: `MSCC_AVALONIA_SEED_COMPLETE.flag` (never `MSCC_SEED_COMPLETE.flag`, which is WPF's). |
| Fallbacks | Drop every `C:\mscc-net9` and `MSCC-NET9` reference in Avalonia code, messages and UI text (list in section 1). No code path reads either. |
| Wording | The setup warning says "init-files not found beside MSCC.Avalonia.exe" only when the source folder is missing. When `mscc.ini` is missing but the source exists, it says "mscc.ini missing (seeding failed; see the log)". |
| Windows launch scripts | **Keep Avalonia-own copies** of `Start-MsccServers.bat`, `runhidden.vbs`, `Install-MsccServers-AtBoot.bat` and a short README, in new `Avalonia/windows-host/`. Why: Avalonia's Launch Servers only works while the GUI is open; a Windows radio PC serving remote clients needs a headless start (logon task), and `legacy` / `mkii` in the bat is the only way to set PROFICIO-MKII on Windows (the client never writes the host's `mscc.ini`). Only the settings folder text and path change. The `Install-...-AtBoot.bat` has no MSCC-NET9 or WPF text and is copied as is. |
| Removed from the working folder | Verified WPF-only or net9-bound, so removed by the deploy script: `MSCC-Remote.*` and `mscc-remote.ico` (WinForms manager from the WPF solution; `ServerManager.cs` hard-codes MSCC-NET9), `mscc-init.exe` (still on MSCC-NET9, not rebuilt), `Initialize.bat` (MSCC-NET9, WPF flag logic), `MsccRemotePhones.*` (already), `EXTERNAL-KEYER-LOCAL-REMOTE.md` (WPF text), the old `Start-MsccServers-README.txt` (replaced). **Kept:** `power.ini`, `power_cal-restore-NEW-HP.ini` (Stew's loose files). |
| Servers in the working folder | The deploy script copies the three exes and three DLLs from `mscc-ui/Release/windows-avalonia/` into the root of `C:\mscc-avalonia`, but **refuses** any exe that lacks the text `MSCC-Avalonia/server` or contains `MSCC-NET9` (so the old servers can never be deployed by mistake). |
| Migration | New `Avalonia/Import-FromMsccNet9.ps1`, run by Stew only. Copy only, never move, never overwrite. |

## Do this

### 1. Avalonia code (`Avalonia/src/`)

- `MSCC.Avalonia/Services/WindowsAudioConfig.cs:23-34` and `WindowsCommPortConfig.cs:21-32`: default folder `%LocalAppData%\MSCC-Avalonia\server`. Update the doc comments.
- `MSCC.Avalonia/Services/WindowsConfigSeeder.cs`: source = `<AppContext.BaseDirectory>\init-files` only; remove the `C:\mscc-net9` branch and message; new flag name; keep the temp-dir-friendly `Seed(source, config)` signature. `MSCC.Avalonia/ViewModels/WindowsHostSettingsViewModel.cs:158-161`: the two-case wording from Decisions. Its `FailedStatus` text (line 26) names `%LocalAppData%\MSCC-Avalonia\server`.
- `MSCC.Avalonia/Services/WindowsServerFolder.cs`: look beside the exe only; remove `InstalledFolder`. `MSCC.Avalonia/ViewModels/MainViewModel.cs:1968`: message "were not found beside MSCC.Avalonia.exe".
- `MSCC.Avalonia/Views/MainWindow.axaml:1752`: "Writes the files the servers read in %LocalAppData%\MSCC-Avalonia\server. Disconnect, then Connect to apply."
- `MSCC.Avalonia/Services/FavoritesStore.cs:23` and `BandLastUsedStore.cs:30`: the Windows root folder `MSCC` becomes `MSCC-Avalonia` (Linux unchanged); fix the Windows path in their doc comments (`FavoritesStore.cs:8`, `BandLastUsedStore.cs:8`). `MSCC.Core/Protocol/Opcodes.cs:145` has a `mscc-net9` hit: if it is a comment, reword it; if it is a protocol string, leave it and report it.
- `MSCC.Avalonia/Services/ClientSettingsStore.cs`: on Windows do not seed from `%LocalAppData%\MSCC\mscc-avalonia.ini` (the `SharedStorePath` seed, lines 242-265). Linux unchanged.
- `MSCC.Avalonia/Services/RemotePhonesLauncher.cs`: only two `StopAll()` calls use it (`MainViewModel.cs:3196` and `9693`) and it points at `C:\mscc-net9`. Delete the class and both calls after a grep shows nothing else uses it.
- `MSCC.Core/Services/ConnectionSettings.cs`: nothing in Avalonia uses it. Delete the file after a grep and a build prove that; otherwise point it at `MSCC-Avalonia`. `MSCC.Core/Logging/DebugMonitor.cs:8-9,37-38`: default log folder `MSCC-Avalonia\logs`, comment fixed. `MSCC.Core/Services/UdpRadioService.cs:1529,1549`: comments only, remove the `mscc-net9` wording.
- Finish with `rg -i "mscc-net9|MSCC_SEED|C:\\\\mscc" Avalonia/src`: no hits in code, strings or comments (a hit in a file you may not edit is reported, not edited).

### 2. Windows launch scripts (`Avalonia/windows-host/`, new)

Copy from `mscc-ui/installer/windows/payload/` (`Start-MsccServers.bat`, `runhidden.vbs`, `Install-MsccServers-AtBoot.bat`) and `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/deploy/Start-MsccServers-README.txt`. In `Start-MsccServers.bat` change only: the `MSCC-NET9` text and paths at lines 6, 23, 40, 283, 285 to `MSCC-Avalonia\server` (the `mkdir` at 283 creates the chain). Rewrite the README short and ASCII (what the three scripts do, the `legacy` / `mkii` commands, settings folder, no MSCC-Remote, no WPF). Keep CRLF and ASCII in the bat and vbs.

### 3. `Avalonia/Import-FromMsccNet9.ps1` (new)

`[CmdletBinding(SupportsShouldProcess)]`, parameters `-Source` (default `%LocalAppData%\MSCC-NET9`), `-Dest` (default `%LocalAppData%\MSCC-Avalonia\server`), `-LegacyAvaloniaDir` (default `%LocalAppData%\MSCC`), `-DestAvaloniaDir` (default `%LocalAppData%\MSCC-Avalonia`), `-ReplaceSeededDefaults` (off by default).
- Refuse if any `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`, `MSCC.Avalonia` or `MSCC.Wpf` process is running.
- **Copy list (from `-Source` to `-Dest`):** `amp-cal-status.ini`, `amplifier.ini`, `amplifier_cal.ini`, `comm-port.ini`, `cw.ini`, `digital-microphone.ini`, `digital-speaker.ini`, `freq_cal.ini`, `i2c.ini`, `iq.ini`, `Last_used.ini`, `log_file_dir.ini`, `mfc_controller.ini`, `mscc-rpi.ini`, `mscc.ini`, `Multus_mscc.ini`, `operator-microphone.ini`, `operator-speaker.ini`, `power.ini`, `power_cal.ini`, `recv-iq.ini`, `sdrcore_recv.ini`, `startup.ini`, `user_controls.ini`, `remote-phones.ini`, `remote-mic.ini` (any that exist), and the whole `cal\` folder.
- **Never copied:** `logs\`, `MSCC_Client.ini`, `MSCC_LastUsed*.ini`, `client-settings.ini`, `MSCC_SEED_COMPLETE.flag`, `MSCC_INIT_COMPLETE.flag`, anything not on the list.
- Also copy `mscc-favorites.ini`, `mscc-lastused.ini` and `mscc-lastused-vfob.ini` from `-LegacyAvaloniaDir` to `-DestAvaloniaDir` (exact names: `mscc-favorites.ini`, `mscc-lastused.ini`, `mscc-lastused-vfob.ini`).
- **Never overwrite.** A destination file that exists is skipped and reported. **Exception, only with `-ReplaceSeededDefaults`:** a destination file byte-identical to the same-named file in `<script folder>\init-files` (a seeded default) is replaced. Never touches `-Source`. `-WhatIf` prints every action and writes nothing. Print a summary: copied, skipped (exists), missing in source, replaced.

### 4. Deploy script (`deploy-to-working-folder.ps1`)

Keep every cmd-116 guard and behavior, plus:
- New parameter `-ServerSource` (default `<repo>\mscc-ui\Release\windows-avalonia`). Before any change, each of the six files must exist there, and each of the three exes must contain `MSCC-Avalonia/server` and no `MSCC-NET9` (byte search); otherwise refuse with a plain message.
- Add to the cleanup list (Target root, logged, idempotent): `MSCC-Remote.exe`, `.dll`, `.deps.json`, `.runtimeconfig.json`, `.pdb`; `mscc-remote.ico`; `mscc-init.exe`; `Initialize.bat`; `EXTERNAL-KEYER-LOCAL-REMOTE.md`. Remove those names (and the now-refreshed ones) from the never-delete and protected lists. Keep `power.ini` and `power_cal-restore-NEW-HP.ini`, `init-files\`, `factory\`, the three firmware folders and `utilities\` protected.
- Copy the six server files from `-ServerSource` into the Target root (overwrite). Copy `Avalonia\windows-host\*` (the four files) and `Import-FromMsccNet9.ps1` and `Add-MsccFirewall.ps1` into the Target root.
- `-DryRun` covers all of it. The summary adds the server exe versions (file version) and the host scripts copied.

### 5. Verify (temp folders only; no exe is run)

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings from your edits. **Linux-path build:** `dotnet build Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj -c Release -p:MsccWindowsAudio=false`: 0 errors.
- **Seeder** (harness in `%TEMP%\mscc-118-test\`, deleted afterward): a temp copy of `mscc-ui/installer/windows/payload/init-files` as source. (a) Empty config: everything seeds except the four cal inis and `MSCC_INIT_COMPLETE.flag`; `MSCC_AVALONIA_SEED_COMPLETE.flag` is written; `mscc.ini` has `MSCC_IP=127.0.0.1`; no `MSCC_SEED_COMPLETE.flag`. (b) Run again: 0 copied. (c) Pre-existing `mscc.ini` with `MSCC_IP=Ron-PC;` and an edited `operator-speaker.ini`: byte-identical after. (d) Source missing: no exception, `SourceMissing` true; the warning text is the "not found" one. (e) Source present, `mscc.ini` absent after a failed seed: the "seeding failed" wording.
- **Import script** (fake `-Source`, `-Dest`, `-LegacyAvaloniaDir`, `-DestAvaloniaDir` under `%TEMP%\mscc-118-test\`): `-WhatIf` writes nothing; a real run copies the listed files and `cal\` and skips `logs\`, `MSCC_Client.ini`, `MSCC_LastUsed*.ini`, `client-settings.ini`; a second run copies 0; an existing destination file is not changed; with `-ReplaceSeededDefaults` only a file identical to its `init-files` template is replaced; it refuses while a listed process is running (test the check with a harmless stand-in only if you can do it without starting any MSCC exe; otherwise state it was read, not run).
- **Deploy dry run:** `powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1 -DryRun`. Paste the removal and copy lists in the report and compare with section 4. Run once with `-ServerSource ..\mscc-ui\Release\windows-wpf -DryRun`: it must refuse (old servers).

### 6. Commit, then the standing final step

Commit only, no push. `git add` the specific paths (code, `Avalonia/windows-host/`, the two scripts, the deploy script change; check `git status` first). Message: `Avalonia: own folders only (MSCC-Avalonia\server), seeding, Import-FromMsccNet9, host scripts, deploy of new servers`. Then, from `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

Confirm in the report: the deployed `MSCC.Avalonia.exe` timestamp is new, the three server exes in `C:\mscc-avalonia` are the cmd-117 builds (versions 3.215 / 3.156 / 3.160), the removed items are gone, the host scripts are present. **Do not launch anything.**

## Report back to Stew

Commit hash; files changed, added and deleted; both build results; the seeder and import test results; the dry-run lists and the refusal test; the deploy summary (copied, removed, exe versions, timestamps); the final `rg` result; confirmation that nothing was started, connected, opened or launched and that `C:\mscc-net9` and every `%LocalAppData%` folder were untouched.

## Later (not in this cmd)

cmd-119: Actual Installer project for Avalonia (`mscc-ui/installer/windows-avalonia/`, output `installers\windows\`), a fresh-PC test of seeding on another computer, VB-CABLE and virtual COM pair notes, and Ron's release process for a second Windows installer.

## Stew's check (printable; Shack; order matters)

- [ ] Close everything: MSCC.Avalonia, WPF (MSCC.Wpf), and any ms-sdr / mscc-recv / Mscc-trans in Task Manager.
- [ ] PowerShell: `cd C:\mscc-avalonia`, then `powershell -ExecutionPolicy Bypass -File .\Import-FromMsccNet9.ps1 -WhatIf`. Read the list: your inis and the `cal\` files are copied, nothing is overwritten.
- [ ] Run it again without `-WhatIf`. Run it **before** the first launch.
- [ ] `%LocalAppData%\MSCC-Avalonia\server` now holds your files. Spot check `iq.ini`, `freq_cal.ini`, `power_cal.ini` against the same files in `%LocalAppData%\MSCC-NET9`: same content.
- [ ] If you launched Avalonia before the import by mistake: run the import again with `-ReplaceSeededDefaults`.
- [ ] Launch from the **MSCC Avalonia** desktop icon. It opens. Settings shows your COM port and audio devices, and no "init-files not found" warning.
- [ ] Host 127.0.0.1, Launch Servers on, Connect. In Task Manager, Details, Open file location: all three servers are in `C:\mscc-avalonia`. Their versions are 3.215, 3.156, 3.160.
- [ ] Calibration is intact: a known signal reads the right frequency, and the IQ image rejection is as before.
- [ ] Settings, Audio: change a device, Apply, Disconnect, Connect: the choice sticks, and the file changed is in `MSCC-Avalonia\server`, not `MSCC-NET9`.
- [ ] Disconnect and close: no server processes left.
- [ ] Host = stew-HP, Launch Servers off, Connect: works. Remote audio (phones, mic, digital) works as in cmd-115.
- [ ] No `%LocalAppData%\MSCC` or `MSCC-NET9` file changed while you ran Avalonia (check the modified times).
- [ ] WPF still works from `C:\mscc-net9` (old servers, its own settings). Run only one of WPF or Avalonia at a time: both use the same UDP ports.
- [ ] Not tested here (cmd-119): a fresh PC creating only the Avalonia folders.