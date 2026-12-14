# cmd-118b -- servers create their logs folder (fixes "Log file open failed", servers exit)

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Allowed: the three Windows server trees, `mscc-ui/Release/windows-avalonia/`, and under `Avalonia/` only `src/MSCC.Avalonia/Services/WindowsConfigSeeder.cs` and `Import-FromMsccNet9.ps1` (and `deploy-to-working-folder.ps1` only if section 6 finds a real gap). **Do not edit** `mscc-ui/Release/windows-wpf/`, the WPF client, `mscc-init`, `rpi/`, `Solidus/`, `installers/` (any), `linux/`, `mscc-ui/installer/`, the Linux/Pi servers. No new protocol commands.
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`, and it overwrites the three server exes.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write; tests use `%TEMP%\mscc-118b-test\` only). The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script in section 7. Never commit publish output, bin/obj, pdb, tlog (`.tlog/.recipe/.iobj/.ipdb`), a `factory\` copy, scratch, or `.mscc-coord/status/*`. `git add` specific paths only.
>
> **Stop and report (do not work around):** MSBuild fails for a reason outside the files here; a process is running from `C:\mscc-avalonia` (name it; never kill it); the deploy refuses a guard.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. On top of cmd-118 Build `1c4912d0`. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so.

## Why (live-test bug, 2026-11-29)

First launch from `C:\mscc-avalonia` with Launch Servers: **mscc-recv and Mscc-trans show "Log file open failed. SDRcore-recv/trans is terminating" and exit; ms-sdr dies silently too.** Cause: `log_file_dir.ini` says `LOGFILE_DIRECTORY=/logs;`, so each server opens `<config dir>\logs\<name>.log` with `fopen(..., "w")`. The config dir is `%LocalAppData%\MSCC-Avalonia\server` (created by `Ensure_config_dir()` in cmd-117), but **`logs\` does not exist**: the import skips `logs\` on purpose, the seeder never made it, and the old `MSCC-NET9` setup got it from `Initialize.bat`/`mscc-init`. `fopen` does not create folders, so `Open_log_file()` returns 0.

All three servers have the same failure:
- `SDRcore-recv/sources/print-utils.c` `Open_log_file()` (line 38): `fopen(file_name, "w")` at line 71, returns 0 on failure; callers (`main.c:499`, `sdrcore-recv.c:306`) show the message box and `exit(1)`.
- `SDRcore-trans/sources/print-utils.c` `Open_log_file()` (line 18): `fopen` at line 51, same; callers `main.c:503`, `sdrcore-trans.c:353`.
- `ms-sdr-MKII/source/main.c` `Open_log_file()` (line 332): `fopen(G_log_file_name, "w")` at line 357, returns 0; caller `main.c:1186` runs `Stop_all(0, STOP_LOGFILE_FAILED)`, and `main-controller.c:324` then does `fprintf(G_fp_logfile, ...)` on the NULL file pointer, so ms-sdr most likely **crashes** (access violation) with no message box. Do not change that code; the fix removes the trigger. `Reset_Logfile()` (midnight, `main.c:419`; trans/recv `print-utils.c:75` for trans) calls `Open_log_file()` again, so the fix inside `Open_log_file()` covers the midnight reopen too.
- The commented-out older `Open_log_file()` at `main.c:368-405` and `ms-sdr-MKII/source/main - Copy.c` are dead (not in the vcxproj). Do not edit them.

**The manual workaround** (Stew creates `%LocalAppData%\MSCC-Avalonia\server\logs`) is **consistent with this fix**: it is the exact folder the servers will create; the fix tolerates an existing folder, so nothing breaks if Stew already made it, and he can skip it once the new servers are deployed.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Where | Inside each server's `Open_log_file()`, after the full log file name is built and **before** the `fopen`. Not in `My_getenv()` (the log folder is configurable through `log_file_dir.ini`, so it is created from the resolved path). |
| How | A small `static void Ensure_log_dir(const char *file_name)` in each of the three files: copy the name, cut at the last `/` or `\`, then `CreateDirectoryA` each component from the third character on (skips `C:\`), then the full directory. Ignore every error (`ERROR_ALREADY_EXISTS` and the rest); `fopen` still decides success. Skip when the name is empty (no `log_file_dir.ini`; unchanged behavior). The name mixes `\` and `/` (`...\Local/MSCC-Avalonia/server/logs/x.log`); `CreateDirectoryA` accepts both. |
| Versions | recv `VERSION_MINOR` 156 to **157**, trans 160 to **161**, by hand, with a date comment in the existing style (`/* 3.157 (2026-11-29): servers create the logs folder before opening the log file */`). ms-sdr: the prebuild bumps `version.h` itself (3.215 to 3.216); commit it. |
| Belt and braces | `WindowsConfigSeeder` creates `<config>\logs` and `Import-FromMsccNet9.ps1` creates `<Dest>\logs` (both tolerate an existing folder). |
| Output | `mscc-ui/Release/windows-avalonia/` with the cmd-117 MSBuild flags (vcxproj files **not edited**; `/p:OutDir`, `/p:IntDir` to `%TEMP%\mscc-118b-build\`). Delete the copied `factory\` from the output. |
| Deploy | The cmd-118 deploy script is used unchanged, **if** section 6 confirms its refuse-while-running guard (it does, by program path). |

## Do this

### 1. Servers: `Ensure_log_dir()`

In `SDRcore-recv/sources/print-utils.c`, `SDRcore-trans/sources/print-utils.c` and `ms-sdr-MKII/source/main.c` (live `Open_log_file()` only). Write the helper above `Open_log_file()` in the file's existing style. Reference shape (keep ASCII, C89-friendly declarations):

```
static void Ensure_log_dir(const char *file_name)
{
    char dir[MAX_PATH];
    size_t n, i;
    if (file_name == NULL || file_name[0] == '\0') return;
    strncpy(dir, file_name, sizeof(dir) - 1);
    dir[sizeof(dir) - 1] = '\0';
    n = strlen(dir);
    while (n > 0 && dir[n - 1] != '/' && dir[n - 1] != '\\') n--;
    if (n < 4) return;
    dir[n - 1] = '\0';                       /* directory part only */
    for (i = 3; dir[i] != '\0'; i++) {
        if (dir[i] == '/' || dir[i] == '\\') {
            char c = dir[i];
            dir[i] = '\0';
            CreateDirectoryA(dir, NULL);     /* parents; errors ignored */
            dir[i] = c;
        }
    }
    CreateDirectoryA(dir, NULL);             /* the log folder; exists is fine */
}
```

Use `PATH_MAX` where the file already uses it (trans `print-utils.c`, ms-sdr) and `MAX_PATH` in recv. Add `#include <windows.h>` to a `print-utils.c` only if it does not compile without it (`main.c` of each tree already uses `CreateDirectoryA`). Call it once, right before `G_fp_logfile = fopen(<name>, "w");` (recv `file_name`, trans `file_name`, ms-sdr `G_log_file_name`). Change nothing else: no signature, no messages, no return values.

