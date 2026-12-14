# cmd-108 — Avalonia BACKLIGHT slider (VFO + meter faces)

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **No skin work:** do not change the Steel / Classic / Dark / Olive buttons, Create Skin, Restore defaults, or any `UI_*` / `AppearanceSettings` keys. Do not commit bin/obj/publish/.deb/VS files, screenshots, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Time box.** Write the XAML and the VM/store change in one pass. **One screenshot pass only**: launch once, set 100 % and 20 %, capture VFO A/B + both meters and the Settings row, then restart and confirm the value stuck. Screenshots go in `/tmp` and are deleted afterward. Do **not** create test windows, test projects, or scratch files in the repo.

Follows cmd-107b (Build `d8cad1c5`). Stew: backlight first, matching Ron's WPF 11.28.0 slider (`5a5cc34c`), then skins later. Line numbers are from `d8cad1c5`. Read the files before editing.

## What this is

A SETTINGS slider that dims only the cream LCD on VFO A, VFO B, the S-meter, and the ALC. The digits, labels, ticks, and needles stay dark. Everything else (bezel, spectrum, faceplate, buttons) is untouched. 100 % looks as it does today.

## Files (touch only these)

| File | Role |
|---|---|
| `Views/MainWindow.axaml` | BACKLIGHT row in SETTINGS; dim overlay on VFO A and VFO B |
| `ViewModels/MainViewModel.cs` | `BacklightPercent`, dim opacity, load, save |
| `Services/ClientSettingsStore.cs` | `ClientSettings.BacklightPercent` + `BACKLIGHT_PERCENT` in the ini |
| `Controls/AnalogSMeterControl.axaml` | dim overlay on the S-meter face |
| `Controls/AnalogAlcMeterControl.axaml` | dim overlay on the ALC face |

Do not edit the meter `.axaml.cs` files (no per-paint rectangle). Do not edit `UiChromeTheme.cs`.

## 1. SETTINGS row

In `MainWindow.axaml`, inside the SKINS `StackPanel` (~1499–1539), **after** the Create Skin / Restore defaults row, add a horizontal row:

- Label `BACKLIGHT`, FontSize 9, `UiFaceMutedTextBrush`, Width about 70, vertically centered.
- `Slider` `Classes="mscc-physical"` Width **160**, `Minimum="20"` `Maximum="100"` `SmallChange="5"` `LargeChange="10"` `IsSnapToTickEnabled="True"` `TickFrequency="5"` `Value="{Binding BacklightPercent}"`. The physical theme already does one wheel notch = one `SmallChange` (here 5 %). Do not add a `PointerWheelChanged` handler.
- cmd-103 boxed readout: `Border` Background `#FF444444`, BorderBrush `#FF888888`, BorderThickness 1, Padding `3,1`, MinWidth 40, Margin `5,0,0,0`. Inside, `TextBlock` `{Binding BacklightPercent, StringFormat={}{0}%}`, FontSize 11 Bold, `Foreground="{DynamicResource UiAccentBrush}"`, centered.
- ToolTip on the row: `Brightness of the backlit VFO and meter faces. 100 % = full; lower dims the face, the digits and scales stay dark.`

The row must fit with no horizontal scroll at **1024×600** (center column is 690 px; this row is well under that). Do not change the rest of SETTINGS.

## 2. ViewModel

`[ObservableProperty] private int _backlightPercent = 100;`

```
public double BacklightDimOpacity => Math.Clamp((100 - BacklightPercent) * 0.006, 0, 0.48);
```

`OnBacklightPercentChanged`: clamp to 20–100; if the clamped value differs, assign `BacklightPercent` and return (same pattern as Ron). Then `OnPropertyChanged(nameof(BacklightDimOpacity))` and `ScheduleSaveClientSettings()`. Do **not** allocate a brush. Do **not** add a second save timer and do **not** change the existing 400 ms `_settingsSaveTimer` interval (that is the Avalonia save path; Ron used 1 s in WPF).

