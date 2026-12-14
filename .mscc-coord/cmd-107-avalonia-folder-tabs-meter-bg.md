# cmd-107 — Avalonia folder-style tab headers + LCD meter faces

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. No settings-logic or behavior changes (HOLD, Peak, S/dBm click, FWD/SWR/fault, tab enable bindings, and tab content stay as they are). Do not add a bright/dim meter toggle — that is a later skins command. Do not commit bin/obj/publish/.deb/VS files or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.

Follows cmd-106 (Build `62d5d29b`). Stew: every main-window tab header gets a thin, uncolored outline using the same etched line as the tab well, and the selected tab joins the well like a manila folder. Also make the S-meter and ALC faces use the same background as the VFO display.

Line numbers are from `62d5d29b`. Read the files before editing.

## Files (touch only these)

| File | Role |
|---|---|
| `App.axaml` | TabItem styles / folder `ControlTheme`; existing `Border.mscc-tab-well` and `UiVfoLcd*` / `UiFaceEtch*` resources |
| `Views/MainWindow.axaml` | MAIN tab content only: the 1 px join line under the tab row (see §1). Do not restyle the other tab bodies. |
| `Controls/AnalogSMeterControl.axaml` | S-meter face underlay (today `#FF0C0C0C` / Canvas `#FF141414`) |
| `Controls/AnalogSMeterControl.axaml.cs` | Drawn face fill (~486) and scale / legend colors (light ink on a dark oval) |
| `Controls/AnalogAlcMeterControl.axaml` | ALC face underlay (same dark fills) |
| `Controls/AnalogAlcMeterControl.axaml.cs` | Drawn face fill and scale / legend colors |

Do not change `UiChromeTheme.cs`, ViewModels, protocol, or other windows.

## 1. Folder-style tab headers

The well already uses a 1 px etched line:

```
Border.mscc-tab-well  (App.axaml ~760)
  BorderBrush     = {DynamicResource UiFaceEtchDarkBrush}   (#B0141A22)
  BorderThickness = 1
  Background      = Transparent
  CornerRadius    = 4
  Margin          = 2
  BoxShadow       = {DynamicResource UiFaceEtchShadows}
```

Tabs today (`App.axaml` ~786–820): Fluent headers with no outline. Selected state is a white `PART_SelectedPipe` under the header (`TabItemHeaderSelectedPipeFill`) plus `Foreground` `UiFaceLabelBrush`. Unselected text is `UiFaceMutedTextBrush`. Padding `10,4`, FontSize 12, SemiBold, MinHeight 26, Margin `0,0,2,0`. `TabControl` Padding 2, Background Transparent. `MainTabs` in `MainWindow.axaml` ~458 holds, in order: MAIN, CW, RX/TX, FAVORITES, QRP CAL, AMP CAL, RX IQ, TX IQ, FREQ CAL, SETTINGS. AMP CAL / QRP CAL / TX IQ can be disabled (`IsEnabled` bindings already there). **MAIN has no well** (cmd-101: the spectrum keeps its `UiVfoBezelBrush` frame at ~475). Every other tab body is a `Border.mscc-tab-well`.

**Look (definite):** a thin, uncolored outline on every header — same brush and thickness as the well, nothing bold, no accent color, no fill color. Selected tab is a manila-folder tab: outline on **top, left, and right only** (no bottom line), background the same as the well (**Transparent**, so the faceplate shows through), and it **joins the well** by covering the well's top line under that tab. Unselected tabs have the same 1 px outline on all four sides and sit on the well's top line. Keep the current tab **text** styles (FontSize 12, SemiBold, muted / selected foregrounds). Disabled tabs (AMP CAL greyed, and any other `IsEnabled=False` tab) keep the outline, dimmed with the text.

**How to build it (definite):**

