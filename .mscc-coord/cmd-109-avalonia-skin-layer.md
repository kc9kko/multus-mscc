# cmd-109 — Avalonia global skin layer: one text color, darker check green, four built-in skins

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`** (call its public API only), or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **No layout changes:** no size, margin, spacing, font-size, or grid change anywhere; this command changes colors only. Create Skin stays disabled. Backlight (cmd-108) stays as it is and is independent of the skin. Do not commit bin/obj/publish/.deb/VS files, screenshots, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Time box.** One implementation pass, then **one screenshot pass**: for each of the four skins, capture MAIN, SETTINGS, and the S/W window at 1024×600. Screenshots go in `/tmp` and are deleted afterward. Do **not** create test windows, test projects, or scratch files in the repo. If something is wrong after that pass, fix that one thing and report it; do not start a second full screenshot pass.

Follows cmd-108 (Build `6399a2ce`). Stew liked the skin plan and asked for a richer, darker check green. Line numbers are from `6399a2ce`. Read the files before editing.

## 1. One text color

Every general text on the faceplate and in the chrome uses **one text role** (`UiFaceTextBrush`, new). Headings use the same color, **bold** (they already are). Body text keeps its current smaller sizes. Do not change any font size.

- Map to the text role: `UiFaceLabelBrush`, `UiFaceHeadingBrush`, `UiFaceMutedTextBrush`, `UiPrimaryTextBrush`, `UiMutedTextBrush`, `TextBlock.mscc-label` (`White`, `App.axaml` ~720), `TabItem` foregrounds (selected and unselected), checkbox labels, and every hardcoded text `Foreground` (`White`, `#CCC`, `#AAA`, `#888`, `#D0D0D0`) in the files listed in §5.
- **Green text goes away.** All `#00FFAA` / `#0FA` text (`MainWindow.axaml` 25, `SpectrumWaterfallWindow.axaml` 4, `RemoteAfWindow.axaml` 6, `App.axaml` 1) and every text use of `UiAccentBrush` → text role, Bold where it is Bold today. This includes TextBox `Foreground` / `CaretBrush` (`#00FFAA`, MainWindow ~623–677).
- **Value numbers → text role, decided:** the cmd-103 boxed readouts (`#444` box, `#888` border, green number) keep their box but the number becomes the text role, Bold. The rail slider numbers (`TextBlock.mscc-slider-value`, `UiSliderValueBrush` yellow `#FFE14A`) also become the text role, Bold. **Only meter and LCD readouts keep their own colors**: the S-meter and ALC boxed reading (`#00FFAA` green on `#444`, plus the SWR orange / red / fault states in `AnalogSMeterControl.axaml.cs`), and all VFO LCD ink. Those are instrument readouts and are fixed roles.
- Warning / status text (`#FFCC66`, `#FFD08A`, `UiFaceWarnTextBrush`) → the **warn role**. OK text (`UiFaceOkTextBrush`) → the **ok role**. These stay distinct from the text role because they carry meaning.
- Disabled stays auto-grayed (the existing `:disabled` / `UiBarTextDisabledBrush` behavior). Do not add disabled colors.

## 2. Checkbox green

The checkbox `ControlTheme` (`App.axaml` ~211–285) fills a checked box with `UiAccentBrush` (`#00FFAA`, the lime Stew sees). Replace with a fixed role, the same in every skin:

- `UiCheckFillBrush` = **`#2E9E4F`** (fill, checked and indeterminate)
- `UiCheckBorderBrush` = **`#1F7A38`** (border, checked and indeterminate)
- Check glyph and indeterminate mark: **`#FFFFFF`** (black is unreadable on the darker green)
- Unchecked box (`#1A1A1A` fill, `#888888` border) and the white hover border stay as they are.

## 3. Global skin layer

**Model (new, `Skins/Skin.cs`):** `Name`, `Tag` (`Low CPU` or `Flashy`), and the per-skin roles in the table in §4. Built-ins live in code. A skin may carry an `Overrides` map (resource key → color) so Steel reproduces today's exact gradients.

**Applier (new, `Skins/SkinManager.cs`):** `Apply(Skin)` writes `Application.Current.Resources[key]` for every skin key, then raises `SkinChanged`. All writes are whole brush objects, made once per apply (never per frame, never per slider step).

