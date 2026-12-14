using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MSCC.Avalonia.Services;

/// <summary>
/// Windows MME device names (winmm) and the Multus audio INI files the servers read.
/// The 32-character product name is what NAudio's WaveOut.GetCapabilities returns,
/// so the stored key matches what WPF writes. No NAudio reference.
/// </summary>
[SupportedOSPlatform("windows")]
public static class WindowsAudioConfig
{
    public const string OperatorSpeakerFile = "operator-speaker.ini";
    public const string OperatorMicFile = "operator-microphone.ini";
    public const string DigitalSpeakerFile = "digital-speaker.ini";
    public const string DigitalMicFile = "digital-microphone.ini";

    /// <summary>
    /// %LocalAppData%\MSCC-AV\server, or MSCC_HOST_CONFIG_DIR when that variable is set.
    /// The override is for a save test only. Normal use leaves it unset.
    /// </summary>
    public static string ConfigDirectory
    {
        get
        {
            string? over = Environment.GetEnvironmentVariable("MSCC_HOST_CONFIG_DIR");
            if (!string.IsNullOrEmpty(over))
                return over;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ClientSettingsStore.AppFolderName, "server");
        }
    }

    public sealed class DeviceChoice
    {
        /// <summary>Full MME product name as shown in the list.</summary>
        public string DisplayName { get; init; } = "";

        /// <summary>Substring written to the INI (text before the first '(').</summary>
        public string MatchKey { get; init; } = "";

        /// <summary>winmm device number. Not the filtered list position.</summary>
        public int MmeIndex { get; init; }

        /// <summary>Channel count from the caps call. 0 when unknown.</summary>
        public int Channels { get; init; }

        public override string ToString() => DisplayName;
    }

    public sealed class Settings
    {
        public string OperatorSpeaker { get; set; } = "";
        public string OperatorMic { get; set; } = "";
        public string DigitalSpeaker { get; set; } = "";
        public string DigitalMic { get; set; } = "";
    }

    /// <summary>Radio I/Q device. Servers match "Multus"; some names use "Proficio".</summary>
    private static bool IsRadioIqDevice(string name) =>
        name.Contains("Multus", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Proficio", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<DeviceChoice> GetOutputDevices() => Enumerate(output: true);

    public static IReadOnlyList<DeviceChoice> GetInputDevices() => Enumerate(output: false);

    private static IReadOnlyList<DeviceChoice> Enumerate(bool output)
    {
        var list = new List<DeviceChoice>();
        try
        {
            int n = output ? waveOutGetNumDevs() : waveInGetNumDevs();
            for (int i = 0; i < n; i++)
            {
                string name = (output ? ReadOutputName(i, out int channels) : ReadInputName(i, out channels)).Trim();
                if (name.Length == 0)
                    name = output ? $"Output {i}" : $"Input {i}";
                if (IsRadioIqDevice(name))
                    continue;
                list.Add(new DeviceChoice
                {
                    DisplayName = name,
                    MatchKey = ToMatchKey(name),
                    MmeIndex = i,
                    Channels = channels,
                });
            }
        }
        catch
        {
            // empty list
        }
        return list;
    }

    /// <summary>mscc-init: text before the first parenthesis, trimmed on the right.</summary>
    public static string ToMatchKey(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "";
        int paren = fullName.IndexOf('(');
        string key = paren >= 0 ? fullName[..paren] : fullName;
        return key.TrimEnd();
    }

    public static Settings Load()
    {
        return new Settings
        {
            OperatorSpeaker = ReadIni(OperatorSpeakerFile),
            OperatorMic = ReadIni(OperatorMicFile),
            DigitalSpeaker = ReadIni(DigitalSpeakerFile),
            DigitalMic = ReadIni(DigitalMicFile),
        };
    }

    public static bool Save(Settings s)
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);
            WriteIni(OperatorSpeakerFile, s.OperatorSpeaker);
            WriteIni(OperatorMicFile, s.OperatorMic);
            WriteIni(DigitalSpeakerFile, s.DigitalSpeaker);
            WriteIni(DigitalMicFile, s.DigitalMic);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string ReadIni(string fileName)
    {
        try
        {
            string path = Path.Combine(ConfigDirectory, fileName);
            if (!File.Exists(path))
                return "";
            string line = File.ReadAllText(path);
            // Servers use fgets + strstr: strip CR/LF or the match never finds the device.
            return line.TrimEnd('\r', '\n');
        }
        catch
        {
            return "";
        }
    }

    public static void WriteIni(string fileName, string matchKey)
    {
        string path = Path.Combine(ConfigDirectory, fileName);
        // Short name only. A trailing newline makes sdrcore's strstr miss the device.
        string text = (matchKey ?? "").TrimEnd('\r', '\n', ' ', '\t');
        if (text.Length > 0 && !text.EndsWith(' '))
            text += " ";
        File.WriteAllText(path, text);
    }

    /// <summary>
    /// List index for a saved INI key. -1 when nothing is saved or nothing matches
    /// (Phones Out stays blank; the caller must not default to index 0).
    /// </summary>
    public static int FindBestIndex(IReadOnlyList<DeviceChoice> devices, string savedKey)
    {
        if (devices.Count == 0)
            return -1;
        string want = (savedKey ?? "").Trim();
        if (string.IsNullOrEmpty(want))
            return -1;

        for (int i = 0; i < devices.Count; i++)
        {
            string key = devices[i].MatchKey.Trim();
            if (string.Equals(key, want, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        for (int i = 0; i < devices.Count; i++)
        {
            string key = devices[i].MatchKey.Trim();
            string display = devices[i].DisplayName;
            if (display.StartsWith(want, StringComparison.OrdinalIgnoreCase) ||
                display.Contains(want, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(key) && want.StartsWith(key, StringComparison.OrdinalIgnoreCase)))
                return i;
        }
        return -1;
    }

    public static bool SavedKeyMatchesDevice(string savedKey, IReadOnlyList<DeviceChoice> devices) =>
        FindBestIndex(devices, savedKey) >= 0;

    private static string ReadOutputName(int index, out int channels)
    {
        var caps = new WaveOutCaps();
        int hr = waveOutGetDevCapsW((IntPtr)index, ref caps, Marshal.SizeOf<WaveOutCaps>());
        if (hr != 0)
            throw new InvalidOperationException("waveOutGetDevCapsW " + hr.ToString());
        channels = caps.Channels;
        return caps.ProductName ?? "";
    }

    private static string ReadInputName(int index, out int channels)
    {
        var caps = new WaveInCaps();
        int hr = waveInGetDevCapsW((IntPtr)index, ref caps, Marshal.SizeOf<WaveInCaps>());
        if (hr != 0)
            throw new InvalidOperationException("waveInGetDevCapsW " + hr.ToString());
        channels = caps.Channels;
        return caps.ProductName ?? "";
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutGetNumDevs();

    [DllImport("winmm.dll")]
    private static extern int waveInGetNumDevs();

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveOutGetDevCapsW")]
    private static extern int waveOutGetDevCapsW(IntPtr deviceId, ref WaveOutCaps caps, int size);

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveInGetDevCapsW")]
    private static extern int waveInGetDevCapsW(IntPtr deviceId, ref WaveInCaps caps, int size);

    // Same layout NAudio marshals for WaveOut.GetCapabilities (32-character product name).
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WaveOutCaps
    {
        public short ManufacturerId;
        public short ProductId;
        public int DriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ProductName;
        public int Formats;
        public short Channels;
        public short Reserved;
        public int Support;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WaveInCaps
    {
        public short ManufacturerId;
        public short ProductId;
        public int DriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ProductName;
        public int Formats;
        public short Channels;
        public short Reserved;
    }
}
