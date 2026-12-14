# cmd-147 -- Add MSCC-Remote.exe (the server start/stop window) to the MSCC-AV Windows package

> **STOP -- read first.** This brief is for **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` (user `n8vet`, Windows PowerShell 5.1). Follow repo-root `CLAUDE.md` and `AGENTS.md`. If they differ, `CLAUDE.md` wins.
> - **Stop after step 10.** Write the report, commit it (no push), and reply in chat with only the report commit hash and `.mscc-coord/cmd-147-report.md`.
> - **Scope is exactly the ten files named in step 7, plus the report.** Do not touch the servers (`source/servers-windows`), the MSCC-AV client source (`source/client/src/MSCC.Avalonia`, `source/client/src/MSCC.Core`), `MSCC.Avalonia.sln`, `kit-versions.md`, `stage-mscc-av-installer.ps1`, `source/firmware/`, `source/servers-rpi`, `source/servers-linux`, the `archive/` tree (it is only read and copied from), or Ron's platforms. Never modify `w4mmp-ron/mscc-station`.
> - **Shack is the radio PC. Never run a server or any MSCC exe: not `mscc-recv.exe`, `Mscc-trans.exe`, `ms-sdr-MKII.exe`, `MSCC-AV.exe`, `MSCC-Remote.exe` (not the new one, not the old one in `C:\mscc-net9`), not WPF. Never Connect.** Building, publishing and copying files are allowed. Running is not. Every check of an exe is a static check of its bytes. Stew runs the tests on the test PC.
> - **MSCC-AV must be closed before the deploy (step 9).** Check with `Get-Process` (names `MSCC-AV`, `MSCC.Avalonia`, `MSCC-Remote`, `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`). If any is running, STOP and ask Stew to close it. Do not kill it.
> - **No new protocol commands.** No client change, no server change, no new message box. **The app version stays 1.8.0.** The kit number is not touched (`kit=` in `kit-versions.md` stays R12-02-0).
> - **Minimal change.** MSCC-Remote's code is copied as it is. The only code edits are the ones named in steps 2, 3 and 4 (the data folder, the product name in the window text, the removal of the post-build copy into `C:\mscc-net9`). Do not refactor, rename internals, add features or fix anything else you notice. List anything else you notice in the report.
> - **Never build the archived project** `archive/wpf/.../MSCC.Remote/MSCC.Remote.csproj`. Its post-build target copies the output into `C:\mscc-net9`, which is Ron's folder. Only the new project in step 1 is built. After the publish, `C:\mscc-net9\MSCC-Remote.exe` must still have the size and time recorded in step 0.
> - **Do not pull, merge, rebase, reset, clean, stash, or push.** Commit only. Stew pushes. No `gh` commands. No GitHub release.
> - **Stage files by explicit path only:** `git add -- <path>`. Never `git add -A`, never `git add .`, never `git commit -a`.
> - **Never commit** `bin/`, `obj/`, `publish/`, `source/servers-windows/output/`, any `.exe`, `.dll`, `.obj`, kit or installer. They are git-ignored. Do not force-add them. The copied `mscc-remote.ico` is source and is committed.
> - **Never modify, stage, or commit `source/client/Avalonia.aip` or `source/client/Avalonia.aip.bak-2026-12-11-1706`.** Stew edits the `.aip` by hand in Actual Installer. Both show in `git status` (` M` and `??`). Leave them alone. Do not run Actual Installer. The `.aip` edits this change needs are listed for Stew in the checklist at the end.
> - **Destructive git steps (discard, clean, reset, force) need Stew's OK first.** None is planned. If you need one, STOP.
> - **Never touch the real `%LocalAppData%`** (reading is fine). `C:\mscc-av` is written only by `deploy-to-working-folder.ps1` in step 9. Do not touch `C:\mscc-net9` or `C:\mscc-avalonia`.
> - **IP rule, Stew's words:** "I don't mind 192.168 being visible but beyond that it needs to be masked." 192.168.x.x may appear in anything you write. Mask every other real IP as `x.x.x.NNN`. 127.0.0.1, ::1 and 0.0.0.0 stay as they are. (MSCC-Remote's source contains no IP address.)
> - **Keep each file's line endings and encoding.** The five files copied in step 1 are CRLF, UTF-8 without BOM, and `MainForm.cs` contains one em dash. Copy them with `Copy-Item` (byte-exact) and edit them with `[System.IO.File]::ReadAllText` / `WriteAllText` using `New-Object System.Text.UTF8Encoding $false`. Never use `Set-Content`, `Out-File` or `>` on them (PowerShell 5.1 adds a BOM or changes the encoding). The five existing files in step 7 (`publish-win-x64.ps1`, `deploy-to-working-folder.ps1`, `Start-MsccServers-README.txt`, `build/README.md`, `installer/README.md`) are LF. `publish-win-x64.ps1` already contains non-ASCII characters in its text. Edit all five by string replacement with the same `ReadAllText`/`WriteAllText` pair and keep LF. `git diff --stat` must show only small line counts for them (step 6 gives the expected sizes), never a whole-file rewrite. The git warning "LF will be replaced by CRLF" is normal.
> - **If the pre-check fails, an edit does not match its anchor, a build has an error, a check fails, a script refuses, or a program is running from `C:\mscc-av`, STOP.** Write the exact message in the report. Do not work around it. If you stop with edits in the tree, leave them uncommitted, list them with `git status --short` and `git diff --stat` in the report, and say whether `C:\mscc-av` was changed. A stop ends with a stop report written and committed (step 10, item 3).

## What this is

The old WPF Windows package shipped `MSCC-Remote.exe`: a small window with Start servers, Stop servers, Restart servers and Status buttons for the three server programs. The MSCC-AV Windows package has no such window. `C:\mscc-av` has only `Start-MsccServers.bat`, and Stew wants `MSCC-Remote.exe` back in the MSCC-AV package.

**Why MSCC-AV's own Launch Servers does not replace it, definitely:** on Windows, MSCC-AV does not start any server. `MainViewModel.EnsureLocalServersAsync` returns at once on Windows with the log line "Launch: Linux only". The Launch Servers switch works on Linux only (it runs `mscc` or `mscc-desktop-ctl`). Even where it works, it starts servers only on the PC where that client runs. A radio PC that serves a client on another PC has no client running, so it needs a way to start the servers by itself. That is MSCC-Remote. (The cmd-146 test checklist said "Launch Servers (or Start-MsccServers.bat start)". On Windows only the `.bat` works.)

**What MSCC-Remote is, definitely** (read from `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Remote/` on 2026-12-12):

- C#, .NET 9 WinForms (`net9.0-windows`, `UseWindowsForms`), assembly name `MSCC-Remote`. Five source files: `Program.cs` (513 bytes), `MainForm.cs` (8464), `ServerManager.cs` (11817), `MSCC.Remote.csproj` (1329), `mscc-remote.ico` (65474). In `git` it exists only in the archived WPF tree. A built copy of the WPF-era exe (framework-dependent, 2026-10-31) is in `C:\mscc-net9`; it is not used.
- The window has buttons Start servers, Stop servers, Restart servers, Status, Legacy CW / external keyer, MKII internal keyer, Create desktop shortcut and Close, and a log box. With command-line arguments (`start|stop|restart|status|legacy|mkii|keyer`) it runs the same command with no window and prints nothing (for Task Scheduler or scripts).
- It starts `Mscc-trans.exe`, then `mscc-recv.exe`, then `ms-sdr-MKII.exe` (2 seconds apart), each with the argument `test` and the working folder set to the folder of `MSCC-Remote.exe` itself (`AppContext.BaseDirectory`). That is the same as `Start-MsccServers.bat` (which runs each exe with `test` through `runhidden.vbs`). It skips an exe that is already running. Stop kills `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans` (in that order). Closing the window leaves the servers running.
- It has no IP address and no network code.
- **Paths and names that are WPF-era and must change:** `ServerManager.cs` line 36 builds the host ini path as `%LocalAppData%\MSCC-NET9\mscc.ini` (used by the Legacy and MKII buttons and the keyer status line). The servers now read `%LocalAppData%\MSCC-AV\server\mscc.ini` (cmd-135, and `Start-MsccServers.bat` uses the same path). Without the change the two keyer buttons would write a file the servers never read. The `.csproj` has a post-build target `CopyToMsccNet9` that copies the output to `C:\mscc-net9`. It must go. The window title, the desktop-shortcut name and the three message-box captions say "MSCC Remote". They become "MSCC-AV Remote". `ServerManager.cs` line 9 is a comment that says "typically C:\mscc-net9".
- Server folder resolution needs no change: it uses the folder of the exe, which is `C:\mscc-av` after install. The exe names (`Mscc-trans.exe`, `mscc-recv.exe`, `ms-sdr-MKII.exe`) are the current names.

## The design, definitely

- The project moves to `source/client/src/MSCC.Remote/` (next to `MSCC.Avalonia` and `MSCC.Core`). It is not added to `MSCC.Avalonia.sln`.
- `publish-win-x64.ps1` publishes it as **one self-contained, single-file `MSCC-Remote.exe`** into `source/client/publish/win-x64-remote` (git-ignored). Single file is chosen because it adds no loose runtime files to `C:\mscc-av`: a scratch publish on 2026-12-12 showed that the multi-file self-contained WinForms output overlaps the MSCC-AV runtime files in 184 names, and two of them (`System.Drawing.dll`, `Microsoft.VisualBasic.dll`) differ from MSCC-AV's copies. Single file avoids any overwrite of MSCC-AV's files. Self-contained means the test PC needs no .NET install. The scratch publish compiled with 0 errors and produced `MSCC-Remote.exe` at 50456680 bytes plus `mscc-remote.ico` at 65474 bytes (the `ExcludeFromSingleFile` attribute in step 2 keeps the icon beside the exe).
- `deploy-to-working-folder.ps1` copies `MSCC-Remote.exe` and `mscc-remote.ico` from `publish\win-x64-remote` into `C:\mscc-av`. The script's cleanup list currently deletes `MSCC-Remote.*` and `mscc-remote.ico` from the target on every deploy (WPF leftovers). Those six names come out of that list.
- `Avalonia.aip` needs no file edit to include the exe (SourceDir `C:\mscc-av` is the whole folder; `SourceDirFiles` goes up by 2 when Stew compiles). A Start Menu and Desktop shortcut are added by Stew by hand (checklist).
- `stage-mscc-av-installer.ps1` is not changed. It still lists `MSCC-Remote.*` as a forbidden name. Stew's installer uses `C:\mscc-av` as the source folder, not the stage folder. Say so in the report (open item).

## Step 0 -- Pre-check (read-only)

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. `git remote -v` shows `https://github.com/N8VET/multus-mscc.git`. STOP if not.
2. **HEAD is this brief's own commit, or this order's own later commits on a resume.** On a fresh start `git log -1 --format=%s` prints exactly `cmd-147: brief - add MSCC-Remote server launcher to MSCC-AV Windows package` and `git rev-parse HEAD~1` starts with `97fbd51` (`cmd-146: report`). **On a resume only:** the newest entries of `git log --format=%s -4` are, newest first, an optional `cmd-147: stop report`, then an optional `cmd-147: add MSCC-Remote server start/stop window to the MSCC-AV Windows package`, then the brief subject above, and the commit after the brief starts with `97fbd51`. Record `git log --oneline -5` in the report. `git status -sb` shows `## main...origin/main` with `[ahead N]` for local commits only and never `behind`. **`git status --short` on a fresh start lists exactly two lines: ` M source/client/Avalonia.aip` and `?? source/client/Avalonia.aip.bak-2026-12-11-1706`.** Anything else (a different modified file) means STOP. On a resume it also lists only the files this order already edited. Do not guess a different base.
3. These exist, with these sizes: the five source files under `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Remote/` (`Program.cs` 513, `MainForm.cs` 8464, `ServerManager.cs` 11817, `MSCC.Remote.csproj` 1329, `mscc-remote.ico` 65474 bytes). `source/client/build/publish-win-x64.ps1`, `source/client/build/deploy-to-working-folder.ps1`, `source/client/windows-host/Start-MsccServers-README.txt`, `source/client/build/README.md`, `source/client/installer/README.md`. STOP if any is missing or a size differs.
4. `source/client/src/MSCC.Remote` does not exist yet (fresh start). STOP if it exists and this is not a resume.
5. `dotnet --list-sdks` lists a 9.x SDK (9.0.314 on 2026-12-12). STOP if not.
6. Nothing is running: `Get-Process MSCC-AV,MSCC.Avalonia,MSCC-Remote,ms-sdr-MKII,mscc-recv,Mscc-trans -ErrorAction SilentlyContinue` prints nothing. STOP if it prints a process. Do not kill it.
7. Record, for the report: size and last-write time of `C:\mscc-net9\MSCC-Remote.exe` (2026-12-12: 222208 bytes, 2026-10-31 15:13:30; the file stays as it is); the file count of `C:\mscc-av` (`(Get-ChildItem C:\mscc-av -Recurse -File -Force).Count`); that `C:\mscc-av\MSCC-Remote.exe` does not exist; SHA256 of `C:\mscc-av\MSCC-AV.exe`, `ms-sdr-MKII.exe`, `mscc-recv.exe`, `Mscc-trans.exe`.

