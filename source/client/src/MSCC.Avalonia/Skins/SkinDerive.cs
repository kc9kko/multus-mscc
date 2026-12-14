using Avalonia.Media;
using MSCC.Avalonia.Controls;

namespace MSCC.Avalonia.Skins;

/// <summary>
/// Three role colors become a full custom skin. Built-ins stay hand-written.
/// HSB is HSV: H 0–360, S and B 0–100.
/// </summary>
public static class SkinDerive
{
    public readonly record struct Hsb(double H, double S, double B);

    public static Skin FromRoles(string name, Color face, Color text, Color button, int backlight)
    {
        double l = RelativeLuminance(face);
        var faceHsb = ToHsb(face);
        double v = faceHsb.B / 100.0;
        bool flat = l >= 0.35;

        Color faceTop, faceBottom, etch, etchLight, heading, warn, ok, well, valueBox, valueBorder;
        byte sheen, vignette;
        if (flat)
        {
            faceTop = face;
            faceBottom = face;
            sheen = 0;
            vignette = 0;
            var etchRgb = WithBrightness(face, v * 0.62);
            etch = Color.FromRgb(etchRgb.R, etchRgb.G, etchRgb.B);
            etchLight = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
            heading = Color.FromArgb(0x00, 0, 0, 0);
            warn = Skin.Hex("9A5A00");
            ok = Skin.Hex("1E6B3A");
            well = Skin.Hex("FFFFFF");
            valueBox = Skin.Hex("FFFFFF");
            valueBorder = Skin.Hex("808080");
        }
        else
        {
            faceTop = WithBrightness(face, Math.Min(1.0, v * 1.25));
            faceBottom = WithBrightness(face, v * 0.64);
            sheen = 0x1F;
            vignette = v < 0.15 ? (byte)0x40 : (byte)0x59;
            var etchRgb = WithBrightness(face, v * 0.35);
            etch = Color.FromArgb(0xB0, etchRgb.R, etchRgb.G, etchRgb.B);
            etchLight = v < 0.15 ? Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF);
            heading = Color.FromArgb(0xC0, 0, 0, 0);
            warn = Skin.Hex("FFD08A");
            ok = Skin.Hex("A8EBC8");
            well = v >= 0.25 ? Skin.Hex("222222") : Skin.Hex("111111");
            valueBox = UiChromeTheme.Lighten(well, 0x22);
            valueBorder = UiChromeTheme.Lighten(valueBox, 0x44);
        }

        var btnHsb = ToHsb(button);
        double vb = btnHsb.B / 100.0;
        bool darkButton = vb < 0.5;
        double topV = darkButton
            ? Math.Min(1.0, vb * 2.0 + 0.02)
            : vb + (1.0 - vb) * 0.6;
        double botV = darkButton ? vb * 0.45 : vb * 0.85;
        Color barTop = WithBrightness(button, topV);
        Color barBottom = WithBrightness(button, botV);
        bool lightText = RelativeLuminance(button) < 0.4;
        Color barText = lightText ? Skin.Hex("F0F0F0") : Skin.Hex("000000");
        Color slot = darkButton
            ? UiChromeTheme.Lighten(button, 0x1E)
            : UiChromeTheme.Darken(button, 0x3A);

        int bl = SnapBacklight(backlight);
        return new Skin
        {
            Name = name,
            Tag = "Low CPU",
            FaceTop = faceTop,
            FaceMid = face,
            FaceBottom = faceBottom,
            SheenAlpha = sheen,
            VignetteAlpha = vignette,
            Etch = etch,
            EtchLight = etchLight,
            Text = text,
            HeadingShadow = heading,
            Warn = warn,
            Ok = ok,
            BarTop = barTop,
            BarMid = button,
            BarBottom = barBottom,
            BarText = barText,
            BarSlotOff = slot,
            WellFill = well,
            ValueBox = valueBox,
            ValueBoxBorder = valueBorder,
            IsCustom = true,
            BacklightPercent = bl,
        };
    }

    public static double Contrast(Color a, Color b)
    {
        double l1 = RelativeLuminance(a);
        double l2 = RelativeLuminance(b);
        double hi = Math.Max(l1, l2);
        double lo = Math.Min(l1, l2);
        return (hi + 0.05) / (lo + 0.05);
    }

    public static double RelativeLuminance(Color c)
    {
        static double Lin(byte ch)
        {
            double s = ch / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    public static Hsb ToHsb(Color c)
    {
        double r = c.R / 255.0;
        double g = c.G / 255.0;
        double b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double d = max - min;
        double h = 0;
        if (d > 1e-9)
        {
            if (max == r)
                h = (g - b) / d + (g < b ? 6 : 0);
            else if (max == g)
                h = (b - r) / d + 2;
            else
                h = (r - g) / d + 4;
            h *= 60;
            if (h >= 360)
                h -= 360;
        }

        double s = max <= 0 ? 0 : d / max;
        return new Hsb(h, s * 100.0, max * 100.0);
    }

    public static Color FromHsb(double h, double s, double b)
    {
        s = Math.Clamp(s, 0, 100) / 100.0;
        b = Math.Clamp(b, 0, 100) / 100.0;
        h %= 360;
        if (h < 0)
            h += 360;

        double r, g, bl;
        if (s <= 0)
        {
            r = g = bl = b;
        }
        else
        {
            double c = b * s;
            double x = c * (1 - Math.Abs(h / 60.0 % 2 - 1));
            double m = b - c;
            (r, g, bl) = (int)(h / 60.0) switch
            {
                0 => (c, x, 0.0),
                1 => (x, c, 0.0),
                2 => (0.0, c, x),
                3 => (0.0, x, c),
                4 => (x, 0.0, c),
                _ => (c, 0.0, x),
            };
            r += m;
            g += m;
            bl += m;
        }

        return Color.FromRgb(ToByte(r), ToByte(g), ToByte(bl));
    }

    public static int SnapBacklight(int value)
    {
        int snapped = (int)(Math.Round(value / 5.0, MidpointRounding.AwayFromZero) * 5);
        return Math.Clamp(snapped, 20, 100);
    }

    private static Color WithBrightness(Color c, double v01)
    {
        var hsb = ToHsb(c);
        return FromHsb(hsb.H, hsb.S, Math.Clamp(v01, 0, 1) * 100.0);
    }

    private static byte ToByte(double channel) =>
        (byte)Math.Clamp((int)Math.Round(channel * 255.0, MidpointRounding.AwayFromZero), 0, 255);
}
