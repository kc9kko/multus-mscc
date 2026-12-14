using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MSCC.Core.Display;
using MSCC.Core.Domain;
using MSCC.Core.Logging;
using MSCC.Core.Protocol;
using MSCC.Core.Services;
using MSCC.Wpf;
using MSCC.Wpf.Controls;
using MSCC.Wpf.Favorites;
using MSCC.Wpf.PowerCal;
using MSCC.Wpf.RemoteAudio;

namespace MSCC.Wpf.ViewModels;

/// <summary>
/// ViewModel for the main application window.
/// </summary>
public partial class MainViewModel : ObservableObject, IDisposable
{
    private IRadioService _radioService;
    private readonly SwrMeterService _swrMeter = new();
    private bool _swrFaultLatched;
    private bool _swrTxInhibited;
    /// <summary>True after first SWR/FWD/REV extended packet from ms-sdr (SWR_METER_TO_GUI).</summary>
    private bool _swrFromMsSdr;

    /// <summary>True when UI radio model is Geminus (LF SWR profile). Set from MainWindow.</summary>
    public bool IsGeminusRadioModel { get; set; }


    internal IRadioService RadioService => _radioService;
    internal SwrMeterService SwrMeter => _swrMeter;

    [ObservableProperty]
    private RadioState _radioState = new();

    [ObservableProperty]
    private SpectrumUpdate? _currentSpectrum;

    /// <summary>S-meter needle, fractional S units 0–15 (cmd-073b).</summary>
    [ObservableProperty]
    private double _sMeter;

    /// <summary>cmd-070: last S-meter report in whole dBm (shown when SmeterShowDbm).</summary>
    [ObservableProperty]
    private int _sMeterDbm = -130;

    /// <summary>cmd-070: S-meter digital readout shows dBm instead of S units. Persisted SMETER_DBM.</summary>
    [ObservableProperty]
    private bool _smeterShowDbm;

    // ── External WiFi SWR meter ─────────────────────────────────────────
    [ObservableProperty]
    private double _swrValue = 1.0;

    [ObservableProperty]
    private double _swrForwardWatts;

    [ObservableProperty]
    private double _swrReflectedWatts;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SwrFaultShown))]
    private bool _swrFault;

    /// <summary>Meter RESET shown for the whole latch, not only while the latest packet says fault (cmd-121b port).</summary>
    public bool SwrFaultShown => SwrFault || _swrFaultLatched;

    [ObservableProperty]
    private double _swrThreshold = 2.0;

    [ObservableProperty]
    private bool _swrTxRf;

    [ObservableProperty]
    private string _swrStatusText = "";

    /// <summary>
    /// TX / fault power face on the analog meter (FWD 0–10 + SWR digital).
    /// True when SWR enabled and (PTT/TUN/RF or latched fault) — stays true on fault so RESET remains available.
    /// </summary>
    [ObservableProperty]
    private bool _showExternalSwrFace;

    /// <summary>
    /// Spectrum/waterfall display zoom (1–4×). Client viewport only — same 72 kHz pan data.
    /// </summary>
    [ObservableProperty]
    private double _spectrumZoom = 1.0;

    partial void OnSpectrumZoomChanged(double value)
    {
        // Keep slider sane; renderer clamps again.
        double z = Math.Clamp(value, 1.0, 4.0);
        if (Math.Abs(z - value) > 0.001)
            SpectrumZoom = z;
    }

    /// <summary>
    /// Analog S-meter peak needle (client-side). Default off. Persisted SMETER_PEAK.
    /// </summary>
    [ObservableProperty]
    private bool _peakNeedleOn;

    /// <summary>
    /// Analog S-meter hold / slow fall (client-side). Default on. Persisted SMETER_HOLD.
    /// </summary>
    [ObservableProperty]
    private bool _smeterHold = true;

    /// <summary>
    /// Analog ALC peak needle (client-side). Default off. Persisted ALC_PEAK.
    /// </summary>
    [ObservableProperty]
    private bool _alcPeakNeedleOn;

    /// <summary>
    /// Analog ALC hold / slow fall (client-side). Default on. Persisted ALC_HOLD.
    /// </summary>
    [ObservableProperty]
    private bool _alcHold = true;

    partial void OnPeakNeedleOnChanged(bool value)
    {
        SpectrumWaterfallSettings.SmeterPeak = value;
        SpectrumWaterfallSettings.Save();
    }

    partial void OnSmeterHoldChanged(bool value)
    {
        SpectrumWaterfallSettings.SmeterHold = value;
        SpectrumWaterfallSettings.Save();
    }

    partial void OnSmeterShowDbmChanged(bool value)
    {
        SpectrumWaterfallSettings.SmeterShowDbm = value;
        SpectrumWaterfallSettings.Save();
    }

    partial void OnAlcPeakNeedleOnChanged(bool value)
    {
        SpectrumWaterfallSettings.AlcPeak = value;
        SpectrumWaterfallSettings.Save();
    }

    partial void OnAlcHoldChanged(bool value)
    {
        SpectrumWaterfallSettings.AlcHold = value;
        SpectrumWaterfallSettings.Save();
    }

    [ObservableProperty]
    private int _powerOut;

    [ObservableProperty]
    private byte _lastReceivedOpcode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRemoteAudioAllowed))]
    [NotifyPropertyChangedFor(nameof(LaunchServersOptionEnabled))]
    private string _backendIp = "127.0.0.1";

    /// <summary>Launch Servers checkbox enabled only when Host is this PC (2026-11-25, as Avalonia).</summary>
    public bool LaunchServersOptionEnabled => IsThisPcHost(BackendIp);

    /// <summary>Newest first. Always includes 127.0.0.1. Max 4 (same as Avalonia).</summary>
    public ObservableCollection<string> RecentHosts { get; } = new() { "127.0.0.1" };

    private void RememberRecentHost(string? host)
    {
        var next = SpectrumWaterfallSettings.NormalizeHostRecent(host, RecentHosts);
        RecentHosts.Clear();
        foreach (string h in next)
            RecentHosts.Add(h);
        SpectrumWaterfallSettings.HostRecent = next.ToList();
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort */ }
    }

    [ObservableProperty]
    private int _backendPort = 8888;

    /// <summary>When true, call Start automatically on main window load (persisted AUTO_START_SERVERS).</summary>
    [ObservableProperty]
    private bool _autoStartServers;

    /// <summary>
    /// When true (default), Start also launches ms-sdr / recv / trans.
    /// When false, Start only connects (use with external Start-MsccServers.bat). Persisted LAUNCH_SERVERS.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartStopToolTip))]
    [NotifyPropertyChangedFor(nameof(IsRemoteAudioAllowed))]
    private bool _launchServersOnStart = true;

    // Favorites tab (client-side only — never sent to ms-sdr).
    // Master list holds all bands; UI shows one band at a time (same name OK on different bands).
    public ObservableCollection<FavoriteEntry> Favorites { get; } = new();

    /// <summary>Favorites for the currently selected band filter (bound to the DataGrid).</summary>
    public ObservableCollection<FavoriteEntry> FavoritesForBand { get; } = new();

    /// <summary>Band picker options for the Favorites tab.</summary>
    public ObservableCollection<string> FavoriteBandChoices { get; } = new()
    {
        "2200m", "630m", "160m", "80m", "60m", "40m", "30m", "20m", "17m", "15m", "12m", "10m", "gen"
    };

    [ObservableProperty]
    private string _favoriteBandFilter = "40m";

    [ObservableProperty]
    private string _favoriteNameInput = "";

    [ObservableProperty]
    private FavoriteEntry? _selectedFavorite;

    // ----- Power Cal tab (layout / client status; protocol wiring later) -----
    /// <summary>Per-band calibrated flags for CALIBRATION STATUS indicators (client-side file later).</summary>
    public ObservableCollection<PowerCalBandItem> PowerCalBandStatuses { get; } = new();

    /// <summary>Currently selected band number for Pwr Cal (160, 80, … 10). 0 = none.</summary>
    [ObservableProperty]
    private int _powerCalSelectedBand;

    [ObservableProperty]
    private int _powerCalSliderValue;

    [ObservableProperty]
    private string _powerCalStepLabel = "CALIBRATION STEP: —";

    [ObservableProperty]
    private bool _powerCalTxOn;

    /// <summary>True while manual CALIBRATE session is active (slider enabled, accept dialog on stop).</summary>
    [ObservableProperty]
    private bool _powerCalCalibrating;

    /// <summary>Last step from server 0xB4 (for cancel restore of previous value).</summary>
    private int _powerCalPreviousReceivedStep;

    /// <summary>
    /// True once ms-sdr (3.189+) reported that the radio has a calibration store (0x2D).
    /// Then the QRP CAL lamps follow the radio's power mask; otherwise client-settings.ini.
    /// </summary>
    private bool _radioCalHasStore;

    // Rx/Tx tab specific
    [ObservableProperty]
    private int _tunePowerPercent = 10;

    [ObservableProperty]
    private int _cwPowerPercent = 50;

    [ObservableProperty]
    private int _ssbPowerPercent = 50;

    [ObservableProperty]
    private int _amCarrierPercent = 30;

    [ObservableProperty]
    private int _fmPowerPercent = 50;

    /// <summary>
    /// MAIN operate panel: which power bank the quick slider targets.
    /// TUN → tune; CW → CW; AM → AM carrier; FM → FM drive; else → SSB.
    /// </summary>
    private enum OperatePowerBank
    {
        Tune,
        Cw,
        Ssb,
        Am,
        Fm
    }

    /// <summary>Same as AMP on. Clicking it sets AmpOn; clicking it again does nothing.</summary>
    public bool FullPower
    {
        get => AmpOn;
        set { if (AmpOn != value) AmpOn = value; }
    }

    /// <summary>Same as AMP off. Clicking it clears AmpOn; clicking it again does nothing.</summary>
    public bool QrpMode
    {
        get => !AmpOn;
        set { if (AmpOn == value) AmpOn = !value; }
    }

    [ObservableProperty]
    private bool _autoTune;

    [ObservableProperty]
    private int _txBandwidthIndex = 1; // 0=2.4, 1=2.7, 2=3.0, 3=5.5 kHz

    [ObservableProperty]
    private bool _nbOn;

    /// <summary>NB pulse width (µs), 50–510 (recv 3.152 uses at least ~42 µs anyway); default 200.</summary>
    [ObservableProperty]
    private int _nbPulse = 200;

    /// <summary>NB threshold sent to recv (0x82). recv 3.152: 1 = 8x the band level (blanks only
    /// big pulses) .. 1000 = 4x. The client offers three settings: Low 1 (8x), Med 500 (6x),
    /// High 750 (5x); default Med.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NbLevelIndex))]
    private int _nbThreshold = NbThresholdMed;

    public const int NbThresholdLow = 1;
    public const int NbThresholdMed = 500;
    public const int NbThresholdHigh = 750;

    /// <summary>0 = Low, 1 = Med, 2 = High: nearest of the three to <see cref="NbThreshold"/>
    /// (a value reported by the server may be anything 1..1009).</summary>
    public int NbLevelIndex => NbThreshold < 250 ? 0 : NbThreshold < 625 ? 1 : 2;

    private bool _suppressNbCommand;

    [ObservableProperty]
    private bool _nrOn;

    /// <summary>NR level sent with CMD_SET_NR (0xA3) while NR is on (recv 3.151 spectral NR,
    /// 1..100). The client offers Low 15 / Med 50 / High 85; NR button off = 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NrLevelIndex))]
    private int _nrLevel = NrLevelMed;

    public const int NrLevelLow = 15;
    public const int NrLevelMed = 50;
    public const int NrLevelHigh = 85;

    /// <summary>0 = Low, 1 = Med, 2 = High: nearest of the three to <see cref="NrLevel"/>
    /// (a level reported by the server may be anything 1..100).</summary>
    public int NrLevelIndex => NrLevel < 33 ? 0 : NrLevel < 68 ? 1 : 2;

    /// <summary>Suppress NR send while applying appliance → UI reports (0xA3).</summary>
    private bool _suppressNrCommand;

    /// <summary>Auto notch (AN). CMD_GET_SET_AUTO_NOTCH 0x8E — enable only.</summary>
    [ObservableProperty]
    private bool _anOn;

    /// <summary>Suppress AN send while applying appliance → UI reports (0x8E).</summary>
    private bool _suppressAnCommand;

    // AGC (level/mode) and AGC FAST RELEASE (time in ms)
    public ObservableCollection<string> AgcOptions { get; } = new ObservableCollection<string> { "SLOW", "MED", "FAST" };

    [ObservableProperty]
    private int _agcLevel;

    [ObservableProperty]
    private string _agcButtonText = "SLO";

    [ObservableProperty]
    private int _agcFastRelease = 500; // ms

    // Default Filters (Rx/Tx tab)
    public ObservableCollection<string> LowCutOptions { get; } = new ObservableCollection<string> { "500Hz", "300Hz", "200Hz", "100Hz", "75Hz" };
    public ObservableCollection<string> TxOptions { get; } = new ObservableCollection<string> { "2.4KHz", "2.7KHz", "3.0KHz", "5.5KHz" };
    public ObservableCollection<string> HighCutOptions { get; } = new ObservableCollection<string> { "5.5KHz", "4.0KHz", "3.0KHz", "2.7KHz", "2.4KHz" };
    public ObservableCollection<string> CwFilterOptions { get; } = new ObservableCollection<string> { "1.8KHz", "400Hz", "200Hz" };

    // CW tab (from original CW tab in mscc)
    public ObservableCollection<string> CwKeyerModeOptions { get; } = new ObservableCollection<string> { "STRAIGHT", "IAMBIC-A", "IAMBIC-B" };
    public ObservableCollection<string> CwSpacingOptions { get; } = new ObservableCollection<string> { "ELEMENT", "LETTER" };
    public ObservableCollection<string> CwPaddleOptions { get; } = new ObservableCollection<string> { "NORMAL", "REVERSE" };
    public ObservableCollection<string> CwWeightOptions { get; } = new ObservableCollection<string> { "25", "50", "75" };
    public ObservableCollection<string> CwPitchOptions { get; } = new ObservableCollection<string> { "400Hz", "600Hz", "800Hz", "1000Hz" };

    [ObservableProperty]
    private int _lowCutDefaultIndex;

    [ObservableProperty]
    private int _txDefaultIndex;

    [ObservableProperty]
    private int _highCutDefaultIndex;

    [ObservableProperty]
    private int _cwFilterDefaultIndex;

    // Main tab active filter/step buttons (cycling indices like original CW_Filter etc buttons)
    // Indices map to the options lists; Hz set to filter for spectrum etc; send index to backend
    [ObservableProperty] private int _lowCutIndex;
    [ObservableProperty] private string _lowCutLabel = "75Hz";
    [ObservableProperty] private int _highCutIndex;
    [ObservableProperty] private string _highCutLabel = "4.0KHz";
    [ObservableProperty] private int _cwFilterIndex;
    [ObservableProperty] private string _cwFilterLabel = "200Hz";
    [ObservableProperty] private int _stepIndex = 5;
    [ObservableProperty] private string _stepLabel = "1Hz";

    // Add this field at the class level (outside any method)
    private static int last_smeter = 0;
    
    /*private static int Db_to_Smeter(int dbm)
    {
        int smeter_value = 0;
        if (dbm <= -130)
        {
            smeter_value = 0;
        }
        else if (dbm <= -73)
        {
            // S1 to S9: 6 dB per S-unit, S9 = -73 dBm
            smeter_value = 9 + (dbm + 73) / 6;
            if (smeter_value < 1)
            {
                smeter_value = 1;
            }
        }
        else
        {
            // Above S9: 10 dB steps (S9+10, S9+20, S9+30+)
            int db_over_s9 = dbm + 73;
            int over_value = (db_over_s9 + 5) / 10; // round nearest
            if (over_value <= 0)
            {
                smeter_value = 9;
            }
            else if (over_value >= 3)
            {
                smeter_value = 12; // Firmware limit
            }
            else
            {
                smeter_value = 9 + over_value;
            }
        }

        // Asymmetric hysteresis (quick rise, slower fall)
        int hysteresis_threshold;

        if (smeter_value > last_smeter)
        {
            hysteresis_threshold = 1;   // Rise quickly
        }
        else
        {
            hysteresis_threshold = 2;   // Fall more slowly
        }

        if (Math.Abs(smeter_value - last_smeter) <= hysteresis_threshold)
        {
            smeter_value = last_smeter;
        }

        last_smeter = smeter_value;

        return smeter_value;
    }*/

    private static int Db_to_Smeter(int dbm)
    {
            int smeter_value = 0;

            if (dbm <= -130)
            {
                smeter_value = 0;
            }
            else if (dbm <= -73)
            {
                // S1 to S9: 6 dB per S-unit, S9 = -73 dBm.
                // cmd-070: nearest S unit. A tie (±3 dB) goes to the higher unit:
                // −76…−73 = S9, −82…−77 = S8. Floor(x + 0.5) does that.
                // Math.Round ToPositiveInfinity lifts every fraction, so −77 stayed S9.
                double steps = (dbm + 73) / 6.0;
                smeter_value = 9 + (int)Math.Floor(steps + 0.5);
                if (smeter_value < 1)
                {
                    smeter_value = 1;
                }
            }
            else
            {
                // Above S9: 10 dB steps (S9+10, S9+20, S9+30+)
                int db_over_s9 = dbm + 73;
                int over_value = (db_over_s9 + 5) / 10;   // round nearest

                if (over_value <= 0)
                {
                    smeter_value = 9;
                }
                else if (over_value >= 3)
                {
                    smeter_value = 12;                    // Firmware limit
                }
                else
                {
                    smeter_value = 9 + over_value;
                }
            }

            return smeter_value;
    }

    /// <summary>
    /// cmd-073b: smooth needle. dBm → fractional S units on the meter's own scale:
    /// 6 dB per unit up to S9 (−73 dBm), 10 dB per unit above (unit 10 = +10 … 15 = +60).
    /// The readout text still rounds to whole units (S9+10 style).
    /// </summary>
    private static double DbToSmeterNeedle(int dbm)
    {
        double units = dbm <= -73
            ? 9.0 + (dbm + 73) / 6.0
            : 9.0 + (dbm + 73) / 10.0;
        return Math.Clamp(units, 0.0, 15.0);
    }


    /*private static int Db_to_Smeter(int db)
    {
        if (db <= -130) return 0;
        if (db <= -121) return 1;
        if (db <= -115) return 2;
        if (db <= -109) return 3;
        if (db <= -103) return 4;
        if (db <= -97) return 5;
        if (db <= -91) return 6;
        if (db <= -85) return 7;
        if (db <= -79) return 8;
        if (db <= -73) return 9;
        if (db <= -63) return 10;
        if (db <= -53) return 11;
        if (db <= -43) return 12;
        if (db <= -33) return 13;
        if (db <= -23) return 14;
        if (db <= -13) return 15;
        return 0;
    }*/

    // CW tab properties (keyer, speed, pitch, hold, qsk)
    [ObservableProperty] private int _cwSpeed = 20;
    /// <summary>Farnsworth memory-play text WPM (0x76). 0=Off; 5–60.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CwMemTextWpmLabel))]
    private int _cwMemTextWpm;
    /// <summary>PADDLE checkbox: Farnsworth on the paddles (0x9D). ms-sdr keeps it in cw.ini and
    /// reports it at connect; ticking it sends 0x9D (not stored in the client).</summary>
    [ObservableProperty] private bool _cwPaddleFarnsworth;
    private bool _suppressPaddleFarnsCommand;
    [ObservableProperty] private int _cwKeyerMode = 1; // IAMBIC-A
    [ObservableProperty] private int _cwSpacing = 0;
    [ObservableProperty] private int _cwPaddle = 0;
    [ObservableProperty] private int _cwWeightIndex = 1; // 50
    [ObservableProperty] private int _cwPitchIndex = 1; // 600Hz
    [ObservableProperty] private int _cwHold = 100;
    /// <summary>AUTO hold (Ron 2026-11-26): hold set from the speeds, halfway between the
    /// keyer's letter gap and word gap, so transmit holds through letters and drops at words.</summary>
    [ObservableProperty] private bool _cwHoldAuto;
    [ObservableProperty] private bool _cwQsk = false;

    /// <summary>CW tab display: "Off" or numeric text WPM.</summary>
    public string CwMemTextWpmLabel =>
        CwMemTextWpm <= 0 ? "Off" : CwMemTextWpm.ToString();

    /// <summary>
    /// Settings: external electronic keyer / legacy radio.
    /// Maps to mscc.ini PROFICIO-MKII=0 when true, =1 when false (default).
    /// ms-sdr reads this only at process start — mid-session flip needs Stop/Start.
    /// </summary>
    [ObservableProperty] private bool _externalElectronicKeyer;

    /// <summary>PIC keyer CW controls (mode/speed/spacing/paddle/weight/CQ mem). Hold stays live.</summary>
    public bool PicKeyerControlsEnabled => !ExternalElectronicKeyer;

    private static readonly int[] LowCutHzValues = { 500, 300, 200, 100, 75 };
    /// <summary>Hi button labels. Indexes 5 and 6 are DIG-U only. HighCutOptions stays at five for the 0xDD list.</summary>
    private static readonly string[] HighCutButtonOptions =
        { "5.5KHz", "4.0KHz", "3.0KHz", "2.7KHz", "2.4KHz", "1.4KHz", "1.0KHz" };
    private static readonly int[] HighCutHzValues = { 5500, 4000, 3000, 2700, 2400, 1400, 1000 };

    /// <summary>Skip mode-profile and last-used writes while coercing a DIG-U-only Hi index.</summary>
    private bool _suppressHighCutPersist;

    private static int HighCutCount(RadioMode mode) => mode == RadioMode.DigU ? 7 : 5;

    /// <summary>
    /// DIG-U keeps 0..6. Other modes stay on 0..4; an index above 4 clamps to 4 (2.4 kHz).
    /// Negatives wrap the same way the Hi button always has.
    /// </summary>
    private static int NormalizeHighCut(int idx, RadioMode mode)
    {
        if (mode == RadioMode.DigU)
            return ((idx % 7) + 7) % 7;
        if (idx > 4)
            return 4;
        return ((idx % 5) + 5) % 5;
    }

    private static string HighCutButtonLabel(int index)
    {
        if (HighCutButtonOptions.Length == 0) return index.ToString();
        int i = Math.Clamp(index, 0, HighCutButtonOptions.Length - 1);
        return HighCutButtonOptions[i];
    }
    private static readonly int[] CwFilterHzValues = { 1800, 400, 200 };
    private static readonly int[] CwWeightValues = { 25, 50, 75 };
    private static readonly int[] CwPitchValues = { 400, 600, 800, 1000 };
    private static readonly string[] StepLabelsArr = { "100KHz", "10KHz", "1KHz", "100Hz", "10Hz", "1Hz" };
    private static readonly long[] StepHzValues = { 100000, 10000, 1000, 100, 10, 1 };

    [ObservableProperty]
    private int _forwardPower;

    [ObservableProperty]
    private int _reversePower;

    [ObservableProperty]
    private int _swr;

    // Aud/Sys tab - detailed Audio controls (0-24 level, bools)
    [ObservableProperty] private bool _compressionOn;

    /// <summary>
    /// Session-preferred CMP state (from server report or user while on P).
    /// Used to restore CMP when switching D → P. Not overwritten when CMP is forced off for D.
    /// </summary>
    private bool _sessionCompressionOn;
    private bool _suppressCompressionCommand;

    partial void OnCompressionOnChanged(bool value)
    {
        if (!_suppressCompressionCommand)
        {
            _ = _radioService.SetCompressionStateAsync(value);
            // Remember preferred state only while on phones (P), not while forced off for digital (D)
            if (!ActivePathDigital)
                _sessionCompressionOn = value;
        }
        else if (!ActivePathDigital)
        {
            // Server report while on P: remember for this session
            _sessionCompressionOn = value;
        }
        MonitorTextBoxText(
            $" CompressionOn set: {value}{(_suppressCompressionCommand ? " (from server)" : "")} sessionPreferred={_sessionCompressionOn}");
    }

    [ObservableProperty] private int _compressionLevel; // 0-24 db
    partial void OnCompressionLevelChanged(int value)
    {
        /* Skip send when adopting a server/remote-phones report (same as CompressionOn). */
        if (!_suppressCompressionCommand)
            _ = _radioService.SetCompressionLevelAsync(value);
        MonitorTextBoxText(
            $" CompressionLevel set: {value}{(_suppressCompressionCommand ? " (from server)" : "")}");
    }

    [ObservableProperty] private bool _monitorOn;
    partial void OnMonitorOnChanged(bool value) { _ = _radioService.SetMonitorAsync(value); MonitorTextBoxText($" MonitorOn set: {value}"); }

    /// <summary>Local radio path: Digital (VAC on radio PC) vs Phones. Independent of Remote window.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioDeviceButtonText))]
    [NotifyPropertyChangedFor(nameof(IsRemoteAudioActive))]
    [NotifyPropertyChangedFor(nameof(IsLocalPhonesSelected))]
    [NotifyPropertyChangedFor(nameof(IsLocalDigitalSelected))]
    [NotifyPropertyChangedFor(nameof(ActivePathDigital))]
    private bool _isDigitalAudio;

    /// <summary>Remote-window Phones vs Digital (this PC). Independent of local IsDigitalAudio.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioDeviceButtonText))]
    [NotifyPropertyChangedFor(nameof(ActivePathDigital))]
    private bool _remoteDigitalAudio;

    /// <summary>Master: this PC is the operator seat. Do not grey on Digital.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioDeviceButtonText))]
    [NotifyPropertyChangedFor(nameof(IsRemoteAudioActive))]
    [NotifyPropertyChangedFor(nameof(DigitalControlsEnabled))]
    [NotifyPropertyChangedFor(nameof(IsLocalPhonesSelected))]
    [NotifyPropertyChangedFor(nameof(IsLocalDigitalSelected))]
    [NotifyPropertyChangedFor(nameof(ActivePathDigital))]
    private bool _remoteAudio;

    public bool IsRemoteAudioActive => RemoteAudio;

    /// <summary>
    /// The audio path in use is Digital: the Remote choice while Remote is on, else the local one.
    /// CMP / COMPRESSION grey out only on this (bug 2026-11-30, Ron: Remote Phones greyed CMP when
    /// the local path was left on Digital).
    /// </summary>
    public bool ActivePathDigital => RemoteAudio ? RemoteDigitalAudio : IsDigitalAudio;
    private bool? _cmpPathDigital;

    /// <summary>Force CMP off entering a digital path, restore the phones preference leaving it.</summary>
    private void ReapplyCmpForPath()
    {
        bool d = ActivePathDigital;
        if (_cmpPathDigital == d) return;
        _cmpPathDigital = d;
        ApplyDigitalCmpRules(enteringDigital: d, leavingDigital: !d);
    }

    /// <summary>The radio's Pi has no local operator audio (0xAD report, Zero build): local
    /// Phones is greyed out and Digital is used. Cleared on disconnect.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocalPhonesAvailable))]
    [NotifyPropertyChangedFor(nameof(PhonesButtonToolTip))]
    private bool _noLocalOperatorAudio;

    public bool LocalPhonesAvailable => !NoLocalOperatorAudio;

    public string PhonesButtonToolTip => NoLocalOperatorAudio
        ? "Not available: this radio's Pi has no local audio. Use Digital or Remote."
        : "Local analog mic/speaker. While Remote is on: click to close Remote and take local Phones.";

    /// <summary>Main Phones gold only when Remote is off and local path is phones.</summary>
    public bool IsLocalPhonesSelected => !RemoteAudio && !IsDigitalAudio;

    /// <summary>Main Digital gold only when Remote is off and local path is digital.</summary>
    public bool IsLocalDigitalSelected => !RemoteAudio && IsDigitalAudio;

    /// <summary>Local Digital Vol/Mic — off while Remote; MSA1/VAC is the operator mic.</summary>
    public bool DigitalControlsEnabled => !RemoteAudio;

    /// <summary>
    /// Remote seat is only for Connect-only to another host.
    /// Launch Servers (local backends) and loopback both own COM/CAT on this PC.
    /// </summary>
    public bool IsRemoteAudioAllowed
    {
        get
        {
            if (LaunchServersOnStart)
                return false;
            string ip = (BackendIp ?? "").Trim();
            if (string.IsNullOrEmpty(ip))
                return false;
            return !ip.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                && !ip.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                && !ip.Equals("::1", StringComparison.OrdinalIgnoreCase);
        }
    }

    public string AudioDeviceButtonText => RemoteAudio
        ? (RemoteDigitalAudio ? "R-Digital" : "R-Phones")
        : (IsDigitalAudio ? "Digital" : "Phones");

    /// <summary>Keep shack speaker while remote RX is on (0x28 monitor bit). Default off.</summary>
    [ObservableProperty]
    private bool _remoteMonitorAtRadio;

    internal RemoteAfEngine? RemoteAf { get; private set; }
    private bool _remoteTxGuard;
    internal KenwoodCatPort? RemoteCat { get; private set; }
    internal event Action<string>? RemoteAfLog;

    private RemoteAfWindow? _remoteAfWindow;
    /// <summary>True while the client itself closes the Remote window (Remote off, Disconnect, exit),
    /// so only the user's X on the window turns Remote off (2026-11-29, Ron).</summary>
    private bool _closingRemoteAfByCode;
    private bool _vmDisposing;
    private bool _suppressAudioDeviceSend;
    private bool _remoteRxSent;
    private System.Net.IPAddress? _lastRemoteRxHost;

    private byte LocalAudioOpcode() =>
        IsDigitalAudio ? Opcodes.DIGITAL_SOUND_DEVICE : Opcodes.PHONES_SOUND_DEVICE;

    private void PersistLocalAndRemote()
    {
        SpectrumWaterfallSettings.AudioDeviceMode = IsDigitalAudio ? 0 : 1;
        SpectrumWaterfallSettings.RemoteAudio = RemoteAudio;
        SpectrumWaterfallSettings.RemoteDigital = RemoteDigitalAudio;
        SpectrumWaterfallSettings.RemoteMonitorAtRadio = RemoteMonitorAtRadio;
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort */ }
    }

    /// <summary>
    /// Same MSA1 9100/9101 either way. Opcode 2 = analog phones drive.
    /// Opcode 3 = line-level + USB CAL drive (local digital recipe) so WSJT can reach ~5 W.
    /// </summary>
    private byte RemoteWireOpcode() =>
        RemoteDigitalAudio ? Opcodes.REMOTE_DIGITAL_SOUND_DEVICE : Opcodes.REMOTE_SOUND_DEVICE;

    /// <summary>
    /// Push Remote HOST/CTRL + 0x9B 2/3, or restore local 0/1. Does not persist 2/3 as boot mode.
    /// </summary>
    private void PushAudioToRadio(string reason)
    {
        if (_suppressAudioDeviceSend) return;
        if (!_radioService.IsConnected)
        {
            MonitorTextBoxText($" Audio not sent (not connected) ({reason})");
            return;
        }

        if (RemoteAudio)
        {
            var ip = _radioService.GetLocalIPv4ToRemote();
            if (ip is null)
            {
                MonitorTextBoxText($" Remote RX HOST failed — no IPv4 route to {BackendIp} ({reason})");
                return;
            }
            _lastRemoteRxHost = ip;
            _ = PushRemoteRxAndModeAsync(ip, enable: true, reason);
        }
        else
        {
            _ = PushRemoteOffAndLocalAsync(reason);
        }
    }

    private async Task PushRemoteRxAndModeAsync(System.Net.IPAddress ip, bool enable, string reason)
    {
        try
        {
            await _radioService.SetRemoteRxAsync(
                ip, MsccAudioProtocol.DefaultPort, enable, RemoteMonitorAtRadio).ConfigureAwait(true);
            _remoteRxSent = enable;
            if (enable)
            {
                byte mode = RemoteWireOpcode();
                await _radioService.SetAudioDeviceAsync(mode).ConfigureAwait(true);
                string seat = mode == Opcodes.REMOTE_DIGITAL_SOUND_DEVICE
                    ? "Digital line-level (3)" : "Phones analog (2)";
                MonitorTextBoxText($" Remote RX HOST={ip}:9100 enable=1 monitor={(RemoteMonitorAtRadio ? 1 : 0)} → {seat} ({reason})");
            }
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Remote RX send failed: {ex.Message}");
        }
    }

    private async Task PushRemoteOffAndLocalAsync(string reason)
    {
        try
        {
            if (_remoteRxSent)
            {
                var ip = _lastRemoteRxHost ?? _radioService.GetLocalIPv4ToRemote()
                         ?? System.Net.IPAddress.Loopback;
                await _radioService.SetRemoteRxAsync(
                    ip, MsccAudioProtocol.DefaultPort, enable: false, RemoteMonitorAtRadio)
                    .ConfigureAwait(true);
                _remoteRxSent = false;
            }
            byte local = LocalAudioOpcode();
            await _radioService.SetAudioDeviceAsync(local).ConfigureAwait(true);
            MonitorTextBoxText(
                $" Remote RX off → {(local == 0 ? "Digital (0)" : "Phones (1)")} ({reason})");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Remote RX off failed: {ex.Message}");
        }
    }

    private void ApplyDigitalCmpRules(bool enteringDigital, bool leavingDigital)
    {
        if (enteringDigital)
        {
            if (CompressionOn)
            {
                CompressionOn = false;
                MonitorTextBoxText(" CMP forced OFF for digital audio (D); session preferred preserved");
            }
        }
        else if (leavingDigital)
        {
            if (CompressionOn != _sessionCompressionOn)
                CompressionOn = _sessionCompressionOn;
            else
                _ = _radioService.SetCompressionStateAsync(_sessionCompressionOn);
            MonitorTextBoxText($" CMP restored for phones/remote: {_sessionCompressionOn} → sent to server");
        }
    }

    partial void OnIsDigitalAudioChanged(bool value)
    {
        if (_suppressAudioDeviceSend) return;
        ReapplyCmpForPath();
        PersistLocalAndRemote();
        OnPropertyChanged(nameof(AudioDeviceButtonText));
        OnPropertyChanged(nameof(IsLocalPhonesSelected));
        OnPropertyChanged(nameof(IsLocalDigitalSelected));
        // Local path must not poke Remote window / MSA1 seat.
        if (RemoteAudio)
            return;
        PushAudioToRadio(value ? "path→D" : "path→P");
        NotifyMainOperatePower();
    }

    partial void OnRemoteDigitalAudioChanged(bool value)
    {
        if (_suppressAudioDeviceSend) return;
        // Keep the Phones / Digital choice across starts (Remote itself still starts off).
        SpectrumWaterfallSettings.RemoteDigital = value;
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort */ }
        ReapplyCmpForPath();
        UpdateRemoteDigitalTxGuard();
        if (!RemoteAudio) return;
        PushAudioToRadio(value ? "R-path→D" : "R-path→P");
        ApplyRemoteAfDevicesAndRestart(value ? "R-path→D" : "R-path→P");
        if (value) StartRemoteCat(); else StopRemoteCat();
        _remoteAfWindow?.RefreshPath();
        NotifyMainOperatePower();
        OnPropertyChanged(nameof(AudioDeviceButtonText));
    }

    partial void OnRemoteAudioChanged(bool value)
    {
        if (_suppressAudioDeviceSend) return;
        if (value && !IsRemoteAudioAllowed)
        {
            _suppressAudioDeviceSend = true;
            try { RemoteAudio = false; }
            finally { _suppressAudioDeviceSend = false; }
            MonitorTextBoxText(" Remote Audio blocked: Launch Servers / local 127.0.0.1 owns CAT. Connect-only to a remote host to use Remote.");
            PersistLocalAndRemote();
            UpdateRemoteDigitalTxGuard();
            return;
        }
        ReapplyCmpForPath();
        PersistLocalAndRemote();
        if (value)
        {
            PushAudioToRadio("Remote ON");
            StartRemoteAf("Remote ON");
        }
        else
        {
            PushAudioToRadio("Remote OFF");
            StopRemoteAf(closeWindow: true);
        }
        UpdateRemoteDigitalTxGuard();
        NotifyMainOperatePower();
    }

    partial void OnRemoteMonitorAtRadioChanged(bool value)
    {
        SpectrumWaterfallSettings.RemoteMonitorAtRadio = value;
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort */ }
        if (_suppressAudioDeviceSend) return;
        if (RemoteAudio && _radioService.IsConnected)
            PushAudioToRadio("monitor");
    }

    private void StartRemoteAf(string reason)
    {
        if (!IsRemoteAudioAllowed)
        {
            MonitorTextBoxText($" Remote AF not started ({reason}): local Launch Servers / loopback");
            return;
        }
        try { RemotePhonesLauncher.StopAll(); } catch { /* in-UI AF replaces exe */ }
        RemoteAf ??= new RemoteAfEngine();
        RemoteAf.Log -= OnRemoteAfEngineLog;
        RemoteAf.Log += OnRemoteAfEngineLog;
        RemoteAf.PlayVolume = SpectrumWaterfallSettings.RemotePlayVolume / 100f;
        /* R-Digital: WSJT/VAC already has Pwr. Don't apply the phones Mic slider (default 80). */
        RemoteAf.MicVolume = SpectrumWaterfallSettings.RemoteMicVolumeLinear(RemoteDigitalAudio);
        RemoteAf.PlayMuted = SpectrumWaterfallSettings.RemotePlayMute;
        ApplyRemoteAfDevices();
        // Before capture, so the first Digital receive packets are already silence.
        RemoteAf.ApplyDigitalGuard(RemoteDigitalAudio, PttOn || TuneMode);
        try
        {
            RemoteAf.StartRx();
            string host = (BackendIp ?? "").Trim();
            if (string.IsNullOrEmpty(host))
                host = "127.0.0.1";
            RemoteAf.StartMic(host);
            string seat = RemoteDigitalAudio ? "Digital VAC" : "Phones";
            MonitorTextBoxText($" Remote AF started ({reason}) {seat} TX host={host}:9101 play={RemoteAf.PlayDeviceIndex} mic={RemoteAf.MicDeviceIndex} micVol={RemoteAf.MicVolume:0.00}");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Remote AF start failed: {ex.Message}");
        }
        if (RemoteDigitalAudio)
            StartRemoteCat();
        else
        {
            StopRemoteCat();
            MonitorTextBoxText(" CAT idle (phones remote — PTT/tune in MSCC)");
        }
        ShowRemoteAfWindow();
        UpdateRemoteDigitalTxGuard();
    }

    private void StopRemoteAf(bool closeWindow)
    {
        StopRemoteCat();
        try { RemoteAf?.Stop(); } catch { /* ignore */ }
        if (closeWindow)
            CloseRemoteAfWindow();
    }

    private void StartRemoteCat()
    {
        if (!RemoteDigitalAudio)
            return;
        try
        {
            RemoteCat?.Stop();
            RemoteCat = new KenwoodCatPort();
            RemoteCat.Log += OnRemoteAfEngineLog;
            var cat = RemoteCat.Engine;
            cat.GetFrequencyHz = () => RadioState.ActiveVfo.FrequencyHz;
            cat.GetTransmitting = () => PttOn || RadioState.IsTransmitting;
            cat.GetSwr = () => SwrValue;   // RM1 reports the SWR the client shows (meter direct or via ms-sdr)
            cat.GetModeDigit = () => KenwoodTs2000.ModeDigitFromName(FormatModeDisplay(RadioState.ActiveVfo.Mode));
            cat.SetFrequencyHz = hz => RunOnUi(() =>
            {
                string before = RadioState.CurrentBand ?? "";
                TuneToFrequency(hz);
                string after = GetBandNameForFrequency(hz);
                if (!string.IsNullOrEmpty(after) && after != "?" &&
                    !string.Equals(before, after, StringComparison.OrdinalIgnoreCase))
                    RequestAutoTune("Remote CAT band change");
            });
            cat.SetModeDigit = d => RunOnUi(() =>
            {
                ActiveMode = KenwoodTs2000.ModeNameFromDigit(d, preferDigU: RemoteDigitalAudio);
            });
            cat.SetPtt = tx => RunOnUi(() => { PttOn = tx; });
            // WSJT-X right-click Tune (AC111;) = press TUN, as ms-sdr does locally.
            cat.GetTuning = () => TuneMode;
            cat.SetTune = on => RunOnUi(() => { if (TuneMode != on) TuneMode = on; });
            RemoteCat.Start(CommPortConfig.Load());
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" CAT start failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Settings COM port / baud / PTT line saved: if Remote Digital CAT is open, reopen it so the
    /// new comm-port.ini applies now (CAT reads it only when it opens).
    /// </summary>
    internal void ReopenRemoteCatForNewSettings()
    {
        if (!RemoteAudio || !RemoteDigitalAudio || RemoteCat == null)
            return;
        MonitorTextBoxText(" CAT settings changed — reopening Remote CAT");
        StartRemoteCat();
        _remoteAfWindow?.RefreshPath();
    }

    private void StopRemoteCat()
    {
        try
        {
            if (RemoteCat != null)
            {
                RemoteCat.Log -= OnRemoteAfEngineLog;
                RemoteCat.Stop();
                MonitorTextBoxText(" CAT closed (Remote off — COM free for local ms-sdr)");
            }
        }
        catch { /* ignore */ }
        RemoteCat = null;
    }

    internal void ApplyRemoteAfDevices()
    {
        if (RemoteAf == null) return;
        int play = ResolveRemotePlayDevice();
        int mic = ResolveRemoteMicDevice();
        RemoteAf.PlayDeviceIndex = play;
        RemoteAf.MicDeviceIndex = mic;
        if (RemoteDigitalAudio)
        {
            RemoteAf.ApplyEq(false, 0, 0, 0);
            MonitorTextBoxText($" Digital VAC play idx={play} mic idx={mic}");
            if (play < 0 || mic < 0)
                MonitorTextBoxText(" Digital: pick Play/Mic in the Remote window, or set Speaker/Mic in Settings (CABLE Input / CABLE Output)");
        }
        else
        {
            RemoteAf.ApplyEq(
                SpectrumWaterfallSettings.RemoteEqEnabled,
                SpectrumWaterfallSettings.RemoteEqLowDb,
                SpectrumWaterfallSettings.RemoteEqMidDb,
                SpectrumWaterfallSettings.RemoteEqHighDb);
        }
    }

    internal void ApplyRemoteAfDevicesAndRestart(string reason)
    {
        if (!RemoteAudio || RemoteAf == null) return;
        ApplyRemoteAfDevices();
        RemoteAf.MicVolume = SpectrumWaterfallSettings.RemoteMicVolumeLinear(RemoteDigitalAudio);
        RestartRemoteAfRx();
        RestartRemoteAfMic();
        MonitorTextBoxText($" Remote AF devices restarted ({reason})");
    }

    /// <summary>
    /// Playback device for the current Remote path. Phones: saved name, then the old saved index.
    /// Digital: saved name, then Settings Digital Speaker, then any VAC (as Avalonia 1.6.80).
    /// </summary>
    internal int ResolveRemotePlayDevice()
    {
        var devs = RemoteAfEngine.PlayDevices;
        if (RemoteDigitalAudio)
        {
            int i = FindSavedAfDevice(devs, SpectrumWaterfallSettings.RemoteDigiPlayDeviceName);
            if (i < 0) i = FindNamedAfDevice(devs, AudioDeviceConfig.Load().DigitalSpeaker);
            if (i < 0) i = FindVacAfDevice(devs);
            return i;
        }
        int p = FindSavedAfDevice(devs, SpectrumWaterfallSettings.RemotePlayDeviceName);
        return p >= 0 ? p : SpectrumWaterfallSettings.RemotePlayDeviceIndex;
    }

    /// <summary>Capture device for the current Remote path (same order as play).</summary>
    internal int ResolveRemoteMicDevice()
    {
        var devs = RemoteAfEngine.MicDevices;
        if (RemoteDigitalAudio)
        {
            int i = FindSavedAfDevice(devs, SpectrumWaterfallSettings.RemoteDigiMicDeviceName);
            if (i < 0) i = FindNamedAfDevice(devs, AudioDeviceConfig.Load().DigitalMic);
            if (i < 0) i = FindVacAfDevice(devs);
            return i;
        }
        int m = FindSavedAfDevice(devs, SpectrumWaterfallSettings.RemoteMicDeviceName);
        return m >= 0 ? m : SpectrumWaterfallSettings.RemoteMicDeviceIndex;
    }

    /// <summary>Remember a device picked in the Remote window, by name, for the current path.</summary>
    internal void SaveRemoteDeviceChoice(bool play, int index)
    {
        var devs = play ? RemoteAfEngine.PlayDevices : RemoteAfEngine.MicDevices;
        string name = "";
        foreach (var d in devs)
        {
            if (d.Index == index) { name = d.Name ?? ""; break; }
        }
        if (RemoteDigitalAudio)
        {
            if (play) SpectrumWaterfallSettings.RemoteDigiPlayDeviceName = name;
            else SpectrumWaterfallSettings.RemoteDigiMicDeviceName = name;
        }
        else if (play)
        {
            SpectrumWaterfallSettings.RemotePlayDeviceIndex = index;
            SpectrumWaterfallSettings.RemotePlayDeviceName = name;
        }
        else
        {
            SpectrumWaterfallSettings.RemoteMicDeviceIndex = index;
            SpectrumWaterfallSettings.RemoteMicDeviceName = name;
        }
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort */ }
        MonitorTextBoxText($" Remote {(RemoteDigitalAudio ? "Digital" : "Phones")} {(play ? "play" : "mic")} saved: {(name.Length > 0 ? name : "(default)")}");
    }

    /// <summary>Exact saved-name match (empty = none).</summary>
    private static int FindSavedAfDevice(IReadOnlyList<(int Index, string Name)> devices, string savedName)
    {
        string want = (savedName ?? "").Trim();
        if (want.Length == 0 || devices == null)
            return -1;
        foreach (var d in devices)
        {
            if (d.Index >= 0 && string.Equals((d.Name ?? "").Trim(), want, StringComparison.OrdinalIgnoreCase))
                return d.Index;
        }
        return -1;
    }

    /// <summary>Match digital-speaker.ini / digital-microphone.ini against WASAPI/WaveIn names.</summary>
    internal static int FindNamedAfDevice(IReadOnlyList<(int Index, string Name)> devices, string savedKey)
    {
        string want = (savedKey ?? "").Trim();
        if (string.IsNullOrEmpty(want) || devices == null)
            return -1;
        foreach (var d in devices)
        {
            if (d.Index < 0)
                continue;
            string key = AudioDeviceConfig.ToMatchKey(d.Name);
            if (string.Equals(key, want, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(d.Name) && d.Name.Contains(want, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(key) && want.StartsWith(key, StringComparison.OrdinalIgnoreCase)))
                return d.Index;
        }
        return -1;
    }

    /// <summary>CABLE / VB-Audio / VirtualA-B if Settings names are empty.</summary>
    internal static int FindVacAfDevice(IReadOnlyList<(int Index, string Name)> devices)
    {
        if (devices == null) return -1;
        string[] hints = { "CABLE", "VB-Audio", "Virtual Cable", "VirtualA", "VirtualB" };
        foreach (var d in devices)
        {
            if (d.Index < 0 || string.IsNullOrEmpty(d.Name)) continue;
            foreach (string h in hints)
            {
                if (d.Name.IndexOf(h, StringComparison.OrdinalIgnoreCase) >= 0)
                    return d.Index;
            }
        }
        return -1;
    }

    internal void RestartRemoteAfRx()
    {
        if (!RemoteAudio || RemoteAf == null) return;
        RemoteAf.PlayDeviceIndex = ResolveRemotePlayDevice();
        try { RemoteAf.StartRx(); } catch (Exception ex) { MonitorTextBoxText($" RX restart: {ex.Message}"); }
    }

    internal void RestartRemoteAfMic()
    {
        if (!RemoteAudio || RemoteAf == null) return;
        RemoteAf.MicDeviceIndex = ResolveRemoteMicDevice();
        string host = (BackendIp ?? "").Trim();
        if (string.IsNullOrEmpty(host))
            host = "127.0.0.1";
        try { RemoteAf.StartMic(host); } catch (Exception ex) { MonitorTextBoxText($" Mic restart: {ex.Message}"); }
    }

    private void OnRemoteAfEngineLog(string msg)
    {
        MonitorTextBoxText(" Remote AF: " + msg);
        RemoteAfLog?.Invoke(msg);
    }

    private void ShowRemoteAfWindow()
    {
        var disp = Application.Current?.Dispatcher;
        if (disp == null)
        {
            MonitorTextBoxText(" Remote AF window: no dispatcher");
            return;
        }
        if (!disp.CheckAccess())
        {
            disp.BeginInvoke(ShowRemoteAfWindow);
            return;
        }
        // Checkbox click is a bad time to Show() a Window — defer until idle.
        disp.BeginInvoke(new Action(ShowRemoteAfWindowCore), DispatcherPriority.ApplicationIdle);
    }

    private void ShowRemoteAfWindowCore()
    {
        try
        {
            if (_remoteAfWindow != null)
            {
                if (!_remoteAfWindow.IsLoaded)
                {
                    CloseRemoteAfWindow();
                }
                else
                {
                    if (_remoteAfWindow.WindowState == WindowState.Minimized)
                        _remoteAfWindow.WindowState = WindowState.Normal;
                    _remoteAfWindow.Show();
                    _remoteAfWindow.Activate();
                    MonitorTextBoxText(" Remote AF window activated");
                    return;
                }
            }

            var window = new RemoteAfWindow { DataContext = this };
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_remoteAfWindow, window))
                    _remoteAfWindow = null;
                // X on the Remote window = leave Remote (back to the local Phones / Digital path).
                if (!_closingRemoteAfByCode && !_vmDisposing && RemoteAudio)
                {
                    MonitorTextBoxText(" Remote AF window closed with X: Remote off");
                    RemoteAudio = false;
                }
                else
                {
                    MonitorTextBoxText(" Remote AF window closed");
                }
            };
            _remoteAfWindow = window;
            window.Show();
            window.Activate();
            MonitorTextBoxText(" Remote AF window opened");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Remote AF window FAILED: {ex.GetType().Name}: {ex.Message}");
            MonitorTextBoxText(" " + ex.StackTrace);
            CloseRemoteAfWindow();
        }
    }

    private void CloseRemoteAfWindow()
    {
        _closingRemoteAfByCode = true;
        try { _remoteAfWindow?.Close(); } catch { /* ignore */ }
        finally { _closingRemoteAfByCode = false; }
        _remoteAfWindow = null;
    }

    /// <summary>
    /// TUN button on main tab: activates TUNE mode (carrier for antenna tuning) using rig tune command and TUNE mode.
    /// </summary>
    [ObservableProperty] private bool _tuneMode;
    partial void OnTuneModeChanged(bool value)
    {
        if (!value && _autoTuneRunning) EndAutoTune("TUNE ended");
        UpdateRemoteDigitalTxGuard();
        // 11.2.0: with 2 TONE armed, TUN sends the two-tone test signal in SSB instead of a carrier
        if (value && TwoToneArmed)
        {
            StartTwoToneTx();
            return;
        }
        if (!value && _twoToneActive)
        {
            StopTwoToneTx();
            return;
        }
        if (value)
        {
            _previousMode = RadioState.ActiveVfo.Mode;
            RadioState.ActiveVfo.Mode = RadioMode.TUNE;
            if (!_suppressTransmitCommands && !TxSetByServer)
            {
                _ = _radioService.SetModeAsync("TUNE");
                _ = _radioService.SetAutoTuneAsync(true);
                // Use the tune power from Rx/Tx tab
                _ = _radioService.SetTunePowerAsync(TunePowerPercent);
            }
        }
        else
        {
            RadioState.ActiveVfo.Mode = _previousMode;
            if (!_suppressTransmitCommands && !TxSetByServer)
            {
                _ = _radioService.SetModeAsync(FormatModeDisplay(_previousMode));
                _ = _radioService.SetAutoTuneAsync(false);
            }
        }
        MonitorTextBoxText($" TuneMode set: {value}");
        // Returning to RX: clear ALC if neither PTT nor TUN is keyed
        MaybeZeroAlcMeterOnRx();
        NotifyMainOperatePower();
    }

    /// <summary>
    /// 2 TONE button (RX/TX tab): arms the two-tone test. TUN then keys SSB (USB unless already
    /// USB/LSB) with 700 + 1900 Hz from trans in place of the mic (0x88), through the voice path
    /// (ALC, filter, drive). Level = SSB power slider. Stays armed until pressed again or Stop.
    /// </summary>
    [ObservableProperty] private bool _twoToneArmed;
    private bool _twoToneActive;
    private RadioMode _twoTonePrevMode = RadioMode.USB;
    private bool _twoToneModeChanged;

    [RelayCommand]
    private void ToggleTwoTone()
    {
        if (TuneMode)
        {
            MonitorTextBoxText(" 2 TONE: turn TUN off first");
            return;
        }
        TwoToneArmed = !TwoToneArmed;
        MonitorTextBoxText($" 2 TONE {(TwoToneArmed ? "armed (TUN sends two tones)" : "off")}");
    }

    private void StartTwoToneTx()
    {
        _twoToneActive = true;
        _twoTonePrevMode = RadioState.ActiveVfo.Mode;
        _twoToneModeChanged = _twoTonePrevMode is not (RadioMode.USB or RadioMode.LSB);
        if (_twoToneModeChanged)
            RadioState.ActiveVfo.Mode = RadioMode.USB;
        RadioState.IsTransmitting = true;
        string mode = FormatModeDisplay(RadioState.ActiveVfo.Mode);
        if (!_suppressTransmitCommands && !TxSetByServer)
            _ = StartTwoToneTxAsync(_twoToneModeChanged ? mode : null);
        MonitorTextBoxText($" 2 TONE TX on ({mode}{(_twoToneModeChanged ? ", switched from " + FormatModeDisplay(_twoTonePrevMode) : "")})");
        NotifyMainOperatePower();
    }

    private async Task StartTwoToneTxAsync(string? setMode)
    {
        try
        {
            if (setMode != null)
            {
                await _radioService.SetModeAsync(setMode);
                await Task.Delay(50);
            }
            await _radioService.SetTwoToneAsync(true);
            await _radioService.SetTransmitAsync(true);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" 2 TONE start error: {ex.Message}");
        }
    }

    private void StopTwoToneTx()
    {
        _twoToneActive = false;
        RadioState.IsTransmitting = false;
        bool restore = _twoToneModeChanged;
        _twoToneModeChanged = false;
        if (restore)
            RadioState.ActiveVfo.Mode = _twoTonePrevMode;
        if (!_suppressTransmitCommands && !TxSetByServer)
            _ = StopTwoToneTxAsync(restore ? FormatModeDisplay(_twoTonePrevMode) : null);
        MonitorTextBoxText($" 2 TONE TX off{(restore ? ", mode back to " + FormatModeDisplay(_twoTonePrevMode) : "")}");
        MaybeZeroAlcMeterOnRx();
        NotifyMainOperatePower();
    }

    private async Task StopTwoToneTxAsync(string? restoreMode)
    {
        try
        {
            await _radioService.SetTransmitAsync(false);
            await _radioService.SetTwoToneAsync(false);
            if (restoreMode != null)
                await _radioService.SetModeAsync(restoreMode);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" 2 TONE stop error: {ex.Message}");
        }
    }

    /// <summary>
    /// PTT button: keys the transmitter (PTT on/off). Uses CMD_SET_TX_ON.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PttLit))]
    private bool _pttOn;

    /// <summary>PTT button red: host PTT, or WSJT-X / CAT keyed the radio through ms-sdr (0xBC). Port of Avalonia cmd-121.</summary>
    public bool PttLit => PttOn || TxSetByServer;

    partial void OnPttOnChanging(bool value)
    {
        if (value && _autoTuneRunning) EndAutoTune("PTT");
    }
    partial void OnPttOnChanged(bool value)
    {
        if (_swrTxInhibited && value)
        {
            MonitorTextBoxText(" PTT blocked — SWR fault active (RESET meter first)");
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (_swrTxInhibited && PttOn)
                    PttOn = false;
            });
            return;
        }

        if (value && !TxSetByServer && !_suppressTransmitCommands && TxAudioNotSetReason() is string why)
        {
            MonitorTextBoxText(" PTT blocked: " + why);
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (PttOn)
                    PttOn = false;
                MessageBox.Show(why, "MSCC", MessageBoxButton.OK, MessageBoxImage.Information);
            });
            return;
        }

        RadioState.IsTransmitting = value;
        if (!_suppressTransmitCommands && !TxSetByServer)
            _ = _radioService.SetTransmitAsync(value);
        MonitorTextBoxText($" PttOn set: {value}");
        UpdateRemoteDigitalTxGuard();
        // Returning to RX: clear ALC if neither PTT nor TUN is keyed
        MaybeZeroAlcMeterOnRx();
        UpdateShowExternalSwrFace();
    }

    /// <summary>
    /// Remote Digital only. While not keyed the mic sends zeros. While keyed, receive playback
    /// is silence (jitter buffer keeps running) and the mic sends zeros for 400 ms after key-down.
    /// Phones remote is left alone.
    /// </summary>
    private void UpdateRemoteDigitalTxGuard()
    {
        bool inDigital = RemoteAudio && RemoteDigitalAudio;
        bool keyed = PttOn || TuneMode;
        bool guard = inDigital && keyed;
        RemoteAf?.ApplyDigitalGuard(inDigital, keyed);
        if (guard == _remoteTxGuard)
            return;
        _remoteTxGuard = guard;
        MonitorTextBoxText(guard
            ? " Remote AF: TX guard — RX playback muted, mic dump 400 ms"
            : " Remote AF: TX guard off");
    }

    /// <summary>Voice/digital TX needs a local mic for the current audio path. Null = OK to key.</summary>
    private string? TxAudioNotSetReason()
    {
        // Host on another machine (no local servers) or Remote audio (mic is on the remote PC): not ours to judge.
        if (!_launchServersOnStart || RemoteAudio) return null;
        var mode = RadioState.ActiveVfo.Mode;
        if (TuneMode || mode is RadioMode.CW or RadioMode.TUNE) return null;
        var ins = AudioDeviceConfig.GetInputDevices();
        bool digital = IsDigitalAudio || mode == RadioMode.DigU;
        string file = digital ? AudioDeviceConfig.DigitalMicFile : AudioDeviceConfig.OperatorMicFile;
        string key = AudioDeviceConfig.ReadIni(file).Trim();
        if (key.Length > 0 && AudioDeviceConfig.SavedKeyMatchesDevice(key, ins)) return null;
        return digital
            ? "Set up digital audio (Digital Mic) in the Settings tab to transmit in digital modes."
            : "Set up audio (Mic) in the Settings tab to transmit voice.";
    }

    /// <summary>
    /// True when ms-sdr server is controlling TX state (via 0xBC). Disables user PTT/TUN controls.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PttLit))]
    private bool _txSetByServer;

    [ObservableProperty] private bool _canUserControlTransmit = true;

    partial void OnTxSetByServerChanged(bool value)
    {
        CanUserControlTransmit = !value;
        ToggleTuneCommand.NotifyCanExecuteChanged();
        TogglePttCommand.NotifyCanExecuteChanged();
        UpdateShowExternalSwrFace();   // cmd-121 port: CAT TX shows the FWD / SWR face too
    }

    [ObservableProperty] private bool _ampOn;
    private bool _suppressAmpCommand;

    /// <summary>
    /// QRP CAL tab is only available when AMP is inactive (not highlighted).
    /// Matches original: transceiver power cal when not in PA/QRO path.
    /// </summary>
    public bool IsPowerCalTabEnabled => !AmpOn;

    /// <summary>
    /// AMP CAL tab is only available when AMP is active (original AMP_groupBox3.Enabled with PA on).
    /// </summary>
    public bool IsAmpCalTabEnabled => AmpOn;

    /// <summary>
    /// TX IQ tab is only available in QRP (AMP off). TX IQ balance must not run with PA/QRO path.
    /// </summary>
    public bool IsTxIqTabEnabled => !AmpOn;

    // ----- TX IQ tab (manual TX I/Q balance; original IQBD_TX_groupBox; no auto cal) -----
    public ObservableCollection<PowerCalBandItem> TxIqBandItems { get; } = new();

    [ObservableProperty] private int _txIqSelectedBand;
    [ObservableProperty] private int _txIqOffset;          // −200…+200
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TxIqPhaseText))]
    private int _txIqPhase;                                 // steps of 0.05 deg, ±100 on the slider
    public string TxIqPhaseText => $"{TxIqPhase} ({TxIqPhase * 0.05:+0.00;-0.00;0.00}°)";
    private bool _suppressTxIqPhase;
    [ObservableProperty] private int _txIqPower = 100;     // cal tune power 0–100
    [ObservableProperty] private bool _txIqTxOn;
    [ObservableProperty] private string _txIqStatus = "Select a band (QRP only).";
    [ObservableProperty] private bool _txIqCommitting;

    private bool _txIqTabActive;
    private OperatingStateSnapshot? _preTxIqState;
    private bool _suppressTxIqOffset;
    private bool _suppressTxIqPower;

    // ----- RX IQ tab (original Freq Cal IQ_groupBox3). Full manual path: 0x58/0x55/0x52/0x57/0x8D. -----
    /// <summary>True after successful START (band resolved + 0x58 + 0x55 RX sent).</summary>
    [ObservableProperty] private bool _rxIqSessionActive;

    /// <summary>I/Q balance offset (−200…+200; original LefthScrollBar1 → 0x52).</summary>
    [ObservableProperty] private int _rxIqOffset;

    /// <summary>Fine LO offset in Hz (−1000…+2009 original IQ_Freq_hScrollBar1).</summary>
    [ObservableProperty] private int _rxIqFreqOffsetHz;

    /// <summary>Add +24 kHz to LO (image nulling aid).</summary>
    [ObservableProperty] private bool _rxIqUp24k;

    /// <summary>Band label e.g. "40m".</summary>
    [ObservableProperty] private string _rxIqBandLabel = "—";

    /// <summary>Displayed tune frequency MHz.KKK.HHH (base [+24k] [+fine]).</summary>
    [ObservableProperty] private string _rxIqFreqDisplay = "—.—.—";

    [ObservableProperty] private string _rxIqStatus =
        "Select an amateur band on MAIN, then START. BAND/FREQ use last-used for that band.";

    [ObservableProperty] private bool _rxIqCommitting;

    /// <summary>Base IQ_RX_Freq (Hz) for current session — last-used on selected band.</summary>
    private long _rxIqBaseFreqHz;

    /// <summary>Band meters (160…10) for 0x58.</summary>
    private int _rxIqBandMeters;

    private bool _rxIqTabActive;
    private bool _suppressRxIqFreqTune;
    private bool _suppressRxIqOffset;

    // ----- AMP CAL tab (POWER AMPLIFIER; layout matches TRANS CAL status + band select) -----
    /// <summary>Per-band amp calibrated flags + selection for AMP CAL UI.</summary>
    public ObservableCollection<PowerCalBandItem> AmpCalBandStatuses { get; } = new();

    /// <summary>Currently selected amp-cal band number (160…10). 0 = none.</summary>
    [ObservableProperty]
    private int _ampCalSelectedBand;

    [ObservableProperty]
    private int _ampCalSliderValue = -99;

    [ObservableProperty]
    private string _ampCalStepLabel = "STEP: 0";

    /// <summary>AMP CAL TX (tune carrier) active — original PA_TX_button8 / Tuning_Mode.</summary>
    [ObservableProperty]
    private bool _ampCalTxOn;

    /// <summary>AMP CAL manual calibrate session active (slider enabled) — original PA_Manual_Calibrate.</summary>
    [ObservableProperty]
    private bool _ampCalCalibrating;

    private bool _suppressAmpCalSlider;

    partial void OnAmpOnChanged(bool value)
    {
        // Skip PA_BYPASS send when applying a server report (bidirectional 0xF7).
        if (!_suppressAmpCommand)
            _ = _radioService.SetPaBypassAsync(value);

        // Dual Tune Power: AMP on and AMP off each have their own stored value.
        // On AMP change, apply the matching value and send it to ms_sdr (0xE9).
        ApplyTunePowerForAmpState(value);

        OnPropertyChanged(nameof(IsPowerCalTabEnabled));
        OnPropertyChanged(nameof(IsAmpCalTabEnabled));
        OnPropertyChanged(nameof(IsTxIqTabEnabled));
        OnPropertyChanged(nameof(QrpMode));
        OnPropertyChanged(nameof(FullPower));
        // If AMP turns on while TX IQ was active, force leave path is handled by tab IsEnabled;
        // also stop TX IQ carrier if user somehow still on tab.
        if (value && _txIqTabActive)
            ForceStopTxIqSession("AMP on — TX IQ requires QRP");
        MonitorTextBoxText(
            $" PA path: AMP/Full Power={(value ? "on" : "off")} (QRP={(value ? "off" : "on")})" +
            (_suppressAmpCommand ? " (from server)" : ""));
    }

    /// <summary>
    /// Load the Tune Power value stored for the given AMP state into the slider and send to ms_sdr.
    /// </summary>
    private void ApplyTunePowerForAmpState(bool ampOn)
    {
        int target = SpectrumWaterfallSettings.GetTunePowerForAmp(ampOn);
        if (TunePowerPercent != target)
        {
            // Property change sends 0xE9 and persists into the AMP-state store.
            TunePowerPercent = target;
        }
        else
        {
            // Same percent as before AMP flip — still push to ms_sdr for the new path.
            _ = _radioService.SetTunePowerAsync(target);
            SpectrumWaterfallSettings.TunePower = target;
            MonitorTextBoxText($" Tune power % re-sent for AmpOn={ampOn}: {target}");
        }
    }

    private RadioMode _previousMode = RadioMode.USB;

    [ObservableProperty] private bool _transverterOn;
    partial void OnTransverterOnChanged(bool value) { _ = _radioService.SetTransverterAsync(value); MonitorTextBoxText($" TransverterOn set: {value}"); }

    /// <summary>VFO + meter face backlight 20..100 % (Settings -> BACKLIGHT). Darkens the cream faces; ink stays dark.</summary>
    [ObservableProperty] private int _backlightPercent = 100;
    partial void OnBacklightPercentChanged(int value)
    {
        int p = Math.Clamp(value, 20, 100);
        if (p != value) { BacklightPercent = p; return; }
        byte alpha = (byte)Math.Round((100 - p) * 0.006 * 255);   // 20 % -> 48 % black over the face (darker loses the grey labels)
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, 0, 0, 0));
        brush.Freeze();
        if (System.Windows.Application.Current != null)
            System.Windows.Application.Current.Resources["UiBacklightDimBrush"] = brush;
        SpectrumWaterfallSettings.BacklightPercent = p;
        ScheduleBacklightSave();
    }

    /// <summary>VFO + meter face TINT, 0..359 degrees round the colour wheel from amber (Settings -> TINT).</summary>
    [ObservableProperty] private int _tintOffset;
    partial void OnTintOffsetChanged(int value)
    {
        int t = Math.Clamp(value, 0, 359);
        if (t != value) { TintOffset = t; return; }
        LcdTint.Apply(t);
        var c = LcdTint.FaceColor(t);
        var sw = new System.Windows.Media.SolidColorBrush(c);
        sw.Freeze();
        TintSwatch = sw;
        SpectrumWaterfallSettings.TintOffset = t;
        ScheduleBacklightSave();
    }

    /// <summary>Face colour for the swatch next to the TINT slider.</summary>
    [ObservableProperty] private System.Windows.Media.Brush _tintSwatch =
        new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0xF4, 0xC4));

    private DispatcherTimer? _backlightSaveTimer;
    /// <summary>Slider drags fire many changes: write the ini once, 1 s after the last one.</summary>
    private void ScheduleBacklightSave()
    {
        if (_backlightSaveTimer == null)
        {
            _backlightSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _backlightSaveTimer.Tick += (_, _) => { _backlightSaveTimer!.Stop(); SpectrumWaterfallSettings.Save(); };
        }
        _backlightSaveTimer.Stop();
        _backlightSaveTimer.Start();
    }

    [ObservableProperty] private bool _timeDisplayOn;
    partial void OnTimeDisplayOnChanged(bool value)
    {
        _ = _radioService.SetTimeDisplayAsync(value);
        MonitorTextBoxText($" TimeDisplayOn set: {value}");
        SpectrumWaterfallSettings.TimeDisplayOn = value;
        SpectrumWaterfallSettings.Save();
        if (value)
            StartClockTimer();
        else
            StopClockTimer();
    }

    [ObservableProperty] private string _localTimeDisplay = "00:00:00";
    [ObservableProperty] private string _localDateDisplay = "01.01.24";
    [ObservableProperty] private string _utcTimeDisplay = "00:00:00";
    [ObservableProperty] private string _utcDateDisplay = "01.01.24";

    [ObservableProperty] private int _mainTabIndex = 0;

    [ObservableProperty] private bool _specWfVisible;

    /// <summary>True while the debug log popup is open (drives LOG button active look).</summary>
    [ObservableProperty] private bool _debugLogVisible;

    /// <summary>True while the tuning knob window is open (drives the KNOB button light bar).</summary>
    [ObservableProperty] private bool _knobVisible;

    /// <summary>Only one Spectrum/Waterfall controls window allowed at a time.</summary>
    private PanadapterControlsWindow? _specWaterfallWindow;

    /// <summary>cmd-075: move open S/W level sliders to the band just selected.</summary>
    public void SyncSpecWaterfallWindow() => _specWaterfallWindow?.SyncLevelSlidersFromSettings();

    /// <summary>Only one debug log window allowed at a time.</summary>
    private DebugLogWindow? _debugLogWindow;

    private DispatcherTimer? _clockTimer;

    [ObservableProperty] private bool _betaTestOn;

    // Display info from Aud/Sys
    [ObservableProperty] private double _proficioTempC;

    /// <summary>Heat sink temperature (0x06, STM32 radio only), °C; -99 open, 999 shorted.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeatSinkText))]
    [NotifyPropertyChangedFor(nameof(HeatSinkFault))]
    private int _heatSinkTempC;

    /// <summary>True once the radio has sent a heat sink reading (the PSoC never does).</summary>
    [ObservableProperty] private bool _heatSinkSeen;

    public bool HeatSinkFault =>
        HeatSinkTempC == MSCC.Core.Protocol.Opcodes.HEAT_SINK_OPEN ||
        HeatSinkTempC == MSCC.Core.Protocol.Opcodes.HEAT_SINK_SHORT;

    public string HeatSinkText =>
        HeatSinkTempC == MSCC.Core.Protocol.Opcodes.HEAT_SINK_OPEN ? "Heat sink: OPEN (thermistor open or unplugged)"
        : HeatSinkTempC == MSCC.Core.Protocol.Opcodes.HEAT_SINK_SHORT ? "Heat sink: SHORTED (thermistor shorted)"
        : $"Heat sink: {HeatSinkTempC} °C";
    [ObservableProperty] private double _ampTempC;
    [ObservableProperty] private int _ampCurrentMa;
    [ObservableProperty] private int _alcValue;  // ALC meter value (0–100, averaged for display)

    /// <summary>Rolling average of recent ALC samples so the meter does not thrash on fast server reports.</summary>
    private readonly int[] _alcSampleRing = new int[20];
    private int _alcSampleCount;
    private int _alcSampleIndex;

    /// <summary>
    /// If no ALC samples arrive for this long, zero the meter (server may not send 0 on return to RX).
    /// Also zeroed immediately when both PTT and TUN are off.
    /// </summary>
    private DispatcherTimer? _alcIdleTimer;
    private const int AlcIdleTimeoutSeconds = 3;

    /// <summary>One-shot after Connect: ask if FW/Core still "--".</summary>
    private DispatcherTimer? _identityAskTimer;
    private bool _identityAskPromptedThisConnect;
    private const double IdentityAskDelaySeconds = 2.5;

    /// <summary>USB 0xB7 arrived before freq/band; apply USB or DIG-U overlay after FrequencyReported.</summary>
    private bool _deferUsbModeReport;

    /// <summary>ms-sdr (CMD_GET_SET_MSSDR_VERSION 0xB3). UI: Core:</summary>
    [ObservableProperty] private string _coreVersion = "--";
    /// <summary>This client build stamp. UI: MSCC:</summary>
    [ObservableProperty] private string _displayVersion = "--";
    /// <summary>Radio firmware (CMD_GET_SET_FIRMWARE_VERSION 0xB2). UI: FW:</summary>
    [ObservableProperty] private string _firmwareVersion = "--";

    /// <summary>Window title bar: product name + live version trio (was bottom-right VERSIONS panel).</summary>
    public string WindowTitle
    {
        get
        {
            string fw = FirmwareVersion ?? "--";
            string block = FirmwareBlockSuffix(fw);
            string title = $"MSCC WPF   ·   MSCC: {DisplayVersion}   Core: {CoreVersion}   FW: {fw}";
            return string.IsNullOrEmpty(block) ? title : $"{title}   {block}";
        }
    }

    /// <summary>Fired on UI when 0xB2 firmware string updates (major.minor).</summary>
    public event Action<string>? FirmwarePersonalityFromRadio;

    /// <summary>Fired after FrequencyReported paints VFO (connect-safety race if FW already known).</summary>
    public event Action? FrequencyReportedForConnectSafety;

    /// <summary>Product-line name from FW major (matches factory/cal line). Empty if unknown.</summary>
    internal static string FirmwareProductLabel(int major) => major switch
    {
        1 => "Proficio Legacy",
        2 => "Geminus MKII",
        3 => "Proficio MKII PTT",
        4 => "Proficio MKII ATU",
        5 => "Geminus Legacy",
        6 => "Ultimus Legacy",
        7 => "Ultimus MKII ATU",
        8 => "Ultimus MKII PTT",
        _ => ""
    };

    /// <summary>WindowTitle suffix: product line from FW major; empty if unparsed/unknown.</summary>
    internal static string FirmwareBlockSuffix(string firmwareVersion)
    {
        if (!TryParseFirmwareMajor(firmwareVersion, out int major))
            return "";
        return FirmwareProductLabel(major);
    }

    internal static bool TryParseFirmwareMajor(string firmwareVersion, out int major)
    {
        major = 0;
        if (string.IsNullOrWhiteSpace(firmwareVersion) || firmwareVersion == "--")
            return false;
        int dot = firmwareVersion.IndexOf('.');
        string majs = dot >= 0 ? firmwareVersion.Substring(0, dot) : firmwareVersion;
        return int.TryParse(majs, out major);
    }

    /// <summary>
    /// Band personality from FW major. 2/5 Geminus (LF); 1/3/4/6/7/8 Proficio-family (HF).
    /// Unknown major: false and returns false (keep last-used INI).
    /// </summary>
    internal static bool TryFirmwareMajorToGeminus(int major, out bool geminus)
    {
        switch (major)
        {
            case 2:
            case 5:
                geminus = true;
                return true;
            case 1:
            case 3:
            case 4:
            case 6:
            case 7:
            case 8:
                geminus = false;
                return true;
            default:
                geminus = false;
                return false;
        }
    }

    partial void OnDisplayVersionChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnCoreVersionChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnFirmwareVersionChanged(string value) => OnPropertyChanged(nameof(WindowTitle));

    private static bool IsUnsetVersion(string? v) =>
        string.IsNullOrWhiteSpace(v) || v.Trim() == "--";

    private void ScheduleIdentityAskIfMissing()
    {
        CancelIdentityAsk();
        _identityAskPromptedThisConnect = false;
        if (!IsUnsetVersion(FirmwareVersion) && !IsUnsetVersion(CoreVersion))
        {
            MonitorTextBoxText(" Identity: FW and Core already set — no prompt");
            return;
        }
        _identityAskTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(IdentityAskDelaySeconds) };
        _identityAskTimer.Tick += OnIdentityAskTimerTick;
        _identityAskTimer.Start();
        MonitorTextBoxText($" Identity: waiting {IdentityAskDelaySeconds:0.#}s for FW/Core");
    }

    private void CancelIdentityAsk()
    {
        if (_identityAskTimer == null) return;
        _identityAskTimer.Stop();
        _identityAskTimer.Tick -= OnIdentityAskTimerTick;
        _identityAskTimer = null;
    }

    private void OnIdentityAskTimerTick(object? sender, EventArgs e)
    {
        CancelIdentityAsk();
        if (_identityAskPromptedThisConnect) return;
        if (!IsRadioRunning && !_radioService.IsConnected) return;
        bool fwMissing = IsUnsetVersion(FirmwareVersion);
        bool coreMissing = IsUnsetVersion(CoreVersion);
        if (!fwMissing && !coreMissing)
        {
            MonitorTextBoxText(" Identity: FW and Core arrived — no prompt");
            return;
        }
        _identityAskPromptedThisConnect = true;
        var result = MessageBox.Show(
            "Radio firmware / core version not received. Request identity now?",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.Yes);
        if (result == MessageBoxResult.Yes)
        {
            MonitorTextBoxText(" Identity ask: Yes — requesting 0xB2 / 0xB3 / 0xFE");
            _ = RequestIdentityNowAsync();
        }
        else
        {
            MonitorTextBoxText(" Identity ask: No — keep last-session gating/title");
        }
    }

    private async Task RequestIdentityNowAsync()
    {
        try
        {
            await _radioService.RequestIdentityAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Identity request failed: {ex.Message}");
        }
    }

    [ObservableProperty] private string _preferredMeter = "P";

    [ObservableProperty] private string _lastServerMessage = "SERVER MESSAGES WILL BE DISPLAYED HERE";

    /// <summary>
    /// Debug log lines (populated via MonitorTextBoxText, matching original behavior).
    /// UI can bind a TextBox or ListBox to this.
    /// </summary>
    public ObservableCollection<string> DebugLog { get; } = new();

    private string _debugLogText = string.Empty;
    public string DebugLogText
    {
        get => _debugLogText;
        private set => SetProperty(ref _debugLogText, value);
    }

    [ObservableProperty]
    private bool _monitorSuspend;

    private bool _resetLogFile;

    public bool IsConnected => _radioService.IsConnected;

    /// <summary>
    /// True while the radio session is active (Start succeeded; cleared on Stop).
    /// Drives Start/Stop button label and green "running" style.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartStopButtonText))]
    [NotifyPropertyChangedFor(nameof(StartStopToolTip))]
    [NotifyPropertyChangedFor(nameof(SetupStatusLine))]
    [NotifyPropertyChangedFor(nameof(CanStartLocalRadioSession))]
    private bool _isRadioRunning;

    /// <summary>Start button when idle; Stop when session active.</summary>
    public string StartStopButtonText => IsRadioRunning ? "Disconnect" : "Connect";

    /// <summary>True when the current session was started with Launch Servers (Stop sends CMD_SET_STOP).</summary>
    private bool _serversLaunchedThisSession;

    /// <summary>Connect button tip: says whether the servers start / stop with it (11.10.14).</summary>
    public string StartStopToolTip =>
        IsRadioRunning
            ? (_serversLaunchedThisSession
                ? "Disconnect. Also stops the servers this client started."
                : "Disconnect. The servers keep running.")
            : (LaunchServersOnStart
                ? "Connect. Also starts the servers on this computer."
                : "Connect to the server below.");

    /// <summary>
    /// Soft status under Start: empty when OK, or "Setup needed: …" when local Launch Servers
    /// cannot start until COM / operator speaker are set in Settings.
    /// </summary>
    [ObservableProperty]
    private string _setupStatusLine = "";

    /// <summary>
    /// True when Start/Stop is allowed: Stop while running; Start when Launch Servers is off
    /// or local COM + operator audio setup is complete. Bound to Start button IsEnabled.
    /// </summary>
    public bool CanStartLocalRadioSession
    {
        get
        {
            if (IsRadioRunning)
                return true; // Stop always allowed
            if (!LaunchServersOnStart)
                return true; // remote / connect-only
            return ConfigBootstrap.EvaluateLocalSetup(launchServers: true).IsComplete;
        }
    }

    /// <summary>Refresh setup banner after Settings apply or Launch Servers toggle.</summary>
    public void RefreshSetupStatus()
    {
        var status = ConfigBootstrap.EvaluateLocalSetup(LaunchServersOnStart);
        SetupStatusLine = IsRadioRunning ? "" : status.SummaryLine;
        OnPropertyChanged(nameof(CanStartLocalRadioSession));
    }

    /// <summary>
    /// Indicates whether the real UdpRadioService (UDP backend) is in use.
    /// (Mock simulator has been removed; always real now.)
    /// </summary>
    public bool UsingRealBackend => true;

    /// <summary>
    /// Human-friendly label for the current backend.
    /// </summary>
    public string BackendMode => "real (UDP)";

    public bool IsVfoAActive => RadioState.ActiveVfo == RadioState.VfoA;
    public bool IsVfoBActive => RadioState.ActiveVfo == RadioState.VfoB;

    public string ActiveMode
    {
        get => FormatModeDisplay(RadioState.ActiveVfo.Mode);
        set
        {
            var newMode = ParseMode(value);
            var oldMode = RadioState.ActiveVfo.Mode;
            if (oldMode != newMode)
            {
                // Persist filter bag for the mode we're leaving (phone ↔ digi without reconfig).
                if (!_suppressModeProfileSwap)
                    SaveModeFilterProfile(oldMode);

                if (newMode == RadioMode.FM && oldMode != RadioMode.FM && !_fmOffsetSnapshotValid)
                {
                    _fmSavedVfoBHz = RadioState.VfoB.FrequencyHz;
                    _fmSavedVfoBMode = RadioState.VfoB.Mode;
                    _fmOffsetSnapshotValid = true;
                }

                RadioState.ActiveVfo.Mode = newMode;

                if (!_suppressModeProfileSwap)
                {
                    ApplyModeFilterProfile(newMode);
                    ApplyDigUAudioPolicy(oldMode, newMode);
                }
                // Recompute also via Vfo.Mode PropertyChanged when cuts unchanged
            }

            if (newMode != RadioMode.None)
                _ = _radioService.SetModeAsync(FormatModeDisplay(newMode));
            MonitorTextBoxText($" ActiveMode set to {FormatModeDisplay(newMode)}");
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsFmMode));
            OnPropertyChanged(nameof(IsCwMode));
            NotifyMainOperatePower();
            SaveLastUsedForCurrentBand();
            if (!_suppressPersonalityRemember &&
                IsRadioRunning && RadioState.ActiveVfo.FrequencyHz > 0 && newMode != RadioMode.None)
                SpectrumWaterfallSettings.RememberLastPersonalityFreq(
                    RadioState.ActiveVfo.FrequencyHz, FormatModeDisplay(newMode));

            if (newMode == RadioMode.FM)
            {
                _ = _radioService.SetFmPowerAsync(FmPowerPercent);
                EndUserSplitNow("FM");   // FM decides split itself (Avalonia cmd-099)
                _ = ApplyFmOffsetPolicyAsync();
                _ = SendFmToneSquelchAsync("FM selected");
            }
            else if (oldMode == RadioMode.FM && newMode != RadioMode.FM)
                _ = ClearFmSplitAsync();
        }
    }

    /// <summary>SIMPLEX light-bar button on the right panel (2026-11-29, Ron).</summary>
    [RelayCommand]
    private void ToggleFmSimplex() => FmSimplex = !FmSimplex;

    /// <summary>FM Simplex (no TX offset). Default false → −100 kHz split via VFO-B.</summary>
    public bool FmSimplex
    {
        get => _fmSimplex;
        set
        {
            if (_fmSimplex == value) return;
            _fmSimplex = value;
            OnPropertyChanged();
            if (IsFmMode)
            {
                EndUserSplitNow("FM Simplex change");   // drop a user split before the FM policy acts
                _ = ApplyFmOffsetPolicyAsync();
            }
            RefreshVfoRow();
        }
    }
    private bool _fmSimplex;

    /// <summary>FM CTCSS tone list (index 0 = off, 1..50 = the standard tones; trans 3.167 order).</summary>
    public IReadOnlyList<string> FmCtcssChoices { get; } = new[]
    {
        "TONE off",
        "67.0", "69.3", "71.9", "74.4", "77.0", "79.7", "82.5", "85.4", "88.5", "91.5",
        "94.8", "97.4", "100.0", "103.5", "107.2", "110.9", "114.8", "118.8", "123.0", "127.3",
        "131.8", "136.5", "141.3", "146.2", "151.4", "156.7", "159.8", "162.2", "165.5", "167.9",
        "171.3", "173.8", "177.3", "179.9", "183.5", "186.2", "189.9", "192.8", "196.6", "199.5",
        "203.5", "206.5", "210.7", "218.1", "225.7", "229.1", "233.6", "241.8", "250.3", "254.1",
    };

    /// <summary>FM CTCSS encode (2026-11-29, Ron). 0 = off, 1..50 = tone. Saved in the client ini.</summary>
    public int FmCtcssIndex
    {
        get => _fmCtcssIndex;
        set
        {
            value = Math.Clamp(value, 0, 50);
            if (_fmCtcssIndex == value) return;
            _fmCtcssIndex = value;
            OnPropertyChanged();
            SpectrumWaterfallSettings.FmCtcss = value;
            SpectrumWaterfallSettings.Save();
            _ = SendFmToneSquelchAsync("tone change");
        }
    }
    private int _fmCtcssIndex = Math.Clamp(SpectrumWaterfallSettings.FmCtcss, 0, 50);

    /// <summary>SQL light-bar button: FM noise squelch (recv 3.160+).</summary>
    [RelayCommand]
    private void ToggleFmSquelch() => FmSquelch = !FmSquelch;

    public bool FmSquelch
    {
        get => _fmSquelch;
        set
        {
            if (_fmSquelch == value) return;
            _fmSquelch = value;
            OnPropertyChanged();
            SpectrumWaterfallSettings.FmSquelch = value;
            SpectrumWaterfallSettings.Save();
            _ = SendFmToneSquelchAsync("squelch change");
        }
    }
    private bool _fmSquelch = SpectrumWaterfallSettings.FmSquelch;

    /// <summary>
    /// Tone and squelch ride on CMD_SET_TX_HICUT 0xD3 (overloaded, ms-sdr 3.220 / trans 3.167 / recv 3.160):
    /// 0x40 tone off, 0x41..0x72 tones, 0x80 squelch off, 0x81 on. The real TX BW index (0..3) is sent
    /// last every time, so an older server that stores the odd value as its TX filter gets it put back.
    /// Sent on connect, on FM select and on each change.
    /// </summary>
    private async Task SendFmToneSquelchAsync(string why)
    {
        try
        {
            if (!IsRadioRunning) return;
            await _radioService.SetTxBandwidthAsync(0x40 + _fmCtcssIndex).ConfigureAwait(false);
            await _radioService.SetTxBandwidthAsync(_fmSquelch ? 0x81 : 0x80).ConfigureAwait(false);
            await _radioService.SetTxBandwidthAsync(TxBandwidthIndex).ConfigureAwait(false);
            MonitorTextBoxText($" FM tone {FmCtcssChoices[_fmCtcssIndex]}, squelch {(_fmSquelch ? "on" : "off")} sent ({why})");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" FM tone / squelch send failed ({why}): {ex.Message}");
        }
    }

    public bool IsFmMode => RadioState.ActiveVfo.Mode == RadioMode.FM;

    /// <summary>CW SPEED / CW PITCH on the right panel show only in CW (Ron 2026-11-30, balance).</summary>
    public bool IsCwMode => RadioState.ActiveVfo.Mode == RadioMode.CW;

    private const long FmTxOffsetHz = 100_000;
    private long _fmSavedVfoBHz;
    private RadioMode _fmSavedVfoBMode = RadioMode.USB;
    private bool _fmOffsetSnapshotValid;

    /// <summary>10 m FM repeater outputs (US band plan: outputs 29.610–29.700 MHz, inputs 100 kHz below).
    /// The −100 kHz offset is only used here; FM anywhere else is simplex (Ron 2026-11-28).
    /// If the FCC / band plan changes, change these two numbers.</summary>
    private const long FmRepeaterOutLowHz = 29_610_000;
    private const long FmRepeaterOutHighHz = 29_700_000;
    private static bool InFmRepeaterOutputs(long hz) => hz >= FmRepeaterOutLowHz && hz <= FmRepeaterOutHighHz;

    /// <summary>True while the client has the FM offset split running (so it only turns off what it turned on).</summary>
    private bool _fmOffsetRunning;

    private async Task ApplyFmOffsetPolicyAsync()
    {
        try
        {
            bool want = IsFmMode && !FmSimplex && InFmRepeaterOutputs(RadioState.VfoA.FrequencyHz);
            if (!want)
            {
                if (_fmOffsetRunning)
                {
                    _fmOffsetRunning = false;
                    await _radioService.SetSplitAsync(false).ConfigureAwait(false);
                    // Give VFO B back (the offset had overwritten it).
                    if (_fmOffsetSnapshotValid)
                    {
                        RadioState.VfoB.FrequencyHz = _fmSavedVfoBHz;
                        RadioState.VfoB.Mode = _fmSavedVfoBMode;
                    }
                    MonitorTextBoxText(FmSimplex
                        ? " FM Simplex — offset split off (TX=RX on VFO-A)"
                        : $" FM outside the 10 m repeater outputs ({RadioState.VfoA.FrequencyHz}) — offset split off, simplex");
                }
                RefreshVfoRow();
                return;
            }

            // RX on A
            if (RadioState.ActiveVfo != RadioState.VfoA)
                SelectVfo(useVfoB: false);

            long rx = RadioState.VfoA.FrequencyHz;
            long tx = rx - FmTxOffsetHz;
            if (tx < 0) tx = 0;
            /* Always update local VFO-B first so the faceplate tracks while tuning A. */
            RadioState.VfoB.FrequencyHz = tx;
            RadioState.VfoB.Mode = RadioMode.FM;
            OnPropertyChanged(nameof(IsVfoBActive));

            await _radioService.SetSplitRxFreqAsync(rx).ConfigureAwait(false);
            await _radioService.SetSplitTxFreqAsync(tx).ConfigureAwait(false);
            await _radioService.SetSplitAsync(true).ConfigureAwait(false);
            _fmOffsetRunning = true;
            RefreshVfoRow();
            MonitorTextBoxText($" FM offset — RX A={rx}  TX B={tx} (−100 kHz split)");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" FM offset error: {ex.Message}");
        }
    }

    private async Task ClearFmSplitAsync()
    {
        try
        {
            await _radioService.SetSplitAsync(false).ConfigureAwait(false);
            _fmOffsetRunning = false;
            SetSplitOnFromAnyThread(false);
            RefreshVfoRow();
            if (_fmOffsetSnapshotValid)
            {
                RadioState.VfoB.FrequencyHz = _fmSavedVfoBHz;
                RadioState.VfoB.Mode = _fmSavedVfoBMode;
                _fmOffsetSnapshotValid = false;
            }
            MonitorTextBoxText(" FM left — split off");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" FM split clear error: {ex.Message}");
        }
    }

    // ----- VFO button row: A>B, B>A, A<>B, SPLIT, STEP (port of Stew's Avalonia cmd-099 / 099b) -----
    // Server (ms-sdr): CMD_SET_SPLIT keeps G_Split; on PTT it tunes G_Split_TX_FREQ, on release G_Split_RX_FREQ.
    // TX mode in split = VFO A's mode (the server does not change mode on TX).

    private bool _splitOn;
    /// <summary>User split: receive on VFO A, transmit on VFO B. Not saved; false at start.</summary>
    public bool SplitOn
    {
        get => _splitOn;
        set
        {
            if (_splitOn == value) return;
            _splitOn = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SplitDisplayOn));
        }
    }

    private void SetSplitOnFromAnyThread(bool value)
    {
        var d = System.Windows.Application.Current?.Dispatcher;
        if (d == null || d.CheckAccess()) SplitOn = value;
        else d.BeginInvoke(() => SplitOn = value);
    }

    /// <summary>FM with Simplex unchecked: the FM offset runs split on VFO B.</summary>
    public bool IsFmOffsetActive => IsFmMode && !FmSimplex && InFmRepeaterOutputs(RadioState.VfoA.FrequencyHz);

    /// <summary>SPLIT button lit: user split, or the FM offset running split.</summary>
    public bool SplitDisplayOn => SplitOn || (IsRadioRunning && IsFmOffsetActive);

    private bool _calOrIqTabOpen;
    /// <summary>Set by the window when QRP CAL, AMP CAL, RX IQ, TX IQ or FREQ CAL is open.
    /// Opening one turns a user split off first, so a cal / IQ transmit never goes out on VFO B.</summary>
    public bool CalOrIqTabOpen
    {
        get => _calOrIqTabOpen;
        set
        {
            if (_calOrIqTabOpen == value) return;
            _calOrIqTabOpen = value;
            if (value && SplitOn)
                EndUserSplitNow("cal / IQ tab");
            if (value) EndAutoTune("cal / IQ tab");
            RefreshVfoRow();
        }
    }

    /// <summary>A>B, B>A, A&lt;&gt;B, SPLIT: connected, no cal / IQ tab open, no FM offset.</summary>
    private bool CanUseVfoRow() => IsRadioRunning && !CalOrIqTabOpen && !IsFmOffsetActive;

    private void RefreshVfoRow()
    {
        void Do()
        {
            OnPropertyChanged(nameof(SplitDisplayOn));
            CopyVfoAToBCommand.NotifyCanExecuteChanged();
            CopyVfoBToACommand.NotifyCanExecuteChanged();
            SwapVfosCommand.NotifyCanExecuteChanged();
            ToggleSplitCommand.NotifyCanExecuteChanged();
        }
        var d = System.Windows.Application.Current?.Dispatcher;
        if (d == null || d.CheckAccess()) Do();
        else d.BeginInvoke(Do);
    }

    private DateTime _autoTuneConnectedAt = DateTime.MinValue;

    partial void OnIsRadioRunningChanged(bool value)
    {
        _autoTuneConnectedAt = value ? DateTime.UtcNow : DateTime.MinValue;
        if (!value) EndAutoTune("disconnected");
        if (!value)
            SplitOn = false;   // lost link / stop: the flag never outlives the session
        else
            _ = SendFmToneSquelchAsync("connect");   // servers start with tone off, squelch from their ini
        RefreshVfoRow();
    }

    /// <summary>Send split off now (blocking, like the other Stop sends) and clear the flag.</summary>
    private void EndUserSplitNow(string why)
    {
        if (!SplitOn) return;
        try
        {
            // Off the UI context so the wait can never deadlock; bounded like the other Stop sends.
            if (_radioService.IsConnected)
                Task.Run(() => _radioService.SetSplitAsync(false)).Wait(TimeSpan.FromMilliseconds(500));
            MonitorTextBoxText($" Split off ({why})");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Split off ({why}) failed: {ex.Message}");
        }
        SplitOn = false;
    }

    /// <summary>Same-band split only (Ron 2026-11-27): the radio LPF follows the TX frequency, but ms-sdr takes the band
    /// (trans power / amp cal, TX IQ, Solidus / Fortis amp filters) from VFO A, so cross-band would use the wrong tables and amp filter.</summary>
    private static bool SameAmateurBand(long aHz, long bHz)
    {
        string a = GetBandNameForFrequency(aHz);
        string b = GetBandNameForFrequency(bHz);
        return a == b && a != "?" && a != "gen";
    }

    private void EndSplitIfCrossBand()
    {
        if (!SplitOn || SameAmateurBand(RadioState.VfoA.FrequencyHz, RadioState.VfoB.FrequencyHz)) return;
        void Do()
        {
            if (!SplitOn) return;
            EndUserSplitNow("VFO A and VFO B on different bands");
            System.Windows.MessageBox.Show(
                "SPLIT is off: VFO A and VFO B are now on different bands.\nSplit works on one band only.",
                "MSCC", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        var d = System.Windows.Application.Current?.Dispatcher;
        if (d == null || d.CheckAccess()) Do();
        else d.BeginInvoke(Do);
    }

    /// <summary>While split is on, VFO A follows into G_Split_RX_FREQ (else PTT release returns to the old
    /// RX frequency) and VFO B into G_Split_TX_FREQ. Covers wheel, digits, band buttons, spectrum and server reports.</summary>
    private void OnVfoForSplitPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VfoState.Mode))
        {
            RefreshVfoRow();
            return;
        }
        if (e.PropertyName == nameof(VfoState.FrequencyHz) && ReferenceEquals(sender, RadioState.VfoA) && IsFmMode)
            RefreshVfoRow();
        if (e.PropertyName != nameof(VfoState.FrequencyHz) || !SplitOn || !_radioService.IsConnected)
            return;
        if (!SameAmateurBand(RadioState.VfoA.FrequencyHz, RadioState.VfoB.FrequencyHz))
        {
            EndSplitIfCrossBand();   // never send a cross-band TX frequency
            return;
        }
        if (ReferenceEquals(sender, RadioState.VfoA) && RadioState.ActiveVfo == RadioState.VfoA)
        {
            long hz = RadioState.VfoA.FrequencyHz;
            if (hz > 0) _ = _radioService.SetSplitRxFreqAsync(hz);
        }
        else if (ReferenceEquals(sender, RadioState.VfoB))
        {
            long hz = RadioState.VfoB.FrequencyHz;
            if (hz > 0)
            {
                _ = _radioService.SetSplitTxFreqAsync(hz);
                MonitorTextBoxText($" Split TX B {hz}");
            }
        }
    }

    /// <summary>Put freq + mode on a VFO: the active one through the normal tune / mode paths, the idle one locally.</summary>
    private void PutOnVfo(VfoState vfo, long hz, RadioMode mode)
    {
        if (vfo == RadioState.ActiveVfo)
        {
            TuneToFrequency(hz);
            if (mode != RadioMode.None && mode != vfo.Mode)
                ActiveMode = FormatModeDisplay(mode);
        }
        else
        {
            vfo.FrequencyHz = hz;
            if (mode != RadioMode.None) vfo.Mode = mode;
            // The idle VFO's remembered band must follow its new frequency, or selecting it
            // lights the old band button (bug 2026-11-27: A>B 14.074 -> VFO B click lit 15M).
            string band = GetBandNameForFrequency(hz);
            if (string.IsNullOrWhiteSpace(band)) band = "";
            if (vfo == RadioState.VfoB) _bandForVfoB = band == "?" ? "" : band;
            else _bandForVfoA = band == "?" ? "" : band;
            if (vfo == RadioState.VfoB) SaveCurrentVfoBRecord();
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseVfoRow))]
    private void CopyVfoAToB()
    {
        var a = RadioState.VfoA;
        if (a.FrequencyHz <= 0) { MonitorTextBoxText(" A>B: VFO A not set"); return; }
        PutOnVfo(RadioState.VfoB, a.FrequencyHz, a.Mode);
        MonitorTextBoxText($" A>B {a.FrequencyHz} {FormatModeDisplay(a.Mode)}");
    }

    [RelayCommand(CanExecute = nameof(CanUseVfoRow))]
    private void CopyVfoBToA()
    {
        var b = RadioState.VfoB;
        if (b.FrequencyHz <= 0) { MonitorTextBoxText(" B>A: VFO B not set"); return; }
        PutOnVfo(RadioState.VfoA, b.FrequencyHz, b.Mode);
        MonitorTextBoxText($" B>A {b.FrequencyHz} {FormatModeDisplay(b.Mode)}");
    }

    [RelayCommand(CanExecute = nameof(CanUseVfoRow))]
    private void SwapVfos()
    {
        var a = RadioState.VfoA;
        var b = RadioState.VfoB;
        if (a.FrequencyHz <= 0 || b.FrequencyHz <= 0) { MonitorTextBoxText(" A<>B: both VFOs must be set"); return; }
        long aHz = a.FrequencyHz, bHz = b.FrequencyHz;
        RadioMode aMode = a.Mode, bMode = b.Mode;
        // Idle VFO first (local only), then the active one through the radio paths.
        var active = RadioState.ActiveVfo;
        var idle = active == a ? b : a;
        PutOnVfo(idle, idle == a ? bHz : aHz, idle == a ? bMode : aMode);
        PutOnVfo(active, active == a ? bHz : aHz, active == a ? bMode : aMode);
        MonitorTextBoxText($" A<>B A={a.FrequencyHz} {FormatModeDisplay(a.Mode)} B={b.FrequencyHz} {FormatModeDisplay(b.Mode)}");
    }

    [RelayCommand(CanExecute = nameof(CanUseVfoRow))]
    private async Task ToggleSplit()
    {
        try
        {
            if (SplitOn)
            {
                await _radioService.SetSplitAsync(false).ConfigureAwait(true);
                SplitOn = false;
                MonitorTextBoxText(" Split off");
                return;
            }
            if (RadioState.VfoA.FrequencyHz <= 0 || RadioState.VfoB.FrequencyHz <= 0)
            {
                MonitorTextBoxText(" Split: set VFO A and VFO B first");
                return;
            }
            if (!SameAmateurBand(RadioState.VfoA.FrequencyHz, RadioState.VfoB.FrequencyHz))
            {
                MonitorTextBoxText(" Split refused: VFO A and VFO B on different bands");
                System.Windows.MessageBox.Show(
                    "SPLIT needs VFO A and VFO B on the same band.\nCross-band split is not supported (power cal, TX IQ and amp filters follow VFO A's band).",
                    "MSCC", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }
            if (RadioState.ActiveVfo != RadioState.VfoA)
                SelectVfo(useVfoB: false);   // RX is VFO A
            long rx = RadioState.VfoA.FrequencyHz;
            long tx = RadioState.VfoB.FrequencyHz;
            // Same order as ApplyFmOffsetPolicyAsync.
            await _radioService.SetSplitRxFreqAsync(rx).ConfigureAwait(true);
            await _radioService.SetSplitTxFreqAsync(tx).ConfigureAwait(true);
            await _radioService.SetSplitAsync(true).ConfigureAwait(true);
            SplitOn = true;
            MonitorTextBoxText($" Split on — RX A={rx} TX B={tx}");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Split error: {ex.Message}");
        }
    }

    /// <summary>When true, skip save/load of per-mode filter profiles (band last-used load applies its own cuts).</summary>
    private bool _suppressModeProfileSwap;

    /// <summary>FREQ CAL tab swaps to CW without writing that mode into last-used or LAST_HF/LF.</summary>
    private bool _suppressPersonalityRemember;
    private bool _freqCalEntryHeld;

    /// <summary>
    /// 11.1.1: restore started by leaving TX IQ / QRP CAL / AMP CAL. FREQ CAL entry waits for it,
    /// otherwise that restore put the old mode (e.g. USB) back after FREQ CAL had set CW.
    /// </summary>
    private Task _calTabRestoreTask = Task.CompletedTask;
    private bool _freqCalWanted;
    private int _freqCalEnterSeq;
    /// <summary>11.1.2: left-panel SPECTRUM ZOOM from before FREQ CAL (the tab opens at 4×).</summary>
    private double _freqCalSavedZoom = 1.0;
    private RadioMode _freqCalSavedMode;
    private int _freqCalSavedFilter;
    private int _freqCalSavedPitch;

    /// <summary>Audio P/D state before entering DIG-U (restored when leaving).</summary>
    private bool? _audioBeforeDigU;

    /// <summary>
    /// Label for the MAIN operate power slider (context: TUN / CW / SSB / AM).
    /// </summary>
    public string MainOperatePowerLabel => ResolveOperatePowerBank() switch
    {
        OperatePowerBank.Tune => "TUNE POWER",
        OperatePowerBank.Cw => "CW POWER",
        OperatePowerBank.Am => "AM CARRIER",
        OperatePowerBank.Fm => "FM POWER",
        _ => "SSB POWER"
    };

    /// <summary>
    /// MAIN operate power % — two-way shortcut into the same stores as RX/TX tab sliders.
    /// </summary>
    public int MainOperatePowerPercent
    {
        get => ResolveOperatePowerBank() switch
        {
            OperatePowerBank.Tune => TunePowerPercent,
            OperatePowerBank.Cw => CwPowerPercent,
            OperatePowerBank.Am => AmCarrierPercent,
            OperatePowerBank.Fm => FmPowerPercent,
            _ => SsbPowerPercent
        };
        set
        {
            int v = Math.Clamp(value, 0, 100);
            switch (ResolveOperatePowerBank())
            {
                case OperatePowerBank.Tune:
                    if (TunePowerPercent != v) TunePowerPercent = v;
                    break;
                case OperatePowerBank.Cw:
                    if (CwPowerPercent != v) CwPowerPercent = v;
                    break;
                case OperatePowerBank.Am:
                    if (AmCarrierPercent != v) AmCarrierPercent = v;
                    break;
                case OperatePowerBank.Fm:
                    if (FmPowerPercent != v) FmPowerPercent = v;
                    break;
                default:
                    if (SsbPowerPercent != v) SsbPowerPercent = v;
                    break;
            }
            OnPropertyChanged();
            OnPropertyChanged(nameof(MainOperatePowerLabel));
        }
    }

    private OperatePowerBank ResolveOperatePowerBank()
    {
        // TUN button (and TUNE mode it forces) always targets tune drive — amp testing case.
        if (TuneMode || RadioState.ActiveVfo.Mode == RadioMode.TUNE)
            return OperatePowerBank.Tune;

        var mode = RadioState.ActiveVfo.Mode;
        return mode switch
        {
            RadioMode.CW => OperatePowerBank.Cw,
            RadioMode.AM => OperatePowerBank.Am,
            RadioMode.FM => OperatePowerBank.Fm,
            _ => OperatePowerBank.Ssb
        };
    }

    /// <summary>Refresh MAIN power slider label/value after mode, TUN, or bank change.</summary>
    private void NotifyMainOperatePower()
    {
        OnPropertyChanged(nameof(MainOperatePowerPercent));
        OnPropertyChanged(nameof(MainOperatePowerLabel));
    }

    /// <summary>
    /// Creates the ViewModel connected to the real UdpRadioService (UDP backend) using settings from MSCC_Client.ini (via ConnectionSettings.Default).
    /// This is the primary (and now only) way to use the application.
    /// </summary>
    public MainViewModel() : this(ConnectionSettings.Default)
    {
    }

    /// <summary>
    /// Creates the ViewModel connected to a *real* backend via UDP using the supplied settings.
    /// This is the primary way to make the real UdpRadioService active in the application.
    /// </summary>
    public MainViewModel(ConnectionSettings settings)
        : this(new UdpRadioService(settings.RemoteIp, settings.RemotePort, settings.LocalPort))
    {
        // Set backing fields directly to avoid triggering OnBackend*Changed (and popup) on initial load from INI.
        _backendIp = settings.RemoteIp;
        _backendPort = settings.RemotePort;
        RecentHosts.Clear();
        foreach (string h in SpectrumWaterfallSettings.NormalizeHostRecent(_backendIp, SpectrumWaterfallSettings.HostRecent))
            RecentHosts.Add(h);
        // Client pref may already be loaded via SpectrumWaterfallSettings static/init Load.
        _autoStartServers = SpectrumWaterfallSettings.AutoStartServers;
        _launchServersOnStart = SpectrumWaterfallSettings.LaunchServersOnStart;
    }

    public MainViewModel(IRadioService radioService)
    {
        _radioService = radioService;

        // Initialize the debug monitor / log (replicates original MonitorTextBoxText + file logging)
        DebugMonitor.Initialize();
        DebugMonitor.LogMessage += OnDebugLogMessage;

        // External SWR meter (UDP) — start if enabled in MSCC_Client.ini
        try
        {
            SwrMeterSettings.Load();
            _swrMeter.ReadingReceived += OnSwrReading;
            _swrMeter.StatusChanged += s =>
            {
                RunOnUi(() => SwrStatusText = s);
            };
            ApplySwrMeterSettings("startup");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" SWR meter init: {ex.Message}");
        }

        // Client version stamped at build (1.0.N, auto-bumped each build) → AUD/SYS "MSCC:" label
        DisplayVersion = GetClientVersionString();
        MonitorTextBoxText($" MainViewModel initialized (backend: real UDP) client={DisplayVersion}");

        ToggleVfoCommand = new RelayCommand(ToggleVfo);
        SelectVfoACommand = new RelayCommand(() => SelectVfo(useVfoB: false));
        SelectVfoBCommand = new RelayCommand(() => SelectVfo(useVfoB: true));
        TuneToFrequencyCommand = new RelayCommand<long>(f => TuneToFrequency(f));

        ToggleQrpCommand = new RelayCommand(() => { if (AmpOn) AmpOn = false; });
        ToggleAutoTuneCommand = new RelayCommand(() => AutoTune = !AutoTune);
        ToggleNbCommand = new RelayCommand(() => NbOn = !NbOn);
        NbLowCommand = new RelayCommand(() => NbThreshold = NbThresholdLow);
        NbMedCommand = new RelayCommand(() => NbThreshold = NbThresholdMed);
        NbHighCommand = new RelayCommand(() => NbThreshold = NbThresholdHigh);
        NrLowCommand = new RelayCommand(() => NrLevel = NrLevelLow);
        NrMedCommand = new RelayCommand(() => NrLevel = NrLevelMed);
        NrHighCommand = new RelayCommand(() => NrLevel = NrLevelHigh);
        ToggleNrCommand = new RelayCommand(() => NrOn = !NrOn);
        // Match legacy Freqbutton3: send 0x8E payload 1 when turning ON, 0 when OFF
        ToggleAnCommand = new RelayCommand(ToggleAn);
        ToggleFullPowerCommand = new RelayCommand(() => { if (!AmpOn) AmpOn = true; });

        // init main tab filter/step buttons to first preset
        LowCutIndex = 4;   // 75Hz
        HighCutIndex = 1;  // 4.0KHz
        CwFilterIndex = 2; // 200Hz
        // StepIndex default is now from field initializer (=5) and restored from settings after Load()

        TuneMode = false;

        // CW tab defaults (from original CW tab)
        CwSpeed = 20;
        CwMemTextWpm = SpectrumWaterfallSettings.ClampCwMemTextWpm(SpectrumWaterfallSettings.CwMemTextWpm);
        _loadingCwHoldAuto = true;
        CwHoldAuto = SpectrumWaterfallSettings.CwHoldAuto;
        _loadingCwHoldAuto = false;
        CwKeyerMode = 1; // IAMBIC-A
        CwSpacing = 0;
        CwPaddle = 0;
        CwWeightIndex = 1; // 50
        CwPitchIndex = 1; // 600Hz
        CwHold = 100;
        CwQsk = false;

        // CQ / keyer memory (client sticky — KEYER_MEM0..3 in MSCC_Client.ini)
        _suppressKeyerMemSave = true;
        KeyerMem0 = SpectrumWaterfallSettings.KeyerMem0 ?? "";
        KeyerMem1 = SpectrumWaterfallSettings.KeyerMem1 ?? "";
        KeyerMem2 = SpectrumWaterfallSettings.KeyerMem2 ?? "";
        KeyerMem3 = SpectrumWaterfallSettings.KeyerMem3 ?? "";
        KeyerMemRepeat = SpectrumWaterfallSettings.KeyerMemRepeat;
        KeyerMemRepeatPause = Math.Clamp(SpectrumWaterfallSettings.KeyerMemRepeatPause, 1, 30);
        _suppressKeyerMemSave = false;
        KeyerMemStatus = "";

        // RIT checkbox + offset (client sticky, RIT_ON / RIT_OFFSET). Set on both VFOs before the
        // VFO handlers are hooked, so nothing is sent; it goes to the server at connect.
        foreach (var vfo in new[] { RadioState.VfoA, RadioState.VfoB })
        {
            vfo.RitOffsetHz = Math.Clamp(SpectrumWaterfallSettings.RitOffsetHz, -500, 500);
            vfo.RitOn = SpectrumWaterfallSettings.RitOn;
        }

        // External electronic keyer / legacy (sticky client + mscc.ini PROFICIO-MKII)
        _externalElectronicKeyer = SpectrumWaterfallSettings.ExternalElectronicKeyer;
        // Local 0/1 + Remote checkbox (never persist 2/3 as radio boot mode)
        _suppressAudioDeviceSend = true;
        try
        {
            int mode = Math.Clamp(SpectrumWaterfallSettings.AudioDeviceMode, 0, 2);
            // Never restore Remote on launch — local Start would grab CAT COM.
            IsDigitalAudio = mode == 0;
            RemoteAudio = false;
            RemoteDigitalAudio = SpectrumWaterfallSettings.RemoteDigital;
            RemoteMonitorAtRadio = SpectrumWaterfallSettings.RemoteMonitorAtRadio;
        }
        finally
        {
            _suppressAudioDeviceSend = false;
        }
        OnPropertyChanged(nameof(AudioDeviceButtonText));
        OnPropertyChanged(nameof(IsRemoteAudioActive));
        PersistLocalAndRemote();
        // Keep mscc.ini aligned so next ms-sdr Start sees the sticky choice.
        try
        {
            ConfigBootstrap.WriteProficioMkii(mkii: !ExternalElectronicKeyer);
        }
        catch { /* best-effort */ }

        // Idle: freq 0 / no band. Do not seed 40m — that poisoned last-used before Start.
        // VFO B's last frequency and mode are restored into the inactive VFO only (not sent).
        _bandForVfoA = GetBandNameForFrequency(RadioState.VfoA.FrequencyHz);
        if (_bandForVfoA == "?") _bandForVfoA = "";
        RestoreInactiveVfoB();

        RadioState.VfoA.PropertyChanged += OnVfoForSplitPropertyChanged;
        RadioState.VfoB.PropertyChanged += OnVfoForSplitPropertyChanged;

        RadioState.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(RadioState.ActiveVfo))
            {
                OnPropertyChanged(nameof(IsVfoAActive));
                OnPropertyChanged(nameof(IsVfoBActive));
                RefreshVfoRow();
                OnPropertyChanged(nameof(ActiveMode));

                // CMD_SET_VFO (0xF2) first, then frequency/mode — order required for split prep.
                _ = ApplyActiveVfoToRadioAsync();

                // Subscribe to filter sub-property changes for sending to service
                if (RadioState.ActiveVfo?.Filter != null)
                {
                    RadioState.ActiveVfo.Filter.PropertyChanged += OnActiveFilterPropertyChanged;
                }

                if (RadioState.ActiveVfo != null)
                {
                    RadioState.ActiveVfo.PropertyChanged += OnActiveVfoPropertyChanged;
                }
            }

            // Keep each VFO's last band in sync whenever CurrentBand changes (band buttons, GEN, server report).
            if (e.PropertyName == nameof(RadioState.CurrentBand))
            {
                StoreBandForActiveVfo(RadioState.CurrentBand);
                // Keep Favorites tab band filter aligned with radio band when it changes.
                string nb = NormalizeFavoriteBand(RadioState.CurrentBand, RadioState.ActiveVfo.FrequencyHz);
                if (FavoriteBandChoices.Any(b => string.Equals(b, nb, StringComparison.OrdinalIgnoreCase)) &&
                    !string.Equals(FavoriteBandFilter, nb, StringComparison.OrdinalIgnoreCase))
                {
                    FavoriteBandFilter = nb;
                }
            }

            if (e.PropertyName == nameof(RadioState.RfPowerPercent))
            {
                _ = _radioService.SetRfPowerAsync(RadioState.RfPowerPercent);
            }

            if (e.PropertyName == nameof(RadioState.PVolume))
            {
                _ = _radioService.SetPhonesVolumeLevelAsync(RadioState.PVolume);
                MonitorTextBoxText($" PhonesVolumeLevel set: {RadioState.PVolume}");
            }

            if (e.PropertyName == nameof(RadioState.DVolume))
            {
                if (RemoteAudio)
                    MonitorTextBoxText($" DigitalVolumeLevel {RadioState.DVolume} skipped (Remote)");
                else
                {
                    _ = _radioService.SetDigitalVolumeLevelAsync(RadioState.DVolume);
                    MonitorTextBoxText($" DigitalVolumeLevel set: {RadioState.DVolume}");
                }
            }

            if (e.PropertyName == nameof(RadioState.PMicGain))
            {
                _ = _radioService.SetPhonesMicGainLevelAsync(RadioState.PMicGain);
                MonitorTextBoxText($" PhonesMicGainLevel set: {RadioState.PMicGain}");
            }

            if (e.PropertyName == nameof(RadioState.DMicGain))
            {
                if (RemoteAudio)
                {
                    MonitorTextBoxText($" DigitalMicGainLevel {RadioState.DMicGain} skipped (Remote MSA1)");
                }
                else
                {
                    _ = _radioService.SetDigitalMicGainLevelAsync(RadioState.DMicGain);
                    MonitorTextBoxText($" DigitalMicGainLevel set: {RadioState.DMicGain}");
                }
            }

            // Wire filter changes (on active VFO) to service
            if (e.PropertyName == nameof(RadioState.ActiveVfo.Filter) && RadioState.ActiveVfo != null)
            {
                var f = RadioState.ActiveVfo.Filter;
                if (SendsCutIndexes(RadioState.ActiveVfo.Mode))
                    _ = PushCutIndexesToRadioAsync();
                else
                {
                    _ = _radioService.SetFilterLowAsync(f.LowHz);
                    _ = _radioService.SetFilterHighAsync(f.HighHz);
                }
                _ = _radioService.SetCwPitchAsync(f.CwPitchHz);
            }
        };

        _radioService.SpectrumUpdated += update =>
        {
            var enriched = EnrichSpectrumUpdate(update);
            // Spectrum frames arrive on background receive thread; must marshal to UI thread
            // so that the ObservableProperty change notification + binding to SpectrumDisplayControl works reliably.
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(() =>
                {
                    CurrentSpectrum = enriched;
                    PowerOut = (int)(RadioState.RfPowerPercent * 0.85 + (Db_to_Smeter(SMeterDbm) > 8 ? 12 : 0));
                    ForwardPower = PowerOut;
                    ReversePower = Math.Max(0, PowerOut / 5);
                    Swr = (ReversePower > 0) ? Math.Clamp(ReversePower * 3 / 10 + 1, 1, 10) : 1;
                });
            }
            else
            {
                CurrentSpectrum = enriched;
                PowerOut = (int)(RadioState.RfPowerPercent * 0.85 + (Db_to_Smeter(SMeterDbm) > 8 ? 12 : 0));
                ForwardPower = PowerOut;
                ReversePower = Math.Max(0, PowerOut / 5);
                Swr = (ReversePower > 0) ? Math.Clamp(ReversePower * 3 / 10 + 1, 1, 10) : 1;
            }
            // No per-update log here (spectrum frames are very high volume; would flood the log).
        };

        // All server report handlers (PacketReceived, FrequencyReported, BandReported, ModeReported, etc.)
        // are wired exclusively inside WireService() (called later in ctor).
        // This prevents duplicate subscriptions that previously caused double logs and double side-effects.
        // RULE: Report handlers (pushes FROM ms_sdr) must be read-only for state. Never send anything back.

        WireService(_radioService);

        // Wire listeners for the initial ActiveVfo (RadioState ctor sets _activeVfo directly without raising
        // PropertyChanged("ActiveVfo"), so the attachment inside the RadioState handler never runs for startup).
        // This ensures freq changes, mode changes (for bandpass), etc. are wired from the start.
        if (RadioState.ActiveVfo != null)
        {
            RadioState.ActiveVfo.PropertyChanged += OnActiveVfoPropertyChanged;
            if (RadioState.ActiveVfo.Filter != null)
            {
                RadioState.ActiveVfo.Filter.PropertyChanged += OnActiveFilterPropertyChanged;
            }
        }

        // Client-side favorites (MSCC_Favorites.ini) — no ms-sdr traffic
        LoadFavoritesFromStore();

        // Power Cal / Amp Cal band status + selection UI
        InitPowerCalBandStatuses();
        InitAmpCalBandStatuses();

        // Note: StartAsync (which launches subsystems, sends CMD_CHECK_GUI_STATUS (0xFE) with data=1 to signal
        // GUI ready/initialized (ms-sdr then sends versions, startup freq/band, status etc.), and starts periodic 0xF4
        // CMD_SET_KEEP_ALIVE "I'm Alive" messages) is now only triggered explicitly by the Start button.
        // The keep-alive tells ms-sdr the UI is still running (original Master_State_Machine behavior).
        // IsConnected will update when the button is used.
    }

    private void LoadFavoritesFromStore()
    {
        Favorites.Clear();
        foreach (var e in FavoritesStore.Load())
        {
            e.Band = NormalizeFavoriteBand(e.Band, e.FrequencyHz);
            ApplyFavoriteLabels(e);
            Favorites.Add(e);
        }
        // Default filter to radio's current band when possible
        string radioBand = NormalizeFavoriteBand(RadioState.CurrentBand, RadioState.ActiveVfo.FrequencyHz);
        if (FavoriteBandChoices.Any(b => string.Equals(b, radioBand, StringComparison.OrdinalIgnoreCase)))
            FavoriteBandFilter = radioBand;
        RefreshFavoritesForBand();
        MonitorTextBoxText($" Favorites loaded: {Favorites.Count} from {FavoritesStore.StorePath}");
    }

    private void InitPowerCalBandStatuses()
    {
        try
        {
            PowerCalStatusStore.EnsureFileExists();
            var flags = PowerCalStatusStore.Load();

            PowerCalBandStatuses.Clear();
            foreach (int n in PowerCalStatusStore.BandNumbers)
            {
                bool cal = flags.TryGetValue(n, out bool v) && v;
                // Create then set IsCalibrated so ObservableProperty notifies bindings
                var item = new PowerCalBandItem
                {
                    BandNumber = n,
                    BandLabel = n.ToString() // no "M" — shorter cal band buttons
                };
                item.IsCalibrated = cal;
                PowerCalBandStatuses.Add(item);
                string keyHint = n is 2200 or 630 ? $"GEMINUS_B{n}" : $"PROFICIO_B{n}";
                MonitorTextBoxText(
                    $" QRP cal status lamp: {keyHint}={(cal ? 1 : 0)} → IsCalibrated={cal}");
            }
            PowerCalSelectedBand = 0;
            PowerCalSliderValue = 0;
            PowerCalStepLabel = "CALIBRATION STEP: —";
            bool exists = File.Exists(PowerCalStatusStore.StorePath);
            MonitorTextBoxText(
                $" QRP cal status: file={(exists ? "OK" : "MISSING")} path={PowerCalStatusStore.StorePath} " +
                $"(calibrated: {PowerCalBandStatuses.Count(b => b.IsCalibrated)}/{PowerCalBandStatuses.Count})");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" QRP cal status init FAILED: {ex.Message}");
            // Still populate UI lamps so the tab is usable
            PowerCalBandStatuses.Clear();
            foreach (int n in PowerCalStatusStore.BandNumbers)
            {
                PowerCalBandStatuses.Add(new PowerCalBandItem
                {
                    BandNumber = n,
                    BandLabel = n.ToString(),
                    IsCalibrated = false
                });
            }
        }
    }

    /// <summary>
    /// Persist current CALIBRATION STATUS lamps to client-settings.ini (MSCC-owned only).
    /// </summary>
    public void SavePowerCalStatus()
    {
        var map = PowerCalBandStatuses.ToDictionary(b => b.BandNumber, b => b.IsCalibrated);
        PowerCalStatusStore.Save(map);
        MonitorTextBoxText($" QRP cal status saved → {PowerCalStatusStore.StorePath}");
    }

    private void InitAmpCalBandStatuses()
    {
        try
        {
            AmpCalStatusStore.EnsureFileExists();
            var flags = AmpCalStatusStore.Load();

            AmpCalBandStatuses.Clear();
            foreach (int n in AmpCalStatusStore.BandNumbers)
            {
                bool cal = flags.TryGetValue(n, out bool v) && v;
                var item = new PowerCalBandItem
                {
                    BandNumber = n,
                    BandLabel = n.ToString()
                };
                item.IsCalibrated = cal;
                AmpCalBandStatuses.Add(item);
                MonitorTextBoxText(
                    $" Amp cal status lamp: AMP_B{n}={(cal ? 1 : 0)} → IsCalibrated={cal}");
            }
            AmpCalSelectedBand = 0;
            AmpCalSliderValue = -99;
            AmpCalStepLabel = "STEP: 0";
            bool exists = File.Exists(AmpCalStatusStore.StorePath);
            MonitorTextBoxText(
                $" Amp cal status: file={(exists ? "OK" : "MISSING")} path={AmpCalStatusStore.StorePath} " +
                $"(calibrated: {AmpCalBandStatuses.Count(b => b.IsCalibrated)}/{AmpCalBandStatuses.Count})");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Amp cal status init FAILED: {ex.Message}");
            AmpCalBandStatuses.Clear();
            foreach (int n in AmpCalStatusStore.BandNumbers)
            {
                AmpCalBandStatuses.Add(new PowerCalBandItem
                {
                    BandNumber = n,
                    BandLabel = n.ToString(),
                    IsCalibrated = false
                });
            }
        }
    }

    public void SaveAmpCalStatus()
    {
        var map = AmpCalBandStatuses.ToDictionary(b => b.BandNumber, b => b.IsCalibrated);
        AmpCalStatusStore.Save(map);
        MonitorTextBoxText($" Amp cal status saved → {AmpCalStatusStore.StorePath}");
    }

    public void SetAmpCalBandCalibrated(int bandNumber, bool calibrated)
    {
        var item = AmpCalBandStatuses.FirstOrDefault(b => b.BandNumber == bandNumber);
        if (item == null) return;
        if (item.IsCalibrated == calibrated) return;
        item.IsCalibrated = calibrated;
        SaveAmpCalStatus();
    }

    /// <summary>
    /// Amp / QRP drive-table frequencies. QRP CAL and AMP CAL no longer use this
    /// (they use <see cref="ResolvePowerCalFrequencyHz"/>). RX IQ START still falls back to it.
    /// </summary>
    private static long GetAmpCalFrequencyHz(int bandNumber) => bandNumber switch
    {
        2200 => 135_750,
        630 => 475_000,
        160 => 1_810_000,
        80 => 3_510_000,
        60 => 5_330_500,
        40 => 7_010_000,
        30 => 10_110_000,
        20 => 14_150_000,
        17 => 18_110_000,
        15 => 21_200_000,
        12 => 24_900_000,
        10 => 28_010_000,
        _ => 0
    };

    /// <summary>
    /// TX IQ cal frequencies — must match ms-sdr <c>iq_calibration_freqs[]</c>
    /// (IQ_Band_to_Record). Mismatch left the faceplate/SA on e.g. 28.010 while
    /// the server keyed 28.350 → "no carrier" on TX IQ.
    /// </summary>
    private static long GetTxIqFrequencyHz(int bandNumber) => bandNumber switch
    {
        2200 => 136_000,
        630 => 475_000,
        160 => 1_900_000,
        80 => 3_750_000,
        60 => 5_330_500,
        40 => 7_150_000,
        30 => 10_125_000,
        20 => 14_175_000,
        17 => 18_110_000,
        15 => 21_225_000,
        12 => 24_930_000,
        10 => 28_350_000,
        _ => 0
    };

    private void EnsureTxIqBandItems()
    {
        if (TxIqBandItems.Count > 0) return;
        // Same band set and order as QRP / AMP CAL (2200/630 + 160–10); no radio-model gray-out.
        foreach (int n in PowerCalStatusStore.BandNumbers)
        {
            TxIqBandItems.Add(new PowerCalBandItem
            {
                BandNumber = n,
                BandLabel = n.ToString(), // no "M" — match QRP/AMP CAL band buttons
                IsCalibrated = false,
                IsSelected = false
            });
        }
    }

    /// <summary>Enter TX IQ tab: QRP only; snapshot; TX off; tune power 100.</summary>
    public void EnterTxIqTab()
    {
        EnsureTxIqBandItems();
        if (_txIqTabActive) return;
        _txIqTabActive = true;

        if (AmpOn)
        {
            TxIqStatus = "TX IQ requires QRP (turn AMP off).";
            MonitorTextBoxText(" TX IQ ENTER blocked: AMP is on");
            return;
        }

        _preTxIqState = CaptureOperatingStateSnapshot();
        if (PttOn) PttOn = false;
        if (TuneMode) TuneMode = false;
        _ = _radioService.SetTransmitAsync(false);
        _ = _radioService.SetAutoTuneAsync(false);
        _ = _radioService.SetTunePowerAsync(100);
        _suppressTxIqPower = true;
        try { TxIqPower = 100; }
        finally { _suppressTxIqPower = false; }

        TxIqTxOn = false;
        TxIqCommitting = false;
        TxIqStatus = "Select a band, then TX ON. Adjust OFFSET (use external RX for image). SAVE to keep it.";
        MonitorTextBoxText(
            $" TX IQ ENTER: snapshot saved, TUNE_POWER 100, QRP only (AmpOn={AmpOn})");
    }

    /// <summary>Leave TX IQ: stop carrier, restore snapshot.</summary>
    public void LeaveTxIqTab()
    {
        if (!_txIqTabActive) return;
        _txIqTabActive = false;

        ForceStopTxIqSession("leave tab");

        TxIqSelectedBand = 0;
        foreach (var item in TxIqBandItems)
            item.IsSelected = false;
        _suppressTxIqOffset = true;
        try { TxIqOffset = 0; }
        finally { _suppressTxIqOffset = false; }
        _suppressTxIqPhase = true;
        try { TxIqPhase = 0; }
        finally { _suppressTxIqPhase = false; }
        TxIqCommitting = false;
        TxIqStatus = "Select a band (QRP only).";

        var snap = _preTxIqState;
        _preTxIqState = null;
        if (snap == null)
        {
            MonitorTextBoxText(" TX IQ LEAVE: no snapshot");
            return;
        }
        _calTabRestoreTask = RestoreOperatingStateAfterCalTabAsync(snap, "TX IQ");
    }

    private void ForceStopTxIqSession(string reason)
    {
        if (TxIqTxOn || RadioState.IsTransmitting)
        {
            _ = _radioService.SetAutoTuneAsync(false);
            _ = _radioService.SetIqCalibrationTuneAsync(false);
            _ = _radioService.SetTransmitAsync(false);
            RadioState.IsTransmitting = false;
        }
        TxIqTxOn = false;
        MonitorTextBoxText($" TX IQ session stop ({reason})");
    }

    [RelayCommand]
    private async Task SelectTxIqBand(object? param)
    {
        if (AmpOn)
        {
            MessageBox.Show("TX IQ balance requires QRP mode (AMP off).", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (TxIqTxOn)
        {
            MessageBox.Show("Turn TX OFF before changing band.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        int band = 0;
        if (param is int i) band = i;
        else if (param is string s) int.TryParse(s, out band);
        if (band <= 0) return;

        EnsureTxIqBandItems();
        foreach (var item in TxIqBandItems)
            item.IsSelected = item.BandNumber == band;
        TxIqSelectedBand = band;

        long freq = GetTxIqFrequencyHz(band);
        if (freq > 0)
        {
            RadioState.ActiveVfo.FrequencyHz = freq;
            await _radioService.SetFrequencyAsync(freq).ConfigureAwait(true);
        }
        /* Must be TX IQ path before 0x58, else ms-sdr routes band to RX IQ only. */
        await _radioService.SetIqCalibrationRxTxAsync(true).ConfigureAwait(true);
        await _radioService.SetIqBandAsync(band).ConfigureAwait(true);

        _suppressTxIqOffset = true;
        try { TxIqOffset = 0; }
        finally { _suppressTxIqOffset = false; }
        _suppressTxIqPhase = true;   /* trans reports the band's phase (0x2B) right after 0x58 */
        try { TxIqPhase = 0; }
        finally { _suppressTxIqPhase = false; }
        TxIqStatus = $"{band}M @ {freq / 1_000_000.0:F3} MHz — set power, then TX ON.";
        MonitorTextBoxText($" TX IQ band select: {band}m freq={freq} (ms-sdr iq_calibration_freqs)");
    }

    partial void OnTxIqOffsetChanged(int value)
    {
        if (_suppressTxIqOffset) return;
        if (!TxIqTxOn || TxIqSelectedBand <= 0) return;
        int v = Math.Clamp(value, -200, 200);
        if (v != value)
        {
            _suppressTxIqOffset = true;
            try { TxIqOffset = v; }
            finally { _suppressTxIqOffset = false; }
        }
        _ = _radioService.SetIqOffsetAsync(v);
        MonitorTextBoxText($" TX IQ offset: {v}");
    }

    partial void OnTxIqPhaseChanged(int value)
    {
        if (_suppressTxIqPhase) return;
        if (!TxIqTxOn || TxIqSelectedBand <= 0) return;
        int v = Math.Clamp(value, -400, 400);
        if (v != value)
        {
            _suppressTxIqPhase = true;
            try { TxIqPhase = v; }
            finally { _suppressTxIqPhase = false; }
        }
        _ = _radioService.SetIqPhaseAsync(v);
        MonitorTextBoxText($" TX IQ phase: {v} ({v * 0.05:F2} deg)");
    }

    partial void OnTxIqPowerChanged(int value)
    {
        if (_suppressTxIqPower) return;
        if (TxIqSelectedBand <= 0) return;
        int p = Math.Clamp(value, 0, 100);
        _ = _radioService.SetTunePowerAsync(p);
        MonitorTextBoxText($" TX IQ power: {p}%");
    }

    [RelayCommand]
    private async Task ToggleTxIqTx()
    {
        if (AmpOn)
        {
            MessageBox.Show("TX IQ balance requires QRP mode (AMP off).", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (TxIqSelectedBand <= 0)
        {
            MessageBox.Show("SELECT A BAND", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (!TxIqTxOn)
        {
            try
            {
                long freq = GetTxIqFrequencyHz(TxIqSelectedBand);
                if (freq > 0)
                    RadioState.ActiveVfo.FrequencyHz = freq;

                // Ordered like Avalonia / original IQBD_TX_Tune — must await (no race).
                await _radioService.SetIqCalibrationRxTxAsync(true).ConfigureAwait(true);
                await _radioService.SetIqBandAsync(TxIqSelectedBand).ConfigureAwait(true);
                await _radioService.SetTunePowerAsync(TxIqPower).ConfigureAwait(true);
                RadioState.ActiveVfo.Mode = RadioMode.TUNE;
                OnPropertyChanged(nameof(ActiveMode));
                await _radioService.SetModeAsync("TUNE").ConfigureAwait(true);
                await _radioService.SetAutoTuneAsync(true).ConfigureAwait(true);
                /* Also 0x54 ON — keys via IQ_tune_button (same as RIG_TUNE path). */
                await _radioService.SetIqCalibrationTuneAsync(true).ConfigureAwait(true);

                TxIqTxOn = true;
                RadioState.IsTransmitting = true;
                TxIqStatus =
                    $"TX ON @ {freq / 1_000_000.0:F3} MHz — null image with OFFSET, then SAVE or TX OFF.";
                MonitorTextBoxText(
                    $" TX IQ TX ON band={TxIqSelectedBand} freq={freq} power={TxIqPower} → 0x55/0x58/TUNE/RIG_TUNE/0x54");
            }
            catch (Exception ex)
            {
                TxIqTxOn = false;
                RadioState.IsTransmitting = false;
                TxIqStatus = $"TX ON failed: {ex.Message}";
                MonitorTextBoxText($" TX IQ TX ON error: {ex.Message}");
            }
        }
        else
        {
            await StopTxIqCarrierAsync().ConfigureAwait(true);
            TxIqStatus = "TX OFF. Use SAVE to keep the current I/Q value if desired.";
        }
    }

    private async Task StopTxIqCarrierAsync()
    {
        try
        {
            await _radioService.SetAutoTuneAsync(false).ConfigureAwait(true);
            await _radioService.SetIqCalibrationTuneAsync(false).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" TX IQ TX OFF error: {ex.Message}");
        }
        TxIqTxOn = false;
        RadioState.IsTransmitting = false;
        if (_preTxIqState != null)
        {
            RadioMode mode = _preTxIqState.IsVfoB ? _preTxIqState.VfoBMode : _preTxIqState.VfoAMode;
            if (mode == RadioMode.TUNE) mode = RadioMode.USB;
            RadioState.ActiveVfo.Mode = mode;
            OnPropertyChanged(nameof(ActiveMode));
            try
            {
                await _radioService.SetModeAsync(FormatModeDisplay(mode)).ConfigureAwait(true);
            }
            catch { /* best effort */ }
        }
        MonitorTextBoxText(" TX IQ TX OFF → RIG_TUNE 0 / 0x54 OFF");
    }

    private void StopTxIqCarrier() => _ = StopTxIqCarrierAsync();

    [RelayCommand]
    private void ApplyTxIq()
    {
        if (AmpOn)
        {
            MessageBox.Show("TX IQ balance requires QRP mode (AMP off).", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (TxIqSelectedBand <= 0)
        {
            MessageBox.Show("Select a Band", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        var ret = MessageBox.Show(
            "SAVE THE CURRENT I/Q VALUE?",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);
        if (ret != MessageBoxResult.Yes) return;
        CommitTxIqValue();
    }

    private void CommitTxIqValue()
    {
        TxIqCommitting = true;
        TxIqStatus = "SAVING…";
        _ = _radioService.CommitIqAsync();
        MonitorTextBoxText($" TX IQ COMMIT (0x57) band={TxIqSelectedBand} offset={TxIqOffset} phase={TxIqPhase}");
    }

    [RelayCommand]
    private void ResetAllTxIq()
    {
        if (AmpOn)
        {
            MessageBox.Show("TX IQ balance requires QRP mode (AMP off).", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (TxIqTxOn)
        {
            MessageBox.Show("Turn TX OFF before reset.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        var ret = MessageBox.Show(
            "THIS RESETS ALL I/Q VALUES TO FACTORY VALUES.\r\nARE YOU SURE YOU WANT TO CONTINUE?",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (ret != MessageBoxResult.Yes) return;

        _ = _radioService.ResetAllIqBandsAsync();
        _suppressTxIqOffset = true;
        try { TxIqOffset = 0; }
        finally { _suppressTxIqOffset = false; }
        TxIqStatus = "Factory reset of all I/Q bands requested.";
        MonitorTextBoxText(" TX IQ RESET ALL BANDS (0x8D)");
        // ms-sdr 3.196: the factory values also go into the radio, so it now counts as
        // calibrated (to factory values), unlike a new radio with nothing stored. OK only.
        MessageBox.Show("CALIBRATED TO FACTORY VALUES", "MSCC",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>RX IQ tab → RESET ALL: 0 / 0 (no correction) on all bands, files + radio (0x2F).</summary>
    [RelayCommand]
    private void HardResetRxIq() => HardCalReset(MSCC.Core.Protocol.Opcodes.CAL_RESET_RX_IQ,
        "THIS RESETS ALL RX I/Q VALUES TO FACTORY VALUES (NO CORRECTION) ON EVERY BAND.",
        "CALIBRATED TO FACTORY VALUES");

    /// <summary>QRP CAL tab → RESET ALL: factory QRP power table, files + radio (0x2F).</summary>
    [RelayCommand]
    private void HardResetPowerCal() => HardCalReset(MSCC.Core.Protocol.Opcodes.CAL_RESET_POWER,
        "THIS RESETS THE QRP POWER CALIBRATION TO FACTORY VALUES ON EVERY BAND.",
        "CALIBRATED TO FACTORY VALUES");

    /// <summary>AMP CAL tab → RESET ALL: amplifier cal cleared (-99) on all bands, host only (0x2F).</summary>
    [RelayCommand]
    private void HardResetAmpCal() => HardCalReset(MSCC.Core.Protocol.Opcodes.CAL_RESET_AMP,
        "THIS CLEARS THE AMPLIFIER CALIBRATION ON EVERY BAND (NOT CALIBRATED).",
        "AMPLIFIER CALIBRATION CLEARED");

    /// <summary>Ron 2026-11-10: hard reset = host files AND radio (ms-sdr 3.197). Yes/No first,
    /// then an OK-only pop-up. Refused while transmitting or calibrating.</summary>
    private void HardCalReset(byte kind, string question, string done)
    {
        if (!_radioService.IsConnected)
        {
            MessageBox.Show("Start MSCC (connect to the servers) first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }
        if (PowerCalTxOn || AmpCalTxOn || TxIqTxOn || PowerCalCalibrating || AmpCalCalibrating)
        {
            MessageBox.Show("Turn TX OFF and stop calibrating before reset.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }
        var ret = MessageBox.Show(question + "\r\nARE YOU SURE YOU WANT TO CONTINUE?", "MSCC",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (ret != MessageBoxResult.Yes) return;

        _ = _radioService.SendCalResetAllAsync(kind);
        MonitorTextBoxText($" Hard calibration reset sent (0x2F, kind {kind})");

        // Band boxes: AMP is client-settings only -> all white. QRP with a radio store follows the
        // radio's 0x2D report (factory values held = green); without a store -> all white.
        if (kind == MSCC.Core.Protocol.Opcodes.CAL_RESET_AMP)
        {
            foreach (var item in AmpCalBandStatuses)
                item.IsCalibrated = false;
            SaveAmpCalStatus();
        }
        else if (kind == MSCC.Core.Protocol.Opcodes.CAL_RESET_POWER && !_radioCalHasStore)
        {
            foreach (var item in PowerCalBandStatuses)
                item.IsCalibrated = false;
            SavePowerCalStatus();
        }
        MessageBox.Show(done, "MSCC", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>Main-tab BandButton Tag defaults (MainWindow.xaml). Not the server cal table.</summary>
    private static long TryMainBandDefaultHz(int band) => band switch
    {
        2200 => 136_000,
        630 => 474_200,
        160 => 1_800_000,
        80 => 3_500_000,
        60 => 5_350_000,
        40 => 7_000_000,
        30 => 10_100_000,
        20 => 14_000_000,
        17 => 18_100_000,
        15 => 21_000_000,
        12 => 24_900_000,
        10 => 28_000_000,
        _ => 0
    };

    /// <summary>
    /// QRP and AMP cal frequency. Current VFO when it is already on this band,
    /// else last-used for the active VFO when that frequency still maps to the band,
    /// else the main-tab button default.
    /// </summary>
    private long ResolvePowerCalFrequencyHz(int band)
    {
        string want = band + "m";
        long vfoHz = RadioState.ActiveVfo.FrequencyHz;
        if (string.Equals(GetBandNameForFrequency(vfoHz), want, StringComparison.OrdinalIgnoreCase))
            return vfoHz;

        var (lastFreq, _, _, _, _) =
            SpectrumWaterfallSettings.LoadLastUsedForBand(want, UseVfoBLastUsedFile);
        if (lastFreq is >= 10_000 and <= 60_000_000 &&
            string.Equals(GetBandNameForFrequency(lastFreq), want, StringComparison.OrdinalIgnoreCase))
            return lastFreq;

        return TryMainBandDefaultHz(band);
    }

    private static int ParseCalBandParam(object? param) => param switch
    {
        int i => i,
        string s when int.TryParse(s, out int n) => n,
        _ => 0
    };

    /// <summary>Meters for a cal band name such as "20m". False for gen / out of band.</summary>
    private static bool TryCalBandMeters(string? bandName, out int meters)
    {
        meters = 0;
        if (string.IsNullOrEmpty(bandName) ||
            !bandName.EndsWith("m", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!int.TryParse(bandName[..^1], out meters))
            return false;
        return RadioCalBitForBand(meters) >= 0;
    }

    private void ApplyCalFrequencyToActiveVfo(int band, long freqHz)
    {
        bool prev = SuppressLastUsedSave;
        SuppressLastUsedSave = true;
        try
        {
            RadioState.ActiveVfo.FrequencyHz = freqHz;
            RadioState.CurrentBand = band + "m";
            StoreBandForActiveVfo(RadioState.CurrentBand);
        }
        finally
        {
            SuppressLastUsedSave = prev;
        }
    }

    /// <summary>
    /// Select band for amp power cal (original Calibration_Band_button8_Click):
    /// picked frequency, CMD_SET_MAIN_FREQ (0xB6), CMD_SET_AMPLIFIER_INITIALIZE (0xF9),
    /// CMD_SET_AMPLIFIER_POWER (0xFA)=100, reset cal slider to -99.
    /// Tab entry passes force so the same band still sends 0xB6 / 0xF9 / 0xFA.
    /// </summary>
    [RelayCommand]
    private Task SelectAmpCalBand(object? param) =>
        SelectAmpCalBandAsync(ParseCalBandParam(param), force: false);

    private async Task SelectAmpCalBandAsync(int band, bool force)
    {
        if (band <= 0) return;

        // Original: band select disabled while PA TX/calibrating
        if (AmpCalTxOn || AmpCalCalibrating)
        {
            MessageBox.Show(
                "TX ON. BAND CHANGE NOT PERMITTED\r\nSET TX OFF",
                "MSCC",
                MessageBoxButton.OK,
                MessageBoxImage.Asterisk);
            return;
        }

        if (!force && AmpCalSelectedBand == band)
            return;

        long freq = ResolvePowerCalFrequencyHz(band);
        if (freq <= 0)
        {
            MonitorTextBoxText($" Amp Cal band {band}: no calibration frequency");
            return;
        }

        AmpCalSelectedBand = band;
        foreach (var item in AmpCalBandStatuses)
            item.IsSelected = item.BandNumber == band;

        ApplyCalFrequencyToActiveVfo(band, freq);

        if (_radioService.IsConnected)
        {
            try
            {
                await _radioService.SetFrequencyAsync(freq);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" Amp Cal 0xB6 failed: {ex.Message}");
            }
            try
            {
                await _radioService.SetAmplifierInitializeAsync(band);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" Amp Cal 0xF9 failed: {ex.Message}");
            }
            try
            {
                await _radioService.SetAmplifierPowerAsync(100);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" Amp Cal 0xFA failed: {ex.Message}");
            }
        }

        // Original: PA_Calibration_Increment path / PA_hScrollBar.Value = -99
        _suppressAmpCalSlider = true;
        try
        {
            AmpCalSliderValue = -99;
            AmpCalStepLabel = "STEP: 0";
        }
        finally
        {
            _suppressAmpCalSlider = false;
        }

        MonitorTextBoxText(
            $" Amp Cal band selected: {band}m f={freq} → 0xB6, 0xF9 band={band}, 0xFA 100, slider=-99");
    }

    /// <summary>Original Step_Display = 100 + PA_Calibration_Increment (−99…0 → STEP 1…100).</summary>
    private static int AmpCalStepFromSlider(int sliderValue) => 100 + Math.Clamp(sliderValue, -99, 0);

    private void RestoreModeAfterAmpCalTx()
    {
        RadioMode restoreMode = RadioMode.USB;
        if (_preAmpCalState != null)
        {
            restoreMode = _preAmpCalState.IsVfoB
                ? _preAmpCalState.VfoBMode
                : _preAmpCalState.VfoAMode;
        }
        if (restoreMode == RadioMode.TUNE)
            restoreMode = RadioMode.USB;

        RadioState.ActiveVfo.Mode = restoreMode;
        OnPropertyChanged(nameof(ActiveMode));
        _ = _radioService.SetModeAsync(FormatModeDisplay(restoreMode));
    }

    private void StopAmpCalTuneCarrier(string reason)
    {
        _ = _radioService.SetAutoTuneAsync(false);
        AmpCalTxOn = false;
        AmpCalCalibrating = false;
        RadioState.IsTransmitting = false;
        RestoreModeAfterAmpCalTx();
        MonitorTextBoxText($" Amp Cal tune/TX OFF ({reason}) → RIG_TUNE 0");
    }

    /// <summary>
    /// AMP CAL TX toggle (original PA_TX_button8_Click).
    /// On: TUNE_POWER 100, mode TUNE, RIG_TUNE 1. Off: RIG_TUNE 0, restore mode from enter snapshot.
    /// Disabled while manual CALIBRATE session is active (use CALIBRATE to end).
    /// </summary>
    [RelayCommand]
    private void ToggleAmpCalTx()
    {
        if (AmpCalCalibrating)
        {
            MessageBox.Show("Finish or cancel CALIBRATE first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (AmpCalSelectedBand <= 0)
        {
            MessageBox.Show("Select a Band", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (!AmpCalTxOn)
        {
            // Original: CMD_SET_TUNE_POWER 100, CMD_SET_MAIN_MODE TUNE, CMD_SET_RIG_TUNE 1
            _ = _radioService.SetTunePowerAsync(100);
            RadioState.ActiveVfo.Mode = RadioMode.TUNE;
            OnPropertyChanged(nameof(ActiveMode));
            _ = _radioService.SetModeAsync("TUNE");
            _ = _radioService.SetAutoTuneAsync(true);
            AmpCalTxOn = true;
            RadioState.IsTransmitting = true;
            MonitorTextBoxText(
                $" Amp Cal TX ON band={AmpCalSelectedBand} → TUNE_POWER 100, mode TUNE, RIG_TUNE 1 (0xA6)");
        }
        else
        {
            StopAmpCalTuneCarrier("TX button");
        }
    }

    /// <summary>
    /// AMP CAL manual calibrate toggle (original PA_Manual_Calibrate via PA_Calibrate_button).
    /// Start: requires band + transceiver cal for band; TUNE + RIG_TUNE; potentiia −99; enable slider.
    /// Stop: RIG_TUNE off, restore mode, disable slider.
    /// </summary>
    [RelayCommand]
    private void ToggleAmpCalCalibrate()
    {
        if (AmpCalSelectedBand <= 0)
        {
            MessageBox.Show("SELECT A BAND", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        // Original shares Tuning_Mode: if TX/cal already on, button ends the session
        if (AmpCalCalibrating || AmpCalTxOn)
        {
            bool wasCal = AmpCalCalibrating;
            int band = AmpCalSelectedBand;
            StopAmpCalTuneCarrier(wasCal ? "CALIBRATE stop" : "CALIBRATE (was TX)");
            _suppressAmpCalSlider = true;
            try
            {
                AmpCalSliderValue = -99;
                AmpCalStepLabel = "STEP: 0";
            }
            finally
            {
                _suppressAmpCalSlider = false;
            }

            // After a manual calibrate session: accept → green status lamp (client amp-cal-status.ini)
            if (wasCal && band > 0)
            {
                var ret = MessageBox.Show(
                    "ACCEPT THIS CALIBRATION ?",
                    "MSCC",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question,
                    MessageBoxResult.Cancel);

                if (ret == MessageBoxResult.Yes)
                {
                    SetAmpCalBandCalibrated(band, true);
                    MonitorTextBoxText($" Amp Cal ACCEPT band={band}m calibrated (status lamp)");
                }
                else if (ret == MessageBoxResult.No)
                {
                    SetAmpCalBandCalibrated(band, false);
                    MessageBox.Show("CALIBRATION NOT SET", "MSCC",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    MonitorTextBoxText($" Amp Cal REJECT band={band}m not calibrated");
                }
                else
                {
                    // Cancel: leave lamp unchanged (value already sent during slider; no restore of 0x08 prior)
                    MessageBox.Show("CALIBRATION CANCELLED", "MSCC",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    MonitorTextBoxText($" Amp Cal CANCEL band={band}m status lamp unchanged");
                }
            }
            return;
        }

        // Original PA_Check_Proficio_Calibration — transceiver must be calibrated for this band
        var xcvCal = PowerCalBandStatuses.FirstOrDefault(b => b.BandNumber == AmpCalSelectedBand);
        if (xcvCal == null || !xcvCal.IsCalibrated)
        {
            MessageBox.Show(
                "QRP / TRANSCEIVER HAS NOT BEEN CALIBRATED FOR THIS BAND",
                "MSCC",
                MessageBoxButton.OK,
                MessageBoxImage.Asterisk);
            return;
        }

        // Start manual calibrate (original PA_Manual_Calibrate start path)
        _ = _radioService.SetTunePowerAsync(100);
        RadioState.ActiveVfo.Mode = RadioMode.TUNE;
        OnPropertyChanged(nameof(ActiveMode));
        _ = _radioService.SetModeAsync("TUNE");
        _ = _radioService.SetAutoTuneAsync(true);

        AmpCalCalibrating = true;
        AmpCalTxOn = true; // radio is transmitting; TX button shows ON
        RadioState.IsTransmitting = true;

        _suppressAmpCalSlider = true;
        try
        {
            AmpCalSliderValue = -99;
            AmpCalStepLabel = $"STEP: {AmpCalStepFromSlider(-99)}";
        }
        finally
        {
            _suppressAmpCalSlider = false;
        }

        // Original: CMD_SET_POTENTIA_CALIBRATION −99
        _ = _radioService.SetPotentiaCalibrationAsync(-99);

        MonitorTextBoxText(
            $" Amp Cal CALIBRATE START band={AmpCalSelectedBand} → TUNE + RIG_TUNE 1, 0x08 −99, slider enabled");
    }

    partial void OnAmpCalSliderValueChanged(int value)
    {
        value = Math.Clamp(value, -99, 0);
        int step = AmpCalStepFromSlider(value);
        if (!_suppressAmpCalSlider)
            AmpCalStepLabel = $"STEP: {step}";

        // Original PA_hScrollBar_Scroll → CMD_SET_POTENTIA_CALIBRATION (int32)
        if (!_suppressAmpCalSlider && AmpCalCalibrating)
        {
            _ = _radioService.SetPotentiaCalibrationAsync(value);
            MonitorTextBoxText($" Amp Cal slider → 0x08: {value} (STEP {step})");
        }
    }

    /// <summary>Radio band bit (MSCC order) for a QRP CAL band in meters, or -1.</summary>
    private static int RadioCalBitForBand(int meters) => meters switch
    {
        10 => 0, 12 => 1, 15 => 2, 17 => 3, 20 => 4, 30 => 5,
        40 => 6, 60 => 7, 80 => 8, 160 => 9, 630 => 10, 2200 => 11,
        _ => -1
    };

    /// <summary>
    /// ms-sdr 3.189 0x2D: what the radio holds. Kind 3 (power) drives the QRP CAL lamps:
    /// green = the radio holds a saved value for that band, white = default (factory) value.
    /// Without a store (older firmware) the lamps stay on client-settings.ini.
    /// </summary>
    private void ApplyRadioCalStatus(int kind, bool hasStore, int mask)
    {
        string kindName = kind switch { 1 => "RX IQ", 2 => "TX IQ", 3 => "power", _ => $"kind {kind}" };
        MonitorTextBoxText($" Radio cal status: {kindName} store={hasStore} mask=0x{mask:X4}");
        if (!hasStore) WarnFirmwareUpdate();
        if (kind != 3) return;      // RX / TX IQ lamps: later
        if (!hasStore)
        {
            if (_radioCalHasStore)
            {
                _radioCalHasStore = false;
                ApplyLocalPowerCalLamps();
            }
            return;
        }
        _radioCalHasStore = true;
        foreach (var item in PowerCalBandStatuses)
        {
            int bit = RadioCalBitForBand(item.BandNumber);
            item.IsCalibrated = bit >= 0 && (mask & (1 << bit)) != 0;
        }
    }

    private bool _firmwareUpdateWarned;

    /// <summary>
    /// 0x2D with no store = radio firmware without the calibration store (0xC8). Once per run:
    /// MSCC keeps running on the calibration files, but the radio must be updated.
    /// </summary>
    private void WarnFirmwareUpdate()
    {
        if (_firmwareUpdateWarned) return;
        _firmwareUpdateWarned = true;
        MonitorTextBoxText(" Radio firmware has no calibration store: firmware update required");
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            MessageBox.Show(
                "RADIO FIRMWARE UPDATE REQUIRED\r\n\r\n" +
                "This version of MSCC stores calibration in the radio.\r\n" +
                "The radio's firmware is too old to do that.\r\n\r\n" +
                "Update the radio firmware (the firmware is in the\r\n" +
                "PSoC Firmware / Black Pill Firmware folders of the MSCC install).\r\n\r\n" +
                "Minimum firmware:\r\n" +
                "  Black Pill 3.14\r\n" +
                "  Proficio Legacy 1.236,  MKII PTT 3.243,  MKII ATU 4.244\r\n" +
                "  Geminus MKII 2.153,  Geminus Legacy 5.153\r\n" +
                "  Ultimus Legacy 6.236,  MKII ATU 7.244,  MKII PTT 8.243\r\n\r\n" +
                "Until then MSCC uses the calibration files on this PC.",
                "MSCC", MessageBoxButton.OK, MessageBoxImage.Warning));
    }

    /// <summary>QRP CAL lamps from client-settings.ini (radios without a calibration store).</summary>
    private void ApplyLocalPowerCalLamps()
    {
        try
        {
            var flags = PowerCalStatusStore.Load();
            foreach (var item in PowerCalBandStatuses)
                item.IsCalibrated = flags.TryGetValue(item.BandNumber, out bool v) && v;
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" QRP cal status (local) load failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Set calibrated flag for a QRP CAL band and save client-settings.ini.
    /// </summary>
    public void SetPowerCalBandCalibrated(int bandNumber, bool calibrated)
    {
        if (_radioCalHasStore) return;  // 3.189: lamps follow the radio's mask (0x2D)
        var item = PowerCalBandStatuses.FirstOrDefault(b => b.BandNumber == bandNumber);
        if (item == null) return;
        if (item.IsCalibrated == calibrated) return;
        item.IsCalibrated = calibrated;
        SavePowerCalStatus();
    }

    private bool _suppressPowerCalSlider;

    /// <summary>
    /// Select band for QRP power cal: UI highlight, then 0xA1, then 0xB6 at the picked frequency.
    /// Band number is meters (160…10, 2200, 630). Tab entry passes force so the same band
    /// still sends 0xA1 then 0xB6. Does not change mode.
    /// </summary>
    [RelayCommand]
    private Task SelectPowerCalBand(object? param) =>
        SelectPowerCalBandAsync(ParseCalBandParam(param), force: false);

    private async Task SelectPowerCalBandAsync(int band, bool force)
    {
        if (band <= 0) return;

        // Original: no band change while TX (calibration tune) is on
        if (PowerCalTxOn || PowerCalCalibrating)
        {
            MessageBox.Show(
                "TX ON. BAND CHANGE NOT PERMITTED\r\nSET TX OFF",
                "MSCC",
                MessageBoxButton.OK,
                MessageBoxImage.Asterisk);
            return;
        }

        if (!force && PowerCalSelectedBand == band)
            return;

        long calFreq = ResolvePowerCalFrequencyHz(band);
        if (calFreq <= 0)
        {
            MonitorTextBoxText($" QRP Cal band {band}: no calibration frequency");
            return;
        }

        PowerCalSelectedBand = band;
        foreach (var item in PowerCalBandStatuses)
            item.IsSelected = item.BandNumber == band;

        ApplyCalFrequencyToActiveVfo(band, calFreq);

        if (_radioService.IsConnected)
        {
            try
            {
                await _radioService.SetBandPowerBandAsync(band);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" QRP Cal 0xA1 failed: {ex.Message}");
            }
            try
            {
                await _radioService.SetFrequencyAsync(calFreq);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" QRP Cal 0xB6 failed: {ex.Message}");
            }
        }

        MonitorTextBoxText($" QRP Cal band selected: {band}m f={calFreq} → 0xA1 then 0xB6");
    }

    partial void OnPowerCalSliderValueChanged(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (!_suppressPowerCalSlider)
            PowerCalStepLabel = $"CALIBRATION STEP: {value}";

        // Original: Proficio_Calibrate_Power_hScrollBar_Scroll → CMD_SET_BAND_POWER_POWER (0xA2)
        // Only when user moves the slider during an active calibrate session (not server 0xB4 apply).
        if (!_suppressPowerCalSlider && PowerCalCalibrating)
        {
            _ = _radioService.SetBandPowerPowerAsync(value);
            MonitorTextBoxText($" Pwr Cal power slider → 0xA2: {value}");
        }
    }

    /// <summary>Apply server calibration step (0xB4) to slider and label without echoing 0xA2.</summary>
    private void ApplyBandPowerReport(int step)
    {
        step = Math.Clamp(step, 0, 100);
        _powerCalPreviousReceivedStep = step;
        // Do not move the slider while user is actively calibrating (they are driving 0xA2).
        if (PowerCalCalibrating)
        {
            PowerCalStepLabel = $"CALIBRATION STEP: {PowerCalSliderValue}";
            MonitorTextBoxText($" Pwr Cal step from server (0xB4): {step} (ignored while calibrating)");
            return;
        }

        _suppressPowerCalSlider = true;
        try
        {
            PowerCalSliderValue = step;
            PowerCalStepLabel = $"CALIBRATION STEP: {step}";
        }
        finally
        {
            _suppressPowerCalSlider = false;
        }
        MonitorTextBoxText($" Pwr Cal step from server (0xB4): {step}");
    }

    /// <summary>Once per session: user confirmed antenna/dummy load warning before cal TX.</summary>
    private bool _powerCalWarningAccepted;

    /// <summary>
    /// Ensure antenna/dummy-load warning accepted once per session. Returns false if user declines.
    /// </summary>
    private bool EnsurePowerCalWarningAccepted()
    {
        if (_powerCalWarningAccepted)
            return true;

        var ret = MessageBox.Show(
            "IS A WELL MATCHED ANTENNA OR DUMMY LOAD ATTACHED?\n\n" +
            "A 50Ω 5W OR BETTER DUMMY LOAD IS PREFERRED",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Asterisk);
        if (ret != MessageBoxResult.Yes)
            return false;
        _powerCalWarningAccepted = true;
        return true;
    }

    /// <summary>
    /// Put the pre-tab mode back after QRP CAL TX/CALIBRATE stop. Snapshot mode TUNE falls back to USB.
    /// Does not assign <see cref="ActiveMode"/> (that setter writes last-used).
    /// </summary>
    private async Task RestoreModeAfterPowerCalTxAsync()
    {
        RadioMode restoreMode = RadioMode.USB;
        if (_prePowerCalState != null)
        {
            restoreMode = _prePowerCalState.IsVfoB
                ? _prePowerCalState.VfoBMode
                : _prePowerCalState.VfoAMode;
        }
        if (restoreMode == RadioMode.TUNE)
            restoreMode = RadioMode.USB;

        RadioState.ActiveVfo.Mode = restoreMode;
        OnPropertyChanged(nameof(ActiveMode));
        try
        {
            await _radioService.SetModeAsync(FormatModeDisplay(restoreMode));
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal mode restore: {ex.Message}");
        }
    }

    /// <summary>Mode TUNE and 0xA6, then 0xAC. CALIBRATE also sends 0xA2 0 before 0xAC.</summary>
    private async Task StartPowerCalTuneCarrierAsync(bool calibrate)
    {
        try
        {
            await _radioService.SetTunePowerAsync(100);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal TUNE_POWER: {ex.Message}");
        }

        RadioState.ActiveVfo.Mode = RadioMode.TUNE;
        OnPropertyChanged(nameof(ActiveMode));
        try
        {
            await _radioService.SetModeAsync("TUNE");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal mode TUNE: {ex.Message}");
        }

        try
        {
            await _radioService.SetAutoTuneAsync(true);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal 0xA6 on: {ex.Message}");
        }

        if (calibrate)
        {
            try
            {
                await _radioService.SetBandPowerPowerAsync(0);
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" Pwr Cal 0xA2 0: {ex.Message}");
            }
        }

        try
        {
            await _radioService.SetCalibrationTuneAsync(true);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal 0xAC on: {ex.Message}");
        }
    }

    /// <summary>0xAC off, then 0xA6 off, then the pre-tab mode. Stays on the cal frequency.</summary>
    private async Task StopPowerCalTuneCarrierAsync()
    {
        try
        {
            await _radioService.SetCalibrationTuneAsync(false);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal 0xAC off: {ex.Message}");
        }
        try
        {
            await _radioService.SetAutoTuneAsync(false);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal 0xA6 off: {ex.Message}");
        }
        await RestoreModeAfterPowerCalTxAsync();
    }

    /// <summary>
    /// Pwr Cal TX toggle. On: mode TUNE, 0xA6, then 0xAC. Off: 0xAC, 0xA6, restore pre-tab mode.
    /// Requires band selected; first use shows antenna warning.
    /// Disabled while manual CALIBRATE session is active (original mutual exclusion).
    /// </summary>
    [RelayCommand]
    private async Task TogglePowerCalTx()
    {
        if (PowerCalCalibrating)
        {
            MessageBox.Show("Finish or cancel CALIBRATE first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (PowerCalSelectedBand <= 0)
        {
            MessageBox.Show("Select a Band", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (!PowerCalTxOn && !EnsurePowerCalWarningAccepted())
            return;

        if (!PowerCalTxOn)
        {
            PowerCalTxOn = true;
            await StartPowerCalTuneCarrierAsync(calibrate: false);
            MonitorTextBoxText(
                $" Pwr Cal TX: ON → mode TUNE, 0xA6 1, then 0xAC 1 band={PowerCalSelectedBand}");
        }
        else
        {
            PowerCalTxOn = false;
            await StopPowerCalTuneCarrierAsync();
            MonitorTextBoxText(
                $" Pwr Cal TX: OFF → 0xAC 0, 0xA6 0, mode restored band={PowerCalSelectedBand}");
        }
    }

    /// <summary>
    /// Manual CALIBRATE toggle (original Proficio_Manual_Calibrate_button_Click).
    /// Start: mode TUNE, 0xA6, slider=0 → 0xA2 0, then 0xAC 1. Stop: 0xAC, 0xA6, restore mode, Yes/No save.
    /// </summary>
    [RelayCommand]
    private async Task TogglePowerCalCalibrate()
    {
        if (PowerCalSelectedBand <= 0)
        {
            MessageBox.Show("Select a Band", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        // TX-only path is active — must turn TX off before calibrate session (original disables CALIBRATE while TX).
        if (PowerCalTxOn && !PowerCalCalibrating)
        {
            MessageBox.Show("TX ON. SET TX OFF BEFORE CALIBRATE", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }

        if (!PowerCalCalibrating)
        {
            if (!EnsurePowerCalWarningAccepted())
                return;

            // Start calibrate session: TUNE + 0xA6, then 0xA2 0, then 0xAC 1. Do not recapture the pre-tab snapshot.
            PowerCalCalibrating = true;
            PowerCalTxOn = true;

            _suppressPowerCalSlider = true;
            try
            {
                PowerCalSliderValue = 0;
                PowerCalStepLabel = "CALIBRATION STEP: 0";
            }
            finally
            {
                _suppressPowerCalSlider = false;
            }

            await StartPowerCalTuneCarrierAsync(calibrate: true);
            MonitorTextBoxText(
                $" Pwr Cal CALIBRATE START band={PowerCalSelectedBand} → mode TUNE, 0xA6 1, 0xA2 0, 0xAC 1");
        }
        else
        {
            // End calibrate session. 3.189: slider steps were live only; save happens below on Yes.
            int finalStep = Math.Clamp(PowerCalSliderValue, 0, 100);
            PowerCalCalibrating = false;
            PowerCalTxOn = false;
            await StopPowerCalTuneCarrierAsync();

            _suppressPowerCalSlider = true;
            try
            {
                PowerCalSliderValue = 0;
                PowerCalStepLabel = "CALIBRATION STEP: —";
            }
            finally
            {
                _suppressPowerCalSlider = false;
            }

            MonitorTextBoxText(
                $" Pwr Cal CALIBRATE STOP band={PowerCalSelectedBand} → 0xAC 0, 0xA6 0, mode restored");

            var ret = MessageBox.Show(
                $"SAVE THIS CALIBRATION?\r\n\r\nYes: save step {finalStep} for {PowerCalSelectedBand} m (stored in the radio).\r\nNo: go back to the previous value.",
                "MSCC",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.Yes);

            int band = PowerCalSelectedBand;
            if (ret == MessageBoxResult.Yes)
            {
                // 0xA2 | 0x8000: ms-sdr writes the radio, trans writes power_cal.ini.
                _ = _radioService.SaveBandPowerAsync(finalStep);
                _powerCalPreviousReceivedStep = finalStep;
                _suppressPowerCalSlider = true;
                try
                {
                    PowerCalSliderValue = finalStep;
                    PowerCalStepLabel = $"CALIBRATION STEP: {finalStep}";
                }
                finally
                {
                    _suppressPowerCalSlider = false;
                }
                if (_radioCalHasStore)
                    MonitorTextBoxText($" Pwr Cal SAVE band={band}m step={finalStep} (lamp follows the radio, 0x2D)");
                else
                {
                    SetPowerCalBandCalibrated(band, true);
                    MonitorTextBoxText($" Pwr Cal SAVE band={band}m step={finalStep} (no radio store: local lamp)");
                }
            }
            else
            {
                // No: restore the value from before the session (live only, nothing saved)
                int restore = Math.Clamp(_powerCalPreviousReceivedStep, 0, 100);
                _ = _radioService.SetBandPowerPowerAsync(restore);
                _suppressPowerCalSlider = true;
                try
                {
                    PowerCalSliderValue = restore;
                    PowerCalStepLabel = $"CALIBRATION STEP: {restore}";
                }
                finally
                {
                    _suppressPowerCalSlider = false;
                }
                MessageBox.Show("CALIBRATION NOT SAVED. PREVIOUS VALUE RESTORED.", "MSCC",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                MonitorTextBoxText(
                    $" Pwr Cal NOT SAVED band={band}m restore 0xA2={restore} (live)");
            }
        }
    }

    /// <summary>Snapshot taken when entering TRANS CAL or AMP CAL (restored + sent on leave).</summary>
    private OperatingStateSnapshot? _prePowerCalState;
    private bool _powerCalTabActive;
    private OperatingStateSnapshot? _preAmpCalState;
    private bool _ampCalTabActive;

    private sealed class OperatingStateSnapshot
    {
        public bool IsVfoB;
        public long VfoAFrequencyHz;
        public long VfoBFrequencyHz;
        public RadioMode VfoAMode;
        public RadioMode VfoBMode;
        public string CurrentBand = "";
        public int LowCutIndex;
        public int HighCutIndex;
        public int CwFilterIndex;
        public int TunePowerPercent;
    }

    private OperatingStateSnapshot CaptureOperatingStateSnapshot() => new()
    {
        IsVfoB = RadioState.ActiveVfo == RadioState.VfoB,
        VfoAFrequencyHz = RadioState.VfoA.FrequencyHz,
        VfoBFrequencyHz = RadioState.VfoB.FrequencyHz,
        VfoAMode = RadioState.VfoA.Mode,
        VfoBMode = RadioState.VfoB.Mode,
        CurrentBand = RadioState.CurrentBand ?? GetBandNameForFrequency(RadioState.ActiveVfo.FrequencyHz),
        LowCutIndex = LowCutIndex,
        HighCutIndex = HighCutIndex,
        CwFilterIndex = CwFilterIndex,
        TunePowerPercent = TunePowerPercent
    };

    /// <summary>
    /// Enter Pwr Cal: snapshot operating state (incl. Tune power), then set tune power to 100%
    /// so the server can run calibration at full power (original powertabPage1_Enter).
    /// </summary>
    public void EnterPowerCalTab()
    {
        if (_powerCalTabActive) return;
        _powerCalTabActive = true;

        _prePowerCalState = CaptureOperatingStateSnapshot();

        // Original: Previous_Tune_power = TUNE_Power; SendCommand(CMD_SET_TUNE_POWER, 100)
        _ = _radioService.SetTunePowerAsync(100);
        MonitorTextBoxText(
            $" Pwr Cal ENTER: snapshot VFO={(_prePowerCalState.IsVfoB ? "B" : "A")} " +
            $"A={_prePowerCalState.VfoAFrequencyHz} B={_prePowerCalState.VfoBFrequencyHz} " +
            $"band={_prePowerCalState.CurrentBand} tunePwr saved={_prePowerCalState.TunePowerPercent}% → send TUNE_POWER 100");

        // After the snapshot, so leave-tab restores the pre-tab frequency. No mode change.
        AutoSelectCalBandForActiveVfo(powerCal: true);
    }

    /// <summary>
    /// Leave Pwr Cal: restore snapshot locally and push full state to ms-sdr (server only knows last cal state).
    /// </summary>
    public void LeavePowerCalTab(bool carrierAlreadyStopped = false)
    {
        if (!_powerCalTabActive) return;
        _powerCalTabActive = false;

        // End cal TX / calibrate session if still on (must tell server — it only knows last state)
        if (PowerCalCalibrating && PowerCalSelectedBand > 0)
        {
            // 3.189: leaving mid-session = not saved; put the previous value back (live only)
            int restore = Math.Clamp(_powerCalPreviousReceivedStep, 0, 100);
            _ = _radioService.SetBandPowerPowerAsync(restore);
            MonitorTextBoxText($" Pwr Cal LEAVE during CALIBRATE: not saved, restore 0xA2={restore}");
        }
        Task carrierOff = Task.CompletedTask;
        if (PowerCalTxOn || PowerCalCalibrating)
        {
            PowerCalTxOn = false;
            PowerCalCalibrating = false;
            if (!carrierAlreadyStopped)
                carrierOff = StopPowerCalCarrierForLeaveAsync();
            MonitorTextBoxText(carrierAlreadyStopped
                ? " Pwr Cal LEAVE: TX already stopped (0xAC 0, 0xA6 0)"
                : " Pwr Cal LEAVE: TX off → 0xAC 0, 0xA6 0");
        }

        PowerCalSelectedBand = 0;
        foreach (var item in PowerCalBandStatuses)
            item.IsSelected = false;
        _suppressPowerCalSlider = true;
        try
        {
            PowerCalSliderValue = 0;
            PowerCalStepLabel = "CALIBRATION STEP: —";
        }
        finally
        {
            _suppressPowerCalSlider = false;
        }

        var snap = _prePowerCalState;
        _prePowerCalState = null;
        if (snap == null)
        {
            _calTabRestoreTask = carrierOff;
            MonitorTextBoxText(" Pwr Cal LEAVE: no snapshot (nothing to restore)");
            return;
        }

        // Disconnect already finished 0xAC/0xA6 and GetResult's this task from the UI thread,
        // so that path must be Restore itself (its first await is ConfigureAwait(false)).
        // Tab leave still waits for 0xAC then 0xA6 before the snapshot restore.
        _calTabRestoreTask = carrierOff.IsCompleted
            ? RestoreOperatingStateAfterCalTabAsync(snap, "Pwr Cal")
            : RestorePowerCalAfterCarrierOffAsync(carrierOff, snap);
    }

    private async Task RestorePowerCalAfterCarrierOffAsync(Task carrierOff, OperatingStateSnapshot snap)
    {
        await carrierOff;
        await RestoreOperatingStateAfterCalTabAsync(snap, "Pwr Cal");
    }

    /// <summary>
    /// Enter AMP CAL: snapshot operating state (original MFC_Enter saves Previous_Tune_power,
    /// forces TX/tune off, sets TUNE_POWER 100 for amp cal drive).
    /// </summary>
    public void EnterAmpCalTab()
    {
        if (_ampCalTabActive) return;
        _ampCalTabActive = true;

        _preAmpCalState = CaptureOperatingStateSnapshot();

        // Original MFC_Enter: ensure TX/tune off, then TUNE_POWER 100
        if (PttOn) PttOn = false;
        if (TuneMode) TuneMode = false;
        _ = _radioService.SetTransmitAsync(false);
        _ = _radioService.SetAutoTuneAsync(false);
        _ = _radioService.SetTunePowerAsync(100);

        MonitorTextBoxText(
            $" Amp Cal ENTER: snapshot VFO={(_preAmpCalState.IsVfoB ? "B" : "A")} " +
            $"A={_preAmpCalState.VfoAFrequencyHz} B={_preAmpCalState.VfoBFrequencyHz} " +
            $"band={_preAmpCalState.CurrentBand} tunePwr saved={_preAmpCalState.TunePowerPercent}% → TX/TUNE off, TUNE_POWER 100");

        // After the snapshot, so leave-tab restores the pre-tab frequency. No mode change.
        AutoSelectCalBandForActiveVfo(powerCal: false);
    }

    /// <summary>
    /// Leave AMP CAL: clear cal UI, stop TX/tune, restore snapshot + send to ms-sdr
    /// (original MFC_Leave: RIG_TUNE 0, TX 0, restore TUNE_POWER, re-select previous band).
    /// </summary>
    public void LeaveAmpCalTab(bool carrierAlreadyStopped = false)
    {
        if (!_ampCalTabActive) return;
        _ampCalTabActive = false;

        // Original MFC_Leave: RIG_TUNE 0, TX 0 (end amp cal TX / calibrate if active)
        if (AmpCalTxOn || AmpCalCalibrating)
        {
            AmpCalTxOn = false;
            AmpCalCalibrating = false;
            RadioState.IsTransmitting = false;
            MonitorTextBoxText(" Amp Cal LEAVE: TX/cal was on → RIG_TUNE off");
        }
        if (PttOn) PttOn = false;
        if (TuneMode) TuneMode = false;
        if (!carrierAlreadyStopped)
        {
            _ = _radioService.SetTransmitAsync(false);
            _ = _radioService.SetAutoTuneAsync(false);
        }

        // Clear amp cal UI (band was for cal freqs only)
        AmpCalSelectedBand = 0;
        foreach (var item in AmpCalBandStatuses)
            item.IsSelected = false;
        _suppressAmpCalSlider = true;
        try
        {
            AmpCalSliderValue = -99;
            AmpCalStepLabel = "STEP: 0";
        }
        finally
        {
            _suppressAmpCalSlider = false;
        }

        var snap = _preAmpCalState;
        _preAmpCalState = null;
        if (snap == null)
        {
            MonitorTextBoxText(" Amp Cal LEAVE: no snapshot (nothing to restore)");
            return;
        }

        _calTabRestoreTask = RestoreOperatingStateAfterCalTabAsync(snap, "Amp Cal");
    }

    /// <summary>
    /// Highlight and tune the cal band the active VFO is already on.
    /// gen / out of band leaves the selection empty. Does not change mode.
    /// </summary>
    private void AutoSelectCalBandForActiveVfo(bool powerCal)
    {
        string name = GetBandNameForFrequency(RadioState.ActiveVfo.FrequencyHz);
        if (!TryCalBandMeters(name, out int band))
            return;
        if (powerCal)
            _ = SelectPowerCalBandAsync(band, force: true);
        else
            _ = SelectAmpCalBandAsync(band, force: true);
    }

    /// <summary>0xAC off, then 0xA6 off. Leave-tab only; the snapshot restore sends the old mode.</summary>
    private async Task StopPowerCalCarrierForLeaveAsync()
    {
        try
        {
            await _radioService.SetCalibrationTuneAsync(false).ConfigureAwait(false);
            await _radioService.SetAutoTuneAsync(false).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pwr Cal LEAVE TX off failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Disconnect and app close do not go through the tab SelectionChanged leave path.
    /// Stop QRP (0xAC, 0xA6, restore) and AMP (existing leave) while the radio is still connected.
    /// </summary>
    public void StopCalTabsBeforeDisconnect()
    {
        try
        {
            if (_powerCalTabActive || PowerCalTxOn || PowerCalCalibrating)
            {
                bool keyed = PowerCalTxOn || PowerCalCalibrating;
                if (keyed && _radioService.IsConnected)
                {
                    try { _radioService.SetCalibrationTuneAsync(false).GetAwaiter().GetResult(); }
                    catch (Exception ex) { MonitorTextBoxText($" Pwr Cal disconnect 0xAC off: {ex.Message}"); }
                    try { _radioService.SetAutoTuneAsync(false).GetAwaiter().GetResult(); }
                    catch (Exception ex) { MonitorTextBoxText($" Pwr Cal disconnect 0xA6 off: {ex.Message}"); }
                }
                if (!_powerCalTabActive)
                    _powerCalTabActive = true;
                LeavePowerCalTab(carrierAlreadyStopped: keyed);
                try { _calTabRestoreTask.GetAwaiter().GetResult(); }
                catch (Exception ex) { MonitorTextBoxText($" Pwr Cal disconnect restore: {ex.Message}"); }
            }

            if (_ampCalTabActive || AmpCalTxOn || AmpCalCalibrating)
            {
                if (_radioService.IsConnected)
                {
                    try { _radioService.SetTransmitAsync(false).GetAwaiter().GetResult(); }
                    catch (Exception ex) { MonitorTextBoxText($" Amp Cal disconnect TX off: {ex.Message}"); }
                    try { _radioService.SetAutoTuneAsync(false).GetAwaiter().GetResult(); }
                    catch (Exception ex) { MonitorTextBoxText($" Amp Cal disconnect 0xA6 off: {ex.Message}"); }
                }
                if (!_ampCalTabActive)
                    _ampCalTabActive = true;
                LeaveAmpCalTab(carrierAlreadyStopped: true);
                try { _calTabRestoreTask.GetAwaiter().GetResult(); }
                catch (Exception ex) { MonitorTextBoxText($" Amp Cal disconnect restore: {ex.Message}"); }
            }
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Cal tab stop before disconnect: {ex.Message}");
        }
    }

    private async Task RestoreOperatingStateAfterCalTabAsync(OperatingStateSnapshot snap, string logTag)
    {
        try
        {
            MonitorTextBoxText(
                $" {logTag} LEAVE: restoring VFO={(snap.IsVfoB ? "B" : "A")} " +
                $"freq={(snap.IsVfoB ? snap.VfoBFrequencyHz : snap.VfoAFrequencyHz)} band={snap.CurrentBand}");

            // Restore client-side VFO memories first
            bool prevSuppress = SuppressLastUsedSave;
            SuppressLastUsedSave = true;
            try
            {
                RadioState.VfoA.FrequencyHz = snap.VfoAFrequencyHz;
                RadioState.VfoB.FrequencyHz = snap.VfoBFrequencyHz;
                RadioState.VfoA.Mode = snap.VfoAMode;
                RadioState.VfoB.Mode = snap.VfoBMode;

                // Active VFO (raises ActiveVfo → ApplyActiveVfoToRadioAsync with VFO/freq/mode)
                bool wantB = snap.IsVfoB;
                bool isB = RadioState.ActiveVfo == RadioState.VfoB;
                if (wantB != isB)
                {
                    StoreBandForActiveVfo(RadioState.CurrentBand);
                    RadioState.ToggleActiveVfo();
                }

                // Ensure freqs/modes match snapshot after any ActiveVfo side effects
                RadioState.VfoA.FrequencyHz = snap.VfoAFrequencyHz;
                RadioState.VfoB.FrequencyHz = snap.VfoBFrequencyHz;
                RadioState.VfoA.Mode = snap.VfoAMode;
                RadioState.VfoB.Mode = snap.VfoBMode;

                if (!string.IsNullOrWhiteSpace(snap.CurrentBand) && snap.CurrentBand != "?")
                    RadioState.CurrentBand = snap.CurrentBand;

                LowCutIndex = snap.LowCutIndex;
                HighCutIndex = snap.HighCutIndex;
                CwFilterIndex = snap.CwFilterIndex;
                TunePowerPercent = snap.TunePowerPercent;

                OnPropertyChanged(nameof(ActiveMode));
                OnPropertyChanged(nameof(IsVfoAActive));
                OnPropertyChanged(nameof(IsVfoBActive));
            }
            finally
            {
                SuppressLastUsedSave = prevSuppress;
            }

            // Explicit full push to server (do not rely only on PropertyChanged race)
            byte vfo = snap.IsVfoB ? Opcodes.VFO_B : Opcodes.VFO_A;
            long freq = snap.IsVfoB ? snap.VfoBFrequencyHz : snap.VfoAFrequencyHz;
            string mode = FormatModeDisplay(snap.IsVfoB ? snap.VfoBMode : snap.VfoAMode);

            await _radioService.SetActiveVfoAsync(vfo).ConfigureAwait(false);
            await Task.Delay(10).ConfigureAwait(false);
            await _radioService.SetFrequencyAsync(freq).ConfigureAwait(false);
            await _radioService.SetModeAsync(mode).ConfigureAwait(false);

            // Filters: send Hz via service (same path as OnActiveFilterPropertyChanged)
            var f = RadioState.ActiveVfo.Filter;
            if (f != null)
            {
                if (SendsCutIndexes(RadioState.ActiveVfo.Mode))
                    await PushCutIndexesToRadioAsync().ConfigureAwait(false);
                else
                {
                    await _radioService.SetFilterLowAsync(f.LowHz).ConfigureAwait(false);
                    await _radioService.SetFilterHighAsync(f.HighHz).ConfigureAwait(false);
                }
            }
            await _radioService.SetCwFilterAsync(snap.CwFilterIndex).ConfigureAwait(false);
            await _radioService.SetTunePowerAsync(snap.TunePowerPercent).ConfigureAwait(false);

            MonitorTextBoxText(
                $" {logTag} LEAVE: restored+sent VFO={(snap.IsVfoB ? "B" : "A")} f={freq} mode={mode} band={snap.CurrentBand} tunePwr={snap.TunePowerPercent}%");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" {logTag} LEAVE restore FAILED: {ex.Message}");
        }
    }

    private void ApplyFavoriteLabels(FavoriteEntry e)
    {
        e.LowCutLabel = IndexLabel(LowCutOptions, e.LowCutIndex);
        e.HighCutLabel = HighCutButtonLabel(e.HighCutIndex);
        e.CwFilterLabel = IndexLabel(CwFilterOptions, e.CwFilterIndex);
    }

    private static string IndexLabel(ObservableCollection<string> options, int index)
    {
        if (options == null || options.Count == 0) return index.ToString();
        int i = Math.Clamp(index, 0, options.Count - 1);
        return options[i];
    }

    /// <summary>Normalize band keys so "20M" / "20m" match for per-band lists.</summary>
    private static string NormalizeFavoriteBand(string? band, long frequencyHz = 0)
    {
        string b = (band ?? "").Trim().ToLowerInvariant();
        if (b is "gen" or "general") return "gen";
        if (!string.IsNullOrEmpty(b) && b != "?")
            return b;
        string fromFreq = GetBandNameForFrequency(frequencyHz);
        return fromFreq == "?" ? "40m" : fromFreq;
    }

    partial void OnFavoriteBandFilterChanged(string value)
    {
        RefreshFavoritesForBand();
    }

    /// <summary>
    /// Rebuild the visible list for <see cref="FavoriteBandFilter"/> only, sorted by name then freq.
    /// Same name may exist on other bands (e.g. FT-8 on 20m and 15m).
    /// </summary>
    private void RefreshFavoritesForBand()
    {
        string band = NormalizeFavoriteBand(FavoriteBandFilter);
        var selected = SelectedFavorite;
        var ordered = Favorites
            .Where(f => string.Equals(NormalizeFavoriteBand(f.Band, f.FrequencyHz), band, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f.Name ?? "", StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.FrequencyHz)
            .ToList();

        FavoritesForBand.Clear();
        foreach (var e in ordered)
            FavoritesForBand.Add(e);

        if (selected != null && FavoritesForBand.Contains(selected))
            SelectedFavorite = selected;
        else
            SelectedFavorite = null;
    }

    /// <summary>
    /// Sort master list by band, then name, then frequency (for stable file order).
    /// </summary>
    private void SortFavoritesMaster()
    {
        if (Favorites.Count <= 1) return;

        var ordered = Favorites
            .OrderBy(f => NormalizeFavoriteBand(f.Band, f.FrequencyHz), StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.Name ?? "", StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.FrequencyHz)
            .ToList();

        for (int i = 0; i < ordered.Count; i++)
        {
            int current = Favorites.IndexOf(ordered[i]);
            if (current != i && current >= 0)
                Favorites.Move(current, i);
        }
    }

    private void PersistFavorites()
    {
        SortFavoritesMaster();
        FavoritesStore.Save(Favorites);
        MonitorTextBoxText($" Favorites saved: {Favorites.Count} → {FavoritesStore.StorePath}");
    }

    /// <summary>
    /// Save current operating conditions under <see cref="FavoriteNameInput"/> for the
    /// <em>current radio band</em> (client-only). Name uniqueness is per-band.
    /// </summary>
    [RelayCommand]
    private void SaveFavorite()
    {
        string name = (FavoriteNameInput ?? "").Trim();
        if (string.IsNullOrEmpty(name) ||
            string.Equals(name, "NAME", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Enter a name for this favorite.", "Favorites",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (name.Length > 32)
            name = name.Substring(0, 32);

        // Always store under the radio's current band (not the filter alone)
        string band = NormalizeFavoriteBand(
            RadioState.CurrentBand,
            RadioState.ActiveVfo.FrequencyHz);

        var entry = new FavoriteEntry
        {
            Name = name,
            Band = band,
            FrequencyHz = RadioState.ActiveVfo.FrequencyHz,
            Mode = ActiveMode ?? FormatModeDisplay(RadioState.ActiveVfo.Mode),
            LowCutIndex = LowCutIndex,
            HighCutIndex = HighCutIndex,
            CwFilterIndex = CwFilterIndex,
            Vfo = UseVfoBLastUsedFile ? "B" : "A"
        };
        ApplyFavoriteLabels(entry);

        // Replace only same name on the same band (FT-8 on 20m ≠ FT-8 on 15m)
        var existing = Favorites.FirstOrDefault(f =>
            string.Equals(NormalizeFavoriteBand(f.Band, f.FrequencyHz), band, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            var answer = MessageBox.Show(
                $"A favorite named \"{name}\" already exists on {band}.\n\nUpdate it with the current operating conditions?",
                "Update Favorite?",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
            {
                MonitorTextBoxText($" Favorite update cancelled: [{band}] {name}");
                return;
            }

            int idx = Favorites.IndexOf(existing);
            Favorites[idx] = entry;
            MonitorTextBoxText($" Favorite updated: [{band}] {name}");
        }
        else
        {
            Favorites.Add(entry);
            MonitorTextBoxText($" Favorite added: [{band}] {name} @ {entry.FrequencyHz}");
        }

        // Show the band we just saved into
        FavoriteBandFilter = band;
        PersistFavorites();
        RefreshFavoritesForBand();
        SelectedFavorite = entry;
    }

    /// <summary>
    /// Apply the selected favorite to the radio UI (freq/mode/band/filters/VFO). Client-only apply.
    /// </summary>
    [RelayCommand]
    private void RecallFavorite()
    {
        if (SelectedFavorite == null)
        {
            MessageBox.Show("Select a favorite to recall.", "Favorites",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var fav = SelectedFavorite;
        bool wantB = string.Equals(fav.Vfo, "B", StringComparison.OrdinalIgnoreCase);
        bool isB = UseVfoBLastUsedFile;

        // Switch VFO if needed (sends CMD_SET_VFO then freq/mode via ApplyActiveVfoToRadioAsync)
        if (wantB != isB)
            ToggleVfo();

        string band = NormalizeFavoriteBand(fav.Band, fav.FrequencyHz);

        bool prev = SuppressLastUsedSave;
        SuppressLastUsedSave = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(band) && band != "?")
                RadioState.CurrentBand = band;

            TuneToFrequency(fav.FrequencyHz);
            ActiveMode = fav.Mode;
            if (fav.LowCutIndex >= 0) LowCutIndex = fav.LowCutIndex;
            if (fav.HighCutIndex >= 0) HighCutIndex = fav.HighCutIndex;
            if (fav.CwFilterIndex >= 0) CwFilterIndex = fav.CwFilterIndex;
        }
        finally
        {
            SuppressLastUsedSave = prev;
        }

        // Persist as last-used for this VFO/band after apply
        SaveLastUsedForCurrentBand();
        FavoriteNameInput = fav.Name;
        FavoriteBandFilter = band;
        MonitorTextBoxText(
            $" Favorite recalled: [{band}] {fav.Name} VFO{fav.Vfo} {fav.FrequencyHz} {fav.Mode}");
    }

    [RelayCommand]
    private void DeleteFavorite()
    {
        if (SelectedFavorite == null)
        {
            MessageBox.Show("Select a favorite to delete.", "Favorites",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var fav = SelectedFavorite;
        string band = NormalizeFavoriteBand(fav.Band, fav.FrequencyHz);
        var result = MessageBox.Show(
            $"Delete favorite \"{fav.Name}\" on {band}?",
            "Favorites",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
            return;

        Favorites.Remove(fav);
        SelectedFavorite = null;
        PersistFavorites();
        RefreshFavoritesForBand();
        MonitorTextBoxText($" Favorite deleted: [{band}] {fav.Name}");
    }

    public IRelayCommand ToggleVfoCommand { get; }
    /// <summary>Click VFO A box to select (no separate VFO toggle button).</summary>
    public IRelayCommand SelectVfoACommand { get; }
    /// <summary>Click VFO B box to select.</summary>
    public IRelayCommand SelectVfoBCommand { get; }

    public IRelayCommand<long> TuneToFrequencyCommand { get; }

    // Rx/Tx tab commands
    public IRelayCommand ToggleQrpCommand { get; }
    public IRelayCommand ToggleAutoTuneCommand { get; }
    public IRelayCommand ToggleNbCommand { get; }
    /// <summary>NB threshold Low / Med / High (8x / 6x / 5x the band level).</summary>
    public IRelayCommand NbLowCommand { get; }
    public IRelayCommand NbMedCommand { get; }
    public IRelayCommand NbHighCommand { get; }
    /// <summary>NR level Low / Med / High (15 / 50 / 85); the NR button is on/off.</summary>
    public IRelayCommand NrLowCommand { get; }
    public IRelayCommand NrMedCommand { get; }
    public IRelayCommand NrHighCommand { get; }
    public IRelayCommand ToggleNrCommand { get; }
    public IRelayCommand ToggleAnCommand { get; }
    public IRelayCommand ToggleFullPowerCommand { get; }

    /// <summary>Cycle Audio button: Digital ↔ Phones only (Remote is the checkbox).</summary>
    [RelayCommand]
    private void ToggleAudioDigital()
    {
        IsDigitalAudio = !IsDigitalAudio;
    }

    [RelayCommand]
    private void SelectPhonesAudio()
    {
        if (NoLocalOperatorAudio)
        {
            MonitorTextBoxText(" Phones not available: the radio's Pi has no local audio");
            return;
        }
        if (RemoteAudio)
            RemoteAudio = false;
        if (IsDigitalAudio)
            IsDigitalAudio = false;
    }

    [RelayCommand]
    private void SelectDigitalAudio()
    {
        if (RemoteAudio)
            RemoteAudio = false;
        if (!IsDigitalAudio)
            IsDigitalAudio = true;
    }

    [RelayCommand]
    /// <summary>Remote is one of the Phones / Digital / Remote choices (2026-11-29, Ron): pressing it
    /// while Remote is on keeps Remote and brings the Remote window up (reopens it if needed).
    /// Leave Remote with Phones, Digital or the window's X.</summary>
    private void ToggleRemoteAudio()
    {
        if (RemoteAudio)
        {
            ShowRemoteAfWindow();
            return;
        }
        if (!IsRemoteAudioAllowed)
            return;
        RemoteAudio = true;
    }

    [RelayCommand(CanExecute = nameof(CanToggleTune))]
    private void ToggleTune() => TuneMode = !TuneMode;

    // ── AUTO TUN (Ron 2026-11-28, from the original MSCC) ───────────────────────────────
    // Right-click on TUN switches TUN <-> AUTO TUN (saved as AUTO_TUNE in the ini). With AUTO TUN,
    // a band change from a band button, the Remote CAT port or CAT on the server starts TUNE for
    // 10 s by itself. Only on the MAIN tab, connected, inside an amateur band, not transmitting,
    // no SWR fault. Tuning across a band edge (wheel, knob, spectrum click) does not start it.

    public const int AutoTuneSeconds = 10;
    [ObservableProperty] private bool _autoTuneOnBandChange;
    [ObservableProperty] private string _tuneButtonText = "TUN";
    /// <summary>Set by the window: the MAIN tab is the one showing.</summary>
    public bool MainTabSelected { get; set; } = true;

    private DispatcherTimer? _autoTuneDelayTimer;
    private DispatcherTimer? _autoTuneTimer;
    private int _autoTuneLeft;
    private bool _autoTuneRunning;
    private string _autoTuneReason = "";

    partial void OnAutoTuneOnBandChangeChanged(bool value)
    {
        if (!value) EndAutoTune("AUTO TUN off");
        UpdateTuneButtonText();
        SpectrumWaterfallSettings.AutoTuneOnBandChange = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" AUTO TUN {(value ? "on" : "off")}");
    }

    public void ToggleAutoTuneMode() => AutoTuneOnBandChange = !AutoTuneOnBandChange;

    private void UpdateTuneButtonText()
    {
        TuneButtonText = _autoTuneRunning ? $"AUTO {_autoTuneLeft}" : AutoTuneOnBandChange ? "AUTO TUN" : "TUN";
    }

    /// <summary>A band change happened (band button, Remote CAT, server CAT). Starts AUTO TUN if allowed.</summary>
    public void RequestAutoTune(string reason)
    {
        if (!AutoTuneOnBandChange) return;
        // A new band while the auto tune runs: stop it, then tune again on the new band.
        if (_autoTuneRunning) EndAutoTune("band changed again");
        _autoTuneReason = reason;
        // Let the new band's frequency, mode and filters reach the server first.
        _autoTuneDelayTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _autoTuneDelayTimer.Stop();
        _autoTuneDelayTimer.Tick -= OnAutoTuneDelay;
        _autoTuneDelayTimer.Tick += OnAutoTuneDelay;
        _autoTuneDelayTimer.Start();
    }

    private void OnAutoTuneDelay(object? sender, EventArgs e)
    {
        _autoTuneDelayTimer?.Stop();
        string? why = AutoTuneBlockedReason();
        if (why != null)
        {
            MonitorTextBoxText($" AUTO TUN ({_autoTuneReason}) not started: {why}");
            return;
        }
        _autoTuneRunning = true;
        _autoTuneLeft = AutoTuneSeconds;
        UpdateTuneButtonText();
        MonitorTextBoxText($" AUTO TUN ({_autoTuneReason}): TUNE for {AutoTuneSeconds} s on {RadioState.ActiveVfo.FrequencyHz} Hz");
        TuneMode = true;
        _autoTuneTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _autoTuneTimer.Stop();
        _autoTuneTimer.Tick -= OnAutoTuneTick;
        _autoTuneTimer.Tick += OnAutoTuneTick;
        _autoTuneTimer.Start();
    }

    private void OnAutoTuneTick(object? sender, EventArgs e)
    {
        if (!_autoTuneRunning) { _autoTuneTimer?.Stop(); return; }
        _autoTuneLeft--;
        if (_autoTuneLeft <= 0)
        {
            EndAutoTune("10 s done");
            return;
        }
        UpdateTuneButtonText();
    }

    /// <summary>Ends a running auto tune (time up, TUN / PTT pressed, SWR fault, tab, disconnect).</summary>
    private void EndAutoTune(string why)
    {
        _autoTuneDelayTimer?.Stop();
        if (!_autoTuneRunning) return;
        _autoTuneRunning = false;
        _autoTuneTimer?.Stop();
        if (TuneMode) TuneMode = false;
        UpdateTuneButtonText();
        MonitorTextBoxText($" AUTO TUN ended: {why}");
    }

    private string? AutoTuneBlockedReason()
    {
        if (!IsRadioRunning) return "not connected";
        if (!MainTabSelected) return "MAIN tab not showing";
        if (CalOrIqTabOpen) return "cal / IQ tab open";
        if (TuneMode || PttOn) return "already transmitting";
        if (TxSetByServer || !CanUserControlTransmit) return "server holds transmit";
        if (_swrTxInhibited || SwrFault) return "SWR fault not reset";
        long f = RadioState.ActiveVfo.FrequencyHz;
        string band = GetBandNameForFrequency(f);
        if (f <= 0 || string.IsNullOrEmpty(band) || band == "?" || band == "gen") return "not inside an amateur band";
        return null;
    }

    private bool CanToggleTune() => !TxSetByServer;

    /// <summary>
    /// Always "can execute" so the button is never greyed (a disabled button cannot show red while
    /// WSJT-X / CAT transmits). The lock while the server holds TX: the button is not hit-testable
    /// (XAML, CanUserControlTransmit) and this refuses (cmd-121 port, 2026-11-30).
    /// </summary>
    [RelayCommand]
    private void TogglePtt()
    {
        if (TxSetByServer)
        {
            MonitorTextBoxText(" PTT click ignored: WSJT-X / CAT holds transmit");
            return;
        }
        PttOn = !PttOn;
    }

    [RelayCommand] private void CycleAgc() => AgcLevel = (AgcLevel + 1) % 3;

    [RelayCommand] private void ToggleAmp() => AmpOn = !AmpOn;

    [RelayCommand] private void ToggleCompression() => CompressionOn = !CompressionOn;

    [RelayCommand] private void ToggleMonitor() => MonitorOn = !MonitorOn;

    /// <summary>Cycle TX bandwidth presets (2.4 / 2.7 / 3.0 / 5.5 kHz) — same index as RX/TX list.</summary>
    [RelayCommand]
    private void CycleTxBandwidth()
    {
        if (TxOptions.Count == 0) return;
        TxBandwidthIndex = (TxBandwidthIndex + 1) % TxOptions.Count;
    }

    /// <summary>Cycle CW pitch presets (400/600/800/1000 Hz) — same index as CW tab list.</summary>
    [RelayCommand]
    private void CycleCwPitch()
    {
        if (CwPitchOptions.Count == 0) return;
        CwPitchIndex = (CwPitchIndex + 1) % CwPitchOptions.Count;
    }

    // ----- RX IQ tab: BAND/FREQ wired like original Set_IQ_RX_Band / Display_IQ_freq -----

    /// <summary>Amateur band meters from "40m" / "630m" / "2200m". Null if GEN or unknown.</summary>
    private static int? TryParseAmateurBandMeters(string? band)
    {
        if (string.IsNullOrWhiteSpace(band)) return null;
        string b = band.Trim().ToLowerInvariant();
        if (b is "gen" or "user" or "?") return null;
        if (b.EndsWith("m", StringComparison.Ordinal))
            b = b[..^1];
        if (!int.TryParse(b, out int meters)) return null;
        return meters is 2200 or 630 or 160 or 80 or 60 or 40 or 30 or 20 or 17 or 15 or 12 or 10
            ? meters
            : null;
    }

    /// <summary>Original Display_IQ_freq: MHz.KKK.HHH</summary>
    private static string FormatIqFreqDisplay(long freqHz)
    {
        if (freqHz <= 0) return "—.—.—";
        long mhz = freqHz / 1_000_000;
        long khz = (freqHz - mhz * 1_000_000) / 1000;
        long hz = freqHz - mhz * 1_000_000 - khz * 1000;
        return $"{mhz}.{khz:000}.{hz:000}";
    }

    private long ComputeRxIqTuneFreqHz()
    {
        long f = _rxIqBaseFreqHz;
        if (RxIqUp24k) f += 24_000; // IQ_RX_Up_24K_freq
        f += RxIqFreqOffsetHz;
        return f;
    }

    private void RefreshRxIqFreqDisplay()
    {
        RxIqFreqDisplay = FormatIqFreqDisplay(ComputeRxIqTuneFreqHz());
    }

    private void ApplyRxIqTuneFrequency()
    {
        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        long total = ComputeRxIqTuneFreqHz();
        if (total <= 0) return;
        RefreshRxIqFreqDisplay();
        RadioState.ActiveVfo.FrequencyHz = total;
        _ = _radioService.SetFrequencyAsync(total);
        MonitorTextBoxText($" RX IQ LO freq → {total} (base={_rxIqBaseFreqHz} +24k={RxIqUp24k} fine={RxIqFreqOffsetHz})");
    }

    partial void OnRxIqUp24kChanged(bool value)
    {
        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        ApplyRxIqTuneFrequency();
        RxIqStatus = value
            ? "UP 24 kHz ON — LO shifted +24 000 Hz."
            : "UP 24 kHz OFF.";
    }

    partial void OnRxIqFreqOffsetHzChanged(int value)
    {
        int clamped = Math.Clamp(value, -1000, 2009);
        if (clamped != value)
        {
            _rxIqFreqOffsetHz = clamped;
            OnPropertyChanged(nameof(RxIqFreqOffsetHz));
        }
        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        ApplyRxIqTuneFrequency();
    }

    partial void OnRxIqOffsetChanged(int value)
    {
        if (_suppressRxIqOffset) return;
        if (!RxIqSessionActive) return;
        int v = Math.Clamp(value, -200, 200);
        if (v != value)
        {
            _suppressRxIqOffset = true;
            try { RxIqOffset = v; }
            finally { _suppressRxIqOffset = false; }
            return;
        }
        // Original LefthScrollBar1_Scroll when IQ_RX_MODE_ACTIVE: CMD_SET_IQ_OFFSET 0x52
        _ = _radioService.SetIqOffsetAsync(v);
        MonitorTextBoxText($" RX IQ offset → {v} (0x52)");
    }

    /// <summary>FREQ CAL tab: CW, 200 Hz filter, 600 Hz pitch. Last-used mode is left alone.</summary>
    public async void EnterFreqCalTab()
    {
        _freqCalWanted = true;
        int seq = ++_freqCalEnterSeq;

        // 11.1.1: the tab handler may leave TX IQ / QRP CAL / AMP CAL after this call. Let it run,
        // then wait for that tab's restore (mode, VFO, filters) before switching to CW.
        await Task.Yield();
        if (!_calTabRestoreTask.IsCompleted)
        {
            MonitorTextBoxText(" Freq Cal ENTER: waiting for the previous cal tab to restore");
            try { await _calTabRestoreTask; }
            catch { /* restore logs its own errors */ }
        }
        if (!_freqCalWanted || seq != _freqCalEnterSeq)
        {
            MonitorTextBoxText(" Freq Cal ENTER: tab left before entry finished");
            return;
        }

        if (_freqCalEntryHeld)
        {
            MonitorTextBoxText(" Freq Cal ENTER: session already open");
            return;
        }

        var mode = RadioState.ActiveVfo.Mode;
        _freqCalSavedMode = mode;
        _freqCalSavedFilter = CwFilterIndex;
        _freqCalSavedPitch = CwPitchIndex;
        _freqCalSavedZoom = SpectrumZoom;
        _freqCalEntryHeld = true;
        SpectrumZoom = 4.0;     // 11.1.2: cal signal easy to see; left-panel slider still works

        bool prevSave = SuppressLastUsedSave;
        bool prevPersonality = _suppressPersonalityRemember;
        SuppressLastUsedSave = true;
        _suppressPersonalityRemember = true;
        try
        {
            if (mode != RadioMode.CW)
                ActiveMode = "CW";
            CwFilterIndex = 2;
            CwPitchIndex = 1;
        }
        finally
        {
            SuppressLastUsedSave = prevSave;
            _suppressPersonalityRemember = prevPersonality;
        }

        string shown = mode == RadioMode.None ? "none" : FormatModeDisplay(mode);
        MonitorTextBoxText($" Freq Cal ENTER: mode {shown} → CW, filter/pitch saved");
    }

    /// <summary>Leave FREQ CAL: restore the mode, CW filter, and pitch from entry.</summary>
    public void LeaveFreqCalTab()
    {
        _freqCalWanted = false;
        if (!_freqCalEntryHeld) return;

        var mode = _freqCalSavedMode;
        int filter = _freqCalSavedFilter;
        int pitch = _freqCalSavedPitch;
        _freqCalEntryHeld = false;
        SpectrumZoom = _freqCalSavedZoom;   // 11.1.2: main-screen zoom back

        bool prevSave = SuppressLastUsedSave;
        bool prevPersonality = _suppressPersonalityRemember;
        SuppressLastUsedSave = true;
        _suppressPersonalityRemember = true;
        try
        {
            // Restore while still in CW so the CW profile keeps the filter from before the tab,
            // not the 200 Hz filter this tab forced.
            CwFilterIndex = filter;
            CwPitchIndex = pitch;

            if (mode == RadioMode.None)
            {
                RadioState.ActiveVfo.Mode = RadioMode.None;
                OnPropertyChanged(nameof(ActiveMode));
            }
            else if (RadioState.ActiveVfo.Mode != mode)
                ActiveMode = FormatModeDisplay(mode);
        }
        finally
        {
            SuppressLastUsedSave = prevSave;
            _suppressPersonalityRemember = prevPersonality;
        }

        string shown = mode == RadioMode.None ? "none" : FormatModeDisplay(mode);
        MonitorTextBoxText($" Freq Cal LEAVE: restored mode {shown}, filter {filter}, pitch {pitch}");
    }

    /// <summary>Enter RX IQ tab (spectrum already in XAML; status hint only).</summary>
    public void EnterRxIqTab()
    {
        if (_rxIqTabActive) return;
        _rxIqTabActive = true;
        if (!RxIqSessionActive)
        {
            RxIqStatus =
                "Select an amateur band on MAIN, then START. BAND/FREQ use last-used for that band.";
        }
        MonitorTextBoxText(" RX IQ ENTER tab");
    }

    /// <summary>Leave RX IQ tab: end active session if any.</summary>
    public void LeaveRxIqTab()
    {
        if (!_rxIqTabActive) return;
        _rxIqTabActive = false;
        LeaveRxIqSession("leave tab");
        MonitorTextBoxText(" RX IQ LEAVE tab");
    }

    /// <summary>Leave RX IQ session (tab leave or START off). Clears active flag; LO left as last tuned.</summary>
    public void LeaveRxIqSession(string reason = "leave")
    {
        if (!RxIqSessionActive && !RxIqCommitting)
        {
            MonitorTextBoxText($" RX IQ LEAVE ({reason}): already idle");
            return;
        }
        RxIqCommitting = false;
        RxIqSessionActive = false;
        _suppressRxIqOffset = true;
        _suppressRxIqFreqTune = true;
        try
        {
            RxIqOffset = 0;
            // Keep band/freq display labels for context; zero I/Q offset UI like original leave.
        }
        finally
        {
            _suppressRxIqOffset = false;
            _suppressRxIqFreqTune = false;
        }
        // 0x58 band 0 = no band: recv forgets the RX I/Q band, so later I/Q changes are ignored
        // until the next START (Ron 2026-11-14).
        _ = _radioService.SetIqBandAsync(0);
        RxIqStatus = $"Session ended ({reason}). Press START to re-enter.";
        MonitorTextBoxText($" RX IQ LEAVE ({reason})");
    }

    [RelayCommand]
    private void StartRxIq()
    {
        // Toggle off
        if (RxIqSessionActive)
        {
            LeaveRxIqSession("START off");
            return;
        }

        // Original: band from current main band; GEN invalid
        string bandKey = NormalizeFavoriteBand(RadioState.CurrentBand, RadioState.ActiveVfo.FrequencyHz);
        int? meters = TryParseAmateurBandMeters(bandKey);
        if (meters is null)
        {
            MessageBox.Show(
                "INVALID BAND (GENERAL).\r\nRETURN TO THE MAIN TAB AND SELECT AN AMATEUR BAND.",
                "MSCC",
                MessageBoxButton.OK,
                MessageBoxImage.Asterisk);
            MonitorTextBoxText($" RX IQ START blocked: band={bandKey}");
            return;
        }

        // Original Set_IQ_RX_Band: last-used freq for that band (active VFO's last-used file)
        var (lastFreq, _, _, _, _) = SpectrumWaterfallSettings.LoadLastUsedForBand(bandKey, UseVfoBLastUsedFile);
        long baseFreq = lastFreq;
        if (baseFreq <= 0)
        {
            string activeBand = NormalizeFavoriteBand(null, RadioState.ActiveVfo.FrequencyHz);
            if (string.Equals(activeBand, bandKey, StringComparison.OrdinalIgnoreCase))
                baseFreq = RadioState.ActiveVfo.FrequencyHz;
            else
                baseFreq = GetAmpCalFrequencyHz(meters.Value);
        }
        if (baseFreq <= 0)
        {
            MessageBox.Show("No frequency available for this band.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _rxIqBandMeters = meters.Value;
        _rxIqBaseFreqHz = baseFreq;

        _suppressRxIqFreqTune = true;
        _suppressRxIqOffset = true;
        try
        {
            RxIqBandLabel = meters.Value + "m";
            RxIqFreqOffsetHz = 0;
            RxIqUp24k = false;
            RxIqOffset = 0;
            RefreshRxIqFreqDisplay();
        }
        finally
        {
            _suppressRxIqFreqTune = false;
            _suppressRxIqOffset = false;
        }

        // 0x55 RX_IQBD FIRST, then 0x58 band (Ron 2026-11-11). ms-sdr iq.c routes 0x58 by the last
        // 0x55: band first after a TX I/Q session took the TX path (retune to the TX cal freq,
        // trans in TUNE). Same order as TX I/Q START.
        _ = _radioService.SetIqCalibrationRxTxAsync(txIq: false); // RX_IQBD
        _ = _radioService.SetIqBandAsync(meters.Value);
        _ = _radioService.SetFrequencyAsync(_rxIqBaseFreqHz);
        RadioState.ActiveVfo.FrequencyHz = _rxIqBaseFreqHz;

        RxIqSessionActive = true;
        RxIqStatus = $"ACTIVE — {RxIqBandLabel} {RxIqFreqDisplay}. Adjust I/Q OFFSET (spectrum), then SAVE.";
        MonitorTextBoxText(
            $" RX IQ START: band={meters.Value}m base={_rxIqBaseFreqHz} → 0x55 RX + 0x58 + SET_MAIN_FREQ");
    }

    [RelayCommand]
    private void ZeroRxIqOffset()
    {
        if (!RxIqSessionActive)
        {
            MessageBox.Show("Start an RX I/Q session first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }
        // Original LeftResetbutton2: offset 0, 0x52, then COMMIT 0x57
        _suppressRxIqOffset = true;
        try { RxIqOffset = 0; }
        finally { _suppressRxIqOffset = false; }
        _ = _radioService.SetIqOffsetAsync(0);
        _ = _radioService.CommitIqAsync();
        RxIqCommitting = true;
        RxIqStatus = "Offset ZERO + COMMIT sent (0x52, 0x57)…";
        MonitorTextBoxText(" RX IQ ZERO offset + COMMIT (0x52, 0x57)");
    }

    [RelayCommand]
    private void ResetRxIqFreq()
    {
        // Original Reset_Freq_button3: fine offset 0, retune base [+24k]
        _suppressRxIqFreqTune = true;
        try
        {
            RxIqFreqOffsetHz = 0;
        }
        finally
        {
            _suppressRxIqFreqTune = false;
        }
        if (RxIqSessionActive)
        {
            ApplyRxIqTuneFrequency();
            RxIqStatus = $"LO fine cleared — freq {RxIqFreqDisplay}.";
        }
        else
        {
            RefreshRxIqFreqDisplay();
            RxIqStatus = "LO fine offset cleared.";
        }
        MonitorTextBoxText(" RX IQ RESET FREQ");
    }

    [RelayCommand]
    private void ApplyRxIq()
    {
        if (!RxIqSessionActive)
        {
            MessageBox.Show("Start an RX I/Q session first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }
        var ret = MessageBox.Show(
            "SAVE THE CURRENT I/Q VALUE?",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);
        if (ret != MessageBoxResult.Yes)
        {
            MonitorTextBoxText(" RX IQ SAVE cancelled");
            RxIqStatus = "SAVE cancelled - value NOT saved. Press SAVE and choose Yes to save.";
            return;
        }
        // Original IQ_Commit when RX active: CMD_SET_COMMIT_IQ 0x57, wait 0x56
        RxIqCommitting = true;
        RxIqStatus = "SAVING… (0x57)";
        _ = _radioService.CommitIqAsync();
        MonitorTextBoxText($" RX IQ APPLY (0x57) band={_rxIqBandMeters} offset={RxIqOffset}");
    }

    [RelayCommand]
    private void ResetAllRxIq()
    {
        if (!RxIqSessionActive)
        {
            MessageBox.Show("Start an RX I/Q session first.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            return;
        }
        // Original IQ_Reset_All_button2_Click
        var ret = MessageBox.Show(
            "THIS APPLIES I/Q SLIDER BAR VALUE TO ALL BANDS.\r\nARE YOU SURE YOU WANT TO CONTINUE?",
            "MSCC",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (ret != MessageBoxResult.Yes)
        {
            MessageBox.Show("IQ VALUES NOT SET.", "MSCC",
                MessageBoxButton.OK, MessageBoxImage.Asterisk);
            MonitorTextBoxText(" RX IQ RESET ALL cancelled");
            RxIqStatus = "APPLY ALL cancelled - nothing changed.";
            return;
        }
        // Ensure current offset is on radio, then 0x55 RX + 0x8D
        _ = _radioService.SetIqOffsetAsync(RxIqOffset);
        _ = _radioService.ResetAllIqBandsAsync(rxIq: true);
        RxIqStatus = "APPLY ALL sent — all bands set to current I/Q offset (0x8D).";
        MonitorTextBoxText($" RX IQ RESET ALL (0x55 RX + 0x8D) offset={RxIqOffset}");
        MessageBox.Show("ALL BANDS HAVE BEEN SET TO I/Q SLIDER BAR VALUE.", "MSCC",
            MessageBoxButton.OK, MessageBoxImage.Asterisk);
    }

    [RelayCommand]
    private void ShowSpecWaterfall()
    {
        // Toggle (Ron 2026-11-30): open -> second press closes it (Closed turns the light bar off
        // and keeps the window position). Single instance only.
        if (_specWaterfallWindow != null)
        {
            MonitorTextBoxText(" S/W button pressed - closing Spectrum/Waterfall controls");
            _specWaterfallWindow.Close();
            return;
        }

        var window = new PanadapterControlsWindow();
        window.Owner = Application.Current.MainWindow;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_specWaterfallWindow, window))
                _specWaterfallWindow = null;
            SpecWfVisible = false;
            MonitorTextBoxText(" S/W Spectrum/Waterfall controls window closed");
        };
        _specWaterfallWindow = window;
        window.Show();
        SpecWfVisible = true;
        MonitorTextBoxText(" S/W button pressed - opened Spectrum/Waterfall controls window");
    }

    /// <summary>Open or activate the debug log popup (RESET LOGS + Pause + list).</summary>
    [RelayCommand]
    private void ShowDebugLog()
    {
        if (_debugLogWindow != null)
        {
            if (_debugLogWindow.WindowState == WindowState.Minimized)
                _debugLogWindow.WindowState = WindowState.Normal;
            _debugLogWindow.Activate();
            _debugLogWindow.Focus();
            DebugLogVisible = true;
            MonitorTextBoxText(" LOG button pressed - debug log already open (activated)");
            return;
        }

        var window = new DebugLogWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = this
        };
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_debugLogWindow, window))
                _debugLogWindow = null;
            DebugLogVisible = false;
            MonitorTextBoxText(" Debug log window closed");
        };
        _debugLogWindow = window;
        window.Show();
        DebugLogVisible = true;
        MonitorTextBoxText(" LOG button pressed - opened debug log window");
    }

    // Cycle commands for main tab filter/step buttons (decrement to match original)
    [RelayCommand] private void CycleLowCut() => LowCutIndex = (LowCutIndex - 1 + 5) % 5;
    [RelayCommand]
    private void CycleHighCut()
    {
        var mode = RadioState.ActiveVfo.Mode;
        int cur = NormalizeHighCut(HighCutIndex, mode);
        int n = HighCutCount(mode);
        HighCutIndex = (cur - 1 + n) % n;
    }
    [RelayCommand] private void CycleCwFilter() => CwFilterIndex = (CwFilterIndex - 1 + 3) % 3;
    [RelayCommand] private void CycleStep() => StepIndex = (StepIndex - 1 + 6) % 6;

    // CW tab inc/dec for speed and hold (numeric like original)
    [RelayCommand] private void IncCwSpeed() => CwSpeed = Math.Clamp(CwSpeed + 1, 5, 60);
    [RelayCommand] private void DecCwSpeed() => CwSpeed = Math.Clamp(CwSpeed - 1, 5, 60);

    /// <summary>Farnsworth text WPM: Off→5→…→60.</summary>
    [RelayCommand]
    private void IncCwMemTextWpm()
    {
        if (CwMemTextWpm <= 0)
            CwMemTextWpm = 5;
        else
            CwMemTextWpm = Math.Clamp(CwMemTextWpm + 1, 5, 60);
    }

    /// <summary>Farnsworth text WPM: …→5→Off.</summary>
    [RelayCommand]
    private void DecCwMemTextWpm()
    {
        if (CwMemTextWpm <= 0)
            CwMemTextWpm = 0;
        else if (CwMemTextWpm <= 5)
            CwMemTextWpm = 0;
        else
            CwMemTextWpm = Math.Clamp(CwMemTextWpm - 1, 5, 60);
    }
    // CwHold is the radio's value in 10 ms units (one byte, 0-255; pill floor 50 ms).
    // The CW tab shows CwHoldMs = real milliseconds; +/- step 50 ms (Ron 2026-11-26).
    // +/- land on whole 50 ms steps (5 units) even from an odd value such as AUTO's 660 ms
    [RelayCommand] private void IncCwHold() { if (!CwHoldAuto) CwHold = Math.Clamp((CwHold / 5 + 1) * 5, 5, 255); }
    [RelayCommand] private void DecCwHold() { if (!CwHoldAuto) CwHold = Math.Clamp(((CwHold + 4) / 5 - 1) * 5, 5, 255); }
    public int CwHoldMs => CwHold * 10;

    // Mode push button (legacy cycle): LSB → USB → DIG-U → CW → AM → LSB…
    // Setting ActiveMode triggers profile swap, VFO update, filter recompute, service send, logging.
    [RelayCommand]
    private void CycleMode()
    {
        var modes = new[] { "LSB", "USB", "DIG-U", "CW", "AM", "FM" };
        string current = ActiveMode ?? "LSB";
        int idx = Array.FindIndex(modes, m => string.Equals(m, current, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) idx = 0;
        else idx = (idx + 1) % modes.Length;
        ActiveMode = modes[idx];
    }

    /// <summary>
    /// Direct mode select from operate-panel buttons (LSB/USB/DIG-U/CW/AM/FM).
    /// </summary>
    [RelayCommand]
    private void SelectMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
            return;
        ActiveMode = mode.Trim();
    }

    [RelayCommand]
    private void ResetDebugLogs()
    {
        DebugLog.Clear();
        DebugLogText = string.Empty;
        DebugMonitor.ResetLogFile();
        LastServerMessage = "Debug logs reset.";
    }

    /// <summary>
    /// Tune active VFO. When <paramref name="fromSpectrumClick"/> and AUTO SNAP is on (and not CW),
    /// snap frequency like original Set_Spectrum_Frequency (1 kHz / 500 Hz / 100 Hz).
    /// </summary>
    public void TuneToFrequency(long frequencyHz, bool fromSpectrumClick = false)
    {
        long freq = frequencyHz;
        if (fromSpectrumClick &&
            SpectrumWaterfallSettings.SpectrumAutoSnap &&
            RadioState.ActiveVfo.Mode != RadioMode.CW)
        {
            long snapped = SpectrumWaterfallSettings.ApplyAutoSnap(freq);
            if (snapped != freq)
            {
                MonitorTextBoxText(
                    $" AUTO SNAP: {freq} → {snapped} (step={SpectrumWaterfallSettings.GetAutoSnapStepHz()} Hz)");
                freq = snapped;
            }
        }

        RadioState.ActiveVfo.FrequencyHz = freq;
        SyncBandHighlightFromFrequency(freq);
        if (IsRadioRunning && freq > 0)
            SpectrumWaterfallSettings.RememberLastPersonalityFreq(freq, ActiveMode);
        MonitorTextBoxText($" TuneToFrequency: {freq}");
        _ = _radioService.SetFrequencyAsync(freq);
        if (IsFmMode && !FmSimplex && RadioState.ActiveVfo == RadioState.VfoA)
            _ = ApplyFmOffsetPolicyAsync();
        SaveLastUsedForCurrentBand();
    }

    /// <summary>
    /// Changes frequency for a specific VFO (A or B). Sends to service only if it's the active VFO.
    /// Supports mouse wheel tuning on the VFO boxes.
    /// </summary>
    public void SetVfoFrequency(VfoState vfo, long frequencyHz)
    {
        vfo.FrequencyHz = frequencyHz;
        MonitorTextBoxText($" SetVfoFrequency: vfo={(vfo == RadioState.VfoA ? "A" : "B")} freq={frequencyHz} (active={(vfo == RadioState.ActiveVfo)})");
        if (vfo == RadioState.ActiveVfo)
        {
            _ = _radioService.SetFrequencyAsync(frequencyHz);
            SaveLastUsedForCurrentBand();
        }
        /* FM offset: keep VFO-B = A−100 kHz whenever A is tuned (digit wheel uses this path). */
        if (IsFmMode && !FmSimplex && vfo == RadioState.VfoA)
            _ = ApplyFmOffsetPolicyAsync();
    }

    /// <summary>
    /// Returns the frequency increment in Hz for the current Step setting.
    /// Used for global mouse wheel tuning (when not hovering a control) on the Main tab only.
    /// </summary>
    public long GetCurrentStepHz()
    {
        int i = Math.Clamp(StepIndex, 0, 5);
        return StepHzValues[i];
    }

    /// <summary>
    /// Entry point for debug logging. Matches the original MonitorTextBoxText procedure:
    /// prefixes with incrementing line count, writes to persistent log file (always),
    /// and (if not suspended) appends to the in-memory DebugLog for UI display.
    /// Safe to call from any thread.
    /// </summary>
    public void MonitorTextBoxText(string text)
    {
        DebugMonitor.MonitorTextBoxText(text);
    }

    private void OnDebugLogMessage(string message)
    {
        // UI thread affinity for collection updates
        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.BeginInvoke(() =>
            {
                if (!MonitorSuspend)
                {
                    DebugLog.Add(message);
                    // Trim to keep memory reasonable (original keeps in textbox until restart)
                    while (DebugLog.Count > 1000)
                        DebugLog.RemoveAt(0);

                    DebugLogText = string.Join(Environment.NewLine, DebugLog);
                }
            });
        }
        else
        {
            // Fallback (e.g. during shutdown)
            if (!MonitorSuspend)
            {
                DebugLog.Add(message);
                DebugLogText = string.Join(Environment.NewLine, DebugLog);
            }
        }
    }

    private void ToggleVfo() =>
        SelectVfo(useVfoB: RadioState.ActiveVfo == RadioState.VfoA);

    /// <summary>
    /// Activate VFO A or B (same path as the old VFO toggle). No-op if already active.
    /// Used by click-on-VFO-box and any remaining ToggleVfo callers.
    /// </summary>
    private void SelectVfo(bool useVfoB)
    {
        bool already = useVfoB
            ? RadioState.ActiveVfo == RadioState.VfoB
            : RadioState.ActiveVfo == RadioState.VfoA;
        if (already)
            return;

        // Split receives on VFO A: selecting VFO B turns a user split off first (Avalonia cmd-099).
        if (useVfoB && SplitOn)
            EndUserSplitNow("VFO B selected");

        // Remember the band for the VFO we are leaving (band buttons share one CurrentBand).
        StoreBandForActiveVfo(RadioState.CurrentBand);

        string leaving = UseVfoBLastUsedFile ? "B" : "A";
        if (leaving == "B")
            SaveCurrentVfoBRecord();
        RadioState.ToggleActiveVfo();
        // ActiveVfo PropertyChanged → ApplyActiveVfoToRadioAsync:
        //   1) CMD_SET_VFO 0xF2 (0=A / 1=B)  2) frequency  3) mode

        // Restore this VFO's last band so the band bar highlight matches (e.g. A@20m, B@10m).
        string restore = UseVfoBLastUsedFile ? _bandForVfoB : _bandForVfoA;
        if (string.IsNullOrWhiteSpace(restore) || restore == "?")
            restore = GetBandNameForFrequency(RadioState.ActiveVfo.FrequencyHz);

        if (!string.IsNullOrWhiteSpace(restore) && restore != "?")
        {
            if (!string.Equals(RadioState.CurrentBand, restore, StringComparison.OrdinalIgnoreCase))
                RadioState.CurrentBand = restore;
            else
                StoreBandForActiveVfo(restore);
        }

        OnPropertyChanged(nameof(ActiveMode));
        NotifyMainOperatePower();
        MonitorTextBoxText(
            $" SelectVFO {leaving}->{(UseVfoBLastUsedFile ? "B" : "A")} band={RadioState.CurrentBand} f={RadioState.ActiveVfo.FrequencyHz}");
    }

    /// <summary>
    /// After ActiveVfo changes: tell ms-sdr which VFO is active (CMD_SET_VFO), then push freq/mode.
    /// Order is mandatory — VFO select must precede any frequency or other VFO-specific data.
    /// </summary>
    private async Task ApplyActiveVfoToRadioAsync()
    {
        try
        {
            byte vfo = RadioState.ActiveVfo == RadioState.VfoB ? Opcodes.VFO_B : Opcodes.VFO_A;
            await _radioService.SetActiveVfoAsync(vfo).ConfigureAwait(false);
            // Brief pause matches original Thread.Sleep(10) after CMD_SET_VFO before band/freq traffic.
            await Task.Delay(10).ConfigureAwait(false);
            await _radioService.SetFrequencyAsync(RadioState.ActiveVfo.FrequencyHz).ConfigureAwait(false);
            await _radioService.SetModeAsync(FormatModeDisplay(RadioState.ActiveVfo.Mode)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" ApplyActiveVfoToRadioAsync error: {ex.Message}");
        }
    }

    /// <summary>
    /// DIG-U overlay on USB RF. Per-band last-used MODE (if present) decides alone.
    /// LAST_HF/LF DIG-U is only used when band is unknown or that band's mode is empty.
    /// Already-DIG-U keeps the overlay on a USB echo.
    /// </summary>
    private bool ShouldKeepDigUOnUsbReport()
    {
        if (RadioState.ActiveVfo.Mode == RadioMode.DigU)
            return true;
        long freq = RadioState.ActiveVfo.FrequencyHz;
        string band = RadioState.CurrentBand;
        if (string.IsNullOrWhiteSpace(band) || band == "?")
            band = GetBandNameForFrequency(freq);
        bool bandKnown = !string.IsNullOrWhiteSpace(band) && band != "?";
        if (bandKnown)
        {
            var (_, m, _, _, _) = SpectrumWaterfallSettings.LoadLastUsedForBand(band, UseVfoBLastUsedFile);
            if (!string.IsNullOrWhiteSpace(m))
                return ParseMode(m) == RadioMode.DigU;
        }
        if (freq <= 0)
            return false;
        string personality = SpectrumWaterfallSettings.IsLfPersonalityFreq(freq)
            ? SpectrumWaterfallSettings.LastLfMode
            : SpectrumWaterfallSettings.LastHfMode;
        return !string.IsNullOrWhiteSpace(personality) && ParseMode(personality) == RadioMode.DigU;
    }

    /// <summary>Apply DIG-U overlay without sending USB to the radio or writing last-used.</summary>
    private void ApplyDigUOverlay(string reason)
    {
        if (RadioState.ActiveVfo.Mode != RadioMode.DigU)
        {
            var old = RadioState.ActiveVfo.Mode;
            RadioState.ActiveVfo.Mode = RadioMode.DigU;
            ApplyDigUAudioPolicy(old, RadioMode.DigU);
        }
        OnPropertyChanged(nameof(ActiveMode));
        NotifyMainOperatePower();
        MonitorTextBoxText($" DIG-U overlay restore ({reason})");
    }

    /// <summary>
    /// After FrequencyReported (band gold synced). Restore DIG-U from per-band last-used
    /// (LAST_HF/LF only if band mode empty). Does not LoadLastUsed (no outgoing tune).
    /// </summary>
    private void TryRestoreDigUAfterFreqKnown()
    {
        var mode = RadioState.ActiveVfo.Mode;
        if (mode != RadioMode.USB && mode != RadioMode.None)
        {
            _deferUsbModeReport = false;
            return;
        }
        if (ShouldKeepDigUOnUsbReport())
        {
            _deferUsbModeReport = false;
            ApplyDigUOverlay("FrequencyReported");
            return;
        }
        if (_deferUsbModeReport && mode == RadioMode.None)
        {
            _deferUsbModeReport = false;
            RadioState.ActiveVfo.Mode = RadioMode.USB;
            OnPropertyChanged(nameof(ActiveMode));
            NotifyMainOperatePower();
            MonitorTextBoxText(" ModeReported USB: applied after freq known");
        }
        else
            _deferUsbModeReport = false;
    }

    private static RadioMode ParseMode(string mode)
    {
        // Accept canonical names, single char, or numeric strings (defensive for wire reports)
        string u = (mode ?? "").Trim().ToUpperInvariant().Replace('_', '-');
        return u switch
        {
            "USB" or "U" or "2" => RadioMode.USB,
            "LSB" or "L" or "1" => RadioMode.LSB,
            "AM" or "A" or "0" => RadioMode.AM,
            "CW" or "C" or "3" => RadioMode.CW,
            "TUNE" or "T" or "4" => RadioMode.TUNE,
            "DIG-U" or "DIGU" or "DIG" => RadioMode.DigU,
            "FM" or "F" or "5" => RadioMode.FM,
            _ => RadioMode.USB
        };
    }

    /// <summary>UI / last-used / favorites display name (DIG-U, not DigU). Empty when idle.</summary>
    public static string FormatModeDisplay(RadioMode mode) => mode switch
    {
        RadioMode.None => "",
        RadioMode.DigU => "DIG-U",
        _ => mode.ToString().ToUpperInvariant()
    };

    private void SaveModeFilterProfile(RadioMode mode)
    {
        if (mode is RadioMode.TUNE or RadioMode.None) return;
        SpectrumWaterfallSettings.SaveModeFilterProfile(
            FormatModeDisplay(mode), LowCutIndex, HighCutIndex, CwFilterIndex);
        SpectrumWaterfallSettings.Save();
    }

    private void ApplyModeFilterProfile(RadioMode mode)
    {
        if (mode is RadioMode.TUNE or RadioMode.None) return;
        var (l, h, c) = SpectrumWaterfallSettings.LoadModeFilterProfile(FormatModeDisplay(mode));
        if (l < 0 && h < 0) return;

        bool prev = SuppressLastUsedSave;
        SuppressLastUsedSave = true;
        try
        {
            // Force UI + Hz even when an index matches the previous mode (ObservableProperty
            // would skip On*Changed and leave wrong Lo/Hi labels or RF edges).
            if (l >= 0)
            {
                if (LowCutIndex == l)
                {
                    LowCutLabel = LowCutOptions[(l % 5 + 5) % 5];
                }
                else
                    LowCutIndex = l;
            }
            if (h >= 0)
            {
                int hn = NormalizeHighCut(h, mode);
                if (HighCutIndex == hn)
                    HighCutLabel = HighCutButtonLabel(hn);
                else
                    HighCutIndex = hn;
            }
            if (mode == RadioMode.CW && c >= 0)
            {
                if (CwFilterIndex == c)
                    CwFilterLabel = CwFilterOptions[(c % 3 + 3) % 3];
                else
                    CwFilterIndex = c;
            }

            RecomputeFilterHzForCurrentCutsAndMode();
            // Push cuts to radio (Recompute unhooks filter PropertyChanged)
            var f = RadioState.ActiveVfo.Filter;
            if (SendsCutIndexes(mode))
                _ = PushCutIndexesToRadioAsync();
            else if (f != null)
            {
                _ = _radioService.SetFilterLowAsync(f.LowHz);
                _ = _radioService.SetFilterHighAsync(f.HighHz);
            }
            if (mode == RadioMode.CW && c >= 0)
                _ = _radioService.SetCwFilterAsync(c);
            UpdateCurrentSpectrumFilters();
        }
        finally
        {
            SuppressLastUsedSave = prev;
        }
        MonitorTextBoxText(
            $" Mode profile applied: {FormatModeDisplay(mode)} Lo={LowCutIndex}({LowCutLabel}) Hi={HighCutIndex}({HighCutLabel})" +
            (mode == RadioMode.CW ? $" CW={CwFilterIndex}({CwFilterLabel})" : ""));
    }

    /// <summary>
    /// DIG-U: force Audio D (and CMP off via digital path). Leaving DIG-U restores prior P/D.
    /// </summary>
    private void ApplyDigUAudioPolicy(RadioMode oldMode, RadioMode newMode)
    {
        if (newMode == RadioMode.DigU && oldMode != RadioMode.DigU)
        {
            _audioBeforeDigU = IsDigitalAudio;
            if (!IsDigitalAudio)
            {
                IsDigitalAudio = true;
                MonitorTextBoxText(" DIG-U: Audio → D (digital); CMP forced off if it was on");
            }
        }
        else if (oldMode == RadioMode.DigU && newMode != RadioMode.DigU)
        {
            if (_audioBeforeDigU is bool prev && IsDigitalAudio != prev)
            {
                IsDigitalAudio = prev;
                MonitorTextBoxText($" Left DIG-U: Audio restored to {(prev ? "D" : "P")}");
            }
            _audioBeforeDigU = null;
        }
    }

    /// <summary>
    /// MSCC.Wpf assembly version from build stamp (InformationalVersion).
    /// Format: month.day.iteration (e.g. 7.16.0) — iteration resets when calendar month/day changes.
    /// </summary>
    private static string GetClientVersionString()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(info))
            {
                // Strip any +git suffix if present
                int plus = info.IndexOf('+');
                return plus > 0 ? info[..plus] : info.Trim();
            }
            var v = asm.GetName().Version;
            if (v != null)
                return $"{v.Major}.{v.Minor}.{v.Build}"; // month.day.iteration
        }
        catch { /* fall through */ }
        return "0.0.0";
    }

    /// <summary>
    /// Applies a "reasonable" filter bandwidth for the given mode to the active VFO's filter (for immediate spectrum bandpass display).
    /// Unhooks the filter listener temporarily to avoid sending filter commands to the backend (mode change doesn't change the actual cut presets).
    /// This makes the shaded bandpass on spectrum follow the mode (AM wide, CW narrow, SSB default).
    /// Called from ActiveMode setter (mode push button / band buttons) and from Vfo mode changes (reports).
    /// </summary>
    private void RecomputeFilterHzForCurrentCutsAndMode()
    {
        var filter = RadioState.ActiveVfo.Filter;
        if (filter == null) return;

        var mode = RadioState.ActiveVfo.Mode;

        // Unhook to avoid sending filter changes to backend (we are only remapping for display based on current indices + mode)
        filter.PropertyChanged -= OnActiveFilterPropertyChanged;

        if (mode == RadioMode.AM || mode == RadioMode.FM)
        {
            // AM/FM: both sidebands, centered on carrier (± high-cut). Not USB-style.
            int highIdxAm = NormalizeHighCut(HighCutIndex, mode);
            int highHz = HighCutHzValues[highIdxAm];
            if (mode == RadioMode.FM && highHz < 4000) highHz = 5500;
            filter.LowHz = -highHz;
            filter.HighHz = +highHz;
        }
        else if (mode == RadioMode.CW)
        {
            // CW bandwidth is controlled by the CW filter button (not pitch, which is deferred)
            int cwIdx = CwFilterIndex;
            int cwHz = CwFilterHzValues[cwIdx];
            filter.LowHz = -cwHz / 2;
            filter.HighHz = +cwHz / 2;
            // CwPitchHz left for later implementation of CW pitch
        }
        else if (mode == RadioMode.TUNE)
        {
            // TUN mode: narrow carrier for antenna tuning
            filter.LowHz = -100;
            filter.HighHz = 100;
        }
        else
        {
            // USB / DIG-U or LSB: re-map cut indices with correct sideband signs.
            // DIG-U uses USB LO and the same Lo/Hi mapping as USB.
            int lowIdx = LowCutIndex;
            int lowHz = LowCutHzValues[lowIdx];
            if (mode == RadioMode.LSB)
            {
                filter.HighHz = -lowHz;   // low audio cut → inner edge for LSB
            }
            else // USB, DigU
            {
                filter.LowHz = +lowHz;    // low audio cut → inner edge for USB
            }

            int highIdx = NormalizeHighCut(HighCutIndex, mode);
            int highHz = HighCutHzValues[highIdx];
            if (mode == RadioMode.LSB)
            {
                filter.LowHz = -highHz;   // high audio cut → outer edge for LSB
            }
            else // USB, DigU
            {
                filter.HighHz = +highHz;  // high audio cut → outer edge for USB
            }
        }

        filter.PropertyChanged += OnActiveFilterPropertyChanged;

        UpdateCurrentSpectrumFilters();
    }

    /// <summary>
    /// 2026-10-31 (Ron's LSB filter note): in these modes the server gets the LO CUT / HI CUT
    /// button indexes as they are. The Hz edges are for drawing only: in LSB they are negative
    /// and swapped, so the old Hz -> index round trip always sent index 0 (500 Hz / 5500 Hz).
    /// </summary>
    private static bool SendsCutIndexes(RadioMode m) =>
        m is RadioMode.LSB or RadioMode.USB or RadioMode.DigU or RadioMode.AM;

    /// <summary>One push of the client's LO/HI CUT per session, once the startup frequency is known:
    /// ms-sdr restores the last indexes it received (user_controls.ini), which can differ from the
    /// client's per-mode profile (e.g. index 0 left there by the pre-10.31 LSB bug).</summary>
    private bool _cutsPushedThisSession;
    private bool _ritPushedThisSession;

    private async Task PushCutIndexesToRadioAsync()
    {
        var mode = RadioState.ActiveVfo.Mode;
        int lo = (LowCutIndex % 5 + 5) % 5;
        int hi = NormalizeHighCut(HighCutIndex, mode);
        await _radioService.SetLowCutIndexAsync(lo).ConfigureAwait(false);
        await _radioService.SetHighCutIndexAsync(hi).ConfigureAwait(false);
    }

    private void OnActiveFilterPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        var f = RadioState.ActiveVfo.Filter;
        bool byIndex = SendsCutIndexes(RadioState.ActiveVfo.Mode);
        if (e.PropertyName == nameof(FilterSettings.LowHz))
        {
            if (!byIndex) _ = _radioService.SetFilterLowAsync(f.LowHz);
            MonitorTextBoxText($" Filter low set: {f.LowHz}{(byIndex ? " (display; index sent by button)" : "")}");
        }
        else if (e.PropertyName == nameof(FilterSettings.HighHz))
        {
            if (!byIndex) _ = _radioService.SetFilterHighAsync(f.HighHz);
            MonitorTextBoxText($" Filter high set: {f.HighHz}{(byIndex ? " (display; index sent by button)" : "")}");
        }
        else if (e.PropertyName == nameof(FilterSettings.CwPitchHz))
        {
            _ = _radioService.SetCwPitchAsync(f.CwPitchHz);
        }

        UpdateCurrentSpectrumFilters();
    }

    private void UpdateCurrentSpectrumFilters()
    {
        if (CurrentSpectrum != null)
        {
            CurrentSpectrum = EnrichSpectrumUpdate(CurrentSpectrum);
        }
    }

    private void OnActiveVfoPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VfoState.Mode))
        {
            // Mode changed on the VFO (e.g. via report from backend, dropdown, or band button).
            // Recompute the filter Hz offsets from the *current* cut indices using the correct signs for the new mode.
            // This preserves the user's selected Lo/Hi cut values in the UI boxes while updating the spectrum shading correctly.
            // 1.4k/1.0k exist only on DIG-U. Parked TUNE keeps the index so DIG-U can return to it.
            var mode = RadioState.ActiveVfo.Mode;
            if (mode is not (RadioMode.TUNE or RadioMode.None))
            {
                int n = NormalizeHighCut(HighCutIndex, mode);
                if (n != HighCutIndex)
                {
                    _suppressHighCutPersist = true;
                    try { HighCutIndex = n; }
                    finally { _suppressHighCutPersist = false; }
                }
            }
            RecomputeFilterHzForCurrentCutsAndMode();
            NotifyMainOperatePower();
        }
        else if (e.PropertyName == nameof(VfoState.RitOn) || e.PropertyName == nameof(VfoState.RitOffsetHz))
        {
            var v = RadioState.ActiveVfo!;
            _ = _radioService.SetRitAsync(v.RitOn, v.RitOffsetHz);
            int off = (int)Math.Clamp(v.RitOffsetHz, -500, 500);
            if (SpectrumWaterfallSettings.RitOn != v.RitOn || SpectrumWaterfallSettings.RitOffsetHz != off)
            {
                SpectrumWaterfallSettings.RitOn = v.RitOn;
                SpectrumWaterfallSettings.RitOffsetHz = off;
                try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort sticky */ }
            }
        }
        else if (e.PropertyName == nameof(VfoState.FrequencyHz))
        {
            UpdateCurrentSpectrumFilters();
        }
    }

    // Rx/Tx tab property change handlers - send to service
    partial void OnTunePowerPercentChanged(int value)
    {
        _ = _radioService.SetTunePowerAsync(value);
        // Persist into the store for the current AMP state (dual Tune Power).
        SpectrumWaterfallSettings.SetTunePowerForAmp(AmpOn, value);
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" Tune power % set: {value} (AmpOn={AmpOn})");
        NotifyMainOperatePower();
    }
    partial void OnCwPowerPercentChanged(int value)
    {
        _ = _radioService.SetCwPowerAsync(value);
        SpectrumWaterfallSettings.CwPower = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" CW power % set: {value}");
        NotifyMainOperatePower();
    }
    partial void OnSsbPowerPercentChanged(int value)
    {
        _ = _radioService.SetSsbPowerAsync(value);
        SpectrumWaterfallSettings.SsbPower = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" SSB power % set: {value}");
        NotifyMainOperatePower();
    }
    partial void OnAmCarrierPercentChanged(int value)
    {
        _ = _radioService.SetAmCarrierAsync(value);
        SpectrumWaterfallSettings.AmCarrier = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" AM carrier % set: {value}");
        NotifyMainOperatePower();
    }
    partial void OnFmPowerPercentChanged(int value)
    {
        _ = _radioService.SetFmPowerAsync(value);
        SpectrumWaterfallSettings.FmPower = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" FM power % set: {value}");
        NotifyMainOperatePower();
    }
    partial void OnAutoTuneChanged(bool value)
    {
        _ = _radioService.SetAutoTuneAsync(value);
        MonitorTextBoxText($" AutoTune set: {value}");
        UpdateShowExternalSwrFace();
    }
    partial void OnTxBandwidthIndexChanged(int value)
    {
        _ = _radioService.SetTxBandwidthAsync(value);
        OnPropertyChanged(nameof(TxBwButtonText));
        MonitorTextBoxText($" TxBandwidthIndex set: {value} ({TxBwButtonText})");
        if (_loadingTxBandwidth) return;

        // Sticky (Ron 2026-11-30): saved as TX_BW in MSCC_Client.ini, loaded at start-up.
        SpectrumWaterfallSettings.TxBandwidth = value;
        SpectrumWaterfallSettings.Save();

        // Ron 2026-11-30: a warning above 3 kHz (index 3 = 5.5 kHz). Not when the saved value
        // is loaded at start-up. Shown after the change, so the BW button cycle isn't held up.
        if (value > 2)
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
                MessageBox.Show("TRANSMIT BANDWIDTH NOW ABOVE BANDWIDTH NORMS",
                    "MSCC - TX bandwidth", MessageBoxButton.OK, MessageBoxImage.Warning));
        }
    }

    private bool _loadingTxBandwidth;

    /// <summary>Start-up: the saved TX bandwidth (TX_BW), without saving it again or the warning.</summary>
    public void LoadTxBandwidth(int index)
    {
        _loadingTxBandwidth = true;
        try { TxBandwidthIndex = Math.Clamp(index, 0, TxOptions.Count - 1); }
        finally { _loadingTxBandwidth = false; }
    }

    /// <summary>MAIN-tab TX BW cycle button label (matches TxOptions list on RX/TX tab).</summary>
    public string TxBwButtonText =>
        TxBandwidthIndex >= 0 && TxBandwidthIndex < TxOptions.Count
            ? TxOptions[TxBandwidthIndex]
            : "TX BW";

    /// <summary>MAIN-tab CW pitch cycle button label (matches CwPitchOptions on CW tab).</summary>
    public string CwPitchButtonText =>
        CwPitchIndex >= 0 && CwPitchIndex < CwPitchOptions.Count
            ? CwPitchOptions[CwPitchIndex]
            : "PITCH";
    partial void OnNbOnChanged(bool value)
    {
        if (!_suppressNbCommand)
            _ = _radioService.SetNbOnAsync(value);
        MonitorTextBoxText($" NbOn set: {value}{(_suppressNbCommand ? " (from server)" : "")}");
    }

    partial void OnNbPulseChanged(int value)
    {
        value = Math.Clamp(value, 50, 510);
        if (!_suppressNbCommand)
            _ = _radioService.SetNbPulseWidthAsync(value);
        MonitorTextBoxText($" NbPulse set: {value} uS{(_suppressNbCommand ? " (from server)" : "")}");
    }

    partial void OnNbThresholdChanged(int value)
    {
        value = Math.Clamp(value, 1, 1000);
        if (!_suppressNbCommand)
            _ = _radioService.SetNbThresholdAsync(value);
        MonitorTextBoxText($" NbThreshold set: {value}{(_suppressNbCommand ? " (from server)" : "")}");
    }
    partial void OnNrOnChanged(bool value)
    {
        // CMD_SET_NR (0xA3): ON → current slider value; OFF → 0
        // Skip send when applying appliance report (same pattern as NB).
        if (!_suppressNrCommand)
            _ = _radioService.SetNrOnAsync(value, NrLevel);
        MonitorTextBoxText(
            $" NrOn set: {value}{(_suppressNrCommand ? " (from server)" : $" → CMD_SET_NR {(value ? NrLevel : 0)}")}");
    }

    partial void OnNrLevelChanged(int value)
    {
        value = Math.Clamp(value, 0, 100);
        // While NR is on, live-update level via same 0xA3 opcode
        if (!_suppressNrCommand && NrOn)
            _ = _radioService.SetNrLevelAsync(value);
        MonitorTextBoxText(
            $" NrLevel set: {value}{(_suppressNrCommand ? " (from server)" : (NrOn ? " (sent 0xA3)" : " (NR off, not sent)"))}");
    }

    /// <summary>
    /// AN toggle — same select semantics as NB/NR:
    /// selected (AnOn=true, darker gold)  → 0x8E payload 1
    /// unselected (AnOn=false, bright gold) → 0x8E payload 0
    /// </summary>
    private void ToggleAn()
    {
        // Flip via property so UI updates; OnAnOnChanged sends when not suppressed.
        AnOn = !AnOn;
    }

    partial void OnAnOnChanged(bool value)
    {
        // User toggle: send 0x8E. Server report: suppress so we do not echo.
        if (!_suppressAnCommand)
            _ = _radioService.SetAutoNotchOnAsync(value);
        MonitorTextBoxText(
            value
                ? $" AN selected/ON{(_suppressAnCommand ? " (from server)" : " → 0x8E payload=1")}"
                : $" AN unselected/OFF{(_suppressAnCommand ? " (from server)" : " → 0x8E payload=0")}");
    }

    /// <summary>
    /// Apply appliance NR_VALUE (0xA3): 0 = off; non-zero = on with that level.
    /// Does not re-send to the server.
    /// </summary>
    private void ApplyNrValueFromServer(int nrValue)
    {
        nrValue = Math.Clamp(nrValue, 0, 100);
        _suppressNrCommand = true;
        try
        {
            if (nrValue == 0)
            {
                NrOn = false;
                // Keep slider at last non-zero preference when server reports off.
            }
            else
            {
                NrLevel = nrValue;
                NrOn = true;
            }
        }
        finally
        {
            _suppressNrCommand = false;
        }
        MonitorTextBoxText(
            nrValue == 0
                ? " NR from server: OFF (NR_VALUE=0)"
                : $" NR from server: ON level={nrValue}");
    }
    partial void OnAgcLevelChanged(int value)
    {
        _ = _radioService.SetAgcLevelAsync(value);
        AgcButtonText = value switch
        {
            0 => "SLO",
            1 => "MED",
            2 => "FST",
            _ => "SLO"
        };
        MonitorTextBoxText($" AgcLevel set: {value} ({AgcButtonText})");
    }
    partial void OnAgcFastReleaseChanged(int value) { _ = _radioService.SetAgcFastReleaseAsync(value); MonitorTextBoxText($" AgcFastRelease set: {value}"); }

    partial void OnLowCutDefaultIndexChanged(int value) { _ = _radioService.SetDefaultLowCutAsync(value); MonitorTextBoxText($" LowCutDefaultIndex set: {value}"); }
    partial void OnTxDefaultIndexChanged(int value) { _ = _radioService.SetDefaultTxAsync(value); MonitorTextBoxText($" TxDefaultIndex set: {value}"); }
    partial void OnHighCutDefaultIndexChanged(int value)
    {
        // 0xDD default list is five entries. Never echo a DIG-U live index (5/6) or a blanked -1.
        if (value < 0 || value > 4)
        {
            MonitorTextBoxText($" HighCutDefaultIndex ignored: {value}");
            return;
        }
        _ = _radioService.SetDefaultHighCutAsync(value);
        MonitorTextBoxText($" HighCutDefaultIndex set: {value}");
    }
    partial void OnCwFilterDefaultIndexChanged(int value) { _ = _radioService.SetDefaultCwFilterAsync(value); MonitorTextBoxText($" CwFilterDefaultIndex set: {value}"); }

    // Main tab button partials (decrement like original, wrap, set label + Hz + send index)
    partial void OnLowCutIndexChanged(int value)
    {
        value = (value % 5 + 5) % 5;
        LowCutLabel = LowCutOptions[value];
        int hz = LowCutHzValues[value];
        var mode = RadioState.ActiveVfo.Mode;
        if (mode == RadioMode.LSB)
        {
            // LSB: low audio cut maps to inner edge (less negative HighHz)
            RadioState.ActiveVfo.Filter.HighHz = -hz;
        }
        else if (mode is RadioMode.USB or RadioMode.DigU)
        {
            // USB / DIG-U: low audio cut maps to inner edge (smaller positive LowHz)
            RadioState.ActiveVfo.Filter.LowHz = +hz;
        }
        else if (mode == RadioMode.AM)
        {
            // AM DSB shading is set by Hi cut only (symmetric). Lo still sent for audio path if needed.
            // Keep RF display edges symmetric from current high cut.
            RecomputeFilterHzForCurrentCutsAndMode();
        }
        else
        {
            // CW: low side (negative) of narrow passband — recompute full CW width from CW filter
            RecomputeFilterHzForCurrentCutsAndMode();
        }
        // LSB/USB/DIG-U/AM: send the button index itself (the Hz edges above are for drawing).
        // Other modes: the Hz mutation triggers OnActiveFilterPropertyChanged as before.
        if (SendsCutIndexes(mode)) _ = _radioService.SetLowCutIndexAsync(value);
        MonitorTextBoxText($" LowCutIndex set: {value} ({LowCutLabel})");
        SaveModeFilterProfile(mode);
        SaveLastUsedForCurrentBand();
    }
    partial void OnHighCutIndexChanged(int value)
    {
        var mode = RadioState.ActiveVfo.Mode;
        int n = NormalizeHighCut(value, mode);
        if (n != value)
        {
            HighCutIndex = n;
            return;
        }
        value = n;
        HighCutLabel = HighCutButtonLabel(value);
        int hz = HighCutHzValues[value];
        if (mode == RadioMode.LSB)
        {
            // LSB: high audio cut maps to outer edge (more negative LowHz)
            RadioState.ActiveVfo.Filter.LowHz = -hz;
        }
        else if (mode is RadioMode.USB or RadioMode.DigU)
        {
            // USB / DIG-U: high audio cut maps to outer edge (larger positive HighHz)
            RadioState.ActiveVfo.Filter.HighHz = +hz;
        }
        else if (mode == RadioMode.AM)
        {
            // AM: both RF edges = ± high cut (original AM markers)
            RadioState.ActiveVfo.Filter.LowHz = -hz;
            RadioState.ActiveVfo.Filter.HighHz = +hz;
            UpdateCurrentSpectrumFilters();
        }
        else
        {
            // CW: recompute full width from CW filter button (Hi is not the AM-style edge)
            RecomputeFilterHzForCurrentCutsAndMode();
        }
        // LSB/USB/DIG-U/AM: send the button index itself (the Hz edges above are for drawing).
        if (SendsCutIndexes(mode)) _ = _radioService.SetHighCutIndexAsync(value);
        MonitorTextBoxText($" HighCutIndex set: {value} ({HighCutLabel})");
        if (_suppressHighCutPersist) return;
        SaveModeFilterProfile(mode);
        SaveLastUsedForCurrentBand();
    }
    partial void OnCwFilterIndexChanged(int value)
    {
        value = (value % 3 + 3) % 3;
        CwFilterLabel = CwFilterOptions[value];
        // This CW value is the bandwidth filter selection (index sent as CW_BW).
        // The actual bandpass width is applied via Recompute when in CW mode.
        // (CwPitchHz is not touched here; CW pitch feature is deferred.)
        if (RadioState.ActiveVfo.Mode == RadioMode.CW)
        {
            RecomputeFilterHzForCurrentCutsAndMode();
        }
        _ = _radioService.SetCwFilterAsync(value);
        MonitorTextBoxText($" CwFilterIndex set: {value} ({CwFilterLabel})");
        SaveModeFilterProfile(RadioState.ActiveVfo.Mode);
        SaveLastUsedForCurrentBand();
    }

    /// <summary>
    /// True when this client owns local backends: Launch Servers ON and backend IP is loopback.
    /// Only then is auto Stop/Start of ms-sdr safe for PROFICIO-MKII changes.
    /// </summary>
    public bool IsLocalBackendOwner
    {
        get
        {
            if (!LaunchServersOnStart)
                return false;
            string ip = (BackendIp ?? "").Trim();
            if (string.IsNullOrEmpty(ip))
                return true; // default local
            return ip.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || ip.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || ip.Equals("::1", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// True when the backend host is this PC: empty (default local), localhost, loopback,
    /// this computer's name (or name.local), or one of its own addresses. Same rule as
    /// Avalonia's IsLocalHost, except empty counts as local (WPF default). No DNS lookup.
    /// </summary>
    internal static bool IsThisPcHost(string? host)
    {
        string ip = (host ?? "").Trim();
        if (string.IsNullOrEmpty(ip))
            return true;
        if (ip.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return true;
        try
        {
            string me = System.Net.Dns.GetHostName();
            if (!string.IsNullOrEmpty(me)
                && (ip.Equals(me, StringComparison.OrdinalIgnoreCase)
                    || ip.Equals(me + ".local", StringComparison.OrdinalIgnoreCase)))
                return true;
        }
        catch { /* not local by name */ }

        if (!System.Net.IPAddress.TryParse(ip, out var addr))
            return false;
        if (System.Net.IPAddress.IsLoopback(addr))
            return true;
        try
        {
            foreach (var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                    if (ua.Address.Equals(addr))
                        return true;
        }
        catch { /* not local by address */ }
        return false;
    }

    partial void OnExternalElectronicKeyerChanged(bool value)
    {
        SpectrumWaterfallSettings.ExternalElectronicKeyer = value;
        SpectrumWaterfallSettings.Save();
        OnPropertyChanged(nameof(PicKeyerControlsEnabled));
        OnPropertyChanged(nameof(KeyerMemPanelEnabled));

        // Host mscc.ini on this PC only when we own local backends (Launch Servers + loopback).
        // Remote radio PC uses Start-MsccServers.bat / mscc-init for its own mscc.ini.
        bool localOwner = IsLocalBackendOwner;
        bool wrote = false;
        if (localOwner)
            wrote = ConfigBootstrap.WriteProficioMkii(mkii: !value);

        string mode = value ? "legacy / external keyer (PROFICIO-MKII=0)" : "MKII internal keyer (PROFICIO-MKII=1)";
        MonitorTextBoxText($" External electronic keyer: {(value ? "ON" : "OFF")} → {mode}" +
                           (wrote ? " (local mscc.ini updated)" : " (client sticky; host mscc.ini is separate when remote)"));

        if (!(IsRadioRunning || _radioService.IsConnected))
        {
            if (!localOwner)
            {
                MonitorTextBoxText(
                    " Remote/connect-only: set PROFICIO-MKII on the radio PC before Start " +
                    "(Windows: Start-MsccServers.bat legacy|mkii; Linux: mscc-init).");
            }
            return;
        }

        if (localOwner)
        {
            // Majority path: same PC owns backends — auto Stop/Start so ms-sdr re-reads mscc.ini.
            var ret = MessageBox.Show(
                "External electronic keyer is applied when local ms-sdr starts.\n\n" +
                "Stop and Start now so backends re-read mscc.ini?",
                "MSCC — Restart local backends?",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.Yes);
            if (ret == MessageBoxResult.Yes)
            {
                StopRadioService("external-keyer change");
                StartRadioService("external-keyer change");
            }
            else
            {
                MonitorTextBoxText(" External keyer change deferred — Stop/Start when ready.");
            }
            return;
        }

        // Remote / Launch Servers off: disconnect only; host ms-sdr keeps running until
        // operator restarts it on the radio PC. Do not auto-Start (host may still be old mode).
        string hostMode = value ? "legacy (PROFICIO-MKII=0)" : "MKII (PROFICIO-MKII=1)";
        MessageBox.Show(
            "This client is connect-only or pointed at a remote server.\n\n" +
            "Session will Stop (disconnect). Backends on the radio PC are not restarted from here.\n\n" +
            "On the radio PC, ensure mscc.ini matches " + hostMode + " and restart ms-sdr:\n" +
            "  • Windows:  Start-MsccServers.bat legacy   or   Start-MsccServers.bat mkii\n" +
            "              (writes mscc.ini and restarts backends)\n" +
            "  • Linux:    mscc-init → PROFICIO-MKII, then restart ms-sdr\n\n" +
            "If the host is already in that mode, skip the host step.\n" +
            "Then press Connect on this client.",
            "MSCC — Remote / connect-only",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        StopRadioService("external-keyer change (remote)");
        MonitorTextBoxText(
            " External keyer: session stopped. Restart host backends if needed, then press Connect.");
    }

    partial void OnCwSpeedChanged(int value)
    {
        value = Math.Clamp(value, 5, 60);
        if (ExternalElectronicKeyer) return;
        _ = _radioService.SetCwWpmAsync(value);
        MonitorTextBoxText($" CW Speed set: {value} WPM");
        ApplyAutoCwHold();
    }

    partial void OnCwPaddleFarnsworthChanged(bool value)
    {
        if (_suppressPaddleFarnsCommand || ExternalElectronicKeyer) return;
        _ = _radioService.SetPaddleFarnsworthAsync(value);
        MonitorTextBoxText($" Paddle Farnsworth set: {(value ? "ON" : "OFF")} (0x9D)");
    }

    partial void OnCwMemTextWpmChanged(int value)
    {
        int clamped = SpectrumWaterfallSettings.ClampCwMemTextWpm(value);
        if (clamped != value)
        {
            CwMemTextWpm = clamped;
            return;
        }
        SpectrumWaterfallSettings.CwMemTextWpm = clamped;
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort sticky */ }
        if (ExternalElectronicKeyer) return;
        _ = _radioService.SetKeyerMemTextWpmAsync(clamped);
        MonitorTextBoxText(
            clamped <= 0
                ? " CW Farnsworth (memory text WPM): Off"
                : $" CW Farnsworth (memory text WPM): {clamped}");
        ApplyAutoCwHold();
    }

    partial void OnCwKeyerModeChanged(int value)
    {
        if (ExternalElectronicKeyer) return;
        _ = _radioService.SetCwKeyerModeAsync(value);
        MonitorTextBoxText($" CW Keyer Mode set: {CwKeyerModeOptions[value]}");
    }

    partial void OnCwSpacingChanged(int value)
    {
        if (ExternalElectronicKeyer) return;
        _ = _radioService.SetCwSpacingAsync(value);
        MonitorTextBoxText($" CW Spacing set: {CwSpacingOptions[value]}");
    }

    partial void OnCwPaddleChanged(int value)
    {
        if (ExternalElectronicKeyer) return;
        _ = _radioService.SetCwPaddleAsync(value);
        MonitorTextBoxText($" CW Paddle set: {CwPaddleOptions[value]}");
    }

    partial void OnCwWeightIndexChanged(int value)
    {
        value = (value % 3 + 3) % 3;
        if (ExternalElectronicKeyer) return;
        int weight = CwWeightValues[value];
        _ = _radioService.SetCwWeightAsync(weight);
        MonitorTextBoxText($" CW Weight set: {weight}");
    }

    partial void OnCwPitchIndexChanged(int value)
    {
        value = (value % 4 + 4) % 4;
        // To match original ms-sdr expectation for CMD_SET_CW_PITCH, send the INDEX (0-3), not the Hz.
        // Also send current CW filter (BW) first, as original does before PITCH.
        _ = _radioService.SetCwFilterAsync(CwFilterIndex);
        _ = _radioService.SetCwPitchAsync(value);
        OnPropertyChanged(nameof(CwPitchButtonText));
        MonitorTextBoxText($" CW Pitch set: {CwPitchOptions[value]} (index {value})");
    }

    partial void OnCwHoldChanged(int value)
    {
        OnPropertyChanged(nameof(CwHoldMs));
        value = Math.Clamp(value, 1, 255);   // one byte to the radio: above 255 would wrap
        _ = _radioService.SetCwTxHoldAsync(value);
        MonitorTextBoxText($" CW TX Hold set: {value} ({value * 10} ms)");
    }

    private bool _loadingCwHoldAuto;

    partial void OnCwHoldAutoChanged(bool value)
    {
        if (!_loadingCwHoldAuto)
        {
            if (value)
            {
                // keep the hand-set hold so unticking AUTO puts it back
                SpectrumWaterfallSettings.CwHoldManual = Math.Clamp(CwHold, 5, 255);
            }
            else
            {
                int manual = Math.Clamp(SpectrumWaterfallSettings.CwHoldManual, 5, 255);
                MonitorTextBoxText($" CW hold AUTO off: back to {manual * 10} ms");
                CwHold = manual;
            }
        }
        SpectrumWaterfallSettings.CwHoldAuto = value;
        try { SpectrumWaterfallSettings.Save(); } catch { /* best-effort sticky */ }
        ApplyAutoCwHold();
    }

    /// <summary>Keyer gaps in ms (same sums as the PIC keyer_update: ARRL Farnsworth when the
    /// text WPM is set and below the character speed, else 3 / 7 dits).</summary>
    private static (int letterMs, int wordMs) KeyerGapsMs(int charWpm, int textWpm)
    {
        charWpm = Math.Clamp(charWpm, 5, 60);
        int dot = 1200 / charWpm;
        int letter = 3 * dot, extra = 4 * dot;
        if (textWpm >= 5 && textWpm < charWpm)
        {
            long gap = 50L * charWpm - 31L * textWpm;
            if (gap > 0)
            {
                letter = Math.Max((int)(3 * gap * dot / (19L * textWpm)), 3 * dot);
                extra = Math.Max((int)(4 * gap * dot / (19L * textWpm)), 4 * dot);
            }
        }
        return (letter, letter + extra);
    }

    /// <summary>AUTO: hold = halfway between letter gap and word gap (10 ms radio units).</summary>
    private void ApplyAutoCwHold()
    {
        if (!CwHoldAuto) return;
        var (letter, word) = KeyerGapsMs(CwSpeed, CwMemTextWpm);
        int units = Math.Clamp((int)Math.Round((letter + word) / 2.0 / 10.0), 5, 255);
        if (units != CwHold)
        {
            MonitorTextBoxText($" CW hold AUTO: letter gap {letter} ms, word gap {word} ms -> hold {units * 10} ms");
            CwHold = units;
        }
    }

    partial void OnCwQskChanged(bool value)
    {
        _ = _radioService.SetCwQskAsync(value);
        MonitorTextBoxText($" CW QSK/Potentia set: {value}");
    }

    // ── CQ / keyer memory (0x9C) — Avalonia-compatible; see KEYER-MEMORY-GUI-UDP-BEHAVIOR.md ──

    [ObservableProperty] private string _keyerMem0 = "";
    [ObservableProperty] private string _keyerMem1 = "";
    [ObservableProperty] private string _keyerMem2 = "";
    [ObservableProperty] private string _keyerMem3 = "";
    [ObservableProperty] private string _keyerMemStatus = "";
    [ObservableProperty] private bool _keyerMemBusy;
    /// <summary>P plays repeating (keyer 20261126+) with KeyerMemRepeatPause seconds between plays.</summary>
    [ObservableProperty] private bool _keyerMemRepeat;
    [ObservableProperty] private int _keyerMemRepeatPause = 5;

    partial void OnKeyerMemRepeatChanged(bool value) => PersistKeyerMemToSettings();

    partial void OnKeyerMemRepeatPauseChanged(int value)
    {
        int c = Math.Clamp(value, 1, 30);
        if (c != value) { KeyerMemRepeatPause = c; return; }
        PersistKeyerMemToSettings();
    }

    private bool _suppressKeyerMemSave;

    /// <summary>False while a store is in progress or external keyer/legacy mode is on.</summary>
    public bool KeyerMemPanelEnabled => !KeyerMemBusy && !ExternalElectronicKeyer;

    public string KeyerMem0Count => $"{SanitizeKeyerMem(KeyerMem0).Length}/48";
    public string KeyerMem1Count => $"{SanitizeKeyerMem(KeyerMem1).Length}/48";
    public string KeyerMem2Count => $"{SanitizeKeyerMem(KeyerMem2).Length}/48";
    public string KeyerMem3Count => $"{SanitizeKeyerMem(KeyerMem3).Length}/48";

    partial void OnKeyerMemBusyChanged(bool value) => OnPropertyChanged(nameof(KeyerMemPanelEnabled));

    partial void OnKeyerMem0Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem0Count));
        PersistKeyerMemToSettings();
    }

    partial void OnKeyerMem1Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem1Count));
        PersistKeyerMemToSettings();
    }

    partial void OnKeyerMem2Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem2Count));
        PersistKeyerMemToSettings();
    }

    partial void OnKeyerMem3Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem3Count));
        PersistKeyerMemToSettings();
    }

    private void PersistKeyerMemToSettings()
    {
        if (_suppressKeyerMemSave) return;
        SpectrumWaterfallSettings.KeyerMem0 = SanitizeKeyerMem(KeyerMem0);
        SpectrumWaterfallSettings.KeyerMem1 = SanitizeKeyerMem(KeyerMem1);
        SpectrumWaterfallSettings.KeyerMem2 = SanitizeKeyerMem(KeyerMem2);
        SpectrumWaterfallSettings.KeyerMem3 = SanitizeKeyerMem(KeyerMem3);
        SpectrumWaterfallSettings.KeyerMemRepeat = KeyerMemRepeat;
        SpectrumWaterfallSettings.KeyerMemRepeatPause = Math.Clamp(KeyerMemRepeatPause, 1, 30);
        SpectrumWaterfallSettings.Save();
    }

    private static string SanitizeKeyerMem(string? text) =>
        SpectrumWaterfallSettings.ClampKeyerMemText(text);

    private string GetKeyerMemText(int slot) => slot switch
    {
        0 => KeyerMem0,
        1 => KeyerMem1,
        2 => KeyerMem2,
        3 => KeyerMem3,
        _ => ""
    };

    private static bool TryParseKeyerSlot(object? parameter, out int slot)
    {
        slot = 0;
        if (parameter is int i)
        {
            slot = Math.Clamp(i, 0, 3);
            return true;
        }
        if (parameter is string s && int.TryParse(s, out int parsed))
        {
            slot = Math.Clamp(parsed, 0, 3);
            return true;
        }
        return false;
    }

    /// <summary>R — store text box for slot 0..3 to keyer EEPROM via 0x9C (no auto-play).</summary>
    [RelayCommand]
    private async Task RecordKeyerMem(object? parameter)
    {
        if (!TryParseKeyerSlot(parameter, out int slot)) return;
        if (ExternalElectronicKeyer)
        {
            KeyerMemStatus = "Disabled — external electronic keyer (legacy)";
            return;
        }
        if (!IsRadioRunning || !_radioService.IsConnected)
        {
            KeyerMemStatus = "Not connected — Start session first";
            MonitorTextBoxText(" Keyer mem R: not connected");
            return;
        }
        if (KeyerMemBusy) return;

        string text = SanitizeKeyerMem(GetKeyerMemText(slot));
        KeyerMemBusy = true;
        KeyerMemStatus = $"Storing slot {slot}…";
        MonitorTextBoxText($" Keyer mem R slot {slot}: \"{text}\" ({text.Length} chars)");
        try
        {
            await _radioService.KeyerMemoryStoreAsync(slot, text).ConfigureAwait(true);
            PersistKeyerMemToSettings();
            KeyerMemStatus = $"Stored slot {slot} ({text.Length} chars) — UDP sequence sent";
            MonitorTextBoxText($" Keyer mem R slot {slot}: store sequence sent OK");
        }
        catch (Exception ex)
        {
            KeyerMemStatus = $"Store slot {slot} failed";
            MonitorTextBoxText($" Keyer mem R error: {ex.Message}");
        }
        finally
        {
            KeyerMemBusy = false;
        }
    }

    /// <summary>
    /// P — play slot once (0x9C SELECT+PLAY). In CW mode does not assert host PTT
    /// (Proficio keys CW PA via keyer line only). Paddle aborts on radio.
    /// </summary>
    [RelayCommand]
    private async Task PlayKeyerMem(object? parameter)
    {
        if (!TryParseKeyerSlot(parameter, out int slot)) return;
        if (ExternalElectronicKeyer)
        {
            KeyerMemStatus = "Disabled — external electronic keyer (legacy)";
            return;
        }
        if (!IsRadioRunning || !_radioService.IsConnected)
        {
            KeyerMemStatus = "Not connected — Start session first";
            MonitorTextBoxText(" Keyer mem P: not connected");
            return;
        }
        if (KeyerMemBusy) return;

        string text = SanitizeKeyerMem(GetKeyerMemText(slot));
        bool modeIsCw = string.Equals((ActiveMode ?? "").Trim(), "CW", StringComparison.OrdinalIgnoreCase);
        if (modeIsCw)
            MonitorTextBoxText(" Keyer mem P: CW mode — host PTT not used; play uses keyer line");
        else
            MonitorTextBoxText(" Keyer mem P: non-CW — play still 0x9C only (no host PTT latch)");

        bool repeat = KeyerMemRepeat;
        int pause = Math.Clamp(KeyerMemRepeatPause, 1, 30);
        KeyerMemStatus = modeIsCw
            ? $"Play slot {slot} (CW — keyer keys TX)…"
            : $"Play slot {slot}…";
        MonitorTextBoxText(repeat
            ? $" Keyer mem P slot {slot}: SELECT + REPEAT {pause} s (0x9C) text=\"{text}\""
            : $" Keyer mem P slot {slot}: SELECT + PLAY (0x9C) text=\"{text}\"");
        try
        {
            if (repeat)
                await _radioService.KeyerMemoryRepeatAsync(slot, pause).ConfigureAwait(true);
            else
                await _radioService.KeyerMemoryPlayAsync(slot).ConfigureAwait(true);
            KeyerMemStatus = repeat
                ? $"Repeating slot {slot} every {pause} s — tap the paddle to stop"
                : modeIsCw
                ? $"Play sent slot {slot} — listen for keyer CW (paddle aborts)"
                : $"Play sequence sent for slot {slot}";
            MonitorTextBoxText($" Keyer mem P slot {slot}: play sequence sent OK");
        }
        catch (Exception ex)
        {
            KeyerMemStatus = $"Play slot {slot} failed";
            MonitorTextBoxText($" Keyer mem P error: {ex.Message}");
        }
    }

    partial void OnStepIndexChanged(int value)
    {
        value = (value % 6 + 6) % 6;
        StepLabel = StepLabelsArr[value];
        _ = _radioService.SetStepAsync(value);
        SpectrumWaterfallSettings.StepIndex = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" StepIndex set: {value} ({StepLabel})");
    }

    // Server address on the Main tab is saved immediately. The live UDP endpoint
    // updates on the next Start (SetRemoteEndpoint), so Stop then Start is enough.
    partial void OnBackendIpChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        SpectrumWaterfallSettings.UpdateServerAddress(value, BackendPort);
        RememberRecentHost(value);
        ShowServerChangePopup();
        OnPropertyChanged(nameof(IsRemoteAudioAllowed));
        if (RemoteAudio && !IsRemoteAudioAllowed)
            RemoteAudio = false;
        EnforceLaunchServersForHost("host changed");
    }

    /// <summary>
    /// 2026-11-25 (Ron): a Host that is not this PC means the servers run elsewhere, so
    /// Launch Servers is unticked (and saved) instead of staying ticked but ignored.
    /// Called when Host changes and once at startup (an old MSCC_Client.ini may have both).
    /// Back to a local Host: the box is enabled again but stays unticked.
    /// </summary>
    public void EnforceLaunchServersForHost(string reason)
    {
        OnPropertyChanged(nameof(LaunchServersOptionEnabled));
        if (LaunchServersOnStart && !IsThisPcHost(BackendIp))
        {
            MonitorTextBoxText($" Host {BackendIp} is not this PC: Launch Servers off ({reason})");
            LaunchServersOnStart = false;   // OnLaunchServersOnStartChanged saves it
        }
    }

    partial void OnBackendPortChanged(int value)
    {
        SpectrumWaterfallSettings.UpdateServerAddress(BackendIp, value);
        ShowServerChangePopup();
    }

    partial void OnAutoStartServersChanged(bool value)
    {
        SpectrumWaterfallSettings.AutoStartServers = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText($" Auto-start (window load): {(value ? "ON" : "OFF")} (saved)");
    }

    partial void OnLaunchServersOnStartChanged(bool value)
    {
        RefreshSetupStatus();
        SpectrumWaterfallSettings.LaunchServersOnStart = value;
        SpectrumWaterfallSettings.Save();
        MonitorTextBoxText(
            $" Launch servers on Start: {(value ? "ON (spawn backends)" : "OFF (connect only)")} (saved)");
        if (value && RemoteAudio)
        {
            MonitorTextBoxText(" Launch Servers ON — Remote Audio off (local CAT/COM)");
            RemoteAudio = false;
        }
        OnPropertyChanged(nameof(IsRemoteAudioAllowed));
    }

    /// <summary>
    /// Starts the radio service using the configuration loaded at construction time (from MSCC_Client.ini).
    /// Safe to call when already running (no-op). Honors <see cref="LaunchServersOnStart"/>.
    /// </summary>
    public async void StartRadioService(string reason = "manual")
    {
        if (IsRadioRunning || _radioService.IsConnected)
        {
            MonitorTextBoxText($" Start ({reason}): already running");
            IsRadioRunning = true;
            return;
        }

        // Launch Servers only starts backends on THIS PC. With a remote host (e.g. the Pi,
        // proficio.local) the box is ignored and Start only connects, as Avalonia does
        // (LaunchServers && IsLocalHost). Before 2026-11-25 WPF started local servers anyway.
        bool launch = LaunchServersOnStart && IsThisPcHost(BackendIp);
        if (LaunchServersOnStart && !launch)
            MonitorTextBoxText(
                $" Start ({reason}): backend {BackendIp} is not this PC; Launch Servers ignored (connect only)");
        if (launch)
        {
            var setup = ConfigBootstrap.EvaluateLocalSetup(launchServers: true);
            if (!setup.IsComplete)
            {
                RefreshSetupStatus();
                MonitorTextBoxText(
                    $" Start ({reason}) blocked — setup incomplete: {string.Join(", ", setup.Missing)}");
                return; // UI shows dialog on manual Start; auto-start only logs
            }

            // ms-sdr gethostbyname(MSCC_IP) for GUI UDP — seed templates may still say Ron-PC.
            int hostFixed = ConfigBootstrap.EnsureLocalBackendHostnames();
            if (hostFixed > 0)
                MonitorTextBoxText(
                    $" Local backend host: MSCC_IP/PROFICIO_DLL_IP → 127.0.0.1 ({hostFixed} file(s))");

            // PROFICIO-MKII is read once at ms-sdr start — ensure sticky choice is on disk first.
            ConfigBootstrap.WriteProficioMkii(mkii: !ExternalElectronicKeyer);
            MonitorTextBoxText(
                ExternalElectronicKeyer
                    ? " PROFICIO-MKII=0 (legacy / external electronic keyer)"
                    : " PROFICIO-MKII=1 (MKII internal keyer)");
        }

        MonitorTextBoxText(
            $" Start ({reason}): {(launch ? "connect + launch backends" : "connect only (no backend spawn)")}");
        try
        {
            if (_radioService is UdpRadioService udp &&
                udp.SetRemoteEndpoint(BackendIp, BackendPort))
            {
                MonitorTextBoxText($" Start ({reason}): remote endpoint {BackendIp}:{BackendPort}");
            }
            _cutsPushedThisSession = false;
            _ritPushedThisSession = false;
            await _radioService.StartAsync(launchSubsystems: launch);
            _serversLaunchedThisSession = launch;
            IsRadioRunning = _radioService.IsConnected;
            if (IsRadioRunning)
            {
                RememberRecentHost(BackendIp);
                ApplyPanResolution("start");
                ApplySpectrumSmoothing("start");
                PushAudioToRadio("start");
                PushNbToRadio("start");
                if (RemoteAudio)
                    StartRemoteAf("start");
                ScheduleIdentityAskIfMissing();
            }
            RefreshSetupStatus();
            MonitorTextBoxText(
                IsRadioRunning
                    ? " Start complete — session running (button = Disconnect)"
                    : " Start finished but IsConnected is false");
        }
        catch (Exception ex)
        {
            IsRadioRunning = false;
            MonitorTextBoxText($" Start failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Apply S/W pan resolution (800/1600/3200) to radio service + SDRcore.
    /// </summary>
    public void ApplyPanResolution(string reason = "settings")
    {
        int bins = SpectrumWaterfallSettings.PanResolutionBins;
        try
        {
            _ = _radioService.SetPanResolutionAsync(bins);
            // Bin count change invalidates waterfall history lengths — clear every spectrum control.
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                try
                {
                    if (Application.Current?.MainWindow is MainWindow mw)
                        ClearAllWaterfallHistories(mw);
                }
                catch { /* ignore */ }
            });
            MonitorTextBoxText(
                $" Pan resolution ({reason}): {SpectrumWaterfallSettings.PanResolutionLabel} → {bins} bins");
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Pan resolution apply error: {ex.Message}");
        }
    }

    /// <summary>Send the noise blanker state (0x80 on/off, 0x81 pulse, 0x82 threshold) at every
    /// connect, so recv always matches what the client shows (recv starts with NB on until told).</summary>
    private void PushNbToRadio(string reason)
    {
        int pulse = Math.Clamp(NbPulse, 50, 510);
        int thr = Math.Clamp(NbThreshold, 1, 1000);
        _ = _radioService.SetNbPulseWidthAsync(pulse);
        _ = _radioService.SetNbThresholdAsync(thr);
        _ = _radioService.SetNbOnAsync(NbOn);
        MonitorTextBoxText($" NB pushed ({reason}): {(NbOn ? "ON" : "OFF")}, pulse {pulse} uS, threshold {thr}");
    }

    /// <summary>cmd-075: send the S/W SMOOTHING value (0xDA) to the host.</summary>
    public void ApplySpectrumSmoothing(string reason = "settings")
    {
        int v = SpectrumWaterfallSettings.SpectrumSmoothing;
        _ = _radioService.SetPanadapterSmoothingAsync(v);
        MonitorTextBoxText($" Spectrum smoothing {v} ({reason})");
    }

    private static void ClearAllWaterfallHistories(DependencyObject parent)
    {
        if (parent == null) return;
        if (parent is Controls.SpectrumDisplayControl spec)
            spec.ClearWaterfallHistory();
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < n; i++)
            ClearAllWaterfallHistories(System.Windows.Media.VisualTreeHelper.GetChild(parent, i));
    }

    /// <summary>
    /// Stops the session: CMD_SET_STOP if this client launched backends, then tears down UDP.
    /// After Stop, <see cref="StartRadioService"/> can start again (restart / new COM).
    /// </summary>
    public void StopRadioService(string reason = "manual")
    {
        if (_freqCalEntryHeld)
            LeaveFreqCalTab();
        if (TwoToneArmed)
            TwoToneArmed = false;   // 11.2.0: 2 TONE is never armed after Stop
        if (_radioCalHasStore)
        {
            // Next radio may have no store: show the local lamps until ms-sdr reports again
            _radioCalHasStore = false;
            ApplyLocalPowerCalLamps();
        }
        MonitorTextBoxText($" Stop ({reason}): ending radio session...");
        try
        {
            CancelIdentityAsk();
            _deferUsbModeReport = false;
            StopCalTabsBeforeDisconnect();
            if (RemoteAudio && _radioService.IsConnected)
            {
                try
                {
                    var ip = _lastRemoteRxHost
                             ?? _radioService.GetLocalIPv4ToRemote()
                             ?? System.Net.IPAddress.Loopback;
                    _radioService.SetRemoteRxAsync(
                            ip, MsccAudioProtocol.DefaultPort, enable: false, RemoteMonitorAtRadio)
                        .GetAwaiter().GetResult();
                    _radioService.SetAudioDeviceAsync(LocalAudioOpcode()).GetAwaiter().GetResult();
                    _remoteRxSent = false;
                    MonitorTextBoxText(
                        $" Remote RX off on Stop → {(IsDigitalAudio ? "Digital (0)" : "Phones (1)")}");
                }
                catch (Exception ex)
                {
                    MonitorTextBoxText($" Remote RX off on Stop: {ex.Message}");
                }
                StopRemoteAf(closeWindow: true);
            }
            EndUserSplitNow("disconnect");   // server keeps G_Split across sessions
            _radioService.Stop();
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" Stop error: {ex.Message}");
        }
        _serversLaunchedThisSession = false;
        IsRadioRunning = false;
        NoLocalOperatorAudio = false;   // the next server reports its own audio
        MonitorTextBoxText(" Stop complete — press Connect to connect again (or restart servers)");
    }

    public bool SuppressLastUsedSave { get; set; } = false;
    private bool _suppressTransmitCommands;

    public string CurrentGenSub { get; set; } = "USER";

    // Each VFO remembers its own last band so Toggle VFO restores the correct band button highlight
    // (shared RadioState.CurrentBand alone would stick on the last band selected on either VFO).
    private string _bandForVfoA = "";
    private string _bandForVfoB = "";

    /// <summary>
    /// True when ActiveVfo is VFO B — last-used load/save use MSCC_LastUsed_VFOB.ini.
    /// VFO A continues to use MSCC_LastUsed.ini.
    /// </summary>
    public bool UseVfoBLastUsedFile => RadioState.ActiveVfo == RadioState.VfoB;

    private void StoreBandForActiveVfo(string? band)
    {
        if (string.IsNullOrWhiteSpace(band)) return;
        band = band.Trim();
        if (band == "?") return;
        if (RadioState.ActiveVfo == RadioState.VfoB)
            _bandForVfoB = band;
        else
            _bandForVfoA = band;
    }

    /// <summary>
    /// Highlight the matching band button when freq comes from CAT or a radio report
    /// (clicks already set CurrentBand). Unknown / out-of-band freq leaves the button as-is.
    /// </summary>
    private void SyncBandHighlightFromFrequency(long freqHz)
    {
        string name = GetBandNameForFrequency(freqHz);
        if (string.IsNullOrEmpty(name) || name == "?")
            return;
        if (string.Equals(RadioState.CurrentBand, name, StringComparison.OrdinalIgnoreCase))
            return;
        RadioState.CurrentBand = name;
        StoreBandForActiveVfo(name);
    }

    /// <summary>
    /// Maps a frequency (Hz) to the band button name used by CurrentBand / last-used keys.
    /// Shared with GEN / WWV special frequencies treated as "gen".
    /// LF: 2200m (default 136.0 kHz), 630m (default 474.2 kHz digital).
    /// </summary>
    public static string GetBandNameForFrequency(long freq)
    {
        // HF beacons / general + Geminus LF frequency-cal carriers (GEN button)
        if (freq == 5_000_000 || freq == 10_000_000 || freq == 15_000_000 || freq == 20_000_000 ||
            freq == 3_330_000 || freq == 7_850_000 || freq == 9_996_000 ||
            freq == 198_000 || freq == 660_000 || freq == 880_000)
            return "gen";

        return freq switch
        {
            // 2200m amateur (~135.7–137.8 kHz); default digital 136.000 kHz
            >= 130_000 and < 150_000 => "2200m",
            // 630m amateur (~472–479 kHz); default digital 474.200 kHz
            >= 470_000 and < 480_000 => "630m",
            >= 1_800_000 and < 2_000_000 => "160m",
            >= 3_500_000 and < 4_000_000 => "80m",
            >= 5_330_000 and < 5_405_000 => "60m",
            >= 7_000_000 and < 7_300_000 => "40m",
            >= 10_100_000 and < 10_150_000 => "30m",
            >= 14_000_000 and < 14_350_000 => "20m",
            >= 18_068_000 and < 18_168_000 => "17m",
            >= 21_000_000 and < 21_450_000 => "15m",
            >= 24_890_000 and < 24_990_000 => "12m",
            >= 28_000_000 and < 30_000_000 => "10m",
            _ => "?"
        };
    }

    /// <summary>Default mode when no last-used entry: USB on LF (digital), LSB below 10 MHz, USB above.</summary>
    public static string DefaultModeForFrequency(long freqHz)
    {
        if (freqHz < 1_000_000) return "USB";
        if (freqHz < 10_000_000) return "LSB";
        return "USB";
    }

    public void SaveLastUsedForCurrentBand()
    {
        if (SuppressLastUsedSave) return;
        if (_powerCalTabActive || _ampCalTabActive) return;
        // Idle ctor/UI storms must not write 40m@7.100/USB over DIG-U last-used.
        if (!IsRadioRunning || RadioState.ActiveVfo.FrequencyHz <= 0) return;
        string band = RadioState.CurrentBand;
        if (string.IsNullOrEmpty(band) || band == "?") return;
        if (band == "gen" && CurrentGenSub != "USER") return;
        long f = RadioState.ActiveVfo.FrequencyHz;
        string freqBand = GetBandNameForFrequency(f);
        if (!string.IsNullOrEmpty(freqBand) && freqBand != "?" &&
            !string.Equals(freqBand, band, StringComparison.OrdinalIgnoreCase))
        {
            MonitorTextBoxText($" SaveLastUsed: CurrentBand={band} but f={f} is {freqBand} — saving under {freqBand}");
            band = freqBand;
            RadioState.CurrentBand = freqBand;
            StoreBandForActiveVfo(freqBand);
        }
        string m = ActiveMode ?? "USB";
        int l = LowCutIndex;
        int h = HighCutIndex;
        int c = CwFilterIndex;
        bool forVfoB = UseVfoBLastUsedFile;
        SpectrumWaterfallSettings.SaveLastUsedForBand(band, f, m, l, h, c, forVfoB);
        MonitorTextBoxText($" SaveLastUsed: {(forVfoB ? "VFOB" : "VFOA")} band={band} f={f}");
        if (forVfoB)
            SaveCurrentVfoBRecord();
    }

    /// <summary>Write VFO B's current frequency, mode, and band. Does not send to the radio.</summary>
    public void SaveCurrentVfoBRecord()
    {
        if (SuppressLastUsedSave) return;
        var b = RadioState.VfoB;
        if (b.FrequencyHz <= 0) return;
        string band = _bandForVfoB;
        if (string.IsNullOrWhiteSpace(band) || band == "?")
            band = GetBandNameForFrequency(b.FrequencyHz);
        string mode = FormatModeDisplay(b.Mode);
        if (string.IsNullOrEmpty(mode)) mode = "USB";
        SpectrumWaterfallSettings.SaveCurrentVfoB(b.FrequencyHz, mode, band);
        MonitorTextBoxText($" VFO B saved: f={b.FrequencyHz} mode={mode} band={band}");
    }

    /// <summary>Load the last VFO B into the inactive VFO. VFO A stays active and nothing is sent.</summary>
    private void RestoreInactiveVfoB()
    {
        var (f, modeName, band) = SpectrumWaterfallSettings.LoadCurrentVfoB();
        if (f <= 0)
        {
            _bandForVfoB = "";
            return;
        }
        RadioState.VfoB.FrequencyHz = f;
        if (!string.IsNullOrWhiteSpace(modeName))
            RadioState.VfoB.Mode = ParseMode(modeName);
        string useBand = (band ?? "").Trim();
        if (string.IsNullOrEmpty(useBand) || useBand == "?")
            useBand = GetBandNameForFrequency(f);
        _bandForVfoB = useBand == "?" ? "" : useBand;
        MonitorTextBoxText(
            $" VFO B restored: f={f} mode={FormatModeDisplay(RadioState.VfoB.Mode)} band={_bandForVfoB}");
    }

    public void LoadLastUsedForBand(string band, long defaultFreq)
    {
        if (string.IsNullOrEmpty(band)) return;
        bool forVfoB = UseVfoBLastUsedFile;
        var (f, m, l, h, c) = SpectrumWaterfallSettings.LoadLastUsedForBand(band, forVfoB);
        if (f > 0)
        {
            string freqBand = GetBandNameForFrequency(f);
            if (!string.IsNullOrEmpty(freqBand) && freqBand != "?" &&
                !string.Equals(freqBand, band, StringComparison.OrdinalIgnoreCase))
            {
                MonitorTextBoxText($" LoadLastUsed: ignore f={f} (band {freqBand} != {band}) -> default {defaultFreq}");
                f = 0;
                m = "";
            }
        }
        long useF = f > 0 ? f : defaultFreq;
        string useM = !string.IsNullOrEmpty(m) ? m : DefaultModeForFrequency(useF);

        // Suppress intermediate saves: TuneToFrequency / ActiveMode / *CutIndex each call
        // SaveLastUsedForCurrentBand. Writing mid-load with partial state was corrupting last-used
        // (especially after the old substring key match loaded the wrong band's freq).
        // Also suppress mode-profile swap so band last-used cuts win over global mode defaults.
        bool prevSuppress = SuppressLastUsedSave;
        bool prevProfile = _suppressModeProfileSwap;
        SuppressLastUsedSave = true;
        _suppressModeProfileSwap = true;
        try
        {
            // This path (Tune + ActiveMode=) sends to server. Only call from user-initiated band selection
            // (e.g. band buttons). NEVER call from server report handlers (BandReported etc.).
            TuneToFrequency(useF);
            ActiveMode = useM;
            if (l >= 0) LowCutIndex = l;
            if (h >= 0) HighCutIndex = h;
            if (c >= 0) CwFilterIndex = c;
        }
        finally
        {
            SuppressLastUsedSave = prevSuppress;
            _suppressModeProfileSwap = prevProfile;
        }

        // Profile swap was suppressed so last-used cuts win; still apply DIG-U audio D.
        if (ParseMode(useM) == RadioMode.DigU)
            ApplyDigUAudioPolicy(RadioMode.USB, RadioMode.DigU);

        MonitorTextBoxText($" LoadLastUsed: {(forVfoB ? "VFOB" : "VFOA")} band={band} f={useF} mode={useM}");
    }

    private void ShowServerChangePopup()
    {
        try
        {
            var msg = "You have entered a new server address.\n\n" +
                      "Press Stop, then Start, to connect to it.";
            System.Windows.MessageBox.Show(msg, "MSCC Server Address",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch { }
        MonitorTextBoxText(" Server address changed in UI - applies on next Start");
    }

    private void WireService(IRadioService svc)
    {
        // SpectrumUpdated is already wired in the main ctor (with proper UI dispatch).
        // We do not re-subscribe here to avoid double-processing every frame.

        svc.PacketReceived += packet =>
        {
            LastReceivedOpcode = packet.Opcode;
        };

        svc.FrequencyReported += freq =>
        {
            string bandBefore = RadioState.CurrentBand ?? "";
            RadioState.ActiveVfo.FrequencyHz = freq;
            {
                // AUTO TUN: a band change reported by the server = CAT on the server (WSJT-X etc.).
                // Not in the first seconds after Connect (the server reports its start-up frequency then).
                string bandAfter = GetBandNameForFrequency(freq);
                if (_autoTuneConnectedAt != DateTime.MinValue &&
                    (DateTime.UtcNow - _autoTuneConnectedAt).TotalSeconds > 8 &&
                    !string.IsNullOrEmpty(bandAfter) && bandAfter != "?" && !string.IsNullOrEmpty(bandBefore) &&
                    !string.Equals(bandBefore, bandAfter, StringComparison.OrdinalIgnoreCase))
                    RunOnUi(() => RequestAutoTune("server CAT band change"));
            }
            // CAT / radio band change updates VFO but used to leave the gold band button stale.
            SyncBandHighlightFromFrequency(freq);
            // Do NOT save last-used or RememberLast on this path (would sticky illegal host freq).
            // Do NOT LoadLastUsed (would send tune). DIG-U overlay only.
            MonitorTextBoxText($" Frequency reported from backend: {freq}");
            TryRestoreDigUAfterFreqKnown();
            if (!_cutsPushedThisSession && SendsCutIndexes(RadioState.ActiveVfo.Mode))
            {
                _cutsPushedThisSession = true;
                _ = PushCutIndexesToRadioAsync();
                MonitorTextBoxText($" Filter cuts pushed at connect: Lo={LowCutIndex} Hi={HighCutIndex}");
            }
            if (!_ritPushedThisSession)
            {
                _ritPushedThisSession = true;
                var rv = RadioState.ActiveVfo;
                _ = _radioService.SetRitAsync(rv.RitOn, rv.RitOffsetHz);
                MonitorTextBoxText($" RIT pushed at connect: {(rv.RitOn ? "on" : "off")} offset {rv.RitOffsetHz} Hz");
            }
            FrequencyReportedForConnectSafety?.Invoke();
        };

        svc.ModeReported += mode =>
        {
            var parsed = ParseMode(mode);
            // Radio RF is USB for DIG-U (0xB7). Startup USB often arrives before band/freq.
            if (parsed == RadioMode.USB)
            {
                if (RadioState.ActiveVfo.FrequencyHz <= 0)
                {
                    _deferUsbModeReport = true;
                    MonitorTextBoxText(" ModeReported USB: deferred until freq known");
                    return;
                }
                if (ShouldKeepDigUOnUsbReport())
                {
                    ApplyDigUOverlay("ModeReported USB");
                    return;
                }
            }
            _deferUsbModeReport = false;
            RadioState.ActiveVfo.Mode = parsed;
            OnPropertyChanged(nameof(ActiveMode));
            NotifyMainOperatePower();
            // Do not SaveLastUsedForCurrentBand on server report.
        };

        svc.SmeterReported += dbm =>
        {
            SMeterDbm = dbm;
            SMeter = DbToSmeterNeedle(dbm); // cmd-073b: smooth needle (was Db_to_Smeter, whole S unit)
            //MonitorTextBoxText($" Smeter reported: {dbm} dBm -> S{SMeter}");
        };

        svc.PowerReported += p =>
        {
            PowerOut = Math.Clamp(p, 0, 100);
        };

        // Bidirectional power reports for Rx/Tx sliders (from ms-sdr at startup)
        svc.TunePowerReported += v => { TunePowerPercent = v; MonitorTextBoxText($" Tune power % reported: {v}"); };
        svc.CwPowerReported += v => { CwPowerPercent = v; MonitorTextBoxText($" CW power % reported: {v}"); };
        svc.SsbPowerReported += v => { SsbPowerPercent = v; MonitorTextBoxText($" SSB power % reported: {v}"); };
        svc.AmCarrierReported += v => { AmCarrierPercent = v; MonitorTextBoxText($" AM carrier % reported: {v}"); };

        svc.DefaultLowCutIndexReported += idx =>
        {
            LowCutDefaultIndex = idx; // will send echo, harmless for UDP
            MonitorTextBoxText($" LowCutDefaultIndex reported: {idx}");
        };

        svc.DefaultTxIndexReported += idx =>
        {
            TxDefaultIndex = idx;
            MonitorTextBoxText($" TxDefaultIndex reported: {idx}");
        };

        svc.DefaultHighCutIndexReported += idx =>
        {
            // ms-sdr echoes the last live 0xD1 as 0xDD. Indexes 5/6 must not land on the 5-item list.
            if (idx < 0 || idx > 4)
            {
                MonitorTextBoxText($" HighCutDefaultIndex reported: {idx} ignored");
                return;
            }
            HighCutDefaultIndex = idx;
            MonitorTextBoxText($" HighCutDefaultIndex reported: {idx}");
        };

        svc.DefaultCwFilterIndexReported += idx =>
        {
            CwFilterDefaultIndex = idx;
            MonitorTextBoxText($" CwFilterDefaultIndex reported: {idx}");
        };

        svc.AgcLevelReported += level =>
        {
            AgcLevel = level;
            MonitorTextBoxText($" AgcLevel reported: {level}");
        };

        svc.AgcFastReleaseReported += ms =>
        {
            AgcFastRelease = ms;
            MonitorTextBoxText($" AgcFastRelease reported: {ms}");
        };

        // Aud/Sys reports wiring
        svc.SpeakerVolumeReported += v =>
        {
            if (IsDigitalAudio) RadioState.DVolume = v; else RadioState.PVolume = v;
            MonitorTextBoxText($" SpeakerVolume reported: {v} (mode={(IsDigitalAudio ? "D" : "P")})");
        };
        svc.MicVolumeReported += v =>
        {
            /* Host CMD_SET_MIC_VOLUME is User_Controls.Mic_Volume (phones field,
             * often 0). Do not write Digital MIC — that zeros remote WSJT TX. */
            if (!IsDigitalAudio) RadioState.PMicGain = v;
            MonitorTextBoxText($" MicVolume reported: {v} (phones; digital slider untouched)");
        };
        svc.BandReported += b => 
        { 
            RadioState.CurrentBand = b; 
            MonitorTextBoxText($" Band reported from startup: {b}"); 
            // Do NOT call LoadLastUsedForBand here. Server push -- no outgoing commands allowed.
            // Server will push the actual freq (e.g. 0xBB), mode, etc. via separate reports.
        };
        svc.CompressionStateReported += b =>
        {
            // Bidirectional: adopt server state for UI; remember for session when on P
            _suppressCompressionCommand = true;
            try
            {
                CompressionOn = b;
                if (!IsDigitalAudio)
                    _sessionCompressionOn = b;
            }
            finally
            {
                _suppressCompressionCommand = false;
            }
            MonitorTextBoxText(
                $" CompressionState reported: {b} (sessionPreferred={_sessionCompressionOn}, audio={(IsDigitalAudio ? "D" : "P")})");
        };
        svc.CompressionLevelReported += v =>
        {
            _suppressCompressionCommand = true;
            try { CompressionLevel = v; }
            finally { _suppressCompressionCommand = false; }
            MonitorTextBoxText($" CompressionLevel reported: {v}");
        };
        svc.MonitorReported += b => { MonitorOn = b; MonitorTextBoxText($" Monitor reported: {b}"); };
        svc.TransverterReported += b => { TransverterOn = b; MonitorTextBoxText($" Transverter reported: {b}"); };
        svc.AudioDigitalModeReported += b =>
        {
            if (RemoteAudio)
            {
                MonitorTextBoxText($" AudioDigitalMode reported: {(b ? "D" : "P")} (ignored while Remote)");
                return;
            }
            IsDigitalAudio = b;
            MonitorTextBoxText($" AudioDigitalMode reported: {(b ? "D" : "P")}");
        };

        svc.PhonesVolumeLevelReported += v => { RadioState.PVolume = v; MonitorTextBoxText($" PhonesVolumeLevel reported: {v}"); };
        svc.PhonesMicGainLevelReported += v => { RadioState.PMicGain = v; MonitorTextBoxText($" PhonesMicGainLevel reported: {v}"); };
        svc.DigitalVolumeLevelReported += v => { RadioState.DVolume = v; MonitorTextBoxText($" DigitalVolumeLevel reported: {v}"); };
        svc.DigitalMicGainLevelReported += v =>
        {
            if (RemoteAudio && v <= 0)
            {
                MonitorTextBoxText($" DigitalMicGainLevel reported: {v} (ignored 0 while Remote)");
                return;
            }
            RadioState.DMicGain = v;
            MonitorTextBoxText($" DigitalMicGainLevel reported: {v}");
        };
        svc.AudioDeviceReported += dev =>
        {
            // Remote (2) is a client overlay — do not adopt it as local Digital/Phones sticky.
            if (dev == Opcodes.REMOTE_SOUND_DEVICE ||
                dev == Opcodes.REMOTE_DIGITAL_SOUND_DEVICE ||
                RemoteAudio)
            {
                MonitorTextBoxText($" AudioDevice reported: {dev} (ignored for local sticky; Remote={RemoteAudio})");
                return;
            }
            _suppressAudioDeviceSend = true;
            try { IsDigitalAudio = dev == Opcodes.DIGITAL_SOUND_DEVICE; }
            finally { _suppressAudioDeviceSend = false; }
            OnPropertyChanged(nameof(AudioDeviceButtonText));
            MonitorTextBoxText($" AudioDevice reported: {dev} ({(dev == 0 ? "D" : "P")})");
        };

        // ms-sdr WiFi SWR → GUI (SWR_METER_TO_GUI=1): extended 0x0B FWD/REV/SWR
        svc.RadioSwrMeterReported += r =>
        {
            _swrFromMsSdr = true;
            OnSwrReading(r);
        };
        // Ron 2026-12-01: no client-side meter filter. ms-sdr picks the meter (SWR_METER_IP_HF /
        // _LF by band, Pi 3.227) and relays only that one; the client's own HF/LF boxes are gone.
        svc.SwrMeterIpFilter = null;

        svc.TxSetByServerReported += v =>
        {
            // Ownership only. Do not light PTT/TUN or enter TuneMode (host digi TX is not client TUNE).
            TxSetByServer = v;
            MonitorTextBoxText($" TxSetByServer reported: {v} (server owns TX; PTT/TUN not mirrored)");
        };

        // AMP button bidirectional: ms-sdr pushes CMD_SET_PA_BYPASS (0xF7) at start / on change.
        svc.PaBypassReported += ampOn =>
        {
            _suppressAmpCommand = true;
            try
            {
                AmpOn = ampOn;
            }
            finally
            {
                _suppressAmpCommand = false;
            }
            MonitorTextBoxText($" PaBypass/AMP reported: AmpOn={ampOn}");
        };

        // Noise blanker bidirectional (0x80 / 0x81 / 0x82)
        svc.NbEnableReported += on =>
        {
            _suppressNbCommand = true;
            try { NbOn = on; }
            finally { _suppressNbCommand = false; }
        };
        svc.NbPulseWidthReported += us =>
        {
            _suppressNbCommand = true;
            try { NbPulse = Math.Clamp(us, 50, 510); }
            finally { _suppressNbCommand = false; }
        };
        svc.NbThresholdReported += thr =>
        {
            _suppressNbCommand = true;
            try { NbThreshold = Math.Clamp(thr, 1, 1000); }
            finally { _suppressNbCommand = false; }
        };

        // NR bidirectional (0xA3) — NR_VALUE 0=off, non-zero=on+level (Ron punch list)
        svc.NrValueReported += nrValue =>
        {
            void apply() => ApplyNrValueFromServer(nrValue);
            if (System.Windows.Application.Current?.Dispatcher is { } dispatcher &&
                !dispatcher.CheckAccess())
                dispatcher.BeginInvoke(apply);
            else
                apply();
        };

        // Auto notch bidirectional (0x8E) — enable only; no echo on report
        svc.AutoNotchReported += on =>
        {
            void apply()
            {
                _suppressAnCommand = true;
                try { AnOn = on; }
                finally { _suppressAnCommand = false; }
            }
            if (System.Windows.Application.Current?.Dispatcher is { } dispatcher &&
                !dispatcher.CheckAccess())
                dispatcher.BeginInvoke(apply);
            else
                apply();
        };

        // Power cal: after band select (0xA1), server sends calibration step (0xB4)
        svc.BandPowerReported += step =>
        {
            if (System.Windows.Application.Current?.Dispatcher is { } dispatcher &&
                !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(() => ApplyBandPowerReport(step));
            }
            else
            {
                ApplyBandPowerReport(step);
            }
        };

        // CW tab bidirectional startup values
        svc.CwKeyerModeReported += v => { CwKeyerMode = v; MonitorTextBoxText($" CwKeyerMode reported: {v}"); };
        svc.CwSpacingReported += v => { CwSpacing = v; MonitorTextBoxText($" CwSpacing reported: {v}"); };
        svc.CwPaddleReported += v => { CwPaddle = v; MonitorTextBoxText($" CwPaddle reported: {v}"); };
        svc.CwWeightReported += v =>
        {
            int idx = Array.IndexOf(CwWeightValues, v);
            CwWeightIndex = (idx >= 0) ? idx : CwWeightIndex;
            MonitorTextBoxText($" CwWeight reported: {v}");
        };
        svc.CwWpmReported += v => { CwSpeed = v; MonitorTextBoxText($" CwWpm reported: {v}"); };
        svc.CwTxHoldReported += v => { CwHold = v; MonitorTextBoxText($" CwTxHold reported: {v}"); ApplyAutoCwHold(); };
        svc.CwMemTextWpmReported += v =>
        {
            CwMemTextWpm = SpectrumWaterfallSettings.ClampCwMemTextWpm(v);
            MonitorTextBoxText($" CwMemTextWpm (Farnsworth) reported: {(CwMemTextWpm <= 0 ? "Off" : CwMemTextWpm.ToString())}");
        };
        svc.NoOperatorAudioReported += none => RunOnUi(() =>
        {
            NoLocalOperatorAudio = none;
            if (none && !IsDigitalAudio)
            {
                MonitorTextBoxText(" No local operator audio on the radio's Pi: local path set to Digital");
                IsDigitalAudio = true;
            }
        });
        svc.PaddleFarnsworthReported += on => RunOnUi(() =>
        {
            _suppressPaddleFarnsCommand = true;   // the server's value: don't send it back
            try { CwPaddleFarnsworth = on; }
            finally { _suppressPaddleFarnsCommand = false; }
            MonitorTextBoxText($" Paddle Farnsworth reported: {(on ? "ON" : "OFF")}");
        });

        svc.ProficioTempReported += t => { ProficioTempC = t; };
        svc.HeatSinkTempReported += t => { HeatSinkTempC = t; HeatSinkSeen = true; };
        // ms-sdr server messages (0x0B/0x30): SWR METER FAULT, thread failures, bias ...
        svc.ServerErrorReported += text => RunOnUi(() =>
        {
            LastServerMessage = text;
            if (text.StartsWith("SWR METER FAULT", StringComparison.OrdinalIgnoreCase))
            {
                // cmd-121b port: one non-modal window per latch (was one modal box per message).
                ShowSwrFaultWindow(text);
                return;
            }
            // BeginInvoke: the pop-up never holds up the UDP receive path
            Application.Current?.Dispatcher.BeginInvoke(() =>
                MessageBox.Show(text, "MSCC server message", MessageBoxButton.OK, MessageBoxImage.Warning));
        });
        svc.AmpTempReported += t => { AmpTempC = t; };
        svc.AmpCurrentReported += ma => { AmpCurrentMa = ma; MonitorTextBoxText($" AmpCurrent reported: {ma}"); };
        svc.AlcReported += alc => ApplyAlcMeterSample(alc);
        svc.CoreVersionReported += v =>
        {
            CoreVersion = v;
            MonitorTextBoxText($" Core (MSSDR) version: {v}");
        };
        svc.FirmwareVersionReported += v =>
        {
            FirmwareVersion = v;
            MonitorTextBoxText($" FW (firmware) version: {v}");
            FirmwarePersonalityFromRadio?.Invoke(v);
        };

        svc.ServerKeepAliveLost += () =>
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
                dispatcher.BeginInvoke(OnServerKeepAliveLost);
            else
                OnServerKeepAliveLost();
        };

        // I/Q calibration reports (0x56 / 0x8B) — shared by RX IQ and TX IQ
        svc.IqOperationCompleteReported += op =>
        {
            // Prefer RX path when RX is committing (APPLY / ZERO); else TX
            if (RxIqCommitting)
            {
                RxIqCommitting = false;
                if (op == 1)
                {
                    RxIqStatus = "SAVE/ZERO succeeded (IQ_OPERATION_COMPLETE).";
                    MonitorTextBoxText(" RX IQ APPLY SUCCESS (0x56=1)");
                }
                else if (op == 0)
                {
                    RxIqStatus = "SAVE/ZERO failed (IQ_OPERATION_COMPLETE).";
                    MonitorTextBoxText(" RX IQ APPLY FAILED (0x56=0)");
                }
                else
                {
                    RxIqStatus = $"SAVE complete (operand={op}).";
                    MonitorTextBoxText($" RX IQ APPLY COMPLETE operand={op}");
                }
                return;
            }

            if (!TxIqCommitting && !_txIqTabActive)
                return;

            TxIqCommitting = false;
            if (op == 1)
            {
                TxIqStatus = "SAVE succeeded (IQ_OPERATION_COMPLETE).";
                MonitorTextBoxText(" TX IQ APPLY SUCCESS (0x56=1)");
            }
            else if (op == 0)
            {
                TxIqStatus = "SAVE failed (IQ_OPERATION_COMPLETE).";
                MonitorTextBoxText(" TX IQ APPLY FAILED (0x56=0)");
            }
            else
            {
                TxIqStatus = $"APPLY complete (operand={op}).";
                MonitorTextBoxText($" TX IQ APPLY COMPLETE operand={op}");
            }
        };
        svc.IqValueReported += v =>
        {
            int clamped = Math.Clamp(v, -200, 200);
            if (RxIqSessionActive || _rxIqTabActive)
            {
                _suppressRxIqOffset = true;
                try { RxIqOffset = clamped; }
                finally { _suppressRxIqOffset = false; }
                MonitorTextBoxText($" RX IQ value from server: {v}");
                return;
            }
            if (!_txIqTabActive) return;
            _suppressTxIqOffset = true;
            try { TxIqOffset = clamped; }
            finally { _suppressTxIqOffset = false; }
            MonitorTextBoxText($" TX IQ value from server: {v}");
        };
        // 3.189: radio calibration status (0x2D). Power (kind 3) drives the QRP CAL lamps.
        svc.RadioCalStatusReported += (kind, hasStore, mask) =>
        {
            void apply() => ApplyRadioCalStatus(kind, hasStore, mask);
            if (System.Windows.Application.Current?.Dispatcher is { } d && !d.CheckAccess())
                d.BeginInvoke(apply);
            else
                apply();
        };
        svc.IqPhaseReported += v =>
        {
            if (!_txIqTabActive) return;
            _suppressTxIqPhase = true;
            try { TxIqPhase = Math.Clamp(v, -400, 400); }
            finally { _suppressTxIqPhase = false; }
            MonitorTextBoxText($" TX IQ phase from server: {v}");
        };

        // Note: the RadioState.PropertyChanged and filter/vfo subs are already global on the state object
    }

    /// <summary>
    /// Average ALC meter samples (0–100) before updating the UI.
    /// Server may send rapid values; rolling mean of last N samples smooths the bar.
    /// Restarts the idle timeout (zero meter if feed stops ~3s — server may not send 0 in RX).
    /// </summary>
    private void ApplyAlcMeterSample(int raw)
    {
        // Meter is 0–100. Accept 0–100 directly; map legacy 0–1000 reports down by 10.
        int sample = raw > 100 ? Math.Clamp(raw / 10, 0, 100) : Math.Clamp(raw, 0, 100);

        _alcSampleRing[_alcSampleIndex] = sample;
        _alcSampleIndex = (_alcSampleIndex + 1) % _alcSampleRing.Length;
        if (_alcSampleCount < _alcSampleRing.Length)
            _alcSampleCount++;

        long sum = 0;
        for (int i = 0; i < _alcSampleCount; i++)
            sum += _alcSampleRing[i];

        AlcValue = (int)((sum + _alcSampleCount / 2) / _alcSampleCount); // rounded mean
        KickAlcIdleTimer();
    }

    /// <summary>Zero ALC meter when both PTT and TUN are off (return to RX).</summary>
    private void MaybeZeroAlcMeterOnRx()
    {
        if (PttOn || TuneMode)
            return;
        _alcIdleTimer?.Stop();
        if (AlcValue != 0 || _alcSampleCount != 0)
        {
            ResetAlcMeter();
            MonitorTextBoxText(" ALC meter zeroed (PTT/TUN off → RX)");
        }
    }

    private void EnsureAlcIdleTimer()
    {
        if (_alcIdleTimer != null) return;
        _alcIdleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(AlcIdleTimeoutSeconds)
        };
        _alcIdleTimer.Tick += (_, _) =>
        {
            _alcIdleTimer.Stop();
            if (AlcValue != 0 || _alcSampleCount != 0)
            {
                ResetAlcMeter();
                MonitorTextBoxText($" ALC meter zeroed (no samples for {AlcIdleTimeoutSeconds}s)");
            }
        };
    }

    private void KickAlcIdleTimer()
    {
        EnsureAlcIdleTimer();
        _alcIdleTimer!.Stop();
        _alcIdleTimer.Start();
    }

    private void ResetAlcMeter()
    {
        Array.Clear(_alcSampleRing);
        _alcSampleCount = 0;
        _alcSampleIndex = 0;
        AlcValue = 0;
    }

    private SpectrumUpdate EnrichSpectrumUpdate(SpectrumUpdate update)
    {
        var vfo = RadioState?.ActiveVfo;
        if (vfo == null) return update;

        int cwPitch = 0;
        if (vfo.Mode == RadioMode.CW)
        {
            // Map index to Hz for display shift. CwPitchIndex 0-3 -> 400,600,800,1000
            cwPitch = CwPitchValues[CwPitchIndex];
        }

        // PowerSDR-style dBm window (after dB CAL). Grass ~−140 needs min ≈ −155.
        // Includes BASELINE floor-tune so packet Min/Max match the drawn pane.
        SpectrumColorSettings.GetDisplayGridWindow(out float gridMin, out float gridMax);
        if (gridMax - gridMin < 20f)
            gridMin = gridMax - 20f;

        return update with
        {
            CenterFrequencyHz = vfo.FrequencyHz,
            FilterLowHz = vfo.Filter?.LowHz ?? update.FilterLowHz,
            FilterHighHz = vfo.Filter?.HighHz ?? update.FilterHighHz,
            CwPitchHz = cwPitch,
            MinDb = gridMin,
            MaxDb = gridMax
        };
    }

    private void StartClockTimer()
    {
        if (_clockTimer != null) return;
        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (s, e) => UpdateTimeDisplays();
        UpdateTimeDisplays();
        _clockTimer.Start();
        MonitorTextBoxText(" Clock timer started (1s for time + midnight log reset check)");
    }

    private void StopClockTimer()
    {
        if (_clockTimer != null)
        {
            _clockTimer.Stop();
            _clockTimer = null;
            MonitorTextBoxText(" Clock timer stopped");
        }
    }

    private void UpdateTimeDisplays()
    {
        var now = DateTime.Now;
        var utc = DateTime.UtcNow;
        LocalTimeDisplay = now.ToString("HH:mm:ss");
        LocalDateDisplay = now.ToString("dd.MM.yy");
        UtcTimeDisplay = utc.ToString("HH:mm:ss");
        UtcDateDisplay = utc.ToString("dd.MM.yy");

        // Daily midnight log reset (ported from original Master_State_Machine case 14 + Manage_Log_File)
        int hour = now.Hour;
        if (hour == 0 && !_resetLogFile)
        {
            DebugMonitor.ResetLogFile();
            _resetLogFile = true;
            MonitorTextBoxText(" Daily log file reset at midnight");
        }
        if (hour != 0 && _resetLogFile)
        {
            _resetLogFile = false;
        }
    }

    /// <summary>
    /// Server stopped answering I'm Alive (0xF4). Offer Continue (keep waiting) or Stop session.
    /// </summary>
    private void OnServerKeepAliveLost()
    {
        MonitorTextBoxText(" Server keep-alive LOST — showing warning");

        var result = MessageBox.Show(
            "No \"I'm Alive\" (keep-alive) messages have been received from the server for several seconds.\r\n\r\n" +
            "The server may have stopped, crashed, or the network link may be down.\r\n\r\n" +
            "Yes = Continue running (wait for the server again)\r\n" +
            "No  = Close MSCC",
            "MSCC — Server Not Responding",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.Yes);

        if (result == MessageBoxResult.Yes)
        {
            MonitorTextBoxText(" Keep-alive warning: user chose Continue");
            _radioService.ResetKeepAliveWatch();
        }
        else
        {
            // Original Manage_Keep_Alive: SERVER DID NOT SEND KEEP ALIVE → Application.Exit()
            MonitorTextBoxText(" Keep-alive warning: user chose Stop — closing MSCC client");
            LastServerMessage = "Server keep-alive lost — closing client.";
            try
            {
                // Prefer closing main window so Closing handler runs (STOP if we launched backends, save placement)
                var main = System.Windows.Application.Current?.MainWindow;
                if (main != null)
                    main.Close();
                else
                    System.Windows.Application.Current?.Shutdown();
            }
            catch (Exception ex)
            {
                MonitorTextBoxText($" Close after keep-alive loss error: {ex.Message}");
                try { System.Windows.Application.Current?.Shutdown(); } catch { }
            }
        }
    }

    /// <summary>Apply Settings → SWR enable/port (call after UI saves).</summary>
    public void ApplySwrMeterSettings(string reason = "settings")
    {
        try
        {
            if (SwrMeterSettings.Enabled)
            {
                _swrMeter.Start(SwrMeterSettings.UdpListenPort);
                MonitorTextBoxText($" SWR meter ({reason}): listening UDP {SwrMeterSettings.UdpListenPort}");
            }
            else
            {
                _swrMeter.Stop();
                ShowExternalSwrFace = false;
                MonitorTextBoxText($" SWR meter ({reason}): disabled");
            }
            UpdateShowExternalSwrFace();
        }
        catch (Exception ex)
        {
            MonitorTextBoxText($" SWR meter apply error: {ex.Message}");
        }
    }

    private void OnSwrReading(SwrMeterReading r)
    {
        RunOnUi(() =>
        {
            SwrValue = r.Swr;
            SwrForwardWatts = r.ForwardWatts;
            SwrReflectedWatts = r.ReflectedWatts;
            SwrThreshold = r.SwrThreshold > 0 ? r.SwrThreshold : 2.0;
            SwrTxRf = r.Tx;

            SwrFault = r.Fault;
            _swrLastReportUtc = DateTime.UtcNow;

            if (r.Fault)
            {
                _swrNoFaultSinceUtc = DateTime.MinValue;
                if (!_swrFaultLatched)
                {
                    // First fault of this latch: force RX + inhibit re-key. Kept even with the meter
                    // unticked in Settings (Ron 2026-11-30: without an amplifier the meter's own relay
                    // may switch nothing, so MSCC's forced RX can be the only protection).
                    SetSwrLatched(true);
                    try
                    {
                        if (PttOn) PttOn = false;
                        if (TuneMode) TuneMode = false;   // TUN button off, mode restored (11.10.11)
                        if (AutoTune) AutoTune = false;
                        _ = _radioService.SetTransmitAsync(false);
                    }
                    catch { /* ignore */ }
                    MonitorTextBoxText(" SWR FAULT — forced RX / PTT off (reset meter when RF is low)");
                }
            }
            else if (_swrFaultLatched)
            {
                // cmd-121b port: one "no fault" packet no longer clears; 3 s of no fault does.
                if (_swrNoFaultSinceUtc == DateTime.MinValue)
                    _swrNoFaultSinceUtc = DateTime.UtcNow;
                TryConfirmSwrClear(fromUser: false);
            }

            UpdateShowExternalSwrFace();
        });
    }

    private DateTime _swrLastReportUtc = DateTime.MinValue;
    private DateTime _swrNoFaultSinceUtc = DateTime.MinValue;
    private static readonly TimeSpan SwrClearConfirm = TimeSpan.FromSeconds(3);
    private bool _swrFaultDialogOpen;
    private bool _swrFaultAnnounced;

    private void SetSwrLatched(bool on)
    {
        _swrFaultLatched = on;
        _swrTxInhibited = on;
        OnPropertyChanged(nameof(SwrFaultShown));
    }

    /// <summary>
    /// Clear the latch only when the meter agrees: no fault for 3 s, or the meter has gone quiet
    /// (no report for 3 s: a dead meter cannot be reset). Runs on each no-fault report, on RESET
    /// and when the fault window is closed. Returns true when cleared.
    /// </summary>
    private bool TryConfirmSwrClear(bool fromUser)
    {
        if (!_swrFaultLatched) return true;
        var now = DateTime.UtcNow;
        bool quiet = _swrLastReportUtc == DateTime.MinValue || now - _swrLastReportUtc >= SwrClearConfirm;
        bool steadyClear = !SwrFault && _swrNoFaultSinceUtc != DateTime.MinValue && now - _swrNoFaultSinceUtc >= SwrClearConfirm;
        if (steadyClear || quiet)
        {
            SetSwrLatched(false);
            SwrFault = false;
            _swrFaultAnnounced = false;
            _swrNoFaultSinceUtc = DateTime.MinValue;
            MonitorTextBoxText(quiet
                ? " SWR fault cleared (meter quiet) — TX re-enabled"
                : " SWR fault cleared — TX re-enabled (stay RX until you key)");
            SwrStatusText = "SWR fault cleared";
            UpdateShowExternalSwrFace();
            return true;
        }
        if (fromUser)
            SwrStatusText = "Reset the SWR meter";
            LastServerMessage = "Reset the SWR meter (RF off, then RESET)";
        return false;
    }

    /// <summary>
    /// One SWR METER FAULT window per latch, never modal (cmd-121b port): MessageBox stacked one
    /// modal box per server message, ~20 on a flapping meter, and blocked RESET.
    /// </summary>
    private void ShowSwrFaultWindow(string text)
    {
        if (_swrFaultDialogOpen || _swrFaultAnnounced)
        {
            string brief = text.Replace("\r", "").Replace("\n", "  ");
            LastServerMessage = brief;
            MonitorTextBoxText(" SWR METER FAULT (window already shown): " + brief);
            return;
        }
        _swrFaultDialogOpen = true;
        _swrFaultAnnounced = true;
        var owner = Application.Current?.MainWindow;
        var ok = new System.Windows.Controls.Button { Content = "OK", Width = 80, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true, IsCancel = true };
        var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new System.Windows.Controls.TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 13 });
        panel.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "Turn RF off, then press RESET on the meter face (or the meter's own button).",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), FontSize = 11
        });
        panel.Children.Add(ok);
        var win = new Window
        {
            Title = "SWR METER FAULT",
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            MaxWidth = 460,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
        };
        if (owner != null && owner.IsLoaded) win.Owner = owner;
        ok.Click += (_, _) => win.Close();
        win.Closed += (_, _) =>
        {
            _swrFaultDialogOpen = false;
            TryConfirmSwrClear(fromUser: true);
        };
        win.Show();   // owned + non-modal: the main window and its RESET stay usable
    }

    private void UpdateShowExternalSwrFace()
    {
        // Direct WiFi listen (client UDP) and/or ms-sdr extended SWR path
        if (!SwrMeterSettings.Enabled && !_swrFromMsSdr)
        {
            ShowExternalSwrFace = false;
            return;
        }
        // Keep power face while fault latched even after force-RX (so RESET digital stays usable).
        // cmd-121 port: WSJT-X / CAT transmit (0xBC) shows the power face too.
        bool radioTx = PttOn || AutoTune || RadioState.IsTransmitting || TxSetByServer;
        ShowExternalSwrFace = SwrFault || _swrFaultLatched || SwrTxRf || radioTx;
    }

    /// <summary>HTTP reset to active profile meter IP (or last UDP source).</summary>
    public async Task ResetSwrFaultAsync()
    {
        // The meter resets only with no RF (cmd-121b port).
        if (PttOn) PttOn = false;
        if (TuneMode) TuneMode = false;
        // After the reset is sent, the meter's "no fault" reports clear the latch after 3 s;
        // check once more a little later and tell the user if the meter still holds the fault.
        _ = Task.Delay(TimeSpan.FromSeconds(4)).ContinueWith(_ => RunOnUi(() =>
        {
            if (!TryConfirmSwrClear(fromUser: true))
                MonitorTextBoxText(" SWR RESET: meter still reports a fault");
        }));
        // Meter state came from ms-sdr (0x0F): the meter talks to the server, which may be out
        // of the client's reach (remote / VPN / other subnet). Ask ms-sdr to reset it (0x2E).
        if (_radioService.IsConnected && _radioService.RadioSwrMeterViaServer)
        {
            bool sent = await _radioService.SendSwrMeterResetAsync();
            if (sent)
            {
                MonitorTextBoxText(" SWR RESET → via ms-sdr (0x2E)");
                SwrStatusText = "RESET sent to the meter via the server";
                return;
            }
            MonitorTextBoxText(" SWR RESET: 0x2E not sent, trying the meter directly");
        }
        // The active meter's IP as ms-sdr reports it (0x0F); the client has no meter boxes (2026-12-01).
        string ip = _radioService.RadioSwrMeterIp ?? "";
        if (string.IsNullOrWhiteSpace(ip))
            ip = _swrMeter.LastSourceIp ?? "";
        MonitorTextBoxText($" SWR RESET → {ip}");
        var (ok, msg) = await _swrMeter.ResetFaultAsync(ip);
        MonitorTextBoxText($" SWR RESET: {(ok ? "OK" : "FAIL")} — {msg}");
        SwrStatusText = msg;
    }

    private void RunOnUi(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d == null || d.CheckAccess())
            a();
        else
            d.BeginInvoke(a);
    }

    /// <summary>
    /// Restore the pre-FREQ-CAL mode before the client stops. A running AUTO/CHECK is not
    /// aborted; Stop tears the servers down. The mode sends get a short wait so they leave first.
    /// </summary>
    public void LeaveFreqCalForShutdown()
    {
        if (!_freqCalEntryHeld) return;
        LeaveFreqCalTab();
        System.Threading.Thread.Sleep(250);
    }

    public void Dispose()
    {
        _vmDisposing = true;
        try { LeaveFreqCalForShutdown(); } catch { /* ignore */ }
        StopClockTimer();
        if (_alcIdleTimer != null)
        {
            _alcIdleTimer.Stop();
            _alcIdleTimer = null;
        }
        try { _swrMeter.Dispose(); } catch { /* ignore */ }
        try { StopRemoteAf(closeWindow: true); } catch { /* ignore */ }
        try { RemotePhonesLauncher.StopAll(); } catch { /* ignore */ }
        try { RemoteAf?.Dispose(); } catch { /* ignore */ }
        try { RemoteCat?.Dispose(); } catch { /* ignore */ }
        RemoteAf = null;
        RemoteCat = null;
        _radioService.Stop();
    }
}

/// <summary>
/// One band row for Pwr Cal CALIBRATION STATUS / BAND SELECTION UI.
/// </summary>
public partial class PowerCalBandItem : ObservableObject
{
    public int BandNumber { get; set; }
    public string BandLabel { get; set; } = "";

    /// <summary>True when client-side status file marks this band calibrated.</summary>
    [ObservableProperty]
    private bool _isCalibrated;

    /// <summary>True when this band is selected in BAND SELECTION.</summary>
    [ObservableProperty]
    private bool _isSelected;
}
