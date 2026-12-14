# cmd-107b — Avalonia folder tabs: align the row to the well and make the selected tab join it

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **No tab-content layout changes**: do not edit anything inside any tab body (CW, RX/TX, FAVORITES, cal tabs, RX IQ, SETTINGS) and do not change the meters. Do not commit bin/obj/publish/.deb/VS files, screenshots, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Time box and test discipline.** cmd-107 Build ran 27 minutes. This is a small fix. Write the XAML in one pass. **One screenshot pass only**: launch the app once at 1024×600 and once at 1280×720, capture the tab row for MAIN, CW, and SETTINGS selected, plus AMP CAL if it is disabled. Do **not** create test windows, test projects, vertical/alternate-layout experiments, or scratch files in the repo. Put screenshots in `/tmp` and delete them when done. If Option A (below) is not pixel-clean after that one pass, **do not iterate**: switch to Option B in the same session and commit B.

Follows cmd-107 (Build `e881e9c5`, 6 files: `App.axaml`, `Views/MainWindow.axaml`, both meter `.axaml` and `.axaml.cs`).

## What cmd-107 got wrong (diagnosis from `e881e9c5`)

Stew's screenshot (CW selected): every tab is fully boxed, MAIN starts a few px left of the well's left edge, and one unbroken line runs under every tab, including the selected CW.

1. **Left overhang = 4 px, deterministic.** The tab strip (`ItemsPresenter` in `MsccFolderTabControl`, `App.axaml` ~452–480) has no margin, so the first tab starts at x = 0 of the `TabControl`. The well sits at `TabControl.Padding` left 2 (`Padding="2,0,2,2"`) plus `Border.mscc-tab-well` `Margin="2,0,2,2"` = x = **4**. The row and the well were never given the same left edge.
2. **No join: the selected tab cannot hide a line it only overlaps.** The selected `TabItem` has `Background="Transparent"` and `Margin="0,0,2,-1"` (~517–520). Transparent paint hides nothing, and the faceplate behind is a gradient, so no opaque fill can mask the well's top stroke either. The negative bottom margin also does not draw the tab into the well: in the strip the tab's slot is the same height as the others, so its bottom edge ends where the well begins. The well's `BorderThickness="1"` top stroke at y = row height therefore still draws directly under the selected tab, right below the unselected tabs' own bottom borders. Result: one continuous line, "a line separating it".
3. **Two more drifts to remove:** (a) `MainWindow.axaml` ~458–462 still sets a `WrapPanel` `TabControl.ItemsPanel` that duplicates the theme's; a wrap can create a second tab row and misalign everything — remove it; (b) the MAIN 1 px hairline Build added (`MainWindow.axaml` ~465, `Margin="2,0,2,0"`, x = 4 with padding) is a second line next to the new rail — remove it.

`UiFaceEtchShadows` (`App.axaml` ~133) is used only by `Border.mscc-tab-well`. Its `inset 0 1 0 0 #26FFFFFF` part draws a light line along the well's inside top edge: under a selected tab that would be a new separator. It must go (below).

