# cmd-122 report (windows-shack)

Date: 2026-11-30. Host: windows-shack. Checkout: `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`.

Avalonia stays **1.8.0**. No push, no pull, no merge, no rebase, no installer, no GitHub Release. No new protocol command and no server change. `Controls/UiChromeTheme.cs` was not edited. Nothing was started, connected, or opened on Shack.

## Commit

`7328d19e6c5b640be98de7fdc30d7b9b6f10b88a`

Message:

```
Avalonia: save spectrum colors and waterfall palette into the current skin
```

Parent: `058932843a7ff086353369e3b9fa54e9ee8fe531` ("cmd-122 brief: Avalonia save spectrum colors and waterfall palette into the skin").

9 files changed, 457 insertions, 9 deletions. `git add` of those nine paths only. After the commit, `git status --short` was empty and `git diff --name-only` was empty.

**HEAD vs the brief.** The brief says it was written on top of `33f5586c`. At the start of this work `HEAD` was already `05893284` (the brief commit itself). `git rev-list --left-right --count origin/main...HEAD` was not refreshed with `git fetch`. On the local `origin/main` ref it was `0 1` before this code commit (behind 0, ahead 1) and `0 2` after it. Nothing was fetched, pulled, merged, or rebased. The code commit is on `05893284`. Not pushed.

No process was running from `C:\mscc-avalonia` at the start, so nothing was closed and nothing was killed.

## Files changed

`git show --name-only 7328d19e6c5b640be98de7fdc30d7b9b6f10b88a`:

- `Avalonia/src/MSCC.Avalonia/Controls/SpectrumDisplaySettings.cs`
- `Avalonia/src/MSCC.Avalonia/MsccDialog.cs`
- `Avalonia/src/MSCC.Avalonia/Skins/Skin.cs`
- `Avalonia/src/MSCC.Avalonia/Skins/SkinFile.cs`
- `Avalonia/src/MSCC.Avalonia/Skins/SkinManager.cs`
- `Avalonia/src/MSCC.Avalonia/ViewModels/SkinEditorViewModel.cs`
- `Avalonia/src/MSCC.Avalonia/Views/MainWindow.axaml` (SKINS block: **Save to Skin** only)
- `Avalonia/src/MSCC.Avalonia/Views/MainWindow.axaml.cs`
- `Avalonia/src/MSCC.Avalonia/Views/SpectrumWaterfallWindow.axaml`

`MainViewModel.cs` did not need a change. Save to Skin uses the existing `AcceptCustomSkin`. `SkinDerive.cs` and `SpectrumWaterfallWindow.axaml.cs` were not changed. The work-area brushes are `DynamicResource`, so they follow `SkinManager` resource updates without a `SkinChanged` handler.

Untouched, as required: `Controls/UiChromeTheme.cs`, `Protocol/Opcodes.cs`, the WPF client, `mscc-ui/`, `rpi/`, `Solidus/`, `installers/`, `linux/`, `Avalonia/*.aip`, the publish and deploy scripts, the `.csproj` (Avalonia `Version` is still `1.8.0`). Stew's files were not staged. `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, and `%LocalAppData%\MSCC-Avalonia` were not read or written. `C:\mscc-net9` was not touched. Desk tests used `%TEMP%\mscc-122-test\` only. They call `Format`, `TryWrite`, `TryParse`, and `TryRead` against that folder. `TrySave` was called only with Steel / Classic / Dark / Olive, which returns before it creates the skins folder. `SkinFile.Folder` and `SkinManager.LoadCustom` were not called.

## New .skin keys

Optional, same names as the client ini. Written only when the value is present on the `Skin`. A missing or invalid value stays absent. No BLACK, SCOPE, or Enhanced stand-in.

```
SPECTRUM_BACKGROUND=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|CUSTOM>
SPECTRUM_BACKGROUND_RGB=#RRGGBB
SPECTRUM_FILL=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|SCOPE>
SPECTRUM_LINE=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK>
WF_PALETTE=<Red/Yellow|Enhanced|Spectran|BlackWhite>
```

One `WF_PALETTE`. The file does not store `HF_WF_PALETTE` or `LF_WF_PALETTE`. It does not store dB CAL, grid, smoothing, baseline, zoom, SPECTRUM SIZE, waterfall HIGH / LOW / GAIN / ZERO, time marks, or per-band levels. `Format` adds a key only inside `if (skin.… != null)` (`SkinFile.cs` 511–520).

Save to Skin and Create Skin **Save As** stamp all five from the live `AppearanceSettings` and the live `SpectrumDisplaySettings.WaterfallPalette` (`SkinManager.StampLiveSpectrum`, lines 101–110). Export copies whatever keys the selected skin already has (`MainWindow.axaml.cs` export). A built-in has none, so its export stays without them. Import copies the keys `TryParse` kept onto the new custom skin before `TrySave`.

## Where apply sets both banks

`SkinManager.Apply` calls `ApplySpectrum` (lines 116–141) after the face resources.

