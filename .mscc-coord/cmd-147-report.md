# cmd-147 report

Shack. Commit only. No pull, no push.

## Step 0 pre-check

`git remote -v` is `https://github.com/N8VET/multus-mscc.git` (fetch and push).

`git log -1 --format=%s`:

```
cmd-147: brief - add MSCC-Remote server launcher to MSCC-AV Windows package
```

`git rev-parse HEAD~1`:

```
97fbd513daaa1049f8c2b4d2876a3e475c4988d3
```

`git log --oneline -5`:

```
12ce0fd cmd-147: brief - add MSCC-Remote server launcher to MSCC-AV Windows package
97fbd51 cmd-146: report
6203b57 cmd-146: keep I/Q streams open across audio switches (Windows recv 3.161, trans 3.168)
8f678b0 cmd-146: brief - port keep-I/Q-open audio switch fix to servers-windows
7af216f cmd-145: report
```

`git status -sb` was `## main...origin/main [ahead 1]`. Never behind.

`git status --short`:

```
 M source/client/Avalonia.aip
?? source/client/Avalonia.aip.bak-2026-12-11-1706
```

`git diff --stat -- source/client/Avalonia.aip` at step 0 was 12 insertions and 12 deletions. The same stat after the edits.

Archive source sizes matched: Program.cs 513, MainForm.cs 8464, ServerManager.cs 11817, MSCC.Remote.csproj 1329, mscc-remote.ico 65474. The five files to edit existed. `source/client/src/MSCC.Remote` did not exist. `dotnet --list-sdks` listed 9.0.314 and 10.0.401. `Get-Process` for MSCC-AV, MSCC.Avalonia, MSCC-Remote, ms-sdr-MKII, mscc-recv, and Mscc-trans printed nothing.

Step 0.7 records:

- `C:\mscc-net9\MSCC-Remote.exe`: 222208 bytes, 2026-10-31 15:13:30
- `C:\mscc-av` file count: 311
- `C:\mscc-av\MSCC-Remote.exe` did not exist
- `C:\mscc-av\MSCC-AV.exe`: 222720 bytes, 2026-12-12T14:30:02.5335926-05:00, SHA256 AD6EDF7488D12B6B6CDE4F165375CFE470D4280C9D4D47594831B2409FA09AD0
- `C:\mscc-av\ms-sdr-MKII.exe`: 400896 bytes, 2026-12-11T16:18:37.4133867-05:00, SHA256 DA42A499EB15D36ACA989B49ECE0FFD17F5C50742E767E26F8A62AA743F48B2A
- `C:\mscc-av\mscc-recv.exe`: 260608 bytes, 2026-12-12T14:29:12.0832035-05:00, SHA256 227F477E72DC501EF528D393F9961BC3FE83C97FC0DFB7E14ADC361918BC21C0
- `C:\mscc-av\Mscc-trans.exe`: 273408 bytes, 2026-12-12T14:29:21.9492362-05:00, SHA256 35AA0242A96E1DA13252C8E5E84D3431FA5D500F13DB43A9C414AC9292E63C3A

## Code commit

`159677a360549f640b06af334730e0674c4a0f33`

`cmd-147: add MSCC-Remote server start/stop window to the MSCC-AV Windows package`

`git show --stat` of that commit:

```
 source/client/build/README.md                      |   2 +
 source/client/build/deploy-to-working-folder.ps1   |  36 ++-
 source/client/build/publish-win-x64.ps1            |  10 +
 source/client/installer/README.md                  |   1 +
 source/client/src/MSCC.Remote/MSCC.Remote.csproj   |  22 ++
 source/client/src/MSCC.Remote/MainForm.cs          | 244 ++++++++++++++
 source/client/src/MSCC.Remote/Program.cs           |  19 ++
 source/client/src/MSCC.Remote/ServerManager.cs     | 359 +++++++++++++++++++++
 source/client/src/MSCC.Remote/mscc-remote.ico      | Bin 0 -> 65474 bytes
 .../windows-host/Start-MsccServers-README.txt      |  16 +-
 10 files changed, 703 insertions(+), 6 deletions(-)
```

`git diff --numstat` of the five edited files (before the commit) was:

```
2	0	source/client/build/README.md
33	3	source/client/build/deploy-to-working-folder.ps1
10	0	source/client/build/publish-win-x64.ps1
1	0	source/client/installer/README.md
13	3	source/client/windows-host/Start-MsccServers-README.txt
```

Those are small edits. `git ls-files --eol` showed `w/lf` for each. The git note "LF will be replaced by CRLF" appeared. That is normal with `core.autocrlf=true`. After the commit, `git status --short` was only the two Avalonia.aip lines.

## What MSCC-Remote does, and the edits

