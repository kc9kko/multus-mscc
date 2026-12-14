# cmd-105 — Avalonia SETTINGS tab: skin list, 3-column CAT/audio, SWR on the faceplate

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. **No behavior change to host / CAT / audio / SWR logic** — Refresh, listen, and ini reads stay as they are. Do not commit bin/obj/publish/.deb/VS files or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.

Follows cmd-104 (Build `02d5cfa0`). Stew: Settings needs a short skin list (not the color pickers), a 3-column CAT/audio table, and the SWR block on the faceplate like the other sections. Temps/Status and Connection stay as they are. Vertical scroll is fine; everything must fit **horizontally** at 1024×600 (no horizontal scroll). Check 1280 too.

Line numbers are from `02d5cfa0` (`Views/MainWindow.axaml` 1484–1696). Read the current XAML and VM before editing; names below are the live bindings.

## Scope

`Views/MainWindow.axaml` SETTINGS tab, plus a **small** VM addition for the skin selection and for showing "—" when a host value is unset. Do not change `RefreshHostAudio`, `LinuxDigitalIni`, or SWR apply/listen logic. Do not delete persisted appearance keys. Version stays **1.7.08**. This is a **Linux** presentation (values from mscc-init / `LinuxDigitalIni`). Note in a short comment in the XAML that Windows will be different later (user-selectable devices). Do not build a Windows picker in this command.

The tab stays `Classes="mscc-tab-well"` with `ScrollViewer` vertical Auto. Set `HorizontalScrollBarVisibility="Disabled"`. The inner `StackPanel` `MaxWidth="560"` may go up to **640** if the 3-column table needs it, but not past the well (≈ 663 px at 1024). Section headings stay `mscc-face-heading`.

## 1. UI Appearance → skin buttons (exactly four)

**Remove from view** the four ListBoxes (BACKGROUND / PANEL / BUTTON / ACCENT), all RGB slider stacks, the RGB hex lines, and the help line "Live preview. CUSTOM enables RGB sliders…". **Do not delete** the VM properties or the settings-file keys: `SelectedUiBackground`, `UiBackgroundNames`, `UiBgR` / `UiBgG` / `UiBgB`, `ShowUiBackgroundRgb`, `UiBackgroundRgbText`, and the same set for Panel / Button / Accent. `ResetUiChromeCommand` and `AppearanceSettings` stay. Settings "UI background" already does not paint the main window (cmd-100 faceplate).

Replace that block with a short **skin select**, same light-bar language as the other tabs (mscc-bar, blue when selected):

- Heading **SKINS** (`mscc-face-heading`, FontSize 13). One muted line: "Steel is the current faceplate. Other skins and the editor are coming."
- **Exactly four** `mscc-bar` buttons in one horizontal row (equal width, Height 26, `HorizontalAlignment="Stretch"` in a 4-column grid, ColumnSpacing 4). Room for these four only — do not add a fifth.

| Button | Label | Enabled | Lit |
|---|---|---|---|
| Steel | `Steel` plus a muted `Low CPU` (second line in the button, or `Steel` on the button and `Low CPU` in 9 pt muted text under it) | yes | blue `Classes.mscc-selected` when `SelectedSkinName == "Steel"` |
| Classic | `Classic` + `Low CPU` + muted `coming` | **no** | none |
| Dark | `Dark` + `coming` (Low CPU is fine if a subtitle fits; do not mark Flashy — no Flashy skin exists yet) | **no** | none |
| Olive | `Olive` + `coming` (same) | **no** | none |

Steel is the default and the **only functional** skin (the cmd-100 faceplate; brushed texture is off, so Low CPU). Classic, Dark, and Olive are placeholders: `IsEnabled="False"`. Do not implement switching to them. Clicking Steel (or Restore defaults) only updates `SelectedSkinName` and, for Restore, the chrome keys below.

**Create Skin…** — `mscc-bar`, `IsEnabled="False"`, tooltip `"Skin editor coming."` Do not open a window.

**Restore defaults** — `mscc-bar`, enabled. Label **Restore defaults**. Click: set `SelectedSkinName` to `"Steel"` (blue on Steel) **and** call the existing `ResetUiChromeCommand` (`ResetUiChrome()` ~8592), which writes BACKGROUND BLACK, PANEL AUTO, BUTTON YELLOW, ACCENT AUTO into the hidden/persisted chrome keys. Do not delete those keys. A new `[ObservableProperty] string SelectedSkinName` defaulting to `"Steel"` is enough; persist it only if it slots cleanly into the existing client settings file as an extra field. If you persist it, default missing values to Steel. Do not invent a skin engine.

## 2. Audio / CAT — 3-column grid (Linux, read-only)

Replace the current 2-column list (`MainWindow.axaml` ~1611–1632) with a 3-column `Grid`. Keep the heading **Radio host (mscc-init)**, the **Refresh** button (`RefreshHostAudioCommand`, now `mscc-bar`), a **short** hint, and `HostAudioIniDir`.