- No keys: return. Built-ins and old files leave BACKGROUND, FILL, LINE, and the palette alone.
- A present background name goes through `SetSpectrumBackground`. Custom RGB is passed only when that name is `CUSTOM`.
- RGB alone (no background key) goes through `SetSpectrumBackgroundRgb`.
- Fill and line go through `SetSpectrumFill` and `SetSpectrumLine`.
- `WF_PALETTE` calls `SpectrumDisplaySettings.SetWaterfallPaletteBothBanks` (lines 272–283). That sets the live palette, `HfBank.WaterfallPalette`, and `LfBank.WaterfallPalette`. It does not write bank levels.

`SetWaterfallPalette` is still the active-bank setter. The skin path does not use it alone.

Selecting a skin (`SelectSkin`), startup apply, Create Skin **Save As** (`AcceptCustomSkin`), and Save to Skin all go through `SkinManager.Apply`. Create Skin **Apply** uses a draft with no color keys, so spectrum and palette stay as they are. The ini auto-save is unchanged: appearance and spectrum `Changed` still schedule the client ini save. Save to Skin is an extra `.skin` write.

A named background plus an RGB key does not call `SetSpectrumBackgroundRgb`, because that API forces `CUSTOM`. The RGB is stored for round-trip and is applied when the background is `CUSTOM`, or when the background key is absent.

## Built-in "save as a new skin"

**Save to Skin** is in the SKINS `WrapPanel`, after **Create Skin…** and before **Export…**.

Custom skin: rewrite that file with `TrySave`, keep NAME / FACE / TEXT / BUTTON / BACKLIGHT, write the five live color keys, `AcceptCustomSkin` (stays selected), status `Saved spectrum colors to skin <name>.`

Built-in (Steel / Classic / Dark / Olive): do not overwrite it. Confirm, exact text:

`Built-in skins can't be changed. Save as a new skin?`

Cancel does nothing. Confirm opens `MsccDialog.PromptAsync` ("Name for the new skin."). Cancel, Esc, or X does nothing. An empty name or a built-in name is rejected. A name that already exists asks to save as `SkinFile.NextCopyName` instead; No does nothing. The new skin takes the built-in's face / text / button, the current backlight slider, and the live spectrum colors and palette. `AcceptCustomSkin` selects it.

**Restore defaults** is unchanged. Picking Steel / Classic / Dark / Olive does not apply spectrum colors, because those skins have no keys.

## Sliders are never stored

`Format` writes only NAME, TAG, FACE, TEXT, BUTTON, BACKLIGHT_PERCENT, and the five color keys when present. Apply changes none of dB CAL, grid, baseline, zoom, waterfall HIGH / LOW / GAIN / ZERO, or per-band levels. The desk test sets those, applies a full color skin, and checks they stay put. Bank level fields (`HfBank` / `LfBank` high, baseline, gain) stay put while both palettes change.

## Desk tests

Not committed. `%TEMP%\mscc-122-test\check\`. Output:

```
PASS round-trip Red/Yellow wrote=True same=True sliders=False err=
PASS round-trip Enhanced wrote=True same=True sliders=False err=
PASS round-trip Spectran wrote=True same=True sliders=False err=
PASS round-trip BlackWhite wrote=True same=True sliders=False err=
PASS canonical names bg=CUSTOM rgb=#A1B2C3 fill=SCOPE line=RED pal=Red/Yellow warns=0
PASS old skin has no spectrum keys has=False text=# MSCC Avalonia skin|NAME=Old|TAG=LowCPU|FACE=#3E4A58|TEXT=#EEF2F6|BUTTON=#1C1F24|BACKLIGHT_PERCENT=100|
PASS invalid keys stay absent warns=SPECTRUM_FILL was not a valid color; left unchanged. / WF_PALETTE was not a valid palette; left unchanged. / SPECTRUM_BACKGROUND_RGB was not a valid color; left unchanged.
PASS palette-only skin pal=BlackWhite
PASS TrySave rejects Steel ok=False error="Steel" is a built-in name. Pick another.
PASS TrySave rejects Classic ok=False error="Classic" is a built-in name. Pick another.
PASS TrySave rejects Dark ok=False error="Dark" is a built-in name. Pick another.
PASS TrySave rejects Olive ok=False error="Olive" is a built-in name. Pick another.
PASS apply full skin sets colors and both banks bg=CUSTOM rgb=112233 fill=GREEN line=YELLOW live=Red/Yellow hf=Red/Yellow lf=Red/Yellow
PASS apply does not change sliders or bank levels db=7.5 grid=-30/-140 base=61 zoom=3 wf=-55/-120 gain=17 zero=9
PASS old skin apply leaves spectrum alone bg=CUSTOM pal=Red/Yellow base=61
PASS palette-only apply leaves background bg=CUSTOM fill=GREEN pal=BlackWhite hf=BlackWhite
PASS invalid skin apply invents nothing bg=CUSTOM pal=BlackWhite
ALL PASS
```

Exit code 0. Lowercase `custom` / `#a1b2c3` / `scope` / `red` / `redyellow` come back as `CUSTOM`, `#A1B2C3`, `SCOPE`, `RED`, `Red/Yellow`. `Nope` does not become Enhanced. A palette-only file does not reset BACKGROUND. Applying the invalid parse does not change live colors.