MSCC-Remote is the old WPF server start/stop window, now built from `source/client/src/MSCC.Remote`. It is a .NET 9 WinForms program. The window has Start servers, Stop servers, Restart servers, Status, Legacy CW / external keyer, MKII internal keyer, Create desktop shortcut, Close, and a log box. With an argument (`start`, `stop`, `restart`, `status`, `legacy`, `mkii`, or `keyer`) it runs that command with no window and prints nothing.

Start runs `Mscc-trans.exe`, then `mscc-recv.exe`, then `ms-sdr-MKII.exe`, two seconds apart. Each is started with the argument `test`. The working folder is the folder of `MSCC-Remote.exe` (`AppContext.BaseDirectory`), which is `C:\mscc-av` after install. An exe that is already running is skipped. Stop kills `ms-sdr-MKII`, then `mscc-recv`, then `Mscc-trans`. Closing the window leaves the servers running. The Legacy and MKII buttons write `PROFICIO-MKII` into `%LocalAppData%\MSCC-AV\server\mscc.ini`, the same file the servers and `Start-MsccServers.bat` use. There is no IP address and no network code.

The five archive files were copied with `Copy-Item`. Each SHA256 matched the archive file. `Program.cs` and `mscc-remote.ico` were not edited. The icon SHA256 is CE8C5371C571CCA02D95C0F6D5CBE0D1D66D6DF8077D0640C2C513C5DAF393F3.

Step 2, `MSCC.Remote.csproj` (CRLF, UTF-8, no BOM):

- `<Product>MSCC Remote Servers</Product>` became `<Product>MSCC-AV Remote Servers</Product>`.
- The icon Content line gained `ExcludeFromSingleFile="true"`.
- The `CopyToMsccNet9` target, its comment, and the blank line before that comment were deleted. The file ends with `  </ItemGroup>`, a blank line, and `</Project>`.

Step 3, `ServerManager.cs` (CRLF):

- The comment `typically C:\mscc-net9` became `(C:\mscc-av)`.
- The host ini `Path.Combine` arguments `"MSCC-NET9"` and `"mscc.ini"` became `"MSCC-AV"`, `"server"`, and `"mscc.ini"`.

Step 4, `MainForm.cs` (CRLF): the text `MSCC Remote` occurred 6 times and each became `MSCC-AV Remote`. `Program.cs` was not edited. `mscc-remote.ico` and the phrase `MSCC backend servers (no radio UI)` were not edited.

Step 5, `publish-win-x64.ps1` (LF): a header comment was added; the self-contained single-file `dotnet publish` of `src\MSCC.Remote\MSCC.Remote.csproj` was inserted before `Write-Host ""`, with the flags from the brief, and it throws if the exit code is not 0; a summary line for `publish\win-x64-remote` was added.

