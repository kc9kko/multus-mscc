using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfColor = System.Windows.Media.Color;

namespace MSCC.Wpf.Controls;

/// <summary>
/// UI chrome appearance (background / panel / button). Used on Settings tab
/// (moved from S/W Spectrum/Waterfall window).
/// </summary>
public partial class UiAppearancePanel : UserControl
{
    public UiAppearancePanel()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Restore lists without re-saving on load
        if (UiBackgroundList != null)
        {
            UiBackgroundList.SelectionChanged -= OnUiBackgroundSelectionChanged;
            SelectItemByContent(UiBackgroundList, SpectrumWaterfallSettings.UiBackground);
            UiBackgroundList.SelectionChanged += OnUiBackgroundSelectionChanged;
        }
        if (UiPanelList != null)
        {
            UiPanelList.SelectionChanged -= OnUiPanelSelectionChanged;
            SelectItemByContent(UiPanelList, SpectrumWaterfallSettings.UiPanel);
            UiPanelList.SelectionChanged += OnUiPanelSelectionChanged;
        }
        if (UiButtonList != null)
        {
            UiButtonList.SelectionChanged -= OnUiButtonSelectionChanged;
            SelectItemByContent(UiButtonList, SpectrumWaterfallSettings.UiButton);
            UiButtonList.SelectionChanged += OnUiButtonSelectionChanged;
        }
        if (UiAccentList != null)
        {
            UiAccentList.SelectionChanged -= OnUiAccentSelectionChanged;
            SelectItemByContent(UiAccentList, SpectrumWaterfallSettings.UiAccent);
            UiAccentList.SelectionChanged += OnUiAccentSelectionChanged;
        }

