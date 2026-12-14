# cmd-111 — Avalonia Create Skin editor (HSB picker, live samples, custom .skin files)

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Do not edit** `rpi/`, `Solidus/`, `installers/rpi/`, the WPF client (`mscc-ui/windows-work-tree/mscc-mscc/mscc-new`), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`**; call its public API only (`UiChromeTheme.Lighten` / `Darken`, as `SkinManager` already does). No new radio protocol commands. Never commit bin/obj/publish/.deb/VS files, screenshots, test skin files, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Scope guard.** Colors and one new window. The four built-in skins stay exactly as they are (their hex values and look do not change). No layout change to the main window except the SETTINGS skin area described in §6. Fixed colors are not editable and are the same in every skin: selected blue, TX red, check green `#2E9E4F` / `#1F7A38`, the VFO LCD and its ink, meter arcs and readouts, spectrum and waterfall data, and the log text area. **Export / Import / Delete are NOT in this command** (they are the next cmd, and read and write the same `.skin` file defined below).
>
> **Time box.** One implementation pass, then **one screenshot pass**: the editor at 1024×600 with each of Skin, Text, and Buttons selected; SETTINGS with one custom skin in the list; the main window after Save As. Screenshots go in `/tmp` and are deleted afterward. Delete any test `.skin` file you made under the skins folder when done. Do **not** create test windows, test projects, or scratch files in the repo.

Follows cmd-110 (Build `db8276a0`) on top of the cmd-109 skin layer (`4192c0ad`). Line numbers are from `db8276a0`; read the files before editing.

## What exists (read these first)

| File | What it gives you |
|---|---|
| `Skins/Skin.cs` | `Skin` (required `Name`, `Tag`, `FaceTop/Mid/Bottom`, `SheenAlpha`, `VignetteAlpha`, `Etch`, `EtchLight`, `Text`, `HeadingShadow`, `Warn`, `Ok`, `BarTop/Mid/Bottom`, `BarText`, `BarSlotOff`, `WellFill`, `ValueBox`, `ValueBoxBorder`, optional `HoverStops`/`PressedStops`/`Overrides`), `Skin.Hex(string)`. |
| `Skins/SkinManager.cs` | `Apply(string)` / `Apply(Skin)`, `Get`, `CanonicalName`, `Current`, `SkinChanged`; private `Write(Skin)` puts every skin key into `Application.Current.Resources` and the 12 legacy keys back after `AppearanceSettings`; built-ins in `Build()`. |
| `ViewModels/MainViewModel.cs` | `SelectedSkinName` (~8622), `SelectSkin` command (~8638), `ResetUiChrome` (Steel, ~8650), `LoadClientSettings` applies the saved skin (~8249), `BacklightPercent` (~8493, 20–100), `ScheduleSaveClientSettings()`. |
| `Services/ClientSettingsStore.cs` | `ConfigBase` (internal), `StorePath` = `<ConfigBase>/MSCC-Avalonia/mscc-avalonia.ini`, `SKIN=` read at ~1061 through `CanonicalSkin` (~1082, built-ins only today). |
| `Views/MainWindow.axaml` | SETTINGS skin card (~1501–1560): four `mscc-bar` skin buttons in a 4-column grid, then Create Skin (disabled), Restore defaults, BACKLIGHT row. |
| `Views/MainWindow.axaml.cs` | `SwButton_OnClick` (~88): single-instance S/W window, `Show(this)`; copy that pattern. |
| `Views/SpectrumWaterfallWindow.axaml` | The window style to copy: `Window.Background` `UiWindowBackgroundBrush`, a root `Panel` with the three faceplate `Border`s (`UiFaceBaseBrush`, `UiFaceSheenBrush`, `UiFaceVignetteBrush`, no texture), `Grid Margin="6"`, `mscc-bar` buttons, cmd-103 boxed value (`UiValueBoxBrush` / `UiValueBoxBorderBrush`, bold `UiFaceTextBrush` 11 pt), `Icon="/Assets/mscc-ui.png"`. |
| `Views/ScreenFit.cs` | `ScreenFit.CapToWorkingArea(window)`. |
| `App.axaml` | `Slider.mscc-physical` (~736: `Theme` = `MsccPhysicalSliderTheme`, `ctrl:SliderWheel.OneStepPerNotch="True"`), `Button.mscc-bar` / `mscc-selected`, `TextBlock.mscc-face-heading`. |

## 1. The skin file

