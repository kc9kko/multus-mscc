using Avalonia;
using Avalonia.Media;
using MSCC.Avalonia.Controls;

namespace MSCC.Avalonia.Skins;

/// <summary>
/// Writes the skin into Application.Resources once per apply.
/// Also owns the 12 legacy chrome keys and puts them back after AppearanceSettings.
/// </summary>
public static class SkinManager
{
    public static event Action? SkinChanged;

    private static readonly Skin[] BuiltIn = Build();
    private static List<Skin> _custom = new();
    private static Skin _current = BuiltIn[0];
    private static bool _hooked;
    private static bool _writing;

    public static Skin Current => _current;

    public static IReadOnlyList<Skin> CustomSkins => _custom;

    public static void LoadCustom()
    {
        try
        {
            _custom = SkinFile.LoadAll().ToList();
        }
        catch
        {
            _custom = new List<Skin>();
        }
    }

    public static void AddOrReplaceCustom(Skin skin)
    {
        if (skin.IsCustom == false || SkinFile.IsBuiltInName(skin.Name))
            return;
        int at = _custom.FindIndex(s => string.Equals(s.Name, skin.Name, StringComparison.OrdinalIgnoreCase));
        if (at >= 0)
            _custom[at] = skin;
        else
            _custom.Add(skin);
        _custom.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Drop a custom skin from the in-memory list. Built-in and unknown names are a no-op.</summary>
    public static void RemoveCustom(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || SkinFile.IsBuiltInName(name))
            return;
        _custom.RemoveAll(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public static string CanonicalName(string? name)
    {
        string trimmed = (name ?? "").Trim();
        foreach (var skin in BuiltIn)
        {
            if (string.Equals(skin.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                return skin.Name;
        }
        foreach (var skin in _custom)
        {
            if (string.Equals(skin.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                return skin.Name;
        }
        return "Steel";
    }

    public static Skin Get(string? name)
    {
        string trimmed = (name ?? "").Trim();
        foreach (var skin in BuiltIn)
        {
            if (string.Equals(skin.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                return skin;
        }
        foreach (var skin in _custom)
        {
            if (string.Equals(skin.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                return skin;
        }
        return BuiltIn[0];
    }

    public static void Apply(string? name) => Apply(Get(name));

    public static void Apply(Skin skin)
    {
        Hook();
        _current = skin;
        Write(skin);
        ApplySpectrum(skin);
        SkinChanged?.Invoke();
    }

    /// <summary>Face stays. The five color keys become the live spectrum colors and palette.</summary>
    public static Skin StampLiveSpectrum(Skin skin)
    {
        var appearance = AppearanceSettings.Instance;
        return skin.WithSpectrumColors(
            appearance.SpectrumBackground,
            appearance.SpectrumBackgroundRgb,
            appearance.SpectrumFill,
            appearance.SpectrumLine,
            SpectrumDisplaySettings.Instance.WaterfallPalette);
    }

    /// <summary>
    /// Present keys only. A skin with none of them (built-ins, old files) does not touch
    /// spectrum colors, the palette, or any slider.
    /// </summary>
    private static void ApplySpectrum(Skin skin)
    {
        if (!skin.HasSpectrumKeys)
            return;

        var appearance = AppearanceSettings.Instance;
        if (SkinFile.TrySpectrumBackground(skin.SpectrumBackground, out string background))
        {
            string? rgb = null;
            if (string.Equals(background, "CUSTOM", StringComparison.OrdinalIgnoreCase)
                && SkinFile.TryHex(skin.SpectrumBackgroundRgb, out Color custom))
                rgb = SkinFile.Hex(custom);
            appearance.SetSpectrumBackground(background, rgb);
        }
        else if (skin.SpectrumBackground == null
                 && SkinFile.TryHex(skin.SpectrumBackgroundRgb, out Color onlyRgb))
        {
            appearance.SetSpectrumBackgroundRgb(onlyRgb.R, onlyRgb.G, onlyRgb.B);
        }

        if (SkinFile.TrySpectrumFill(skin.SpectrumFill, out string fill))
            appearance.SetSpectrumFill(fill);
        if (SkinFile.TrySpectrumLine(skin.SpectrumLine, out string line))
            appearance.SetSpectrumLine(line);
        if (SkinFile.TryWaterfallPalette(skin.WfPalette, out string palette))
            SpectrumDisplaySettings.Instance.SetWaterfallPaletteBothBanks(palette);
    }

    private static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        AppearanceSettings.Instance.Changed += () =>
        {
            if (_writing) return;
            Write(_current);
        };
    }

    /// <summary>The same key to brush map <see cref="Write"/> puts on the application.</summary>
    public static IReadOnlyDictionary<string, object?> BuildResources(Skin skin)
    {
        var res = new Dictionary<string, object?>();
        res["UiFaceBaseBrush"] = FaceBase(skin);
        res["UiFaceSheenBrush"] = skin.SheenAlpha == 0
            ? new SolidColorBrush(Colors.Transparent)
            : Sheen(skin.SheenAlpha);
        res["UiFaceVignetteBrush"] = skin.VignetteAlpha == 0
            ? new SolidColorBrush(Colors.Transparent)
            : Vignette(skin.VignetteAlpha);
        res["UiFaceEtchDarkBrush"] = new SolidColorBrush(skin.Etch);
        res["UiFaceEtchShadows"] = BoxShadows.Parse($"0 1 0 0 {Argb(skin.EtchLight)}");

        res["UiBarFaceBrush"] = Vertical(skin.BarTop, skin.BarMid, skin.BarBottom);
        var hover = skin.HoverStops is { Length: 3 } h
            ? h
            : new[]
            {
                UiChromeTheme.Lighten(skin.BarTop, 0x0E),
                UiChromeTheme.Lighten(skin.BarMid, 0x0E),
                UiChromeTheme.Lighten(skin.BarBottom, 0x0E),
            };
        res["UiBarFaceHoverBrush"] = Vertical(hover[0], hover[1], hover[2]);
        var pressed = skin.PressedStops is { Length: 3 } p
            ? p
            : new[]
            {
                UiChromeTheme.Darken(skin.BarBottom, 0x18),
                UiChromeTheme.Darken(skin.BarMid, 0x18),
                UiChromeTheme.Darken(skin.BarTop, 0x18),
            };
        res["UiBarFacePressedBrush"] = Vertical(pressed[0], pressed[1], pressed[2]);
        res["UiBarTextBrush"] = new SolidColorBrush(skin.BarText);
        res["UiBarSlotOffBrush"] = new SolidColorBrush(skin.BarSlotOff);

        res["UiWellFillBrush"] = new SolidColorBrush(skin.WellFill);
        res["UiValueBoxBrush"] = new SolidColorBrush(skin.ValueBox);
        res["UiValueBoxBorderBrush"] = new SolidColorBrush(skin.ValueBoxBorder);
        res["UiCardBorderBrush"] = new SolidColorBrush(skin.ValueBoxBorder);

        res["UiFaceTextBrush"] = new SolidColorBrush(skin.Text);
        res["UiFaceLabelBrush"] = new SolidColorBrush(skin.Text);
        res["UiFaceHeadingBrush"] = new SolidColorBrush(skin.Text);
        res["UiFaceMutedTextBrush"] = new SolidColorBrush(skin.Text);
        res["UiPrimaryTextBrush"] = new SolidColorBrush(skin.Text);
        res["UiMutedTextBrush"] = new SolidColorBrush(skin.Text);
        res["UiFaceWarnTextBrush"] = new SolidColorBrush(skin.Warn);
        res["UiFaceOkTextBrush"] = new SolidColorBrush(skin.Ok);

        res["UiFaceHeadingEffect"] = skin.HeadingShadow.A == 0
            ? null
            : new DropShadowEffect
            {
                OffsetX = 0,
                OffsetY = 1,
                BlurRadius = 0,
                Opacity = 1,
                Color = skin.HeadingShadow,
            };

        // Legacy keys AppearanceSettings just wrote. The skin wins.
        res["UiWindowBackgroundBrush"] = new SolidColorBrush(skin.FaceMid);
        res["UiPanelBackgroundBrush"] = new SolidColorBrush(skin.FaceMid);
        res["UiButtonFaceBrush"] = new SolidColorBrush(skin.BarMid);
        res["UiButtonHoverBrush"] = new SolidColorBrush(UiChromeTheme.Lighten(skin.BarMid, 0x0E));
        res["UiButtonBorderBrush"] = new SolidColorBrush(Skin.Hex("FF000000"));
        res["UiButtonSelectedBorderBrush"] = new SolidColorBrush(Skin.Hex("FF000000"));
        res["UiButtonTextBrush"] = new SolidColorBrush(skin.BarText);
        res["UiButtonSelectedBrush"] = new SolidColorBrush(Skin.Hex("2E8BFF"));
        res["UiAccentBrush"] = new SolidColorBrush(skin.Text);
        res["UiAccentMutedBrush"] = new SolidColorBrush(
            Color.FromArgb(0x80, skin.Text.R, skin.Text.G, skin.Text.B));

        foreach (var pair in skin.Overrides)
        {
            // Fixed palette in App.axaml. A skin file must not recolor inputs.
            if (pair.Key.StartsWith("UiInput", StringComparison.Ordinal))
                continue;
            res[pair.Key] = new SolidColorBrush(pair.Value);
        }
        return res;
    }

    private static void Write(Skin skin)
    {
        var app = Application.Current;
        if (app is null) return;
        _writing = true;
        try
        {
            var res = app.Resources;
            foreach (var pair in BuildResources(skin))
            {
                if (pair.Value is null)
                    SetOrClear(res, pair.Key, null);
                else
                    res[pair.Key] = pair.Value;
            }
        }
        finally
        {
            _writing = false;
        }
    }

    private static RadialGradientBrush FaceBase(Skin skin)
    {
        var brush = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.3, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.22, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.85, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.95, RelativeUnit.Relative),
        };
        brush.GradientStops.Add(new GradientStop(skin.FaceTop, 0));
        brush.GradientStops.Add(new GradientStop(skin.FaceMid, 0.55));
        brush.GradientStops.Add(new GradientStop(skin.FaceBottom, 1));
        return brush;
    }

    private static LinearGradientBrush Sheen(byte alpha)
    {
        byte mid = (byte)(alpha * 0x10 / 0x1F);
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(mid, 0xFF, 0xFF, 0xFF), 0.006));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0xFF, 0xFF, 0xFF), 0.35));
        return brush;
    }

    private static RadialGradientBrush Vignette(byte alpha)
    {
        var brush = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.45, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.45, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.75, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.80, RelativeUnit.Relative),
        };
        brush.GradientStops.Add(new GradientStop(Colors.Transparent, 0.6));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 0, 0, 0), 1));
        return brush;
    }

    private static LinearGradientBrush Vertical(Color top, Color mid, Color bottom)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        };
        brush.GradientStops.Add(new GradientStop(top, 0));
        brush.GradientStops.Add(new GradientStop(mid, 0.5));
        brush.GradientStops.Add(new GradientStop(bottom, 1));
        return brush;
    }

    /// <summary>
    /// Classic has no heading shadow. ResourceDictionary may reject a null value,
    /// so a rejected write removes the key and the effect goes unset.
    /// </summary>
    private static void SetOrClear(global::Avalonia.Controls.IResourceDictionary res, string key, object? value)
    {
        if (value is not null)
        {
            res[key] = value;
            return;
        }

        try
        {
            res[key] = null!;
        }
        catch (ArgumentNullException)
        {
            res.Remove(key);
        }
    }

    private static string Argb(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    private static Skin[] Build()
    {
        var steel = new Skin
        {
            Name = "Steel",
            Tag = "Low CPU",
            FaceTop = Skin.Hex("4E5C6D"),
            FaceMid = Skin.Hex("3E4A58"),
            FaceBottom = Skin.Hex("262E38"),
            SheenAlpha = 0x1F,
            VignetteAlpha = 0x59,
            Etch = Skin.Hex("B0141A22"),
            EtchLight = Skin.Hex("40FFFFFF"),
            Text = Skin.Hex("EEF2F6"),
            HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"),
            Ok = Skin.Hex("A8EBC8"),
            BarTop = Skin.Hex("3C424C"),
            BarMid = Skin.Hex("1C1F24"),
            BarBottom = Skin.Hex("0B0C0E"),
            BarText = Skin.Hex("F0F0F0"),
            BarSlotOff = Skin.Hex("3A3D42"),
            WellFill = Skin.Hex("222222"),
            ValueBox = Skin.Hex("444444"),
            ValueBoxBorder = Skin.Hex("888888"),
            HoverStops = new[] { Skin.Hex("4A515C"), Skin.Hex("262A31"), Skin.Hex("15171B") },
            PressedStops = new[] { Skin.Hex("101114"), Skin.Hex("1A1D22"), Skin.Hex("24282E") },
            Overrides = new Dictionary<string, Color>
            {
                ["UiCardBorderBrush"] = Skin.Hex("FF444444"),
            },
        };
        var classic = new Skin
        {
            Name = "Classic",
            Tag = "Low CPU",
            FaceTop = Skin.Hex("D4D0C8"),
            FaceMid = Skin.Hex("D4D0C8"),
            FaceBottom = Skin.Hex("D4D0C8"),
            SheenAlpha = 0,
            VignetteAlpha = 0,
            Etch = Skin.Hex("FF808080"),
            EtchLight = Skin.Hex("FFFFFFFF"),
            Text = Skin.Hex("000000"),
            HeadingShadow = Skin.Hex("00000000"),
            Warn = Skin.Hex("9A5A00"),
            Ok = Skin.Hex("1E6B3A"),
            BarTop = Skin.Hex("F4F2EC"),
            BarMid = Skin.Hex("D4D0C8"),
            BarBottom = Skin.Hex("B4B0A8"),
            BarText = Skin.Hex("000000"),
            BarSlotOff = Skin.Hex("9A968E"),
            WellFill = Skin.Hex("FFFFFF"),
            ValueBox = Skin.Hex("FFFFFF"),
            ValueBoxBorder = Skin.Hex("808080"),
        };
        var dark = new Skin
        {
            Name = "Dark",
            Tag = "Low CPU",
            FaceTop = Skin.Hex("1E2126"),
            FaceMid = Skin.Hex("16181C"),
            FaceBottom = Skin.Hex("0E0F12"),
            SheenAlpha = 0,
            VignetteAlpha = 0x40,
            Etch = Skin.Hex("FF000000"),
            EtchLight = Skin.Hex("1AFFFFFF"),
            Text = Skin.Hex("E6E6E6"),
            HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"),
            Ok = Skin.Hex("A8EBC8"),
            BarTop = Skin.Hex("2C3036"),
            BarMid = Skin.Hex("16181C"),
            BarBottom = Skin.Hex("08090A"),
            BarText = Skin.Hex("E6E6E6"),
            BarSlotOff = Skin.Hex("2A2C30"),
            WellFill = Skin.Hex("111111"),
            ValueBox = Skin.Hex("2A2A2A"),
            ValueBoxBorder = Skin.Hex("666666"),
        };
        var olive = new Skin
        {
            Name = "Olive",
            Tag = "Low CPU",
            FaceTop = Skin.Hex("5E6B3E"),
            FaceMid = Skin.Hex("4B5530"),
            FaceBottom = Skin.Hex("2F361E"),
            SheenAlpha = 0x1F,
            VignetteAlpha = 0x59,
            Etch = Skin.Hex("B0161A0C"),
            EtchLight = Skin.Hex("33FFFFFF"),
            Text = Skin.Hex("F2EEDC"),
            HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"),
            Ok = Skin.Hex("C8E6A0"),
            BarTop = Skin.Hex("4A4F3A"),
            BarMid = Skin.Hex("2A2D20"),
            BarBottom = Skin.Hex("15170F"),
            BarText = Skin.Hex("F0EEDC"),
            BarSlotOff = Skin.Hex("3B3F2E"),
            WellFill = Skin.Hex("1E2116"),
            ValueBox = Skin.Hex("3C4030"),
            ValueBoxBorder = Skin.Hex("8A8F70"),
        };
        return new[] { steel, classic, dark, olive };
    }
}
