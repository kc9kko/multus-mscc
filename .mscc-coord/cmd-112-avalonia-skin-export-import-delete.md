# cmd-112 — Avalonia skin Export, Import, and Delete

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Do not edit** `rpi/`, `Solidus/`, `installers/rpi/`, the WPF client (`mscc-ui/windows-work-tree/mscc-mscc/mscc-new`), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`**; call its public API only. No new radio protocol commands. Never commit bin/obj/publish/.deb/VS files, screenshots, test `.skin` files, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Scope guard.** Three buttons, the file dialogs behind them, and the confirmation prompts. The four built-in skins stay exactly as they are (Stew decided this; their hex values and look do not change). No layout change except the SETTINGS skin-button row in §4. Do not add Export, Import, or Delete to the Create Skin editor (the editor bottom row is already full, and these are library actions on the selected skin in SETTINGS). No Flashy tag, no editor feature work, no audio or CAT device pickers (see **Later**, at the end).
>
> **Time box.** One implementation pass, then **one screenshot pass**: SETTINGS at 1024×600 with a custom skin selected (Delete enabled) and with a built-in selected (Delete disabled); the Overwrite / Keep both prompt; SETTINGS after an import. Screenshots go in `/tmp` and are deleted afterward. Delete any test `.skin` file you made under the skins folder or elsewhere when done. Do **not** create test windows, test projects, or scratch files in the repo.

Follows cmd-111 (Build `7c265a65`). Line numbers are from that commit; read the files before editing.

## What exists (read these first)

| File | What it gives you |
|---|---|
| `Skins/SkinFile.cs` | Folder (`<ConfigBase>/MSCC-Avalonia/skins`), `LoadAll`, `TrySave` (atomic write, refuses built-in names, sanitizes the stem), `IsBuiltInName`, `BuiltInCanonical`, `SanitizeStem`, `Hex`, `TryHex`. `Format` and `ReadOne` are private today. Unknown keys are ignored. Missing or bad FACE/TEXT/BUTTON/BACKLIGHT fall back to Steel silently. TAG is ignored; custom skins are Low CPU. |
| `Skins/Skin.cs` | `IsCustom`, `BacklightPercent`, `RoleFace` / `RoleText` / `RoleButton`. |
| `Skins/SkinDerive.cs` | `FromRoles(name, face, text, button, backlight)`, `SnapBacklight`. |
| `Skins/SkinManager.cs` | `CustomSkins`, `LoadCustom`, `AddOrReplaceCustom`, `CanonicalName`, `Get`, `Apply`. No remove method yet. |
| `ViewModels/MainViewModel.cs` | `SelectedSkinName`, `CustomSkins`, `HasCustomSkins`, `AcceptCustomSkin` (~8661: add or replace, select, apply, set backlight, `ScheduleSaveClientSettings`), `SelectSkin`, `RestoreSkinDefaults` / `ResetUiChrome` (Steel; does not delete custom files). |
| `Views/MainWindow.axaml` | SETTINGS skin card (~1501–1599): four built-in buttons, wrapping custom list, then `[Create Skin…] [Restore defaults]`, then BACKLIGHT. |
| `Views/MainWindow.axaml.cs` | `CreateSkinButton_OnClick` (~480) and `CustomSkin_OnClick`. Put the new click handlers next to these. |
| `MsccDialog.cs` | `AlertAsync`, `ConfirmAsync` (Yes/No), `YesNoCancelAsync` (Yes/No/Cancel). Buttons are hard-coded captions today. Owner is the main window. |

There is no `StorageProvider` usage in the project yet. Use Avalonia's built-in `TopLevel.StorageProvider` (`Avalonia.Platform.Storage`): `SaveFilePickerAsync` / `OpenFilePickerAsync`. No third-party dialog library.

## 1. Placement: SETTINGS, next to Create Skin

Put **Export…**, **Import…**, and **Delete** on the SETTINGS skin card, in the same row as **Create Skin…** and **Restore defaults** (`Views/MainWindow.axaml` ~1571).

Turn that `StackPanel Orientation="Horizontal"` into a `WrapPanel` with `ItemSpacing` / child `Margin` of 8,0 so the five buttons wrap instead of overflowing:

`[Create Skin…] [Export…] [Import…] [Delete] [Restore defaults]`

Same look as today: `Classes="mscc-bar"`, Height 26, Padding `10,0`. Tooltips: `Export the selected skin to a .skin file.`, `Import a .skin file.`, `Delete the selected custom skin.`, and leave Restore defaults as it is.

- **Export…** and **Import…** are always enabled.
- **Delete** is enabled only when the selected skin is custom (`IsCustomSkinSelected` on `MainViewModel`, true when `SkinManager.Get(SelectedSkinName).IsCustom`). Disabled for Steel, Classic, Dark, and Olive, with tooltip `Built-in skins cannot be deleted.`
- The card, the wrap, and the custom-skin list must fit **1024×600 with no horizontal scroll**. SETTINGS may scroll vertically, as it already can.
- Do not add these buttons to `SkinEditorWindow`. The note text stays `Pick a skin, or make your own with Create Skin.`

## 2. `SkinFile` and `SkinManager`

Keep the cmd-111 format exactly (UTF-8, `key=value`, `#` comments, case-insensitive keys, invariant culture):