**Checked in `e881e9c5`: no stray files and no vertical layout.** The commit is exactly the six files above. `TabStripPlacement` appears once, as the default `DockPanel.Dock` binding inside the new template (Fluent's own, it only matters if the placement is set, and nothing sets it). The vertical-tab windows seen during the run were Build's own scratch screenshots in `/tmp/cmd107-shots/` (outside the repo, not committed). `git status --porcelain` on stew-HP shows only `.mscc-coord/status/ubuntu-stew.md` dirty, and no untracked files. The meter edits are as briefed: both faces use `UiVfoLcdBrush` + `UiVfoLcdShadeBrush`, the oval fill is `Brushes.Transparent`, scale / legend / HOLD / Peak use `UiVfoDigitBrush` / `UiVfoLabelBrush` through a `VfoInk()` lookup. Leave them alone.

## Chosen approach: **Option A — the tab strip draws the well's top line** (Option B is the fallback)

The line a folder tab sits on belongs to the **strip**, not the well. The well stops drawing its top edge. Every unselected tab draws its own bottom line, the selected tab does not, and a filler draws the line from the last tab to the right edge. There is nothing to cover, so no overlap, no ZIndex tricks, and no negative margin.

### A1. `App.axaml` — `MsccFolderTabControl`

- Keep `Padding="2,0,2,2"`. Add a header `Grid` around the strip: `ColumnDefinitions="Auto,*"`, **`Margin="4,0,4,0"`** (= TabControl Padding 2 + well Margin 2, so the strip's left and right edges equal the well's outer edges; comment that these two numbers must match `Border.mscc-tab-well` Margin).
- Column 0: `ItemsPresenter` with `ItemsPanel` = `StackPanel Orientation="Horizontal"` (no wrap; replaces `WrapPanel`).
- Column 1: `Border BorderThickness="0,0,0,1" BorderBrush="{DynamicResource UiFaceEtchDarkBrush}"` — the filler rail from the last tab to the right edge. It stretches to the row height; only its bottom pixel row draws.
- Drop `ZIndex`/`ClipToBounds` tricks on the presenter. Keep the DockPanel / content presenter as is.

### A2. `App.axaml` — `MsccFolderTabItem`

- `Margin` = `0` on every state (remove `0,0,2,0` and the selected `0,0,2,-1`). Remove `ZIndex`. Remove the `:disabled` `Opacity`.
- Template: a `Grid ColumnDefinitions="*,2"`.
  - Column 0: `Border#PART_FolderOutline` — `BorderBrush=UiFaceEtchDarkBrush`, `BorderThickness="1"` (unselected), `CornerRadius="4,4,0,0"`, `Background=Transparent`, `Padding={TemplateBinding Padding}`, the existing `ContentPresenter` inside.
  - Column 1: `Border#PART_FolderGap` — `BorderThickness="0,0,0,1"`, same brush, 2 px wide. It carries the rail across the 2 px space between tabs, so the line has no holes.
- `:selected`: `Border#PART_FolderOutline` `BorderThickness="1,1,1,0"`, `Background=Transparent`. **`PART_FolderGap` stays visible**, so the rail resumes immediately to the right of the selected tab's right edge. The rail on the left comes from the previous tab's gap or, for the first tab, starts at the tab's own left edge.
- `:disabled`: keep the outline at **full strength** (so the rail has no pale segment) and dim only the header text (`ContentPresenter` `Opacity` 0.5). Say so in the commit message.
- Keep Padding `10,4`, FontSize 12, SemiBold, MinHeight 26, the text foregrounds as they are. No `PART_SelectedPipe`.

### A3. `App.axaml` — `Border.mscc-tab-well`

- `BorderThickness="1,0,1,1"`, `CornerRadius="0,0,4,4"`, `Margin="2,0,2,2"` (unchanged).
- `UiFaceEtchShadows` becomes outer only: **`0 1 0 0 #40FFFFFF`** (delete the `inset 0 1 0 0 #26FFFFFF` part).
- The well's content moves up 1 px (its top stroke is gone). That is intended and gives a spare pixel at 1024×600; it is not a layout change.

### A4. `Views/MainWindow.axaml`

- Delete the `TabControl.ItemsPanel` `WrapPanel` override (~458–462).
- MAIN: delete the 1 px hairline `Border` (~465) and return the grid to `RowDefinitions="Auto,*"` with the clock bar in row 0 and the spectrum bezel in row 1 (their `Grid.Row` values as before cmd-107). **MAIN has no well and keeps the spectrum bezel; nothing below MAIN's tab is drawn but the content.** With MAIN selected the rail is broken under the MAIN tab and runs to the right edge; MAIN's own left and right edges end on the row's bottom pixel. That is the join for MAIN. Do not wrap MAIN in a well.
- Do not touch anything else in `MainWindow.axaml`.

### A5. Pixel alignment (required, every tab selected, including MAIN)

At **1024×600 and 1280×720**:

- The tab strip's left edge x equals the well's left edge x (the first tab's left border column is the same pixel column as the well's left border). Right edge: the filler ends on the well's right border column.
- Under the selected tab, the rail row (the last header row) is the faceplate color: no line at all between the selected tab's inner width and the well.
- Under every unselected tab and in the 2 px gaps, the rail row is the etch color, exactly 1 px tall, with no doubled (darker) pixel at the joins.
- No tab content moves right or left. Check with MAIN, CW, RX/TX and SETTINGS selected.

**Fit:** all ten headers on one row at 1024×600 (strip width is 690 − 8 = 682 px; each tab is the same width as before, because the 2 px gap column replaces the old 2 px margin). If it overflows, trim `TabItem.Padding` (10,4 → 9,4 → 8,4) only. Do not shrink the font.

## Fallback: **Option B — use it only if A is not pixel-clean after the one screenshot pass**

Do **not** try a second round of A. Instead:

- Revert the A3 well change (restore `BorderThickness="1"`, `CornerRadius="4"`, and the original two-part `UiFaceEtchShadows`) and the A4 MAIN edit stays as in A4.
- Keep the 4 px strip alignment (header `Margin="4,0,4,0"`, StackPanel strip) and the thin 1 px `UiFaceEtchDarkBrush` box outline on **every** tab (all four sides, selected or not, `Margin="0,0,2,0"`, no join, no negative margin).
- Mark the selected tab with a **light bar**, as the `mscc-bar` buttons do when lit: a 3 px bar along the bottom inside the selected tab's box, using the same brush and glow style as the lit state in `MsccLightBarButtonTheme` (read it, reuse its brushes; do not invent a color). Selected text is `UiFaceLabelBrush`, unselected `UiFaceMutedTextBrush`. Disabled: full-strength outline, text at 0.5 opacity, no bar.
- Same fit rule and same one screenshot pass.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] Root cause confirmed in the code: strip x = 0 vs well x = 4; selected tab only overlaps the well's own top stroke.
- [ ] Option A: header `Margin="4,0,4,0"`, StackPanel strip, filler rail, tab gap column, well without its top border and without the inset highlight.
- [ ] MainWindow: `WrapPanel` override and the MAIN hairline removed. No other change; no tab body edited; meters untouched.
- [ ] One screenshot pass at 1024×600 and 1280×720; the pixel rules in A5 hold for MAIN, CW, and SETTINGS selected, and one disabled tab. If not, Option B, no second try.
- [ ] No stray files: `git status --porcelain` shows only the intended files plus the status file; screenshots deleted from `/tmp`.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] One commit: `Avalonia: folder tabs aligned to the well; selected tab joins it` (or `... light bar marks the selected tab` for B).
- [ ] Report commit hash, files changed (expect `App.axaml`, `Views/MainWindow.axaml` only), which option shipped and why, and the strip width.

## Stew's check (printable)

- [ ] The first tab's left edge lines up exactly with the working area's left edge. Nothing hangs out at 1024 or 1280.
- [ ] The selected tab opens into its working area: no line between the tab and the area (Option A), or a light bar marks it clearly (Option B).
- [ ] Unselected tabs sit on a single thin line that continues to the right edge. MAIN, CW, RX/TX, FAVORITES, QRP CAL, AMP CAL, RX IQ, TX IQ, FREQ CAL, SETTINGS all look the same.
- [ ] Greyed tabs (AMP CAL) have dimmed text and the same outline.
- [ ] All ten tab names fit on one row at the minimum window size.
- [ ] Tab contents did not shift sideways. The meters still look right.
