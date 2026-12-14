namespace MSCC.Avalonia.Services;

/// <summary>
/// First-launch copy of existing settings into the MSCC-AV folders.
/// Copy only: never overwrites a destination file and never changes the source.
/// The file list stays in step with the MSCC-AV tools/Import-FromMsccNet9.ps1.
/// </summary>
public static class WindowsSettingsMigration
{
    /// <summary>Folder name of the previous install's server config. This class is the only place that names it.</summary>
    private const string LegacyServerFolderName = "MSCC-NET9";

    /// <summary>Folder name of the previous install's client config. This class is the only place that names it.</summary>
    private const string LegacyClientFolderName = "MSCC";

    /// <summary>Same 26 names as $iniNames in the MSCC-AV tools/Import-FromMsccNet9.ps1.</summary>
    public static readonly string[] ServerIniNames =
    {
        "amp-cal-status.ini",
        "amplifier.ini",
        "amplifier_cal.ini",
        "comm-port.ini",
        "cw.ini",
        "digital-microphone.ini",
        "digital-speaker.ini",
        "freq_cal.ini",
        "i2c.ini",
        "iq.ini",
        "Last_used.ini",
        "log_file_dir.ini",
        "mfc_controller.ini",
        "mscc-rpi.ini",
        "mscc.ini",
        "Multus_mscc.ini",
        "operator-microphone.ini",
        "operator-speaker.ini",
        "power.ini",
        "power_cal.ini",
        "recv-iq.ini",
        "sdrcore_recv.ini",
        "startup.ini",
        "user_controls.ini",
        "remote-phones.ini",
        "remote-mic.ini",
    };

    /// <summary>Same three names as $legacyNames in the MSCC-AV tools/Import-FromMsccNet9.ps1.</summary>
    public static readonly string[] ClientFileNames =
    {
        "mscc-favorites.ini",
        "mscc-lastused.ini",
        "mscc-lastused-vfob.ini",
    };

    public readonly record struct MigrationError(string FileName, string Message);

    public sealed class Result
    {
        public List<string> Copied { get; } = new();
        public List<string> Skipped { get; } = new();
        public List<MigrationError> Errors { get; } = new();
    }

    public static string LegacyServerDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LegacyServerFolderName);

    public static string LegacyClientDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LegacyClientFolderName);

    public static string ClientDirectoryFor(string serverConfigDir)
    {
        string? parent = Path.GetDirectoryName(serverConfigDir);
        return string.IsNullOrEmpty(parent) ? serverConfigDir : parent;
    }

    /// <summary>
    /// True when the seed flag is absent and <paramref name="legacyDir"/> holds at least one listed ini or a file under cal\.
    /// </summary>
    public static bool ShouldOffer(string? serverConfigDir, string? legacyDir)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(serverConfigDir) || string.IsNullOrWhiteSpace(legacyDir))
                return false;
            if (File.Exists(Path.Combine(serverConfigDir, WindowsConfigSeeder.SeedCompleteFlag)))
                return false;
            if (!Directory.Exists(legacyDir))
                return false;

            foreach (string name in ServerIniNames)
            {
                if (File.Exists(Path.Combine(legacyDir, name)))
                    return true;
            }

            string cal = Path.Combine(legacyDir, "cal");
            if (!Directory.Exists(cal))
                return false;
            foreach (string _ in Directory.EnumerateFiles(cal, "*", SearchOption.AllDirectories))
                return true;
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Copy the listed inis, the cal tree, and the three client files. Never throws.
    /// Missing source files are skipped silently. An existing destination file is left as it is.
    /// </summary>
    public static Result Run(string? legacyDir, string? legacyClientDir, string? serverConfigDir, string? clientConfigDir)
    {
        var result = new Result();
        try
        {
            if (!string.IsNullOrWhiteSpace(legacyDir) && !string.IsNullOrWhiteSpace(serverConfigDir))
            {
                foreach (string name in ServerIniNames)
                    CopyOne(Path.Combine(legacyDir, name), Path.Combine(serverConfigDir, name), name, result);

                CopyCalTree(legacyDir, serverConfigDir, result);
            }

            if (!string.IsNullOrWhiteSpace(legacyClientDir) && !string.IsNullOrWhiteSpace(clientConfigDir))
            {
                foreach (string name in ClientFileNames)
                    CopyOne(Path.Combine(legacyClientDir, name), Path.Combine(clientConfigDir, name), name, result);
            }
        }
        catch (Exception)
        {
            result.Errors.Add(new MigrationError("settings", "could not copy"));
        }

        return result;
    }

    private static void CopyCalTree(string legacyDir, string serverConfigDir, Result result)
    {
        string calSrc = Path.Combine(legacyDir, "cal");
        if (!Directory.Exists(calSrc))
            return;

        List<string> files;
        try
        {
            files = Directory.EnumerateFiles(calSrc, "*", SearchOption.AllDirectories).ToList();
        }
        catch (Exception)
        {
            result.Errors.Add(new MigrationError("cal", "could not copy"));
            return;
        }

        foreach (string file in files)
        {
            string rel = Path.GetRelativePath(calSrc, file)
                .Replace(Path.AltDirectorySeparatorChar, '\\')
                .Replace(Path.DirectorySeparatorChar, '\\');
            string label = "cal\\" + rel;
            CopyOne(file, Path.Combine(serverConfigDir, "cal", rel), label, result);
        }
    }

    private static void CopyOne(string src, string dest, string label, Result result)
    {
        try
        {
            if (!File.Exists(src))
                return;
            if (File.Exists(dest))
            {
                result.Skipped.Add(label);
                return;
            }

            string? dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.Copy(src, dest, overwrite: false);
            result.Copied.Add(label);
        }
        catch (Exception)
        {
            result.Errors.Add(new MigrationError(label, "could not copy"));
        }
    }
}