In `LoadClientSettings` (~8040), while `_suppressSettingsSave` is true, set `BacklightPercent = Math.Clamp(s.BacklightPercent, 20, 100)`. In `SaveClientSettingsNow` (~8270), copy `BacklightPercent` onto the `ClientSettings` snapshot next to the UI chrome fields.

`RestoreSkinDefaults` / `ResetUiChrome` leave the backlight alone.

## 3. Persist

`Services/ClientSettingsStore.cs`:

- On `ClientSettings` (~192–198), `public int BacklightPercent { get; set; } = 100;`
- When writing, after the `UI_*` block (~485–491): `BACKLIGHT_PERCENT={s.BacklightPercent}`
- When reading, parse `BACKLIGHT_PERCENT` as an int and clamp 20–100 (same pattern as the other integer keys). Missing key → 100.

File stays `~/.config/MSCC-Avalonia/mscc-avalonia.ini` (`ClientSettingsStore.StorePath`). Do not write WPF's `MSCC_Client.ini`.

## 4. Overlay (definite placement)

One static black `Border` per face, `Background="Black"` (or `#FF000000`), `CornerRadius="2"`, `IsHitTestVisible="False"`, `Opacity="{Binding BacklightDimOpacity}"`. The same `BacklightPercent` / `BacklightDimOpacity` pair drives all four. No resource brush swap, no animation, no per-step allocation.

**Z-order, matching Ron:** cream `UiVfoLcdBrush` first, then the dim overlay, then the shade strip, then the ink (digits, labels, ticks, needles). Bevels stay as they are.

- **VFO A** (`MainWindow.axaml` ~227) and **VFO B** (~289): insert the dim `Border` immediately after the `UiVfoLcdBrush` `Border` and before the bevels / shade / content `Grid`. DataContext is already `MainViewModel`.
- **S-meter** and **ALC** (both `.axaml`, LCD at the first inner `Border`): insert the dim `Border` immediately after the `UiVfoLcdBrush` `Border` and before the shade strip and the content `Grid` (FaceCanvas + HOLD / Peak / reading). HOLD, Peak, the boxed reading, ticks, and needles stay above the overlay, so they stay dark. The meter UserControls do not have a DataContext of their own — set `Opacity="{Binding $parent[Window].DataContext.BacklightDimOpacity}"` (or the shortest parent binding that reaches `MainViewModel`). Verify both meters dim when the slider moves.

Do not overlay the bezel, the spectrum (`#FF0A0A12` frame), the clock bar, or any other control.

At **100 %**, opacity is 0: the faces are identical to today. At **20 %**, opacity is 0.48: the cream is clearly dimmer, and the dark ink is still readable.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] SETTINGS row as specified; no horizontal scroll at 1024×600.
- [ ] Overlay only on VFO A, VFO B, S-meter, and ALC, between the cream and the ink. Bezel and spectrum unchanged.
- [ ] One opacity binding, no brush allocation, no animation. Wheel is one 5 % step per notch.
- [ ] `BACKLIGHT_PERCENT` in `mscc-avalonia.ini`; restart restores the value. Missing key = 100.
- [ ] `UiChromeTheme.cs`, skins, and `UI_*` keys untouched. No tab-body or protocol changes.
- [ ] One screenshot pass; screenshots deleted from `/tmp`; no stray files in the repo.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] One commit: `Avalonia: BACKLIGHT slider dims VFO and meter faces`.
- [ ] Report commit hash, files changed, and a short CPU note (dragging the slider should not move `top` vs today).

## Stew's check (printable)

- [ ] At 100 % the VFOs and meters look the same as they do now.
- [ ] At 20 % the cream faces are clearly dimmer; the digits, scales, HOLD, and Peak stay dark and readable.
- [ ] Only the VFO and meter faces change. The rest of the window does not.
- [ ] The slider is in Settings, under the skin buttons, with a boxed percent. One wheel notch is 5 %.
- [ ] After a restart the slider is where I left it.
- [ ] Dragging the slider does not make the UI heavier.