```
# MSCC Avalonia skin
NAME=Desert Sand
TAG=LowCPU
FACE=#…
TEXT=#…
BUTTON=#…
BACKLIGHT_PERCENT=100
```

Make these public (or add equivalents; do not invent a second format):

- `string Format(Skin skin)` — the same text `TrySave` writes today.
- `bool TryWrite(string path, Skin skin, out string? error)` — atomic write to **any** path (temp next to the file, then `File.Move(..., overwrite: true)`; delete the temp on failure). Does **not** refuse built-in names (Export of Steel is allowed). Does **not** add the file to the skins folder or to `SkinManager`.
- `SkinFileRead? TryRead(string path, out string? error)` and `SkinFileRead? TryParse(IEnumerable<string> lines, string fallbackName, out string? error)` — never throw. A missing or unreadable file sets `error` and returns null (Import then shows `MsccDialog.AlertAsync` and stops). A readable file always returns a skin. Missing or unparseable `FACE` / `TEXT` / `BUTTON` / `BACKLIGHT_PERCENT` fall back to Steel's role (`#3E4A58`, `#EEF2F6`, `#1C1F24`, 100) and **append a warning** such as `FACE was missing; used Steel's #3E4A58.` or `TEXT was not a valid color; used Steel's #EEF2F6.` A missing `NAME` uses `fallbackName` (the file stem) and warns. Unknown keys, including `TAG`, stay ignored. `SkinFileRead` holds the `Skin` (from `SkinDerive.FromRoles`) and `IReadOnlyList<string> Warnings`.
- `string WithImportedSuffix(string name)` — if `IsBuiltInName(name)`, return `"<canonical> (imported)"` trimmed to 32 characters (truncate the base, never the suffix, if needed). Otherwise return the trimmed name (max 32).
- `string NextCopyName(string name, IEnumerable<string> existing)` — first unused `"<name> 2"`, `"<name> 3"`, … (case-insensitive against `existing`). If the result would exceed 32 characters, trim the base so the suffix fits.
- `bool TryDelete(string name, out string? error)` — delete every `*.skin` in `Folder` whose `NAME` matches (the same sweep `TrySave` already uses in `RemoveOtherFilesWithSameName`). Missing folder or missing file is success. An IO failure sets `error` and returns false.

`SkinManager.RemoveCustom(string name)`: drop that entry from `_custom` (case-insensitive). No-op for built-in names or unknown names.

## 3. Button behavior (definite)

Handlers live in `MainWindow.axaml.cs` next to `CreateSkinButton_OnClick`, because the pickers need a `TopLevel`. File work goes through `SkinFile`. List, apply, backlight, and `SKIN=` go through `MainViewModel` (`AcceptCustomSkin`, a new `DeleteCustomSkin`, `SelectSkin`). Use `MsccDialog` for prompts, not a new dialog type.

### Export…

Exports **the currently selected skin** in SETTINGS (a custom skin or a built-in).