## Step 1 -- Create the project folder (byte-exact copy)

```powershell
$A = 'archive\wpf\windows-work-tree\mscc-mscc\mscc-new\src\MSCC.Remote'
$D = 'source\client\src\MSCC.Remote'
New-Item -ItemType Directory -Path $D | Out-Null
foreach ($f in 'Program.cs','MainForm.cs','ServerManager.cs','MSCC.Remote.csproj','mscc-remote.ico') { Copy-Item -LiteralPath "$A\$f" -Destination "$D\$f" }
```

Check that each copy has the same SHA256 as its source. Do not copy any `bin` or `obj` folder.

## Step 2 -- Edit `source/client/src/MSCC.Remote/MSCC.Remote.csproj`

Three edits, each must match exactly once:

1. `<Product>MSCC Remote Servers</Product>` becomes `<Product>MSCC-AV Remote Servers</Product>`.
2. `<Content Include="mscc-remote.ico" CopyToOutputDirectory="PreserveNewest" />` becomes `<Content Include="mscc-remote.ico" CopyToOutputDirectory="PreserveNewest" ExcludeFromSingleFile="true" />`.
3. Delete the whole block that starts at the line `  <!-- Same pattern as MSCC.Wpf: deploy next to backends for desktop shortcut. -->` and ends at the line `  </Target>` (the `CopyToMsccNet9` target), and the blank line before it. The file then ends with `  </ItemGroup>`, a blank line, and `</Project>`.

