using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using MSCC.Avalonia.RemoteAudio;

namespace MSCC.Avalonia.Services;

/// <summary>
/// macOS only. Reads and writes the host's ~/.local/mscc/*.ini files the way the Linux
/// mscc-init wizard does (same file names and line formats), so MSCC-AV can offer
/// "Init MSCC" as a window. Differences from mscc-init, on purpose:
///  - CAT ports are /dev/cu.* (macOS names), plus PTY (~/ms-sdr-cat).
///  - Digital audio is picked (BlackHole by default), not fixed to VirtualA / VirtualB.monitor.
///  - cw.ini: only CW_Keyer_Installed is changed when the file exists (mscc-init resets all CW values).
///  - mscc.ini keeps existing ports / PCB version when present.
/// </summary>
internal static class MacHostConfig
{
    public const int MsSdrPort = 8888;   // mscc-init port_defines.h MS_SDR_PORT
    public const int MsccPort = 8889;    // mscc-init port_defines.h MSCC_PORT
    public const string Pty = "PTY";

    public static readonly string[] ServerNames = { "ms-sdr", "sdrcore-recv", "sdrcore-trans" };

    public static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    /// <summary>The host config folder (mscc-init writes here; mscc.sh status shows it).</summary>
    public static string ConfigDir => Path.Combine(Home, ".local", "mscc");
    public static string ServerLogDir => Path.Combine(Home, "mscc", "logs");
    public static string CatLink => Path.Combine(Home, "ms-sdr-cat");

    public sealed record AudioDevice(string Name, string HostApi, int InCh, int OutCh);

    public sealed class Settings
    {
        public string SerialNumber = "UNKNOWN";
        public bool ProficioMkii = true;
        public bool KeyerInstalled;
        public string CatPort = Pty;
        public int Pin;
        public string OperatorSpeaker = "";
        public string OperatorMic = "";
        public string DigitalSpeaker = "";
        public string DigitalMic = "";
        public int MsccPortValue = MsccPort;
        public int MsSdrPortValue = MsSdrPort;
        public int PcbVersion = 10;
    }

    // ------------------------------------------------------------------ read

    public static string ReadFile(string name)
    {
        try
        {
            string p = Path.Combine(ConfigDir, name);
            return File.Exists(p) ? File.ReadAllText(p).Trim() : "";
        }
        catch { return ""; }
    }

