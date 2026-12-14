using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace MSCC.Wpf.Skins;

/// <summary>
/// WPF port of Stew's Avalonia skin layer (cmd-109 / cmd-111 / cmd-112, Avalonia 1.8.0), 2026-11-28.
///
/// Differences from Avalonia, so nothing in the existing WPF client changes unless a skin is picked:
///  - "Off" (the default) = today's WPF look: the Settings colour pickers (BACKGROUND / PANEL /
///    BUTTON / ACCENT) work as before and every skin key holds its original value.
///  - TINT and BACKLIGHT are separate: a skin never changes them (a custom skin's saved
///    BACKLIGHT_PERCENT is ignored here and only written for Avalonia).
///  - Picking a skin writes the faceplate / text / button keys into Application.Resources and the
///    old chrome keys into the main window (they live there), so the skin wins over the pickers.
/// </summary>
public static class SkinManager
{
    public const string OffName = "Off";

    public static event Action? SkinChanged;

    private static readonly Skin[] BuiltIn = Build();
    private static List<Skin> _custom = new();
    private static Skin? _current;               // null = Off
    private static Dictionary<object, object>? _originals;
    private static Style? _checkBoxStyle;

    public static Skin? Current => _current;
    public static bool IsOff => _current == null;
    public static string CurrentName => _current?.Name ?? OffName;
    public static IReadOnlyList<Skin> BuiltInSkins => BuiltIn;
    public static IReadOnlyList<Skin> CustomSkins => _custom;

    /// <summary>App-level keys a skin writes. Their XAML values are saved first and put back by Off.</summary>
    private static readonly string[] AppKeys =
    {
        "UiFaceBaseBrush", "UiFaceSheenBrush", "UiFaceVignetteBrush", "UiFaceEtchDarkBrush",
        "UiBarFaceBrush", "UiBarFaceHoverBrush", "UiBarFacePressedBrush", "UiBarTextBrush", "UiBarSlotOffBrush",
        "UiWellFillBrush", "UiWellInnerBrush", "UiValueBoxBrush", "UiValueBoxBorderBrush",
        "UiAccentTextBrush", "UiWellTextBrush", "UiWellMutedTextBrush", "UiWellGreyCBrush", "UiWellGreyABrush", "UiWellGrey8Brush",
        "UiTabWellBrush", "UiTabBodyBrush", "UiTabBodyInnerBrush", "UiTabBrush", "UiTabHoverBrush", "UiTabTextBrush", "UiFaceHeadingEffect",
    };

    public static void LoadCustom()
    {
        try { _custom = SkinFile.LoadAll().ToList(); }
        catch { _custom = new List<Skin>(); }
    }

