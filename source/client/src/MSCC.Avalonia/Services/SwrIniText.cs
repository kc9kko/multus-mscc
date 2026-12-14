using System.Text;

namespace MSCC.Avalonia.Services;

/// <summary>
/// Edits SWR_METER_TO_GUI and SWR_METER_IP in an mscc.ini string.
/// Does not change SWR_METER= or SWR_METER_PORT=. No files and no OS types.
/// </summary>
public static class SwrIniText
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public readonly record struct TextResult(string Text, bool Changed, bool SwrMeterOff);

    public readonly record struct ByteResult(byte[] Bytes, bool Changed, bool SwrMeterOff);

    /// <summary>
    /// Set SWR_METER_TO_GUI=1; and SWR_METER_IP to <paramref name="meterIp"/>
    /// (empty writes SWR_METER_IP=;). SWR_METER= is left as it is. SwrMeterOff is
    /// true when that line's value is 0. Other keys, order, and line endings stay.
    /// </summary>
    public static TextResult Apply(string? text, string? meterIp)
    {
        string source = text ?? "";
        string ipValue = "SWR_METER_IP=" + Sanitize(meterIp) + ";";
        const string guiValue = "SWR_METER_TO_GUI=1;";
        var lines = SplitLines(source);
        bool sawGui = false;
        bool sawIp = false;
        bool meterOff = false;
        for (int i = 0; i < lines.Count; i++)
        {
            string content = lines[i].Text;
            if (content.StartsWith("SWR_METER_TO_GUI=", StringComparison.Ordinal))
            {
                sawGui = true;
                if (!string.Equals(content, guiValue, StringComparison.Ordinal))
                    lines[i] = lines[i] with { Text = guiValue };
            }
            else if (content.StartsWith("SWR_METER_IP=", StringComparison.Ordinal))
            {
                sawIp = true;
                if (!string.Equals(content, ipValue, StringComparison.Ordinal))
                    lines[i] = lines[i] with { Text = ipValue };
            }
            else if (content.StartsWith("SWR_METER_", StringComparison.Ordinal))
            {
                // Longer key (SWR_METER_PORT and anything else). Do not treat it as SWR_METER=.
            }
            else if (content.StartsWith("SWR_METER=", StringComparison.Ordinal))
            {
                if (IsMeterOff(content))
                    meterOff = true;
            }
        }

        string newline = NewLineStyle(lines);
        if (!sawGui)
            lines.Add(new IniLine(guiValue, newline));
        if (!sawIp)
            lines.Add(new IniLine(ipValue, newline));

        string updated = JoinLines(lines, newline);
        bool changed = !string.Equals(updated, source, StringComparison.Ordinal);
        return new TextResult(updated, changed, meterOff);
    }

    /// <summary>Same edit as <see cref="Apply"/>, keeping a UTF-8 BOM if the bytes had one.</summary>
    public static ByteResult ApplyBytes(byte[] original, string? meterIp)
    {
        original ??= Array.Empty<byte>();
        bool hadBom = original.Length >= 3
            && original[0] == 0xEF && original[1] == 0xBB && original[2] == 0xBF;
        string text = hadBom
            ? Utf8NoBom.GetString(original, 3, original.Length - 3)
            : Utf8NoBom.GetString(original);
        TextResult edited = Apply(text, meterIp);
        byte[] body = Utf8NoBom.GetBytes(edited.Text);
        if (!hadBom)
            return new ByteResult(body, edited.Changed, edited.SwrMeterOff);

        var withBom = new byte[body.Length + 3];
        withBom[0] = 0xEF;
        withBom[1] = 0xBB;
        withBom[2] = 0xBF;
        Buffer.BlockCopy(body, 0, withBom, 3, body.Length);
        return new ByteResult(withBom, edited.Changed, edited.SwrMeterOff);
    }

    public static string Sanitize(string? meterIp)
    {
        if (string.IsNullOrWhiteSpace(meterIp))
            return "";
        var sb = new StringBuilder(meterIp.Trim().Length);
        foreach (char c in meterIp.Trim())
        {
            if (c == ';' || c == '\r' || c == '\n')
                continue;
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static bool IsMeterOff(string content)
    {
        string rest = content["SWR_METER=".Length..].Trim();
        int semi = rest.IndexOf(';');
        if (semi >= 0)
            rest = rest[..semi].Trim();
        return rest == "0";
    }

    private readonly record struct IniLine(string Text, string Ending);

    private static List<IniLine> SplitLines(string text)
    {
        var lines = new List<IniLine>();
        int i = 0;
        while (i < text.Length)
        {
            int start = i;
            while (i < text.Length && text[i] != '\n' && text[i] != '\r')
                i++;
            string content = text[start..i];
            string ending = "";
            if (i < text.Length && text[i] == '\r')
            {
                ending = "\r";
                i++;
            }
            if (i < text.Length && text[i] == '\n')
            {
                ending += "\n";
                i++;
            }
            lines.Add(new IniLine(content, ending));
        }
        return lines;
    }

    private static string NewLineStyle(List<IniLine> lines)
    {
        foreach (IniLine line in lines)
        {
            if (line.Ending.Contains('\r'))
                return "\r\n";
        }
        return "\n";
    }

    private static string JoinLines(List<IniLine> lines, string newline)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0 && lines[i - 1].Ending.Length == 0)
                sb.Append(newline);
            sb.Append(lines[i].Text);
            sb.Append(lines[i].Ending);
        }
        return sb.ToString();
    }
}
