# cmd-122 -- Avalonia: save spectrum colors and waterfall palette into the current skin

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files:** under `Avalonia/src/MSCC.Avalonia/`: `Skins/Skin.cs`, `Skins/SkinFile.cs`, `Skins/SkinDerive.cs`, `Skins/SkinManager.cs`; `Views/MainWindow.axaml` (the Settings **SKINS** block only: add **Save to Skin**); `Views/MainWindow.axaml.cs` (Save to Skin click and the built-in "save as a new skin" flow); `ViewModels/MainViewModel.cs` (only what that flow needs); `ViewModels/SkinEditorViewModel.cs` (**Save As** also stores the current spectrum colors and palette); `Views/SpectrumWaterfallWindow.axaml` and, if needed, `Views/SpectrumWaterfallWindow.axaml.cs` (hint text + work-area skin colors); `Controls/SpectrumDisplaySettings.cs` only if you need a small helper that sets the waterfall palette on **both** HF and LF banks plus live (do not put sliders or levels into a skin); `MsccDialog.cs` only if you must add a name-prompt (it has Alert / Confirm / YesNo today, no text prompt). Plus the report file `.mscc-coord/cmd-122-report.md`.
>
> **Do not edit** `Controls/UiChromeTheme.cs` (AppearanceSettings lives in that file: **read and write spectrum colors only through its existing public API**. If a change in that file looks unavoidable, **STOP and report**; do not edit it). **Do not edit** the WPF client or anything under `mscc-ui/`, `rpi/`, `Solidus/`, `installers/`, `linux/`, `Protocol/Opcodes.cs`, `Avalonia/*.aip`, the publish or deploy scripts, or the `.csproj` (no new packages). **No new protocol command, no server change.**
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write). Desk tests use `%TEMP%\mscc-122-test\` only, and only `SkinFile.Format` / `TryWrite` / `TryParse` / `TryRead` against files in that folder -- **never** `SkinFile.TrySave`, `SkinFile.Folder`, or `SkinManager.LoadCustom`, which point at the real skins folder under `%LocalAppData%`. The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; anything other than your edits (his notes, `Avalonia.aip`) stays unstaged.
>
> **Stop and report (do not work around):** a fix here turns out to need an edit in `UiChromeTheme.cs` (say what and why; do not add it); a build fails for a reason outside the allowed files; the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of `33f5586c`. Line numbers below are at that commit; search by text if they have moved. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so.

## Why (Stew, 2026-11-30, morning ET)

Stew picks or creates a skin on the Settings tab, then adjusts the S/W spectrum colors and waterfall palette to match that skin. Those colors today are saved only in `mscc-avalonia.ini`. They are not stored in the `.skin` file, so Export / Import and "pick this skin later" do not bring the spectrum colors back. He also wants the S/W window work area to follow the skin (it reads as bright white) instead of sitting in your face.

**Wanted:** a **Save to Skin** button on the Settings SKINS block that writes the current spectrum colors and the waterfall palette into the selected custom skin. Selecting that skin later restores those colors. Sliders and levels stay out of the skin, so an imported skin never overwrites the operator's dB / grid / waterfall levels.

## What is already there (do not reinvent)

- Settings SKINS block (`Views/MainWindow.axaml` around 1500-1588): Steel / Classic / Dark / Olive, custom-skin list, buttons **Create Skin…**, **Export…**, **Import…**, **Delete**, **Restore defaults**, plus BACKLIGHT. No Save to Skin yet.
- Create Skin editor (`Views/SkinEditorWindow.axaml`, `ViewModels/SkinEditorViewModel.cs`): **Save As**, **Apply**, **Close**. Save As writes face / text / button / backlight only (`SkinFile.TrySave`).
- `.skin` file format (`Skins/SkinFile.cs`, `Format` around 416-429): `NAME`, `TAG=LowCPU`, `FACE`, `TEXT`, `BUTTON`, `BACKLIGHT_PERCENT`. `TryParse` already ignores unknown keys (comment at line 377: "TAG and unknown keys are ignored.").
- Custom skins live in `%LocalAppData%\MSCC-Avalonia\skins` (`SkinFile.Folder`). Built-in names Steel / Classic / Dark / Olive are rejected by `TrySave` (`IsBuiltInName`). Delete is already disabled on a built-in (`IsCustomSkinSelected`).
- `SkinManager.Apply` writes face / text / button brushes into `Application.Resources` only. It does **not** touch spectrum or palette. `SkinChanged` is raised after apply.
- Spectrum colors live in `AppearanceSettings` (`Controls/UiChromeTheme.cs`, starting at line 271). Public API you may call, and must not change: `SpectrumBackground`, `SpectrumBackgroundRgb`, `SpectrumFill`, `SpectrumLine`, `SetSpectrumBackground`, `SetSpectrumBackgroundRgb`, `SetSpectrumFill`, `SetSpectrumLine`. Lists: BACKGROUND `RED/BLUE/GREEN/YELLOW/WHITE/BLACK/CUSTOM`; FILL the same plus `SCOPE`; LINE the named colors, default `GREEN`.
- Waterfall palette lives in `SpectrumDisplaySettings` / `SpectrumSwBank` (`Controls/SpectrumDisplaySettings.cs`). Names from `WaterfallPalettes.cs`: `Red/Yellow`, `Enhanced` (default), `Spectran`, `BlackWhite`. It is **per radio bank** (HF / LF), not per band. `SetWaterfallPalette` today sets the live value and the **active** bank only. Per-band saves (`SwBandLevels`) are BASELINE and waterfall HIGH / LOW / GAIN / ZERO only -- those must stay out of the skin.
- Client ini (`Services/ClientSettingsStore.cs`) already auto-saves on a 400 ms timer (`MainViewModel.ScheduleSaveClientSettings`, hooked to both `Changed` events) and on exit. Keys: `SPECTRUM_BACKGROUND`, `SPECTRUM_BACKGROUND_RGB`, `SPECTRUM_FILL`, `SPECTRUM_LINE`, live `WF_PALETTE`, plus `HF_WF_PALETTE` / `LF_WF_PALETTE`. **This auto-save stays.** Save to Skin is an extra write into the `.skin` file, not a replacement for the ini.
- S/W window (`Views/SpectrumWaterfallWindow.axaml`): only action button is **Close**. The chrome already uses some `DynamicResource` face / well / text brushes; the work area still reads as bright white (default control surfaces, list-box items, or a brush that does not follow the skin). Color list boxes (`ListBox.sw-color`, `ListBox.sw-palette`) are hardcoded `#111111`. Input value boxes use the fixed gray input palette from cmd-120 -- **do not recolor those**.
- WPF uses the same `.skin` format (`mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/Skins/SkinFile.cs` line 378: "TAG and unknown keys are ignored."). New keys in an Avalonia export will not break WPF. A note for Ron is already in `.mscc-coord/NOTE-FOR-RON-skin-spectrum-keys-2026-11-30.md`. **Do not edit WPF.**