- **Derived keys:**
  - `UiFaceBaseBrush`: the existing radial geometry with stops FaceTop / FaceMid / FaceBottom.
  - `UiFaceSheenBrush`: existing geometry, white at `SheenAlpha` (0 = transparent brush).
  - `UiFaceVignetteBrush`: existing geometry, black at `VignetteAlpha` at the edge (0 = transparent).
  - `UiFaceEtchDarkBrush`: `Etch`.
  - `UiFaceEtchShadows`: `0 1 0 0` with `EtchLight`.
  - `UiBarFaceBrush`: stops BarTop / BarMid / BarBottom.
  - `UiBarFaceHoverBrush`: each stop lifted by `0x0E`.
  - `UiBarFacePressedBrush`: BarBottom → BarMid → BarTop, darkened by `0x18`.
  - `UiBarTextBrush`, `UiBarSlotOffBrush`.
  - New fill keys: `UiWellFillBrush`, `UiValueBoxBrush`, `UiValueBoxBorderBrush`.
  - Text keys: `UiFaceTextBrush` and every text key mapped in §1. `UiFaceWarnTextBrush`, `UiFaceOkTextBrush`.
  - Heading effect: see below.
- **Legacy keys owned by the skin.** `AppearanceSettings.ApplyToApplication()` rewrites 12 keys on load and on every `Notify()` (including S/W spectrum color changes). `SkinManager` subscribes to `AppearanceSettings.Instance.Changed` and re-writes those 12 keys after it, every time:

  | Legacy key | Skin value |
  |---|---|
  | `UiWindowBackgroundBrush`, `UiPanelBackgroundBrush` | FaceMid |
  | `UiPrimaryTextBrush`, `UiMutedTextBrush` | Text |
  | `UiButtonFaceBrush`, `UiButtonHoverBrush` | BarMid / hover mid |
  | `UiButtonBorderBrush`, `UiButtonSelectedBorderBrush` | `#FF000000` |
  | `UiButtonTextBrush` | BarText |
  | `UiButtonSelectedBrush` | selected blue mid `#2E8BFF` |
  | `UiAccentBrush` | Text |
  | `UiAccentMutedBrush` | Text at 50 % alpha |

  `UiChromeTheme.cs` is not edited; the `UI_*` ini keys stay in the file and are simply overridden.
- **Order:** apply the saved skin in `MainViewModel.LoadClientSettings` (~8040) **after** `AppearanceSettings.Instance.LoadFrom(...)` and `SyncAppearanceUiFromSettings()`. `ResetUiChrome` / Restore defaults: reset chrome, select Steel, and apply.
- **Heading shadow:** the `DropShadowEffect` `Color="{StaticResource UiFaceHeadingShadowColor}"` (`App.axaml` ~703 and ~711) cannot live-swap. Replace both with `<Setter Property="Effect" Value="{DynamicResource UiFaceHeadingEffect}"/>`. `SkinManager` writes a new `DropShadowEffect` (OffsetY 1, BlurRadius 0, Opacity 1, Color = HeadingShadow) to `UiFaceHeadingEffect`. When HeadingShadow alpha is 0 (Classic), write `null` (no effect).
- **Meter redraw hook:** `AnalogSMeterControl` and `AnalogAlcMeterControl` subscribe to `SkinManager.SkinChanged` while attached to the visual tree, unsubscribe when detached, and rebuild the face once on change. Meter colors are fixed roles today, so nothing on the meters should change visibly. The hook keeps a later skin from going stale.
- **Persistence:**
  - `ClientSettings.Skin` (default `Steel`), written as `SKIN=` after `BACKLIGHT_PERCENT` in `ClientSettingsStore`.
  - On read, an unknown name falls back to Steel.
  - Save through `ScheduleSaveClientSettings()`; no new timer.
- **Settings buttons** (`MainWindow.axaml` ~1499–1539):
  - Steel, Classic, Dark, and Olive are all enabled. The selected one is lit blue (`Classes.mscc-selected`). A click applies live and saves.
  - Replace `SelectedSkinName` / `IsSteelSkinSelected` / `SelectSteelSkin` with a `SelectSkin` command taking the name, plus one `Is<Name>Selected` property per button.
  - The small tag line under each button shows the skin's tag (`Low CPU` / `Flashy`). Drop "coming".
  - The note text becomes: `Pick a skin. Create Skin is coming.`
  - Create Skin stays disabled.

