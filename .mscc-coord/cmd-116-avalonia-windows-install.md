# cmd-116 -- Avalonia on Windows: first-run seeding, working folder C:\mscc-avalonia, deploy script, firewall script

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Shack is behind origin by 2 (Ron's R11-28-x and notes). That is known and fine: do not pull and do not stop for it.** Avalonia only: `Avalonia/` (including Avalonia's own `Avalonia/src/MSCC.Core`) plus the new scripts in `Avalonia/`. **Do not edit** `rpi/`, `Solidus/`, `installers/` (any), `linux/`, any server source, the WPF client or its Core (`mscc-ui/windows-work-tree/...`; read-only reference, you may copy code out of it into `Avalonia/`), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`.** **No new radio protocol commands.** No firmware. Never commit bin/obj/publish output, the deployed folder, scratch files, or `.mscc-coord/status/*`. Keep each file's existing line endings (`core.autocrlf=true`) and touch only the lines you change. Stew pushes.
>
> **Hardware and config safety (Shack is the radio PC).** **Do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, or `Mscc-trans.exe`. Do not click Connect and do not connect to stew-HP. Do not open any audio device or COM port. Do not launch `MSCC.Avalonia.exe` from `C:\mscc-avalonia`.** **Never run `Initialize.bat`** (it checks `MSCC_INIT_COMPLETE.flag`, WPF writes `MSCC_SEED_COMPLETE.flag`, so on Shack it would wipe Stew's settings). **Do not read or write anything in `%LocalAppData%\MSCC-NET9` or `%LocalAppData%\MSCC-Avalonia`.** Seeding tests run against a temp folder only. **Never touch `C:\mscc-net9`** (no read, no write, no delete). `C:\mscc-avalonia` is a copy and is the only folder the deploy script may change. **Do not run `Add-MsccFirewall.ps1`** and do not run anything elevated; Stew runs it.
>
> **Stop and report (do not work around):** a package will not restore; OneDrive locks `bin`/`obj` (report it, do not move the repo); a process is running from `C:\mscc-avalonia` (name it; never kill it); the self-contained publish fails; the Linux-path build in section 5 fails; the seeder test shows any existing file being changed; the work needs a server change or a new protocol command.
>
> **Time box.** One implementation pass, one verification pass (two builds, the temp-folder seeder test, the deploy dry run, the real deploy). No test projects or scratch files in the repo.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack at `9fd84cda` (contains cmd-115 Build `836a704b`; behind origin 2, ahead 0). Follows cmd-115. Run scripts with `powershell -ExecutionPolicy Bypass -File ...` (plain `.\script.ps1` is blocked on this PC).

## Why

Stew wants every Avalonia change pushed to a working folder on Shack, as with WPF, and an exe he can copy to his two other Windows PCs. `C:\mscc-avalonia` is a copy of `C:\mscc-net9` (servers, `init-files`, `factory`, firmware, utilities) that Stew made for this. Two gaps: (1) Avalonia never seeds `%LocalAppData%\MSCC-NET9` (a fresh PC says "run the WPF MSCC once"), (2) nothing publishes Avalonia into that folder. Stage 2 (a zip for the other PCs, tested on a clean PC) is cmd-117, not this cmd.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Seeding rules | Match WPF `ConfigBootstrap.SeedMissingConfigFiles` exactly (read `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/ConfigBootstrap.cs`): copy every file under the install `init-files` that is missing in the config folder, **never overwrite**; skip `MSCC_INIT_COMPLETE.flag`; skip the four radio cal files `iq.ini`, `recv-iq.ini`, `freq_cal.ini`, `power_cal.ini` (ms-sdr seeds those itself from `factory\<line>`); write `MSCC_SEED_COMPLETE.flag` only when absent (same name as WPF, so a PC seeded by WPF is a no-op). |
| Loopback rewrite | WPF rewrites `MSCC_IP` and `PROFICIO_DLL_IP` to `127.0.0.1` in `mscc.ini`, `Multus_mscc.ini`, `mscc-rpi.ini` on **every** launch, existing files included. **Avalonia does it only for files it seeded in this run.** It never rewrites an existing file. |
| Where it runs | New `Services/WindowsConfigSeeder.cs`, called once from `App.OnFrameworkInitializationCompleted` before `new MainViewModel()`, guarded by `OperatingSystem.IsWindows()` so Linux is untouched. Config folder = `WindowsAudioConfig.ConfigDirectory` (it already honors `MSCC_HOST_CONFIG_DIR`). The seeder takes both folders as parameters so the test can use temp folders. |
| init-files source | `<folder of MSCC.Avalonia.exe>\init-files` first, then `C:\mscc-net9\init-files`. Same order wherever Avalonia's `MSCC.Core` `ConnectionSettings` has the hard-coded `C:\mscc-net9\init-files` path. |
| Failure handling | Source folder missing: one warning line, **no dialog, no lockout**. It joins the existing setup warnings in `WindowsHostSettingsViewModel.EvaluateLocalSetup`. Replace its text "run the WPF MSCC once" with "init-files not found beside MSCC.Avalonia.exe or in C:\mscc-net9". Every seeded file is logged by name through the existing monitor log (buffer the lines until the log exists if the seeder runs first). Any exception is caught, logged, and never stops startup. |
| Server folder | `WindowsServerFolder.Resolve()` already looks beside the exe first, then `C:\mscc-net9`. **No logic change.** Only update the two user messages that say "beside MSCC.Avalonia.exe or in C:\mscc-net9" to "beside MSCC.Avalonia.exe (for example C:\mscc-avalonia) or in C:\mscc-net9". |
| No-pdb publish | In `publish-for-windows.ps1` add `-p:DebugType=none -p:DebugSymbols=false` to the self-contained (`win-x64-sc`) publish. `libSkiaSharp.pdb` and `libHarfBuzzSharp.pdb` come from NuGet and ignore that setting (about 105 MB), so the deploy script also skips every `*.pdb`. |
| Deploy script | New `Avalonia/deploy-to-working-folder.ps1` (separate from publish, so the standing end step is two commands). |
| Firewall | New `Avalonia/Add-MsccFirewall.ps1`. Rules are per program path; `C:\mscc-avalonia\*.exe` has none. Written now, run by Stew as admin. |

## Do this

### 1. Seeder (`Services/WindowsConfigSeeder.cs` + `App.axaml.cs`)

- Implement the decisions above. Return a small result (`Seeded` file names, `SourceMissing`, `Error`). Log each seeded file as `Seeded <name> from <init-files folder>`.
- Locate the install folder with `AppContext.BaseDirectory`, not the current directory.
- Replace the "run the WPF MSCC once" warning text and the two server-folder messages (see Decisions). Do not change any other text or layout.

### 2. Publish script (`publish-for-windows.ps1`)

Only the no-pdb flags on the `win-x64-sc` publish and one extra line at the end: `Next: powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1`.

### 3. Deploy script (`deploy-to-working-folder.ps1`)

Parameters: `-Target` (default `C:\mscc-avalonia`), `-Source` (default `publish\win-x64-sc` beside the script), `-DryRun`, `-NoShortcut`. In this order:

1. **Guards (throw with a plain message):** Target full path equals or is under `C:\mscc-net9` (any case) -> refuse. Target missing, or lacking `Mscc-trans.exe`, `mscc-recv.exe` or `ms-sdr-MKII.exe` -> refuse (never create a server-less folder). Source lacking `MSCC.Avalonia.exe` -> refuse. Source `MSCC.Avalonia.dll` older than the newest `*.cs`, `*.axaml` or `*.csproj` under `Avalonia\src` (skip obj, bin) -> refuse with "publish is stale: run publish-for-windows.ps1" (a stale publish already cost one live test). Any process whose path is under Target (`MSCC.Avalonia`, the three servers, `MSCC-Remote`) -> refuse and name it; never kill.
2. **One-time cleanup, idempotent, Target root only, log each removal, skip what is already gone:**
   - `MSCC.Wpf.exe`, `MSCC.Wpf.dll`, `MSCC.Wpf.deps.json`, `MSCC.Wpf.runtimeconfig.json`
   - `NAudio.dll`, `NAudio.Asio.dll`, `NAudio.Midi.dll`, `NAudio.Wasapi.dll`, `NAudio.WinForms.dll` (keep `NAudio.Core.dll` and `NAudio.WinMM.dll`)
   - the `runtimes\` folder, **only if Source has no `runtimes\`** (verify: the current `win-x64-sc` publish has none and ships `System.IO.Ports.dll` in the root)
   - `MsccRemotePhones.*` (exe, dll, deps.json, runtimeconfig.json, pdb)
   - `Uninstall.exe`, `Uninstall.ini` (they belong to the net9 installer and point at `C:\mscc-net9`)
   - every `*.pdb` in the root, every `*-backup.exe`
   - `utilities\vcredist_x64.exe`, `utilities\vc_redist.x64.exe` (keep the x86 ones: the servers are x86 and need them)
   - **Never delete:** `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, `libusb-1.0.dll`, `pthreadVC2.dll`, `portaudio_x86.dll`, `Start-MsccServers.bat`, `runhidden.vbs`, `Start-MsccServers-README.txt`, `Install-MsccServers-AtBoot.bat`, `Initialize.bat`, `EXTERNAL-KEYER-LOCAL-REMOTE.md`, `init-files\`, `factory\`, the three firmware folders, the rest of `utilities\`, `MSCC-Remote.*` (except its pdb), `mscc-remote.ico`, `mscc-init.exe`, `power.ini`, `power_cal-restore-NEW-HP.ini`. If Source contains a file with any of those names, refuse.
3. **Copy** Source to Target, overwrite, **skipping every `*.pdb`**. Never delete anything else. Also copy `Add-MsccFirewall.ps1` (beside the script) into Target.
4. **Shortcut** (unless `-NoShortcut`): create or update `MSCC Avalonia.lnk` on the user's Desktop (`[Environment]::GetFolderPath('Desktop')`, may be under OneDrive) -> `Target\MSCC.Avalonia.exe`, working directory Target.
5. Print: files copied, files removed, bytes freed, Target size, and the deployed exe's file version and timestamp.

`-DryRun` does steps 1 to 5 without writing, deleting or creating anything, and prints what it would do.

### 4. Firewall script (`Add-MsccFirewall.ps1`)

- Parameters: `-Folder` (default: the folder the script is in, so it works after the folder is unzipped on another PC), `-Profile` (default `Private,Domain`; a network marked Public needs `-Profile Any`), `-Remove`.
- Refuse with a plain message if not running as Administrator (do not self-elevate).
- Inbound Allow rule per program, `Protocol Any`: `MSCC.Avalonia.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`, each named `MSCC-Avalonia <exe> (<folder>)`. Idempotent: remove any rule of that name first, then add. `-Remove` deletes only those names. Never touch any other rule. Print what it did.

### 5. Verify (no servers, no devices, no COM ports, no launch of the deployed exe)

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings from your edits.
- **Linux-path build:** `dotnet build Avalonia/src/MSCC.Avalonia/MSCC.Avalonia.csproj -c Release -p:MsccWindowsAudio=false`: 0 errors. The seeder is guarded by `OperatingSystem.IsWindows()`.
- **Seeder test (throwaway harness in `%TEMP%`, deleted afterward, not in the repo):** source = a temp copy of `mscc-ui/installer/windows/payload/init-files`. (a) Empty config folder: everything seeds except the four cal files and `MSCC_INIT_COMPLETE.flag`; `MSCC_SEED_COMPLETE.flag` is written; `mscc.ini` has `MSCC_IP=127.0.0.1`. (b) Run again: 0 copied. (c) Pre-existing `mscc.ini` containing `MSCC_IP=Ron-PC;` and an edited `operator-speaker.ini`: both byte-identical after the run. (d) Source folder missing: no exception, `SourceMissing` is true.
- **Deploy dry run:** `powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1 -DryRun`. Compare the removal list line by line with the section 3 list. Paste it in the report. If anything outside that list or on the never-delete list would go, stop and report.
- **Guards:** run once with `-Target C:\mscc-net9 -DryRun` and confirm it refuses before reading anything there. Run `Add-MsccFirewall.ps1` only far enough to prove the non-admin refusal (it must exit before changing any rule).

### 6. Commit

Commit only, no push. `git add` the specific paths you changed or added. Message: `Avalonia: first-run seeding, deploy-to-working-folder and firewall scripts`. Check `git status` first: nothing from `publish\`, `bin\`, `obj\`, or `.mscc-coord\status\` is staged.

### 7. Final step (every Windows Avalonia brief from now on ends this way)

From `Avalonia\` in PowerShell, after the commit:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

This republishes from the committed code and updates `C:\mscc-avalonia`, so the working folder matches the commit. Confirm the deployed `MSCC.Avalonia.exe` timestamp is new. Do not launch it.

## Report back to Stew

Commit hash; files changed and added; both build results; the seeder test results (a) to (d); the dry-run removal list and the guard results; the deploy summary (files copied, removed, bytes freed, exe version and timestamp); whether `runtimes\` was removed and why that was safe; confirmation that nothing was started, connected, opened or launched, that `C:\mscc-net9`, `%LocalAppData%` and `Initialize.bat` were untouched, and that the firewall script was not run.

## Later (not in this cmd)

cmd-117: zip of `C:\mscc-avalonia` for the other PCs, a README-FIRST with prerequisites (VB-CABLE, the virtual COM pair, the x86 VC++ redists in `utilities\`, the firewall script), and the seeding test on a clean user or another PC. An Inno Setup installer later if wanted.

## Stew's check (printable; Shack)

First run `Add-MsccFirewall.ps1` yourself: right-click PowerShell, Run as administrator, `cd C:\mscc-avalonia`, then `powershell -ExecutionPolicy Bypass -File .\Add-MsccFirewall.ps1`. (Build put a copy there.)

- [ ] `C:\mscc-avalonia` has `MSCC.Avalonia.exe` with today's timestamp, and no `MSCC.Wpf.*`, `Uninstall.*`, `*.pdb`, `*-backup.exe`, or `runtimes\`. The servers, `init-files`, `factory`, firmware, `utilities`, `MSCC-Remote.*`, `mscc-init.exe` are all still there.
- [ ] `C:\mscc-net9` is unchanged (WPF still starts from the old shortcut).
- [ ] Launch `C:\mscc-avalonia\MSCC.Avalonia.exe` (or the new Desktop shortcut). It opens and looks as before.
- [ ] Seeding is a no-op here: your `%LocalAppData%\MSCC-NET9` files are unchanged (spot check `mscc.ini`, `operator-speaker.ini`), and there is no "Seeded ..." line in the log.
- [ ] Settings shows no "run the WPF MSCC once" warning.
- [ ] Host 127.0.0.1, Launch Servers on, Connect: the three servers start from `C:\mscc-avalonia` (Task Manager, Details, Open file location). The radio works as it did.
- [ ] Windows Firewall does not prompt for the servers or the client (rules exist). If it prompts, allow on Private and tell Ron.
- [ ] Disconnect and close: no server processes left running.
- [ ] Host = stew-HP, Launch Servers off, Connect: works. Remote audio (phones, mic, digital) works as in cmd-115.
- [ ] Rerun the final step later: the deploy refuses while MSCC.Avalonia or a server is running from `C:\mscc-avalonia`, and works after you close them.
- [ ] Not tested here (cmd-117): seeding on a clean user or the other Windows PCs.