    public static void AddOrReplaceCustom(Skin skin)
    {
        if (!skin.IsCustom || SkinFile.IsBuiltInName(skin.Name) || IsOffName(skin.Name))
            return;
        int at = _custom.FindIndex(s => string.Equals(s.Name, skin.Name, StringComparison.OrdinalIgnoreCase));
        if (at >= 0) _custom[at] = skin; else _custom.Add(skin);
        _custom.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    public static void RemoveCustom(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || SkinFile.IsBuiltInName(name))
            return;
        _custom.RemoveAll(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsOffName(string? name) =>
        string.IsNullOrWhiteSpace(name) || string.Equals(name.Trim(), OffName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Skin by name; null = Off (also for an unknown name, so a lost custom file falls back to today's look).</summary>
    public static Skin? Get(string? name)
    {
        if (IsOffName(name)) return null;
        string t = name!.Trim();
        foreach (var s in BuiltIn)
            if (string.Equals(s.Name, t, StringComparison.OrdinalIgnoreCase)) return s;
        foreach (var s in _custom)
            if (string.Equals(s.Name, t, StringComparison.OrdinalIgnoreCase)) return s;
        return null;
    }

    public static string CanonicalName(string? name) => Get(name)?.Name ?? OffName;

    public static void Apply(string? name, bool applySpectrum = true) => Apply(Get(name), applySpectrum);

    /// <param name="applySpectrum">False at start-up: the ini already holds the spectrum colours the user had
    /// (they may have changed them after picking the skin), so only a real skin pick sets them.</param>
    public static void Apply(Skin? skin, bool applySpectrum = true)
    {
        if (applySpectrum && skin != null)
            ApplySpectrum(skin);
        ApplyFace(skin);
    }

    /// <summary>Face stays. The five colour keys become the live spectrum colours and palette (Stew's cmd-122).</summary>
    public static Skin StampLiveSpectrum(Skin skin) =>
        skin.WithSpectrumColors(
            SpectrumWaterfallSettings.SpectrumBackground,
            SpectrumWaterfallSettings.SpectrumBackgroundRgb,
            SpectrumWaterfallSettings.SpectrumFill,
            SpectrumWaterfallSettings.SpectrumLine,
            SpectrumWaterfallSettings.WaterfallPalette);

    /// <summary>
    /// Present keys only. A skin with none of them (built-ins, old files) does not touch the spectrum
    /// colours, the palette, or any slider. The palette goes to the live view and both HF and LF banks.
    /// </summary>
    private static void ApplySpectrum(Skin skin)
    {
        if (!skin.HasSpectrumKeys)
            return;

        if (SkinFile.TrySpectrumBackground(skin.SpectrumBackground, out string background))
        {
            SpectrumWaterfallSettings.SpectrumBackground = background;
            if (string.Equals(background, "CUSTOM", StringComparison.OrdinalIgnoreCase)
                && SkinFile.TryHex(skin.SpectrumBackgroundRgb, out Color custom))
                SpectrumWaterfallSettings.SpectrumBackgroundRgb = SkinFile.Hex(custom);
        }
        else if (skin.SpectrumBackground == null && SkinFile.TryHex(skin.SpectrumBackgroundRgb, out Color onlyRgb))
        {
            SpectrumWaterfallSettings.SpectrumBackgroundRgb = SkinFile.Hex(onlyRgb);
        }
        SpectrumWaterfallSettings.ApplySpectrumBackgroundToRenderer();

        if (SkinFile.TrySpectrumFill(skin.SpectrumFill, out string fill))
        {
            SpectrumWaterfallSettings.SpectrumFill = fill;
            MSCC.Wpf.Controls.SpectrumColorSettings.SetFill(fill);
        }
        if (SkinFile.TrySpectrumLine(skin.SpectrumLine, out string line))
        {
            SpectrumWaterfallSettings.SpectrumLine = line;
            MSCC.Wpf.Controls.SpectrumColorSettings.SetLine(line);
        }
        if (SkinFile.TryWaterfallPalette(skin.WfPalette, out string palette))
        {
            MSCC.Wpf.Controls.SpectrumColorSettings.SetWaterfallPalette(palette);
            string canonical = MSCC.Wpf.Controls.SpectrumColorSettings.WaterfallPaletteName;
            SpectrumWaterfallSettings.WaterfallPalette = canonical;
            SpectrumWaterfallSettings.WaterfallHfPalette = canonical;
            SpectrumWaterfallSettings.WaterfallLfPalette = canonical;
        }
        SpectrumWaterfallSettings.Save();
        SpectrumColorsChanged?.Invoke();
    }

    /// <summary>A skin pick changed the spectrum colours (the S/W window re-selects its lists).</summary>
    public static event Action? SpectrumColorsChanged;

    private static void ApplyFace(Skin? skin)
    {
        var app = Application.Current;
        if (app == null) return;
        Snapshot(app);
        _current = skin;
        if (skin == null)
        {
            foreach (var pair in _originals!)
                app.Resources[pair.Key] = pair.Value;
            SetCheckBoxStyle(app, null);
            // Old chrome keys back from the colour pickers (MainWindow writes them into its own Resources).
            if (app.MainWindow is MainWindow mw) mw.ApplyUiChromeTheme();
        }
        else
        {
            foreach (var pair in BuildAppResources(skin))
                app.Resources[pair.Key] = pair.Value;
            SetCheckBoxStyle(app, skin);
            // ApplyUiChromeTheme writes the picker colours, then calls ReapplyLegacy (skin wins),
            // then sets the window background and repaints the band buttons.
            if (app.MainWindow is MainWindow mw) mw.ApplyUiChromeTheme();
        }
        SkinChanged?.Invoke();
    }

    /// <summary>Called at the end of MainWindow.ApplyUiChromeTheme: with a skin on, the skin wins over the pickers.</summary>
    public static void ReapplyLegacy(ResourceDictionary mainWindowResources)
    {
        if (_current != null) WriteLegacy(mainWindowResources, _current);
    }

    private static void Snapshot(Application app)
    {
        if (_originals != null) return;
        _originals = new Dictionary<object, object>();
        foreach (string key in AppKeys)
        {
            object? v = app.TryFindResource(key);
            if (v != null) _originals[key] = v;
        }
    }

    /// <summary>Key -> brush map for the application (also used by the editor's preview host).</summary>
    public static Dictionary<string, object> BuildAppResources(Skin skin)
    {
        var res = new Dictionary<string, object>();
        res["UiFaceBaseBrush"] = FaceBase(skin);
        res["UiFaceSheenBrush"] = skin.SheenAlpha == 0 ? Solid(Colors.Transparent) : Sheen(skin.SheenAlpha);
        res["UiFaceVignetteBrush"] = skin.VignetteAlpha == 0 ? Solid(Colors.Transparent) : Vignette(skin.VignetteAlpha);
        res["UiFaceEtchDarkBrush"] = Solid(skin.Etch);

        res["UiBarFaceBrush"] = Vertical(skin.BarTop, skin.BarMid, skin.BarBottom);
        var hover = skin.HoverStops is { Length: 3 } h ? h : new[]
        {
            UiChromeTheme.Lighten(skin.BarTop, 0x0E), UiChromeTheme.Lighten(skin.BarMid, 0x0E), UiChromeTheme.Lighten(skin.BarBottom, 0x0E),
        };
        res["UiBarFaceHoverBrush"] = Vertical(hover[0], hover[1], hover[2]);
        var pressed = skin.PressedStops is { Length: 3 } p ? p : new[]
        {
            UiChromeTheme.Darken(skin.BarBottom, 0x18), UiChromeTheme.Darken(skin.BarMid, 0x18), UiChromeTheme.Darken(skin.BarTop, 0x18),
        };
        res["UiBarFacePressedBrush"] = Vertical(pressed[0], pressed[1], pressed[2]);
        res["UiBarTextBrush"] = Solid(skin.BarText);
        res["UiBarSlotOffBrush"] = Solid(skin.BarSlotOff);

        bool lightWell = SkinDerive.RelativeLuminance(skin.WellFill) > 0.5;
        res["UiWellFillBrush"] = Solid(skin.WellFill);
        res["UiWellInnerBrush"] = Solid(lightWell ? UiChromeTheme.Darken(skin.WellFill, 0x0C) : UiChromeTheme.Darken(skin.WellFill, 0x08));
        res["UiValueBoxBrush"] = Solid(skin.ValueBox);
        res["UiValueBoxBorderBrush"] = Solid(skin.ValueBoxBorder);

        // One text colour (cmd-109): green accent text, white and grey well text all become the skin's text.
        res["UiAccentTextBrush"] = Solid(skin.Text);
        res["UiWellTextBrush"] = Solid(skin.Text);
        res["UiWellMutedTextBrush"] = Solid(skin.Text);
        res["UiWellGreyCBrush"] = Solid(skin.Text);
        res["UiWellGreyABrush"] = Solid(skin.Text);
        res["UiWellGrey8Brush"] = Solid(Color.FromArgb(0xB0, skin.Text.R, skin.Text.G, skin.Text.B));   // hints stay a little dimmer

                bool flat = SkinDerive.RelativeLuminance(skin.FaceMid) >= 0.35;
        // Etched tab wells (Stew's 4b5added / cmd-107b): the tab area is see-through, only its outline
        // shows over the faceplate. The strip draws the top line, so the selected tab still joins it.
        res["UiTabWellBrush"] = Solid(Colors.Transparent);
        res["UiTabBodyBrush"] = Solid(Colors.Transparent);
        res["UiTabBodyInnerBrush"] = Solid(Colors.Transparent);
        res["UiTabBrush"] = Solid(flat ? UiChromeTheme.Darken(skin.FaceMid, 0x18) : UiChromeTheme.Darken(skin.FaceMid, 0x12));
        res["UiTabHoverBrush"] = Solid(flat ? UiChromeTheme.Darken(skin.FaceMid, 0x0C) : UiChromeTheme.Lighten(skin.FaceMid, 0x0C));
        res["UiTabTextBrush"] = Solid(skin.Text);

        res["UiFaceHeadingEffect"] = skin.HeadingShadow.A == 0
            ? new DropShadowEffect { Opacity = 0, ShadowDepth = 0, BlurRadius = 0 }
            : new DropShadowEffect { Color = Color.FromRgb(skin.HeadingShadow.R, skin.HeadingShadow.G, skin.HeadingShadow.B),
                                     Opacity = skin.HeadingShadow.A / 255.0, ShadowDepth = 1, Direction = 270, BlurRadius = 0 };
        return res;
    }

    /// <summary>The old chrome keys (main window Resources). Same mapping as Stew's "legacy keys, the skin wins".</summary>
    private static void WriteLegacy(ResourceDictionary r, Skin skin)
    {
        r["UiWindowBackgroundBrush"] = Solid(skin.FaceMid);
        r["UiPanelBackgroundBrush"] = Solid(skin.FaceMid);
        r["UiPrimaryTextBrush"] = Solid(skin.Text);
        r["UiMutedTextBrush"] = Solid(skin.Text);
        r["UiAccentBrush"] = Solid(skin.Text);
        r["UiAccentMutedBrush"] = Solid(Color.FromArgb(0x80, skin.Text.R, skin.Text.G, skin.Text.B));
        r["UiButtonFaceBrush"] = Solid(skin.BarMid);
        r["UiButtonHoverBrush"] = Solid(UiChromeTheme.Lighten(skin.BarMid, 0x0E));
        r["UiButtonBorderBrush"] = Solid(Colors.Black);
        r["UiButtonTextBrush"] = Solid(skin.BarText);
        r["UiButtonSelectedBrush"] = Solid(Color.FromRgb(0x2E, 0x8B, 0xFF));
        r["UiButtonSelectedBorderBrush"] = Solid(Colors.Black);
    }

    /// <summary>cmd-109 check box: darker green fill, white tick. Only while a skin is on (Off keeps the Windows box).</summary>
    private static void SetCheckBoxStyle(Application app, Skin? skin)
    {
        if (skin == null)
        {
            if (app.Resources.Contains(typeof(CheckBox))) app.Resources.Remove(typeof(CheckBox));
            return;
        }
        _checkBoxStyle ??= app.TryFindResource("MsccSkinCheckBoxStyle") as Style;
        if (_checkBoxStyle != null) app.Resources[typeof(CheckBox)] = _checkBoxStyle;
    }

    private static SolidColorBrush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    private static Brush FaceBase(Skin skin)
    {
        var b = new RadialGradientBrush { Center = new Point(0.5, 0.3), GradientOrigin = new Point(0.5, 0.22), RadiusX = 0.85, RadiusY = 0.95 };
        b.GradientStops.Add(new GradientStop(skin.FaceTop, 0));
        b.GradientStops.Add(new GradientStop(skin.FaceMid, 0.55));
        b.GradientStops.Add(new GradientStop(skin.FaceBottom, 1));
        b.Freeze();
        return b;
    }

    private static Brush Sheen(byte alpha)
    {
        byte mid = (byte)(alpha * 0x10 / 0x1F);
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        b.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 0xFF, 0xFF, 0xFF), 0));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(mid, 0xFF, 0xFF, 0xFF), 0.006));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0xFF, 0xFF, 0xFF), 0.35));
        b.Freeze();
        return b;
    }

    private static Brush Vignette(byte alpha)
    {
        var b = new RadialGradientBrush { Center = new Point(0.5, 0.45), GradientOrigin = new Point(0.5, 0.45), RadiusX = 0.75, RadiusY = 0.80 };
        b.GradientStops.Add(new GradientStop(Colors.Transparent, 0.6));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 0, 0, 0), 1));
        b.Freeze();
        return b;
    }

    private static Brush Vertical(Color top, Color mid, Color bottom)
    {
        var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        b.GradientStops.Add(new GradientStop(top, 0));
        b.GradientStops.Add(new GradientStop(mid, 0.5));
        b.GradientStops.Add(new GradientStop(bottom, 1));
        b.Freeze();
        return b;
    }

    // Built-in skins: Stew's hex values exactly (Avalonia Skins/SkinManager.cs Build(), 2a1329dc).
    private static Skin[] Build()
    {
        var steel = new Skin
        {
            Name = "Steel", Tag = "Low CPU",
            FaceTop = Skin.Hex("4E5C6D"), FaceMid = Skin.Hex("3E4A58"), FaceBottom = Skin.Hex("262E38"),
            SheenAlpha = 0x1F, VignetteAlpha = 0x59,
            Etch = Skin.Hex("B0141A22"), EtchLight = Skin.Hex("40FFFFFF"),
            Text = Skin.Hex("EEF2F6"), HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"), Ok = Skin.Hex("A8EBC8"),
            BarTop = Skin.Hex("3C424C"), BarMid = Skin.Hex("1C1F24"), BarBottom = Skin.Hex("0B0C0E"),
            BarText = Skin.Hex("F0F0F0"), BarSlotOff = Skin.Hex("3A3D42"),
            WellFill = Skin.Hex("222222"), ValueBox = Skin.Hex("444444"), ValueBoxBorder = Skin.Hex("888888"),
            HoverStops = new[] { Skin.Hex("4A515C"), Skin.Hex("262A31"), Skin.Hex("15171B") },
            PressedStops = new[] { Skin.Hex("101114"), Skin.Hex("1A1D22"), Skin.Hex("24282E") },
        };
        var classic = new Skin
        {
            Name = "Classic", Tag = "Low CPU",
            FaceTop = Skin.Hex("D4D0C8"), FaceMid = Skin.Hex("D4D0C8"), FaceBottom = Skin.Hex("D4D0C8"),
            SheenAlpha = 0, VignetteAlpha = 0,
            Etch = Skin.Hex("FF808080"), EtchLight = Skin.Hex("FFFFFFFF"),
            Text = Skin.Hex("000000"), HeadingShadow = Skin.Hex("00000000"),
            Warn = Skin.Hex("9A5A00"), Ok = Skin.Hex("1E6B3A"),
            BarTop = Skin.Hex("F4F2EC"), BarMid = Skin.Hex("D4D0C8"), BarBottom = Skin.Hex("B4B0A8"),
            BarText = Skin.Hex("000000"), BarSlotOff = Skin.Hex("9A968E"),
            WellFill = Skin.Hex("FFFFFF"), ValueBox = Skin.Hex("FFFFFF"), ValueBoxBorder = Skin.Hex("808080"),
        };
        var dark = new Skin
        {
            Name = "Dark", Tag = "Low CPU",
            FaceTop = Skin.Hex("1E2126"), FaceMid = Skin.Hex("16181C"), FaceBottom = Skin.Hex("0E0F12"),
            SheenAlpha = 0, VignetteAlpha = 0x40,
            Etch = Skin.Hex("FF000000"), EtchLight = Skin.Hex("1AFFFFFF"),
            Text = Skin.Hex("E6E6E6"), HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"), Ok = Skin.Hex("A8EBC8"),
            BarTop = Skin.Hex("2C3036"), BarMid = Skin.Hex("16181C"), BarBottom = Skin.Hex("08090A"),
            BarText = Skin.Hex("E6E6E6"), BarSlotOff = Skin.Hex("2A2C30"),
            WellFill = Skin.Hex("111111"), ValueBox = Skin.Hex("2A2A2A"), ValueBoxBorder = Skin.Hex("666666"),
        };
        var olive = new Skin
        {
            Name = "Olive", Tag = "Low CPU",
            FaceTop = Skin.Hex("5E6B3E"), FaceMid = Skin.Hex("4B5530"), FaceBottom = Skin.Hex("2F361E"),
            SheenAlpha = 0x1F, VignetteAlpha = 0x59,
            Etch = Skin.Hex("B0161A0C"), EtchLight = Skin.Hex("33FFFFFF"),
            Text = Skin.Hex("F2EEDC"), HeadingShadow = Skin.Hex("C0000000"),
            Warn = Skin.Hex("FFD08A"), Ok = Skin.Hex("C8E6A0"),
            BarTop = Skin.Hex("4A4F3A"), BarMid = Skin.Hex("2A2D20"), BarBottom = Skin.Hex("15170F"),
            BarText = Skin.Hex("F0EEDC"), BarSlotOff = Skin.Hex("3B3F2E"),
            WellFill = Skin.Hex("1E2116"), ValueBox = Skin.Hex("3C4030"), ValueBoxBorder = Skin.Hex("8A8F70"),
        };
        return new[] { steel, classic, dark, olive };
    }
}