One plain-text file per custom skin: **`<ConfigBase>/MSCC-Avalonia/skins/<name>.skin`** (on Linux `~/.config/MSCC-Avalonia/skins/<name>.skin`; Windows `%LocalAppData%\MSCC-Avalonia\skins\`). Use the same `ConfigBase` helper as the ini. Create the folder on first save.

```
# MSCC Avalonia skin
NAME=Custom 1
TAG=LowCPU
FACE=#3E4A58
TEXT=#EEF2F6
BUTTON=#1C1F24
BACKLIGHT_PERCENT=100
```

- One `key=value` per line, UTF-8, `#` starts a comment line, keys are case-insensitive, values trimmed, invariant culture.
- Keys: `NAME` (display name, 1–32 characters), `TAG` (`LowCPU` or `Flashy`; custom skins are written as `LowCPU`), `FACE`, `TEXT`, `BUTTON` (each `#RRGGBB`), `BACKLIGHT_PERCENT` (20–100, step 5).
- **Unknown keys are ignored. Missing or unparseable keys fall back to Steel's role** (`FACE` `#3E4A58`, `TEXT` `#EEF2F6`, `BUTTON` `#1C1F24`, backlight 100, tag `LowCPU`). Missing `NAME` = the file name without `.skin`.
- **File name** = the name with every character outside `A-Z a-z 0-9 space _ -` replaced by `_`, trimmed, at most 32 characters, then `.skin`. An empty result is rejected.
- Write atomically: write `<file>.tmp` in the same folder, then `File.Move(..., overwrite: true)`. A failed write shows a one-line message in the editor and never crashes or leaves the temp file behind.
- A custom skin may not use a built-in name (`Steel`, `Classic`, `Dark`, `Olive`, case-insensitive). On load, such a file is skipped. In the editor, Save As refuses it with the message `"Steel" is a built-in name. Pick another.`
- Two files with the same `NAME` (case-insensitive): the first by file name wins.

Only the three colors and the backlight are stored. Everything else comes from the derivation in §2, so a file stays small and Export/Import can simply copy it.

## 2. Derivation: three colors → a full `Skin`

New static helper `Skins/SkinDerive.cs`: `Skin FromRoles(string name, Color face, Color text, Color button, int backlight)`, plus `Contrast(Color, Color)`, `RelativeLuminance(Color)`, and `Rgb↔Hsb` helpers (standard HSV: H 0–360, S and B 0–100). The built-ins stay hand-written; this helper fits them closely and is used for custom skins only.

**FACE = `FaceMid`.** Let `L` = WCAG relative luminance of FACE and `V` = its HSB brightness (0–1). **Flat/light face if `L ≥ 0.35`** (Classic, `L` ≈ 0.63); otherwise gradient/dark (Steel `L` ≈ 0.06, Olive ≈ 0.08).

| Role | Gradient / dark face (`L < 0.35`) | Flat / light face (`L ≥ 0.35`) |
|---|---|---|
| FaceTop / FaceBottom | same H and S as FACE; brightness `V × 1.25` (cap 1.0) / `V × 0.64` | = FACE (flat) |
| SheenAlpha | `0x1F` | 0 |
| VignetteAlpha | `0x40` if `V < 0.15`, else `0x59` | 0 |
| Etch | FACE at brightness `V × 0.35`, alpha `0xB0` | FACE at `V × 0.62`, opaque |
| EtchLight | `#1AFFFFFF` if `V < 0.15`, else `#40FFFFFF` | `#FFFFFFFF` |
| HeadingShadow | `#C0000000` | `#00000000` (none) |
| Warn / Ok text | `#FFD08A` / `#A8EBC8` | `#9A5A00` / `#1E6B3A` |
| WellFill | `#222222` if `V ≥ 0.25`, else `#111111` | `#FFFFFF` |
| ValueBox / ValueBoxBorder | WellFill lifted by `0x22` per channel / ValueBox lifted by `0x44` | `#FFFFFF` / `#808080` |

I fitted this to the built-ins: applied to the Steel, Dark, and Olive `FaceMid` values it reproduces their `FaceTop` / `FaceBottom` within ±3 per channel.

**TEXT = `Text`** (all text and headings; headings stay bold). `HeadingShadow` and the roles above follow the face.

**BUTTON = `BarMid`.** Let `Vb` be its HSB brightness (same H and S for the other stops):

| Role | Dark button (`Vb < 0.5`) | Light button (`Vb ≥ 0.5`) |
|---|---|---|
| BarTop | brightness `Vb × 2 + 0.02` (cap 1.0) | `Vb + (1 − Vb) × 0.6` |
| BarBottom | `Vb × 0.45` | `Vb × 0.85` |
| BarText | `#F0F0F0` if the button's `L < 0.4`, else `#000000` (the same rule decides both columns) | |
| BarSlotOff | BarMid lifted by `0x1E` per channel | BarMid darkened by `0x3A` |

Hover and pressed stops use the existing defaults in `SkinManager.Write` (`HoverStops` / `PressedStops` left null). `Overrides` stays empty. `Tag` is `Low CPU`. The skin's `BacklightPercent` is the file value.

Expected accuracy for the buttons is within about ±16 per channel of the built-ins; that is fine. While implementing, check once that `FromRoles` on each built-in's roles looks right; do not commit that check.

**Contrast:** WCAG ratio `(L1 + 0.05) / (L2 + 0.05)` with sRGB linearization (`c ≤ 0.03928 ? c/12.92 : ((c+0.055)/1.055)^2.4`) and `L = 0.2126 R + 0.7152 G + 0.0722 B`. The editor compares TEXT against the **worst** of FaceTop, FaceMid, FaceBottom.

## 3. `Skin` and `SkinManager` changes

`Skins/Skin.cs`: add `bool IsCustom { get; init; }`, `int? BacklightPercent { get; init; }` (null for built-ins), and read-only role getters `RoleFace => FaceMid`, `RoleText => Text`, `RoleButton => BarMid`. Do not change any built-in value.

`Skins/SkinManager.cs`:
- Refactor `Write(Skin)` into `public static IReadOnlyDictionary<string, object?> BuildResources(Skin)`, which returns exactly the key → value map `Write` assigns today (derived brushes, text keys, heading effect, the 12 legacy keys, `Overrides`), and `Write` loops over it. A `null` value (no heading effect) keeps today's `SetOrClear` behavior in the app. Behavior of the built-ins must not change; the main window looks identical after this refactor.
- `LoadCustom()`: scan the skins folder for `*.skin`, build `FromRoles` skins, keep an ordered list `CustomSkins` (by `NAME`, case-insensitive). Never throws; bad files are skipped.
- `AddOrReplaceCustom(Skin)`; `Get(name)` and `CanonicalName(name)` resolve built-ins first, then custom names (case-insensitive); unknown → Steel.
- `Apply(Skin)` stays as it is (it does not persist).

## 4. The editor window

New `Views/SkinEditorWindow.axaml` / `.axaml.cs` and `ViewModels/SkinEditorViewModel.cs`. Single instance, opened from SETTINGS like the S/W window (§6). Constructor takes the `MainViewModel`.

**Window:** `Title="Create Skin"`, `Width="900" Height="540" MinWidth="820" MinHeight="480"`, `WindowStartupLocation="CenterOwner"`, `Icon="/Assets/mscc-ui.png"`, `Background="{DynamicResource UiWindowBackgroundBrush}"`, `Foreground="{DynamicResource UiFaceTextBrush}"`. Same three faceplate layers as the S/W window. Call `ScreenFit.CapToWorkingArea(this)` on `Opened`. The editor's own chrome always follows the **currently applied** skin; only the samples panel previews the edit. **It must fit 1024×600 with no horizontal scroll** at its default size and at MinWidth 820 (a vertical `ScrollViewer` around the picker column is fine at small heights).

**Layout** (`Grid Margin="6"`, rows `Auto,*,Auto`; main row columns `130, *, 260`):

1. **Left — edit list (130 px):** heading `EDIT` (`mscc-face-heading`), then three `Button Classes="mscc-bar"` items stacked, Height 28, Spacing 4: **Skin**, **Text**, **Buttons**. The picked item is lit blue (`Classes.mscc-selected`). Skin edits FACE, Text edits TEXT, Buttons edits BUTTON. Picking an item loads its current color into the picker.
2. **Middle — picker:** three labeled rows, each a label above a row of `[value box][bar]`:
   - `1. Pick a Hue` — value 0–360
   - `2. Pick a Saturation` — value 0–100
   - `3. Pick a Brightness` — value 0–100

   Each value box is an editable `TextBox` in the cmd-103 readout look (`UiValueBoxBrush` fill, `UiValueBoxBorderBrush` 1 px border, bold 11 pt `UiFaceTextBrush`, centered, Width 46, Padding `3,1`). The bar to its right is a wide `Slider` (`HorizontalAlignment="Stretch"`, min 200 px) whose track is the gradient and whose thumb is a thin white rectangle (Width 4, Height 20, white fill, 1 px black outline). Slider `Minimum`/`Maximum`/`SmallChange` are 0–360 / 0–100 / 0–100 with `SmallChange="1"` and `LargeChange="10"`.
   - **Hue bar:** red → yellow → green → cyan → blue → magenta → red (`#FF0000`, `#FFFF00`, `#00FF00`, `#00FFFF`, `#0000FF`, `#FF00FF`, `#FF0000`, equally spaced).
   - **Saturation bar:** white → the current hue at full saturation and brightness (`HSB(h, 100, 100)`).
   - **Brightness bar:** black → `HSB(h, s, 100)` (the current hue and saturation).
   - The three bars redraw live as the other sliders move: the VM exposes `IBrush HueBarBrush` (constant), `SatBarBrush`, `ValBarBrush` (new `LinearGradientBrush` objects on each change, only in this window), bound to each slider's track.
   - **Wheel:** one step per notch. Each bar slider sets `ctrl:SliderWheel.OneStepPerNotch="True"` (the same attached property `Slider.mscc-physical` sets). The visuals differ from the physical rail slider because a gradient bar and a white thumb are the point of the picture; give these sliders their own `ControlTheme` in the window's `Window.Resources` (track `Border` with `Background="{TemplateBinding Background}"`, 14 px tall, 1 px `UiSliderTrackBorderBrush` border; the white thumb). Do not change `MsccPhysicalSliderTheme` or `App.axaml`.
   - **Hex box:** below the picker, `HEX` label and an editable `TextBox` (Width 90, same box look), text `#RRGGBB`. Accepts `#RRGGBB` or `RRGGBB` (any case). Commit on Enter or lost focus; an invalid value reverts to the current hex and shows a red border for that moment. Keep it in two-way sync with the sliders.
   - **Typed values** in the three number boxes commit on Enter or lost focus, clamp to their range, and non-numeric text reverts.
   - **Sync rule (no feedback loop):** the last edit source wins and the color is never re-derived from rounded values. Slider or number edit → `HSB → RGB` gives the color; hex edit → the typed RGB is the color, and the H/S/B boxes and sliders are set from it (`RGB → HSB`, rounded) without recomputing the color. If S or B is 0 the hue slider keeps its current value instead of jumping to 0.
   - **Backlight row** (below the hex row): label `BACKLIGHT`, a real `Slider Classes="mscc-physical"` Width 160, `Minimum="20" Maximum="100" SmallChange="5" LargeChange="10" IsSnapToTickEnabled="True" TickFrequency="5"`, and the boxed `{0}%` readout (same look as the SETTINGS backlight row). It starts at the current `MainViewModel.BacklightPercent` and is saved with the skin.
   - **Contrast line** (below that): a `TextBlock` always showing `Text contrast X.X:1`. Below 4.5:1 it turns to the warn role (`UiFaceWarnTextBrush`) and reads `Low contrast X.X:1 (4.5:1 or better is recommended). Saving is still allowed.` It never disables a button.
3. **Right — samples panel (260 px):** a `Border` named `PreviewHost` with `CornerRadius="4"`, `ClipToBounds="True"`, the etch outline, and inside it the three faceplate layers plus the samples (padding 10, spacing 8). It shows, top to bottom:
   - heading `SAMPLE` (`mscc-face-heading`) and one line of body text
   - two `mscc-bar` buttons side by side: `Normal` and `Selected` (the second with `Classes="mscc-selected"`)
   - a real `Slider Classes="mscc-physical"` with its boxed value (static, `Value=60`, disabled for input)
   - two `CheckBox` items, one checked and one unchecked
   - a small VFO face (about 150×56): an `UiVfoBezelBrush` border, `UiVfoLcdBrush` fill, a black dim overlay (`Opacity` bound to the editor's backlight, `(100 − p) × 0.006`), the label `VFO A` in `UiVfoLabelBrush`, and digits `14.074.000` in `UiVfoDigitBrush` (Consolas, bold, 20 pt)
   - a small meter face (about 150×80) drawn in XAML: the same LCD fill and dim overlay, a tick arc and a needle in `UiVfoDigitBrush`, and the legend `S-METER` in `UiVfoLabelBrush`. **Do not embed the real `AnalogSMeterControl`** (its dim binding is typed to `MainViewModel`).
   - Every sample uses `DynamicResource` brushes, so it follows the preview.

   **Preview mechanism (the main window must not change):** on every edit the VM builds `SkinDerive.FromRoles(...)` and `SkinManager.BuildResources(skin)`; the code-behind copies that map into **`PreviewHost.Resources`** (each key set on the host, never on `Application.Current.Resources`). The samples resolve their `DynamicResource` keys from the host first, so only the panel changes. A `null` heading effect is written to the host as a `DropShadowEffect` with `Opacity="0"`. The fixed keys (blue, red, LCD, checkbox, slider track) are not in the map and come from the app.
4. **Bottom row:** `Name` label, a `TextBox` (MaxLength 32, default `Custom N` where `N` is the first number not already used by a custom skin), then `Save As`, `Apply`, `Close`, all `mscc-bar`, Height 26, with a one-line status `TextBlock` (muted) to their left for messages such as `Saved as Custom 1`, `"Steel" is a built-in name. Pick another.`, or a file error.

**Button behavior (definite):**
- **Save As** — validates the name (non-empty after sanitizing, not a built-in name), writes `<name>.skin` (overwrites an existing custom skin of the same name without a prompt), calls `SkinManager.AddOrReplaceCustom`, adds it to `MainViewModel.CustomSkins` (§5), makes it the selected skin (`SelectedSkinName`), applies it to the main window, sets `MainViewModel.BacklightPercent` to the skin's value, and saves `SKIN=` through `ScheduleSaveClientSettings()`. The editor stays open with the status `Saved as <name>`.
- **Apply** — a temporary try: `SkinManager.Apply(skin)` with the current edits on the main window. It writes no file, does not change `SKIN=` or `SelectedSkinName`, and does not touch backlight (backlight applies when the skin is saved or picked). A restart or **Close** returns the main window to the selected saved skin.
- **Close** (also the window close button) — closes without saving; if Apply was used, re-applies the selected skin (`SkinManager.Apply(vm.SelectedSkinName)`).
- **Start from the current skin:** on open, FACE, TEXT, and BUTTON are the selected skin's `RoleFace`, `RoleText`, `RoleButton` (built-in or custom), the edit item is **Skin**, and backlight is the current slider value.

## 5. `MainViewModel` and persistence

- `ObservableCollection<SkinChoice> CustomSkins` (`Name`, `Tag`, `IsSelected`) for the SETTINGS list. `SkinChoice.IsSelected` follows `SelectedSkinName` (add it to `OnSelectedSkinNameChanged`).
- At startup, in `LoadClientSettings` (~8249), call `SkinManager.LoadCustom()` and fill `CustomSkins` **before** `SkinManager.CanonicalName(s.Skin)` / `SkinManager.Apply`. The saved `BACKLIGHT_PERCENT` from the ini wins at startup (the last slider value the user left); a custom skin's own backlight is applied only when the skin is picked or saved.
- `SelectSkin(name)` (~8638): for a custom skin it also sets `BacklightPercent = skin.BacklightPercent`. Built-ins leave the slider alone, as today.
- `ClientSettingsStore.CanonicalSkin` (~1082): stop forcing built-ins. Pass a trimmed name of at most 32 characters through (empty → `Steel`); `SkinManager` falls back to Steel for an unknown name. `SKIN=` therefore holds either a built-in or a custom name. No new ini keys.
- **Restore defaults** still selects Steel and resets the hidden chrome keys. It does not delete custom skin files.
- Do not touch the 12 legacy keys' ownership: `SkinManager.Write` already puts them back after `AppearanceSettings`.

## 6. SETTINGS skin card (`Views/MainWindow.axaml` ~1501–1560)

- Enable **Create Skin…**: remove `IsEnabled="False"` and the `Skin editor coming.` tooltip, set `Click="CreateSkinButton_OnClick"`, tooltip `Open the skin editor.` In `MainWindow.axaml.cs` add `_skinEditorWindow` and the handler next to `SwButton_OnClick` (single instance: `Activate()` if open; `new SkinEditorWindow(vm)`; clear the field on `Closed`; `Show(this)`).
- Change the note text to `Pick a skin, or make your own with Create Skin.`
- Leave the four built-in buttons and their 4-column grid exactly as they are.
- **Custom skins:** directly under that grid add an `ItemsControl` bound to `CustomSkins` with a `WrapPanel` items panel (`ItemWidth` 150, `Margin="0,4,0,0"`). Each item is a `StackPanel`: a `Button Classes="mscc-bar"` Height 26 (Content = name, `Command` = `SelectSkinCommand`, `CommandParameter` = name, `Classes.mscc-selected` = `IsSelected`, tooltip with the name) and a centered 9 pt muted tag line (`Low CPU`). The list wraps to more rows as skins are added, so SETTINGS never gets a horizontal scroll at **1024×600** (SETTINGS may scroll vertically, as it already can). Names are trimmed with ellipsis in the button.
- Hide the `ItemsControl` when there are no custom skins (no empty gap).

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved or non-coord files are dirty. Do not pull.
- [ ] `Skins/SkinDerive.cs`, `Skins/Skin.cs`, `Skins/SkinManager.cs`: `BuildResources`, custom load/add, `FromRoles`, contrast; built-ins unchanged (the main window looks the same after the refactor).
- [ ] `Views/SkinEditorWindow.axaml(.cs)` + `ViewModels/SkinEditorViewModel.cs` as §4. Window follows the applied skin; samples preview through `PreviewHost.Resources` only.
- [ ] HSB rows (hue/saturation/brightness) with editable value boxes, three live gradient bars, thin white thumbs, one-step wheel; hex box in two-way sync; no sync loop.
- [ ] Skin / Text / Buttons lit-blue edit list; each loads its color into the picker.
- [ ] Backlight slider (20–100, step 5) in the editor, saved with the skin; contrast line and warning never block saving.
- [ ] `.skin` file as §1 (atomic write, built-in names refused, unknown keys ignored, missing keys → Steel).
- [ ] Save As adds the skin to the SETTINGS list, selects and applies it, saves `SKIN=`; Apply is temporary; Close reverts.
- [ ] SETTINGS: Create Skin enabled and opens the editor (single instance); custom skins wrap under the four built-ins; no horizontal scroll at 1024×600.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings. No edit to `UiChromeTheme.cs` or any off-limits tree.
- [ ] One screenshot pass (editor ×3 items at 1024×600, SETTINGS with a custom skin, main window after Save As). `/tmp` only, deleted afterward. Delete any test `.skin` file you made. No stray files in the repo.
- [ ] One commit: `Avalonia: Create Skin editor (HSB picker, live samples, custom .skin files)`.
- [ ] Report the commit hash, files changed, the editor size you shipped, and one CPU note (the editor open and idle adds nothing; the main window renders as before).

## Stew's check (printable)

- [ ] SETTINGS: Create Skin is enabled and opens the editor. Opening it twice brings the same window forward.
- [ ] The editor looks like the S/W window (faceplate, light-bar buttons) and fits 1024×600 with no horizontal scroll.
- [ ] Edit list: Skin, Text, Buttons. The picked one is lit blue and loads its color into the sliders.
- [ ] Hue, Saturation, and Brightness each have a boxed number and a gradient bar with a thin white thumb. The hue bar shows the full spectrum. The other two bars change as I move the sliders.
- [ ] The mouse wheel moves one step per notch. Typing a value in a box works (clamped to its range). The hex box and the sliders follow each other both ways.
- [ ] The samples panel (buttons, slider, checkboxes, text, VFO face, meter face) changes live with every edit. The main window does not change until Apply or Save As.
- [ ] Skin edits the faceplate; the sheen, vignette, and etch follow it. Text changes all text (headings stay bold). Buttons changes the button shade.
- [ ] Backlight in the editor dims the sample VFO and meter, and is saved with the skin.
- [ ] A low-contrast pick shows the warning line, and Save As still works.
- [ ] Save As (default name Custom 1) adds a button under the four built-ins and applies the skin. Naming it Steel is refused.
- [ ] Apply tries the skin on the main window; Close puts the saved skin back.
- [ ] After a restart the custom skin is still selected, and its backlight matches.
- [ ] Steel, Classic, Dark, and Olive look exactly as before. Restore defaults picks Steel.
- [ ] Blue selected buttons, red TX, the check green, VFO LCDs, meters, spectrum, waterfall, and the log area look the same in every skin.
- [ ] Switching skins or dragging the editor sliders does not make the UI heavier.

## Next command (not this one)

Export / Import / Delete buttons that copy, load, and remove the same `<name>.skin` files (and a Flashy tag choice, if wanted).