### 2. Versions

recv and trans `extern.h` as in Decisions. Do not hand-edit ms-sdr `version.h`: the prebuild bumps it once; if a build fails after it ran, keep the number and rebuild.

### 3. Avalonia side

- `WindowsConfigSeeder.SeedFromInstall(configDirectory)`: after the seed (and also when `init-files` is missing), `Directory.CreateDirectory(Path.Combine(configDirectory, "logs"))` inside a try/catch (never throws, never changes the `SeedResult` counts or the flag logic). Windows-only code path already; nothing for Linux.
- `Import-FromMsccNet9.ps1`: after the copy loops, create `<Dest>\logs` if missing, through `ShouldProcess` (so `-WhatIf` prints "Create logs" and creates nothing). Never copies from `MSCC-NET9\logs`.

### 4. Build (PowerShell, repo root; same flags as cmd-117, no quotes around the `/p:` values)

```
$msb  = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'
$wt   = (Resolve-Path 'mscc-ui\windows-work-tree').Path
$out  = (Join-Path (Resolve-Path 'mscc-ui').Path 'Release\windows-avalonia') + '\'
$tmp  = Join-Path $env:TEMP 'mscc-118b-build'
& $msb "$wt\ms-sdr-MKII\ms-sdr.vcxproj"   /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\ms-sdr\ /m /v:minimal
& $msb "$wt\SDRcore-recv\SDRcore.vcxproj"  /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\recv\   /m /v:minimal
& $msb "$wt\SDRcore-trans\SDRcore.vcxproj" /p:Configuration=MFC /p:Platform=Win32 /p:OutDir=$out /p:IntDir=$tmp\trans\  /m /v:minimal
```

