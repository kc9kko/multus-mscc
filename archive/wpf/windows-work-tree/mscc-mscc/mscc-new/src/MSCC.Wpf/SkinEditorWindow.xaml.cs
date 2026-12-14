using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MSCC.Wpf.Skins;

namespace MSCC.Wpf;

/// <summary>
/// Create Skin (WPF port of Stew's Avalonia SkinEditorWindow + SkinEditorViewModel, cmd-111).
/// Edit one role at a time (Skin = face, Text, Buttons) with Hue / Saturation / Brightness or HEX.
/// The preview on the right changes live; the main window only on Apply or Save As.
/// Close after Apply without saving puts the saved skin back.
/// </summary>
public partial class SkinEditorWindow : Window
{
    private Color _face, _text, _button;
    private string _edit = "Skin";
    private bool _sync;
    private bool _appliedDraft;

    public SkinEditorWindow()
    {
        InitializeComponent();
        var start = SkinManager.Current ?? SkinManager.Get("Steel")!;
        _face = start.RoleFace;
        _text = start.RoleText;
        _button = start.RoleButton;
        NameBox.Text = NextCustomName();

        HueSlider.Background = HueRamp();
        HueSlider.ValueChanged += (_, _) => FromSliders();
        SatSlider.ValueChanged += (_, _) => FromSliders();
        BriSlider.ValueChanged += (_, _) => FromSliders();
        foreach (var box in new[] { HueBox, SatBox, BriBox, HexBox })
        {
            box.LostFocus += (_, _) => CommitBox(box);
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) { CommitBox((TextBox)s); e.Handled = true; } };
        }
        Loaded += (_, _) => { LoadPicker(CurrentColor()); UpdateEditButtons(); UpdatePreview(); };
        Closed += (_, _) =>
        {
            if (_appliedDraft) SkinManager.Apply(SpectrumWaterfallSettings.Skin, applySpectrum: false);
        };
    }

    private void OnEditClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string which || which == _edit) return;
        _edit = which;
        LoadPicker(CurrentColor());
        UpdateEditButtons();
    }

    private void UpdateEditButtons()
    {
        foreach (var (btn, name) in new[] { (EditSkinButton, "Skin"), (EditTextButton, "Text"), (EditButtonsButton, "Buttons") })
        {
            if (name == _edit) btn.Background = new SolidColorBrush(Color.FromRgb(0x2E, 0x8B, 0xFF));
            else btn.ClearValue(BackgroundProperty);
        }
    }

    private void OnSliderWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not Slider s) return;
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? s.LargeChange : s.SmallChange;
        s.Value = Math.Clamp(Math.Round(s.Value + (e.Delta > 0 ? step : -step)), s.Minimum, s.Maximum);
        e.Handled = true;
    }

    private void FromSliders()
    {
        if (_sync) return;
        var c = SkinDerive.FromHsb(HueSlider.Value, SatSlider.Value, BriSlider.Value);
        Store(c);
        PushTexts(c);
        UpdateBars();
    }

    private void LoadPicker(Color c)
    {
        var hsb = SkinDerive.ToHsb(c);
        _sync = true;
        if (hsb.S > 0 && hsb.B > 0) HueSlider.Value = Math.Round(hsb.H);
        SatSlider.Value = Math.Round(hsb.S);
        BriSlider.Value = Math.Round(hsb.B);
        _sync = false;
        PushTexts(c);
        UpdateBars();
        UpdateContrast();
    }

    private void CommitBox(TextBox box)
    {
        string t = (box.Text ?? "").Trim();
        if (box == HexBox)
        {
            if (SkinFile.TryHex(t, out Color c))
            {
                // The typed RGB is the colour; sliders follow it.
                var hsb = SkinDerive.ToHsb(c);
                _sync = true;
                if (hsb.S > 0 && hsb.B > 0) HueSlider.Value = Math.Round(hsb.H);
                SatSlider.Value = Math.Round(hsb.S);
                BriSlider.Value = Math.Round(hsb.B);
                _sync = false;
                Store(c);
                UpdateBars();
            }
            PushTexts(CurrentColor());
            return;
        }
        var slider = box == HueBox ? HueSlider : box == SatBox ? SatSlider : BriSlider;
        if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
            slider.Value = Math.Clamp(n, (int)slider.Minimum, (int)slider.Maximum);
        PushTexts(CurrentColor());
    }

    private void Store(Color c)
    {
        switch (_edit)
        {
            case "Text": _text = c; break;
            case "Buttons": _button = c; break;
            default: _face = c; break;
        }
        UpdateContrast();
        UpdatePreview();
    }

    private void PushTexts(Color c)
    {
        HueBox.Text = ((int)Math.Round(HueSlider.Value)).ToString(CultureInfo.InvariantCulture);
        SatBox.Text = ((int)Math.Round(SatSlider.Value)).ToString(CultureInfo.InvariantCulture);
        BriBox.Text = ((int)Math.Round(BriSlider.Value)).ToString(CultureInfo.InvariantCulture);
        HexBox.Text = SkinFile.Hex(c);
    }

    private void UpdateBars()
    {
        var full = SkinDerive.FromHsb(HueSlider.Value, 100, 100);
        SatSlider.Background = new LinearGradientBrush(Colors.White, full, 0);
        var bright = SkinDerive.FromHsb(HueSlider.Value, SatSlider.Value, 100);
        BriSlider.Background = new LinearGradientBrush(Colors.Black, bright, 0);
    }

    private void UpdateContrast()
    {
        var skin = Draft();
        double ratio = Math.Min(SkinDerive.Contrast(_text, skin.FaceTop),
                       Math.Min(SkinDerive.Contrast(_text, skin.FaceMid), SkinDerive.Contrast(_text, skin.FaceBottom)));
        string n = ratio.ToString("0.0", CultureInfo.InvariantCulture);
        bool low = ratio < 4.5;
        ContrastLine.Text = low
            ? $"Low contrast {n}:1 (4.5:1 or better is recommended). Saving is still allowed."
            : $"Text contrast {n}:1";
        ContrastLine.Foreground = low ? new SolidColorBrush(Color.FromRgb(0xFF, 0xD0, 0x8A)) : Brushes.White;
    }

    private void UpdatePreview()
    {
        var map = SkinManager.BuildAppResources(Draft());
        foreach (var pair in map)
            PreviewHost.Resources[pair.Key] = pair.Value;
    }

    private Skin Draft() =>
        SkinDerive.FromRoles(DisplayName().Length == 0 ? "Custom" : DisplayName(), _face, _text, _button,
                             SpectrumWaterfallSettings.BacklightPercent);

    private Color CurrentColor() => _edit switch { "Text" => _text, "Buttons" => _button, _ => _face };

    private string DisplayName()
    {
        string name = (NameBox.Text ?? "").Replace("\r", "").Replace("\n", "").Trim();
        return name.Length > 32 ? name[..32].Trim() : name;
    }

    private void OnSaveAsClick(object sender, RoutedEventArgs e)
    {
        string name = DisplayName();
        if (name.Length == 0 || SkinFile.SanitizeStem(name) == null) { StatusLine.Text = "Pick a name."; return; }
        if (SkinFile.IsBuiltInName(name) || SkinManager.IsOffName(name))
        {
            StatusLine.Text = $"\"{name}\" is a built-in name. Pick another.";
            return;
        }
        // cmd-122: Save As also keeps today's spectrum colours and waterfall palette in the skin.
        var skin = SkinManager.StampLiveSpectrum(
            SkinDerive.FromRoles(name, _face, _text, _button, SpectrumWaterfallSettings.BacklightPercent));
        if (!SkinFile.TrySave(skin, out string? error)) { StatusLine.Text = error ?? "Could not save the skin."; return; }
        SkinManager.AddOrReplaceCustom(skin);
        SkinManager.Apply(skin.Name, applySpectrum: false);
        SpectrumWaterfallSettings.Skin = skin.Name;
        SpectrumWaterfallSettings.Save();
        _appliedDraft = false;
        StatusLine.Text = "Saved as " + name;
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        SkinManager.Apply(Draft());
        _appliedDraft = true;
        StatusLine.Text = "Applied. Close returns to the saved skin.";
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private static string NextCustomName()
    {
        var used = new HashSet<string>(SkinManager.CustomSkins.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);
        for (int n = 1; n < 1000; n++)
        {
            string c = "Custom " + n.ToString(CultureInfo.InvariantCulture);
            if (!used.Contains(c)) return c;
        }
        return "Custom";
    }

    private static LinearGradientBrush HueRamp()
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
        string[] stops = { "FF0000", "FFFF00", "00FF00", "00FFFF", "0000FF", "FF00FF", "FF0000" };
        for (int i = 0; i < stops.Length; i++)
            b.GradientStops.Add(new GradientStop(Skin.Hex(stops[i]), i / 6.0));
        b.Freeze();
        return b;
    }
}
