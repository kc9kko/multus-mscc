using System.Globalization;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MSCC.Avalonia.Skins;

namespace MSCC.Avalonia.ViewModels;

/// <summary>
/// Create Skin editor. The picker edits one role at a time. Samples are a resource
/// map for the preview host only. The main window changes on Apply or Save As.
/// </summary>
public partial class SkinEditorViewModel : ViewModelBase
{
    private readonly MainViewModel? _main;
    private Color _face;
    private Color _text;
    private Color _button;
    private string _edit = "Skin";
    private bool _sync;
    private DispatcherTimer? _hexTimer;

    public SkinEditorViewModel(MainViewModel? main)
    {
        _main = main;
        var skin = SkinManager.Get(main?.SelectedSkinName);
        _face = skin.RoleFace;
        _text = skin.RoleText;
        _button = skin.RoleButton;
        _backlightPercent = SkinDerive.SnapBacklight(main?.BacklightPercent ?? 100);
        HueBarBrush = HueRamp();
        NameText = NextCustomName();
        LoadPicker(CurrentColor(), keepHue: false);
        UpdateBars();
        UpdateContrast();
    }

    public event Action? PreviewChanged;

    public IBrush HueBarBrush { get; }

    [ObservableProperty] private IBrush _satBarBrush = Brushes.Transparent;
    [ObservableProperty] private IBrush _valBarBrush = Brushes.Transparent;

    [ObservableProperty] private double _hue;
    [ObservableProperty] private double _sat;
    [ObservableProperty] private double _bri = 100;

    [ObservableProperty] private string _hueText = "0";
    [ObservableProperty] private string _satText = "0";
    [ObservableProperty] private string _briText = "100";
    [ObservableProperty] private string _hexText = "#000000";
    [ObservableProperty] private bool _hexInvalid;

    [ObservableProperty] private int _backlightPercent = 100;
    [ObservableProperty] private string _nameText = "Custom 1";
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private string _contrastLine = "Text contrast 1.0:1";
    [ObservableProperty] private bool _contrastLow;

    public bool EditingSkin => _edit == "Skin";
    public bool EditingText => _edit == "Text";
    public bool EditingButtons => _edit == "Buttons";

    public double BacklightDimOpacity => Math.Clamp((100 - BacklightPercent) * 0.006, 0, 0.48);

    public Skin DraftSkin() =>
        SkinDerive.FromRoles(DisplayName(), _face, _text, _button, BacklightPercent);

    partial void OnHueChanged(double value)
    {
        if (_sync) return;
        FromSliders(rebuildBars: true);
    }

    partial void OnSatChanged(double value)
    {
        if (_sync) return;
        FromSliders(rebuildBars: true);
    }

    partial void OnBriChanged(double value)
    {
        if (_sync) return;
        FromSliders(rebuildBars: false);
    }

    partial void OnBacklightPercentChanged(int value)
    {
        int snapped = SkinDerive.SnapBacklight(value);
        if (snapped != value)
        {
            BacklightPercent = snapped;
            return;
        }
        OnPropertyChanged(nameof(BacklightDimOpacity));
    }

    [RelayCommand]
    private void PickEdit(string? which)
    {
        if (which != "Skin" && which != "Text" && which != "Buttons")
            return;
        if (which == _edit)
            return;
        _edit = which;
        OnPropertyChanged(nameof(EditingSkin));
        OnPropertyChanged(nameof(EditingText));
        OnPropertyChanged(nameof(EditingButtons));
        LoadPicker(CurrentColor(), keepHue: true);
        UpdateBars();
        PreviewChanged?.Invoke();
    }

    public void CommitHueText(string text) => CommitAxis(text, 0, 360, v => Hue = v, () => Hue);
    public void CommitSatText(string text) => CommitAxis(text, 0, 100, v => Sat = v, () => Sat);
    public void CommitBriText(string text) => CommitAxis(text, 0, 100, v => Bri = v, () => Bri);

    public void CommitHex(string text)
    {
        if (!SkinFile.TryHex(text, out Color color))
        {
            HexText = SkinFile.Hex(CurrentColor());
            FlashHex();
            return;
        }

        var hsb = SkinDerive.ToHsb(color);
        _sync = true;
        if (hsb.S > 0 && hsb.B > 0)
            Hue = Math.Round(hsb.H, MidpointRounding.AwayFromZero);
        Sat = Math.Round(hsb.S, MidpointRounding.AwayFromZero);
        Bri = Math.Round(hsb.B, MidpointRounding.AwayFromZero);
        _sync = false;
        // The typed RGB is the color. Do not run it back through HSB.
        Store(color);
        PushTexts(color);
        UpdateBars();
        HexInvalid = false;
    }

    [RelayCommand]
    private void SaveAs()
    {
        string name = DisplayName();
        if (name.Length == 0 || SkinFile.SanitizeStem(name) == null)
        {
            StatusText = "Pick a name.";
            return;
        }
        if (SkinFile.IsBuiltInName(name))
        {
            StatusText = $"\"{SkinFile.BuiltInCanonical(name)}\" is a built-in name. Pick another.";
            return;
        }

        var skin = SkinManager.StampLiveSpectrum(
            SkinDerive.FromRoles(name, _face, _text, _button, BacklightPercent));
        if (!SkinFile.TrySave(skin, out string? error))
        {
            StatusText = error ?? "Could not save the skin.";
            return;
        }

        _main?.AcceptCustomSkin(skin);
        StatusText = "Saved as " + name;
    }

