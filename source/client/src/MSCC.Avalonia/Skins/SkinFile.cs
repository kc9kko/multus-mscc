using System.Globalization;
using Avalonia.Media;
using MSCC.Avalonia.Controls;
using MSCC.Avalonia.Services;

namespace MSCC.Avalonia.Skins;

/// <summary>One plain-text .skin file per custom skin, next to the ini.</summary>
public static class SkinFile
{
    private static readonly string[] BuiltInNames = { "Steel", "Classic", "Dark", "Olive" };

    public static string Folder =>
        Path.Combine(ClientSettingsStore.ConfigBase, ClientSettingsStore.AppFolderName, "skins");

    public static bool IsBuiltInName(string? name)
    {
        string trimmed = (name ?? "").Trim();
        foreach (string built in BuiltInNames)
        {
            if (string.Equals(built, trimmed, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string BuiltInCanonical(string? name)
    {
        string trimmed = (name ?? "").Trim();
        foreach (string built in BuiltInNames)
        {
            if (string.Equals(built, trimmed, StringComparison.OrdinalIgnoreCase))
                return built;
        }
        return trimmed;
    }

    /// <summary>File stem: keep letters, digits, space, underscore, and hyphen. Empty is rejected.</summary>
    public static string? SanitizeStem(string? name)
    {
        string raw = (name ?? "").Trim();
        if (raw.Length > 32)
            raw = raw[..32];
        var chars = new char[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            bool ok = c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or ' ' or '_' or '-';
            chars[i] = ok ? c : '_';
        }
        string stem = new string(chars).Trim();
        if (stem.Length > 32)
            stem = stem[..32].Trim();
        return stem.Length == 0 ? null : stem;
    }

    public static IReadOnlyList<Skin> LoadAll()
    {
        var found = new List<(string File, Skin Skin)>();
        try
        {
            if (!Directory.Exists(Folder))
                return Array.Empty<Skin>();
            foreach (string path in Directory.GetFiles(Folder, "*.skin").OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var skin = ReadOne(path);
                    if (skin == null || IsBuiltInName(skin.Name))
                        continue;
                    if (found.Any(f => string.Equals(f.Skin.Name, skin.Name, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    found.Add((path, skin));
                }
                catch
                {
                    // A bad file is skipped. The editor still opens.
                }
            }
        }
        catch
        {
            return Array.Empty<Skin>();
        }

        return found
            .Select(f => f.Skin)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool TrySave(Skin skin, out string? error)
    {
        error = null;
        try
        {
            string? stem = SanitizeStem(skin.Name);
            if (stem == null)
            {
                error = "Pick a name.";
                return false;
            }
            if (IsBuiltInName(skin.Name))
            {
                error = $"\"{BuiltInCanonical(skin.Name)}\" is a built-in name. Pick another.";
                return false;
            }

            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, stem + ".skin");
            if (!TryWrite(path, skin, out error))
                return false;
            RemoveOtherFilesWithSameName(path, skin.Name);
            return true;
        }
        catch (Exception ex)
        {
            error = OneLine(ex.Message);
            return false;
        }
    }

    /// <summary>Atomic write of the skin text to any path. Does not touch the skins folder list.</summary>
    public static bool TryWrite(string path, Skin skin, out string? error)
    {
        error = null;
        string? tmp = null;
        try
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Could not save the skin.";
                return false;
            }
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            tmp = path + ".tmp";
            File.WriteAllText(tmp, Format(skin));
            File.Move(tmp, path, overwrite: true);
            tmp = null;
            return true;
        }
        catch (Exception ex)
        {
            error = OneLine(ex.Message);
            if (tmp != null)
            {
                try { File.Delete(tmp); } catch { /* leave nothing behind */ }
            }
            return false;
        }
    }

    /// <summary>Delete every skins-folder file whose NAME matches. A missing file is success.</summary>
    public static bool TryDelete(string name, out string? error)
    {
        error = null;
        try
        {
            if (!Directory.Exists(Folder))
                return true;
            foreach (string path in Directory.GetFiles(Folder, "*.skin"))
            {
                Skin? other = null;
                try { other = ReadOne(path); }
                catch { continue; }
                if (other != null && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase))
                    File.Delete(path);
            }
            return true;
        }
        catch (Exception ex)
        {
            error = OneLine(ex.Message);
            return false;
        }
    }

    /// <summary>First skins-folder file whose NAME matches, in file-name order.</summary>
    public static string? FindFile(string name)
    {
        try
        {
            if (!Directory.Exists(Folder) || string.IsNullOrWhiteSpace(name))
                return null;
            foreach (string path in Directory.GetFiles(Folder, "*.skin").OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase))
            {
                Skin? skin = null;
                try { skin = ReadOne(path); }
                catch { continue; }
                if (skin != null && string.Equals(skin.Name, name, StringComparison.OrdinalIgnoreCase))
                    return path;
            }
        }
        catch
        {
            return null;
        }
        return null;
    }

    public static SkinFileRead? TryRead(string path, out string? error)
    {
        error = null;
        try
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Could not read the skin file.";
                return null;
            }
            string stem = Path.GetFileNameWithoutExtension(path);
            return TryParse(File.ReadAllLines(path), stem, out error);
        }
        catch (Exception ex)
        {
            error = OneLine(ex.Message, "Could not read the skin file.");
            return null;
        }
    }