Afterwards `Select-String -Path source\client\src\MSCC.Remote\MSCC.Remote.csproj -Pattern 'net9|NET9|mscc-net9|CopyTo'` prints only the `<TargetFramework>net9.0-windows</TargetFramework>` line.

## Step 3 -- Edit `source/client/src/MSCC.Remote/ServerManager.cs`

Two edits, each must match exactly once:

1. The comment line `    /// Finds binaries next to this exe (typically C:\mscc-net9).` becomes `    /// Finds binaries next to this exe (C:\mscc-av).`.
2. These lines (36-37 in the original):
```
            "MSCC-NET9",
            "mscc.ini");
```
become:
```
            "MSCC-AV",
            "server",
            "mscc.ini");
```
(same indentation, CRLF line endings). The ini path is then `%LocalAppData%\MSCC-AV\server\mscc.ini`, the path the servers and `Start-MsccServers.bat` use.

## Step 4 -- Edit `source/client/src/MSCC.Remote/MainForm.cs`

Replace every occurrence of the text `MSCC Remote` (with a space) by `MSCC-AV Remote`. There are exactly **6** occurrences (window title line 14, `MSCC Remote.lnk` line 209, caption line 220, two on line 235, caption line 240). STOP if the count is not 6. Do not touch `mscc-remote.ico`, `MSCC backend servers (no radio UI)` or anything else. `Program.cs` is not edited.

