using System.Globalization;
using System.Text;
using MSCC.Avalonia.Controls;

namespace MSCC.Avalonia.Services;

/// <summary>
/// Client-side sticky settings (INI-style key=value).
/// Linux: ~/.config/MSCC-AV/mscc-av.ini
/// Windows: %LocalAppData%\MSCC-AV\mscc-av.ini
///
/// Sections conceptually:
///   Connection, Radio model, VFO, Operate (audio/filters/CW/power/NB…),
///   Global S/W, HF/LF banks, spectrum colors, UI chrome, GEN.
/// PTT/TUN are never sticky (safety).
/// </summary>
public sealed class ClientSettings
{
    // Connection
    public string Host { get; set; } = "127.0.0.1";
    /// <summary>Last successful Connect hosts, newest first (max 4, always includes 127.0.0.1).</summary>
    public List<string> HostRecent { get; set; } = new() { "127.0.0.1" };
    public string RemotePortText { get; set; } = "8888";
    public string LocalPortText { get; set; } = "8889";
    /// <summary>Connect also starts local servers (127.0.0.1 only). Default on when the key is missing.</summary>
    public bool LaunchServers { get; set; } = true;
    /// <summary>Press Connect when the window opens. Default off.</summary>
    public bool AutoStart { get; set; }

    // Radio model
    public bool IsGeminusRadioModel { get; set; }

    // VFO
    public long LastFrequencyHz { get; set; } = 7_000_000;
    public string LastMode { get; set; } = "USB";
    public long LastVfoBFrequencyHz { get; set; } = 14_200_000;
    public string LastVfoBMode { get; set; } = "USB";
    public bool UseVfoA { get; set; } = true;

    // Operate — filters / step (indices)
    public int StepIndex { get; set; } = 2; // 1 kHz
    public int LowCutIndex { get; set; }
    public int HighCutIndex { get; set; } = 2; // 2.7k
    public int CwFilterIndex { get; set; }

    // Audio paths
    public int PVolume { get; set; } = 50;
    public int PMicGain { get; set; } = 40;
    public int DVolume { get; set; } = 50;
    public int DMicGain { get; set; } = 40;
    public bool IsDigitalAudio { get; set; }

    /// <summary>
    /// With Phones path: CMD_SET_AUDIO_DEVICE=2 (remote mic). Ignored while Digital.
    /// </summary>
    public bool RemoteAudio { get; set; }
    /// <summary>Remote path last used: true = Digital, false = Phones.</summary>
    public bool RemoteDigitalAudio { get; set; }
    public bool RemoteMonitorAtRadio { get; set; }
    public int RemotePlayVolume { get; set; } = 80;
    public int RemoteMicVolume { get; set; } = 80;
    /// <summary>Remote Digital MSA1 TX drive (0–100). Separate from phones REMOTE_MIC_VOL.</summary>
    public int RemoteDigitalMicVolume { get; set; } = 100;
    public bool RemotePlayMute { get; set; }
    public bool RemoteEqEnabled { get; set; }
    public float RemoteEqLowDb { get; set; }
    public float RemoteEqMidDb { get; set; }
    public float RemoteEqHighDb { get; set; }
    public int RemotePlayDeviceIndex { get; set; } = -1;
    public int RemoteMicDeviceIndex { get; set; } = -1;
    /// <summary>Remote device choices saved by name ("Name|HostApi"); indexes shift when devices change.</summary>
    public string RemotePlayDeviceName { get; set; } = "";
    public string RemoteMicDeviceName { get; set; } = "";
    public string RemoteDigiPlayDeviceName { get; set; } = "";
    public string RemoteDigiMicDeviceName { get; set; } = "";

    /// <summary>FM Simplex (no TX offset). Unchecked → VFO-B = A−100 kHz split.</summary>
    public bool FmSimplex { get; set; }

    // RIT (offset only; On restored off for safety unless user re-enables)
    public int RitOffset { get; set; }
    public bool RitOn { get; set; }

    // CW
    public int CwKeyerMode { get; set; } = 1;
    public int CwSpacing { get; set; }
    public int CwPaddle { get; set; }
    public int CwWeightIndex { get; set; } = 1;
    public int CwPitchIndex { get; set; } = 1;
    public int CwHold { get; set; } = 100;
    public bool CwQsk { get; set; }
    public bool CwPhones { get; set; }
    public int CwSpeed { get; set; } = 20;
    /// <summary>Farnsworth memory-play text WPM (0x76). 0=off; 5–60.</summary>
    public int CwMemTextWpm { get; set; }
    /// <summary>Keyer CQ memory slot 0..3 text (client-side only; no radio read-back).</summary>
    public string KeyerMem0 { get; set; } = "";
    public string KeyerMem1 { get; set; } = "";
    public string KeyerMem2 { get; set; } = "";
    public string KeyerMem3 { get; set; } = "";

    /// <summary>
    /// True = external electronic keyer / legacy (mscc.ini PROFICIO-MKII=0).
    /// False (default) = Proficio MKII internal keyer (PROFICIO-MKII=1).
    /// </summary>
    public bool ExternalElectronicKeyer { get; set; }

    // Power banks (server-backed)
    public int TunePowerPercent { get; set; } = 25;
    public int CwPowerPercent { get; set; } = 40;
    public int SsbPowerPercent { get; set; } = 50;
    public int AmCarrierPercent { get; set; } = 30;
    public int FmPowerPercent { get; set; } = 50;

    // DSP / process
    public int Compression { get; set; }
    public bool CompressionOn { get; set; }
    public int AgcLevel { get; set; }
    public int AgcFastRelease { get; set; } = 50;
    public bool NbOn { get; set; }
    public int NbPulse { get; set; } = 50;
    public int NbThreshold { get; set; } = 20;
    public bool NrOn { get; set; }
    public int NrLevel { get; set; } = 40;
    public bool AnOn { get; set; }
    public bool MonitorOn { get; set; }
    public bool AmpOn { get; set; }
    public bool QrpMode { get; set; } = true;
    public bool FullPower { get; set; }
    public bool AlcOn { get; set; } = true;
    public bool SmeterHold { get; set; } = true;
    public bool SmeterPeak { get; set; }
    public bool SmeterDbm { get; set; }
    public bool AlcHold { get; set; } = true;
    public bool AlcPeak { get; set; }