## Changes

### 1. New optional keys on the skin (colors only)

Add optional fields on `Skin` and read / write them in `SkinFile`. Use the **same names as the client ini** so the two stay obvious:

```
SPECTRUM_BACKGROUND=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|CUSTOM>
SPECTRUM_BACKGROUND_RGB=#RRGGBB
SPECTRUM_FILL=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|SCOPE>
SPECTRUM_LINE=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK>
WF_PALETTE=<Red/Yellow|Enhanced|Spectran|BlackWhite>
```

- The skin stores **one** `WF_PALETTE` (the live palette at save time). It does **not** store `HF_WF_PALETTE` / `LF_WF_PALETTE` as separate keys.
- Write all five keys when Save to Skin or Create Skin **Save As** captures the current colors. On export of a custom skin, write the keys the skin already has. A built-in has no spectrum keys: Export of a built-in stays without them (the operator uses Save to Skin first if they want a custom file that includes colors).
- On parse: a missing key stays absent (null / not present). An invalid value is a warning and that key stays absent. **Do not invent defaults** (BLACK, Enhanced, and so on) for a missing or bad key -- a default that then gets applied would overwrite the operator's current colors.
- `Format` writes a key only when it is present on the `Skin`. Old files without the keys still round-trip as they do today.
- **Never** store sliders or levels in a skin: no dB CAL, grid, smoothing, baseline, zoom, SPECTRUM SIZE, waterfall HIGH / LOW / GAIN / ZERO, time marks, or per-band levels. Importing or applying a skin must not change those.