## Step 5 -- Edit `source/client/build/publish-win-x64.ps1`

1. After the existing second header comment line (`# Run from anywhere (the script locates itself). No installer and no copy into C:\mscc-net9.`), add this comment line:
   `# It also publishes MSCC-Remote.exe (the server start/stop window) as a single file to publish\win-x64-remote.`
2. After the self-contained MSCC-AV publish command (the one that ends with `-o "$Client\publish\win-x64-sc"`) and before the line `Write-Host ""`, insert exactly:
```powershell

Write-Host "Building self-contained single-file MSCC-Remote -> publish\win-x64-remote" -ForegroundColor Cyan
dotnet publish src\MSCC.Remote\MSCC.Remote.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o "$Client\publish\win-x64-remote"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish of MSCC.Remote failed (exit $LASTEXITCODE)" }
```
3. After the line `Write-Host "  Self-contained:      $Client\publish\win-x64-sc   (larger; copy the whole folder)"` add:
   `Write-Host "  MSCC-Remote:        $Client\publish\win-x64-remote   (single file; deploy copies it)"`

Expected size of the `git diff --stat` line for this file: about 10 insertions, 0 deletions.

## Step 6 -- Edit `source/client/build/deploy-to-working-folder.ps1`

Eight edits, each must match exactly once (use the anchors, not line numbers; the numbers are from 2026-12-12):

a. **Header and parameter.** After the header comment line `# -AllowPreRenameServers continues when a server exe still has the old folder string.` add the comment line `# MSCC-Remote.exe and mscc-remote.ico are copied from publish\win-x64-remote (-RemoteSource).` After the line `    [string]$Source = "",` add the line `    [string]$RemoteSource = "",`.