- Replace the Fluent `TabItem` header look with a `ControlTheme` (implicit, or keyed and applied on `MainTabs` — this is the only `TabControl` in the app). The template is a `Border` (`PART_FolderOutline` or similar) + `ContentPresenter` for the header. **Do not keep `PART_SelectedPipe`.** Remove or stop using the `#PART_SelectedPipe` style (~802); a second underline fights the folder join.
- Unselected: `BorderBrush={DynamicResource UiFaceEtchDarkBrush}`, `BorderThickness=1`, `CornerRadius="4,4,0,0"`, `Background=Transparent`, keep Margin `0,0,2,0`.
- Selected: `BorderThickness="1,1,1,0"`, `Background=Transparent`, `Panel.ZIndex` above its neighbors, and a downward overlap of **1 px** (Margin `0,0,2,-1`, or the smallest overlap that covers the well's top stroke under the tab). The well stays a full 1 px rectangle; the selected tab's bottom edge sits on top of that stroke and hides it, so the tab and the well read as one folder.
- Do **not** put `UiFaceEtchShadows` on the headers — that is heavier than a thin line. Brush + thickness only.
- `:disabled`: outline stays; dim the header (Opacity around 0.5–0.6 is enough). Do not drop the border.
- Keep Padding `10,4` unless §1 fit requires a trim (below).

**MAIN (no well) — definite join:** do **not** wrap MAIN in `mscc-tab-well` and do **not** attach the MAIN tab to the spectrum bezel (the clock bar can sit between the tab row and the spectrum, and the bezel is a different stroke). In `MainWindow.axaml`, add a **1 px etched hairline** at the very top of the MAIN tab content (above the TIME DISPLAY bar), full width of the content, `Background` or `BorderBrush` `{DynamicResource UiFaceEtchDarkBrush}`, thickness 1, with the same horizontal inset as the wells (`Margin="2,0,2,0"`). When MAIN is selected, the MAIN tab overlaps and breaks that hairline the same way the other selected tabs break their well's top line. When any other tab is selected, MAIN's hairline is not on screen; those tabs join their own well.

**Fit:** all ten headers must sit on one row at **1024×600** with no wrap, no clip, and no horizontal scroll on the tab strip. Center column at 1024 is 1024 − 8 (window margin) − 160 − 160 − 6 (rail gaps) = **690 px**. Adding a 1 px border on each header is tight. If the row overflows, trim only `TabItem.Padding` (for example 10,4 → 8,4 or 9,3) — **do not** shrink FontSize or FontWeight, and do not abbreviate headers. Leave a few pixels of spare. Also check **1280×720** (the row should have clear spare). Screenshot the tab row at both sizes, with MAIN selected and with CW (or SETTINGS) selected, plus one disabled tab (AMP CAL, if it is disabled in that build).

## 2. Meter faces use the VFO LCD background

The VFO display (VFO A at `MainWindow.axaml` ~227, VFO B the same) is:

```
UiVfoBezelBrush          — already used by both meter frames
UiVfoLcdBrush            — cream radial (#FFF4C4 → #E3CF7C)  ← this is the display background
UiVfoLcdShadeBrush       — thin top shade
UiVfoBevelDark/Light     — already used by both meter frames
```

The meter **frames** already match the VFO bezel. The **faces** do not: each meter has a dark underlay (`#FF0C0C0C`) and `FaceCanvas` `Background="#FF141414"`, and the code-behind paints a dark oval (`AnalogSMeterControl.axaml.cs` ~486: `faceInner`/`faceOuter` `#262626`/`#101010`, or a teal pair on the FWD/power face; ALC has the same kind of fill ~288). Scale numbers and the center legend are light (`White` / `#D0D0D0` / `#A8A8A8`) because they were drawn on that dark oval. HOLD / Peak labels are `Foreground="White"` on the same underlay.

**Do this (definite):**

- In both meter `.axaml` files, replace the dark `#FF0C0C0C` underlay and the `FaceCanvas` `#FF141414` with the same LCD layers as the VFO: `Background="{DynamicResource UiVfoLcdBrush}"` on the inner face (Canvas and/or the underlay Border). Add the same top `UiVfoLcdShadeBrush` strip the VFOs use. Leave the outer `UiVfoBezelBrush` and the two bevel borders unchanged. Leave the digital reading box (`#FF444444` / `#FF888888`, green `#00FFAA` text) as it is.
- In both code-behinds, **stop filling** the dark oval (`faceInner`/`faceOuter` radial). The LCD brush must show through. Keep the rim stroke, the green/yellow/red arc zones, ticks, needles, and pivot as they are unless a stroke is unreadable on cream.
- Scale numbers, the center legend (S-METER / FWD / SWR / SWR FAULT), and HOLD / Peak labels sit on the LCD now. Change those text colors to dark VFO ink so they stay readable: use `{DynamicResource UiVfoDigitBrush}` or `UiVfoLabelBrush` (and the same brushes from code via `Application.Current` / `this.FindResource`, not a hard-coded copy of today's hex, so a later skin that swaps `UiVfoLcdBrush` still works). Colored legends may stay colored (FWD green, SWR / FAULT red) if they still meet contrast on the cream; if the current light-grey S-METER legend does not, switch it to the dark ink. Do not change needle colors, arc-zone colors, or the boxed reading.
- These are the only analog meter faces on the main window. Do not change the spectrum pane (`#FF0A0A12` inside its bezel).
- No bright/dim toggle and no new setting in this command.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] Every main tab header has a 1 px `UiFaceEtchDarkBrush` outline; no color, no pipe, no bold shadow.
- [ ] Selected tab: top/left/right only, transparent fill, joins the well (well top line broken under the tab). Unselected tabs sit on that line.
- [ ] MAIN selected: tab joins the new 1 px hairline at the top of MAIN content; MAIN is still not a well; spectrum bezel unchanged.
- [ ] Disabled tabs keep a dimmed outline. Text styles (size, weight, muted/selected colors) unchanged except padding if needed for fit.
- [ ] All ten headers fit on one row at 1024×600 with spare pixels; 1280×720 also checked.
- [ ] S-meter and ALC faces use `UiVfoLcdBrush` (+ shade); dark oval fill is gone; scale / legend / HOLD / Peak readable on the cream; needles and arcs unchanged; bezel and boxed reading unchanged.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] Screenshots: tab row at 1024 and 1280, MAIN selected and another tab selected; S-meter and ALC at rest (and FWD/SWR if easy to show).
- [ ] One commit: `Avalonia: folder-style tab headers; S-meter and ALC faces use the VFO LCD`.
- [ ] Report commit hash, files changed, tab-row width vs 690 px, and any padding trim.

## Stew's check (printable)

- [ ] Each tab has a thin, uncolored outline like the well, not a bold or colored box.
- [ ] The selected tab looks like a manila folder: it opens into the working area, with no line under the tab.
- [ ] Unselected tabs sit on the well line. Switching tabs looks clean (MAIN, CW, SETTINGS, and a disabled AMP CAL if it is greyed).
- [ ] All ten tab names are visible on one row at the minimum window size (1024×600) and at 1280.
- [ ] S-meter and ALC faces are the same cream LCD as VFO A/B. Needles, scale, S-METER / ALC text, and HOLD / Peak are easy to read. The dark bezel around the meter is unchanged.
- [ ] Clicking the S-meter reading, HOLD, and Peak still work.