    // Global S/W (not banked)
    public double SpectrumZoom { get; set; } = 1;
    public float DbCalRelative { get; set; }
    /// <summary>cmd-068: fixed at Max (3200); index kept only so PAN_RESOLUTION still reads/writes.</summary>
    public int PanResolutionIndex { get; set; } = 2;

    // Live snapshot (mirrored from active bank for backward-compatible keys)
    public float GridMaxDb { get; set; } = -20f;
    public float GridMinDb { get; set; } = -155f;
    public float WaterfallHighDb { get; set; } = -40f;
    public float WaterfallLowDb { get; set; } = -150f;
    public bool ViewGrid { get; set; } = true;
    public bool ShowWaterfall { get; set; } = true;
    /// <summary>WPF cmd-075 port: default is Falling (newest at top). True = Climbing.</summary>
    public bool WaterfallDirectionNormal { get; set; } = false;
    public string WaterfallPalette { get; set; } = "Enhanced";
    /// <summary>WPF cmd-075 port: server spectrum smoothing 0..100 (0xDA). Default 3 (Stew).</summary>
    public int SpectrumSmoothing { get; set; } = 3;

    // WPF S/W extras (global)
    public bool ViewDbLabels { get; set; }
    public bool PeakMarker { get; set; }
    public bool AutoSnap { get; set; }
    public int AutoSnapStepHz { get; set; } = 100;
    public int WaterfallTimeMarker { get; set; }
    /// <summary>S/W SPECTRUM SIZE 20–80 % (global, not per band).</summary>
    public int SpectrumSplitPercent { get; set; } = SpectrumDisplaySettings.SpectrumSplitDefault;
    public bool TimeDisplayOn { get; set; }
    /// <summary>WPF cmd-075 port: per-band BASELINE + waterfall levels (key "20M").</summary>
    public Dictionary<string, SpectrumSwBandLevelsDto> BandLevels { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Main window placement (Ron 2026-11-05). 0 width = not saved yet.
    public int WindowX { get; set; }
    public int WindowY { get; set; }
    public int WindowWidth { get; set; }
    public int WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }

    // Per-radio S/W banks
    public SpectrumSwBank HfBank { get; set; } = SpectrumSwBank.CreateProficioDefaults();
    public SpectrumSwBank LfBank { get; set; } = SpectrumSwBank.CreateGeminusDefaults();

    // Spectrum pane colors (global)
    public string SpectrumBackground { get; set; } = "BLACK";
    public string SpectrumBackgroundRgb { get; set; } = "#101018";
    public string SpectrumFill { get; set; } = "SCOPE";
    public string SpectrumLine { get; set; } = "GREEN";

    // UI chrome (global)
    public string UiBackground { get; set; } = "BLACK";
    public string UiBackgroundRgb { get; set; } = "#1C1C1C";
    public string UiButton { get; set; } = "YELLOW";
    public string UiButtonRgb { get; set; } = "#FFCC00";
    public string UiPanel { get; set; } = "AUTO";
    public string UiAccent { get; set; } = "AUTO";
    public string UiAccentRgb { get; set; } = "#00FFAA";

    /// <summary>VFO and meter cream brightness, 20..100. Missing ini key stays 100.</summary>
    public int BacklightPercent { get; set; } = 100;

    /// <summary>Built-in or custom faceplate name. Unknown names load as Steel.</summary>
    public string Skin { get; set; } = "Steel";

    // GEN
    public int GenIndexProficio { get; set; } = 7; // USER
    public int GenIndexGeminus { get; set; }
}

/// <summary>WPF cmd-075 port: one band's BASELINE + waterfall HIGH/LOW/GAIN/ZERO as saved.</summary>
public sealed record SpectrumSwBandLevelsDto(int Baseline, float WaterfallHighDb, float WaterfallLowDb, int WaterfallGain, int WaterfallZero);

public static class ClientSettingsStore
{
    public const string AppFolderName = "MSCC-AV";
    public const string LegacyAppFolderName = "MSCC-Avalonia";
    public const string SettingsFileName = "mscc-av.ini";
    public const string LegacySettingsFileName = "mscc-avalonia.ini";

    /// <summary>Base config folder: %LocalAppData% on Windows, $XDG_CONFIG_HOME or ~/.config on Linux.</summary>
    internal static string ConfigBase
    {
        get
        {
            if (OperatingSystem.IsWindows())
                return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string? xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            return !string.IsNullOrWhiteSpace(xdg) ? xdg : Path.Combine(home, ".config");
        }
    }

    /// <summary>
    /// This client's own settings file (MSCC-AV/mscc-av.ini), separate from the
    /// mscc-ui client's MSCC/mscc-avalonia.ini so the two can be installed side by side.
    /// </summary>
    public static string StorePath => Path.Combine(ConfigBase, AppFolderName, SettingsFileName);

    /// <summary>
    /// Ron 2026-11-05: read-only copy of the host's ~/.local/mscc/*.ini, made by the launcher
    /// (/usr/bin/mscc-av) at every start. This client never opens ~/.local/mscc itself.
    /// </summary>
    public static string HostIniCopyDir => Path.Combine(ConfigBase, AppFolderName, "host");

    /// <summary>The shared file used before this client had its own (mscc-ui client).</summary>
    private static string SharedStorePath => Path.Combine(ConfigBase, "MSCC", "mscc-avalonia.ini");

    /// <summary>First start only, Linux: copy the shared settings so the operator keeps the current setup.</summary>
    private static void SeedFromSharedFileOnce(string path)
    {
        // Windows uses MSCC-AV only and does not read the shared folder.
        if (OperatingSystem.IsWindows())
            return;
        try
        {
            if (File.Exists(path) || !File.Exists(SharedStorePath)) return;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.Copy(SharedStorePath, path);
        }
        catch
        {
            // Best effort: start from defaults
        }
    }