    /// <summary>KEY=value; style (mscc.ini, cw.ini, comm-port.ini).</summary>
    public static string? Value(string text, string key)
    {
        var m = Regex.Match(text, @"(?:^|[,;\s])" + Regex.Escape(key) + @"=([^,;\r\n]*)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static int IntOr(string? s, int dflt) => int.TryParse(s, out int v) ? v : dflt;

    public static Settings Load()
    {
        var s = new Settings();
        string mscc = ReadFile("mscc.ini");
        s.SerialNumber = Value(mscc, "PROFICIO_SERIAL_NUMBER") is { Length: > 0 } sn ? sn : "UNKNOWN";
        s.ProficioMkii = IntOr(Value(mscc, "PROFICIO-MKII"), 1) != 0;
        s.MsccPortValue = IntOr(Value(mscc, "MSCC_PORT"), MsccPort);
        s.MsSdrPortValue = IntOr(Value(mscc, "PROFICIO_DLL_PORT"), MsSdrPort);
        s.PcbVersion = IntOr(Value(mscc, "PCB_VERSION"), 10);
        s.KeyerInstalled = IntOr(Value(ReadFile("cw.ini"), "CW_Keyer_Installed"), 0) != 0;
        string comm = ReadFile("comm-port.ini");
        s.CatPort = Value(comm, "COMM_PORT_NAME") is { Length: > 0 } cp ? cp : Pty;
        s.Pin = IntOr(Value(comm, "PIN"), 0);
        s.OperatorSpeaker = ReadFile("operator-speaker.ini");
        s.OperatorMic = ReadFile("operator-microphone.ini");
        s.DigitalSpeaker = ReadFile("digital-speaker.ini");
        s.DigitalMic = ReadFile("digital-microphone.ini");
        return s;
    }

    // ------------------------------------------------------------------ discover

    /// <summary>PTY first, then /dev/cu.* (call-out devices; tty.* would wait for carrier).</summary>
    public static List<string> SerialPorts()
    {
        var list = new List<string> { Pty };
        try
        {
            list.AddRange(Directory.GetFiles("/dev", "cu.*")
                .Where(p => !p.Contains("Bluetooth-Incoming-Port", StringComparison.OrdinalIgnoreCase)
                         && !p.Contains("debug-console", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.Ordinal));
        }
        catch { /* ignore */ }
        return list;
    }

    /// <summary>Multus radio USB serial number (VID 0x16C0 = 5824, PID 0x05DC = 1500) from ioreg.</summary>
    public static string? FindRadioSerial()
    {
        try
        {
            var psi = new ProcessStartInfo("/usr/sbin/ioreg", "-r -c IOUSBHostDevice -l -w0")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return null;
            string text = p.StandardOutput.ReadToEnd();
            p.WaitForExit(5000);
            foreach (string block in Regex.Split(text, @"^\+-o ", RegexOptions.Multiline))
            {
                if (!Regex.IsMatch(block, @"""idVendor""\s*=\s*5824\b") ||
                    !Regex.IsMatch(block, @"""idProduct""\s*=\s*1500\b"))
                    continue;
                var m = Regex.Match(block, @"""(?:USB Serial Number|kUSBSerialNumberString)""\s*=\s*""([^""]*)""");
                return m.Success ? m.Groups[1].Value : "";
            }
        }
        catch { /* ignore */ }
        return null;
    }

    /// <summary>All PortAudio (Core Audio) devices. Empty with an error text when PortAudio will not load.</summary>
    public static List<AudioDevice> AudioDevices(out string error)
    {
        error = "";
        var list = new List<AudioDevice>();
        try
        {
            PortAudioNative.AddRef();
            try
            {
                int n = PortAudioNative.Pa_GetDeviceCount();
                for (int i = 0; i < n; i++)
                {
                    var info = PortAudioNative.Info(i);
                    if (info == null) continue;
                    var d = info.Value;
                    string name = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(d.name) ?? $"#{i}";
                    list.Add(new AudioDevice(name, PortAudioNative.HostApiName(d.hostApi),
                        d.maxInputChannels, d.maxOutputChannels));
                }
            }
            finally { PortAudioNative.Release(); }
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        return list;
    }

    /// <summary>mscc-init writes the device name up to the first "(" , trimmed.</summary>
    public static string IniDeviceName(string name)
    {
        int i = name.IndexOf('(');
        return (i >= 0 ? name[..i] : name).Trim();
    }

    // ------------------------------------------------------------------ write

    /// <summary>Write every file; returns one line per file for the log.</summary>
    public static List<string> Save(Settings s)
    {
        Directory.CreateDirectory(ConfigDir);
        var done = new List<string>();
        string host;
        try { host = Dns.GetHostName(); } catch { host = "127.0.0.1"; }

        Write("mscc.ini",
            $"PROFICIO_SERIAL_NUMBER={s.SerialNumber};\n" +
            $"MSCC_PORT={s.MsccPortValue};\n" +
            $"MSCC_IP={host};\n" +
            $"PROFICIO_DLL_PORT={s.MsSdrPortValue};\n" +
            $"PROFICIO_DLL_IP={host};\n" +
            $"PCB_VERSION={s.PcbVersion};\n" +
            $"PROFICIO-MKII={(s.ProficioMkii ? 1 : 0)};\n");
        done.Add($"mscc.ini  serial={s.SerialNumber} host={host} MKII={(s.ProficioMkii ? 1 : 0)}");

        // Same Fortis defaults mscc-init writes (MFC=0, meter=0).
        Write("i2c.ini",
            "G_MASTER_CONTROLLER_attached=2;\nG_MFC_attached=0;\nG_SOLIDUS_TEMP_SENSOR_attached=0;\n" +
            "G_METER_attached=0;\nG_IQBD_attached=0;\nG_CURRENT_SENSOR_attached=0;\n");
        done.Add("i2c.ini  Fortis defaults");

        string cwPath = Path.Combine(ConfigDir, "cw.ini");
        string keyerLine = $"CW_Keyer_Installed={(s.KeyerInstalled ? 1 : 0)};";
        if (File.Exists(cwPath) && File.ReadAllText(cwPath).Contains("CW_Keyer_Installed=", StringComparison.Ordinal))
        {
            string cw = Regex.Replace(File.ReadAllText(cwPath), @"CW_Keyer_Installed=[^;\r\n]*;?", keyerLine);
            Write("cw.ini", cw);
        }
        else
        {
            Write("cw.ini",
                keyerLine + "\nCW_Keyer_Mode=0;\nCW_Iambic_Type=0;\nCW_Iambic_Calibrate=120;\nCW_Memory=0;\n" +
                "CW_Spacing=0;\nCW_Paddle=0;\nCW_Weight=50;\nCW_Tx_Hold=15;\nCW_Speed=18;\nCW_Semi_Break_In=0;\n" +
                "CW_Semi_Control=0;\nCW_Side_Tone_Volume=0;\n");
        }
        done.Add($"cw.ini  keyer {(s.KeyerInstalled ? "installed" : "not installed")}");

        bool pty = string.IsNullOrWhiteSpace(s.CatPort) || s.CatPort.Equals(Pty, StringComparison.OrdinalIgnoreCase);
        int pin = pty ? 0 : Math.Clamp(s.Pin, 0, 2);
        string port = pty ? Pty : s.CatPort.Trim();
        Write("comm-port.ini",
            $"COMM_PORT_NAME={port},COMM_PORT_INDEX=0,BAUD_RATE_INDEX=3," +
            $"PARITY_INDEX=0,DATA_BITS_INDEX=1,STOP_BITS_INDEX=0,PIN={pin};\n");
        done.Add($"comm-port.ini  CAT={port} PIN={pin}" + (pty ? $" (digital apps use {CatLink})" : ""));

        foreach (var (file, value) in new[]
                 {
                     ("operator-speaker.ini", s.OperatorSpeaker), ("operator-microphone.ini", s.OperatorMic),
                     ("digital-speaker.ini", s.DigitalSpeaker), ("digital-microphone.ini", s.DigitalMic),
                 })
        {
            if (string.IsNullOrWhiteSpace(value)) continue;
            string name = IniDeviceName(value);
            Write(file, name);   // mscc-init writes the bare name, no newline
            done.Add($"{file}  \"{name}\"");
        }
        return done;
    }

    private static void Write(string name, string text) =>
        File.WriteAllText(Path.Combine(ConfigDir, name), text);

    // ------------------------------------------------------------------ status

    public sealed record ServerState(string Name, bool Running, int Pid, DateTime? Started);

    public static List<ServerState> Servers()
    {
        var list = new List<ServerState>();
        foreach (string name in ServerNames)
        {
            Process[] ps = Array.Empty<Process>();
            try { ps = Process.GetProcessesByName(name); } catch { /* ignore */ }
            if (ps.Length == 0)
            {
                list.Add(new ServerState(name, false, 0, null));
                continue;
            }
            DateTime? started = null;
            try { started = ps[0].StartTime; } catch { /* ignore */ }
            list.Add(new ServerState(name, true, ps[0].Id, started));
            foreach (var p in ps) p.Dispose();
        }
        return list;
    }

    /// <summary>Make sure PortAudio has been resolved, then return the loaded path ("" when none).</summary>
    public static string PortAudioPath(out string error)
    {
        error = "";
        if (string.IsNullOrEmpty(PortAudioNative.LoadedLibraryPath))
        {
            try { PortAudioNative.AddRef(); PortAudioNative.Release(); }
            catch (Exception ex) { error = ex.Message; }
        }
        return PortAudioNative.LoadedLibraryPath;
    }

    public static void OpenInFinder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo("/usr/bin/open") { ArgumentList = { path }, UseShellExecute = false });
        }
        catch { /* ignore */ }
    }
}
