using System.Runtime.Versioning;

namespace MSCC.Avalonia.Services;

/// <summary>
/// Writes SWR_METER_TO_GUI and SWR_METER_IP into the server mscc.ini.
/// Does not write SWR_METER=. Other lines, including SWR_METER_PORT, stay as they are.
/// </summary>
[SupportedOSPlatform("windows")]
public static class WindowsSwrIniSync
{
    public readonly record struct WriteResult(bool Ok, string Message, bool SwrMeterOff);

    /// <summary>
    /// Set SWR_METER_TO_GUI=1 and SWR_METER_IP to <paramref name="meterIp"/>
    /// (empty writes SWR_METER_IP=;). Leaves SWR_METER= untouched. SwrMeterOff is
    /// true when that line's value is 0. Does nothing when mscc.ini is missing. Never throws.
    /// </summary>
    public static WriteResult Apply(string? meterIp)
    {
        string? tmp = null;
        try
        {
            string path = Path.Combine(WindowsCommPortConfig.ConfigDirectory, "mscc.ini");
            if (!File.Exists(path))
                return new WriteResult(false, "SWR meter: mscc.ini does not exist; not created.", false);

            byte[] original = File.ReadAllBytes(path);
            SwrIniText.ByteResult edited = SwrIniText.ApplyBytes(original, meterIp);
            string summary = Summary(meterIp);
            if (!edited.Changed)
                return new WriteResult(true, "SWR meter: mscc.ini already " + summary, edited.SwrMeterOff);

            tmp = path + ".mscc-swr-tmp";
            File.WriteAllBytes(tmp, edited.Bytes);
            File.Replace(tmp, path, null);
            tmp = null;
            return new WriteResult(true, "SWR meter: wrote mscc.ini " + summary, edited.SwrMeterOff);
        }
        catch (Exception ex)
        {
            return new WriteResult(false, "SWR meter: mscc.ini not written: " + ex.Message, false);
        }
        finally
        {
            if (tmp != null)
            {
                try { File.Delete(tmp); } catch { /* leave the real ini alone */ }
            }
        }
    }

    private static string Summary(string? meterIp) =>
        "SWR_METER_TO_GUI=1; SWR_METER_IP=" + SwrIniText.Sanitize(meterIp) + ";";
}