b. **Remote source variables.** After the line `$sourceFull = Normalize-Dir $Source` add:
```powershell
if ([string]::IsNullOrWhiteSpace($RemoteSource)) {
    $RemoteSource = Join-Path $Client "publish\win-x64-remote"
}
$remoteSourceFull = Normalize-Dir $RemoteSource
$remoteFiles = @("MSCC-Remote.exe", "mscc-remote.ico")
```

c. **Cleanup list.** In `$explicitNames` delete the two lines
```
    "MSCC-Remote.exe", "MSCC-Remote.dll", "MSCC-Remote.deps.json", "MSCC-Remote.runtimeconfig.json",
    "MSCC-Remote.pdb", "mscc-remote.ico", "mscc-init.exe", "Initialize.bat",
```
and put in their place the one line
```
    "mscc-init.exe", "Initialize.bat",
```
(The generic rule that removes `*.pdb` files stays.)

d. **PathCheck.** After the line `    Show-Path "publish-exe" (Join-Path $sourceFull "MSCC-AV.exe") $true` add:
```powershell
    Show-Path "remote-source" $remoteSourceFull $true
    foreach ($name in $remoteFiles) { Show-Path "remote:$name" (Join-Path $remoteSourceFull $name) $true }
```

e. **The stale check must ignore the Remote sources for the MSCC-AV test, and test them against the Remote exe.** In the loop that finds the newest source file, after the line `    if ($_.FullName -match '\\(bin|obj)\\') { return }` add the line
```powershell
    if ($_.FullName -match '\\src\\MSCC\.Remote\\') { return }
```
and, after the block that ends with `throw "publish is stale: run build\publish-win-x64.ps1 ($([System.IO.Path]::GetFileName($newestName)) is newer than MSCC-AV.dll)"` and its closing brace, add:
```powershell

$remoteExe = Join-Path $remoteSourceFull "MSCC-Remote.exe"
if (-not (Test-Path -LiteralPath $remoteExe)) {
    throw "publish is stale: run build\publish-win-x64.ps1 (MSCC-Remote.exe is missing)"
}
$remoteNewestUtc = [datetime]::MinValue
$remoteNewestName = ""
Get-ChildItem -LiteralPath (Join-Path $srcTree "MSCC.Remote") -Recurse -File | ForEach-Object {
    $ext = $_.Extension.ToLowerInvariant()
    if ($ext -ne ".cs" -and $ext -ne ".csproj" -and $ext -ne ".ico") { return }
    if ($_.FullName -match '\\(bin|obj)\\') { return }
    if ($_.LastWriteTimeUtc -gt $remoteNewestUtc) {
        $remoteNewestUtc = $_.LastWriteTimeUtc
        $remoteNewestName = $_.FullName
    }
}
if ((Get-Item -LiteralPath $remoteExe).LastWriteTimeUtc -lt $remoteNewestUtc) {
    throw "publish is stale: run build\publish-win-x64.ps1 ($([System.IO.Path]::GetFileName($remoteNewestName)) is newer than MSCC-Remote.exe)"
}
```

f. **Copy.** After the line `foreach ($name in $hostNames) { Copy-One (Join-Path $hostDir $name) $name }` add:
```powershell
foreach ($name in $remoteFiles) { Copy-One (Join-Path $remoteSourceFull $name) $name }
```

g. **Kit README text.** In the `$readme` string, replace `Windows servers in this folder are started with Start-MsccServers.bat.` by `Windows servers in this folder are started with MSCC-Remote.exe (Start servers and Stop servers buttons) or with Start-MsccServers.bat.` (the rest of the string, including the `` `r`n `` pieces, stays).

h. **Summary.** After the line `Write-Host "Host scripts copied: $($hostNames -join ', ')"` add `Write-Host "Remote launcher copied: $($remoteFiles -join ', ')"`.

Then parse both edited scripts without running them; each must print `errors=0`:
```powershell
foreach ($f in 'source\client\build\publish-win-x64.ps1','source\client\build\deploy-to-working-folder.ps1') { $e = $null; [void][System.Management.Automation.Language.Parser]::ParseFile((Resolve-Path $f).Path, [ref]$null, [ref]$e); "$f errors=$($e.Count)" }
```
Expected `git diff --stat` for this file: about 35 insertions and 3 deletions.

## Step 7 -- Docs edits and the file list

