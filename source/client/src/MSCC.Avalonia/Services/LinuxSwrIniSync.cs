namespace MSCC.Avalonia.Services;

/// <summary>
/// Writes SWR_METER_TO_GUI and SWR_METER_IP into ~/.local/mscc/mscc.ini.
/// Does not create the file, and does not change SWR_METER=.
/// Call only from the Linux launch path, just before the servers start.
/// Stew 2026-11-30: that one call is the exception to the 2026-11-05 rule
/// that this client never opens the host folder. No other key is written.
/// The replacement file is owned by the user running MSCC; the mode is copied.
/// </summary>
public static class LinuxSwrIniSync
{
    public readonly record struct WriteResult(bool Ok, string Message, bool SwrMeterOff);

    public static string IniPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".local", "mscc", "mscc.ini");

    public static WriteResult Apply(string? meterIp) => ApplyFile(IniPath, meterIp);

    internal static WriteResult ApplyFile(string path, string? meterIp)
    {
        string tmp = path + ".mscc-swr-tmp";
        try
        {
            if (!File.Exists(path))
                return new WriteResult(false, "SWR meter: mscc.ini does not exist; not created.", false);

            byte[] original = File.ReadAllBytes(path);
            SwrIniText.ByteResult edited = SwrIniText.ApplyBytes(original, meterIp);
            string summary = Summary(meterIp);
            if (!edited.Changed)
                return new WriteResult(true, "SWR meter: mscc.ini already " + summary, edited.SwrMeterOff);

            File.WriteAllBytes(tmp, edited.Bytes);
            CopyUnixMode(path, tmp);
            File.Move(tmp, path, overwrite: true);
            tmp = "";
            return new WriteResult(true, "SWR meter: wrote mscc.ini " + summary, edited.SwrMeterOff);
        }
        catch (Exception ex)
        {
            return new WriteResult(false, "SWR meter: mscc.ini not written: " + ex.Message, false);
        }
        finally
        {
            if (tmp.Length > 0)
            {
                try { File.Delete(tmp); } catch { /* leave the real ini alone */ }
            }
        }
    }

    private static string Summary(string? meterIp) =>
        "SWR_METER_TO_GUI=1; SWR_METER_IP=" + SwrIniText.Sanitize(meterIp) + ";";

    /// <summary>Best-effort. On Windows there is no Unix mode to copy.</summary>
    private static void CopyUnixMode(string source, string dest)
    {
        if (OperatingSystem.IsWindows())
            return;
        try
        {
            File.SetUnixFileMode(dest, File.GetUnixFileMode(source));
        }
        catch
        {
            // The rename still replaces the file. Mode stays the process default.
        }
    }
}