    [RelayCommand]
    private void Apply()
    {
        SkinManager.Apply(DraftSkin());
        StatusText = "Applied. Close returns to the saved skin.";
    }

    public void RevertMainWindow()
    {
        if (_main != null)
            SkinManager.Apply(_main.SelectedSkinName);
    }

    private void CommitAxis(string text, int min, int max, Action<double> set, Func<double> get)
    {
        if (!int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
        {
            PushTexts(CurrentColor());
            return;
        }
        n = Math.Clamp(n, min, max);
        if (Math.Abs(get() - n) < 0.001)
            PushTexts(CurrentColor());
        else
            set(n);
    }

    private void FromSliders(bool rebuildBars)
    {
        var color = SkinDerive.FromHsb(Hue, Sat, Bri);
        Store(color);
        PushTexts(color);
        if (rebuildBars)
            UpdateBars();
    }

    private void LoadPicker(Color color, bool keepHue)
    {
        var hsb = SkinDerive.ToHsb(color);
        _sync = true;
        if (!keepHue || (hsb.S > 0 && hsb.B > 0))
        {
            if (hsb.S > 0 && hsb.B > 0)
                Hue = Math.Round(hsb.H, MidpointRounding.AwayFromZero);
            else if (!keepHue)
                Hue = 0;
        }
        Sat = Math.Round(hsb.S, MidpointRounding.AwayFromZero);
        Bri = Math.Round(hsb.B, MidpointRounding.AwayFromZero);
        _sync = false;
        PushTexts(color);
        HexInvalid = false;
    }

    private void Store(Color color)
    {
        switch (_edit)
        {
            case "Text":
                _text = color;
                break;
            case "Buttons":
                _button = color;
                break;
            default:
                _face = color;
                break;
        }
        UpdateContrast();
        PreviewChanged?.Invoke();
    }

    private void PushTexts(Color color)
    {
        HueText = ((int)Math.Round(Hue, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
        SatText = ((int)Math.Round(Sat, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
        BriText = ((int)Math.Round(Bri, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
        HexText = SkinFile.Hex(color);
    }

    private void UpdateBars()
    {
        var full = SkinDerive.FromHsb(Hue, 100, 100);
        var sat = new LinearGradientBrush
        {
            StartPoint = new global::Avalonia.RelativePoint(0, 0.5, global::Avalonia.RelativeUnit.Relative),
            EndPoint = new global::Avalonia.RelativePoint(1, 0.5, global::Avalonia.RelativeUnit.Relative),
        };
        sat.GradientStops.Add(new GradientStop(Colors.White, 0));
        sat.GradientStops.Add(new GradientStop(full, 1));
        SatBarBrush = sat;

        var bright = SkinDerive.FromHsb(Hue, Sat, 100);
        var val = new LinearGradientBrush
        {
            StartPoint = new global::Avalonia.RelativePoint(0, 0.5, global::Avalonia.RelativeUnit.Relative),
            EndPoint = new global::Avalonia.RelativePoint(1, 0.5, global::Avalonia.RelativeUnit.Relative),
        };
        val.GradientStops.Add(new GradientStop(Colors.Black, 0));
        val.GradientStops.Add(new GradientStop(bright, 1));
        ValBarBrush = val;
    }

    private void UpdateContrast()
    {
        var skin = SkinDerive.FromRoles(DisplayName().Length == 0 ? "Custom" : DisplayName(), _face, _text, _button, BacklightPercent);
        double ratio = Math.Min(
            SkinDerive.Contrast(_text, skin.FaceTop),
            Math.Min(SkinDerive.Contrast(_text, skin.FaceMid), SkinDerive.Contrast(_text, skin.FaceBottom)));
        string n = ratio.ToString("0.0", CultureInfo.InvariantCulture);
        ContrastLow = ratio < 4.5;
        ContrastLine = ContrastLow
            ? $"Low contrast {n}:1 (4.5:1 or better is recommended). Saving is still allowed."
            : $"Text contrast {n}:1";
    }

    private Color CurrentColor() => _edit switch
    {
        "Text" => _text,
        "Buttons" => _button,
        _ => _face,
    };

    private string DisplayName()
    {
        string name = (NameText ?? "").Replace("\r", "").Replace("\n", "").Trim();
        if (name.Length > 32)
            name = name[..32].Trim();
        return name;
    }

    private static string NextCustomName()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var skin in SkinManager.CustomSkins)
            used.Add(skin.Name);
        for (int n = 1; n < 1000; n++)
        {
            string candidate = "Custom " + n.ToString(CultureInfo.InvariantCulture);
            if (!used.Contains(candidate))
                return candidate;
        }
        return "Custom";
    }

    private void FlashHex()
    {
        HexInvalid = true;
        _hexTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _hexTimer.Stop();
        _hexTimer.Tick -= HexTick;
        _hexTimer.Tick += HexTick;
        _hexTimer.Start();
    }

    private void HexTick(object? sender, EventArgs e)
    {
        _hexTimer?.Stop();
        HexInvalid = false;
    }

    private static LinearGradientBrush HueRamp()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Avalonia.RelativePoint(0, 0.5, global::Avalonia.RelativeUnit.Relative),
            EndPoint = new global::Avalonia.RelativePoint(1, 0.5, global::Avalonia.RelativeUnit.Relative),
        };
        string[] stops = { "#FF0000", "#FFFF00", "#00FF00", "#00FFFF", "#0000FF", "#FF00FF", "#FF0000" };
        for (int i = 0; i < stops.Length; i++)
            brush.GradientStops.Add(new GradientStop(Skin.Hex(stops[i]), i / 6.0));
        return brush;
    }
}
