# cmd-120 -- Avalonia UI nits: readable inputs in every skin, one gray for dropdowns and lists, light bar = state ON, dummy-load popup buttons

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump of Avalonia** (stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. **Allowed files, all under `Avalonia/src/MSCC.Avalonia/`:** `App.axaml`, `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs`, `Views/SkinEditorWindow.axaml`, `Views/SpectrumWaterfallWindow.axaml`, `Views/DebugLogWindow.axaml`, `Views/RemoteAfWindow.axaml`, `MsccDialog.cs`, `Skins/SkinManager.cs` (one guard only, section 1). **Do not edit** `Controls/UiChromeTheme.cs`, the WPF client or anything under `mscc-ui/`, `rpi/`, `Solidus/`, `installers/`, `linux/`, the servers, `Avalonia/*.aip`, the installer or stage scripts, `MSCC.Core` (no protocol commands, no new opcodes), the `.csproj` (no new packages). **No view-model logic changes.** The dummy-load popup already has the right logic; only its look changes.
>
> **Stew must close MSCC first** (Avalonia, and every ms-sdr-MKII / mscc-recv / Mscc-trans in Task Manager) before Build runs: the deploy at the end refuses while any program runs from `C:\mscc-avalonia`.
>
> **Hard limits (Shack is the radio PC).** **Do not start any server exe, click Connect, launch `MSCC.Avalonia.exe` or any exe in `C:\mscc-avalonia`, open COM/audio.** **Never run `Initialize.bat` or `Add-MsccFirewall.ps1`.** **Never touch `C:\mscc-net9`, `%LocalAppData%\MSCC-NET9`, `%LocalAppData%\MSCC`, or `%LocalAppData%\MSCC-Avalonia`** (no read, no write; any scratch work uses `%TEMP%\mscc-120-test\` only). The only real folder you change is `C:\mscc-avalonia`, and only through the deploy script at the end. Never commit publish output, bin/obj, pdb, tlog, scratch, or `.mscc-coord/status/*`. `git add` specific paths only. Stew's own files stay untouched: run `git status --short` first; if anything other than your edits shows (his notes, `Avalonia.aip`), leave it unstaged.
>
> **Stop and report (do not work around):** a build fails for a reason outside the allowed files; a Fluent resource or template part named in this brief does not exist in Avalonia 12.1.6 (say what you found instead); the publish or deploy fails; a process is running from `C:\mscc-avalonia` (name it; never kill it).

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on top of origin/main `2aae5e36` (Shack was clean and even with origin when this was written). Line numbers below are at that commit; search by text if they have moved. If `git fetch` shows Shack behind origin, do not pull; commit on the current HEAD and say so.

## Why (Stew's list, 2026-11-29)

1. **Typing is invisible.** Click the Host IP box, a CW CQ memory slot, or the Favorites Name box: the box goes **black on focus with black text**.
2. **Those boxes are white in the Classic and light skins.** Stew wants dark gray with white text in every skin.
3. **Dropdown and list hover turns the text white** (invisible on Classic). Settings > Audio and CAT dropdowns are a gray that works in all skins: use that one look everywhere. The number box next to a slider gets the same gray.
4. **Light bar = state ON.** The Connect/Disconnect button, LOG and S/W must light the bar when active. Buttons that do something once (A>B, Clear RIT, Save settings, Refresh, filters, CW speed and pitch) have **no bar at all**, because a gray bar suggests a function.
5. **The QRP CAL (and AMP CAL) popup "IS A WELL MATCHED ANTENNA OR DUMMY LOAD ATTACHED?" shows no Yes/No buttons.**

## What the source shows (read before you edit)

- **Skins drive the wrong brushes for inputs.** `Skins/SkinManager.cs` `BuildResources` writes `UiWellFillBrush` (Classic `FFFFFF`, Steel `222222`, Dark `111111`, Olive `1E2116`), `UiValueBoxBrush`/`UiValueBoxBorderBrush` (Steel `444444`/`888888`, Classic `FFFFFF`/`808080`) and `UiFaceTextBrush` (the skin text color, dark on Classic) onto the application. Every text box, list and number box reads those, so it follows the skin. Custom skins come through `SkinDerive.FromRoles` the same way (`valueBox = FFFFFF` for light faces).
- **Why focus goes black.** `App.axaml` `TextBox.mscc-host-ip` (and `:pointerover`, `:focus`) set `Background`/`Foreground`/`CaretBrush`, but Avalonia's Fluent `TextBox` paints the border/background part from its own state resources (`TextControlBackgroundFocused` and friends, near-black in the Dark variant; the app is `RequestedThemeVariant="Dark"`), so focus paints black under the skin's text color (black on Classic). The four CQ slot boxes (`MainWindow.axaml` lines 628, 646, 664, 682) and the Favorites Name box (`Classes="mscc-hostport"`, line 887) have the same problem; the CQ boxes also carry local `Background`/`Foreground`/`CaretBrush` that beat any style.
- **Why hover text goes white.** `ListBox.mscc-cw-list` / `mscc-compact-list` (CW tab lines 518-550, RX/TX tab lines 782-838) set `Background=UiWellFillBrush`, `Foreground=UiFaceTextBrush`, but Fluent's `ListBoxItem` hover/selected state resources paint white text (Dark variant). Same for the Favorites `ListBox` (line 916, items with local `Foreground=UiFaceTextBrush`).
- **What "Audio and CAT gray" is.** The Settings tab ComboBoxes (`MainWindow.axaml` lines 1758-1784) are plain `ComboBox`es styled by a local `Border.Styles` block (lines 1701-1740) with `Background=UiValueBoxBrush`, popup `UiValueBoxBrush`, items inverted on hover. On Steel that is `#444444` with border `#888888`. That is the gray Stew likes. Stew's screenshots could not be read by the agent that wrote this brief; if the Settings dropdowns on Steel do not match `#444444` on your reading of the code, say so in the report.
- **Number boxes** next to sliders are `Border Background=UiValueBoxBrush BorderBrush=UiValueBoxBorderBrush` around a `TextBlock Foreground=UiFaceTextBrush` (for example lines 561, 578, 597, 721-771, 1019, 1125, 1130, 1178, 1183, 1215, 1233, 1314-1342, 1427, 1601, and `SpectrumWaterfallWindow.axaml` line 126). White on Classic.
- **Light bar.** `App.axaml` `MsccLightBarButtonTheme` (line 367) always builds `Border#LightBar` (3 px, `UiBarSlotOffBrush` gray); `.mscc-selected` makes it blue (`UiBarSlotOnBrush`), `.mscc-tx-on` red. The content has `Margin="0,0,0,6"` to leave room for it. Every `Classes="mscc-bar"` button therefore shows a gray bar, used or not. The Connect button (line 38) has **no** `Classes.mscc-selected` binding. `LOG` (line 2033) and `S/W` (line 1899) open windows from `MainWindow.axaml.cs` (`LogButton_OnClick` line 448 keeps `_logWindow`, `SwButton_OnClick` line 467 keeps `_swWindow`) with no bar state.
- **Dummy-load popup.** `ViewModels/MainViewModel.cs` `EnsureCalLoadWarningAsync` (line 4895) calls `MsccDialog.ConfirmAsync(...)`, which in `MsccDialog.cs` builds Yes/No `Button`s with **no class**, in a `Window` whose `Background` is `UiWellFillBrush`. Fluent's default dark Button is a translucent white face with white text, so on a white well (Classic/light) the buttons are **there but invisible**. This is the most likely cause (confirm it from the Fluent Button theme in section 7; if it is something else, say what). The same helper is used by QRP CAL (lines 4930, 4996), AMP CAL (5320, 5403) and TX IQ (6019) and shares `PowerCalLoadConfirmed`. WPF parity (read-only, `mscc-ui/windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Wpf/ViewModels/MainViewModel.cs` `EnsurePowerCalWarningAccepted`, line 3966): a Yes/No MessageBox, Yes sets the once-per-session flag and continues, anything else returns false.

## Decisions (made here; do not reopen)

| Item | Decision |
|---|---|
| Input palette | **Fixed, not part of any skin.** New resource keys in `App.axaml` `Application.Resources`, never written by `SkinManager`, never in a `.skin` file: `UiInputFillBrush` `#FF444444`, `UiInputBorderBrush` `#FF888888`, `UiInputBorderFocusBrush` `#FFC8C8C8`, `UiInputTextBrush` `#FFFFFFFF`, `UiInputPlaceholderBrush` `#FFB0B0B0`, `UiInputSelectionBrush` `#FF3D6FB5` (selected text stays white), `UiInputItemHoverBrush` `#FF5C5C5C`, `UiInputItemSelectedBrush` `#FF6E6E6E`, `UiInputDisabledFillBrush` `#FF3A3A3A`, `UiInputDisabledTextBrush` `#FF9A9A9A`. White text on the fill, hover and selected colors is at least 4.5:1 (report the three ratios). These hexes are the Steel Settings gray (`UiValueBoxBrush` `444444` / border `888888`) plus a lighter hover and selected step; if you change one for contrast, report the new value. |
| Text boxes | Fill, text and caret are **identical** in idle, hover, focus and pressed (`UiInputFillBrush`, `UiInputTextBrush`, white caret). Only the border may step to `UiInputBorderFocusBrush` on focus so the focused box can be found. All skins, built-in and imported. |
| Dropdowns and lists | One look app-wide: closed box `UiInputFillBrush` with `UiInputTextBrush`; popup `UiInputFillBrush` with `UiInputBorderBrush`; item hover `UiInputItemHoverBrush`; item selected `UiInputItemSelectedBrush`; **text white in every state** (no more inverted hover). Applies to every `ComboBox`/`ComboBoxItem` and every `ListBox`/`ListBoxItem` in the app. |
| Number boxes | Same fill, border and white text (`UiInputFillBrush`, `UiInputBorderBrush`, `UiInputTextBrush`). |
| Where | Global styles in `App.axaml` (they reach every window). Remove the local `Background`/`Foreground`/`CaretBrush` that fight them. Do **not** restyle skin-driven panels, wells, meters, bar buttons, tabs, VFO, face text, headings or checkboxes. |
| Bar rule | **The bar means "this button shows a state that stays after you release it".** Bar kept: latches (PTT, TUN/Tune, AMP, CMP, NB, NR, AN, MON, SPLIT, 2 TONE, Remote), choose-one groups (bands, modes, Phones/Digital, QRP/AMP select, NB/NR LOW/MED/HIGH, cal band pickers, skin choices, skin-editor Skin/Text/Buttons), running sessions (TX and CALIBRATE in the cal tabs, RX IQ start, FREQ CAL Manual and Loose), connection (Connect/Disconnect), open window (LOG, S/W). **No bar:** everything that acts once (copy, swap, clear, save, apply, refresh, reset, accept, reject, cancel, confirm, close, record, play) and every picker that steps or cycles a value (filter Lo/Hi/CW, Step, AGC, CW speed -/+, CW WPM -/+, CW hold -/+, CW Hz, FREQ CAL ppm -/+, S/W time marker). |
| How the bar goes | Class `mscc-nobar` on a `Button.mscc-bar`. In `MsccLightBarButtonTheme` the class sets `Border#LightBar` `IsVisible=False` (not drawn, not laid out) and resets the content `Margin` to `0` so the label centers. Pressed, hover, edge and shine look unchanged. A button must never have both `mscc-nobar` and a `Classes.mscc-selected`/`mscc-tx-on` binding. |
| Dialog | `MsccDialog` gets a fixed dark window (not `UiWellFillBrush`) with white text and its buttons styled as `mscc-bar mscc-nobar`, so it reads in every skin. Same for every `MsccDialog` use (Alert, Confirm, Yes/No/Cancel, OK/Cancel). Logic unchanged. |
| Skins | Skin colors for buttons, meters, panels, faceplate, tabs stay as they are. The Create Skin editor's own preview swatches and its "Normal/Selected" sample buttons stay skin-driven. |

## Work

### 1. Palette and guard (`App.axaml`, `Skins/SkinManager.cs`)

- Add the ten `UiInput*` brushes above next to the other `Ui*` brushes with a comment: fixed, skin-independent.
- `SkinManager.BuildResources`: in the loop that applies `skin.Overrides`, skip any key that starts with `UiInput` (so a skin can never recolor them). One guard, no other change to the file.

### 2. Text boxes (`App.axaml`, `MainWindow.axaml`, `RemoteAfWindow.axaml`, `SkinEditorWindow.axaml`)

- **First read the real Fluent TextBox** for Avalonia 12.1.6 (the compiled theme in `Avalonia.Themes.Fluent` in the NuGet cache `%USERPROFILE%\.nuget\packages\avalonia.themes.fluent\12.1.6`, or the 12.1.6 `TextBox.xaml` on GitHub) and list the exact state resource names and template parts it uses for background, foreground, border, placeholder and selection in normal, pointerover, focus and disabled. Expected: `TextControlBackground`, `...PointerOver`, `...Focused`, `...Disabled`; `TextControlForeground...`; `TextControlBorderBrush...`; `TextControlPlaceholderForeground...`; `TextControlSelectionHighlightColor`; part `Border#PART_BorderElement`. Use what is really there.
- Add one global `TextBox` style in `App.axaml` that points every one of those state resources (use `Style.Resources` on the style, or template-part selectors such as `^:focus /template/ Border#PART_BorderElement`, whichever the theme needs) at the `UiInput*` brushes, plus `Foreground`, `CaretBrush`, `SelectionBrush`, `SelectionForegroundBrush` (white on `UiInputSelectionBrush`), `BorderBrush`. Read-only boxes get the same colors.
- `TextBox.mscc-host-ip`, `TextBox.mscc-hostport`, `TextBox.hsb` (Create Skin editor, `SkinEditorWindow.axaml` line 68): keep their size, font, padding and alignment; remove their `Background`/`Foreground`/`CaretBrush`/`BorderBrush` setters and the `:pointerover`/`:focus` blocks that repeat them, so the global style wins.
- Remove the local `Background`, `Foreground`, `CaretBrush` from the four CQ slot boxes (`MainWindow.axaml` lines 630, 648, 666, 684) and from the Remote Audio `LogBox` (`RemoteAfWindow.axaml` line 92); keep their other attributes. The Settings boxes without a class (`SwrUdpPortText`, `SwrHfIp`, `SwrLfIp`, lines 1812-1831) and the Settings local-port box need no edit once the global style exists.
- The host history arrow (`ComboBox.mscc-host-pick`, `MsccHostPickTheme`, lines 303-361 and 805-816) and `ComboBox.mscc-hostport`: use `UiInputFillBrush`/`UiInputBorderBrush`/`UiInputTextBrush` instead of `UiWellFillBrush`/`UiFaceTextBrush` (hover step: `UiInputItemHoverBrush` on the arrow button).
- Report the Fluent resource and part names you actually overrode.

### 3. Dropdowns and lists (`App.axaml`, `MainWindow.axaml`, `SpectrumWaterfallWindow.axaml`)

- **Read the real Fluent `ComboBox`, `ComboBoxItem`, `ListBox`, `ListBoxItem` resources** the same way. Expected: `ComboBoxBackground`/`...PointerOver`/`...Pressed`/`...Focused`/`...Disabled`, `ComboBoxForeground...`, `ComboBoxBorderBrush...`, `ComboBoxDropDownBackground`, `ComboBoxDropDownBorderBrush`, `ComboBoxDropDownGlyphForeground`, `ComboBoxItemBackground...`/`ComboBoxItemForeground...` for pointerover, pressed, selected, selected-pointerover, selected-pressed; `ListBoxItemBackground...` and `ListBoxItemForeground...` for the same states.
- Add global `ComboBox`, `ComboBoxItem`, `ListBox` and `ListBoxItem` styles in `App.axaml` that set every one of those resources to the dropdown/list decisions above (white text in all states). This replaces the Settings-only `Border.Styles` block at `MainWindow.axaml` lines 1701-1740: **delete the color setters in that block**. Keep the layout setters it also carries (`HorizontalAlignment`, `MaxWidth`, `Height`, `FontSize`, `Padding`) in that `Border.Styles` (layout only, no colors).
- Lists: `ListBox.mscc-cw-list`, `ListBox.mscc-compact-list` and the Favorites `ListBox`: remove the local `Background=UiWellFillBrush`/`Foreground=UiFaceTextBrush` on the five CW lists (lines 521-553) and the RX/TX lists (lines 785-841) so the global look applies (gray fill, white text). Favorites: the list item `TextBlock`s have local `Foreground=UiFaceTextBrush` (lines 923-931): change them to `UiInputTextBrush`, and set the panel behind the list (`Border` line 902 and the `Grid` at line 906) to `UiInputFillBrush` so the rows are white on gray in every skin.
- `SpectrumWaterfallWindow.axaml` color and palette lists (`sw-color`, `sw-palette`, the density list at line 210) and its `ComboBox`es (lines 157, 177), `DebugLogWindow.axaml` line 41, `RemoteAfWindow.axaml` combos (lines 40, 77): they keep their own fixed `#111111` backgrounds where they have them; they take the new hover/selected rules from the global styles. Check each one reads (white text, visible selected row) and report.

### 4. Number boxes (`MainWindow.axaml`, `SpectrumWaterfallWindow.axaml`)

- Every `Border` that wraps a slider or cal number (`UiValueBoxBrush` / `UiValueBoxBorderBrush`, list in "What the source shows"): switch to `UiInputFillBrush` / `UiInputBorderBrush`, and its `TextBlock` to `UiInputTextBrush`. Use `rg "UiValueBox" Avalonia/src` for the complete list and report each file and line changed.
- **Leave alone:** the cal lamp borders (`Classes="cal-lamp"`, lines 970, 1082: border color only), the Create Skin editor's preview value boxes (`SkinEditorWindow.axaml` lines 177-218), and the plain `TextBlock.mscc-slider-value` numbers on the rails (they have no box).

### 5. Light bar = state ON (`MainWindow.axaml`, `MainWindow.axaml.cs`)

- **Connect/Disconnect (line 38):** add `Classes.mscc-selected="{Binding IsConnected}"` (blue bar while connected).
- **LOG and S/W:** give the two buttons names (`x:Name="LogButton"`, `x:Name="SwButton"`). In `LogButton_OnClick` and `SwButton_OnClick`, after the window is shown, set the class `mscc-selected` on the button; clear it in the existing `Closed` handlers (`_logWindow.Closed` line 460, `_swWindow.Closed` line 476) and wherever the code closes them with the main window (lines 712-721). If the window is already open and the click only activates it, the bar stays lit. Use `Classes.Set("mscc-selected", bool)`.
- Existing `mscc-selected` / `mscc-tx-on` bindings stay exactly as they are (latches, bands, modes, Phones/Digital/Remote, NB/NR levels, skin choices, cal TX and CALIBRATE, RX IQ, FREQ CAL Manual/Loose, SPLIT, 2 TONE, PTT, TUN, AMP, CMP, NB, NR, AN, MON).

### 6. Take the bar off buttons that do not hold a state (`App.axaml`, all views)

- In `MsccLightBarButtonTheme` add the two styles from "How the bar goes" (`^.mscc-nobar /template/ Border#LightBar` `IsVisible=False`; `^.mscc-nobar /template/ ContentPresenter#PART_ContentPresenter` `Margin=0`).
- **Audit every `<Button` in `Avalonia/src/MSCC.Avalonia/Views/*.axaml` and `MsccDialog.cs`** (about 130 in `MainWindow.axaml`, 8 in `SkinEditorWindow.axaml`, 3 in `SpectrumWaterfallWindow.axaml`, 2 in `DebugLogWindow.axaml`, the dialog buttons built in code). The expected result below is Stew-approved in principle; **verify each against the source** (a Command that turns something on/off, or a `Classes.mscc-*` binding, means the bar is kept) and **report any button where the source disagrees with this table instead of silently choosing**. Add `mscc-nobar` to the no-bar ones.

| Tab / window | Bar kept (state) | No bar (`mscc-nobar`) |
|---|---|---|
| Left rail (all tabs) | Connect/Disconnect (new), Phones, Digital, Remote | Lo cut, Hi cut, CW filter (pickers), Clear RIT, A>B, B>A, A<>B, Step (picker) |
| Left rail band strip | SPLIT, bands 2200 to 10 and GEN | (none) |
| CW | (none) | CW speed -/+, WPM -/+, hold -/+ (pickers); slot R and P x4 (record, play) |
| RX/TX | QRP, AMP (select), Tune, 2 TONE | (none) |
| FAVORITES | (none) | SAVE, RECALL, DELETE |
| QRP CAL | band pickers, TX, CALIBRATE | RESET ALL, Yes, No |
| AMP CAL | band pickers, TX, CALIBRATE | RESET ALL, Accept, Reject, Cancel |
| RX IQ | Start (session) | SAVE, APPLY ALL, RESET ALL, ZERO, RESET FREQ, Confirm, Cancel |
| TX IQ | band pickers, TX | SAVE, RESET ALL, Confirm, Cancel |
| FREQ CAL | Manual, Loose | AUTO, CHECK, RESET, STOP, ppm -/+, Coarse, Fine, Auto Cancel, Accept, Reject, Confirm, Cancel |
| SETTINGS | Steel, Classic, Dark, Olive, each custom skin | Create Skin, Export, Import, Delete, Restore defaults, Refresh (x2), Apply, Apply listen, Save settings |
| Right rail | PTT, TUN, AMP, CMP, six modes, NB, NR, AN, MON, NB and NR LOW/MED/HIGH, S/W (new), LOG (new) | AGC (cycle), CW speed -/+, CW Hz (cycle) |
| Create Skin window | Skin, Text, Buttons (choose one); the Normal/Selected samples unchanged | Save As, Apply, Close |
| S/W window | (none) | RST, time marker (cycle), Close |
| Debug log window | (none) | RESET LOGS, CLOSE |
| Remote Audio window | (none; `Reset EQ` is a `mscc-gold` button, unchanged) | (none) |
| `MsccDialog` | (none) | every dialog button |

- The **cal-tab TX buttons** are latches (red bar while TX is on) and **keep** their bar. Stew's note listed "TX/RESET ALL" under momentary; Build keeps the red state bar on the TX buttons, takes it off RESET ALL, and lists this row in the report for Stew to confirm.
- A one-off check script in `%TEMP%\mscc-120-test\` (not committed) must pass: for every `Button` in `Views/*.axaml` with `Classes` containing `mscc-bar`, **exactly one** of (a) a `Classes.mscc-selected`/`Classes.mscc-tx-on` binding or a code-set bar state, (b) `mscc-nobar`; none with both; none with neither. Paste its output.

### 7. Dummy-load popup (`MsccDialog.cs`)

- **Confirm the cause first:** read the Fluent `Button` theme in 12.1.6 and state the default face and foreground in the Dark variant; compare to the dialog `Window.Background` (`FaceBrush("UiWellFillBrush", ...)` in `ShowAsync`). Say in the report whether white-on-white explains the missing buttons, and by which resource.
- Fix in `MsccDialog.ShowAsync`: `Window.Background` a fixed dark gray (`#FF2B2B2B`; not a skin brush), message `TextBlock.Foreground` `UiInputTextBrush` (or white), and every button `Classes` `mscc-bar mscc-nobar` (add the classes in `Add(...)`; the app-level styles reach this window). Keep `MinWidth=80`, `Height=28`, the window size and the owner logic.
- **Always dismissible, keep and check:** Yes is the default (Enter); No (or Cancel / OK for the single-button forms) has `IsCancel=True` so **Esc** closes; the window X closes it. `ConfirmAsync` treats No, Cancel and X alike as "not confirmed". If the owner is null the non-modal path still closes. Do not add `Topmost`, do not block the main window beyond the existing `ShowDialog`.
- **Behavior to confirm (read-only, no change to the view model):** `EnsureCalLoadWarningAsync` already returns true without asking when `PowerCalLoadConfirmed` is true; **Yes** sets `PowerCalLoadConfirmed = true` (the "Dummy load / matched antenna confirmed" checkbox, `MainWindow.axaml` line 1005, ticks) and the caller continues to CALIBRATE/TX; **No or X** leaves it false, the caller returns, the checkbox stays unticked. AMP CAL and TX IQ call the same helper and the same flag (there is no second checkbox on AMP CAL; add none). This matches WPF `EnsurePowerCalWarningAccepted`. Keep the popup text exactly as it is in `EnsureCalLoadWarningAsync` (the source has the ohm sign in "50 ohm"; do not touch that line).

## Verify

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings; Linux-path build with `-p:MsccWindowsAudio=false`: 0 errors. The XAML is compiled, so a bad resource name, selector or binding shows here.
- `rg "UiWellFillBrush|UiFaceTextBrush|UiValueBox" Avalonia/src/MSCC.Avalonia/Views` and `App.axaml`: list what is left and say why each remaining use is a skin-driven panel, label or preview (none on a `TextBox`, `ComboBox`, `ListBox`, `ListBoxItem` or number-box `Border`).
- The section 6 check script output (every `mscc-bar` button is state or `mscc-nobar`, never both, never neither); the button table with real counts (tab, button, class, bar yes/no); total `<Button` count in `Views/*.axaml` equals the rows in the table.
- Contrast ratios (white on fill, hover, selected), computed in a throwaway script.
- `git diff --name-only`: only the allowed files; `Controls/UiChromeTheme.cs`, `mscc-ui/`, `Avalonia.aip` and the view models untouched (paste it).
- **No headless or screenshot test is possible on Shack** (no new packages, nothing is launched). Stew does the visual test below.

## Commit, then publish and deploy

Commit only, no push. `git add` the specific paths you changed (check `git status` first). Message: `Avalonia UI: fixed gray input palette, white text on focus and hover, bar only on state buttons, Connect/LOG/S-W lit, readable dummy-load popup`. Then, from `Avalonia\`:

```
powershell -ExecutionPolicy Bypass -File .\publish-for-windows.ps1
powershell -ExecutionPolicy Bypass -File .\deploy-to-working-folder.ps1
```

If the deploy refuses because a program is running from `C:\mscc-avalonia`, stop, name the process, and do not kill it. Confirm after a successful deploy: new `MSCC.Avalonia.exe` timestamp in `C:\mscc-avalonia`; no exe started.

## Report back to Stew

Commit hash; files changed; the Fluent resource and part names you overrode (TextBox, ComboBox, ListBox); the three contrast ratios and any palette hex you changed; every file and line where a `UiValueBox` or well brush was replaced; the cause of the invisible dialog buttons; the full button table (tab, button, class toggle/momentary/picker, bar yes/no) with the rows where the source disagreed with the expected table and the cal-tab TX row; the check script output; both build results; the `git diff --name-only`; the publish and deploy summaries; confirmation that nothing was started, connected or opened on Shack and that Stew's own files are untouched.

## Not in this cmd

No new skins, no skin file format change, no change to bar colors or the skin editor's roles. No change to the CQ slot sizes. No other dialogs reworded. No WPF. No Linux-only work (the shared styles apply on Linux too; it must build). No installer or release.

## Stew's check (printable; Shack)

Do each **on Steel, Classic, Dark, Olive and one imported custom light skin** (Settings > Import a light skin you exported earlier).

- [ ] Close MSCC and any ms-sdr / mscc-recv / Mscc-trans in Task Manager **before** Build runs. After Build, launch from the **MSCC Avalonia** desktop icon.
- [ ] **Host IP box:** click it, type digits: white text on dark gray, white caret, never black. Same when the mouse is over it and when it is not focused.
- [ ] **CW tab:** click each of the four CQ memory slot boxes and type: readable, same gray. **FAVORITES:** the Name box, same. Settings: the SWR port and IP boxes, the local port box, the Create Skin hex and name boxes, the Remote Audio log box: all dark gray with white text.
- [ ] **Dropdowns:** Settings Audio and CAT, the Favorites Band box, the host history arrow, Remote Audio devices, S/W window combos. Hover and selected rows: gray with **white** text, readable on Classic.
- [ ] **Lists:** the five CW tab lists, the RX/TX tab lists, the Favorites list. Hover and selected rows gray with white text. S/W window color lists readable.
- [ ] **Number boxes** next to sliders and on the cal tabs: dark gray, white numbers.
- [ ] **Bar = state.** Not connected: Connect has no lit bar. Connect: bar lit blue, Disconnect: off. **LOG** lit while the log window is open, off when you close it; **S/W** the same. PTT, TUN, AMP, CMP, NB, NR, AN, MON, bands, modes, Phones/Digital/Remote, SPLIT, 2 TONE still light as before.
- [ ] **No bar at all (no gray strip)** on: A>B, B>A, A<>B, Clear RIT, Lo/Hi/CW filter, Step, AGC, CW speed -/+, CW Hz, Save settings, Refresh, Apply, Create Skin, Export, Import, Delete, Restore defaults, RESET ALL, SAVE/RECALL/DELETE, R and P on the CW slots. Their text is centered and they still press and release normally.
- [ ] **Review the button table** Build sends: anything with a bar that should not have one, or the other way round? In particular the cal-tab **TX** buttons (kept with the red bar while TX is on).
- [ ] **QRP CAL:** pick a band, press TX or CALIBRATE: the popup "IS A WELL MATCHED ANTENNA OR DUMMY LOAD ATTACHED?" now shows **Yes and No**, readable on Classic. **Yes:** the "Dummy load / matched antenna confirmed" box ticks and the step continues (use the dummy load). **No**, **Esc** and the window **X** each close it, nothing starts, the box stays unticked. Repeat on **AMP CAL** (needs the amplifier on). It does not ask again after a Yes in the same session.
- [ ] Other popups (Delete skin, Save I/Q, Reset confirms, Select a Band) show readable text and buttons on Classic.
- [ ] Switching skins changes the faceplate, buttons, meters and panels as before; the gray inputs do **not** change with the skin.