### 2. Save to Skin on the Settings tab

In the SKINS `WrapPanel`, add a button **Save to Skin** beside **Create Skin…** / **Export…** / **Import…**. Tooltip: it saves the current spectrum BACKGROUND (and custom RGB), FILL, LINE, and waterfall palette into the selected skin.

**Selected skin is custom:** rewrite that skin's `.skin` file, keeping its NAME / FACE / TEXT / BUTTON / BACKLIGHT_PERCENT, and writing the five color keys from the live `AppearanceSettings` and the live waterfall palette. Then keep that skin selected. Status line confirms the save (name the skin).

**Selected skin is a built-in (Steel / Classic / Dark / Olive):** do not overwrite the built-in. `MsccDialog` warning, exact text:

`Built-in skins can't be changed. Save as a new skin?`

If the operator cancels, do nothing. If they confirm, prompt for a name (add a small `MsccDialog` text prompt if you need one; keep it in the same style as the other dialogs). Reject an empty name, a built-in name (same `IsBuiltInName` rule as `TrySave`), and a name that already exists (or offer `SkinFile.NextCopyName`). The new custom skin takes the selected built-in's face / text / button, the current backlight, and the current spectrum colors + palette. Select the new skin after a successful save.

`Restore defaults` stays as it is. Do not invent spectrum defaults for built-ins, and do not apply spectrum colors when the operator picks Steel / Classic / Dark / Olive (those built-ins have no color keys).

### 3. Apply a skin: colors if the keys are present, otherwise leave them alone

When the operator selects a skin, or Create Skin **Apply** / **Save As** applies one, `SkinManager.Apply` (or the one place that already applies the skin) must:

- If **none** of the five keys are present: leave spectrum BACKGROUND / FILL / LINE and the waterfall palette untouched (old skins, and every built-in).
- If **one or more** keys are present: apply each present key through the existing public API; leave any missing key as it is. A file that only has `WF_PALETTE` must not reset BACKGROUND.
- For `WF_PALETTE`: set the **live** palette and **both** HF and LF banks (`HF_WF_PALETTE` and `LF_WF_PALETTE` in the next ini save). `SetWaterfallPalette` alone is not enough (it only writes the active bank). Add a small helper on `SpectrumDisplaySettings` if that is cleaner than writing both banks at the call site.
- Then the usual ini auto-save runs, so the ini matches the skin just applied.
- Confirm sliders and levels are unchanged (section 1).

### 4. Create Skin Save As, Export, Import

- **Save As** in the Create Skin editor already writes a new custom `.skin` from the editor's face / text / button / backlight. Also capture the **current live** spectrum colors and palette at save time (from `AppearanceSettings` and `SpectrumDisplaySettings`, not from the color picker in the editor) and store the five keys.
- **Export…** writes whatever keys the selected skin already has (so a custom skin that was saved with colors keeps them). Import reads those keys (`TryParse`) and `TrySave`s them onto the new custom skin. If that skin is then selected, section 3 applies.

### 5. S/W window: hint text and work-area skin colors

- Add this hint text, exact wording, in the S/W window (under the title or at the foot of the work area, readable against the skin):

`To keep these colors with a skin, use Save to Skin on Settings.`

- The work area that currently reads as bright white must use the current skin's face and text (`DynamicResource` skin resources, the same family as the main window: `UiFaceBaseBrush` / `UiWellFillBrush` / `UiFaceTextBrush` or the matching face resources). It must update **live** when the skin changes (`DynamicResource` plus `SkinManager.SkinChanged` if a static style is stuck). Keep the FILL / BACKGROUND / LINE / PALETTE list boxes readable (dark list on a light skin, and still readable on Dark / Olive). Do not restyle the fixed gray input value boxes (cmd-120). Do not change S/W behavior or slider ranges.

### 6. Desk tests (in `%TEMP%\mscc-122-test\` only)

A small throwaway program or the existing test style is fine. Do not commit the scratch. Cover at least:

