using System;
using System.Windows;
using System.Windows.Media;

namespace MSCC.Wpf;

/// <summary>
/// TINT for the backlit VFO and meter faces (Settings -> UI Appearance, 2026-11-28).
/// Offset 0..359 degrees round the colour wheel from today's amber. Each tinted colour keeps its
/// own saturation and lightness and only turns its hue, so 0 = the original colours exactly and the
/// dark ink stays readable on every tint. Red fault text, the active-VFO dot, the RIT text and the
/// peak needle are not tinted.
/// </summary>
public static class LcdTint
{
    // Original amber colours (App.xaml UiVfo* brushes and the meter ink).
    private static readonly Color LcdCentre = Color.FromRgb(0xFF, 0xF4, 0xC4);
    private static readonly Color LcdEdge = Color.FromRgb(0xE3, 0xCF, 0x7C);
    private static readonly Color DigitC = Color.FromRgb(0x1E, 0x1C, 0x12);    // digits, mode, meter strong ink
    private static readonly Color DigitHzC = Color.FromRgb(0x3C, 0x38, 0x24);  // Hz digits, meter ink
    private static readonly Color LabelC = Color.FromRgb(0x5A, 0x54, 0x38);    // VFO labels, S-METER / ALC legend
    private static readonly Color StripTextC = Color.FromRgb(0x2A, 0x28, 0x1A);
    private static readonly Color InkArcC = Color.FromRgb(0x6A, 0x64, 0x48);

    public static int Offset { get; private set; }

    public static Brush InkStrong { get; private set; } = Solid(DigitC);
    public static Brush Ink { get; private set; } = Solid(DigitHzC);
    public static Brush InkArc { get; private set; } = Solid(InkArcC);
    public static Brush Legend { get; private set; } = Solid(LabelC);

    /// <summary>Raised after the colours change; the meters rebuild their faces.</summary>
    public static event EventHandler? Changed;

    /// <summary>Colour of the face centre for a given offset (Settings swatch).</summary>
    public static Color FaceColor(int offset) => Rotate(LcdCentre, offset);

    public static void Apply(int offset)
    {
        offset = ((offset % 360) + 360) % 360;
        Offset = offset;

        InkStrong = Solid(Rotate(DigitC, offset));
        Ink = Solid(Rotate(DigitHzC, offset));
        InkArc = Solid(Rotate(InkArcC, offset));
        Legend = Solid(Rotate(LabelC, offset));

        var res = Application.Current?.Resources;
        if (res != null)
        {
            var lcd = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.4),
                GradientOrigin = new Point(0.5, 0.4),
                RadiusX = 0.7,
                RadiusY = 0.7
            };
            lcd.GradientStops.Add(new GradientStop(Rotate(LcdCentre, offset), 0));
            lcd.GradientStops.Add(new GradientStop(Rotate(LcdEdge, offset), 1));
            lcd.Freeze();
            res["UiVfoLcdBrush"] = lcd;
            res["UiVfoDigitBrush"] = InkStrong;
            res["UiVfoModeBrush"] = InkStrong;
            res["UiVfoDigitHzBrush"] = Ink;
            res["UiVfoLabelBrush"] = Legend;
            res["UiVfoStripTextBrush"] = Solid(Rotate(StripTextC, offset));
        }
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static Brush Solid(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static Color Rotate(Color c, int offset)
    {
        if (offset == 0) return c;
        RgbToHsl(c, out double h, out double s, out double l);
        h = (h + offset) % 360.0;
        return HslToRgb(h, s, l);
    }

    private static void RgbToHsl(Color c, out double h, out double s, out double l)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2;
        double d = max - min;
        if (d < 1e-9) { h = 0; s = 0; return; }
        s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        if (max == r) h = ((g - b) / d + (g < b ? 6 : 0)) * 60;
        else if (max == g) h = ((b - r) / d + 2) * 60;
        else h = ((r - g) / d + 4) * 60;
    }

    private static Color HslToRgb(double h, double s, double l)
    {
        double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        double p = 2 * l - q;
        double hk = h / 360.0;
        byte Ch(double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            double v = t < 1.0 / 6 ? p + (q - p) * 6 * t
                     : t < 0.5 ? q
                     : t < 2.0 / 3 ? p + (q - p) * (2.0 / 3 - t) * 6
                     : p;
            return (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
        }
        return Color.FromRgb(Ch(hk + 1.0 / 3), Ch(hk), Ch(hk - 1.0 / 3));
    }
}