        UpdateUiChromeRgbLabels();
        UpdatePanelListEnabledState();
        Skins.SkinManager.SkinChanged -= RebuildSkinButtons;
        Skins.SkinManager.SkinChanged += RebuildSkinButtons;
        RebuildSkinButtons();
    }

    private void SelectItemByContent(ListBox? list, string content)
    {
        if (list == null) return;
        foreach (ListBoxItem item in list.Items.OfType<ListBoxItem>())
        {
            if (string.Equals(item.Content?.ToString(), content, StringComparison.OrdinalIgnoreCase))
            {
                list.SelectedItem = item;
                break;
            }
        }
    }

    private void OnUiBackgroundSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ListBox lb || lb.SelectedItem is not ListBoxItem item)
            return;
        string name = item.Content?.ToString() ?? "BLACK";
        ApplyUiBackgroundChoice(name, reopenCustom: false);
    }

    private void OnUiBackgroundListPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsClickOnListItemContent(e, "CUSTOM")) return;
        if (!UiChromeTheme.IsCustom(SpectrumWaterfallSettings.UiBackground)) return;
        ApplyUiBackgroundChoice("CUSTOM", reopenCustom: true);
        e.Handled = true;
    }

    private void ApplyUiBackgroundChoice(string name, bool reopenCustom)
    {
        string previous = SpectrumWaterfallSettings.UiBackground;

        if (UiChromeTheme.IsCustom(name))
        {
            WpfColor start = UiChromeTheme.ResolveBackground();
            if (!TryPickColor(start, c =>
                {
                    SpectrumWaterfallSettings.UiBackground = "CUSTOM";
                    SpectrumWaterfallSettings.UiBackgroundRgb = UiChromeTheme.ToHex(c);
                    SpectrumWaterfallSettings.UiPanel = "AUTO";
                }, out WpfColor picked))
            {
                if (UiBackgroundList != null && !reopenCustom)
                {
                    UiBackgroundList.SelectionChanged -= OnUiBackgroundSelectionChanged;
                    SelectItemByContent(UiBackgroundList, previous);
                    UiBackgroundList.SelectionChanged += OnUiBackgroundSelectionChanged;
                }
                return;
            }

            SpectrumWaterfallSettings.UiBackground = "CUSTOM";
            SpectrumWaterfallSettings.UiBackgroundRgb = UiChromeTheme.ToHex(picked);
            SpectrumWaterfallSettings.UiPanel = "AUTO";
            if (UiPanelList != null)
            {
                UiPanelList.SelectionChanged -= OnUiPanelSelectionChanged;
                SelectItemByContent(UiPanelList, "AUTO");
                UiPanelList.SelectionChanged += OnUiPanelSelectionChanged;
            }
        }
        else
        {
            SpectrumWaterfallSettings.UiBackground = name;
        }

        SpectrumWaterfallSettings.Save();
        UiChromeTheme.ApplyToMainWindow();
        UpdatePanelListEnabledState();
        UpdateUiChromeRgbLabels();
    }

    private void OnUiButtonSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ListBox lb || lb.SelectedItem is not ListBoxItem item)
            return;
        string name = item.Content?.ToString() ?? "YELLOW";
        ApplyUiButtonChoice(name, reopenCustom: false);
    }

    private void OnUiButtonListPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsClickOnListItemContent(e, "CUSTOM")) return;
        if (!UiChromeTheme.IsCustom(SpectrumWaterfallSettings.UiButton)) return;
        ApplyUiButtonChoice("CUSTOM", reopenCustom: true);
        e.Handled = true;
    }

    private void ApplyUiButtonChoice(string name, bool reopenCustom)
    {
        string previous = SpectrumWaterfallSettings.UiButton;

        if (UiChromeTheme.IsCustom(name))
        {
            WpfColor start = UiChromeTheme.ResolveButtonFace();
            if (!TryPickColor(start, c =>
                {
                    SpectrumWaterfallSettings.UiButton = "CUSTOM";
                    SpectrumWaterfallSettings.UiButtonRgb = UiChromeTheme.ToHex(c);
                }, out WpfColor picked))
            {
                if (UiButtonList != null && !reopenCustom)
                {
                    UiButtonList.SelectionChanged -= OnUiButtonSelectionChanged;
                    SelectItemByContent(UiButtonList, previous);
                    UiButtonList.SelectionChanged += OnUiButtonSelectionChanged;
                }
                return;
            }

            SpectrumWaterfallSettings.UiButton = "CUSTOM";
            SpectrumWaterfallSettings.UiButtonRgb = UiChromeTheme.ToHex(picked);
        }
        else
        {
            SpectrumWaterfallSettings.UiButton = name;
        }

        SpectrumWaterfallSettings.Save();
        UiChromeTheme.ApplyToMainWindow();
        UpdateUiChromeRgbLabels();
    }

    private void OnUiAccentSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ListBox lb || lb.SelectedItem is not ListBoxItem item)
            return;
        string name = item.Content?.ToString() ?? "AUTO";
        ApplyUiAccentChoice(name, reopenCustom: false);
    }

    private void OnUiAccentListPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsClickOnListItemContent(e, "CUSTOM")) return;
        if (!UiChromeTheme.IsCustom(SpectrumWaterfallSettings.UiAccent)) return;
        ApplyUiAccentChoice("CUSTOM", reopenCustom: true);
        e.Handled = true;
    }

    private void ApplyUiAccentChoice(string name, bool reopenCustom)
    {
        string previous = SpectrumWaterfallSettings.UiAccent;

        if (UiChromeTheme.IsCustom(name))
        {
            WpfColor bg = UiChromeTheme.ResolveBackground();
            WpfColor start = UiChromeTheme.ResolveAccent(bg);
            if (!TryPickColor(start, c =>
                {
                    SpectrumWaterfallSettings.UiAccent = "CUSTOM";
                    SpectrumWaterfallSettings.UiAccentRgb = UiChromeTheme.ToHex(c);
                }, out WpfColor picked))
            {
                if (UiAccentList != null && !reopenCustom)
                {
                    UiAccentList.SelectionChanged -= OnUiAccentSelectionChanged;
                    SelectItemByContent(UiAccentList, previous);
                    UiAccentList.SelectionChanged += OnUiAccentSelectionChanged;
                }
                return;
            }

            SpectrumWaterfallSettings.UiAccent = "CUSTOM";
            SpectrumWaterfallSettings.UiAccentRgb = UiChromeTheme.ToHex(picked);
        }
        else
        {
            SpectrumWaterfallSettings.UiAccent = name;
        }

        SpectrumWaterfallSettings.Save();
        UiChromeTheme.ApplyToMainWindow();
        UpdateUiChromeRgbLabels();
    }

    private void OnUiPanelSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UiChromeTheme.IsCustom(SpectrumWaterfallSettings.UiBackground))
            return;
        if (sender is not ListBox lb || lb.SelectedItem is not ListBoxItem item)
            return;
        string name = item.Content?.ToString() ?? "AUTO";
        SpectrumWaterfallSettings.UiPanel = name;
        SpectrumWaterfallSettings.Save();
        UiChromeTheme.ApplyToMainWindow();
        UpdateUiChromeRgbLabels();
    }

    private void OnUiChromeResetClick(object sender, RoutedEventArgs e)
    {
        SpectrumWaterfallSettings.UiBackground = "BLACK";
        SpectrumWaterfallSettings.UiBackgroundRgb = "#1C1C1C";
        SpectrumWaterfallSettings.UiPanel = "AUTO";
        SpectrumWaterfallSettings.UiButton = "YELLOW";
        SpectrumWaterfallSettings.UiButtonRgb = "#FFCC00";
        SpectrumWaterfallSettings.UiAccent = "AUTO";
        SpectrumWaterfallSettings.UiAccentRgb = "#00FFAA";
        SpectrumWaterfallSettings.Save();

        if (UiBackgroundList != null)
        {
            UiBackgroundList.SelectionChanged -= OnUiBackgroundSelectionChanged;
            SelectItemByContent(UiBackgroundList, "BLACK");
            UiBackgroundList.SelectionChanged += OnUiBackgroundSelectionChanged;
        }
        if (UiPanelList != null)
        {
            UiPanelList.SelectionChanged -= OnUiPanelSelectionChanged;
            SelectItemByContent(UiPanelList, "AUTO");
            UiPanelList.SelectionChanged += OnUiPanelSelectionChanged;
        }
        if (UiButtonList != null)
        {
            UiButtonList.SelectionChanged -= OnUiButtonSelectionChanged;
            SelectItemByContent(UiButtonList, "YELLOW");
            UiButtonList.SelectionChanged += OnUiButtonSelectionChanged;
        }
        if (UiAccentList != null)
        {
            UiAccentList.SelectionChanged -= OnUiAccentSelectionChanged;
            SelectItemByContent(UiAccentList, "AUTO");
            UiAccentList.SelectionChanged += OnUiAccentSelectionChanged;
        }

        UiChromeTheme.ApplyToMainWindow();
        UpdatePanelListEnabledState();
        UpdateUiChromeRgbLabels();
    }

    private void UpdatePanelListEnabledState()
    {
        bool customBg = UiChromeTheme.IsCustom(SpectrumWaterfallSettings.UiBackground);
        if (UiPanelList != null)
            UiPanelList.IsEnabled = !customBg;
    }

    private void UpdateUiChromeRgbLabels()
    {
        WpfColor bg = UiChromeTheme.ResolveBackground();
        WpfColor panel = UiChromeTheme.ResolvePanel(bg);
        WpfColor btn = UiChromeTheme.ResolveButtonFace();
        WpfColor accent = UiChromeTheme.ResolveAccent(bg);

        string bgHex = UiChromeTheme.ToHex(bg);
        string panelHex = UiChromeTheme.ToHex(panel);
        string btnHex = UiChromeTheme.ToHex(btn);
        string accentHex = UiChromeTheme.ToHex(accent);

        if (UiBackgroundRgbText != null) UiBackgroundRgbText.Text = bgHex;
        if (UiPanelRgbText != null) UiPanelRgbText.Text = panelHex;
        if (UiButtonRgbText != null) UiButtonRgbText.Text = btnHex;
        if (UiAccentRgbText != null) UiAccentRgbText.Text = accentHex;

        if (UiBackgroundSwatch != null) UiBackgroundSwatch.Background = new SolidColorBrush(bg);
        if (UiPanelSwatch != null) UiPanelSwatch.Background = new SolidColorBrush(panel);
        if (UiButtonSwatch != null) UiButtonSwatch.Background = new SolidColorBrush(btn);
        if (UiAccentSwatch != null) UiAccentSwatch.Background = new SolidColorBrush(accent);
    }

    private bool TryPickColor(WpfColor start, out WpfColor result) => TryPickColor(start, null, out result);

    /// <summary>
    /// Colour chart with live preview (Ron 2026-11-28): every slider move is shown on the real client
    /// (not saved); Cancel puts all the UI colours back as they were.
    /// </summary>
    private bool TryPickColor(WpfColor start, Action<WpfColor>? livePreview, out WpfColor result)
    {
        Window? owner = Window.GetWindow(this) ?? Application.Current?.MainWindow;
        var saved = (SpectrumWaterfallSettings.UiBackground, SpectrumWaterfallSettings.UiBackgroundRgb,
                     SpectrumWaterfallSettings.UiPanel, SpectrumWaterfallSettings.UiButton,
                     SpectrumWaterfallSettings.UiButtonRgb, SpectrumWaterfallSettings.UiAccent,
                     SpectrumWaterfallSettings.UiAccentRgb);
        Action<WpfColor>? preview = livePreview == null ? null : c =>
        {
            livePreview(c);
            UiChromeTheme.ApplyToMainWindow();
        };
        bool ok = ColorPickerWindow.TryPick(owner, start, preview, out result);
        if (!ok && livePreview != null)
        {
            (SpectrumWaterfallSettings.UiBackground, SpectrumWaterfallSettings.UiBackgroundRgb,
             SpectrumWaterfallSettings.UiPanel, SpectrumWaterfallSettings.UiButton,
             SpectrumWaterfallSettings.UiButtonRgb, SpectrumWaterfallSettings.UiAccent,
             SpectrumWaterfallSettings.UiAccentRgb) = saved;
            UiChromeTheme.ApplyToMainWindow();
        }
        return ok;
    }

    private static bool IsClickOnListItemContent(MouseButtonEventArgs e, string content)
    {
        DependencyObject? dep = e.OriginalSource as DependencyObject;
        while (dep != null)
        {
            if (dep is ListBoxItem lbi)
                return string.Equals(lbi.Content?.ToString(), content, StringComparison.OrdinalIgnoreCase);
            if (dep is Visual)
                dep = VisualTreeHelper.GetParent(dep);
            else
                break;
        }
        return false;
    }

    /// <summary>BACKLIGHT / TINT: one wheel notch = SmallChange (5), Ctrl = LargeChange, while the mouse is over the slider.</summary>
    private void Slider_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not Slider slider || !slider.IsEnabled) return;
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Control)
            ? (slider.LargeChange > 0 ? slider.LargeChange : 5)
            : (slider.SmallChange > 0 ? slider.SmallChange : 1);
        slider.Value = Math.Clamp(slider.Value + (e.Delta > 0 ? step : -step), slider.Minimum, slider.Maximum);
        e.Handled = true;
    }

    // ── SKINS (2026-11-28, port of Stew's Avalonia skins) ─────────────────────────────

    /// <summary>One light-bar button per skin: Off, the four built-ins, then custom skins. The current one is lit.</summary>
    private void RebuildSkinButtons()
    {
        if (SkinButtonsPanel == null) return;
        SkinButtonsPanel.Children.Clear();
        var names = new List<(string Name, string Tip)>
        {
            (Skins.SkinManager.OffName, "Today's MSCC look: the colours chosen below."),
        };
        foreach (var s in Skins.SkinManager.BuiltInSkins)
            names.Add((s.Name, $"Built-in skin ({s.Tag})."));
        foreach (var s in Skins.SkinManager.CustomSkins)
            names.Add((s.Name, "Your skin (custom)."));
        string current = Skins.SkinManager.CurrentName;
        foreach (var (name, tip) in names)
        {
            var b = new Button
            {
                Content = name,
                MinWidth = 66,
                Height = 24,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(0, 0, 6, 4),
                ToolTip = tip,
                Tag = name,
            };
            b.SetResourceReference(StyleProperty, "MsccGoldButtonStyle");
            if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase))
                b.SetResourceReference(BackgroundProperty, "UiButtonSelectedBrush");
            b.Click += (_, _) => SelectSkin(name);
            SkinButtonsPanel.Children.Add(b);
        }
        bool off = Skins.SkinManager.IsOff;
        if (ColourPickersPanel != null)
        {
            ColourPickersPanel.IsEnabled = off;
            ColourPickersPanel.ToolTip = off ? null : "These colours apply when the skin is Off.";
        }
        if (SkinExportButton != null) SkinExportButton.IsEnabled = !off;
        if (SkinSaveSpectrumButton != null) SkinSaveSpectrumButton.IsEnabled = !off;
        if (SkinDeleteButton != null) SkinDeleteButton.IsEnabled = Skins.SkinManager.Current?.IsCustom == true;
    }

    private static void SelectSkin(string name)
    {
        Skins.SkinManager.Apply(name);
        SpectrumWaterfallSettings.Skin = Skins.SkinManager.CurrentName;
        SpectrumWaterfallSettings.Save();
    }

    private void OnCreateSkinClick(object sender, RoutedEventArgs e)
    {
        var w = new SkinEditorWindow { Owner = Window.GetWindow(this) };
        w.Show();
    }

    private void OnExportSkinClick(object sender, RoutedEventArgs e)
    {
        var skin = Skins.SkinManager.Current;
        if (skin == null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export skin",
            FileName = (Skins.SkinFile.SanitizeStem(skin.Name) ?? "skin") + ".skin",
            Filter = "MSCC skin (*.skin)|*.skin|All files (*.*)|*.*",
            DefaultExt = ".skin",
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        // Built-ins export as their three role colours, the same file Avalonia writes.
        // A custom skin's spectrum keys go with it (cmd-122); a built-in has none.
        var export = skin.CopySpectrumTo(Skins.SkinDerive.FromRoles(skin.Name, skin.RoleFace, skin.RoleText, skin.RoleButton,
                                                SpectrumWaterfallSettings.BacklightPercent));
        if (!Skins.SkinFile.TryWrite(dlg.FileName, export, out string? error))
            MessageBox.Show(error ?? "Could not save the skin.", "Export skin", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnImportSkinClick(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this);
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import skin",
            Filter = "MSCC skin (*.skin)|*.skin|All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(owner) != true) return;
        var read = Skins.SkinFile.TryRead(dlg.FileName, out string? error);
        if (read == null)
        {
            MessageBox.Show(owner, error ?? "Could not read the skin file.", "Import skin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (read.Warnings.Count > 0)
            MessageBox.Show(owner, string.Join(Environment.NewLine, read.Warnings), "Import skin", MessageBoxButton.OK, MessageBoxImage.Information);

        string name = Skins.SkinFile.WithImportedSuffix(read.Skin.Name);
        if (Skins.SkinManager.IsOffName(name)) name = "Off (imported)";
        bool clash = Skins.SkinManager.CustomSkins.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        if (clash)
        {
            var r = MessageBox.Show(owner,
                $"A skin called \"{name}\" already exists.{Environment.NewLine}{Environment.NewLine}Yes = overwrite it{Environment.NewLine}No = keep both (the new one gets a number)",
                "Import skin", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) return;
            if (r == MessageBoxResult.No)
                name = Skins.SkinFile.NextCopyName(name, Skins.SkinManager.CustomSkins.Select(s => s.Name));
        }
        var skin = read.Skin.CopySpectrumTo(Skins.SkinDerive.FromRoles(name, read.Skin.RoleFace, read.Skin.RoleText, read.Skin.RoleButton,
                                              read.Skin.BacklightPercent ?? 100));
        if (!Skins.SkinFile.TrySave(skin, out error))
        {
            MessageBox.Show(owner, error ?? "Could not save the skin.", "Import skin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Skins.SkinManager.AddOrReplaceCustom(skin);
        SelectSkin(skin.Name);
    }

    /// <summary>
    /// Save to Skin (port of Stew's Avalonia cmd-122): today's spectrum BACKGROUND (+ custom RGB), FILL, LINE and
    /// waterfall palette go into the selected custom skin. A built-in can't change, so it offers a new skin.
    /// </summary>
    private void OnSaveSkinSpectrumClick(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this);
        var skin = Skins.SkinManager.Current;
        if (skin == null) return;   // Off has no skin file (button is greyed then)

        if (skin.IsCustom && !Skins.SkinFile.IsBuiltInName(skin.Name))
        {
            var stamped = Skins.SkinManager.StampLiveSpectrum(skin);
            if (!Skins.SkinFile.TrySave(stamped, out string? error))
            {
                MessageBox.Show(owner, error ?? "Could not save the skin.", "Save to Skin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Skins.SkinManager.AddOrReplaceCustom(stamped);
            Skins.SkinManager.Apply(stamped, applySpectrum: false);
            MessageBox.Show(owner, $"Saved the spectrum colours to the skin \"{stamped.Name}\".", "Save to Skin",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show(owner, "Built-in skins can't be changed. Save as a new skin?", "Save to Skin",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        string? entered = PromptForName(owner, "Name for the new skin:", "Save to Skin");
        if (entered == null) return;
        string name = entered.Replace("\r", "").Replace("\n", "").Trim();
        if (name.Length > 32) name = name[..32].Trim();
        if (name.Length == 0 || Skins.SkinFile.SanitizeStem(name) == null)
        {
            MessageBox.Show(owner, "Pick a name.", "Save to Skin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (Skins.SkinFile.IsBuiltInName(name) || Skins.SkinManager.IsOffName(name))
        {
            MessageBox.Show(owner, $"\"{Skins.SkinFile.BuiltInCanonical(name)}\" is a built-in name. Pick another.", "Save to Skin",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var existing = Skins.SkinManager.CustomSkins.Select(s => s.Name).ToList();
        if (existing.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
        {
            string copy = Skins.SkinFile.NextCopyName(name, existing);
            if (MessageBox.Show(owner, $"A skin named \"{name}\" already exists. Save as \"{copy}\"?", "Save to Skin",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            name = copy;
        }
        var created = Skins.SkinManager.StampLiveSpectrum(
            Skins.SkinDerive.FromRoles(name, skin.RoleFace, skin.RoleText, skin.RoleButton, SpectrumWaterfallSettings.BacklightPercent));
        if (!Skins.SkinFile.TrySave(created, out string? writeError))
        {
            MessageBox.Show(owner, writeError ?? "Could not save the skin.", "Save to Skin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Skins.SkinManager.AddOrReplaceCustom(created);
        Skins.SkinManager.Apply(created, applySpectrum: false);
        SpectrumWaterfallSettings.Skin = created.Name;
        SpectrumWaterfallSettings.Save();
    }

    /// <summary>Small name box: OK returns the text, Cancel / Esc / X returns null.</summary>
    private static string? PromptForName(Window? owner, string message, string title)
    {
        var win = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Owner = owner,
            Background = new SolidColorBrush(Color.FromRgb(0x2B, 0x2B, 0x2B)),
        };
        var box = new TextBox { Margin = new Thickness(12, 0, 12, 0), Height = 24, VerticalContentAlignment = VerticalAlignment.Center };
        box.SetResourceReference(BackgroundProperty, "UiInputFillBrush");
        box.SetResourceReference(ForegroundProperty, "UiInputTextBrush");
        box.SetResourceReference(BorderBrushProperty, "UiInputBorderBrush");
        box.SetResourceReference(TextBox.CaretBrushProperty, "UiInputTextBrush");
        var ok = new Button { Content = "OK", Width = 76, Height = 24, IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = "Cancel", Width = 76, Height = 24, IsCancel = true };
        foreach (var b in new[] { ok, cancel })
        {
            b.SetResourceReference(StyleProperty, "MsccGoldButtonStyle");
            MSCC.Wpf.LightBar.SetNoBar(b, true);
        }
        ok.Click += (_, _) => win.DialogResult = true;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 10, 12, 12) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = message, Foreground = Brushes.White, Margin = new Thickness(12, 12, 12, 6), TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(box);
        panel.Children.Add(buttons);
        win.Content = panel;
        win.Loaded += (_, _) => box.Focus();
        return win.ShowDialog() == true ? box.Text ?? "" : null;
    }

    private void OnDeleteSkinClick(object sender, RoutedEventArgs e)
    {
        var skin = Skins.SkinManager.Current;
        if (skin == null || !skin.IsCustom) return;
        var owner = Window.GetWindow(this);
        if (MessageBox.Show(owner, $"Delete the skin \"{skin.Name}\"?", "Delete skin",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        if (!Skins.SkinFile.TryDelete(skin.Name, out string? error))
        {
            MessageBox.Show(owner, error ?? "Could not delete the skin.", "Delete skin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Skins.SkinManager.RemoveCustom(skin.Name);
        SelectSkin(Skins.SkinManager.OffName);
    }
}
