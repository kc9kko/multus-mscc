namespace MSCC.Avalonia.Services;

/// <summary>
/// One-time copy of the previous settings folder into MSCC-AV.
/// Copy only: never deletes, moves, or changes the old folder.
/// A second call in the same process does nothing.
/// </summary>
public static class AppDataMigration
{
    public const string MarkerFileName =
        "migrated-from-" + ClientSettingsStore.LegacyAppFolderName + ".txt";

    private static readonly List<string> PendingLog = new();
    private static readonly List<string> Warnings = new();
    private static int _ran;

    /// <summary>Copy warnings for the Windows setup card. Empty when the copy did not fail.</summary>
    public static IReadOnlyList<string> SetupWarnings => Warnings;

    /// <summary>
    /// Runs once per process. Safe to call from startup and from <see cref="ClientSettingsStore.Load"/>.
    /// Never throws.
    /// </summary>
    public static void RunOnce()
    {
        if (Interlocked.Exchange(ref _ran, 1) != 0)
            return;

        try
        {
            Run();
        }
        catch (Exception ex)
        {
            NoteFailure("(startup)", ex.Message);
        }
    }

    /// <summary>Lines waiting for the on-screen log. Cleared when taken.</summary>
    public static IReadOnlyList<string> TakePendingLog()
    {
        lock (PendingLog)
        {
            if (PendingLog.Count == 0)
                return Array.Empty<string>();
            var copy = PendingLog.ToArray();
            PendingLog.Clear();
            return copy;
        }
    }

    private static void Run()
    {
        string baseDir = BaseDirectory();
        if (string.IsNullOrWhiteSpace(baseDir))
            return;

        string oldDir = Path.Combine(baseDir, ClientSettingsStore.LegacyAppFolderName);
        string newDir = Path.Combine(baseDir, ClientSettingsStore.AppFolderName);
        string marker = Path.Combine(newDir, MarkerFileName);
        string newIni = Path.Combine(newDir, ClientSettingsStore.SettingsFileName);

        bool oldExists;
        bool markerExists;
        bool newIniExists;
        try
        {
            oldExists = Directory.Exists(oldDir);
            markerExists = File.Exists(marker);
            newIniExists = File.Exists(newIni);
        }
        catch (Exception ex)
        {
            NoteFailure(oldDir, ex.Message);
            return;
        }

        if (!oldExists || markerExists || newIniExists)
            return;

        var failed = new List<string>();
        int copied = 0;
        string? legacyIni = null;

        try
        {
            Directory.CreateDirectory(newDir);

            foreach (string srcDir in Directory.EnumerateDirectories(oldDir, "*", SearchOption.AllDirectories))
            {
                try
                {
                    string rel = Path.GetRelativePath(oldDir, srcDir);
                    Directory.CreateDirectory(Path.Combine(newDir, rel));
                }
                catch (Exception ex)
                {
                    failed.Add(Path.GetFileName(srcDir));
                    BufferLog("Settings copy failed: " + Path.GetFileName(srcDir) + ": " + ex.Message);
                }
            }

            foreach (string srcFile in Directory.EnumerateFiles(oldDir, "*", SearchOption.AllDirectories))
            {
                string rel;
                try
                {
                    rel = Path.GetRelativePath(oldDir, srcFile);
                }
                catch (Exception ex)
                {
                    failed.Add(Path.GetFileName(srcFile));
                    BufferLog("Settings copy failed: " + Path.GetFileName(srcFile) + ": " + ex.Message);
                    continue;
                }

                if (IsRootLegacyIni(rel))
                {
                    legacyIni = srcFile;
                    continue;
                }

                if (TryCopyFile(srcFile, Path.Combine(newDir, rel), out bool didCopy, out string? error))
                {
                    if (didCopy)
                        copied++;
                }
                else
                {
                    failed.Add(rel);
                    BufferLog("Settings copy failed: " + rel + ": " + error);
                }
            }
        }
        catch (Exception ex)
        {
            failed.Add(Path.GetFileName(oldDir));
            BufferLog("Settings copy failed: " + oldDir + ": " + ex.Message);
        }

        if (failed.Count > 0)
        {
            NoteFailureList(failed);
            return;
        }

        if (legacyIni != null)
        {
            if (TryCopyFile(legacyIni, newIni, out bool didCopy, out string? error))
            {
                if (didCopy)
                    copied++;
            }
            else
            {
                failed.Add(ClientSettingsStore.LegacySettingsFileName);
                BufferLog("Settings copy failed: " + ClientSettingsStore.LegacySettingsFileName + ": " + error);
                NoteFailureList(failed);
                return;
            }
        }

        try
        {
            string line = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture)
                + " files=" + copied
                + " path=" + oldDir;
            File.WriteAllText(marker, line + Environment.NewLine);
        }
        catch (Exception ex)
        {
            NoteFailure(MarkerFileName, ex.Message);
            return;
        }

        BufferLog(
            "Copied " + copied
            + " files from " + ClientSettingsStore.LegacyAppFolderName
            + " to " + ClientSettingsStore.AppFolderName
            + " (old folder left in place).");
    }

    private static string BaseDirectory()
    {
        if (OperatingSystem.IsWindows())
            return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return ClientSettingsStore.ConfigBase;
    }

    private static bool IsRootLegacyIni(string relativePath)
    {
        return relativePath.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) < 0
            && string.Equals(
                relativePath,
                ClientSettingsStore.LegacySettingsFileName,
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Copy when the destination is absent. False means an error. True with didCopy false means the file was already there.</summary>
    private static bool TryCopyFile(string source, string destination, out bool didCopy, out string? error)
    {
        didCopy = false;
        error = null;
        try
        {
            if (File.Exists(destination))
                return true;

            string? destDir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(destDir))
                Directory.CreateDirectory(destDir);

            File.Copy(source, destination, overwrite: false);
            didCopy = true;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void NoteFailureList(List<string> names)
    {
        string list = string.Join(", ", names);
        string warning = "Copy from " + ClientSettingsStore.LegacyAppFolderName
            + " did not finish (" + list + "). The old folder was left in place.";
        lock (Warnings)
        {
            if (!Warnings.Contains(warning))
                Warnings.Add(warning);
        }
        BufferLog(warning);
    }

    private static void NoteFailure(string name, string message)
    {
        NoteFailureList(new List<string> { name });
        BufferLog("Settings copy failed: " + name + ": " + message);
    }

    private static void BufferLog(string line)
    {
        lock (PendingLog)
            PendingLog.Add(line);
    }
}