Step 6, `deploy-to-working-folder.ps1` (LF), eight edits: header comment and `[string]$RemoteSource`; default remote folder `publish\win-x64-remote` and the two file names; the six `MSCC-Remote` / `mscc-remote.ico` names removed from `$explicitNames` (`mscc-init.exe` and `Initialize.bat` stay; `*.pdb` cleanup stays); PathCheck lines for the remote source and the two files; the MSCC-AV stale scan skips `\src\MSCC.Remote\`, and a separate stale check compares `.cs`, `.csproj`, and `.ico` under `MSCC.Remote` with `MSCC-Remote.exe`; the two files are copied after the host scripts; the kit README sentence names `MSCC-Remote.exe (Start servers and Stop servers buttons)` or `Start-MsccServers.bat`; the summary line `Remote launcher copied` was added. Both scripts parsed with `errors=0`.

Step 7: `Start-MsccServers-README.txt` replaced the three-line headless paragraph with the MSCC-Remote description from the brief. `build/README.md` gained the publish/deploy paragraph before the version-table line. `installer/README.md` gained the `MSCC-Remote.exe` bullet under "What it ships".

Noticed while editing, and left as they were:

- The ServerManager doc comment is at column 0. The brief's anchor showed four leading spaces. The comment sentence was replaced once. No indent was added.
- `MainForm.cs` contains three U+2014 em dashes, not one. They are the window title, the WScript.Shell comment, and the shortcut description. The title's `MSCC Remote` was one of the six replacements. The other two em dashes were not edited.
- `Select-String -Pattern 'net9|NET9|mscc-net9|CopyTo'` on the csproj prints the `net9.0-windows` line and the icon line, because `CopyToOutputDirectory` contains `CopyTo`. That attribute is required by step 2. `CopyToMsccNet9`, `mscc-net9`, and `C:\mscc-net9` are gone from the csproj. A case-sensitive search for `NET9|mscc-net9|MSCC Remote` on the `.cs` and `.csproj` files printed nothing. The case-insensitive search prints only `net9.0-windows`.

## Publish

Exit code 0. The three publish blocks ran. MSCC.Remote printed no warnings. The MSCC-AV publish printed the usual client warnings: UdpRadioService.cs CS8602 (386 and 445), UdpRadioTransport.cs CS8625 (292), UdpRadioService.cs CS0162 (1789, 1845, 2387), CS0067 AmpCurrentReported and AmpTempReported, and MainViewModel.cs CS0414 `_suppressAlcCommand`.

`source\client\publish\win-x64-remote` contains exactly two files:

- `MSCC-Remote.exe`: 50456775 bytes, 2026-12-12T15:04:14.8438946-05:00, SHA256 A172975DF13865766B7C57F11974C5D7FC4CD65DD8F14AA98000DB46EBEF2328. First two bytes `4D 5A`. The 2026-12-12 scratch size was 50456680. This build is 95 bytes larger.
- `mscc-remote.ico`: 65474 bytes, SHA256 CE8C5371C571CCA02D95C0F6D5CBE0D1D66D6DF8077D0640C2C513C5DAF393F3, same as the source icon.

Managed dll `source\client\src\MSCC.Remote\bin\Release\net9.0-windows\win-x64\MSCC-Remote.dll`, decoded as UTF-16: offset 0 contains `MSCC-AV Remote`, `MSCC-AV`, and `mscc.ini`. Offset 1 contains none of those (alignment). Neither decode contains `MSCC-NET9` or `mscc-net9`.

`C:\mscc-net9\MSCC-Remote.exe` was still 222208 bytes, 2026-10-31 15:13:30. `git status --short` was still only the two Avalonia.aip lines.

## Deploy

Both runs exited 0. `-AllowPreRenameServers` was not used.

PathCheck printed `remote-source=...publish\win-x64-remote exists=True`, `remote:MSCC-Remote.exe ... exists=True`, and `remote:mscc-remote.ico ... exists=True`, then `PathCheck: PASS`.

The only warning was:

```
WARNING: Avalonia.aip still has mscc-av-R12-11-0-install; Stew edits it by hand
```

The brief expected two known Avalonia.aip warnings. This run printed that one line. There was no other warning. The deploy copied `MSCC-Remote.exe` and `mscc-remote.ico` and printed `Remote launcher copied: MSCC-Remote.exe, mscc-remote.ico`. Files copied: 313. Files removed: 0. No `Removed:` line names an MSCC-Remote file. Shortcut skipped. Summary: Kit R12-02-0, GUI 1.8.0.

After deploy:

- `C:\mscc-av\MSCC-Remote.exe` SHA256 equals the publish exe (A172975DF13865766B7C57F11974C5D7FC4CD65DD8F14AA98000DB46EBEF2328), 50456775 bytes.
- `C:\mscc-av\mscc-remote.ico` SHA256 equals the source icon.
- File count of `C:\mscc-av` is 313, which is the step 0 count 311 plus 2.
- Server SHA256 values are unchanged from step 0.7.
- `MSCC-AV.exe` changed because the publish rebuilt it. No client source was edited. Step 0.7 SHA256 AD6EDF7488D12B6B6CDE4F165375CFE470D4280C9D4D47594831B2409FA09AD0, time 2026-12-12T14:30:02.5335926-05:00. After deploy: SHA256 4930F8908AF14F1E2236C252727F9E08E06379339EC91C37C93B270FF7B44746, 222720 bytes, 2026-12-12T15:03:59.9905023-05:00. This is recorded and is not a stop.
- `C:\mscc-av\README.md` contains `MSCC-Remote.exe (Start servers and Stop servers buttons)`. `C:\mscc-av\Start-MsccServers-README.txt` contains `MSCC-Remote.exe`.
- `Get-Process` printed nothing.
- `git status --short` is only the two Avalonia.aip lines.
- `C:\mscc-net9\MSCC-Remote.exe` is still 222208 bytes, 2026-10-31 15:13:30.

## Open items

MSCC-Remote was not started on Shack. The rule forbids running it. The first run is Stew's test in the checklist below. The installer grows by about 48 MB when Stew compiles it. `stage-mscc-av-installer.ps1` still lists `MSCC-Remote.*` as a forbidden name and was not changed. Stew's installer reads `C:\mscc-av`, not the stage folder. MSCC-AV's own Launch Servers does nothing on Windows ("Launch: Linux only") and was not changed. The `.aip` shortcut edits are Stew's, by hand. `Avalonia.aip` still has setup name `mscc-av-R12-11-0-install`. PathCheck printed that one warning.

## Confirmation

No server or MSCC exe was run on Shack. No Connect. No pull, no merge, no rebase, no push, no `gh`. No exe or dll was committed. Only the ten named files were edited, plus this report. The archived project was not built. `C:\mscc-net9` was not written. The servers and the client source were not edited. `Avalonia.aip` and `Avalonia.aip.bak-2026-12-11-1706` were not modified, staged, or committed. The real `%LocalAppData%` was not touched. `C:\mscc-av` was written only by `deploy-to-working-folder.ps1`. No new protocol command. App version stays 1.8.0. Kit stays R12-02-0.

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