## Builds

`dotnet build Avalonia\MSCC.Avalonia.sln -c Release`: succeeded, 0 errors, 9 warnings, all pre-existing:

- `CS8602` `UdpRadioService.cs` 410, 469
- `CS8625` `UdpRadioTransport.cs` 292
- `CS0162` `UdpRadioService.cs` 1807, 1863, 2405
- `CS0067` `AmpTempReported` (144), `AmpCurrentReported` (145)
- `CS0414` `MainViewModel._suppressAlcCommand` (71)

`publish-for-windows.ps1` from `Avalonia\`: both publishes finished. Framework-dependent `publish\win-x64` and self-contained `publish\win-x64-sc`. The first publish printed the same nine warnings and 0 errors. No exe was run after that.

The brief's verify step is that Windows publish build. A separate Linux-path build was not in this brief and was not run.

## Publish and deploy

`powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1`

```
Deploy summary
Files copied: 235
Files removed: 0
Bytes freed: 0
Target size: 163436579
Exe version: 1.8.0.0
Exe timestamp: 2026-11-30 09:02:25
Server exe versions:
  Mscc-trans.exe (no VERSIONINFO resource) (259584 bytes)
  mscc-recv.exe (no VERSIONINFO resource) (252416 bytes)
  ms-sdr-MKII.exe (no VERSIONINFO resource) (388608 bytes)
Host scripts copied: Start-MsccServers.bat, runhidden.vbs, Install-MsccServers-AtBoot.bat, Start-MsccServers-README.txt
Target: C:\mscc-avalonia
```

A later file read of `C:\mscc-avalonia\MSCC.Avalonia.exe`: length 222720, last write 2026-11-30 09:02:25, `FileVersion` 1.8.0.0, `ProductVersion` `1.8.0+7328d19e6c5b640be98de7fdc30d7b9b6f10b88a` (the assembly version property is still 1.8.0; the `+` suffix is the SDK source revision of this commit). A read-only process query found no process whose executable path starts with `C:\mscc-avalonia\`. The deploy did not refuse. No process was killed. `MSCC.Avalonia.exe` was not started. No Connect. No COM or audio. `Initialize.bat` and `Add-MsccFirewall.ps1` were not run.

Server byte sizes in the working folder are unchanged (Mscc-trans 259584, mscc-recv 252416, ms-sdr-MKII 388608).

## Confirmation

Nothing was started, connected, or opened on Shack. Stew's files stayed unstaged. `%LocalAppData%` was not read or written. `C:\mscc-net9` was not touched. The only real folder this job wrote, besides the git commit of the nine source files, is `C:\mscc-avalonia`, and only through the deploy script. Publish output is not committed.

## Deviations

- No `UiChromeTheme.cs` edit. Spectrum colors go through `SetSpectrumBackground`, `SetSpectrumBackgroundRgb`, `SetSpectrumFill`, and `SetSpectrumLine`.
- `MainViewModel.cs` was left as it is. The button handler is in `MainWindow.axaml.cs` and selects the skin with `AcceptCustomSkin`.
- A named BACKGROUND plus `SPECTRUM_BACKGROUND_RGB` does not force CUSTOM. RGB is applied with CUSTOM, or by itself when the background key is missing.
- If the new name from a built-in already exists, the dialog offers `NextCopyName` instead of only rejecting it. Empty and built-in names are still rejected.
- `git fetch` was not run. The behind/ahead count above is against the local `origin/main` ref.

## Stew's check (printable; not run)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon.
- [ ] Settings tab: **Save to Skin** sits with Create Skin / Export / Import.
- [ ] Pick a **custom** skin (or Create Skin, Save As, then use that). Change S/W BACKGROUND, FILL, LINE, and PALETTE COLOR. Press **Save to Skin**. Status confirms it. Export that skin and open the `.skin` file: it has `SPECTRUM_BACKGROUND`, `SPECTRUM_BACKGROUND_RGB`, `SPECTRUM_FILL`, `SPECTRUM_LINE`, and `WF_PALETTE`. No slider values in the file.
- [ ] Change the S/W colors to something else, then pick that custom skin again: BACKGROUND / FILL / LINE / PALETTE return to what you saved. Grid, BASELINE, dB CAL, zoom, and waterfall HIGH / LOW / GAIN / ZERO stay at the values you had, not values from the skin.
- [ ] Switch radio model (Proficio / Geminus): **both** banks use the skin's palette after apply. The per-band level sliders on each band are unchanged.
- [ ] Pick Steel (or another built-in): spectrum colors do **not** jump. Press **Save to Skin**: you get `Built-in skins can't be changed. Save as a new skin?` Confirm, enter a new name, and a new custom skin appears and is selected, with the current colors stored.
- [ ] Import an **old** `.skin` that has no color keys: face / text / buttons apply; spectrum and palette stay as they were.
- [ ] S/W window shows: `To keep these colors with a skin, use Save to Skin on Settings.` The work area follows the skin (not a bright white panel) and updates when you change skins. Color lists and input boxes stay readable. Client colors still persist after a restart (ini auto-save still works).