1. `var skin = SkinManager.Get(vm.SelectedSkinName)`.
2. Open `TopLevel.GetTopLevel(this).StorageProvider.SaveFilePickerAsync` with `Title="Export Skin"`, `SuggestedFileName = (SkinFile.SanitizeStem(skin.Name) ?? "skin") + ".skin"`, `DefaultExtension="skin"`, and a single type **MSCC skin** (`*.skin`). Cancel = do nothing.
3. Build the file from the three roles: `SkinDerive.FromRoles(skin.Name, skin.RoleFace, skin.RoleText, skin.RoleButton, backlight)`. For a custom skin, `backlight` is `skin.BacklightPercent ?? 100`. For a built-in, use the current SETTINGS `BacklightPercent` so the file is complete and importable. `TAG=LowCPU` as today.
4. Write with `TryWrite` (or, if the picker has no local path, write `SkinFile.Format(skin)` through `IStorageFile.OpenWriteAsync`). A failure shows `MsccDialog.AlertAsync` with the one-line error.
5. Export does **not** write into the skins folder unless the user picks that folder. It does not change the selected skin, `SKIN=`, or the SETTINGS list.
6. Export of a built-in writes only the three roles (the cmd-111 format). Importing that file later creates a **custom** skin through `FromRoles`. It will look very close, not a pixel-identical clone of the hand-tuned built-in. The four built-ins themselves never change.

### Import…

1. Open `OpenFilePickerAsync` with `Title="Import Skin"`, `AllowMultiple=false`, filtered to **MSCC skin** (`*.skin`). Cancel = do nothing.
2. `TryRead` / `TryParse` the file (local path, or the stream as lines, with the file stem as `fallbackName`). Unreadable = `AlertAsync` and stop. A readable file with missing or bad keys is **not** refused; keep the warnings for step 5.
3. Let `name = SkinFile.WithImportedSuffix(read.Skin.Name)`. A name that matches a built-in therefore becomes `Steel (imported)` (or Classic / Dark / Olive). Parentheses in the display name are fine; `SanitizeStem` will turn them into `_` in the file name, as it already does.
4. If `name` matches an existing custom skin (case-insensitive, `SkinManager.CustomSkins`):
   - If the chosen file is already the stored file for that name (same full path as the skins-folder file), just `SelectSkin(name)` and stop. No prompt.
   - Otherwise ask with three buttons labeled **Overwrite**, **Keep both**, and **Cancel** (see §4 for the caption helper). The message is `A skin named "<name>" already exists.`
     - **Overwrite** — keep `name`, replace the stored file and the list entry.
     - **Keep both** — `name = SkinFile.NextCopyName(name, existing custom names)`.
     - **Cancel** or the window X — stop. Nothing is written. The selection stays as it was.
5. Build `SkinDerive.FromRoles(name, RoleFace, RoleText, RoleButton, backlight)` from the parsed roles (so the stored `NAME=` is the resolved name). Write a **canonical** `.skin` file into the skins folder with `SkinFile.TrySave` (not a byte-for-byte copy of a messy source). The user's file is not moved or deleted. A write failure shows `AlertAsync` and stops.
6. `vm.AcceptCustomSkin(skin)` — adds it to the list, selects it, applies it, sets backlight, and saves `SKIN=`.
7. If there were parse warnings, then `MsccDialog.AlertAsync` with those lines (joined). The skin is already imported; the alert does not undo it.

### Delete

Custom skins only. If the selected skin is a built-in, the button is disabled and the handler is a no-op.

1. `MsccDialog.ConfirmAsync($"Delete the skin \"{name}\"? This cannot be undone.", "MSCC")`. No = stop.
2. `SkinFile.TryDelete(name)`. On failure, `AlertAsync` and stop (leave the list alone).
3. `SkinManager.RemoveCustom(name)` and drop it from `MainViewModel.CustomSkins` (`HasCustomSkins` updates). If the deleted skin was selected, `SelectSkin("Steel")` (applies Steel, leaves the backlight slider alone because Steel is a built-in, saves `SKIN=Steel`). If it was not selected, only refresh the list.
4. If the Create Skin editor is open, leave it open. Its draft is unchanged. Close still re-applies `SelectedSkinName` (Steel, if the active skin was deleted).
5. **Restore defaults** still only selects Steel and resets the hidden chrome keys. It does not delete custom files.

## 4. `MsccDialog` captions and `MainViewModel`