- Round-trip a `.skin` **with** the five keys: `Format` / `TryWrite` / `TryParse` / `TryRead`; values come back the same, including `CUSTOM` + `SPECTRUM_BACKGROUND_RGB` and each palette name.
- Round-trip / parse an **old** `.skin` with only NAME / FACE / TEXT / BUTTON / BACKLIGHT_PERCENT: no spectrum keys present; applying that skin in logic leaves spectrum / palette unchanged.
- `TrySave` (if you test the name check, do it without writing under `%LocalAppData%`) still rejects Steel / Classic / Dark / Olive.
- Apply a skin that has the keys: live palette and **both** banks change; BACKGROUND / FILL / LINE change; dB CAL, grid, baseline, zoom, and waterfall HIGH / LOW / GAIN / ZERO do **not** change.
- Invalid or missing individual keys do not invent a default that then gets applied.

## Verify

- The project builds (the usual Avalonia Windows build the publish script uses).
- `git status --short` shows only the allowed files you changed.
- Desk-test output is in the report (pass / fail per bullet).
- You did not start a server, the exe, or Connect, and you did not touch `%LocalAppData%`.

## Commit, publish and deploy, then the report file

1. Commit the code (commit only, no push; `git add` specific paths). Message: `Avalonia: save spectrum colors and waterfall palette into the current skin`.
2. From `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it (still write the report, step 3).

3. Write your **full report** to `.mscc-coord/cmd-122-report.md`: code commit hash; files changed; the exact new `.skin` keys and where apply sets both banks; the built-in "save as a new skin" flow; confirmation that sliders are never stored; the test outputs; both build results; `git diff --name-only`; the publish and deploy summaries (new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`); confirmation that nothing was started, connected or opened on Shack and that Stew's files and `%LocalAppData%` are untouched. Commit it on its own (`git add .mscc-coord/cmd-122-report.md`; message `cmd-122 report`). No push.
4. **Reply in chat with only:** the report commit hash and the path `.mscc-coord/cmd-122-report.md`.

## Not in this cmd

No WPF edits (Ron can add the same keys later; his parser already ignores them). No `UiChromeTheme.cs`. No server or protocol change. No installer or release. No change to per-band or per-bank slider persistence. No tint slider (that is a later cmd if Stew wants it). Avalonia stays 1.8.0.

## Stew's check (printable; Shack)

- [ ] Close MSCC and the servers before Build runs. After Build, start MSCC from the desktop icon.
- [ ] Settings tab: **Save to Skin** sits with Create Skin / Export / Import.
- [ ] Pick a **custom** skin (or Create Skin, Save As, then use that). Change S/W BACKGROUND, FILL, LINE, and PALETTE COLOR. Press **Save to Skin**. Status confirms it. Export that skin and open the `.skin` file: it has `SPECTRUM_BACKGROUND`, `SPECTRUM_BACKGROUND_RGB`, `SPECTRUM_FILL`, `SPECTRUM_LINE`, and `WF_PALETTE`. No slider values in the file.
- [ ] Change the S/W colors to something else, then pick that custom skin again: BACKGROUND / FILL / LINE / PALETTE return to what you saved. Grid, BASELINE, dB CAL, zoom, and waterfall HIGH / LOW / GAIN / ZERO stay at the values you had, not values from the skin.
- [ ] Switch radio model (Proficio / Geminus): **both** banks use the skin's palette after apply. The per-band level sliders on each band are unchanged.
- [ ] Pick Steel (or another built-in): spectrum colors do **not** jump. Press **Save to Skin**: you get `Built-in skins can't be changed. Save as a new skin?` Confirm, enter a new name, and a new custom skin appears and is selected, with the current colors stored.
- [ ] Import an **old** `.skin` that has no color keys: face / text / buttons apply; spectrum and palette stay as they were.
- [ ] S/W window shows: `To keep these colors with a skin, use Save to Skin on Settings.` The work area follows the skin (not a bright white panel) and updates when you change skins. Color lists and input boxes stay readable. Client colors still persist after a restart (ini auto-save still works).

## Next: cmd-123

Avalonia match WPF forced RX on an SWR fault even when the Settings meter box is unticked (Stew agreed with Ron, 2026-11-30) + SWR meter hostname lookup (port Ron's R11-30-1, so a name like `hf-swr-meter.local` is looked up and is not compared raw against the meter's IP).