    public static ClientSettings Load()
    {
        AppDataMigration.RunOnce();
        var s = new ClientSettings();
        string path = StorePath;
        SeedFromSharedFileOnce(path);
        if (!File.Exists(path))
            return s;

        try
        {
            bool hadBankKeys = false;
            bool hadDbLaw = false;
            bool hadFallingDefault = false;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
                    continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line[..eq].Trim();
                string val = line[(eq + 1)..].Trim();
                if (key.StartsWith("HF_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("LF_", StringComparison.OrdinalIgnoreCase))
                    hadBankKeys = true;
                if (key.Equals("SPECTRUM_DB_LAW", StringComparison.OrdinalIgnoreCase)) hadDbLaw = true;
                if (key.Equals("WATERFALL_FALLING_DEFAULT", StringComparison.OrdinalIgnoreCase)) hadFallingDefault = true;
                Apply(s, key, val);
            }

            // Older inis only had live WF_* / GRID_* keys — seed both banks from those
            MigrateLegacyLiveIntoBanks(s, hadBankKeys);

            // cmd-069/070: spectrum is now true dB (was half-dB). dB CAL trim, grid floor and
            // waterfall levels saved for the old scale are reset once to the new defaults, then
            // written back (SPECTRUM_DB_LAW=20) so this runs only once.
            if (!hadDbLaw)
            {
                var hf = SpectrumSwBank.CreateProficioDefaults();
                var lf = SpectrumSwBank.CreateGeminusDefaults();
                s.DbCalRelative = 0f;
                s.GridMinDb = -155f;
                s.WaterfallHighDb = -40f;
                s.WaterfallLowDb = -150f;
                s.HfBank.GridMinDb = hf.GridMinDb;
                s.HfBank.WaterfallHighDb = hf.WaterfallHighDb;
                s.HfBank.WaterfallLowDb = hf.WaterfallLowDb;
                s.LfBank.GridMinDb = lf.GridMinDb;
                s.LfBank.WaterfallHighDb = lf.WaterfallHighDb;
                s.LfBank.WaterfallLowDb = lf.WaterfallLowDb;
                Save(s);
            }

            // WPF cmd-075 port: waterfall default is now Falling. The old default (Normal = climbing)
            // was always saved, so move everyone to Falling once; "Climbing" can be ticked again.
            if (!hadFallingDefault)
            {
                s.WaterfallDirectionNormal = false;
                s.HfBank.WaterfallDirectionNormal = false;
                s.LfBank.WaterfallDirectionNormal = false;
                Save(s);
            }
        }
        catch
        {
            // Keep defaults on parse/IO errors
        }

        return s;
    }

    public static void Save(ClientSettings s)
    {
        try
        {
            string path = StorePath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            sb.AppendLine("# MSCC-AV client settings");
            sb.AppendLine("# Connection");
            sb.AppendLine($"HOST={s.Host}");
            sb.AppendLine($"HOST_RECENT={string.Join(",", s.HostRecent ?? new List<string>())}");
            sb.AppendLine($"REMOTE_PORT={s.RemotePortText}");
            sb.AppendLine($"LOCAL_PORT={s.LocalPortText}");
            sb.AppendLine($"LAUNCH_SERVERS={(s.LaunchServers ? "1" : "0")}");
            sb.AppendLine($"AUTO_START_SERVERS={(s.AutoStart ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# Radio model");
            sb.AppendLine($"RADIO_MODEL={(s.IsGeminusRadioModel ? "Geminus" : "Proficio")}");
            sb.AppendLine();
            sb.AppendLine("# VFO");
            sb.AppendLine($"LAST_FREQ_HZ={s.LastFrequencyHz.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LAST_MODE={s.LastMode}");
            sb.AppendLine($"LAST_VFO_B_FREQ_HZ={s.LastVfoBFrequencyHz.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LAST_VFO_B_MODE={s.LastVfoBMode}");
            sb.AppendLine($"USE_VFO_A={(s.UseVfoA ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# Operate — filters / step");
            sb.AppendLine($"STEP_INDEX={s.StepIndex}");
            sb.AppendLine($"LOW_CUT_INDEX={s.LowCutIndex}");
            sb.AppendLine($"HIGH_CUT_INDEX={s.HighCutIndex}");
            sb.AppendLine($"CW_FILTER_INDEX={s.CwFilterIndex}");
            sb.AppendLine();
            sb.AppendLine("# Audio");
            sb.AppendLine($"P_VOLUME={s.PVolume}");
            sb.AppendLine($"P_MIC={s.PMicGain}");
            sb.AppendLine($"D_VOLUME={s.DVolume}");
            sb.AppendLine($"D_MIC={s.DMicGain}");
            sb.AppendLine($"DIGITAL_AUDIO={(s.IsDigitalAudio ? "1" : "0")}");
            sb.AppendLine($"REMOTE_AUDIO={(s.RemoteAudio ? "1" : "0")}");
            sb.AppendLine($"REMOTE_DIGITAL={(s.RemoteDigitalAudio ? "1" : "0")}");
            sb.AppendLine($"REMOTE_MONITOR={(s.RemoteMonitorAtRadio ? "1" : "0")}");
            sb.AppendLine($"REMOTE_PLAY_VOL={s.RemotePlayVolume}");
            sb.AppendLine($"REMOTE_MIC_VOL={s.RemoteMicVolume}");
            sb.AppendLine($"REMOTE_DIGI_MIC_VOL={s.RemoteDigitalMicVolume}");
            sb.AppendLine($"REMOTE_PLAY_MUTE={(s.RemotePlayMute ? "1" : "0")}");
            sb.AppendLine($"REMOTE_EQ={(s.RemoteEqEnabled ? "1" : "0")}");
            sb.AppendLine($"REMOTE_EQ_LOW={s.RemoteEqLowDb.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"REMOTE_EQ_MID={s.RemoteEqMidDb.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"REMOTE_EQ_HIGH={s.RemoteEqHighDb.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"REMOTE_PLAY_DEV={s.RemotePlayDeviceIndex}");
            sb.AppendLine($"REMOTE_MIC_DEV={s.RemoteMicDeviceIndex}");
            sb.AppendLine($"REMOTE_PLAY_NAME={s.RemotePlayDeviceName}");
            sb.AppendLine($"REMOTE_MIC_NAME={s.RemoteMicDeviceName}");
            sb.AppendLine($"REMOTE_DIGI_PLAY_NAME={s.RemoteDigiPlayDeviceName}");
            sb.AppendLine($"REMOTE_DIGI_MIC_NAME={s.RemoteDigiMicDeviceName}");
            sb.AppendLine($"FM_SIMPLEX={(s.FmSimplex ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# RIT");
            sb.AppendLine($"RIT_ON={(s.RitOn ? "1" : "0")}");
            sb.AppendLine($"RIT_OFFSET={s.RitOffset}");
            sb.AppendLine();
            sb.AppendLine("# CW");
            sb.AppendLine($"CW_KEYER={s.CwKeyerMode}");
            sb.AppendLine($"CW_SPACING={s.CwSpacing}");
            sb.AppendLine($"CW_PADDLE={s.CwPaddle}");
            sb.AppendLine($"CW_WEIGHT_INDEX={s.CwWeightIndex}");
            sb.AppendLine($"CW_PITCH_INDEX={s.CwPitchIndex}");
            sb.AppendLine($"CW_HOLD={s.CwHold}");
            sb.AppendLine($"CW_QSK={(s.CwQsk ? "1" : "0")}");
            sb.AppendLine($"CW_PHONES={(s.CwPhones ? "1" : "0")}");
            sb.AppendLine($"CW_SPEED={s.CwSpeed}");
            sb.AppendLine($"CW_MEM_TEXT_WPM={ClampCwMemTextWpm(s.CwMemTextWpm)}");
            sb.AppendLine($"KEYER_MEM0={EscapeIni(s.KeyerMem0)}");
            sb.AppendLine($"KEYER_MEM1={EscapeIni(s.KeyerMem1)}");
            sb.AppendLine($"KEYER_MEM2={EscapeIni(s.KeyerMem2)}");
            sb.AppendLine($"KEYER_MEM3={EscapeIni(s.KeyerMem3)}");
            sb.AppendLine($"EXTERNAL_ELECTRONIC_KEYER={(s.ExternalElectronicKeyer ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# Power banks");
            sb.AppendLine($"TUNE_POWER={s.TunePowerPercent}");
            sb.AppendLine($"CW_POWER={s.CwPowerPercent}");
            sb.AppendLine($"SSB_POWER={s.SsbPowerPercent}");
            sb.AppendLine($"AM_CARRIER={s.AmCarrierPercent}");
            sb.AppendLine($"FM_POWER={s.FmPowerPercent}");
            sb.AppendLine();
            sb.AppendLine("# DSP / process (server-backed on connect)");
            sb.AppendLine($"COMPRESSION={s.Compression}");
            sb.AppendLine($"COMPRESSION_ON={(s.CompressionOn ? "1" : "0")}");
            sb.AppendLine($"AGC_LEVEL={s.AgcLevel}");
            sb.AppendLine($"AGC_FAST_RELEASE={s.AgcFastRelease}");
            sb.AppendLine($"NB_ON={(s.NbOn ? "1" : "0")}");
            sb.AppendLine($"NB_PULSE={s.NbPulse}");
            sb.AppendLine($"NB_THRESHOLD={s.NbThreshold}");
            sb.AppendLine($"NR_ON={(s.NrOn ? "1" : "0")}");
            sb.AppendLine($"NR_LEVEL={s.NrLevel}");
            sb.AppendLine($"AN_ON={(s.AnOn ? "1" : "0")}");
            sb.AppendLine($"MONITOR_ON={(s.MonitorOn ? "1" : "0")}");
            sb.AppendLine($"AMP_ON={(s.AmpOn ? "1" : "0")}");
            sb.AppendLine($"ALC_ON={(s.AlcOn ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# Meters");
            sb.AppendLine($"SMETER_HOLD={(s.SmeterHold ? "1" : "0")}");
            sb.AppendLine($"SMETER_PEAK={(s.SmeterPeak ? "1" : "0")}");
            sb.AppendLine($"SMETER_DBM={(s.SmeterDbm ? "1" : "0")}");
            sb.AppendLine($"ALC_HOLD={(s.AlcHold ? "1" : "0")}");
            sb.AppendLine($"ALC_PEAK={(s.AlcPeak ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine("# Global S/W");
            sb.AppendLine($"SPECTRUM_ZOOM={s.SpectrumZoom.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"DB_CAL_REL={s.DbCalRelative.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine("SPECTRUM_DB_LAW=20");
            sb.AppendLine("WATERFALL_FALLING_DEFAULT=1");
            sb.AppendLine($"SPECTRUM_SMOOTHING={Math.Clamp(s.SpectrumSmoothing, 0, 100)}");
            sb.AppendLine($"VIEW_DB_LABELS={(s.ViewDbLabels ? "1" : "0")}");
            sb.AppendLine($"PEAK_MARKER={(s.PeakMarker ? "1" : "0")}");
            sb.AppendLine($"AUTO_SNAP={(s.AutoSnap ? "1" : "0")}");
            sb.AppendLine($"AUTO_SNAP_STEP={s.AutoSnapStepHz}");
            sb.AppendLine($"WF_TIME_MARKER={Math.Clamp(s.WaterfallTimeMarker, 0, 5)}");
            sb.AppendLine($"SPECTRUM_SPLIT_PERCENT={Math.Clamp(s.SpectrumSplitPercent, SpectrumDisplaySettings.SpectrumSplitMin, SpectrumDisplaySettings.SpectrumSplitMax)}");
            sb.AppendLine($"TIME_DISPLAY={(s.TimeDisplayOn ? "1" : "0")}");
            foreach (var kv in s.BandLevels)
            {
                var lv = kv.Value;
                sb.AppendLine($"SW_BAND_{kv.Key}={lv.Baseline},{F(lv.WaterfallHighDb)},{F(lv.WaterfallLowDb)},{lv.WaterfallGain},{lv.WaterfallZero}");
            }
            sb.AppendLine();
            sb.AppendLine("# Main window placement");
            sb.AppendLine($"WINDOW_X={s.WindowX}");
            sb.AppendLine($"WINDOW_Y={s.WindowY}");
            sb.AppendLine($"WINDOW_W={s.WindowWidth}");
            sb.AppendLine($"WINDOW_H={s.WindowHeight}");
            sb.AppendLine($"WINDOW_MAX={(s.WindowMaximized ? "1" : "0")}");
            sb.AppendLine();
            sb.AppendLine($"PAN_RESOLUTION={ClampPanResolutionIndex(s.PanResolutionIndex)}");
            sb.AppendLine();
            sb.AppendLine("# Live S/W (active bank snapshot — for tools/compat)");
            WriteLiveSw(sb, s);
            sb.AppendLine();
            sb.AppendLine("# Proficio / HF S/W bank");
            WriteBank(sb, "HF", s.HfBank);
            sb.AppendLine();
            sb.AppendLine("# Geminus / LF S/W bank");
            WriteBank(sb, "LF", s.LfBank);
            sb.AppendLine();
            sb.AppendLine("# Spectrum pane colors");
            sb.AppendLine($"SPECTRUM_BACKGROUND={s.SpectrumBackground}");
            sb.AppendLine($"SPECTRUM_BACKGROUND_RGB={s.SpectrumBackgroundRgb}");
            sb.AppendLine($"SPECTRUM_FILL={s.SpectrumFill}");
            sb.AppendLine($"SPECTRUM_LINE={s.SpectrumLine}");
            sb.AppendLine();
            sb.AppendLine("# UI chrome");
            sb.AppendLine($"UI_BACKGROUND={s.UiBackground}");
            sb.AppendLine($"UI_BACKGROUND_RGB={s.UiBackgroundRgb}");
            sb.AppendLine($"UI_BUTTON={s.UiButton}");
            sb.AppendLine($"UI_BUTTON_RGB={s.UiButtonRgb}");
            sb.AppendLine($"UI_PANEL={s.UiPanel}");
            sb.AppendLine($"UI_ACCENT={s.UiAccent}");
            sb.AppendLine($"UI_ACCENT_RGB={s.UiAccentRgb}");
            sb.AppendLine($"BACKLIGHT_PERCENT={s.BacklightPercent}");
            sb.AppendLine($"SKIN={s.Skin}");
            sb.AppendLine();
            sb.AppendLine("# GEN");
            sb.AppendLine($"GEN_INDEX_PROFICIO={s.GenIndexProficio}");
            sb.AppendLine($"GEN_INDEX_GEMINUS={s.GenIndexGeminus}");
            File.WriteAllText(path, sb.ToString());
        }
        catch
        {
            // Best-effort; UI continues without sticky save
        }
    }

    private static void WriteLiveSw(StringBuilder sb, ClientSettings s)
    {
        sb.AppendLine($"GRID_MAX_DB={F(s.GridMaxDb)}");
        sb.AppendLine($"GRID_MIN_DB={F(s.GridMinDb)}");
        sb.AppendLine($"WF_HIGH_DB={F(s.WaterfallHighDb)}");
        sb.AppendLine($"WF_LOW_DB={F(s.WaterfallLowDb)}");
        sb.AppendLine($"VIEW_GRID={(s.ViewGrid ? "1" : "0")}");
        sb.AppendLine($"SHOW_WATERFALL={(s.ShowWaterfall ? "1" : "0")}");
        sb.AppendLine($"WF_DIR_NORMAL={(s.WaterfallDirectionNormal ? "1" : "0")}");
        sb.AppendLine($"WF_PALETTE={s.WaterfallPalette}");
    }

    private static void WriteBank(StringBuilder sb, string prefix, SpectrumSwBank b)
    {
        sb.AppendLine($"{prefix}_WF_HIGH_DB={F(b.WaterfallHighDb)}");
        sb.AppendLine($"{prefix}_WF_LOW_DB={F(b.WaterfallLowDb)}");
        sb.AppendLine($"{prefix}_WF_DIR_NORMAL={(b.WaterfallDirectionNormal ? "1" : "0")}");
        sb.AppendLine($"{prefix}_GRID_MAX_DB={F(b.GridMaxDb)}");
        sb.AppendLine($"{prefix}_GRID_MIN_DB={F(b.GridMinDb)}");
        sb.AppendLine($"{prefix}_VIEW_GRID={(b.ViewGrid ? "1" : "0")}");
        sb.AppendLine($"{prefix}_SHOW_WATERFALL={(b.ShowWaterfall ? "1" : "0")}");
        sb.AppendLine($"{prefix}_WF_PALETTE={b.WaterfallPalette}");
        sb.AppendLine($"{prefix}_BASELINE={b.Baseline}");
        sb.AppendLine($"{prefix}_WF_GAIN={b.WaterfallGain}");
        sb.AppendLine($"{prefix}_WF_ZERO={b.WaterfallZero}");
    }

    private static string F(float v) => v.ToString(CultureInfo.InvariantCulture);

    public const int MaxRecentHosts = 4;

    public static int ClampPanResolutionIndex(int index) => Math.Clamp(index, 0, 2);

    /// <summary>Bins sent to SDRcore: always 3200 (cmd-068).</summary>
    public static int PanResolutionBins(int index) => 3200;

    public static string PanResolutionLabel(int index) => "Max (3200)";

    public static List<string> ParseHostRecent(string val)
        => NormalizeHostRecent(null, (val ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>Newest first, unique, always includes 127.0.0.1, max <see cref="MaxRecentHosts"/>.</summary>
    public static List<string> NormalizeHostRecent(string? newest, IEnumerable<string>? existing)
    {
        var ordered = new List<string>();
        void Add(string? h)
        {
            h = (h ?? "").Trim();
            if (h.Length == 0) return;
            for (int i = 0; i < ordered.Count; i++)
            {
                if (string.Equals(ordered[i], h, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            ordered.Add(h);
        }
        Add(newest);
        if (existing != null)
        {
            foreach (string h in existing)
                Add(h);
        }
        Add("127.0.0.1");
        for (int i = ordered.Count - 1; i >= 0 && ordered.Count > MaxRecentHosts; i--)
        {
            if (!string.Equals(ordered[i], "127.0.0.1", StringComparison.OrdinalIgnoreCase))
                ordered.RemoveAt(i);
        }
        return ordered;
    }

    private static void Apply(ClientSettings s, string key, string val)
    {
        if (key.StartsWith("SW_BAND_", StringComparison.OrdinalIgnoreCase))
        {
            ApplyBandLevels(s, key[8..].Trim().ToUpperInvariant(), val);
            return;
        }
        switch (key.ToUpperInvariant())
        {
            case "HOST":
                s.Host = val;
                break;
            case "HOST_RECENT":
                s.HostRecent = ParseHostRecent(val);
                break;
            case "REMOTE_PORT":
                s.RemotePortText = val;
                break;
            case "LOCAL_PORT":
                s.LocalPortText = val;
                break;
            case "LAUNCH_SERVERS":
                s.LaunchServers = IsTruthy(val);
                break;
            case "AUTO_START_SERVERS":
                s.AutoStart = IsTruthy(val);
                break;
            case "RADIO_MODEL":
                s.IsGeminusRadioModel = val.Equals("Geminus", StringComparison.OrdinalIgnoreCase);
                break;
            case "LAST_FREQ_HZ":
                if (long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out long hz))
                    s.LastFrequencyHz = hz;
                break;
            case "LAST_MODE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.LastMode = val.Trim();
                break;
            case "LAST_VFO_B_FREQ_HZ":
                if (long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out long bhz))
                    s.LastVfoBFrequencyHz = bhz;
                break;
            case "LAST_VFO_B_MODE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.LastVfoBMode = val.Trim();
                break;
            case "USE_VFO_A":
                s.UseVfoA = IsTruthy(val);
                break;

            case "STEP_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int si))
                    s.StepIndex = si;
                break;
            case "LOW_CUT_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int lci))
                    s.LowCutIndex = lci;
                break;
            case "HIGH_CUT_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hci))
                    s.HighCutIndex = Math.Clamp(hci, 0, 6);
                break;
            case "CW_FILTER_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cfi))
                    s.CwFilterIndex = cfi;
                break;

            case "P_VOLUME":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pv))
                    s.PVolume = Math.Clamp(pv, 0, 100);
                break;
            case "P_MIC":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pm))
                    s.PMicGain = Math.Clamp(pm, 0, 100);
                break;
            case "D_VOLUME":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dv))
                    s.DVolume = Math.Clamp(dv, 0, 100);
                break;
            case "D_MIC":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dm))
                    s.DMicGain = Math.Clamp(dm, 0, 100);
                break;
            case "DIGITAL_AUDIO":
                s.IsDigitalAudio = IsTruthy(val);
                break;
            case "REMOTE_DIGITAL":
                s.RemoteDigitalAudio = IsTruthy(val);
                break;
            case "REMOTE_AUDIO":
                s.RemoteAudio = IsTruthy(val);
                break;
            case "REMOTE_MONITOR":
                s.RemoteMonitorAtRadio = IsTruthy(val);
                break;
            case "REMOTE_PLAY_VOL":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rpv))
                    s.RemotePlayVolume = Math.Clamp(rpv, 0, 100);
                break;
            case "REMOTE_MIC_VOL":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rmv))
                    s.RemoteMicVolume = Math.Clamp(rmv, 0, 100);
                break;
            case "REMOTE_DIGI_MIC_VOL":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rdmv))
                    s.RemoteDigitalMicVolume = Math.Clamp(rdmv, 0, 100);
                break;
            case "REMOTE_PLAY_MUTE":
                s.RemotePlayMute = IsTruthy(val);
                break;
            case "REMOTE_EQ":
                s.RemoteEqEnabled = IsTruthy(val);
                break;
            case "REMOTE_EQ_LOW":
                if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float el))
                    s.RemoteEqLowDb = el;
                break;
            case "REMOTE_EQ_MID":
                if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float em))
                    s.RemoteEqMidDb = em;
                break;
            case "REMOTE_EQ_HIGH":
                if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float eh))
                    s.RemoteEqHighDb = eh;
                break;
            case "REMOTE_PLAY_DEV":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rpd))
                    s.RemotePlayDeviceIndex = rpd;
                break;
            case "REMOTE_MIC_DEV":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rmd))
                    s.RemoteMicDeviceIndex = rmd;
                break;
            case "REMOTE_PLAY_NAME":
                s.RemotePlayDeviceName = val;
                break;
            case "REMOTE_MIC_NAME":
                s.RemoteMicDeviceName = val;
                break;
            case "REMOTE_DIGI_PLAY_NAME":
                s.RemoteDigiPlayDeviceName = val;
                break;
            case "REMOTE_DIGI_MIC_NAME":
                s.RemoteDigiMicDeviceName = val;
                break;
            case "FM_SIMPLEX":
                s.FmSimplex = IsTruthy(val);
                break;

            case "RIT_ON":
                s.RitOn = IsTruthy(val);
                break;
            case "RIT_OFFSET":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ro))
                    s.RitOffset = ro;
                break;

            case "CW_KEYER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ck))
                    s.CwKeyerMode = ck;
                break;
            case "CW_SPACING":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cs))
                    s.CwSpacing = cs;
                break;
            case "CW_PADDLE":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cp))
                    s.CwPaddle = cp;
                break;
            case "CW_WEIGHT_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cw))
                    s.CwWeightIndex = cw;
                break;
            case "CW_PITCH_INDEX":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cpi))
                    s.CwPitchIndex = cpi;
                break;
            case "CW_HOLD":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ch))
                    s.CwHold = ch;
                break;
            case "CW_QSK":
                s.CwQsk = IsTruthy(val);
                break;
            case "CW_PHONES":
                s.CwPhones = IsTruthy(val);
                break;
            case "CW_SPEED":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int csp))
                    s.CwSpeed = Math.Clamp(csp, 5, 60);
                break;
            case "CW_MEM_TEXT_WPM":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cmt))
                    s.CwMemTextWpm = ClampCwMemTextWpm(cmt);
                break;
            case "KEYER_MEM0":
                s.KeyerMem0 = ClampKeyerMem(UnescapeIni(val));
                break;
            case "KEYER_MEM1":
                s.KeyerMem1 = ClampKeyerMem(UnescapeIni(val));
                break;
            case "KEYER_MEM2":
                s.KeyerMem2 = ClampKeyerMem(UnescapeIni(val));
                break;
            case "KEYER_MEM3":
                s.KeyerMem3 = ClampKeyerMem(UnescapeIni(val));
                break;
            case "EXTERNAL_ELECTRONIC_KEYER":
                s.ExternalElectronicKeyer = IsTruthy(val);
                break;

            case "TUNE_POWER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tp))
                    s.TunePowerPercent = Math.Clamp(tp, 0, 100);
                break;
            case "CW_POWER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cwp))
                    s.CwPowerPercent = Math.Clamp(cwp, 0, 100);
                break;
            case "SSB_POWER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sp))
                    s.SsbPowerPercent = Math.Clamp(sp, 0, 100);
                break;
            case "AM_CARRIER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int am))
                    s.AmCarrierPercent = Math.Clamp(am, 0, 100);
                break;
            case "FM_POWER":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fmp))
                    s.FmPowerPercent = Math.Clamp(fmp, 0, 100);
                break;

            case "COMPRESSION":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cmp))
                    s.Compression = Math.Clamp(cmp, 0, 24);
                break;
            case "COMPRESSION_ON":
                s.CompressionOn = IsTruthy(val);
                break;
            case "AGC_LEVEL":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int agc))
                    s.AgcLevel = Math.Clamp(agc, 0, 2);
                break;
            case "AGC_FAST_RELEASE":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int afr))
                    s.AgcFastRelease = Math.Clamp(afr, 0, 2000);
                break;
            case "NB_ON":
                s.NbOn = IsTruthy(val);
                break;
            case "NB_PULSE":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int nbp))
                    s.NbPulse = Math.Clamp(nbp, 50, 510);
                break;
            case "NB_THRESHOLD":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int nbt))
                    s.NbThreshold = Math.Clamp(nbt, 1, 1000);
                break;
            case "NR_ON":
                s.NrOn = IsTruthy(val);
                break;
            case "NR_LEVEL":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int nrl))
                    s.NrLevel = Math.Clamp(nrl, 0, 100);
                break;
            case "AN_ON":
                s.AnOn = IsTruthy(val);
                break;
            case "MONITOR_ON":
                s.MonitorOn = IsTruthy(val);
                break;
            case "AMP_ON":
                s.AmpOn = IsTruthy(val);
                break;
            case "QRP_MODE":
                s.QrpMode = IsTruthy(val);
                break;
            case "FULL_POWER":
                s.FullPower = IsTruthy(val);
                break;
            case "ALC_ON":
                s.AlcOn = IsTruthy(val);
                break;
            case "SMETER_HOLD":
                s.SmeterHold = IsTruthy(val);
                break;
            case "SMETER_PEAK":
                s.SmeterPeak = IsTruthy(val);
                break;
            case "SMETER_DBM":
                s.SmeterDbm = IsTruthy(val);
                break;
            case "ALC_HOLD":
                s.AlcHold = IsTruthy(val);
                break;
            case "ALC_PEAK":
                s.AlcPeak = IsTruthy(val);
                break;

            case "SPECTRUM_ZOOM":
                if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double z))
                    s.SpectrumZoom = Math.Clamp(z, 1, 4);
                break;
            case "DB_CAL_REL":
                if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float db))
                    s.DbCalRelative = Math.Clamp(db, -20f, 20f);
                break;
            // SWR_ENABLE, SWR_UDP_PORT, SWR_HF_IP, SWR_LF_IP: old keys, ignored (the server relays the meter).
            case "SPECTRUM_SMOOTHING":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sm))
                    s.SpectrumSmoothing = Math.Clamp(sm, 0, 100);
                break;
            case "PAN_RESOLUTION":
                s.PanResolutionIndex = 2; break; // cmd-068: old 0/1 overridden
            // Legacy NULL_LO_* keys ignored — LO null is server-side (sdrcore-recv)

            // Live / legacy keys
            case "GRID_MAX_DB":
                if (TryFloat(val, out float gmax)) s.GridMaxDb = gmax;
                break;
            case "GRID_MIN_DB":
                if (TryFloat(val, out float gmin)) s.GridMinDb = gmin;
                break;
            case "WF_HIGH_DB":
                if (TryFloat(val, out float wh)) s.WaterfallHighDb = wh;
                break;
            case "WF_LOW_DB":
                if (TryFloat(val, out float wl)) s.WaterfallLowDb = wl;
                break;
            case "VIEW_GRID":
                s.ViewGrid = IsTruthy(val);
                break;
            case "SHOW_WATERFALL":
                s.ShowWaterfall = IsTruthy(val);
                break;
            case "WF_DIR_NORMAL":
                s.WaterfallDirectionNormal = IsTruthy(val);
                break;
            case "WF_PALETTE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.WaterfallPalette = WaterfallPalettes.NormalizeName(val);
                break;

            // HF bank
            case "HF_WF_HIGH_DB":
                if (TryFloat(val, out float hfh)) s.HfBank.WaterfallHighDb = hfh;
                break;
            case "HF_WF_LOW_DB":
                if (TryFloat(val, out float hfl)) s.HfBank.WaterfallLowDb = hfl;
                break;
            case "HF_WF_DIR_NORMAL":
                s.HfBank.WaterfallDirectionNormal = IsTruthy(val);
                break;
            case "HF_GRID_MAX_DB":
                if (TryFloat(val, out float hfgx)) s.HfBank.GridMaxDb = hfgx;
                break;
            case "HF_GRID_MIN_DB":
                if (TryFloat(val, out float hfgn)) s.HfBank.GridMinDb = hfgn;
                break;
            case "HF_VIEW_GRID":
                s.HfBank.ViewGrid = IsTruthy(val);
                break;
            case "HF_SHOW_WATERFALL":
                s.HfBank.ShowWaterfall = IsTruthy(val);
                break;
            case "HF_BASELINE": if (TryInt(val, out int hfb)) s.HfBank.Baseline = Math.Clamp(hfb, 0, 100); break;
            case "HF_WF_GAIN": if (TryInt(val, out int hfg)) s.HfBank.WaterfallGain = Math.Clamp(hfg, 0, 100); break;
            case "HF_WF_ZERO": if (TryInt(val, out int hfz)) s.HfBank.WaterfallZero = Math.Clamp(hfz, 0, 100); break;
            case "LF_BASELINE": if (TryInt(val, out int lfb)) s.LfBank.Baseline = Math.Clamp(lfb, 0, 100); break;
            case "LF_WF_GAIN": if (TryInt(val, out int lfg)) s.LfBank.WaterfallGain = Math.Clamp(lfg, 0, 100); break;
            case "LF_WF_ZERO": if (TryInt(val, out int lfz)) s.LfBank.WaterfallZero = Math.Clamp(lfz, 0, 100); break;
            case "WINDOW_X": if (TryInt(val, out int wx)) s.WindowX = wx; break;
            case "WINDOW_Y": if (TryInt(val, out int wy)) s.WindowY = wy; break;
            case "WINDOW_W": if (TryInt(val, out int ww)) s.WindowWidth = ww; break;
            case "WINDOW_H": if (TryInt(val, out int winH)) s.WindowHeight = winH; break;
            case "WINDOW_MAX": s.WindowMaximized = IsTruthy(val); break;
            case "VIEW_DB_LABELS": s.ViewDbLabels = IsTruthy(val); break;
            case "PEAK_MARKER": s.PeakMarker = IsTruthy(val); break;
            case "AUTO_SNAP": s.AutoSnap = IsTruthy(val); break;
            case "AUTO_SNAP_STEP": if (TryInt(val, out int snap)) s.AutoSnapStepHz = snap; break;
            case "WF_TIME_MARKER": if (TryInt(val, out int tm)) s.WaterfallTimeMarker = Math.Clamp(tm, 0, 5); break;
            case "SPECTRUM_SPLIT_PERCENT":
                if (TryInt(val, out int split))
                    s.SpectrumSplitPercent = Math.Clamp(split, SpectrumDisplaySettings.SpectrumSplitMin, SpectrumDisplaySettings.SpectrumSplitMax);
                break;
            case "TIME_DISPLAY": s.TimeDisplayOn = IsTruthy(val); break;
            case "HF_WF_PALETTE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.HfBank.WaterfallPalette = WaterfallPalettes.NormalizeName(val);
                break;

            // LF bank
            case "LF_WF_HIGH_DB":
                if (TryFloat(val, out float lfh)) s.LfBank.WaterfallHighDb = lfh;
                break;
            case "LF_WF_LOW_DB":
                if (TryFloat(val, out float lfl)) s.LfBank.WaterfallLowDb = lfl;
                break;
            case "LF_WF_DIR_NORMAL":
                s.LfBank.WaterfallDirectionNormal = IsTruthy(val);
                break;
            case "LF_GRID_MAX_DB":
                if (TryFloat(val, out float lfgx)) s.LfBank.GridMaxDb = lfgx;
                break;
            case "LF_GRID_MIN_DB":
                if (TryFloat(val, out float lfgn)) s.LfBank.GridMinDb = lfgn;
                break;
            case "LF_VIEW_GRID":
                s.LfBank.ViewGrid = IsTruthy(val);
                break;
            case "LF_SHOW_WATERFALL":
                s.LfBank.ShowWaterfall = IsTruthy(val);
                break;
            case "LF_WF_PALETTE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.LfBank.WaterfallPalette = WaterfallPalettes.NormalizeName(val);
                break;

            case "SPECTRUM_BACKGROUND":
                if (!string.IsNullOrWhiteSpace(val))
                    s.SpectrumBackground = val.Trim().ToUpperInvariant();
                break;
            case "SPECTRUM_BACKGROUND_RGB":
                if (!string.IsNullOrWhiteSpace(val))
                    s.SpectrumBackgroundRgb = val.Trim();
                break;
            case "SPECTRUM_FILL":
                if (!string.IsNullOrWhiteSpace(val))
                    s.SpectrumFill = val.Trim().ToUpperInvariant();
                break;
            case "SPECTRUM_LINE":
                if (!string.IsNullOrWhiteSpace(val))
                    s.SpectrumLine = val.Trim().ToUpperInvariant();
                break;
            case "UI_BACKGROUND":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiBackground = val.Trim().ToUpperInvariant();
                break;
            case "UI_BACKGROUND_RGB":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiBackgroundRgb = val.Trim();
                break;
            case "UI_BUTTON":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiButton = val.Trim().ToUpperInvariant();
                break;
            case "UI_BUTTON_RGB":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiButtonRgb = val.Trim();
                break;
            case "UI_PANEL":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiPanel = val.Trim().ToUpperInvariant();
                break;
            case "UI_ACCENT":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiAccent = val.Trim().ToUpperInvariant();
                break;
            case "UI_ACCENT_RGB":
                if (!string.IsNullOrWhiteSpace(val))
                    s.UiAccentRgb = val.Trim();
                break;
            case "BACKLIGHT_PERCENT":
                if (TryInt(val, out int bl))
                    s.BacklightPercent = Math.Clamp(bl, 20, 100);
                break;
            case "SKIN":
                s.Skin = CanonicalSkin(val);
                break;

            case "GEN_INDEX_PROFICIO":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int gp))
                    s.GenIndexProficio = gp;
                break;
            case "GEN_INDEX_GEMINUS":
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int gg))
                    s.GenIndexGeminus = gg;
                break;
        }
    }

    private static bool TryFloat(string val, out float f) =>
        float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

    private static bool TryInt(string val, out int v) =>
        int.TryParse(val.TrimEnd(';').Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v);

    private static string CanonicalSkin(string? name)
    {
        string trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0)
            return "Steel";
        if (trimmed.Length > 32)
            trimmed = trimmed[..32].Trim();
        return trimmed.Length == 0 ? "Steel" : trimmed;
    }

    /// <summary>SW_BAND_20M=baseline,wfHigh,wfLow,gain,zero</summary>
    private static void ApplyBandLevels(ClientSettings s, string band, string val)
    {
        string[] f = val.TrimEnd(';').Split(',');
        if (band.Length == 0 || f.Length < 5) return;
        if (!int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int bl)) return;
        if (!float.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float hi)) return;
        if (!float.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float lo)) return;
        if (!int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int g)) return;
        if (!int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int z)) return;
        s.BandLevels[band] = new SpectrumSwBandLevelsDto(bl, hi, lo, g, z);
    }

    private static bool IsTruthy(string val) =>
        val is "1" or "true" or "True" or "yes" or "YES";

    /// <summary>Keyer mem lines: strip CR/LF so one INI line stays one message.</summary>
    private static string EscapeIni(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\r", "", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    }

    private static string UnescapeIni(string? val) => val ?? "";

    private static string ClampKeyerMem(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (text.Length > 48) text = text[..48];
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c is >= (char)0x20 and <= (char)0x7E)
                sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>0=off; 1–4→0; else clamp 5–60 (matches host/PIC Farnsworth rules).</summary>
    public static int ClampCwMemTextWpm(int wpm)
    {
        if (wpm <= 0) return 0;
        if (wpm < 5) return 0;
        return Math.Clamp(wpm, 5, 60);
    }

    /// <summary>
    /// Older inis only had live WF keys. Copy them into both banks so first
    /// radio-model switch does not wipe the user's existing window.
    /// </summary>
    internal static void MigrateLegacyLiveIntoBanks(ClientSettings s, bool hadBankKeys)
    {
        if (hadBankKeys) return;

        var live = new SpectrumSwBank
        {
            WaterfallHighDb = s.WaterfallHighDb,
            WaterfallLowDb = s.WaterfallLowDb,
            WaterfallDirectionNormal = s.WaterfallDirectionNormal,
            GridMaxDb = s.GridMaxDb,
            GridMinDb = s.GridMinDb,
            ViewGrid = s.ViewGrid,
            ShowWaterfall = s.ShowWaterfall,
            WaterfallPalette = s.WaterfallPalette ?? "Enhanced",
        };
        s.HfBank.CopyFrom(live);
        s.LfBank.CopyFrom(live);
    }
}