Then delete `mscc-ui/Release/windows-avalonia/factory\` and `%TEMP%\mscc-118b-build\`. Update `mscc-ui/Release/windows-avalonia/README.md` only if it names versions (keep it short). Expect the same six files plus ignored pdbs; the three DLLs must stay byte-identical (hashes unchanged).

### 5. Verify (no exe is run)

- **Source diff:** only the helper, its one call per file, the two `extern.h` version lines, and ms-sdr `version.h` 215 to 216 (plus the Avalonia/import changes). Read the three edits again for off-by-one in the `i = 3` loop and the `n < 4` guard; walk the example `C:\Users\x\AppData\Local/MSCC-Avalonia/server/logs/sdrcore-recv.log` by hand in the report.
- **Binary checks** (read bytes): all three exes are x86; each contains `MSCC-Avalonia/server` once and no `MSCC-NET9`; imports unchanged from cmd-117 (`CreateDirectoryA` is already in KERNEL32 for all three); file sizes reported.
- **Helper test without the servers:** compile the helper alone into a throwaway console program under `%TEMP%\mscc-118b-test\` (cl or MSBuild; not in the repo), run it against paths **inside** `%TEMP%\mscc-118b-test\` only: a name whose `logs\` parent is missing creates it; an existing folder is fine (no error); an empty name does nothing; mixed `/` and `\` works; a name with several missing levels (`a/b/c/x.log`) creates them all. Delete the test folder after. This runs only your own throwaway exe, never a server.
- **Seeder test** (temp harness, temp copy of `mscc-ui/installer/windows/payload/init-files`): `<config>\logs` exists after `SeedFromInstall`, with and without a source folder; a second run is a no-op; the seed counts and the `MSCC_AVALONIA_SEED_COMPLETE.flag` logic are unchanged.
- **Import test** (fake `-Source`/`-Dest` under temp): `-WhatIf` creates no `logs`; the real run creates `<Dest>\logs`; a second run does not fail; `MSCC-NET9\logs` content is never copied.
- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors; Linux-path build `-p:MsccWindowsAudio=false`: 0 errors.
- **WPF untouched:** `git status --short mscc-ui/Release/windows-wpf` empty; no `.tlog` or `Release\` object file changed.

### 6. Deploy guard check

Read `Avalonia/deploy-to-working-folder.ps1`: it must refuse while any process runs from the target (the `Refusing: <name> (pid ...) is running from ...` check) and must not kill anything. It matches by path, so ms-sdr/recv/trans started by Avalonia from `C:\mscc-avalonia` are covered. Confirm in the report; change the script only if you find a real gap. Run `-DryRun` once and paste the plan.

### 7. Commit, then publish and deploy

Commit only, no push. `git add` specific paths (the three server sources, two `extern.h`, `ms-sdr-MKII/source/version.h`, `windows-avalonia` exes/DLLs/README, `WindowsConfigSeeder.cs`, `Import-FromMsccNet9.ps1`; check `git status` first). Message: `Windows servers create the logs folder before opening the log file (recv 3.157, trans 3.161, ms-sdr 3.216); seeder and import create server\logs`. Then, from `Avalonia\`, **only if nothing runs from `C:\mscc-avalonia`**:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running, stop, report the process, and do not kill it. Confirm after a successful deploy: new `MSCC.Avalonia.exe` timestamp; the three server exes in `C:\mscc-avalonia` are byte-identical to `windows-avalonia`; their versions (3.216 / 3.157 / 3.161). **Do not launch anything.**

## Report back to Stew

Commit hash; files changed; the hand walk of the helper; helper, seeder and import test results; binary check counts; both build results; the guard confirmation and dry-run plan; the deploy summary; confirmation that nothing was started, connected, opened or launched and that `C:\mscc-net9` and every `%LocalAppData%` folder were untouched.

## Not in this cmd

`log_file_dir.ini` missing still gives an empty log name (unchanged; the seeder always provides it). The log folder is never configurable outside the config dir (unchanged).

## Stew's check (printable; Shack)

- [ ] Close MSCC and any ms-sdr / mscc-recv / Mscc-trans in Task Manager **before** Build runs.
- [ ] After Build: launch from the **MSCC Avalonia** desktop icon.
- [ ] Settings shows no warning. Host 127.0.0.1, Launch Servers on, Connect: **no "Log file open failed" popup**, all three servers stay in Task Manager (Details), each from `C:\mscc-avalonia`, versions 3.216 / 3.157 / 3.161.
- [ ] `%LocalAppData%\MSCC-Avalonia\server\logs` has `ms-sdr.log`, `sdrcore-recv.log`, `sdrcore-trans.log` with today's lines. (If you made the folder by hand, it simply keeps working.)
- [ ] Test the fix itself: close MSCC, delete the `logs` folder, launch again: the folder comes back and the servers run.
- [ ] Then the live test list from cmd-118: freq/IQ/power cal, local RX/TX into the dummy load, remote stew-HP and remote audio, firewall prompt, WPF still works from `C:\mscc-net9`.