1. `source/client/windows-host/Start-MsccServers-README.txt`: replace these three lines
```
These scripts live in the same folder as the server exes (C:\mscc-av).
Launch Servers in the MSCC-AV window only runs while that window is open.
A radio PC that serves remote clients needs this headless start instead.
```
with exactly:
```
These files live in the same folder as the server exes (C:\mscc-av).
MSCC-AV on Windows does not start the servers: its Launch Servers switch works on Linux only.
On Windows the servers are started with MSCC-Remote.exe or with Start-MsccServers.bat.
A radio PC that serves a client on another PC needs one of them.

MSCC-Remote.exe
  A window with Start servers, Stop servers, Restart servers and Status buttons,
  and Legacy CW / external keyer and MKII internal keyer buttons (same as
  legacy and mkii below). It starts Mscc-trans.exe, mscc-recv.exe and
  ms-sdr-MKII.exe from its own folder, in that order, and stops them.
  Closing the window leaves the servers running.
  With an argument (start, stop, restart, status, legacy, mkii, keyer) it runs
  that command with no window and prints nothing. Use that for Task Scheduler.
```
   The rest of the file stays.
2. `source/client/build/README.md`: before the line `The version table comes from `source/client/kit-versions.md`. ...` add the paragraph: `publish-win-x64.ps1` also publishes the server start/stop window `MSCC-Remote.exe` (self-contained, single file, source in `source/client/src/MSCC.Remote`) to `source/client/publish/win-x64-remote`. `deploy-to-working-folder.ps1` copies `MSCC-Remote.exe` and `mscc-remote.ico` into the target.` followed by a blank line.
3. `source/client/installer/README.md`: in "What it ships", after the bullet that starts `- Self-contained `MSCC-AV`` add the bullet `- `MSCC-Remote.exe` (self-contained, single file) and `mscc-remote.ico` from `source/client/publish/win-x64-remote`. It is the window that starts and stops the three servers. Stew adds its Start Menu and Desktop shortcuts by hand in Actual Installer.`

**The complete set of files this order changes (ten, plus the report):**
`source/client/src/MSCC.Remote/Program.cs`, `.../MainForm.cs`, `.../ServerManager.cs`, `.../MSCC.Remote.csproj`, `.../mscc-remote.ico` (new), `source/client/build/publish-win-x64.ps1`, `source/client/build/deploy-to-working-folder.ps1`, `source/client/windows-host/Start-MsccServers-README.txt`, `source/client/build/README.md`, `source/client/installer/README.md`.

## Step 8 -- Static audit (read-only; nothing is run)

1. `git status --short` lists exactly: the two `Avalonia.aip` lines, the five modified files of step 7 (` M`), and `?? source/client/src/MSCC.Remote/` (the five new files; `bin`/`obj` do not exist yet). STOP on anything else.
2. `Select-String -Path source\client\src\MSCC.Remote\*.cs,source\client\src\MSCC.Remote\*.csproj -Pattern 'NET9|mscc-net9|MSCC Remote'` prints nothing (the only `net9` allowed is `net9.0-windows`).
3. Both edited `.ps1` files parse with 0 errors (step 6). The line endings of the five LF files are still LF (`git ls-files --eol` shows `w/lf` for each). `git diff --stat` for the five modified files shows about 10, 35/3, 14/3, 2 and 1 changed lines respectively (insertions/deletions) (any whole-file rewrite means STOP).
4. `git diff -- source/client/Avalonia.aip` is not touched by you; `git diff --stat -- source/client/Avalonia.aip` is the same as at step 0.

## Step 9 -- Commit the code, then publish and deploy

1. `git add -- source/client/src/MSCC.Remote/Program.cs source/client/src/MSCC.Remote/MainForm.cs source/client/src/MSCC.Remote/ServerManager.cs source/client/src/MSCC.Remote/MSCC.Remote.csproj source/client/src/MSCC.Remote/mscc-remote.ico source/client/build/publish-win-x64.ps1 source/client/build/deploy-to-working-folder.ps1 source/client/windows-host/Start-MsccServers-README.txt source/client/build/README.md source/client/installer/README.md`, then `git commit -m "cmd-147: add MSCC-Remote server start/stop window to the MSCC-AV Windows package"`. No push. Record the hash. `git status --short` afterwards lists only the two `Avalonia.aip` lines.
2. Check `Get-Process` again as in step 0.6 (nothing running). STOP if a process shows.
3. **Publish.** From `source\client` (`cd` there):
```powershell
powershell -ExecutionPolicy Bypass -File .\build\publish-win-x64.ps1
```
   Expected exit 0 and the three publish blocks. STOP on an error. Then check: `source\client\publish\win-x64-remote` contains exactly `MSCC-Remote.exe` (about 50 MB; 2026-12-12 scratch: 50456680 bytes) and `mscc-remote.ico` (65474 bytes); the first two bytes of the exe are `4D 5A`; record size, time and SHA256. Static check of the managed build output `source\client\src\MSCC.Remote\bin\Release\net9.0-windows\win-x64\MSCC-Remote.dll`: read its bytes and decode them twice as UTF-16 (once from offset 0, once from offset 1); the decoded text of at least one decode contains `MSCC-AV Remote` and `MSCC-AV` and `mscc.ini`, and neither decode contains `MSCC-NET9` or `mscc-net9`. `C:\mscc-net9\MSCC-Remote.exe` still has the size and time of step 0.7. `git status --short` still lists only the two `Avalonia.aip` lines.
4. **Deploy.** From `source\client`:
```powershell
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -PathCheck -NoShortcut
powershell -ExecutionPolicy Bypass -File .\build\deploy-to-working-folder.ps1 -NoShortcut
```
   Do not use `-AllowPreRenameServers`. Expected: exit 0 for both; the PathCheck prints `remote-source=...` and two `remote:...` lines with `exists=True`; the deploy prints `Copied: MSCC-Remote.exe` and `Copied: mscc-remote.ico` and `Remote launcher copied: MSCC-Remote.exe, mscc-remote.ico`; no `Removed:` line names an `MSCC-Remote` file. The only warnings are the two known `WARNING: Avalonia.aip still has ...; Stew edits it by hand` lines. List any other warning in the report.
5. **Verify** (nothing is started):
   - `C:\mscc-av\MSCC-Remote.exe` exists and its SHA256 equals the `publish\win-x64-remote` exe; `C:\mscc-av\mscc-remote.ico` exists and its SHA256 equals the source ico.
   - The file count of `C:\mscc-av` is the step 0.7 count plus 2 (the `README.md` and `RELEASE-NOTES.md` files are rewritten, not added). Any other difference: list it.
   - The SHA256 of `ms-sdr-MKII.exe`, `mscc-recv.exe` and `Mscc-trans.exe` in `C:\mscc-av` equal the step 0.7 values. `MSCC-AV.exe` equals its step 0.7 value too, because no client source changed; if the publish produced a different `MSCC-AV.exe`, record both hashes and say so in the report (do not STOP for that).
   - `C:\mscc-av\README.md` contains the text `MSCC-Remote.exe (Start servers and Stop servers buttons)`. `C:\mscc-av\Start-MsccServers-README.txt` contains `MSCC-Remote.exe`.
   - `Get-Process` as in step 0.6 prints nothing.
   - `git status --short` lists only the two `Avalonia.aip` lines.

## Step 10 -- Report and commit

1. Write `.mscc-coord/cmd-147-report.md` with:
   - the pre-check (step 0): the exact `git log -1 --format=%s` and `git rev-parse HEAD~1` output, `git log --oneline -5`, the `git status --short` output, and the step 0.7 records
   - the code commit hash and its `git diff --stat`
   - in your own words, what MSCC-Remote does (which exes, which folder, which ini path) and the exact edits made in steps 2 to 7
   - the publish result: exit code, size, time and SHA256 of `MSCC-Remote.exe`, the managed-dll string check, and the `C:\mscc-net9` check
   - the deploy result: both exit codes, the warnings, the hashes, the file count before and after
   - the open items: MSCC-Remote could not be started on Shack (rule), so its first run is Stew's test below; the installer grows by about 48 MB; `stage-mscc-av-installer.ps1` still lists `MSCC-Remote.*` as forbidden and was not changed (Stew's installer reads `C:\mscc-av`); MSCC-AV's own Launch Servers does nothing on Windows ("Launch: Linux only") and was not changed; the `.aip` shortcut edits are Stew's; any other thing noticed
   - confirmation: no server or MSCC exe was run on Shack, no Connect, no pull, no merge, no rebase, no push, no `gh`, no exe or dll committed, only the ten named files edited, the archived project not built, `C:\mscc-net9` untouched, the servers and the client source untouched, `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` untouched, the real `%LocalAppData%` untouched, `C:\mscc-av` written only by the deploy script, no new protocol command, app version 1.8.0, kit unchanged
   - the Stew checklist below, copied as written
2. `git add -- .mscc-coord/cmd-147-report.md`, `git commit -m "cmd-147: report"`. Do not push. Reply in chat with only the report commit hash and `.mscc-coord/cmd-147-report.md`.
3. **If you stopped:** write the stop report to `.mscc-coord/cmd-147-stop-report.md` (what failed, the exact output, which steps are done, `git status --short`, and whether `C:\mscc-av` was changed) and commit only that file with `git add -- .mscc-coord/cmd-147-stop-report.md` and `git commit -m "cmd-147: stop report"`. Reply in chat with only the commit hash and path.

## Printable checklist for Stew (after Build finishes)

**Setup.** Build host: **Shack**. Test PC: **NEW-HP** with the radio plugged in (the radio PC that runs the servers). A second PC (Shack or stew-HP) runs the MSCC-AV client.

**A. The `.aip` edits, by hand, on Shack (Build never touches the .aip)**
- [ ] Close MSCC-AV. Open `source\client\Avalonia.aip` in Actual Installer.
- [ ] **Files:** no edit. The source folder is `C:\mscc-av`, which now holds `MSCC-Remote.exe` and `mscc-remote.ico`. After the compile, `SourceDirFiles` is 2 higher than before (it was 311).
- [ ] **Shortcuts, add two:**
  - [ ] Program group (Start Menu): name `MSCC-AV Remote`, target `<InstallDir>\MSCC-Remote.exe`, start in `<InstallDir>`. In the file this is the line `5=<ProgramGroup>*?MSCC-AV Remote*?<InstallDir>\MSCC-Remote.exe*?*?*?<InstallDir>*?*?0*?Normal*?No`.
  - [ ] Desktop: name `MSCC-AV Remote`, target `<InstallDir>\MSCC-Remote.exe`, start in `<InstallDir>`. In the file: `6=<Desktop>*?MSCC-AV Remote*?<InstallDir>\MSCC-Remote.exe*?*?*?<InstallDir>*?*?0*?Normal*?No`.
  - [ ] Nothing else changes. Existing shortcuts 0 to 4 stay.
- [ ] Save the project. Compile. The installer is `testing\windows\mscc-av-<kit>-install.exe` and is about 48 MB larger than before. If anything else in the `.aip` changed besides the two shortcuts and the file count and size lines, tell me.

**B. Install on the test PC (NEW-HP)**
- [ ] Close MSCC-AV. Stop the servers if they run (`C:\mscc-av\Start-MsccServers.bat stop`). Run the installer.
- [ ] `C:\mscc-av\MSCC-Remote.exe` exists (about 48 MB). The Start Menu and the Desktop show **MSCC-AV Remote**.

**C. Start the servers with MSCC-Remote**
- [ ] Plug in the radio. Double-click **MSCC-AV Remote**. The first start takes a few seconds. A window titled "MSCC-AV Remote" opens, and the folder line shows `C:\mscc-av`.
- [ ] Click **Status**. The log shows `stopped` for `Mscc-trans.exe`, `mscc-recv.exe`, `ms-sdr-MKII.exe` and the keyer file path ends in `MSCC-AV\server\mscc.ini`.
- [ ] Click **Start servers**. The log shows `[ok]   started` three times (trans, recv, ms-sdr). Click **Status**: all three show `RUNNING`. Task Manager lists the three programs.
- [ ] Close the MSCC-AV Remote window. The three programs are still running.

**D. Connect from the other PC**
- [ ] On the other PC (Shack or stew-HP) start MSCC-AV, enter the NEW-HP name or its 192.168 address, and Connect. The spectrum moves and audio works on Local, Remote and Digital.
- [ ] Disconnect the client.

**E. Stop the servers with MSCC-Remote**
- [ ] On NEW-HP open **MSCC-AV Remote**. **Status** shows all three `RUNNING`.
- [ ] Click **Stop servers**. The log shows `[ok]   stopped` three times. **Status** shows all three `stopped`. Task Manager lists none of them.
- [ ] Click **Start servers** again, then **Restart servers**. Both work. Click **Stop servers** at the end.

**F. Optional (only if you use them)**
- [ ] **Legacy CW / external keyer** and **MKII internal keyer**: each writes `PROFICIO-MKII=0` or `=1` into `%LocalAppData%\MSCC-AV\server\mscc.ini` and restarts the servers. The log names that path.
- [ ] Servers log files (`%LocalAppData%\MSCC-AV\server\logs`) are rewritten at each server start and show no `FAILED` line.