**Fixed roles — the same in every skin, do not convert to skin keys:**
- selected blue (`UiBarSlotOnBrush`)
- TX red (`UiBarSlotTxBrush`, `UiBarTextTxBrush`, the `#C62828` / `#B71C1C` / `#E53935` / `#EF5350` TX styles in `App.axaml`)
- check green (§2)
- the VFO LCD and its ink (`UiVfo*`)
- the backlight overlay
- the meter arcs, needles, and meter readouts
- the spectrum and waterfall data colors and the spectrum frame fill (`#FF0A0A12`)
- the log terminal (`#FF1E1E1E` list area in `DebugLogWindow`)
- the slider tracks and knobs (`UiSlider*` except the value text)
- the unchecked checkbox box

## 4. Built-in skins (exact hex)

| Role | **Steel** (default, Low CPU) | **Classic** (Low CPU) | **Dark** (Low CPU) | **Olive** (Low CPU) |
|---|---|---|---|---|
| FaceTop / FaceMid / FaceBottom | `#4E5C6D` / `#3E4A58` / `#262E38` | `#D4D0C8` / `#D4D0C8` / `#D4D0C8` (flat) | `#1E2126` / `#16181C` / `#0E0F12` | `#5E6B3E` / `#4B5530` / `#2F361E` |
| SheenAlpha (white, top) | `#1F` (as today) | `0` (off) | `0` (off) | `#1F` |
| VignetteAlpha (black, edge) | `#59` (as today) | `0` (off) | `#40` | `#59` |
| Etch / EtchLight | `#B0141A22` / `#40FFFFFF` | `#FF808080` / `#FFFFFFFF` | `#FF000000` / `#1AFFFFFF` | `#B0161A0C` / `#33FFFFFF` |
| Text (all text + headings) | `#EEF2F6` | `#000000` | `#E6E6E6` | `#F2EEDC` |
| HeadingShadow | `#C0000000` | `#00000000` (none) | `#C0000000` | `#C0000000` |
| Warn / Ok text | `#FFD08A` / `#A8EBC8` | `#9A5A00` / `#1E6B3A` | `#FFD08A` / `#A8EBC8` | `#FFD08A` / `#C8E6A0` |
| BarTop / BarMid / BarBottom | `#3C424C` / `#1C1F24` / `#0B0C0E` | `#F4F2EC` / `#D4D0C8` / `#B4B0A8` | `#2C3036` / `#16181C` / `#08090A` | `#4A4F3A` / `#2A2D20` / `#15170F` |
| BarText | `#F0F0F0` | `#000000` | `#E6E6E6` | `#F0EEDC` |
| BarSlotOff | `#3A3D42` | `#9A968E` | `#2A2C30` | `#3B3F2E` |
| WellFill (edit boxes, lists, cards `#222`, clock bar `#1A1A1A`, card `#2A2A2A`) | `#222222` | `#FFFFFF` | `#111111` | `#1E2116` |
| ValueBox / ValueBoxBorder | `#444444` / `#888888` | `#FFFFFF` / `#808080` | `#2A2A2A` / `#666666` | `#3C4030` / `#8A8F70` |

**Steel must look identical to today, apart from the green text becoming the text color and the darker check green.** Use `Overrides` to keep Steel's exact current hover / pressed bar stops (`#4A515C`/`#262A31`/`#15171B` and `#101114`/`#1A1D22`/`#24282E`) and the S/W card fill `#FF222222` / border `#FF444444`. Steel text is `#EEF2F6` (today's heading color). Labels that were `#FFFFFF` and muted text that was `#D4DCE4` both move to it; that is the only intended Steel change besides green.

Classic is the PowerSDR 1.10 flat look. It is beige-gray with black text and no sheen, vignette, or heading shadow, and white entry boxes. Its bars are light gray with black text, and the blue selected bar and red TX bar stay as they are.

## 5. Convert hardcoded colors (these files only)

