using System.Text.RegularExpressions;
using MSCC.Core.Logging;

namespace MSCC.Avalonia.Services;

/// <summary>
/// First-run copy of install init-files into the host config folder.
/// Never overwrites an existing file. Loopback rewrite applies only to files copied in this run.
/// </summary>
public static class WindowsConfigSeeder
{
    public const string SeedCompleteFlag = "MSCC_AVALONIA_SEED_COMPLETE.flag";
    public const string LocalLoopbackHost = "127.0.0.1";

    private static readonly string[] RadioCalIniFiles =
    {
        "iq.ini",
        "recv-iq.ini",
        "freq_cal.ini",
        "power_cal.ini",
    };

    private static readonly string[] BackendHostIniFiles =
    {
        "mscc.ini",
        "Multus_mscc.ini",
        "mscc-rpi.ini",
    };

    private static readonly List<string> PendingLog = new();

    /// <summary>Result of the last <see cref="Seed"/> or <see cref="SeedFromInstall"/> in this process.</summary>
    public static SeedResult? LastResult { get; private set; }

    public sealed class SeedResult
    {
        public List<string> Seeded { get; } = new();
        public bool SourceMissing { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>
    /// init-files beside MSCC-AV.exe.
    /// </summary>
    public static SeedResult SeedFromInstall(string configDirectory)
    {
        SeedResult result;
        string beside = Path.Combine(AppContext.BaseDirectory, "init-files");
        if (Directory.Exists(beside))
            result = Seed(beside, configDirectory);
        else
            result = MissingSource();

        try
        {
            if (!string.IsNullOrWhiteSpace(configDirectory))
                Directory.CreateDirectory(Path.Combine(configDirectory, "logs"));
        }
        catch
        {
            // Never stop startup. Counts and the seed flag stay as Seed left them.
        }

        return result;
    }

    /// <summary>
    /// Copy missing files from <paramref name="sourceDirectory"/> into <paramref name="configDirectory"/>.
    /// Both folders are parameters so a test can use temp folders.
    /// </summary>
    public static SeedResult Seed(string sourceDirectory, string configDirectory)
    {
        var result = new SeedResult();
        try
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory) || !Directory.Exists(sourceDirectory))
                return MissingSource();

            Directory.CreateDirectory(configDirectory);
            int copied = 0;
            foreach (string srcFile in Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(sourceDirectory, srcFile);
                string fname = Path.GetFileName(srcFile);
                if (string.Equals(fname, "MSCC_INIT_COMPLETE.flag", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (IsRadioCalIniFile(fname))
                    continue;

                string dstFile = Path.Combine(configDirectory, rel);
                if (File.Exists(dstFile))
                    continue;

                string? dstDir = Path.GetDirectoryName(dstFile);
                if (!string.IsNullOrEmpty(dstDir))
                    Directory.CreateDirectory(dstDir);

                File.Copy(srcFile, dstFile, overwrite: false);
                copied++;
                result.Seeded.Add(fname);
                BufferLog($"Seeded {fname} from {sourceDirectory}");

                // Only files this run just copied. An existing ini is left byte for byte.
                if (IsBackendHostIni(fname) && string.Equals(rel, fname, StringComparison.OrdinalIgnoreCase))
                    RewriteHostKeysInIni(dstFile, LocalLoopbackHost);
            }

            string flag = Path.Combine(configDirectory, SeedCompleteFlag);
            if (!File.Exists(flag))
            {
                File.WriteAllText(flag,
                    $"Seeded {DateTime.Now:O} from {sourceDirectory}; filesCopied={copied}\n");
            }
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
            BufferLog("Seed failed: " + ex.Message);
        }

        LastResult = result;
        return result;
    }

    /// <summary>
    /// Queue one line for the client log. Same buffer as the seeder, so it survives until the logger exists.
    /// </summary>
    public static void Note(string line) => BufferLog(line);

    /// <summary>
    /// Write buffered seed lines once the monitor log exists. Does not create the log.
    /// </summary>
    public static void FlushPendingLog()
    {
        if (!DebugMonitor.IsInitialized)
            return;

        lock (PendingLog)
        {
            foreach (string line in PendingLog)
                DebugMonitor.MonitorTextBoxText(line);
            PendingLog.Clear();
        }
    }

    private static SeedResult MissingSource()
    {
        var result = new SeedResult { SourceMissing = true };
        BufferLog("init-files not found beside MSCC-AV.exe");
        LastResult = result;
        return result;
    }

    private static void BufferLog(string line)
    {
        lock (PendingLog)
            PendingLog.Add(line);
    }

    private static bool IsRadioCalIniFile(string fileName)
    {
        foreach (string name in RadioCalIniFiles)
        {
            if (string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool IsBackendHostIni(string fileName)
    {
        foreach (string name in BackendHostIniFiles)
        {
            if (string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Update MSCC_IP and PROFICIO_DLL_IP. Also strips corrupted "$1127…" lines from an older regex bug.
    /// </summary>
    private static void RewriteHostKeysInIni(string path, string hostOrIp)
    {
        string text = File.ReadAllText(path);
        string original = text;
        text = StripCorruptDollarIpLines(text);
        text = RewriteIniKey(text, "MSCC_IP", hostOrIp);
        text = RewriteIniKey(text, "PROFICIO_DLL_IP", hostOrIp);
        if (!string.Equals(text, original, StringComparison.Ordinal))
            File.WriteAllText(path, text);
    }

    private static string RewriteIniKey(string text, string key, string value)
    {
        var pattern = new Regex(
            $@"(?im)^(\s*{Regex.Escape(key)}\s*=)[^;\r\n]*",
            RegexOptions.CultureInvariant);
        if (pattern.IsMatch(text))
        {
            // ${1} so value "127.0.0.1" is not parsed as group $11.
            return pattern.Replace(text, "${1}" + value);
        }

        string sep = text.EndsWith("\n") || text.Length == 0 ? "" : Environment.NewLine;
        return text + sep + $"{key}={value};" + Environment.NewLine;
    }

    private static string StripCorruptDollarIpLines(string text)
    {
        var pattern = new Regex(
            @"(?im)^\s*\$\d+\.\d+\.\d+\.\d+;?\s*\r?\n?",
            RegexOptions.CultureInvariant);
        return pattern.Replace(text, "");
    }
}
