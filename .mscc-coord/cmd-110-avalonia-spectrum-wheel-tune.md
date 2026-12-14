# cmd-110 — Avalonia: mouse wheel over the spectrum/waterfall tunes by Step

> **STOP — read first.** Build commits only. **No push, no installer, no GitHub Release, no version bump** (Avalonia stays **1.7.08**). Avalonia only: `Avalonia/src/MSCC.Avalonia`. **Read the WPF tree for reference only — do not edit it.** **Do not touch** `rpi/`, `Solidus/`, `installers/rpi/`, **`Controls/UiChromeTheme.cs`**, or `mscc-ui/Avalonia-Migration`. No new radio protocol commands. Do not change click-to-tune, VFO-face wheel, slider wheels, skins, or backlight. Do not commit bin/obj/publish/.deb/VS files, screenshots, or `.mscc-coord/status/ubuntu-stew.md`. Do not pull, merge or rebase. Stew pushes. Ask Stew before any destructive git step.
>
> **Time box.** One implementation pass, then one short check: wheel over the spectrum and over the waterfall, both directions, with two different Step values, and confirm click-to-tune and the VFO-face wheel still work. No test windows, no scratch files in the repo. Screenshots, if any, go in `/tmp` and are deleted afterward.

Follows cmd-109 (Build `4192c0ad`). Stew: WPF changes frequency by the current Step when the wheel is over the spectrum/waterfall; Avalonia does not. Diagnosis: this was never ported. It is not a swallowed event and not a regression of cmd-103/104/106. Line numbers are from `4192c0ad`.

## Diagnosis (do not re-investigate)

WPF (`5a5cc34c`, `MainWindow.xaml` ~893, `MainWindow.xaml.cs` `MainTab_PreviewMouseWheel` ~1024): wheel over the MAIN tab Grid, if not over a Slider/Button/TextBox/CheckBox/ListBox, calls `GetCurrentStepHz()`, tunes the **active** VFO, **quantizes** (`base = current − current % step`, then `± step`), wheel up = higher frequency, `e.Handled = true`.

Avalonia at `4192c0ad`: `SpectrumDisplayControl` only has `PointerPressed` (click-to-tune). The MAIN tab Grid (`MainWindow.axaml` ~465) has no `PointerWheelChanged`. `GetCurrentStepHz()` (~2498) and `NudgeFrequencyByDigitAsync` (~2504) already exist. VFO-face wheel already uses them. There is no `ScrollViewer` on MAIN eating the event.

## Fix (definite)

**Files only:**

| File | Change |
|---|---|
| `Views/MainWindow.axaml` | On the MAIN tab's root `Grid` (`<Grid RowDefinitions="Auto,*">` at ~465), add `PointerWheelChanged="MainTab_OnPointerWheelChanged"`. |
| `Views/MainWindow.axaml.cs` | Add the handler below, next to the VFO wheel helpers (~213). |

```
private void MainTab_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
{
    if (e.Handled) return;
    if (DataContext is not MainViewModel vm) return;

    int direction = WheelDirection(e);   // already: Delta.Y > 0 → +1, < 0 → −1
    if (direction == 0) return;

    _ = vm.NudgeFrequencyByDigitAsync(
        direction,
        vm.GetCurrentStepHz(),
        quantize: true,
        vfoA: vm.UseVfoA);
    e.Handled = true;
}
```

That matches WPF: active VFO, quantized, wheel up = higher, Step from `GetCurrentStepHz()`. Do not add a new VM method. Do not add an "over a control" skip — MAIN's grid has no sliders or buttons (meters sit above the tabs). Do not add a TX guard; if `NudgeFrequencyByDigitAsync` already refuses or no-ops while transmitting, keep that. Do not change `SpectrumDisplayControl`, `GetCurrentStepHz`, or any existing wheel handler.

Confirm after the change: click-to-tune still fires (`FrequencyClicked` / `OnSpectrumFrequencyClicked`); wheel on a VFO face still uses the digit or panel handlers (those set `Handled` first, so they never reach this); slider wheels (`Slider_OnPointerWheelChanged` / `SliderWheel`) are unchanged and are not in the MAIN grid.

## Checklist (Build)

- [ ] `git fetch` + `git status -sb`; report if origin moved. Do not pull.
- [ ] MAIN Grid has the handler; wheel over spectrum and over waterfall moves the active VFO by the current Step, quantized; wheel up goes higher.
- [ ] Click-to-tune, VFO-face wheel, and slider wheels still work. No new protocol, no skin/backlight/layout change.
- [ ] `dotnet build -c Release --no-incremental`: 0 errors, no new warnings.
- [ ] One commit: `Avalonia: mouse wheel over the spectrum tunes by Step`.
- [ ] Report the commit hash and files changed.

## Stew's check (printable)

- [ ] With the pointer on the spectrum or the waterfall, the wheel changes frequency by the Step I have set (try two Step values).
- [ ] Rolling the wheel up raises the frequency; down lowers it. The digits below the Step go to 0, same as WPF.
- [ ] It tunes the VFO that is active (A or B).
- [ ] Clicking the spectrum still tunes. The wheel on a VFO face still works. The sliders still move one step per notch.