| File | What |
|---|---|
| `App.axaml` | Style and template hex that are skin roles: label `White`, the 1 green, value-box / well fills. Leave the TX reds and the other fixed roles. Add the new keys with Steel values, so the XAML designer and first frame look right. |
| `Views/MainWindow.axaml` | Text, green, `#FFCC66` warn, `#222222` / `#1A1A1A` / `#2A2A2A` / `#444` / `#888` fills and borders → roles. Leave `#FF0A0A12` (spectrum frame). |
| `Views/SpectrumWaterfallWindow.axaml` | Card text and green → roles. Card fill / border → `UiWellFillBrush` / `UiValueBoxBorderBrush`. The color list boxes keep their dark `#111111` list fill: they are spectrum color pickers. |
| `Views/RemoteAfWindow.axaml` | Chrome text, green, fills → roles. Give it the same three faceplate layers if it has none (no texture). |
| `Views/DebugLogWindow.axaml` | Chrome only. The `#FF1E1E1E` log area stays. |
| `MsccDialog.cs` | Dialog background / text → roles via resource lookup. |
| meter `.axaml.cs` | Redraw hook only (see §3); do not change any meter color. |
| `ViewModels/MainViewModel.cs`, `Services/ClientSettingsStore.cs` | `SKIN=` persistence, skin commands. Hex there (status colors, default strings) stays unless it is a text color shown on the faceplate. |
| new `Skins/Skin.cs`, `Skins/SkinManager.cs` | The model and applier. |

Every converted reference is `{DynamicResource …}`. No new `StaticResource` color references.

## 6. Fit and CPU

At **1024×600**, nothing moves: the same rows, no new scroll bars, and no horizontal scroll on SETTINGS. A skin switch is one resource write burst, then normal rendering. No per-frame work, no texture (`UiFaceTextureBrush` stays unused), no animation. Classic and Dark (sheen off) are no heavier than Steel. Report one `top` note: idle CPU per skin is the same as Steel.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] One text role across the faceplate and chrome. No `#00FFAA` text left outside the meter readouts. Boxed and rail values use the text role, Bold.
- [ ] Checkbox `#2E9E4F` fill / `#1F7A38` border / white glyph, the same in all skins.
- [ ] `Skins/Skin.cs` and `Skins/SkinManager.cs`. The applier owns the 12 legacy keys and re-applies them on `AppearanceSettings.Changed`. `UiChromeTheme.cs` is not edited.
- [ ] Heading effect via `DynamicResource UiFaceHeadingEffect`. No `StaticResource` color left.
- [ ] Meters subscribe to `SkinChanged` and redraw once; no visible change.
- [ ] Four built-ins with the §4 hex. All four buttons enabled; the selected one is lit blue and applies live. `SKIN=` saved and restored; Restore defaults → Steel. Create Skin disabled. Backlight unchanged.
- [ ] Fixed roles untouched (blue, TX red, LCD, meters, spectrum, log area, slider knobs).
- [ ] No layout change; 1024×600 fits as before.
- [ ] One screenshot pass (4 skins × MAIN, SETTINGS, S/W); `/tmp` only, deleted. No stray files.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] One commit: `Avalonia: global skin layer (Steel, Classic, Dark, Olive); one text color; darker check green`.
- [ ] Report commit hash, files changed, remaining hex count per file, and the CPU note.

## Stew's check (printable)

- [ ] Steel looks the same as before, except no green text and a darker green in the checkboxes.
- [ ] All text is one color. Headings are the same color, in bold.
- [ ] Checkbox checks are a richer, darker green in every skin.
- [ ] Settings: Steel, Classic, Dark, and Olive all work. The selected one is lit blue, and the whole window changes right away.
- [ ] Classic looks like the flat PowerSDR 1.10 gray, with black text. Dark is near black with light text. Olive is olive drab.
- [ ] Blue selected buttons, red TX, VFO displays, meters, spectrum, waterfall, and the log text area look the same in every skin.
- [ ] Restart keeps the skin I picked. Restore defaults goes back to Steel. Backlight still works with every skin.
- [ ] S/W, Log, and Remote Audio windows follow the skin.
- [ ] Nothing moved, and nothing new scrolls at the minimum window size.
- [ ] Switching skins does not make the UI heavier.
