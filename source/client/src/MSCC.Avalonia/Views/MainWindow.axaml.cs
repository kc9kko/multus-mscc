using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using MSCC.Avalonia.Skins;
using MSCC.Avalonia.ViewModels;
using MsccDialog = MSCC.Avalonia.MsccDialog;

namespace MSCC.Avalonia.Views;

public partial class MainWindow : Window
{
    private DebugLogWindow? _logWindow;
    private SpectrumWaterfallWindow? _swWindow;
    private SkinEditorWindow? _skinEditorWindow;
    private bool _closeReady;
    private bool _tabChangeGuard;

    public MainWindow()
    {
        InitializeComponent();
        if (OperatingSystem.IsMacOS())
            AddMacTitleBar();
        Closed += OnClosed;
        Closing += OnClosing;
        Opened += OnOpened;
        DataContextChanged += (_, _) => RestoreWindowPlacement();
        PositionChanged += (_, _) => SaveWindowPlacement();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ClientSizeProperty || e.Property == WindowStateProperty)
                SaveWindowPlacement();
        };
    }

    private bool _placementRestored;

    /// <summary>Drag a window-edge grip: the window manager resizes (works without WM side handles).</summary>
    private void ResizeGrip_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (WindowState != WindowState.Normal) return;
        WindowEdge edge = sender == ResizeGripWest ? WindowEdge.West
            : sender == ResizeGripSouthEast ? WindowEdge.SouthEast
            : WindowEdge.East;
        BeginResizeDrag(edge, e);
        e.Handled = true;
    }

    /// <summary>Ron 2026-11-05: put the window back where it was (only if that spot is on a screen).</summary>
    private void RestoreWindowPlacement()
    {
        if (_placementRestored || DataContext is not MainViewModel vm) return;
        _placementRestored = true;
        var (x, y, w, h, max) = vm.SavedWindowPlacement;
        if (w >= MinWidth && h >= MinHeight)
        {
            Width = w;
            Height = h;
            var pos = new PixelPoint(x, y);
            bool onScreen = Screens.All.Any(sc => sc.WorkingArea.Contains(new PixelPoint(x + 40, y + 20)));
            if (onScreen)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = pos;
            }
        }
        if (max)
            WindowState = WindowState.Maximized;
    }

    private void SaveWindowPlacement()
    {
        if (!_placementRestored || !IsVisible || DataContext is not MainViewModel vm) return;
        if (WindowState == WindowState.Minimized) return;
        bool max = WindowState == WindowState.Maximized;
        vm.RememberWindowPlacement(Position.X, Position.Y,
            (int)Math.Round(ClientSize.Width), (int)Math.Round(ClientSize.Height), max);
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        SpectrumDisplay.FrequencyClicked += OnSpectrumFrequencyClicked;
        SMeterControl.ResetRequested += OnSwrResetRequested;
        if (DataContext is MainViewModel vm && vm.AutoStart)
        {
            await Task.Delay(500);
            vm.AppendLog($"Auto: Connect on start (Host {vm.Host})");
            if (vm.ConnectCommand.CanExecute(null))
                await vm.ConnectCommand.ExecuteAsync(null);
        }
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closeReady) return;
        e.Cancel = true;
        if (DataContext is MainViewModel vm)
            vm.KickOwnedServerStop();
        try
        {
            if (DataContext is MainViewModel vm2)
                await vm2.PrepareForCloseAsync();
        }
        catch { /* ignore */ }
        _closeReady = true;
        Dispatcher.UIThread.Post(() => Close());
    }

    private async void MainTabs_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_tabChangeGuard) return;
        if (DataContext is not MainViewModel vm) return;
        var added = e.AddedItems.Count > 0 ? e.AddedItems[0] as TabItem : null;
        var removed = e.RemovedItems.Count > 0 ? e.RemovedItems[0] as TabItem : null;
        if (removed == QrpCalTab)
            vm.ForceStopPowerCal("leave tab");
        if (added == FreqCalTab)
        {
            await vm.EnterFreqCalTab();
            return;
        }
        if (removed == FreqCalTab && !await TryLeaveFreqCalTabAsync(vm, added))
            return;
        if (added == QrpCalTab)
            await vm.PreparePowerCalTab();
        else if (added == AmpCalTab)
            await vm.PrepareAmpCalTab();
    }

    /// <summary>Existing Freq Cal leave guards. False when the tab change was cancelled.</summary>
    private async Task<bool> TryLeaveFreqCalTabAsync(MainViewModel vm, TabItem? added)
    {
        if (vm.FreqCalManualMode)
        {
            _tabChangeGuard = true;
            Dispatcher.UIThread.Post(() =>
            {
                MainTabs.SelectedItem = FreqCalTab;
                _tabChangeGuard = false;
            });
            await MsccDialog.AlertAsync("EXIT MANUAL CALIBRATION FIRST.");
            return false;
        }
        if (vm.FreqCalInProgress &&
            (added == QrpCalTab || added == AmpCalTab || added == TxIqTab))
        {
            _tabChangeGuard = true;
            Dispatcher.UIThread.Post(() =>
            {
                MainTabs.SelectedItem = FreqCalTab;
                _tabChangeGuard = false;
            });
            await MsccDialog.AlertAsync("FREQUENCY CALIBRATION IN PROGRESS.");
            return false;
        }
        if (vm.FreqCalInProgress)
        {
            vm.DeferFreqCalRestore();
            return false;
        }
        await vm.LeaveFreqCalTab();
        return true;
    }

    /// <summary>Avalonia int bindings often only commit on pointer-up; send 0xA2 while dragging.</summary>
    private void PowerCalSlider_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.ApplyPowerCalSliderLive(e.NewValue);
    }

    private void AmpCalSlider_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.ApplyAmpCalSliderLive(e.NewValue);
    }

    private void HostPick_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        if (e.AddedItems.Count == 0) return;
        if (e.AddedItems[0] is string s && !string.IsNullOrWhiteSpace(s))
            vm.Host = s;
    }

    /// <summary>Red RESET on the meter after an SWR fault: HTTP reset of the WiFi meter (WPF port).</summary>
    private async void OnSwrResetRequested(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
            await vm.ResetSwrFaultAsync();
    }

    private void OnSpectrumFrequencyClicked(object? sender, long frequencyHz)
    {
        if (DataContext is MainViewModel vm)
            _ = vm.TuneFromSpectrumAsync(frequencyHz);
    }

    private void VfoAPanel_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            _ = vm.SelectVfoAsync(useVfoA: true);
    }

    private void VfoBPanel_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            _ = vm.SelectVfoAsync(useVfoA: false);
    }

    /// <summary>Wheel over VFO A panel (not on digits) uses left-rail Step.</summary>
    private void VfoAPanel_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (e.Handled) return;
        if (DataContext is not MainViewModel vm)
            return;

        int direction = WheelDirection(e);
        if (direction == 0)
            return;

        _ = vm.NudgeFrequencyByDigitAsync(direction, GetLeftRailStepHz(vm), quantize: false, vfoA: true);
        e.Handled = true;
    }

    private void VfoBPanel_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (e.Handled) return;
        if (DataContext is not MainViewModel vm)
            return;

        int direction = WheelDirection(e);
        if (direction == 0)
            return;

        _ = vm.NudgeFrequencyByDigitAsync(direction, GetLeftRailStepHz(vm), quantize: false, vfoA: false);
        e.Handled = true;
    }

    private static long GetLeftRailStepHz(MainViewModel vm)
    {
        // Mirror ViewModel StepChoices default when only label is public
        return vm.GetCurrentStepHz();
    }

    /// <summary>
    /// Wheel over the MAIN tab (spectrum and waterfall) tunes the active VFO
    /// by the current Step, quantized. VFO-face handlers set Handled first.
    /// </summary>
    private void MainTab_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (e.Handled) return;
        if (DataContext is not MainViewModel vm) return;

        int direction = WheelDirection(e);
        if (direction == 0) return;

        _ = vm.NudgeFrequencyByDigitAsync(
            direction,
            vm.GetCurrentStepHz(),
            quantize: true,
            vfoA: vm.UseVfoA);
        e.Handled = true;
    }

    private void VfoAFreqText_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        HandleDigitWheel(sender, e, vfoA: true);
    }

    private void VfoBFreqText_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        HandleDigitWheel(sender, e, vfoA: false);
    }

    private void HandleDigitWheel(object? sender, PointerWheelEventArgs e, bool vfoA)
    {
        if (sender is not TextBlock freqTb || DataContext is not MainViewModel vm)
            return;

        int direction = WheelDirection(e);
        if (direction == 0)
            return;

        Point pos = e.GetPosition(freqTb);
        if (!TryGetDigitStepHz(freqTb, pos, out long stepHz))
        {
            // Not over a digit — VFO A uses left-rail Step; VFO B no-op
            if (vfoA)
                _ = vm.NudgeFrequencyAsync(direction);
            e.Handled = true;
            return;
        }

        _ = vm.NudgeFrequencyByDigitAsync(direction, stepHz, quantize: true, vfoA: vfoA);
        e.Handled = true;
    }

    private static int WheelDirection(PointerWheelEventArgs e)
    {
        if (e.Delta.Y > 0) return 1;
        if (e.Delta.Y < 0) return -1;
        return 0;
    }

    /// <summary>
    /// One notch = SmallChange (or 1). Same as WPF Slider_PreviewMouseWheel.
    /// Tab sliders still use this. Left and right rail sliders use SliderWheel.OneStepPerNotch.
    /// Handled so the notch does not scroll or reach the VFO.
    /// </summary>
    private void Slider_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (sender is not Slider slider)
            return;
        int direction = WheelDirection(e);
        if (direction == 0)
            return;
        double step = slider.SmallChange > 0 ? slider.SmallChange : 1.0;
        slider.Value = Math.Max(slider.Minimum, Math.Min(slider.Maximum, slider.Value + direction * step));
        e.Handled = true;
    }

    /// <summary>
    /// Digit hit-test: step = 10^(digits to the right of the hovered digit), then × 10^Tag.
    /// Big digits (Tag 3) are "14.074"; the 1 kHz place steps 1000 Hz and the MHz place steps 1 000 000 Hz.
    /// Hz digits (Tag 0) step 100 / 10 / 1 Hz. Over '.' the digit to the left is used.
    /// </summary>
    private static bool TryGetDigitStepHz(TextBlock freqTb, Point pos, out long stepHz)
    {
        stepHz = 0;
        string freqPart = freqTb.Text ?? "";
        if (string.IsNullOrWhiteSpace(freqPart))
            return false;

        double w = freqTb.Bounds.Width;
        double h = freqTb.Bounds.Height;
        if (w < 2 || h < 2)
            return false;
        if (pos.X < 0 || pos.X > w || pos.Y < -2 || pos.Y > h + 2)
            return false;

        var typeface = new Typeface(
            freqTb.FontFamily,
            freqTb.FontStyle,
            freqTb.FontWeight,
            freqTb.FontStretch);

        double fontSize = freqTb.FontSize > 0 ? freqTb.FontSize : 14;

        // Measure full string and prefixes for hit testing
        double fullWidth = MeasureTextWidth(freqPart, typeface, fontSize);
        if (fullWidth < 1)
            return false;

        // Centered text: map X into text bounds
        double textLeft = Math.Max(0, (w - fullWidth) / 2.0);
        double xInText = pos.X - textLeft;
        if (xInText < 0 || xInText > fullWidth)
            return false;

        int charIdx = 0;
        for (int i = 0; i < freqPart.Length; i++)
        {
            string prefix = freqPart.Substring(0, i + 1);
            double preW = MeasureTextWidth(prefix, typeface, fontSize);
            if (xInText < preW)
            {
                charIdx = i;
                break;
            }
            charIdx = i;
        }

        if (charIdx < 0 || charIdx >= freqPart.Length)
            return false;

        char c = freqPart[charIdx];
        if (!char.IsDigit(c))
        {
            // Over '.' — use digit immediately to the left
            int leftDigitIdx = -1;
            for (int j = charIdx - 1; j >= 0; j--)
            {
                if (char.IsDigit(freqPart[j]))
                {
                    leftDigitIdx = j;
                    break;
                }
            }
            if (leftDigitIdx < 0)
                return false;
            charIdx = leftDigitIdx;
        }

        int digitsToRight = 0;
        for (int j = charIdx + 1; j < freqPart.Length; j++)
        {
            if (char.IsDigit(freqPart[j]))
                digitsToRight++;
        }

        stepHz = 1;
        for (int k = 0; k < digitsToRight; k++)
        {
            if (stepHz > long.MaxValue / 10)
                break;
            stepHz *= 10;
        }

        // Big digits are the MHz.kHz group (Tag 3). Hz digits are Tag 0.
        int offset = int.TryParse(freqTb.Tag?.ToString(), out int tagOffset) ? tagOffset : 0;
        for (int k = 0; k < offset; k++)
        {
            if (stepHz > long.MaxValue / 10)
                break;
            stepHz *= 10;
        }

        return stepHz > 0;
    }

    private static double MeasureTextWidth(string text, Typeface typeface, double fontSize)
    {
        var ft = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            Brushes.White);
        return ft.Width;
    }

    /// <summary>Double-click VFO cycles tune step (same as left Step button).</summary>
    private void VfoAPanel_OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.CycleStepCommand.CanExecute(null))
            vm.CycleStepCommand.Execute(null);
        e.Handled = true;
    }

    private MacInitWindow? _macInitWindow;
    private MacStatusWindow? _macStatusWindow;

    /// <summary>macOS menu commands. The items live in the MSCC-AV app menu (App.BuildMacAppMenu):
    /// Avalonia did not show a menu attached to this window in the menu bar.</summary>
    internal void ShowMacDebugLog() => LogButton_OnClick(null, new RoutedEventArgs());

    /// <summary>
    /// macOS only: draw into the title bar and put Init MSCC, Status &amp; Log and Config Folder buttons
    /// on its right. The window's own layout moves down one row; Windows and Linux keep their title bar.
    /// </summary>
    private void AddMacTitleBar()
    {
        const double barHeight = 32;
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = barHeight;

        var body = Content as Control;
        Content = null;

        Button B(string text, string tip, Action action)
        {
            var b = new Button
            {
                Content = text,
                Height = 22,
                FontSize = 11,
                Padding = new Thickness(10, 0),
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
                VerticalContentAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
            };
            b.Classes.Add("mscc-bar");
            b.Classes.Add("mscc-nobar");
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => action();
            return b;
        }

        var buttons = new StackPanel
        {
            Orientation = global::Avalonia.Layout.Orientation.Horizontal,
            Spacing = 6,
            Margin = new Thickness(0, 0, 10, 0),
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
        };
        buttons.Children.Add(B("Init MSCC", "Radio, CAT port and audio devices for the servers (~/.local/mscc)", ShowMacInit));
        buttons.Children.Add(B("Status & Log", "PortAudio library, the three servers and their log lines", ShowMacStatus));
        buttons.Children.Add(B("Config Folder", "Open ~/.local/mscc in Finder",
            () => Services.MacHostConfig.OpenInFinder(Services.MacHostConfig.ConfigDir)));

        // The title text does not take clicks, so dragging it still moves the window.
        var title = new TextBlock
        {
            FontWeight = FontWeight.Bold,
            FontSize = 13,
            IsHitTestVisible = false,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
        };
        title.Bind(TextBlock.TextProperty, this.GetObservable(TitleProperty));

        var bar = new Grid { Height = barHeight };   // no Background: empty parts of the bar stay draggable
        bar.Children.Add(title);
        bar.Children.Add(buttons);

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        Grid.SetRow(bar, 0);
        root.Children.Add(bar);
        if (body != null)
        {
            Grid.SetRow(body, 1);
            root.Children.Add(body);
        }
        Content = root;
    }

    internal void ShowMacInit()
    {
        if (_macInitWindow != null) { _macInitWindow.Activate(); return; }
        _macInitWindow = new MacInitWindow(DataContext as MainViewModel);
        _macInitWindow.Closed += (_, _) => _macInitWindow = null;
        try { _macInitWindow.Show(this); } catch { _macInitWindow.Show(); }
    }

    internal void ShowMacStatus()
    {
        if (_macStatusWindow != null) { _macStatusWindow.Activate(); return; }
        _macStatusWindow = new MacStatusWindow(DataContext as MainViewModel);
        _macStatusWindow.Closed += (_, _) => _macStatusWindow = null;
        try { _macStatusWindow.Show(this); } catch { _macStatusWindow.Show(); }
    }

    /// <summary>Open debug log popup (single instance), like WPF DebugLogWindow.</summary>
    private void LogButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_logWindow != null)
        {
            _logWindow.Activate();
            LogButton.Classes.Set("mscc-selected", true);
            return;
        }

        _logWindow = new DebugLogWindow
        {
            DataContext = DataContext,
        };
        LogButton.Classes.Set("mscc-selected", true);
        _logWindow.Closed += (_, _) =>
        {
            _logWindow = null;
            LogButton.Classes.Set("mscc-selected", false);
        };

        try { _logWindow.Show(this); }
        catch { _logWindow.Show(); }
    }

    /// <summary>Open spectrum / waterfall (S/W) controls — single instance.</summary>
    private void SwButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_swWindow != null)
        {
            _swWindow.Activate();
            SwButton.Classes.Set("mscc-selected", true);
            return;
        }

        _swWindow = new SpectrumWaterfallWindow(DataContext as MainViewModel);
        SwButton.Classes.Set("mscc-selected", true);
        _swWindow.Closed += (_, _) =>
        {
            _swWindow = null;
            SwButton.Classes.Set("mscc-selected", false);
        };

        try { _swWindow.Show(this); }
        catch { _swWindow.Show(); }
    }

    /// <summary>Create Skin editor — single instance, same pattern as S/W.</summary>
    private void CreateSkinButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_skinEditorWindow != null)
        {
            _skinEditorWindow.Activate();
            return;
        }
        if (DataContext is not MainViewModel vm)
            return;

        _skinEditorWindow = new SkinEditorWindow(vm);
        _skinEditorWindow.Closed += (_, _) => _skinEditorWindow = null;
        try { _skinEditorWindow.Show(this); }
        catch { _skinEditorWindow.Show(); }
    }

    private void CustomSkin_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string name)
            return;
        if (DataContext is MainViewModel vm && vm.SelectSkinCommand.CanExecute(name))
            vm.SelectSkinCommand.Execute(name);
    }

    private async void SaveSkinSpectrumButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        var skin = SkinManager.Get(vm.SelectedSkinName);
        if (skin.IsCustom && !SkinFile.IsBuiltInName(skin.Name))
        {
            var stamped = SkinManager.StampLiveSpectrum(skin);
            if (!SkinFile.TrySave(stamped, out string? error))
            {
                await MsccDialog.AlertAsync(string.IsNullOrEmpty(error) ? "Could not save the skin." : error);
                return;
            }
            vm.AcceptCustomSkin(stamped);
            vm.StatusText = "Saved spectrum colors to skin " + stamped.Name + ".";
            return;
        }

        bool saveAs = await MsccDialog.ConfirmAsync(
            "Built-in skins can't be changed. Save as a new skin?",
            "MSCC");
        if (!saveAs)
            return;

        string? entered = await MsccDialog.PromptAsync("Name for the new skin.", "MSCC");
        if (entered == null)
            return;
        string name = TrimSkinName(entered);
        if (name.Length == 0 || SkinFile.SanitizeStem(name) == null)
        {
            await MsccDialog.AlertAsync("Pick a name.");
            return;
        }
        if (SkinFile.IsBuiltInName(name))
        {
            await MsccDialog.AlertAsync($"\"{SkinFile.BuiltInCanonical(name)}\" is a built-in name. Pick another.");
            return;
        }

        var existing = new List<string>();
        foreach (var custom in SkinManager.CustomSkins)
            existing.Add(custom.Name);
        foreach (string used in existing)
        {
            if (!string.Equals(used, name, StringComparison.OrdinalIgnoreCase))
                continue;
            string copy = SkinFile.NextCopyName(name, existing);
            bool useCopy = await MsccDialog.ConfirmAsync(
                "A skin named \"" + name + "\" already exists. Save as \"" + copy + "\"?",
                "MSCC");
            if (!useCopy)
                return;
            name = copy;
            break;
        }

        int backlight = vm.BacklightPercent;
        var created = SkinManager.StampLiveSpectrum(
            SkinDerive.FromRoles(name, skin.RoleFace, skin.RoleText, skin.RoleButton, backlight));
        if (!SkinFile.TrySave(created, out string? writeError))
        {
            await MsccDialog.AlertAsync(string.IsNullOrEmpty(writeError) ? "Could not save the skin." : writeError);
            return;
        }
        vm.AcceptCustomSkin(created);
        vm.StatusText = "Saved spectrum colors to skin " + created.Name + ".";
    }

    private static string TrimSkinName(string? name)
    {
        string n = (name ?? "").Replace("\r", "").Replace("\n", "").Trim();
        if (n.Length > 32)
            n = n[..32].Trim();
        return n;
    }

    private async void ExportSkinButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        var top = TopLevel.GetTopLevel(this);
        if (top == null)
            return;
        var skin = SkinManager.Get(vm.SelectedSkinName);
        int backlight = skin.IsCustom ? skin.BacklightPercent ?? 100 : vm.BacklightPercent;
        var export = SkinDerive.FromRoles(skin.Name, skin.RoleFace, skin.RoleText, skin.RoleButton, backlight);
        if (skin.HasSpectrumKeys)
            export = export.WithSpectrumColors(
                skin.SpectrumBackground,
                skin.SpectrumBackgroundRgb,
                skin.SpectrumFill,
                skin.SpectrumLine,
                skin.WfPalette);
        string suggested = (SkinFile.SanitizeStem(skin.Name) ?? "skin") + ".skin";
        IStorageFile? file;
        try
        {
            file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export Skin",
                SuggestedFileName = suggested,
                DefaultExtension = "skin",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("MSCC skin") { Patterns = new[] { "*.skin" } },
                },
            });
        }
        catch (Exception ex)
        {
            await MsccDialog.AlertAsync(Flat(ex.Message));
            return;
        }
        if (file == null)
            return;
        string? path = file.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
        {
            if (!SkinFile.TryWrite(path, export, out string? error))
                await MsccDialog.AlertAsync(string.IsNullOrEmpty(error) ? "Could not save the skin." : error);
            return;
        }
        try
        {
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteAsync(SkinFile.Format(export));
        }
        catch (Exception ex)
        {
            await MsccDialog.AlertAsync(Flat(ex.Message));
        }
    }

    private async void ImportSkinButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        var top = TopLevel.GetTopLevel(this);
        if (top == null)
            return;
        IReadOnlyList<IStorageFile> files;
        try
        {
            files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Import Skin",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("MSCC skin") { Patterns = new[] { "*.skin" } },
                },
            });
        }
        catch (Exception ex)
        {
            await MsccDialog.AlertAsync(Flat(ex.Message, "Could not read the skin file."));
            return;
        }
        if (files == null || files.Count == 0)
            return;
        await ImportPickedAsync(vm, files[0]);
    }

    private async void DeleteSkinButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || !vm.IsCustomSkinSelected)
            return;
        string name = vm.SelectedSkinName;
        bool yes = await MsccDialog.ConfirmAsync("Delete the skin \"" + name + "\"? This cannot be undone.", "MSCC");
        if (!yes)
            return;
        if (!SkinFile.TryDelete(name, out string? error))
        {
            await MsccDialog.AlertAsync(string.IsNullOrEmpty(error) ? "Could not delete the skin." : error);
            return;
        }
        vm.DeleteCustomSkin(name);
    }

    private async Task ImportPickedAsync(MainViewModel vm, IStorageFile file)
    {
        string? path = file.TryGetLocalPath();
        SkinFileRead? read;
        string? error;
        if (!string.IsNullOrEmpty(path))
            read = SkinFile.TryRead(path, out error);
        else
        {
            try
            {
                await using var stream = await file.OpenReadAsync();
                using var reader = new StreamReader(stream);
                var lines = new List<string>();
                while (await reader.ReadLineAsync() is string line)
                    lines.Add(line);
                string stem = Path.GetFileNameWithoutExtension(file.Name);
                read = SkinFile.TryParse(lines, stem, out error);
            }
            catch (Exception ex)
            {
                read = null;
                error = Flat(ex.Message, "Could not read the skin file.");
            }
        }
        if (read == null)
        {
            await MsccDialog.AlertAsync(string.IsNullOrEmpty(error) ? "Could not read the skin file." : error);
            return;
        }
        await FinishImportAsync(vm, read, path);
    }

    private async Task FinishImportAsync(MainViewModel vm, SkinFileRead read, string? sourcePath)
    {
        string name = SkinFile.WithImportedSuffix(read.Skin.Name);
        bool clash = false;
        foreach (var skin in SkinManager.CustomSkins)
        {
            if (string.Equals(skin.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                clash = true;
                break;
            }
        }
        if (clash)
        {
            string? stored = SkinFile.FindFile(name);
            if (!string.IsNullOrEmpty(sourcePath) && stored != null && SamePath(stored, sourcePath))
            {
                if (vm.SelectSkinCommand.CanExecute(name))
                    vm.SelectSkinCommand.Execute(name);
                return;
            }
            var choice = await MsccDialog.ChooseAsync(
                "A skin named \"" + name + "\" already exists.",
                "MSCC",
                "Overwrite",
                "Keep both",
                "Cancel");
            if (choice != MsccDialog.Result.Yes && choice != MsccDialog.Result.No)
                return;
            if (choice == MsccDialog.Result.No)
            {
                var names = new List<string>();
                foreach (var skin in SkinManager.CustomSkins)
                    names.Add(skin.Name);
                name = SkinFile.NextCopyName(name, names);
            }
        }

        var imported = SkinDerive.FromRoles(
            name,
            read.Skin.RoleFace,
            read.Skin.RoleText,
            read.Skin.RoleButton,
            read.Skin.BacklightPercent ?? 100);
        if (read.Skin.HasSpectrumKeys)
            imported = imported.WithSpectrumColors(
                read.Skin.SpectrumBackground,
                read.Skin.SpectrumBackgroundRgb,
                read.Skin.SpectrumFill,
                read.Skin.SpectrumLine,
                read.Skin.WfPalette);
        if (!SkinFile.TrySave(imported, out string? writeError))
        {
            await MsccDialog.AlertAsync(string.IsNullOrEmpty(writeError) ? "Could not save the skin." : writeError);
            return;
        }
        vm.AcceptCustomSkin(imported);
        if (read.Warnings.Count > 0)
            await MsccDialog.AlertAsync(string.Join("\n", read.Warnings));
    }

    private static bool SamePath(string a, string b)
    {
        try
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string Flat(string? message, string fallback = "Could not save the skin.")
    {
        string line = (message ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return line.Length == 0 ? fallback : line;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        SpectrumDisplay.FrequencyClicked -= OnSpectrumFrequencyClicked;
        if (_logWindow != null)
        {
            try { _logWindow.Close(); } catch { /* ignore */ }
            _logWindow = null;
            LogButton.Classes.Set("mscc-selected", false);
        }

        if (_swWindow != null)
        {
            try { _swWindow.Close(); } catch { /* ignore */ }
            _swWindow = null;
            SwButton.Classes.Set("mscc-selected", false);
        }

        if (_skinEditorWindow != null)
        {
            try { _skinEditorWindow.Close(); } catch { /* ignore */ }
            _skinEditorWindow = null;
        }

        if (DataContext is MainViewModel vm)
            vm.Dispose();
    }
}
