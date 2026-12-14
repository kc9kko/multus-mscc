# cmd-106 — Avalonia S/W and LOG windows: Steel faceplate, light-bar buttons, physical sliders, tighter gaps

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **No behavior or settings-logic changes** — every binding, command, Click handler, and IsEnabled stays the same. Do not commit bin/obj/publish/.deb/VS files or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.

Follows cmd-105 (Build `0d786fe2`). Stew: copy the current MSCC theme onto the S/W window; update sliders and buttons; keep the Spectrum and Waterfall blocks as they are; tighten the gaps so the scroll is much shorter. Roll the LOG window into the same command: current theme, light-bar buttons, log text stays a dark terminal.

Line numbers are from `0d786fe2`. Read the files before editing.

## Files (touch only these, unless a tooltip cannot be done in XAML)

| File | Role |
|---|---|
| `Views/SpectrumWaterfallWindow.axaml` | S/W palette window (500×700, MinWidth 460, MinHeight 420) |
| `Views/DebugLogWindow.axaml` | LOG window (720×420, MinWidth 400, MinHeight 240) |

Do not change `SpectrumWaterfallWindow.axaml.cs`, `DebugLogWindow.axaml.cs`, `ScreenFit.cs`, or `SpectrumWaterfallViewModel` unless a layout-only XAML approach is impossible. Do not change `MainWindow`.

## Faceplate (both windows)

Same layers as the main window (cmd-100), **no brushed texture** (Low CPU):

Wrap the existing root content in a `<Panel>` (as `MainWindow.axaml` does). Behind the content, in this order, non-hit-testable:

```xml
<Border Background="{DynamicResource UiFaceBaseBrush}" IsHitTestVisible="False"/>
<Border Background="{DynamicResource UiFaceSheenBrush}" IsHitTestVisible="False"/>
<Border Background="{DynamicResource UiFaceVignetteBrush}" IsHitTestVisible="False"/>
```

Do **not** add `UiFaceTextureBrush`. Set `Window.Background` to `{DynamicResource UiWindowBackgroundBrush}` on both (LOG today is a hard-coded `#FF1C1C1C`). Headings (`SPECTRUM / WATERFALL CONTROLS` ~55, `DEBUG LOG` in the log window) become `Classes="mscc-face-heading"` (drop the hard-coded `#00FFAA` if the heading style already sets the color).

These three layers are static and cheap (cmd-100: texture was the CPU cost; it stays off). No new per-frame work.

## 1. S/W window — buttons, sliders, tighter gaps

**Keep as they are** (content, colors, sizes, bindings): the **Spectrum** card and the **Waterfall** card (`Border` `#FF222222` / `#FF444444`, Padding 6), including the FILL / BACKGROUND / LINE ListBoxes (`sw-color`), the PALETTE ListBox (`sw-palette`), the CUSTOM RGB column (the three Height-18 `SpecBgR` / `SpecBgG` / `SpecBgB` sliders stay Fluent and compact), SMOOTHING and AUTO SNAP combo boxes, and all checkboxes. Do not restyle those list boxes or change their item heights.

**Buttons → `mscc-bar`** (keep Width, Height, FontSize, Margin, Command, Click, ToolTip):

| Line | Content | Command / handler |
|---|---|---|
| 127 | RST (32×20) | `ResetDbCalCommand` |
| 262 | `{Binding TimeMarkerText}` (32×24) | `CycleTimeMarkerCommand` |
| 291 | Close (80×26) | `Close_Click` |

**Sliders → `Classes="mscc-physical"`** (cmd-096 / cmd-103 theme: 9 px track, no white highlight, one wheel notch = one step). These sliders have no `PointerWheelChanged` today — do not add one. Keep Min/Max, SmallChange, TickFrequency, IsSnapToTickEnabled, Value, ToolTip.

Replace each loose green value `TextBlock` next to these sliders with the compact cmd-103 boxed readout (Background `#FF444444`, BorderBrush `#FF888888`, BorderThickness 1, Padding `3,1`, TextBlock FontSize 11 Bold `UiAccentBrush`, centered). Keep the same `StringFormat`. Use MinWidth 36–40 so `100%` / `−180` / `0.0` fit.

