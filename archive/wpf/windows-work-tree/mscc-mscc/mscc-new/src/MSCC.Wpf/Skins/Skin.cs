using System.Windows.Media;

namespace MSCC.Wpf.Skins;

/// <summary>One built-in faceplate. Colors are the §4 roles. Overrides replace a derived brush.</summary>
public sealed class Skin
{
    public required string Name { get; init; }
    public required string Tag { get; init; }
    public required Color FaceTop { get; init; }
    public required Color FaceMid { get; init; }
    public required Color FaceBottom { get; init; }
    public byte SheenAlpha { get; init; }
    public byte VignetteAlpha { get; init; }
    public required Color Etch { get; init; }
    public required Color EtchLight { get; init; }
    public required Color Text { get; init; }
    public required Color HeadingShadow { get; init; }
    public required Color Warn { get; init; }
    public required Color Ok { get; init; }
    public required Color BarTop { get; init; }
    public required Color BarMid { get; init; }
    public required Color BarBottom { get; init; }
    public required Color BarText { get; init; }
    public required Color BarSlotOff { get; init; }
    public required Color WellFill { get; init; }
    public required Color ValueBox { get; init; }
    public required Color ValueBoxBorder { get; init; }

    /// <summary>Exact hover stops (top, mid, bottom). Null uses each bar stop lifted by 0x0E.</summary>
    public Color[]? HoverStops { get; init; }

    /// <summary>Exact pressed stops. Null reverses the bar and darkens each stop by 0x18.</summary>
    public Color[]? PressedStops { get; init; }

    /// <summary>Solid resource key to color. Applied after the derived brushes.</summary>
    public Dictionary<string, Color> Overrides { get; init; } = new();

    /// <summary>True for a skin loaded from a .skin file. Built-ins stay false.</summary>
    public bool IsCustom { get; init; }

    /// <summary>Backlight saved with a custom skin. Null on a built-in.</summary>
    public int? BacklightPercent { get; init; }

    // Spectrum colours + waterfall palette (port of Stew's Avalonia cmd-122, 7328d19e).
    // Optional. Null means the key is not in the file. Never a stand-in default.
    public string? SpectrumBackground { get; init; }
    public string? SpectrumBackgroundRgb { get; init; }
    public string? SpectrumFill { get; init; }
    public string? SpectrumLine { get; init; }
    /// <summary>One live waterfall palette (WF_PALETTE). Not the per-bank keys.</summary>
    public string? WfPalette { get; init; }

    public bool HasSpectrumKeys =>
        SpectrumBackground != null
        || SpectrumBackgroundRgb != null
        || SpectrumFill != null
        || SpectrumLine != null
        || WfPalette != null;

    /// <summary>Same face, with the five colour keys replaced. Null leaves that key off the file.</summary>
    public Skin WithSpectrumColors(string? background, string? backgroundRgb, string? fill, string? line, string? palette) => new()
    {
        Name = Name,
        Tag = Tag,
        FaceTop = FaceTop,
        FaceMid = FaceMid,
        FaceBottom = FaceBottom,
        SheenAlpha = SheenAlpha,
        VignetteAlpha = VignetteAlpha,
        Etch = Etch,
        EtchLight = EtchLight,
        Text = Text,
        HeadingShadow = HeadingShadow,
        Warn = Warn,
        Ok = Ok,
        BarTop = BarTop,
        BarMid = BarMid,
        BarBottom = BarBottom,
        BarText = BarText,
        BarSlotOff = BarSlotOff,
        WellFill = WellFill,
        ValueBox = ValueBox,
        ValueBoxBorder = ValueBoxBorder,
        HoverStops = HoverStops,
        PressedStops = PressedStops,
        Overrides = new Dictionary<string, Color>(Overrides),
        IsCustom = IsCustom,
        BacklightPercent = BacklightPercent,
        SpectrumBackground = background,
        SpectrumBackgroundRgb = backgroundRgb,
        SpectrumFill = fill,
        SpectrumLine = line,
        WfPalette = palette,
    };

    /// <summary>Copy of this skin's five colour keys onto another skin (export / import).</summary>
    public Skin CopySpectrumTo(Skin target) =>
        HasSpectrumKeys ? target.WithSpectrumColors(SpectrumBackground, SpectrumBackgroundRgb, SpectrumFill, SpectrumLine, WfPalette) : target;

    public Color RoleFace => FaceMid;
    public Color RoleText => Text;
    public Color RoleButton => BarMid;

    public static Color Hex(string hex)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 6)
            return Color.FromRgb(
                Convert.ToByte(hex[..2], 16),
                Convert.ToByte(hex[2..4], 16),
                Convert.ToByte(hex[4..6], 16));
        if (hex.Length == 8)
            return Color.FromArgb(
                Convert.ToByte(hex[..2], 16),
                Convert.ToByte(hex[2..4], 16),
                Convert.ToByte(hex[4..6], 16),
                Convert.ToByte(hex[6..8], 16));
        throw new FormatException(hex);
    }
}
