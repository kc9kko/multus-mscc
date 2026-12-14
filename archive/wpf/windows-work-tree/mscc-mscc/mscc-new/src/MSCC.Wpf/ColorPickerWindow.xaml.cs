using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MSCC.Wpf;

/// <summary>
/// Simple WPF color chart (RGB sliders + hex) for UI Appearance CUSTOM colors.
/// Avoids System.Windows.Forms ColorDialog (and WPF/WinForms type clashes).
/// </summary>
public partial class ColorPickerWindow : Window
{
    private bool _suppress;
    private bool _link;   // LINK: grey scale, all three sliders follow the one moved

    public Color SelectedColor { get; private set; }

    /// <summary>Live preview (Ron 2026-11-28): called on every change so the real UI follows the sliders.</summary>
    public Action<Color>? Preview { get; set; }

    public ColorPickerWindow(Color initial)
    {
        InitializeComponent();
        SelectedColor = initial;
        _suppress = true;
        SliderR.Value = initial.R;
        SliderG.Value = initial.G;
        SliderB.Value = initial.B;
        _suppress = false;
        RefreshUiFromSliders();
    }

    /// <summary>Show as modal dialog; true if OK.</summary>
    public static bool TryPick(Window? owner, Color initial, out Color result) => TryPick(owner, initial, null, out result);

    /// <summary>As TryPick, with a live preview callback (the caller puts its old colours back on Cancel).</summary>
    public static bool TryPick(Window? owner, Color initial, Action<Color>? preview, out Color result)
    {
        var dlg = new ColorPickerWindow(initial) { Preview = preview };
        // Owner must already be shown; otherwise WPF throws InvalidOperationException.
        Window? safeOwner = owner;
        if (safeOwner != null && !safeOwner.IsLoaded)
            safeOwner = Application.Current?.MainWindow;
        if (safeOwner != null && safeOwner.IsLoaded && !ReferenceEquals(safeOwner, dlg))
            dlg.Owner = safeOwner;
        bool? ok = dlg.ShowDialog();
        if (ok == true)
        {
            result = dlg.SelectedColor;
            return true;
        }
        result = initial;
        return false;
    }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppress) return;
        if (_link && sender is System.Windows.Controls.Slider moved)
            SetAll(moved.Value);
        RefreshUiFromSliders();
    }

    /// <summary>LINK on: all three jump to their average (the nearest grey) and then move together.</summary>
    private void OnLinkClick(object sender, RoutedEventArgs e)
    {
        _link = !_link;
        if (_link)
        {
            // The lit colour lives in the main window's resources, which this dialog can't see.
            LinkButton.Background = Application.Current?.MainWindow?.TryFindResource("UiButtonSelectedBrush") as Brush
                                    ?? new SolidColorBrush(Color.FromRgb(0x2E, 0x8B, 0xFF));
            SetAll(Math.Round((SliderR.Value + SliderG.Value + SliderB.Value) / 3.0));
            RefreshUiFromSliders();
        }
        else
        {
            LinkButton.ClearValue(BackgroundProperty);
        }
    }

    private void SetAll(double v)
    {
        _suppress = true;
        SliderR.Value = v;
        SliderG.Value = v;
        SliderB.Value = v;
        _suppress = false;
    }

    private void RefreshUiFromSliders()
    {
        byte r = (byte)Math.Clamp((int)SliderR.Value, 0, 255);
        byte g = (byte)Math.Clamp((int)SliderG.Value, 0, 255);
        byte b = (byte)Math.Clamp((int)SliderB.Value, 0, 255);
        SelectedColor = Color.FromRgb(r, g, b);
        TextR.Text = r.ToString(CultureInfo.InvariantCulture);
        TextG.Text = g.ToString(CultureInfo.InvariantCulture);
        TextB.Text = b.ToString(CultureInfo.InvariantCulture);
        HexBox.Text = $"#{r:X2}{g:X2}{b:X2}";
        PreviewSwatch.Background = new SolidColorBrush(SelectedColor);
        Preview?.Invoke(SelectedColor);
    }

    private void OnHexLostFocus(object sender, RoutedEventArgs e) => ApplyHexFromBox();

    private void OnHexKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyHexFromBox();
            e.Handled = true;
        }
    }

    private void ApplyHexFromBox()
    {
        var parsed = UiChromeTheme.TryParseHex(HexBox.Text);
        if (parsed is not Color c) return;
        // A typed colour that is not grey turns LINK off (it would turn it grey).
        if (_link && !(c.R == c.G && c.G == c.B)) { _link = false; LinkButton.ClearValue(BackgroundProperty); }
        _suppress = true;
        SliderR.Value = c.R;
        SliderG.Value = c.G;
        SliderB.Value = c.B;
        _suppress = false;
        RefreshUiFromSliders();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    /// <summary>Mouse wheel over a slider: one notch = SmallChange, Ctrl = LargeChange; lands on whole steps.</summary>
    private void Slider_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (sender is not System.Windows.Controls.Slider slider || !slider.IsEnabled) return;
        double step = System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)
            ? (slider.LargeChange > 0 ? slider.LargeChange : 5)
            : (slider.SmallChange > 0 ? slider.SmallChange : 1);
        double v = System.Math.Round((slider.Value + (e.Delta > 0 ? step : -step)) / step) * step;
        slider.Value = System.Math.Clamp(v, slider.Minimum, slider.Maximum);
        e.Handled = true;
    }
}