| Binding | Where |
|---|---|
| `DbCalRelative` (`{0:0.0}`) | dB CAL row ~122, plus RST on the same row |
| `GridMaxDb`, `GridMinDb` | GRID MAX / MIN row ~134–140 |
| `Baseline` | BASELINE row ~158 |
| `ZoomFactor` (`{0:0}×`) | ZOOM row ~177 |
| `WaterfallHighDb`, `WaterfallLowDb` | WF HIGH / LOW ~232–240 |
| `WaterfallGain`, `WaterfallZero` | WF GAIN / ZERO ~248–256 |
| `SpectrumSplitPercent` (`{0}%`) | SPECTRUM SIZE ~275 |

**Tighten vertical gaps** so the scroll at the default 700 px height is much shorter. Do not shrink the list-box heights. Definite cuts:

- Root `Grid` Margin 8 → **6**
- Title Margin `0,0,0,8` → **`0,0,0,4`**
- Scroll `StackPanel` Spacing 6 → **3**
- Spectrum inner `StackPanel` Spacing 6 → **3**
- Waterfall inner `StackPanel` Spacing 4 → **2**
- WF HIGH stack Spacing 4 → **2**
- CheckBox / SPECTRUM SIZE Margins `0,6,0,0` → **`0,2,0,0`**
- Close button Margin `0,8,0,0` → **`0,4,0,0`**
- Drop extra row Margins like `0,2,0,0` on the dB CAL and checkbox rows

Vertical scroll may remain at MinHeight 420 (the list boxes need the room). **No horizontal scroll** at default 500×700 or at 460×420. Report content height vs the scroll viewport at 700 and at 420.

## 2. LOG window — theme + buttons; terminal stays dark

Root: same three faceplate layers as §Faceplate. Heading `mscc-face-heading`. Tighten the title and button-row margins (`0,0,0,8` → `0,0,0,4`, Grid Margin 10 → 8) only; do not shrink the log area.

**Buttons → `mscc-bar`** (keep Width, Command, Click, ToolTip):

| Content | Handler |
|---|---|
| RESET LOGS (Width 110) | `ClearLogCommand` |
| CLOSE (Width 80) | `Close_Click` |

Leave the Pause checkbox as it is.

**Log text area stays a dark terminal:** keep the `Border` `Background="#FF1E1E1E"` `BorderBrush="#FF444444"` and the `ListBox` (`LogLines`, Consolas/monospace, FontSize 12, transparent on that border). Do not put the faceplate inside the log list.

No horizontal scroll at 720×420 or at 400×240. The log list may scroll vertically, as it does today.

## 3. Sizes and CPU

Open both windows at their default sizes and at MinWidth × MinHeight. Nothing clipped on the right. S/W Close and LOG CLOSE still close the window. `ScreenFit.PlaceDebugLog` is unchanged.

CPU: no texture layer, no new animation. If you can, a short `top` sample with S/W open and the spectrum running vs cmd-105; if not, say so.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] Both windows use UiFaceBase / Sheen / Vignette only (no texture).
- [ ] S/W: three buttons `mscc-bar`; listed sliders `mscc-physical` with boxed values; Spectrum/Waterfall cards, color lists, and RGB sliders unchanged; gaps tightened; no horizontal scroll at 500×700 or 460×420; content height vs viewport reported.
- [ ] LOG: RESET LOGS and CLOSE are `mscc-bar`; log list stays dark monospace; no horizontal scroll at 720×420 or 400×240.
- [ ] Bindings, commands, and Click handlers unchanged.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] Screenshots: S/W at 500×700 and 460×420; LOG at 720×420 and 400×240.
- [ ] One commit: `Avalonia: Steel faceplate on S/W and LOG windows; light-bar buttons; physical sliders; tighter S/W gaps`.
- [ ] Report commit hash, files changed, and measurements.

## Stew's check (printable)

- [ ] S/W window has the same steel faceplate as the main window (no brushed grain).
- [ ] RST, the time-marker button, and Close are light-bar buttons and still work.
- [ ] dB CAL, GRID, BASELINE, ZOOM, WF HIGH/LOW/GAIN/ZERO, and SPECTRUM SIZE look like the left-rail sliders, with a small boxed value; one wheel notch is one step.
- [ ] FILL / BACKGROUND / LINE / PALETTE lists and the CUSTOM RGB sliders look as they did (dark cards).
- [ ] At 500×700 the S/W scroll is clearly shorter than before; at 460×420 a vertical bar is OK; nothing is clipped on the right.
- [ ] LOG window has the steel faceplate; RESET LOGS and CLOSE are light-bar buttons and still work; Pause still pauses the list.
- [ ] The log text is still a dark gray monospace terminal.
- [ ] Neither window feels heavier on the CPU than before.