    public static SkinFileRead? TryParse(IEnumerable<string> lines, string fallbackName, out string? error)
    {
        error = null;
        try
        {
            var parsed = ParseCore(lines, fallbackName, warn: true);
            var skin = WithParsedSpectrum(
                SkinDerive.FromRoles(parsed.Name, parsed.Face, parsed.Text, parsed.Button, parsed.Backlight),
                parsed);
            return new SkinFileRead(skin, parsed.Warnings);
        }
        catch (Exception ex)
        {
            error = OneLine(ex.Message, "Could not read the skin file.");
            return null;
        }
    }

    /// <summary>Built-in names become "&lt;Name&gt; (imported)". Other names are trimmed to 32 characters.</summary>
    public static string WithImportedSuffix(string name)
    {
        string trimmed = TrimName(name);
        if (!IsBuiltInName(trimmed))
            return trimmed;
        const string suffix = " (imported)";
        string canonical = BuiltInCanonical(trimmed);
        int room = 32 - suffix.Length;
        if (canonical.Length > room)
            canonical = canonical[..Math.Max(0, room)].TrimEnd();
        return canonical + suffix;
    }

    /// <summary>First unused "&lt;name&gt; 2", "&lt;name&gt; 3", … The base is trimmed so the result fits in 32 characters.</summary>
    public static string NextCopyName(string name, IEnumerable<string> existing)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (existing != null)
        {
            foreach (string item in existing)
            {
                string t = (item ?? "").Trim();
                if (t.Length > 0)
                    used.Add(t);
            }
        }
        string baseName = TrimName(name);
        if (baseName.Length == 0)
            baseName = "Custom";
        for (int n = 2; n < 10000; n++)
        {
            string suffix = " " + n.ToString(CultureInfo.InvariantCulture);
            int room = 32 - suffix.Length;
            string stem = baseName;
            if (room < 1)
                room = 1;
            if (stem.Length > room)
                stem = stem[..room].TrimEnd();
            string candidate = (stem + suffix).Trim();
            if (candidate.Length > 32)
                candidate = candidate[..32].Trim();
            if (candidate.Length == 0 || used.Contains(candidate))
                continue;
            return candidate;
        }
        return baseName;
    }

    private static void RemoveOtherFilesWithSameName(string keptPath, string name)
    {
        try
        {
            foreach (string path in Directory.GetFiles(Folder, "*.skin"))
            {
                if (string.Equals(path, keptPath, StringComparison.OrdinalIgnoreCase))
                    continue;
                var other = ReadOne(path);
                if (other != null && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase))
                    File.Delete(path);
            }
        }
        catch
        {
            // The new file is already in place.
        }
    }

    private static Skin? ReadOne(string path)
    {
        string fileStem = Path.GetFileNameWithoutExtension(path);
        var parsed = ParseCore(File.ReadAllLines(path), fileStem, warn: false);
        string name = parsed.SawName ? parsed.Name : fileStem.Trim();
        if (name.Length > 32)
            name = name[..32].Trim();
        if (name.Length == 0)
            return null;
        return WithParsedSpectrum(
            SkinDerive.FromRoles(name, parsed.Face, parsed.Text, parsed.Button, parsed.Backlight),
            parsed);
    }

    private static ParsedSkin ParseCore(IEnumerable<string> lines, string? fallbackName, bool warn)
    {
        var parsed = new ParsedSkin();
        bool faceKey = false, textKey = false, buttonKey = false, lightKey = false;
        foreach (string raw in lines)
        {
            string line = (raw ?? "").Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;
            int eq = line.IndexOf('=');
            if (eq <= 0)
                continue;
            string key = line[..eq].Trim();
            string val = line[(eq + 1)..].Trim();
            if (key.Equals("NAME", StringComparison.OrdinalIgnoreCase))
            {
                string n = TrimName(val);
                if (n.Length > 0)
                {
                    parsed.Name = n;
                    parsed.SawName = true;
                }
            }
            else if (key.Equals("FACE", StringComparison.OrdinalIgnoreCase))
            {
                faceKey = true;
                if (TryHex(val, out var c))
                {
                    parsed.Face = c;
                    parsed.FaceOk = true;
                }
            }
            else if (key.Equals("TEXT", StringComparison.OrdinalIgnoreCase))
            {
                textKey = true;
                if (TryHex(val, out var c))
                {
                    parsed.Text = c;
                    parsed.TextOk = true;
                }
            }
            else if (key.Equals("BUTTON", StringComparison.OrdinalIgnoreCase))
            {
                buttonKey = true;
                if (TryHex(val, out var c))
                {
                    parsed.Button = c;
                    parsed.ButtonOk = true;
                }
            }
            else if (key.Equals("BACKLIGHT_PERCENT", StringComparison.OrdinalIgnoreCase))
            {
                lightKey = true;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int p))
                {
                    parsed.Backlight = p;
                    parsed.LightOk = true;
                }
            }
            else if (key.Equals("SPECTRUM_BACKGROUND", StringComparison.OrdinalIgnoreCase))
            {
                if (TrySpectrumBackground(val, out string canonical))
                    parsed.SpectrumBackground = canonical;
                else if (warn)
                    parsed.Warnings.Add("SPECTRUM_BACKGROUND was not a valid color; left unchanged.");
            }
            else if (key.Equals("SPECTRUM_BACKGROUND_RGB", StringComparison.OrdinalIgnoreCase))
            {
                if (TryHex(val, out Color rgb))
                    parsed.SpectrumBackgroundRgb = Hex(rgb);
                else if (warn)
                    parsed.Warnings.Add("SPECTRUM_BACKGROUND_RGB was not a valid color; left unchanged.");
            }
            else if (key.Equals("SPECTRUM_FILL", StringComparison.OrdinalIgnoreCase))
            {
                if (TrySpectrumFill(val, out string canonical))
                    parsed.SpectrumFill = canonical;
                else if (warn)
                    parsed.Warnings.Add("SPECTRUM_FILL was not a valid color; left unchanged.");
            }
            else if (key.Equals("SPECTRUM_LINE", StringComparison.OrdinalIgnoreCase))
            {
                if (TrySpectrumLine(val, out string canonical))
                    parsed.SpectrumLine = canonical;
                else if (warn)
                    parsed.Warnings.Add("SPECTRUM_LINE was not a valid color; left unchanged.");
            }
            else if (key.Equals("WF_PALETTE", StringComparison.OrdinalIgnoreCase))
            {
                if (TryWaterfallPalette(val, out string canonical))
                    parsed.WfPalette = canonical;
                else if (warn)
                    parsed.Warnings.Add("WF_PALETTE was not a valid palette; left unchanged.");
            }
            // TAG and unknown keys are ignored. Custom skins are Low CPU.
            // A missing spectrum key stays absent. Do not fill BLACK, SCOPE, or Enhanced.
        }

        if (!parsed.SawName)
        {
            string fallback = TrimName(fallbackName);
            if (fallback.Length == 0)
                fallback = "Imported";
            parsed.Name = fallback;
            if (warn)
                parsed.Warnings.Add("NAME was missing; used \"" + fallback + "\".");
        }
        if (warn && !parsed.FaceOk)
        {
            parsed.Warnings.Add(faceKey
                ? "FACE was not a valid color; used Steel's #3E4A58."
                : "FACE was missing; used Steel's #3E4A58.");
        }
        if (warn && !parsed.TextOk)
        {
            parsed.Warnings.Add(textKey
                ? "TEXT was not a valid color; used Steel's #EEF2F6."
                : "TEXT was missing; used Steel's #EEF2F6.");
        }
        if (warn && !parsed.ButtonOk)
        {
            parsed.Warnings.Add(buttonKey
                ? "BUTTON was not a valid color; used Steel's #1C1F24."
                : "BUTTON was missing; used Steel's #1C1F24.");
        }
        if (warn && !parsed.LightOk)
        {
            parsed.Warnings.Add(lightKey
                ? "BACKLIGHT_PERCENT was not a valid number; used Steel's 100."
                : "BACKLIGHT_PERCENT was missing; used Steel's 100.");
        }
        return parsed;
    }

    public static bool TrySpectrumBackground(string? value, out string canonical) =>
        TryNamed(value, UiChromeTheme.SpectrumBackgroundNames, out canonical);

    public static bool TrySpectrumFill(string? value, out string canonical) =>
        TryNamed(value, UiChromeTheme.SpectrumFillNames, out canonical);

    public static bool TrySpectrumLine(string? value, out string canonical) =>
        TryNamed(value, UiChromeTheme.SpectrumLineNames, out canonical);

    /// <summary>
    /// Canonical palette name, or false. Unknown text is not turned into Enhanced.
    /// </summary>
    public static bool TryWaterfallPalette(string? value, out string canonical)
    {
        canonical = "";
        if (string.IsNullOrWhiteSpace(value))
            return false;
        string trimmed = value.Trim();
        foreach (string name in WaterfallPalettes.Names)
        {
            if (string.Equals(name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                canonical = name;
                return true;
            }
        }

        string upper = trimmed.Replace(" ", "", StringComparison.Ordinal)
            .Replace("-", "", StringComparison.Ordinal)
            .ToUpperInvariant();
        canonical = upper switch
        {
            "RED/YELLOW" or "REDYELLOW" or "ORIGINAL" => "Red/Yellow",
            "ENHANCED" => "Enhanced",
            "SPECTRAN" => "Spectran",
            "BLACKWHITE" or "BLACK/WHITE" or "GRAYSCALE" or "GREYSCALE" => "BlackWhite",
            _ => "",
        };
        return canonical.Length > 0;
    }

    public static string Format(Skin skin)
    {
        int bl = skin.BacklightPercent ?? 100;
        var lines = new List<string>
        {
            "# MSCC-AV skin",
            "NAME=" + skin.Name.Trim(),
            "TAG=LowCPU",
            "FACE=" + Hex(skin.RoleFace),
            "TEXT=" + Hex(skin.RoleText),
            "BUTTON=" + Hex(skin.RoleButton),
            "BACKLIGHT_PERCENT=" + bl.ToString(CultureInfo.InvariantCulture),
        };
        if (skin.SpectrumBackground != null)
            lines.Add("SPECTRUM_BACKGROUND=" + skin.SpectrumBackground);
        if (skin.SpectrumBackgroundRgb != null)
            lines.Add("SPECTRUM_BACKGROUND_RGB=" + skin.SpectrumBackgroundRgb);
        if (skin.SpectrumFill != null)
            lines.Add("SPECTRUM_FILL=" + skin.SpectrumFill);
        if (skin.SpectrumLine != null)
            lines.Add("SPECTRUM_LINE=" + skin.SpectrumLine);
        if (skin.WfPalette != null)
            lines.Add("WF_PALETTE=" + skin.WfPalette);
        lines.Add("");
        return string.Join("\n", lines);
    }

    private static Skin WithParsedSpectrum(Skin skin, ParsedSkin parsed) =>
        skin.WithSpectrumColors(
            parsed.SpectrumBackground,
            parsed.SpectrumBackgroundRgb,
            parsed.SpectrumFill,
            parsed.SpectrumLine,
            parsed.WfPalette);

    private static bool TryNamed(string? value, string[] names, out string canonical)
    {
        canonical = "";
        string trimmed = (value ?? "").Trim();
        if (trimmed.Length == 0)
            return false;
        foreach (string name in names)
        {
            if (string.Equals(name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                canonical = name;
                return true;
            }
        }
        return false;
    }

    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static bool TryHex(string? text, out Color color)
    {
        color = default;
        string hex = (text ?? "").Trim();
        if (hex.StartsWith('#'))
            hex = hex[1..];
        if (hex.Length != 6)
            return false;
        try
        {
            color = Skin.Hex(hex);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string TrimName(string? name)
    {
        string n = (name ?? "").Replace("\r", "").Replace("\n", "").Trim();
        if (n.Length > 32)
            n = n[..32].Trim();
        return n;
    }

    private static string OneLine(string message, string fallback = "Could not save the skin.")
    {
        string line = (message ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return line.Length == 0 ? fallback : line;
    }

    private sealed class ParsedSkin
    {
        public string Name = "";
        public bool SawName;
        public Color Face = Skin.Hex("3E4A58");
        public Color Text = Skin.Hex("EEF2F6");
        public Color Button = Skin.Hex("1C1F24");
        public int Backlight = 100;
        public bool FaceOk;
        public bool TextOk;
        public bool ButtonOk;
        public bool LightOk;
        public string? SpectrumBackground;
        public string? SpectrumBackgroundRgb;
        public string? SpectrumFill;
        public string? SpectrumLine;
        public string? WfPalette;
        public List<string> Warnings { get; } = new();
    }
}

/// <summary>A readable .skin file. Missing keys are filled from Steel and listed in <see cref="Warnings"/>.</summary>
public sealed class SkinFileRead
{
    public SkinFileRead(Skin skin, IReadOnlyList<string> warnings)
    {
        Skin = skin;
        Warnings = warnings;
    }

    public Skin Skin { get; }
    public IReadOnlyList<string> Warnings { get; }
}
