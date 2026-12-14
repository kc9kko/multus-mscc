# cmd-104 — Avalonia RX IQ tab: compact WPF-style rows, light-bar buttons, physical sliders; RESET ALL visible at 1024×600

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **Bindings, commands, CommandParameter, IsEnabled, and confirm behavior stay the same.** Do not commit bin/obj/publish/.deb/VS files or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.

Follows cmd-103 (Build `06e9fbeb`). Stew: the RX IQ tab is too spread out; every control should stay; the top row must show **RESET ALL** at the minimum window size. **SETTINGS is not in this command** (next cmd).

WPF reference (read only): `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/MainWindow.xaml` ~1842–1970 (Ron's 11.28.0 on `main`). Line numbers below are from `f1f498a2` / `06e9fbeb` (`Views/MainWindow.axaml` 1162–1267).

## Scope

`Views/MainWindow.axaml` RX IQ tab only. Touch the VM only if a tooltip or a layout helper cannot be done in XAML — **no behavior change**, no new commands, no opcode changes. Version stays **1.7.08**.

## Keep every control and binding

BAND, FREQ, START, UP 24 kHz, SAVE, APPLY ALL, RESET ALL, I/Q OFFSET + ZERO, LO FINE + RESET FREQ, the status line, and the spectrum (no waterfall).

| Control | Binding (unchanged) |
|---|---|
| BAND / FREQ readouts | `RxIqBandLabel`, `RxIqFreqDisplay` |
| START | `StartRxIqCommand`, `Content="{Binding RxIqStartButtonText}"`, `Classes.mscc-selected="{Binding RxIqSessionActive}"` |
| UP 24 kHz | `RxIqUp24k`, `IsEnabled="{Binding RxIqSessionActive}"` |
| SAVE | `ApplyRxIqCommand`, enabled when session active (asks first) |
| APPLY ALL | `ResetAllRxIqCommand`, enabled when session active; in-tab Confirm/Cancel (`RxIqResetAllPrompt`, `ConfirmResetAllRxIqCommand` / `CancelResetAllRxIqCommand`) — **keep this confirm** (0x8D, copies the current offset to every band, PC files) |
| RESET ALL | `HardResetRxIqCommand` — **keep the Yes/No + OK dialogs** (0x2F kind 1, factory 0 / 0 on every band, files and radio) |
| I/Q OFFSET + ZERO | `RxIqOffset`, `ZeroRxIqOffsetCommand` |
| LO FINE + RESET FREQ | `RxIqFreqOffsetHz`, `ResetRxIqFreqCommand` |
| Status | `RxIqStatus` under the slider rows |
| Spectrum | `CurrentSpectrum`, `IsInteractive="False"`, `ShowWaterfall="False"`, existing recessed bezel |

WPF also has RESET ALL (it is not missing from WPF source). On a 1024-wide window the packed WPF top row can clip it on the right. This command must **not** repeat that: RESET ALL is fully visible at 1024×600.

## 1. Compact layout (fit the top row at 1024×600)

The tab well stays `Classes="mscc-tab-well"` (already there). Do not add a ScrollViewer.

**Width budget at 1024×600:** center column ≈ 693 px. Tab well margin 4 + border 2 + padding 16 = 22 → **≈ 671 px** for the strip. The inner control Border today also pads 8,6; cut that to **`Padding="4,4"`** (the well already pads 8) so the row has ≈ **663 px**.

Today the heading "RECEIVE I/Q" sits on the same row as the controls (`Spacing="8"`). That, plus the BAND/FREQ boxes and five buttons, is why RESET ALL goes off the right edge. **Move "RECEIVE I/Q"** (`mscc-face-heading`, FontSize 13) **onto its own short line above the controls.** The tab already says RX IQ; the heading does not share the button row.

**Control row** (one horizontal row, `Spacing="4"`, `VerticalAlignment="Center"`, `MinWidth="0"` on the UP 24 kHz CheckBox):

BAND label + box (MinWidth 48) · FREQ label + box (MinWidth 110) · START (Width 88, Height 26) · UP 24 kHz · SAVE (Width 58) · APPLY ALL (Width **72**, as WPF) · RESET ALL (Width **72**, as WPF, `Margin="8,0,0,0"`).

Keep the existing tooltips on those buttons. Add `MinWidth="0"` only where Fluent's default CheckBox MinWidth would blow the row.

If the measured row is still wider than the strip at 1024×600, shrink **spacing first** (4 → 3), then the heading-line gap. Do not drop a control, do not wrap the row, and do not take button height under 24 or button width under the WPF widths above. Report the measured row width vs the strip width.

Root control `StackPanel`: `Spacing="4"` (today 4 between blocks is enough once the heading is off the button row). Slider rows sit tight under the button row, status under the sliders.

## 2. Slider rows (WPF arrangement, physical style)

Each of I/Q OFFSET and LO FINE is one horizontal row, `HorizontalAlignment="Left"` (do not stretch the slider across the tab):

- Label Width **88**, FontSize 11 Bold, accent color, as now
- Slider **Width="220"**, `Classes="mscc-physical"` (cmd-096 / cmd-103: 9 px track, no white highlight, `SliderWheel.OneStepPerNotch` already on the theme)
- **Remove** `PointerWheelChanged="Slider_OnPointerWheelChanged"` from these two sliders so the wheel does not step twice. Leave the handler in `MainWindow.axaml.cs` — SETTINGS (next cmd) may still use it
- Boxed value: same chrome as cmd-102 / cmd-103 (Background `#FF444444`, BorderBrush `#FF888888`, BorderThickness 1, Padding `3,1`, Margin `8,0,0,0`, MinWidth 48 / 56 as now, TextBlock FontSize 11 Bold `UiAccentBrush`, centered)
- ZERO / RESET FREQ: `Classes="mscc-bar"`, Width/Height/Margin as now (56×24 and 88×24, Margin `8,0,0,0`)

Bindings, Min/Max, SmallChange, IsEnabled, and existing tooltips stay. Do not change the VM math for LO FINE or OFFSET.

**RESET FREQ tooltip** (missing today; match WPF): `"Clear LO fine offset and retune base [+24 kHz]"`.

## 3. Buttons → light-bar

Every `mscc-gold` button on this tab → `Classes="mscc-bar"` (START, SAVE, APPLY ALL, RESET ALL, ZERO, RESET FREQ, and the APPLY ALL Confirm / Cancel). Keep every other class already on the button. Keep Width, Height, Margin, Content, Command, IsEnabled, ToolTip (except the new RESET FREQ tip in §2).

START stays blue while the session is on: keep `Classes.mscc-selected="{Binding RxIqSessionActive}"` and `Content="{Binding RxIqStartButtonText}"`.

## 4. Spectrum

Stays in the row below the controls (`Grid.Row="1"`, `RowDefinitions="Auto,*"`). The `*` row fills the remaining height of the well. Keep the recessed bezel frame from cmd-100. `MinHeight` may stay 220; the `*` row is what grows at 1280. **No ScrollViewer** on this tab. No scroll bars at 1024×600 or 1280×720. Resizing 1024 → 1280 (and the other way) must not clip the well or the spectrum and must not crash.

## Fit and render

- 1024×600 and 1280×720: RESET ALL fully visible; no horizontal or vertical scroll bar on the tab; spectrum uses the leftover height.
- Chrome only on sliders and buttons, plus tighter spacing. CPU should be unchanged vs cmd-103 (no new full-window layers). If you have a 30 s `top` sample with the spectrum running at the same size, report it; if not, say so.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] Heading off the button row; control row measured at 1024×600; RESET ALL fully visible.
- [ ] All RX IQ gold buttons are `mscc-bar`; START blue when the session is on.
- [ ] Both sliders `mscc-physical`, Width 220, boxed values, wheel handlers removed on these two only; one notch = one step.
- [ ] RESET FREQ tooltip added. APPLY ALL in-tab confirm and RESET ALL dialogs unchanged.
- [ ] Spectrum fills the rest of the well; no scroll bars at 1024×600 or 1280×720; 1024 ↔ 1280 resize clean.
- [ ] SETTINGS tab untouched. No WPF / rpi / Solidus / UiChromeTheme.cs edits.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] Screenshots of RX IQ at **1024×600** and **1280×720** (top row including RESET ALL, sliders, spectrum).
- [ ] One commit: `Avalonia: compact RX IQ tab (RESET ALL fits 1024, light-bar buttons, physical sliders)`.
- [ ] Report commit hash, files changed, row width vs strip width, and any CPU sample.

## Stew's check (printable)

- [ ] At 1024×600 the RX IQ top row shows BAND, FREQ, START, UP 24 kHz, SAVE, APPLY ALL, and **RESET ALL** with nothing clipped.
- [ ] START turns blue (and the label shows the session is on) while RX IQ is active; it returns to normal when stopped.
- [ ] I/Q OFFSET and LO FINE look like the left-rail sliders; the boxed value updates; one wheel notch is one step.
- [ ] ZERO sets the offset to 0 and saves. RESET FREQ clears LO fine and retunes (tooltip present).
- [ ] SAVE still asks before storing this band. APPLY ALL still asks (Confirm/Cancel) before copying the current value to every band. RESET ALL still asks Yes/No, then shows the factory-values OK, and still wipes every band to 0 / 0 in the files and the radio.
- [ ] Spectrum sits under the controls, has no scroll bar, and fills the leftover height.
- [ ] Resize 1024×600 → 1280×720 (and back): the well and spectrum stay clean; nothing new clips.
- [ ] The tab still feels as light as it did (no new lag).