Column headers (muted, FontSize 10): **Description** · **ms-sdr (client)** · **Digital app**.

| Description (col 1) | ms-sdr / client (col 2) | Digital app (col 3) |
|---|---|---|
| CAT | `HostCatRadio` (`LinuxDigitalIni.CommPortName()`, usually `/dev/tnt0`) | `HostCatApp` (`CommPortAppEnd`, usually `/dev/tnt1  (also /dev/ttyUSB11)`) |
| Phones Speaker | `HostOperatorSpeaker` | **—** (no app-end value in `LinuxDigitalIni`) |
| Phones Mic | `HostOperatorMic` | **—** |
| Digital Out | `HostDigitalSpeaker` | **—** (ini has only this PC's device; do not invent VirtualA) |
| Digital In | `HostDigitalMic` | **—** (do not invent VirtualB.monitor) |

Show the live string when it is a real device. When the value is empty or the current "(not set — run MSCC Init)" / "(not set)" placeholder, show **—**. A small display helper (value converter, or a trim in the existing getters without changing `RefreshHostAudio`'s reads) is allowed. Do not invent a second audio end.

Keep a short WSJT-X hint under the grid (the current line ~1633 can be tightened, not dropped): Rig=Kenwood TS-2000, serial port = the Digital app CAT value, Audio Out / In are the Digital ends you set in MSCC Init. Keep `HostAudioIniDir` under that.

`RefreshHostAudio()` (~1099) is unchanged. This layout is Linux-only; Windows will be user-selectable later.

## 3. SWR METER — on the faceplate

The SWR block (~1636–1638) is `Background="#FF1A1A1A" BorderBrush="#555" BorderThickness="1"`. Make it match the other sections: `Background="Transparent"`, `BorderThickness="0"`, no dark fill (same as the Radio host wrapper). **Controls and bindings stay:** `SwrEnabled`, `SwrUdpPortText`, `ApplySwrListenCommand`, `SwrHfIp`, `SwrLfIp`, `SwrStatusText`, existing tooltips and help text.

Because the block is no longer a dark card, hard-coded `#CCC` / `#D0D0D0` labels on that block must use `UiFaceMutedTextBrush` so they stay readable on the steel face (cmd-100 contrast). Do not change the green status color (`SwrStatusText` may keep `UiAccentBrush` / `#00FFAA`).

**Apply listen** → `mscc-bar`.

## 4. Temps / Status and Connection — unchanged

Leave the TEMPS / STATUS and CONNECTION blocks (bindings, wording, Local RX port) as they are. Do not restyle them beyond what already comes from the tab well and headings.

## 5. Chrome

All Settings buttons that are still `mscc-gold` (Reset/Restore defaults, Refresh, Apply listen, and the new Create Skin…) become `mscc-bar`. Value/readout boxes on this tab (none required for the 3-column text; SWR port/IP stay text boxes) follow the compact cmd-103 boxed style only if you add a boxed readout — do not invent new boxes for the host table (plain text is enough, accent color for live values, muted for —).

## Fit

Vertical scroll is allowed. **No horizontal scroll** at 1024×600 or 1280×720. The 3-column table and the four skin buttons must sit fully inside the well at 1024. Text in the table may wrap. Report the Settings content width vs the well at 1024.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] Pickers/RGB hidden; persisted chrome keys kept; Steel selected (blue), Classic/Dark/Olive disabled placeholders; Create Skin… disabled; Restore defaults selects Steel and calls `ResetUiChromeCommand`.
- [ ] 3-column CAT/audio table uses the bindings above; audio app-end is —; Refresh and ini path kept.
- [ ] SWR block transparent, controls unchanged, labels readable on the face, Apply listen is `mscc-bar`.
- [ ] Temps/Status and Connection unchanged.
- [ ] No horizontal scroll at 1024×600 or 1280×720. Vertical scroll OK.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] Screenshots of SETTINGS at both sizes (skins, CAT table, SWR, bottom of the tab).
- [ ] One commit: `Avalonia: Settings skins list, 3-column CAT/audio, SWR on the faceplate`.
- [ ] Report commit hash, files changed, and the width measurement.

## Stew's check (printable)

- [ ] UI Appearance is four skin buttons: Steel is on (blue, Low CPU); Classic, Dark, and Olive are visible but disabled (coming).
- [ ] Create Skin… is visible and does nothing (tooltip says the editor is coming).
- [ ] Restore defaults leaves Steel selected and does not bring back the old color pickers.
- [ ] Radio host is a 3-column table: Description, ms-sdr (client), Digital app. CAT shows both ends. Phones and Digital show the client device and — on the app end. Refresh still updates the values.
- [ ] SWR METER no longer sits in a dark gray box; enable, port, Apply listen, and the HF/LF IPs still work.
- [ ] Temps/Status and Connection look as they did.
- [ ] At 1024×600 the tab may scroll vertically, but nothing is clipped on the right.