`MsccDialog` Yes/No/Cancel buttons are hard-coded `"Yes"` / `"No"` / `"Cancel"` today. Add one helper so Import can show the real words, for example:

`Task<Result> ChooseAsync(string message, string title, string yes, string no, string cancel)`

Overwrite = `Result.Yes` (default), Keep both = `Result.No`, Cancel / window X = `Result.Cancel`. Do not invent a second dialog type. Do not change the existing `ConfirmAsync` callers.

`MainViewModel`:

- `bool IsCustomSkinSelected` — true when the selected skin is custom. Raise it from `OnSelectedSkinNameChanged`.
- `void DeleteCustomSkin(string name)` — the list / apply / save half of Delete, called after the file has been removed.

`AcceptCustomSkin` already does what Import needs. Do not change `ClientSettingsStore` or add ini keys.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved or non-coord files are dirty. Do not pull.
- [ ] `SkinFile`: `Format`, `TryWrite`, `TryRead` / `TryParse` with warnings, `WithImportedSuffix`, `NextCopyName`, `TryDelete`. Same key=value format as cmd-111.
- [ ] `SkinManager.RemoveCustom`. Built-ins unchanged (the main window looks the same for Steel, Classic, Dark, and Olive).
- [ ] SETTINGS: Export…, Import…, Delete on a wrapping row with Create Skin… and Restore defaults. Delete disabled for built-ins. Fits 1024×600 with no horizontal scroll. No new buttons on the editor.
- [ ] Export uses the Avalonia save dialog, default name `<name>.skin`, writes the selected skin (built-in or custom). Does not add a custom skin by itself.
- [ ] Import uses the open dialog, falls back with a warning instead of refusing bad or missing keys, adds ` (imported)` on a built-in name, asks Overwrite / Keep both / Cancel on a custom-name clash, writes a canonical file into the skins folder, selects and applies the skin.
- [ ] Delete confirms, custom only; deleting the active skin selects Steel. Editor stays open if it was open.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings. No edit to `UiChromeTheme.cs` or any off-limits tree.
- [ ] One screenshot pass (SETTINGS at 1024×600, custom selected and built-in selected, Overwrite / Keep both prompt, after import). `/tmp` only, deleted afterward. Delete any test `.skin` files you made. No stray files in the repo.
- [ ] One commit: `Avalonia: skin Export, Import, and Delete`.
- [ ] Report the commit hash, files changed, and that SETTINGS still fits 1024×600.

## Stew's check (printable)

- [ ] SETTINGS shows Export…, Import…, and Delete next to Create Skin… and Restore defaults. The row wraps; there is no horizontal scroll at 1024×600.
- [ ] Export of Desert Sand (or any custom skin) opens a save dialog whose default file name is `<name>.skin`. The saved file is the same key=value format as Create Skin (NAME, TAG, FACE, TEXT, BUTTON, BACKLIGHT_PERCENT). Importing that file gets the same skin back.
- [ ] Export of Steel (or another built-in) also works. The four built-ins still look exactly as they do now. Importing the Steel export adds **Steel (imported)** as a custom skin and leaves the built-in Steel button alone.
- [ ] Import of a file with a bad or missing color does not refuse it. It uses Steel's value for that key and shows a warning. The skin is still added and selected.
- [ ] Import of a file whose name is already in the custom list asks **Overwrite**, **Keep both**, or **Cancel**. Overwrite replaces it. Keep both adds a skin named `<name> 2`. Cancel writes nothing.
- [ ] Delete is disabled when Steel, Classic, Dark, or Olive is selected.
- [ ] Delete of a custom skin asks for confirmation. Yes removes it from the list and deletes the file. No leaves it.
- [ ] Deleting the skin that is currently selected switches to Steel. After a restart, Steel is still selected and the deleted skin is gone.
- [ ] Restore defaults still picks Steel and does not delete custom skin files.
- [ ] Create Skin still works as it did after cmd-111.

## Later (not this command)

The SETTINGS audio / CAT 3-column app-end cells stay as they are on Linux (the host table that reads **mscc-init**). Do not add a device or COM-port picker here. That work is deferred to the **Windows** Avalonia port: Windows users will select audio devices and COM ports in the UI, the same way the WPF client does. Linux keeps mscc-init.
