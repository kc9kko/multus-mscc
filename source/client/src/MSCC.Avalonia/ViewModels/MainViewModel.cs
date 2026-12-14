using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MSCC.Avalonia.Controls;
using MSCC.Avalonia.Models;
using MSCC.Avalonia.RemoteAudio;
using MSCC.Avalonia.Services;
using MSCC.Avalonia.Skins;
using MSCC.Avalonia.Views;
using MsccDialog = MSCC.Avalonia.MsccDialog;
using MSCC.Core.Display;
using MSCC.Core.Logging;
using MSCC.Core.Protocol;
using MSCC.Core.Services;

namespace MSCC.Avalonia.ViewModels;

/// <summary>
/// Avalonia MSCC client — Windows-like shell.
/// Operate essentials: connect, spectrum, band/mode, power, PTT/TUN, AGC, AMP, CMP, MON, NB/NR/AN, filters.
/// </summary>
public partial class MainViewModel : ViewModelBase, IDisposable
{
    private static readonly long[] StepChoicesHz = { 10, 100, 1_000, 10_000, 100_000 };
    // Match WPF / Core index tables (button labels are short; list options match WPF wording)
    private static readonly string[] LowCutLabels = { "500", "300", "200", "100", "75" };
    private static readonly int[] LowCutHzValues = { 500, 300, 200, 100, 75 };
    private static readonly string[] HighCutLabels = { "5.5k", "4.0k", "3.0k", "2.7k", "2.4k", "1.4k", "1.0k" };
    private static readonly int[] HighCutHzValues = { 5500, 4000, 3000, 2700, 2400, 1400, 1000 };
    private static readonly string[] CwFilterLabels = { "1.8k", "400", "200" };
    private static readonly int[] CwFilterHzValues = { 1800, 400, 200 };
    private static readonly int[] CwWeightValues = { 25, 50, 75 };
    private static readonly int[] CwPitchValues = { 400, 600, 800, 1000 };

    private UdpRadioService? _radio;
    private bool _disposed;
    private int _packetsReceived;
    private int _panPacketsReceived;
    private int _keepAlivesReceived;
    private int _spectrumFrames;
    private int _spectrumFrameCounter;
    private long _frequencyHz;
    private long _vfoBFrequencyHz;
    private bool _deferUsbModeReport;
    private bool _fwRadioModelApplied;
    /// <summary>True after this connect has started its one startup tune.</summary>
    private bool _startupTuneSent;
    /// <summary>Mid-session illegal frequency already sent one band correction this episode.</summary>
    private bool _startupIllegalEpisodeSent;
    private bool? _audioBeforeDigU;
    private int _stepIndex = 2;
    /// <summary>0=Normal 800, 1=High 1600, 2=Max 3200. Sticky PAN_RESOLUTION.</summary>
    private int _panResolutionIndex = 2;
    /// <summary>WPF cmd-075 port: server spectrum smoothing 0..100 (0xDA), default 3.</summary>
    private int _spectrumSmoothing = 3;
    private int _lowCutIndex;
    private int _highCutIndex = 2;
    private int _cwFilterIndex;
    private bool _suppressPowerSend;
    private bool _syncingRfMirror;
    private bool _suppressTransmitCommands;
    /// <summary>True when keyer memory Play asserted PTT and should auto-release it.</summary>
    private bool _keyerPlayOwnsPtt;
    private CancellationTokenSource? _keyerPlayPttReleaseCts;
    private bool _suppressAmpCommand;
    private bool _suppressAlcCommand;
    private bool _suppressNbCommand;
    private bool _suppressNrCommand;
    private bool _suppressAnCommand;
    private bool _suppressCompressionCommand;
    private bool _suppressAgcCommand;
    private bool _suppressMonitorCommand;
    private bool _suppressDefaultFilterSend;
    private bool _suppressAudioSend;
    private bool _remoteTxGuard;
    private bool _suppressCwSend;
    private bool _suppressRitSend;
    private bool _suppressPowerCalSlider;
    private bool _suppressAmpCalSlider;
    private bool _suppressTxIqOffset;
    private bool _suppressRxIqOffset;
    private bool _suppressRxIqFreqTune;
    private int _powerCalPreviousReceivedStep;
    private int _powerCalPendingBand;
    private int _ampCalPendingBand;
    private long _rxIqBaseFreqHz;
    private int _rxIqBandMeters;
    private string _modeBeforeAmpCal = "USB";
    private string _modeBeforeTxIq = "USB";
    private bool _sessionCompressionOn;
    private string _modeBeforeTune = "USB";
    private string _modeBeforePowerCal = "USB";
    private bool _freqCalTabActive;
    private bool _freqCalHoldingCw;
    private bool _freqCalEntryHeld;
    private bool _freqCalRestorePending;
    private bool _freqCalResetPendingAuto;
    private bool _freqCalAbortDrainPending;
    private int _freqCalProgressSteps;
    private string _freqCalModeSaved = "";
    private int _freqCalFilterSaved;
    private int _freqCalPitchSaved;
    private bool _freqCalSavedVfoA = true;
    private DispatcherTimer? _freqCalAbortDrainTimer;
    private bool _serversOurs;
    private DateTime _serversLaunchedUtc;
    private Task? _serverStopTask;
    private bool _keepAliveGraceUsed;
    private bool _launchStartedThisConnect;
    private long _lastSavedVfoBHz = -1;
    private string _lastSavedVfoBMode = "";
    private bool _onGenBand;
    private int _genIndexProficio = 7; // USER
    private int _genIndexGeminus;
    private bool _suppressSettingsSave;
    private bool _suppressLastUsedSave;
    private bool _loadingAppearance;
    private DispatcherTimer? _settingsSaveTimer;
    private DispatcherTimer? _lastUsedSaveTimer;

    // FREQ CAL
    private bool _freqCalIsAuto;
    private int _lastCalDelta;
    private int _freqCalManualPpmLastSent = int.MinValue;
    private DateTime _freqCalManualPpmLastSendUtc = DateTime.MinValue;
    private DispatcherTimer? _freqCalManualPpmTimer;
    private const int FreqCalManualPpmMin = -100;
    private const int FreqCalManualPpmMax = 100;
    private const int FreqCalManualPpmMinIntervalMs = 300;

    private static readonly int[] CalBandNumbers = { 2200, 630, 160, 80, 60, 40, 30, 20, 17, 15, 12, 10 };
    // Same set/order as QRP CAL / AMP CAL (no radio-model filter).
    private static readonly int[] TxIqBandNumbers = { 2200, 630, 160, 80, 60, 40, 30, 20, 17, 15, 12, 10 };

    /// <summary>Proficio GEN: HF time/freq standards + USER.</summary>
    private static readonly (string Label, long Freq)[] GenOptionsProficio =
    {
        ("WWV1", 5_000_000L),
        ("WWV2", 10_000_000L),
        ("WWV3", 15_000_000L),
        ("WWV4", 20_000_000L),
        ("CHU1", 3_330_000L),
        ("CHU2", 7_850_000L),
        ("RWM", 9_996_000L),
        ("USER", 10_000_000L),
    };

    /// <summary>Geminus GEN: LF frequency-cal carriers.</summary>
    private static readonly (string Label, long Freq)[] GenOptionsGeminus =
    {
        ("198", 198_000L),
        ("660", 660_000L),
        ("880", 880_000L),
    };

    // ALC meter smoothing (match WPF rolling mean + idle zero)
    private readonly int[] _alcSampleRing = new int[8];
    private int _alcSampleIndex;
    private int _alcSampleCount;
    private DispatcherTimer? _alcIdleTimer;
    private const double AlcIdleTimeoutSeconds = 3.0;

    /// <summary>One-shot after Connect: ask if FW/Core is still unset.</summary>
    private DispatcherTimer? _identityAskTimer;
    private bool _identityAskPromptedThisConnect;
    private const double IdentityAskDelaySeconds = 2.5;
    /// <summary>A transverter report must not be written back to the server.</summary>
    private bool _suppressTransverterSend;

    private const int SpectrumRefreshDivisor = 1;   // 1.6.88: draw every frame (was 3: ~4 fps at 3200 bins, choppy)

    public MainViewModel()
    {
        string logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ClientSettingsStore.AppFolderName, "logs");
        DebugMonitor.Initialize(logDir);
        LogDirectory = logDir;
        LogFilePath = Path.Combine(logDir, "mscc.log");

        DebugMonitor.LogMessage += OnDebugLogMessage;

        Host = "127.0.0.1";
        RemotePortText = "8888";
        LocalPortText = "8889";
        StatusText = IdleStatusText();
        FrequencyMhzEdit = FormatMhz(_frequencyHz);
        FrequencyDisplayMhz = FormatMhz(_frequencyHz);
        VfoBDisplayMhz = FormatMhz(_vfoBFrequencyHz);
        StepLabel = FormatStep(StepChoicesHz[_stepIndex]);
        LowCutLabel = LowCutLabels[_lowCutIndex];
        HighCutLabel = HighCutLabels[_highCutIndex];
        CwFilterLabel = CwFilterLabels[_cwFilterIndex];
        ModeText = "";
        NotifyModeFlags();
        NotifyBandFlags();
        AppendLog($"MSCC-AV {AppVersion}");
        var migratedLines = AppDataMigration.TakePendingLog();
        if (migratedLines.Count > 0)
        {
            DebugMonitor.LogMessage -= OnDebugLogMessage;
            try
            {
                foreach (string migrated in migratedLines)
                    DebugMonitor.MonitorTextBoxText(migrated);
            }
            finally
            {
                DebugMonitor.LogMessage += OnDebugLogMessage;
            }

            foreach (string migrated in migratedLines)
                AppendLog(migrated);
        }
        AppendLog("PTT = TX (voice modes); TUN = TUNE + carrier. S/W opens pan settings.");
        AppendLog($"Log: {LogFilePath}");
        CwPitchLabel = CwPitchOptions[Math.Clamp(CwPitchIndex, 0, CwPitchOptions.Count - 1)];
        FavoriteBandFilter = "40m";
        InitPowerCalBandStatuses();
        InitAmpCalBandStatuses();
        EnsureTxIqBandItems();
        LoadClientSettings();

        StatusText = IdleStatusText();
        if (OperatingSystem.IsWindows())
            WindowsHost = new WindowsHostSettingsViewModel();
        if (!OperatingSystem.IsWindows())
            RefreshHostAudio();
        LoadFavoritesFromStore();
        AppendLog($"Settings: {ClientSettingsStore.StorePath}");
        AppendLog($"Favorites: {FavoritesStore.StorePath}");
        CoreVersionText = "—";
        FirmwareText = "—";
        SpectrumZoom = SpectrumDisplaySettings.Instance.ZoomFactor;
        SpectrumDisplaySettings.Instance.Changed += OnSpectrumSettingsChanged;
        AppearanceSettings.Instance.Changed += OnAppearanceSettingsChanged;
        SyncAppearanceUiFromSettings();
        SyncRfPowerFromMode();
        NotifyModeFlags();
    }

    private void OnSpectrumSettingsChanged()
    {
        double z = SpectrumDisplaySettings.Instance.ZoomFactor;
        if (Math.Abs(SpectrumZoom - z) > 0.01)
            SpectrumZoom = z;
        ScheduleSaveClientSettings();
    }

    private void OnAppearanceSettingsChanged()
    {
        if (_suppressSettingsSave) return;
        SyncAppearanceUiFromSettings();
        ScheduleSaveClientSettings();
    }

    private void SyncAppearanceUiFromSettings()
    {
        var a = AppearanceSettings.Instance;
        _loadingAppearance = true;
        SelectedUiBackground = a.UiBackground;
        SelectedUiPanel = a.UiPanel;
        SelectedUiButton = a.UiButton;
        SelectedUiAccent = a.UiAccent;
        UiBackgroundRgbText = a.UiBackgroundRgb;
        UiButtonRgbText = a.UiButtonRgb;
        UiPanelRgbText = UiChromeTheme.ToHex(a.ResolvePanel());
        UiAccentRgbText = UiChromeTheme.ToHex(a.ResolveAccent());
        if (UiChromeTheme.TryParseHex(a.UiBackgroundRgb, out byte br, out byte bg, out byte bb))
        {
            UiBgR = br; UiBgG = bg; UiBgB = bb;
        }
        if (UiChromeTheme.TryParseHex(a.UiButtonRgb, out byte fr, out byte fg, out byte fb))
        {
            UiBtnR = fr; UiBtnG = fg; UiBtnB = fb;
        }
        if (UiChromeTheme.TryParseHex(a.UiAccentRgb, out byte ar, out byte ag, out byte ab))
        {
            UiAccR = ar; UiAccG = ag; UiAccB = ab;
        }
        UiPanelListEnabled = !UiChromeTheme.IsCustom(a.UiBackground);
        ShowUiBackgroundRgb = UiChromeTheme.IsCustom(a.UiBackground);
        ShowUiButtonRgb = UiChromeTheme.IsCustom(a.UiButton);
        ShowUiAccentRgb = UiChromeTheme.IsCustom(a.UiAccent);
        _loadingAppearance = false;
    }

    partial void OnSpectrumZoomChanged(double value)
    {
        SpectrumDisplaySettings.Instance.SetZoomFactor(value);
    }

    // ----- Connection -----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRemoteAudioAllowed))]
    private string _host = "127.0.0.1";
    public ObservableCollection<string> RecentHosts { get; } = new() { "127.0.0.1" };

    private void RememberRecentHost(string? host)
    {
        ReplaceRecentHosts(ClientSettingsStore.NormalizeHostRecent(host, RecentHosts));
        ScheduleSaveClientSettings();
    }

    private void ReplaceRecentHosts(IReadOnlyList<string> hosts)
    {
        // Do not Clear() while ComboBox SelectedItem is TwoWay-bound to Host —
        // that sets SelectedItem=null and wipes Host (black empty box after Connect).
        string keep = Host;
        for (int i = RecentHosts.Count - 1; i >= 0; i--)
        {
            if (!hosts.Contains(RecentHosts[i]))
                RecentHosts.RemoveAt(i);
        }
        int insert = 0;
        foreach (string h in hosts)
        {
            int at = RecentHosts.IndexOf(h);
            if (at < 0)
                RecentHosts.Insert(insert, h);
            else if (at != insert)
                RecentHosts.Move(at, insert);
            insert++;
        }
        if (!string.IsNullOrWhiteSpace(keep) && Host != keep)
            Host = keep;
    }

    /// <summary>Remote UDP port as plain text (no spinner).</summary>
    [ObservableProperty] private string _remotePortText = "8888";
    /// <summary>Local pan RX port as plain text.</summary>
    [ObservableProperty] private string _localPortText = "8889";
    [ObservableProperty] private string _statusText = "Disconnected";
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _autoStart;
    [ObservableProperty] private bool _launchServers = true;

    // ----- Live radio display -----

    [ObservableProperty] private string _frequencyText = "—";
    [ObservableProperty] private string _frequencyMhzEdit = "0.000000";
    [ObservableProperty] private string _frequencyDisplayMhz = "0.000000";
    /// <summary>VFO A digits left of the Hz group, e.g. "14.074".</summary>
    [ObservableProperty] private string _vfoAMhzKhz = "0.000";
    /// <summary>VFO A last three digits (Hz).</summary>
    [ObservableProperty] private string _vfoAHz = "000";
    /// <summary>PowerSDR band text for VFO A. Blank at 0 Hz.</summary>
    [ObservableProperty] private string _vfoABandText = "";
    [ObservableProperty] private string _modeText = "";
    [ObservableProperty] private string _smeterText = "—";
    /// <summary>S-meter needle, fractional S units 0–15 (cmd-073). Drives analog face.</summary>
    [ObservableProperty] private double _sMeter;
    [ObservableProperty] private bool _smeterHold = true;
    [ObservableProperty] private bool _smeterPeak;
    /// <summary>cmd-070: last S-meter report in whole dBm.</summary>
    [ObservableProperty] private int _sMeterDbm = -130;
    /// <summary>cmd-070: S-meter readout shows dBm instead of S units. Persisted SMETER_DBM.</summary>
    [ObservableProperty] private bool _smeterShowDbm;

    // ── External WiFi SWR meter (WPF 11.x port) ─────────────────────────
    private bool _swrMeterOffNoted;
    private bool _swrFaultLatched;
    private bool _swrTxInhibited;
    /// <summary>True after a meter packet relayed by ms-sdr. The Settings box does not clear this while a fault is latched.</summary>
    private bool _swrFromMsSdr;
    /// <summary>An SWR fault window is on screen. Further fault messages do not open another.</summary>
    private bool _swrFaultDialogOpen;
    /// <summary>This latch already had its one popup. Cleared only by a confirmed meter clear.</summary>
    private bool _swrFaultAnnounced;
    /// <summary>Latest fault bit from the active meter.</summary>
    private bool _swrMeterReportsFault;
    /// <summary>UTC of the latest active-meter report. Default means none yet.</summary>
    private DateTime _swrMeterReportUtc;
    private int _swrClearStreak;
    private DateTime _swrClearStreakStartUtc;
    /// <summary>The "still latched, not sending PTT off again" line is logged once per latch.</summary>
    private bool _swrFaultHoldLogged;
    private const int SwrClearReports = 3;
    private static readonly TimeSpan SwrClearSpan = TimeSpan.FromSeconds(3);
    private const string SwrResetStatus = "Reset the SWR meter";
    private const string SwrMeterOffWarning =
        "Server mscc.ini has SWR_METER=0: ms-sdr will not watch the meter and MSCC will not trip on high SWR.";

    [ObservableProperty] private double _swrValue = 1.0;
    [ObservableProperty] private double _swrForwardWatts;
    [ObservableProperty] private double _swrReflectedWatts;
    [ObservableProperty] private bool _swrFault;
    [ObservableProperty] private double _swrThreshold = 2.0;
    [ObservableProperty] private bool _swrTxRf;

    /// <summary>
    /// TX / fault power face on the analog meter (FWD dial 0–10). Shown when the Settings box is ticked
    /// or ms-sdr is relaying a meter, and (PTT, TUN, server/CAT TX, RF, or a latched fault). Stays true on a fault so RESET remains available.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MeterCaption))]
    private bool _showExternalSwrFace;

    /// <summary>Caption under the analog meter: S-METER, FWD / SWR, or SWR FAULT.</summary>
    public string MeterCaption =>
        !ShowExternalSwrFace ? "S-METER" : (SwrFaultShown ? "SWR FAULT" : "FWD / SWR");

    /// <summary>Red RESET stays for the whole latch, not only while the latest packet says fault.</summary>
    public bool SwrFaultShown => SwrFault || _swrFaultLatched;

    partial void OnSwrFaultChanged(bool value)
    {
        OnPropertyChanged(nameof(MeterCaption));
        OnPropertyChanged(nameof(SwrFaultShown));
    }

    /// <summary>Relayed meter packet (ms-sdr 0x0B/0x0C/0x0D/0x0F). Applied whether or not the Settings box is ticked.</summary>
    private void OnRadioSwrMeterReported(SwrMeterReading r)
    {
        _swrFromMsSdr = true;
        ApplySwrReading(r);
    }

    private void OnServerErrorReported(string text)
    {
        LastServerMessage = text;
        AppendLog("Server message: " + text);
        if (text.StartsWith("SWR METER FAULT", StringComparison.OrdinalIgnoreCase))
        {
            var latch = CurrentSwrLatch();
            var reading = SwrFaultPolicy.OnReading(latch, fault: true);
            ApplySwrFaultDecision(reading);
            if (_swrMeterReportUtc == default)
            {
                _swrMeterReportsFault = true;
                _swrMeterReportUtc = DateTime.UtcNow;
                _swrClearStreak = 0;
            }

            var popup = SwrFaultPolicy.OnServerFault(CurrentSwrLatch());
            if (!popup.OpenPopup)
            {
                StatusText = SwrFaultStatusLine(text);
                UpdateShowExternalSwrFace();
                return;
            }

            _swrFaultDialogOpen = true;
            _swrFaultAnnounced = true;
            UpdateShowExternalSwrFace();
            _ = ShowSwrFaultDialogAsync(text);
            return;
        }

        _ = MsccDialog.AlertAsync(text, "MSCC server message");
    }

    private async Task ShowSwrFaultDialogAsync(string text)
    {
        try
        {
            await MsccDialog.AlertNonModalAsync(text, "SWR METER FAULT").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog("SWR fault dialog: " + ex.Message);
        }

        _swrFaultDialogOpen = false;
        OnSwrFaultDialogClosed();
    }

    /// <summary>First line plus the SWR/FWD/REF line, for the status line when the popup is not opened again.</summary>
    private static string SwrFaultStatusLine(string text)
    {
        string normalized = text.Replace(" | ", "\n");
        string[] parts = normalized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return text.Trim();
        if (parts.Length == 1)
            return parts[0];
        return parts[0] + " " + parts[1];
    }

    private void OnSwrFaultDialogClosed()
    {
        _swrFaultDialogOpen = false;
        TryReleaseSwrFault();
    }

    private void ApplySwrReading(SwrMeterReading r)
    {
        SwrValue = r.Swr;
        SwrForwardWatts = r.ForwardWatts;
        SwrReflectedWatts = r.ReflectedWatts;
        SwrThreshold = r.SwrThreshold > 0 ? r.SwrThreshold : 2.0;
        SwrTxRf = r.Tx;

        NoteSwrMeterReport(r);
        SwrFault = r.Fault;

        var decision = SwrFaultPolicy.OnReading(CurrentSwrLatch(), r.Fault);
        if (decision.ForceRx || decision.LogHold)
            ApplySwrFaultDecision(decision);
        else if (!r.Fault && IsSwrClearConfirmed())
            ReleaseSwrFault();

        UpdateShowExternalSwrFace();
    }

    private SwrFaultPolicy.Latch CurrentSwrLatch() =>
        new(_swrFaultLatched, _swrFaultAnnounced, _swrFaultDialogOpen);

    /// <summary>One force-RX per latch. The Settings meter box is not an input.</summary>
    private void ApplySwrFaultDecision(SwrFaultPolicy.ReadingDecision decision)
    {
        if (decision.ForceRx)
            ForceSwrRxOnce();
        else if (decision.LogHold)
            NoteSwrFaultHold();
    }

    private void ForceSwrRxOnce()
    {
        _swrFaultLatched = true;
        _swrTxInhibited = true;
        _swrFromMsSdr = true;
        RaiseSwrFaultShown();
        try
        {
            if (PttOn) PttOn = false;
            if (TuneMode) TuneMode = false;
            if (_radio != null)
                _ = _radio.SetTransmitAsync(false);
        }
        catch { /* ignore */ }
        AppendLog("SWR FAULT — forced RX / PTT off (reset meter when RF is low)");
    }

    private void NoteSwrFaultHold()
    {
        if (_swrFaultHoldLogged)
            return;
        _swrFaultHoldLogged = true;
        AppendLog("SWR fault still latched — TX stays off (not sending PTT off again)");
    }

    private void NoteSwrMeterReport(SwrMeterReading r)
    {
        DateTime when = r.Utc == default ? DateTime.UtcNow : r.Utc;
        _swrMeterReportsFault = r.Fault;
        _swrMeterReportUtc = when;
        if (r.Fault)
        {
            _swrClearStreak = 0;
            _swrClearStreakStartUtc = default;
            return;
        }

        if (_swrClearStreak == 0)
            _swrClearStreakStartUtc = when;
        _swrClearStreak++;
    }

    /// <summary>fault=0 for 3 seconds and at least 3 reports in a row.</summary>
    private bool IsSwrClearConfirmed()
        => !_swrMeterReportsFault
           && _swrClearStreak >= SwrClearReports
           && _swrClearStreakStartUtc != default
           && _swrMeterReportUtc - _swrClearStreakStartUtc >= SwrClearSpan;

    /// <summary>The active meter has gone quiet. A report that just arrived is not offline.</summary>
    private bool IsSwrMeterOffline()
        => _swrMeterReportUtc != default
           && DateTime.UtcNow - _swrMeterReportUtc >= SwrClearSpan;

    private void ReleaseSwrFault()
    {
        bool wasHeld = _swrFaultLatched || _swrTxInhibited || _swrFaultAnnounced || SwrFault;
        _swrFaultLatched = false;
        _swrTxInhibited = false;
        _swrFaultAnnounced = false;
        _swrFaultHoldLogged = false;
        _swrClearStreak = 0;
        _swrClearStreakStartUtc = default;
        _swrMeterReportsFault = false;
        if (SwrFault)
            SwrFault = false;
        else
            RaiseSwrFaultShown();
        if (wasHeld)
            AppendLog("SWR fault cleared -- TX re-enabled");
        UpdateShowExternalSwrFace();
    }

    /// <summary>Dialog close and RESET. Does not open a dialog. A single fault=0 is not enough.</summary>
    private void TryReleaseSwrFault()
    {
        if (IsSwrClearConfirmed() || IsSwrMeterOffline())
        {
            ReleaseSwrFault();
            return;
        }

        if (_swrMeterReportsFault || _swrFaultLatched)
        {
            _swrTxInhibited = true;
            StatusText = SwrResetStatus;
        }
    }

    private void RaiseSwrFaultShown()
    {
        OnPropertyChanged(nameof(SwrFaultShown));
        OnPropertyChanged(nameof(MeterCaption));
    }

    private void UpdateShowExternalSwrFace()
    {
        ShowExternalSwrFace = SwrFaultPolicy.ShowFace(
            _swrFromMsSdr,
            SwrFaultShown,
            SwrTxRf,
            PttOn,
            TuneMode,
            TxSetByServer);
    }

    /// <summary>RESET goes to the meter through ms-sdr (0x2E). The meter clears only with no RF, and only a confirmed clear releases TX.</summary>
    internal async Task ResetSwrFaultAsync()
    {
        if (PttOn) PttOn = false;
        if (TuneMode) TuneMode = false;
        if (_radio != null && IsConnected)
        {
            try { await _radio.SetTransmitAsync(false).ConfigureAwait(true); }
            catch { /* still ask the meter to reset */ }
        }

        if (_radio != null && IsConnected)
        {
            bool sent = await _radio.SendSwrMeterResetAsync().ConfigureAwait(true);
            AppendLog(sent
                ? "SWR RESET -> via ms-sdr (0x2E)"
                : "SWR RESET: 0x2E not sent");
        }

        TryReleaseSwrFault();
        if (_swrFaultLatched || _swrMeterReportsFault)
            StatusText = SwrResetStatus;
    }

    /// <summary>Server launch only: SWR_METER_TO_GUI=1 and an empty SWR_METER_IP in the server mscc.ini.</summary>
    private void ClearWindowsSwrIniIp()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var wrote = WindowsSwrIniSync.Apply(null);
        AppendLog(wrote.Message);
        if (wrote.SwrMeterOff)
            NoteSwrMeterOff();
        else if (wrote.Ok)
            _swrMeterOffNoted = false;
    }


    private void NoteSwrMeterOff()
    {
        if (_swrMeterOffNoted)
            return;
        _swrMeterOffNoted = true;
        AppendLog(SwrMeterOffWarning);
    }
    [ObservableProperty] private string _alcText = "—";
    /// <summary>ALC meter 0–100 (smoothed). Drives analog face.</summary>
    [ObservableProperty] private double _alcValue;
    [ObservableProperty] private bool _alcHold = true;
    [ObservableProperty] private bool _alcPeak;
    [ObservableProperty] private string _coreVersionText = "—";
    [ObservableProperty] private string _firmwareText = "—";
    /// <summary>Server transverter on/off. No control. A report is stored and not echoed.</summary>
    [ObservableProperty] private bool _transverterOn;
    [ObservableProperty] private string _bandText = "—";
    [ObservableProperty] private string _stepLabel = "1 kHz";
    [ObservableProperty] private string _lowCutLabel = "500";
    [ObservableProperty] private string _highCutLabel = "2.7k";
    [ObservableProperty] private string _cwFilterLabel = "1.8k";
    [ObservableProperty] private string _packetStatsText = "Pkts 0 | KA 0 | Spec 0";
    [ObservableProperty] private string _logDirectory = "";
    [ObservableProperty] private string _logFilePath = "";
    [ObservableProperty] private SpectrumUpdate? _currentSpectrum;
    [ObservableProperty] private string _vfoBDisplayMhz = "0.000000";
    /// <summary>VFO B digits left of the Hz group, e.g. "14.074".</summary>
    [ObservableProperty] private string _vfoBMhzKhz = "0.000";
    /// <summary>VFO B last three digits (Hz).</summary>
    [ObservableProperty] private string _vfoBHz = "000";
    /// <summary>PowerSDR band text for VFO B. Blank at 0 Hz.</summary>
    [ObservableProperty] private string _vfoBBandText = "";
    [ObservableProperty] private string _vfoBModeText = "";
    [ObservableProperty] private bool _useVfoA = true;
    /// <summary>User split: receive on VFO A, transmit on VFO B. Not saved. FM offset lights the button through SplitDisplayOn.</summary>
    [ObservableProperty] private bool _splitOn;

    // ----- Audio (phones / digital paths) -----

    [ObservableProperty] private int _pVolume = 50;
    [ObservableProperty] private int _pMicGain = 40;
    [ObservableProperty] private int _dVolume = 50;
    [ObservableProperty] private int _dMicGain = 40;
    /// <summary>false = Phones/operator (P), true = Digital/VAC (D).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioPathButtonText))]
    [NotifyPropertyChangedFor(nameof(IsPhonesAudio))]
    private bool _isDigitalAudio;
    /// <summary>This PC is the operator seat. Remote window Path selects R-Phones (2) vs R-Digital (3).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioPathButtonText))]
    [NotifyPropertyChangedFor(nameof(DigitalControlsEnabled))]
    [NotifyPropertyChangedFor(nameof(LocalAudioPathEnabled))]
    private bool _remoteAudio;
    /// <summary>Remote AF Path Digital (independent of local IsDigitalAudio).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AudioPathButtonText))]
    private bool _remoteDigitalAudio;
    public bool IsPhonesAudio => !IsDigitalAudio;
    public bool DigitalControlsEnabled => IsConnected && !RemoteAudio;
    /// <summary>Main Phones/Digital are not selectable while Remote (exit via Remote only).</summary>
    public bool LocalAudioPathEnabled => !RemoteAudio;

    internal static bool IsLocalHost(string? host)
    {
        string ip = (host ?? "").Trim();
        if (string.IsNullOrEmpty(ip))
            return false;
        if (ip.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return true;

        // 1.6.91: this computer's own name (proficio, proficio.local) counts as local too.
        // No DNS lookup here (it could block the UI): compare names only.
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

        // 1.6.91: this computer's own network address (e.g. 192.168.12.199) counts as local,
        // so Remote Audio can't open the CAT port that the local ms-sdr already has open.
        try
        {
            foreach (var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.Equals(addr))
                        return true;
                }
            }
        }
        catch { /* not local by address */ }
        return false;
    }

    /// <summary>Remote seat only when Connect-only to another host (not this PC).</summary>
    public bool IsRemoteAudioAllowed
    {
        get
        {
            string ip = (Host ?? "").Trim();
            if (string.IsNullOrEmpty(ip))
                return false;
            return !IsLocalHost(ip);
        }
    }

    /// <summary>Remote button tip. Same text on Windows and Linux.</summary>
    public string RemoteAudioTip =>
        "This PC is the operator. Opens the audio window (Path Phones/Digital there). Disabled if Server is this PC (local servers own audio and CAT). Exit Remote here — main Phones/Digital stay locked until then.";

    /// <summary>Windows audio and COM card. Null on Linux, where mscc-init stays.</summary>
    public WindowsHostSettingsViewModel? WindowsHost { get; private set; }

    /// <summary>Linux SETTINGS card. Hidden on Windows, where the audio and COM card replaces it.</summary>
    public bool ShowMsccInitCard => !OperatingSystem.IsWindows();

    public bool LaunchOptionEnabled => IsLocalHost(Host) && !IsConnected && !IsBusy;
    public bool AutoOptionEnabled => !IsBusy;

    private string IdleStatusText() =>
        LaunchServers && IsLocalHost(Host)
            ? "Disconnected — press Connect (servers start automatically)."
            : "Disconnected — MSCC Start, then Connect.";

    private void RefreshIdleStatusText()
    {
        if (IsConnected || IsBusy)
            return;
        string t = StatusText ?? "";
        if (t == "Disconnected — press Connect (servers start automatically)." ||
            t == "Disconnected — MSCC Start, then Connect.")
            StatusText = IdleStatusText();
    }
    [ObservableProperty] private bool _remoteMonitorAtRadio;
    [ObservableProperty] private int _remotePlayVolume = 80;
    [ObservableProperty] private int _remoteMicVolume = 80;
    /// <summary>Remote Digital MSA1 TX drive (0–100). Separate from phones REMOTE_MIC_VOL.</summary>
    [ObservableProperty] private int _remoteDigitalMicVolume = 100;
    [ObservableProperty] private bool _remotePlayMute;
    [ObservableProperty] private bool _remoteEqEnabled;
    [ObservableProperty] private float _remoteEqLowDb;
    [ObservableProperty] private float _remoteEqMidDb;
    [ObservableProperty] private float _remoteEqHighDb;
    [ObservableProperty] private int _remotePlayDeviceIndex = -1;
    [ObservableProperty] private int _remoteMicDeviceIndex = -1;
    // Saved by name ("Name|HostApi"), Phones and Digital separately.
    [ObservableProperty] private string _remotePlayDeviceName = "";
    [ObservableProperty] private string _remoteMicDeviceName = "";
    [ObservableProperty] private string _remoteDigiPlayDeviceName = "";
    [ObservableProperty] private string _remoteDigiMicDeviceName = "";
    partial void OnRemotePlayDeviceIndexChanged(int value) => ScheduleSaveClientSettings();
    partial void OnRemoteMicDeviceIndexChanged(int value) => ScheduleSaveClientSettings();
    partial void OnRemotePlayDeviceNameChanged(string value) => ScheduleSaveClientSettings();
    partial void OnRemoteMicDeviceNameChanged(string value) => ScheduleSaveClientSettings();
    partial void OnRemoteDigiPlayDeviceNameChanged(string value) => ScheduleSaveClientSettings();
    partial void OnRemoteDigiMicDeviceNameChanged(string value) => ScheduleSaveClientSettings();

    internal RemoteAfEngine? RemoteAf { get; private set; }
    internal IRemoteCat? RemoteCat { get; private set; }
    public event Action<string>? RemoteAfLog;
    private Views.RemoteAfWindow? _remoteAfWindow;
    private System.Net.IPAddress? _lastRemoteRxHost;
    private bool _remoteRxSent;
    [ObservableProperty] private int _ritOffset;
    [ObservableProperty] private bool _ritOn;
    [ObservableProperty] private double _spectrumZoom = 1;

    // ----- CW tab -----
    [ObservableProperty] private int _cwKeyerMode = 1; // IAMBIC-A
    [ObservableProperty] private int _cwSpacing;
    [ObservableProperty] private int _cwPaddle;
    [ObservableProperty] private int _cwWeightIndex = 1; // 50
    [ObservableProperty] private int _cwPitchIndex = 1; // 600Hz
    [ObservableProperty] private int _cwHold = 100;
    [ObservableProperty] private bool _cwQsk;
    [ObservableProperty] private bool _cwPhones;
    // Keyer CQ memory (4 slots × 48 chars) — text is client sticky; radio after R
    [ObservableProperty] private string _keyerMem0 = "";
    [ObservableProperty] private string _keyerMem1 = "";
    [ObservableProperty] private string _keyerMem2 = "";
    [ObservableProperty] private string _keyerMem3 = "";
    [ObservableProperty] private bool _keyerMemBusy;
    [ObservableProperty] private string _keyerMemStatus = "";

    /// <summary>
    /// External electronic keyer / legacy radio → mscc.ini PROFICIO-MKII=0.
    /// Default false (MKII). Applied when ms-sdr starts; flip while connected needs reconnect/restart.
    /// </summary>
    [ObservableProperty] private bool _externalElectronicKeyer;

    /// <summary>PIC keyer CW controls enabled when not in external/legacy mode.</summary>
    public bool PicKeyerControlsEnabled => !ExternalElectronicKeyer;

    /// <summary>CQ memory panel: not busy and not legacy external keyer.</summary>
    public bool KeyerMemPanelEnabled => !KeyerMemBusy && !ExternalElectronicKeyer;

    partial void OnKeyerMemBusyChanged(bool value) => OnPropertyChanged(nameof(KeyerMemPanelEnabled));

    // ----- RX/TX power banks (wired to Core when connected) -----
    [ObservableProperty] private int _tunePowerPercent = 25;
    [ObservableProperty] private int _cwPowerPercent = 40;
    [ObservableProperty] private int _ssbPowerPercent = 50;
    [ObservableProperty] private int _amCarrierPercent = 30;
    [ObservableProperty] private int _fmPowerPercent = 50;
    /// <summary>Right-rail mirror of the active mode's power bank.</summary>
    [ObservableProperty] private int _rfPower = 50;

    [ObservableProperty] private int _compression;
    [ObservableProperty] private bool _compressionOn;
    [ObservableProperty] private int _agcFastRelease = 50;
    /// <summary>0=SLOW, 1=MED, 2=FAST (WPF AgcLevel).</summary>
    [ObservableProperty] private int _agcLevel;
    [ObservableProperty] private string _agcButtonText = "SLO";
    /// <summary>When true, new Core log lines are not added to the UI list (file still logs).</summary>
    [ObservableProperty] private bool _logUiPaused;
    [ObservableProperty] private bool _nbOn;
    /// <summary>NB pulse width (µs), 50–510; default 200 (as WPF 11.10).</summary>
    [ObservableProperty] private int _nbPulse = 200;
    /// <summary>NB threshold (0x82). recv 3.152: 1 = 8x the band level .. 1000 = 4x. Offered as
    /// Low 1 (8x) / Med 500 (6x) / High 750 (5x), as WPF 11.10.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NbLowSelected))]
    [NotifyPropertyChangedFor(nameof(NbMedSelected))]
    [NotifyPropertyChangedFor(nameof(NbHighSelected))]
    private int _nbThreshold = NbThresholdMed;
    public const int NbThresholdLow = 1;
    public const int NbThresholdMed = 500;
    public const int NbThresholdHigh = 750;
    /// <summary>0 = Low, 1 = Med, 2 = High: nearest of the three to NbThreshold.</summary>
    public int NbLevelIndex => NbThreshold < 250 ? 0 : NbThreshold < 625 ? 1 : 2;
    public bool NbLowSelected => NbLevelIndex == 0;
    public bool NbMedSelected => NbLevelIndex == 1;
    public bool NbHighSelected => NbLevelIndex == 2;
    [ObservableProperty] private bool _nrOn;
    /// <summary>NR level (0xA3) while NR is on: Low 15 / Med 50 / High 85 (as WPF 11.10).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NrLowSelected))]
    [NotifyPropertyChangedFor(nameof(NrMedSelected))]
    [NotifyPropertyChangedFor(nameof(NrHighSelected))]
    private int _nrLevel = NrLevelMed;
    public const int NrLevelLow = 15;
    public const int NrLevelMed = 50;
    public const int NrLevelHigh = 85;
    public int NrLevelIndex => NrLevel < 33 ? 0 : NrLevel < 68 ? 1 : 2;
    public bool NrLowSelected => NrLevelIndex == 0;
    public bool NrMedSelected => NrLevelIndex == 1;
    public bool NrHighSelected => NrLevelIndex == 2;

    [RelayCommand] private void NbLow() => NbThreshold = NbThresholdLow;
    [RelayCommand] private void NbMed() => NbThreshold = NbThresholdMed;
    [RelayCommand] private void NbHigh() => NbThreshold = NbThresholdHigh;
    [RelayCommand] private void NrLow() => NrLevel = NrLevelLow;
    [RelayCommand] private void NrMed() => NrLevel = NrLevelMed;
    [RelayCommand] private void NrHigh() => NrLevel = NrLevelHigh;

    /// <summary>PADDLE checkbox: Farnsworth on the paddles (0x9D). ms-sdr keeps it in cw.ini and
    /// reports it at connect; ticking it sends 0x9D (not stored in the client).</summary>
    [ObservableProperty] private bool _cwPaddleFarnsworth;
    private bool _suppressPaddleFarnsCommand;

    partial void OnCwPaddleFarnsworthChanged(bool value)
    {
        if (_suppressPaddleFarnsCommand || ExternalElectronicKeyer || _radio == null || !IsConnected) return;
        _ = _radio.SetPaddleFarnsworthAsync(value);
        AppendLog($"Paddle Farnsworth set: {(value ? "ON" : "OFF")} (0x9D)");
    }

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

    /// <summary>Last ms-sdr server message (0x0B/0x30).</summary>
    [ObservableProperty] private string _lastServerMessage = "";

    private bool _firmwareUpdateWarned;

    /// <summary>0x2D with no store = radio firmware without the calibration store. Once per run.</summary>
    private void WarnFirmwareUpdate()
    {
        if (_firmwareUpdateWarned) return;
        _firmwareUpdateWarned = true;
        AppendLog("Radio firmware has no calibration store: firmware update required");
        _ = MsccDialog.AlertAsync(
            "RADIO FIRMWARE UPDATE REQUIRED\n\n" +
            "This version of MSCC stores calibration in the radio.\n" +
            "The radio's firmware is too old to do that.\n\n" +
            "Update the radio firmware (package mscc-firmware, or the\n" +
            "PSoC Firmware / Black Pill Firmware folders of the Windows install).\n\n" +
            "Minimum firmware:\n" +
            "  Black Pill 3.14\n" +
            "  Proficio Legacy 1.236,  MKII PTT 3.243,  MKII ATU 4.244\n" +
            "  Geminus MKII 2.153,  Geminus Legacy 5.153\n" +
            "  Ultimus Legacy 6.236,  MKII ATU 7.244,  MKII PTT 8.243\n\n" +
            "Until then MSCC uses the calibration files on this computer.");
    }

    /// <summary>RX IQ RESET ALL (hard): 0 / 0 on all bands, files + radio (0x2F).</summary>
    [RelayCommand]
    private Task HardResetRxIqAsync() => HardCalResetAsync(MSCC.Core.Protocol.Opcodes.CAL_RESET_RX_IQ,
        "THIS RESETS ALL RX I/Q VALUES TO FACTORY VALUES (NO CORRECTION) ON EVERY BAND.",
        "CALIBRATED TO FACTORY VALUES");

    /// <summary>QRP CAL RESET ALL (hard): factory QRP power table, files + radio (0x2F).</summary>
    [RelayCommand]
    private Task HardResetPowerCalAsync() => HardCalResetAsync(MSCC.Core.Protocol.Opcodes.CAL_RESET_POWER,
        "THIS RESETS THE QRP POWER CALIBRATION TO FACTORY VALUES ON EVERY BAND.",
        "CALIBRATED TO FACTORY VALUES");

    /// <summary>AMP CAL RESET ALL (hard): amplifier cal cleared (-99) on all bands, host only (0x2F).</summary>
    [RelayCommand]
    private Task HardResetAmpCalAsync() => HardCalResetAsync(MSCC.Core.Protocol.Opcodes.CAL_RESET_AMP,
        "THIS CLEARS THE AMPLIFIER CALIBRATION ON EVERY BAND (NOT CALIBRATED).",
        "AMPLIFIER CALIBRATION CLEARED");

    /// <summary>Hard reset = host files AND radio (ms-sdr 3.197+). Yes/No first, then OK only.</summary>
    private async Task HardCalResetAsync(byte kind, string question, string done)
    {
        if (_radio == null || !IsConnected)
        {
            await MsccDialog.AlertAsync("Start MSCC (connect to the servers) first.").ConfigureAwait(true);
            return;
        }
        if (PowerCalTxOn || AmpCalTxOn || TxIqTxOn || PowerCalCalibrating || AmpCalCalibrating)
        {
            await MsccDialog.AlertAsync("Turn TX OFF and stop calibrating before reset.").ConfigureAwait(true);
            return;
        }
        if (!await MsccDialog.ConfirmAsync(question + "\nARE YOU SURE YOU WANT TO CONTINUE?").ConfigureAwait(true))
            return;
        _ = _radio.SendCalResetAllAsync(kind);
        AppendLog($"Hard calibration reset sent (0x2F, kind {kind})");
        if (kind == MSCC.Core.Protocol.Opcodes.CAL_RESET_AMP)
        {
            foreach (var item in AmpCalBandStatuses) SetAmpCalBandCalibrated(item.BandNumber, false);
        }
        else if (kind == MSCC.Core.Protocol.Opcodes.CAL_RESET_POWER && !_radioCalHasStore)
        {
            foreach (var item in PowerCalBandStatuses) SetPowerCalBandCalibrated(item.BandNumber, false);
        }
        await MsccDialog.AlertAsync(done).ConfigureAwait(true);
    }
    [ObservableProperty] private bool _anOn;
    [ObservableProperty] private bool _monitorOn;
    [ObservableProperty] private int _cwSpeed = 20;
    /// <summary>Farnsworth memory-play text WPM (0x76). 0=Off; 5–60.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CwMemTextWpmLabel))]
    private int _cwMemTextWpm;
    [ObservableProperty] private string _cwPitchLabel = "600Hz";
    [ObservableProperty] private string _proficioTempText = "— °C";
    [ObservableProperty] private string _paTempText = "— °C";
    [ObservableProperty] private string _paCurrentText = "— mA";
    [ObservableProperty] private string _clientVersionText = AppVersion;

    /// <summary>Client version from the build (csproj &lt;Version&gt;), e.g. "1.6.86".</summary>
    internal static readonly string AppVersion = ReadAppVersion();

    private static string ReadAppVersion()
    {
        var asm = typeof(MainViewModel).Assembly;
        string? v = System.Reflection.CustomAttributeExtensions
            .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(asm)?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(v))
            v = asm.GetName().Version?.ToString(3);
        if (string.IsNullOrWhiteSpace(v))
            return "?";
        int plus = v.IndexOf('+');   // drop "+<git hash>" the SDK may add
        return plus > 0 ? v[..plus] : v;
    }
    [ObservableProperty] private bool _alcOn = true;
    /// <summary>AMP / QRO path (PA bypass). Red when on (WPF).</summary>
    [ObservableProperty] private bool _ampOn;

    /// <summary>PTT latched (CMD_SET_TX_ON).</summary>
    [ObservableProperty] private bool _pttOn;

    /// <summary>TUN latched — TUNE mode + rig tune (antenna tune carrier).</summary>
    [ObservableProperty] private bool _tuneMode;

    /// <summary>Server owns TX via 0xBC — disables user PTT/TUN.</summary>
    [ObservableProperty] private bool _txSetByServer;

    // Mode latch flags for UI
    [ObservableProperty] private bool _modeIsUsb;
    [ObservableProperty] private bool _modeIsLsb;
    [ObservableProperty] private bool _modeIsCw;
    [ObservableProperty] private bool _modeIsAm;
    [ObservableProperty] private bool _modeIsDigU;
    [ObservableProperty] private bool _modeIsFm;
    /// <summary>FM: checked = no TX offset (simplex). Unchecked = VFO-B = A−100 kHz + split.</summary>
    [ObservableProperty] private bool _fmSimplex;
    private long _fmSavedVfoBHz;
    private string _fmSavedVfoBMode = "USB";
    private bool _fmOffsetSnapshotValid;
    private const long FmTxOffsetHz = 100_000;

    // Main band-bar latch (selected under pointer stays highlighted)
    [ObservableProperty] private bool _bandIs2200;
    [ObservableProperty] private bool _bandIs630;
    [ObservableProperty] private bool _bandIs160;
    [ObservableProperty] private bool _bandIs80;
    [ObservableProperty] private bool _bandIs60;
    [ObservableProperty] private bool _bandIs40;
    [ObservableProperty] private bool _bandIs30;
    [ObservableProperty] private bool _bandIs20;
    [ObservableProperty] private bool _bandIs17;
    [ObservableProperty] private bool _bandIs15;
    [ObservableProperty] private bool _bandIs12;
    [ObservableProperty] private bool _bandIs10;
    [ObservableProperty] private bool _bandIsGen;

    public ObservableCollection<string> LogLines { get; } = new();

    // RX/TX tab default filter lists (WPF wording)
    public ObservableCollection<string> LowCutOptions { get; } = new()
        { "500Hz", "300Hz", "200Hz", "100Hz", "75Hz" };
    public ObservableCollection<string> HighCutOptions { get; } = new()
        { "5.5KHz", "4.0KHz", "3.0KHz", "2.7KHz", "2.4KHz" };
    public ObservableCollection<string> CwFilterOptions { get; } = new()
        { "1.8KHz", "400Hz", "200Hz" };
    public ObservableCollection<string> TxOptions { get; } = new()
        { "2.4KHz", "2.7KHz", "3.0KHz", "5.5KHz" };
    public ObservableCollection<string> AgcOptions { get; } = new()
        { "SLOW", "MED", "FAST" };

    public ObservableCollection<string> CwKeyerModeOptions { get; } = new()
        { "STRAIGHT", "IAMBIC-A", "IAMBIC-B" };
    public ObservableCollection<string> CwSpacingOptions { get; } = new()
        { "ELEMENT", "LETTER" };
    public ObservableCollection<string> CwPaddleOptions { get; } = new()
        { "NORMAL", "REVERSE" };
    public ObservableCollection<string> CwWeightOptions { get; } = new()
        { "25", "50", "75" };
    public ObservableCollection<string> CwPitchOptions { get; } = new()
        { "400Hz", "600Hz", "800Hz", "1000Hz" };

    // ----- Favorites (disk: mscc-favorites.ini) -----
    public ObservableCollection<FavoriteEntry> Favorites { get; } = new();
    public ObservableCollection<FavoriteEntry> FavoritesForBand { get; } = new();
    public ObservableCollection<string> FavoriteBandChoices { get; } = new()
    {
        "2200m", "630m", "160m", "80m", "60m", "40m", "30m", "20m", "17m", "15m", "12m", "10m", "gen"
    };

    [ObservableProperty] private string _favoriteBandFilter = "40m";
    [ObservableProperty] private string _favoriteNameInput = "";
    [ObservableProperty] private FavoriteEntry? _selectedFavorite;

    // ----- QRP CAL -----
    public ObservableCollection<PowerCalBandItem> PowerCalBandStatuses { get; } = new();
    [ObservableProperty] private int _powerCalSelectedBand;
    [ObservableProperty] private int _powerCalSliderValue;
    [ObservableProperty] private string _powerCalStepLabel = "CALIBRATION STEP: —";
    [ObservableProperty] private bool _powerCalTxOn;
    [ObservableProperty] private bool _powerCalCalibrating;
    [ObservableProperty] private bool _powerCalLoadConfirmed;
    [ObservableProperty] private bool _powerCalAcceptPrompt;

    // ----- AMP CAL -----
    public ObservableCollection<PowerCalBandItem> AmpCalBandStatuses { get; } = new();
    [ObservableProperty] private int _ampCalSelectedBand;
    [ObservableProperty] private int _ampCalSliderValue = -99;
    [ObservableProperty] private string _ampCalStepLabel = "STEP: 0";
    [ObservableProperty] private bool _ampCalTxOn;
    [ObservableProperty] private bool _ampCalCalibrating;
    [ObservableProperty] private bool _ampCalAcceptPrompt;

    // ----- RX IQ -----
    [ObservableProperty] private bool _rxIqSessionActive;
    [ObservableProperty] private int _rxIqOffset;
    [ObservableProperty] private int _rxIqFreqOffsetHz;
    [ObservableProperty] private bool _rxIqUp24k;
    [ObservableProperty] private string _rxIqBandLabel = "—";
    [ObservableProperty] private string _rxIqFreqDisplay = "—.—.—";
    [ObservableProperty] private string _rxIqStatus =
        "Select an amateur band (MAIN / band bar), then START.";
    [ObservableProperty] private bool _rxIqCommitting;
    [ObservableProperty] private bool _rxIqResetAllPrompt;

    // ----- TX IQ (QRP only) -----
    public ObservableCollection<PowerCalBandItem> TxIqBandItems { get; } = new();
    [ObservableProperty] private int _txIqSelectedBand;
    [ObservableProperty] private int _txIqOffset;
    /// <summary>WPF 10.30.0 port: TX I/Q phase, steps of 0.05 deg (slider ±100, server ±400).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TxIqPhaseText))]
    private int _txIqPhase;
    public string TxIqPhaseText => $"{TxIqPhase} ({TxIqPhase * 0.05:+0.00;-0.00;0.00}°)";
    private bool _suppressTxIqPhase;
    [ObservableProperty] private int _txIqPower = 100;
    [ObservableProperty] private bool _txIqTxOn;
    [ObservableProperty] private string _txIqStatus = "Select a band (QRP only).";
    [ObservableProperty] private bool _txIqCommitting;
    [ObservableProperty] private bool _txIqResetAllPrompt;

    // ----- FREQ CAL -----
    [ObservableProperty] private bool _freqCalLoose = true;
    [ObservableProperty] private bool _freqCalManualMode;
    [ObservableProperty] private bool _freqCalInProgress;
    [ObservableProperty] private int _freqCalManualPpm;
    [ObservableProperty] private int _freqCalProgress;
    [ObservableProperty] private string _freqCalStatus = "OK";
    [ObservableProperty] private bool _freqCalAutoModePrompt;
    [ObservableProperty] private bool _freqCalManualAcceptPrompt;
    [ObservableProperty] private bool _freqCalResetPrompt;

    public string FreqCalLooseButtonText => FreqCalLoose ? "LOOSE" : "TIGHT";
    public string FreqCalManualButtonText => FreqCalManualMode ? "MANUAL ON" : "MANUAL";
    public bool FreqCalActionsEnabled => !FreqCalInProgress && !FreqCalManualMode && !FreqCalAutoModePrompt && !FreqCalManualAcceptPrompt;
    public bool FreqCalManualButtonEnabled => !FreqCalInProgress && !FreqCalAutoModePrompt;
    public bool FreqCalPpmEnabled => FreqCalManualMode && !FreqCalInProgress && !FreqCalManualAcceptPrompt;

    /// <summary>QRP CAL tab enabled when AMP path is off.</summary>
    public bool IsPowerCalTabEnabled => !AmpOn;
    /// <summary>AMP CAL tab enabled when AMP path is on.</summary>
    public bool IsAmpCalTabEnabled => AmpOn;
    /// <summary>TX IQ only when AMP is off (QRP).</summary>
    public bool IsTxIqTabEnabled => !AmpOn;
    public string PowerCalTabHint => FreqCalInProgress
        ? "Finish or STOP frequency calibration first."
        : AmpOn
            ? "Turn AMP off (right rail) to use QRP CAL."
            : "Select band → confirm dummy load → CALIBRATE, adjust POWER, then stop and choose Yes to save (stored in the radio).";
    public string AmpCalTabHint => FreqCalInProgress
        ? "Finish or STOP frequency calibration first."
        : AmpOn
            ? "Select band (needs green QRP lamp) → CALIBRATE, adjust POWER, then Accept."
            : "Turn AMP on (right rail) to use AMP CAL.";
    public string TxIqTabHint => FreqCalInProgress
        ? "Finish or STOP frequency calibration first."
        : AmpOn
            ? "Turn AMP off to use TX IQ (QRP only)."
            : "Select band → set power → TX ON → adjust OFFSET (external RX) → SAVE.";
    public bool QrpMode => !AmpOn;
    public bool FullPower => AmpOn;
    public bool FreqCalAbortDrainPending => _freqCalAbortDrainPending;
    public bool FreqCalAutoCheckEnabled => FreqCalActionsEnabled && !_freqCalAbortDrainPending;
    public IBrush FreqCalStatusBrush { get; private set; } = new SolidColorBrush(Color.Parse("#A8EBC8"));
    public string RfPowerBankLabel => ResolveOperatePowerBank();
    public string PowerCalTxButtonText => PowerCalTxOn ? "TX ON" : "TX";
    public string PowerCalCalibrateButtonText => PowerCalCalibrating ? "CALIBRATING" : "CALIBRATE";
    public string AmpCalTxButtonText => AmpCalTxOn ? "TX ON" : "TX";
    public string AmpCalCalibrateButtonText => AmpCalCalibrating ? "CALIBRATING" : "CALIBRATE";
    public string RxIqStartButtonText => RxIqSessionActive ? "ACTIVE" : "START";
    public string TxIqTxButtonText => TxIqTxOn ? "TX ON" : "TX";
    public bool PowerCalTxButtonEnabled => !PowerCalCalibrating;
    public bool AmpCalTxButtonEnabled => !AmpCalCalibrating;
    public bool TxIqBandSelectEnabled => !TxIqTxOn;

    // ----- Radio model + GEN -----
    [ObservableProperty] private bool _isGeminusRadioModel;
    [ObservableProperty] private string _genButtonText = "USER";

    public bool HfBandsEnabled => !IsGeminusRadioModel;
    public bool LfBandsEnabled => IsGeminusRadioModel;
    public string GenButtonTip => IsGeminusRadioModel
        ? "GEN (Geminus LF): 198 / 660 / 880 kHz cal carriers. Press again to rotate."
        : "GEN (Proficio): WWV / CHU / RWM / USER. Press again to rotate.";

    public string SettingsFilePath => ClientSettingsStore.StorePath;

    [ObservableProperty] private string _hostCatRadio = "(not set)";
    [ObservableProperty] private string _hostCatApp = "(not set)";
    [ObservableProperty] private string _hostOperatorSpeaker = "(not set — run MSCC Init)";
    [ObservableProperty] private string _hostOperatorMic = "(not set — run MSCC Init)";
    [ObservableProperty] private string _hostDigitalSpeaker = "(not set)";
    [ObservableProperty] private string _hostDigitalMic = "(not set)";
    public string HostAudioIniDir => LinuxDigitalIni.ConfigDir;

    [RelayCommand]
    private void RefreshHostAudio()
    {
        string cat = LinuxDigitalIni.CommPortName();
        HostCatRadio = string.IsNullOrWhiteSpace(cat) ? "(not set — run MSCC Init)" : cat;
        HostCatApp = string.IsNullOrWhiteSpace(cat)
            ? "(other tty0tty end, usually /dev/tnt1)"
            : LinuxDigitalIni.CommPortAppEnd(cat);
        HostOperatorSpeaker = BlankToMissing(LinuxDigitalIni.OperatorSpeaker);
        HostOperatorMic = BlankToMissing(LinuxDigitalIni.OperatorMic);
        HostDigitalSpeaker = BlankToMissing(LinuxDigitalIni.DigitalSpeaker);
        HostDigitalMic = BlankToMissing(LinuxDigitalIni.DigitalMic);
    }

    private static string BlankToMissing(string s)
        => string.IsNullOrWhiteSpace(s) ? "(not set — run MSCC Init)" : s.Trim();

    /// <summary>True when VFO B is the active radio VFO.</summary>
    public bool UseVfoB => !UseVfoA;

    /// <summary>SPLIT button lit: user split, or the FM offset running split.</summary>
    public bool SplitDisplayOn => SplitOn || (IsConnected && IsFmOffsetActive());

    partial void OnSplitOnChanged(bool value) => OnPropertyChanged(nameof(SplitDisplayOn));

    /// <summary>Default low-cut index (RX/TX tab → radio).</summary>
    [ObservableProperty] private int _lowCutDefaultIndex;
    [ObservableProperty] private int _highCutDefaultIndex;
    [ObservableProperty] private int _cwFilterDefaultIndex;
    [ObservableProperty] private int _txDefaultIndex;
    /// <summary>Active TX bandwidth index (RX/TX tab TX BW list).</summary>
    [ObservableProperty] private int _txBandwidthIndex;

    /// <summary>Title bar like WPF: product + MSCC / Core / FW versions.</summary>
    public string WindowTitle
    {
        get
        {
            string fw = FirmwareText ?? "—";
            string block = FirmwareBlockSuffix(fw);
            string title = $"MSCC-AV   ·   MSCC: {ClientVersionText}   Core: {CoreVersionText}   FW: {fw}";
            return string.IsNullOrEmpty(block) ? title : $"{title}   {block}";
        }
    }

    /// <summary>Product line from FW major (cmd-022). Empty if unknown.</summary>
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

    /// <summary>WindowTitle suffix: product line from FW major (includes ATU/PTT in the name).</summary>
    internal static string FirmwareBlockSuffix(string firmwareVersion)
    {
        if (!TryParseFirmwareMajor(firmwareVersion, out int major))
            return "";
        return FirmwareProductLabel(major);
    }

    internal static bool TryParseFirmwareMajor(string firmwareVersion, out int major)
    {
        major = 0;
        if (string.IsNullOrWhiteSpace(firmwareVersion) || firmwareVersion is "—" or "--")
            return false;
        int dot = firmwareVersion.IndexOf('.');
        string majs = dot >= 0 ? firmwareVersion[..dot] : firmwareVersion;
        return int.TryParse(majs, out major);
    }

    /// <summary>Host cal park folder for FW major (match ms-sdr Factory_line_from_major).</summary>
    internal static string CalParkLineFromMajor(int major) => major switch
    {
        1 => "proficio-legacy",
        2 => "geminus-mkii",
        3 or 4 => "proficio-mkii",
        5 => "geminus-legacy",
        6 => "ultimus-legacy",
        7 or 8 => "ultimus-mkii",
        _ => ""
    };

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        if (!IsConnected || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect the radio first.").ConfigureAwait(true);
            return;
        }
        if (!TryParseFirmwareMajor(FirmwareText ?? "", out int major) || major < 1 || major > 8)
        {
            await MsccDialog.AlertAsync("Firmware major unknown. Connect so the host can see the radio.").ConfigureAwait(true);
            return;
        }
        string line = CalParkLineFromMajor(major);
        try
        {
            await _radio.ParkCalSettingsAsync().ConfigureAwait(true);
            AppendLog($"Save settings: asked host to park live cal for {line}");
            await MsccDialog.AlertAsync($"Host was asked to park live cal for {line}.").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog("Save settings: " + ex.Message);
            await MsccDialog.AlertAsync("Save settings failed: " + ex.Message).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Band personality from FW major. 2/5 Geminus (LF); 1/3/4/6/7/8 Proficio-family (HF).
    /// Unknown major: false (keep last-used INI).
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

    public string ConnectButtonText => IsConnected ? "Disconnect" : "Connect";
    /// <summary>Connect button tip: says whether the servers start / stop with it (1.6.94).</summary>
    public string ConnectToolTip =>
        IsConnected
            ? (_serversOurs
                ? "Disconnect. Also stops the servers this client started."
                : "Disconnect. The servers keep running.")
            : (LaunchServers && IsLocalHost(Host)
                ? "Connect. Also starts the servers on this computer."
                : "Connect to the server below.");
    /// <summary>Left-rail Audio path button: Phones or Digital.</summary>
    public string AudioPathButtonText =>
        RemoteAudio
            ? (RemoteDigitalAudio ? "R-Digital" : "R-Phones")
            : (IsDigitalAudio ? "Digital" : "Phones");

    /// <summary>Left-rail Audio path button: Phones or Digital (or R-Phones / R-Digital).</summary>
    public bool RemoteAudioCheckboxEnabled => IsRemoteAudioAllowed;

    /// <summary>User may press PTT/TUN only when connected and server is not locking TX.</summary>
    public bool CanUserControlTransmit => IsConnected && !IsBusy && !TxSetByServer && _radio != null;

    /// <summary>Red PTT text and red bar: host PTT, or WSJT-X / CAT keyed the radio.</summary>
    public bool PttLit => PttOn || TxSetByServer;

    partial void OnIsConnectedChanged(bool value)
    {
        OnPropertyChanged(nameof(ConnectButtonText));
        OnPropertyChanged(nameof(ConnectToolTip));
        OnPropertyChanged(nameof(CanUserControlTransmit));
        OnPropertyChanged(nameof(DigitalControlsEnabled));
        OnPropertyChanged(nameof(LaunchOptionEnabled));
        NotifyOperateCommands();
        OnPropertyChanged(nameof(SplitDisplayOn));
        if (!value)
        {
            CancelKeyerPlayPttRelease(releasePtt: false);
            _keyerPlayOwnsPtt = false;
            // UI state only after radio disposed / about to dispose
            _suppressTransmitCommands = true;
            PttOn = false;
            TuneMode = false;
            _suppressTransmitCommands = false;
            TxSetByServer = false;
            SplitOn = false;
        }
    }

    partial void OnTxSetByServerChanged(bool value)
    {
        OnPropertyChanged(nameof(PttLit));
        OnPropertyChanged(nameof(CanUserControlTransmit));
        TogglePttCommand.NotifyCanExecuteChanged();
        ToggleTuneCommand.NotifyCanExecuteChanged();
        UpdateShowExternalSwrFace();
        if (!value)
            MaybeZeroAlcMeterOnRx();
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanUserControlTransmit));
        OnPropertyChanged(nameof(LaunchOptionEnabled));
        OnPropertyChanged(nameof(AutoOptionEnabled));
        TogglePttCommand.NotifyCanExecuteChanged();
        ToggleTuneCommand.NotifyCanExecuteChanged();
    }

    partial void OnClientVersionTextChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnCoreVersionTextChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnFirmwareTextChanged(string value) => OnPropertyChanged(nameof(WindowTitle));

    partial void OnTransverterOnChanged(bool value)
    {
        if (_suppressTransverterSend || _radio == null || !IsConnected) return;
        _ = _radio.SetTransverterAsync(value);
        AppendLog($"TransverterOn set: {value}");
    }

    partial void OnModeTextChanged(string value)
    {
        SyncRfPowerFromMode();
        NotifyModeFlags();
    }

    private void NotifyModeFlags()
    {
        string m = (ModeText ?? "").Trim().ToUpperInvariant();
        ModeIsUsb = m is "USB";
        ModeIsLsb = m is "LSB";
        ModeIsCw = m is "CW";
        ModeIsAm = m is "AM";
        ModeIsDigU = m is "DIG-U" or "DIGU" or "DIG";
        ModeIsFm = m is "FM";
        OnPropertyChanged(nameof(FmSimplexEnabled));
        OnPropertyChanged(nameof(SplitDisplayOn));
    }

    /// <summary>Simplex checkbox only meaningful in FM.</summary>
    public bool FmSimplexEnabled => ModeIsFm;

    partial void OnFmSimplexChanged(bool value)
    {
        ScheduleSaveClientSettings();
        // FM offset owns split. Drop a user split before the policy sends its own.
        if (ModeIsFm && _radio != null && IsConnected)
            SplitOn = false;
        OnPropertyChanged(nameof(SplitDisplayOn));
        if (!ModeIsFm || _radio == null || !IsConnected) return;
        _ = ApplyFmOffsetPolicyAsync();
    }

    partial void OnBandTextChanged(string value)
    {
        NotifyBandFlags();
        // WPF cmd-075 port: BASELINE + waterfall levels follow the band
        SpectrumDisplaySettings.Instance.ApplyBand(value);
    }

    private void NotifyBandFlags()
    {
        string b = NormalizeBandLabel(BandText);
        BandIs2200 = b is "2200m";
        BandIs630 = b is "630m";
        BandIs160 = b is "160m";
        BandIs80 = b is "80m";
        BandIs60 = b is "60m";
        BandIs40 = b is "40m";
        BandIs30 = b is "30m";
        BandIs20 = b is "20m";
        BandIs17 = b is "17m";
        BandIs15 = b is "15m";
        BandIs12 = b is "12m";
        BandIs10 = b is "10m";
        BandIsGen = b is "gen";
    }

    partial void OnTunePowerPercentChanged(int value)
    {
        if (IsTuneBankActive()) SyncRfPowerFromMode(force: true);
        ScheduleSaveClientSettings();
        if (_suppressPowerSend || !CanOperate()) return;
        _ = SendTunePowerAsync(Math.Clamp(value, 0, 100));
    }

    partial void OnCwPowerPercentChanged(int value)
    {
        if (IsCwBankActive()) SyncRfPowerFromMode(force: true);
        ScheduleSaveClientSettings();
        if (_suppressPowerSend || !CanOperate()) return;
        _ = SendCwPowerAsync(Math.Clamp(value, 0, 100));
    }

    partial void OnSsbPowerPercentChanged(int value)
    {
        if (IsSsbBankActive()) SyncRfPowerFromMode(force: true);
        ScheduleSaveClientSettings();
        if (_suppressPowerSend || !CanOperate()) return;
        _ = SendSsbPowerAsync(Math.Clamp(value, 0, 100));
    }

    partial void OnAmCarrierPercentChanged(int value)
    {
        if (IsAmBankActive()) SyncRfPowerFromMode(force: true);
        ScheduleSaveClientSettings();
        if (_suppressPowerSend || !CanOperate()) return;
        _ = SendAmCarrierAsync(Math.Clamp(value, 0, 100));
    }

    partial void OnFmPowerPercentChanged(int value)
    {
        if (IsFmBankActive()) SyncRfPowerFromMode(force: true);
        ScheduleSaveClientSettings();
        if (_suppressPowerSend || !CanOperate()) return;
        _ = SendFmPowerAsync(Math.Clamp(value, 0, 100));
    }

    /// <summary>Right-rail RF slider writes into the active mode's power bank.</summary>
    partial void OnRfPowerChanged(int value)
    {
        if (_syncingRfMirror) return;
        value = Math.Clamp(value, 0, 100);
        switch (ResolveOperatePowerBank())
        {
            case "TUNE":
                if (TunePowerPercent != value) TunePowerPercent = value;
                break;
            case "CW":
                if (CwPowerPercent != value) CwPowerPercent = value;
                break;
            case "AM":
                if (AmCarrierPercent != value) AmCarrierPercent = value;
                break;
            case "FM":
                if (FmPowerPercent != value) FmPowerPercent = value;
                break;
            default:
                if (SsbPowerPercent != value) SsbPowerPercent = value;
                break;
        }
    }

    private void NotifyOperateCommands()
    {
        ConnectCommand.NotifyCanExecuteChanged();
        DisconnectCommand.NotifyCanExecuteChanged();
        ToggleConnectCommand.NotifyCanExecuteChanged();
        SetFrequencyCommand.NotifyCanExecuteChanged();
        TuneUpCommand.NotifyCanExecuteChanged();
        TuneDownCommand.NotifyCanExecuteChanged();
        CycleStepCommand.NotifyCanExecuteChanged();
        SetModeCommand.NotifyCanExecuteChanged();
        SelectBandCommand.NotifyCanExecuteChanged();
        TogglePttCommand.NotifyCanExecuteChanged();
        ToggleTuneCommand.NotifyCanExecuteChanged();
        SelectQrpCommand.NotifyCanExecuteChanged();
        SelectFullPowerCommand.NotifyCanExecuteChanged();
        CycleAgcCommand.NotifyCanExecuteChanged();
        ToggleAmpCommand.NotifyCanExecuteChanged();
        ToggleTwoToneCommand.NotifyCanExecuteChanged();
        ToggleCompressionCommand.NotifyCanExecuteChanged();
        ToggleMonitorCommand.NotifyCanExecuteChanged();
        ToggleNbCommand.NotifyCanExecuteChanged();
        ToggleNrCommand.NotifyCanExecuteChanged();
        ToggleAnCommand.NotifyCanExecuteChanged();
        CopyVfoAToBCommand.NotifyCanExecuteChanged();
        CopyVfoBToACommand.NotifyCanExecuteChanged();
        SwapVfosCommand.NotifyCanExecuteChanged();
        ToggleSplitCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanUserControlTransmit));
    }

    private bool CanOperate() => IsConnected && !IsBusy && _radio != null;

    private bool CanToggleCompression() => CanOperate() && !IsDigitalAudio;

    private bool CanTogglePtt() => CanUserControlTransmit;
    private bool CanToggleTune() => CanUserControlTransmit;

    [RelayCommand(CanExecute = nameof(CanTogglePtt))]
    private void TogglePtt() => PttOn = !PttOn;

    [RelayCommand(CanExecute = nameof(CanToggleTune))]
    private void ToggleTune() => TuneMode = !TuneMode;

    partial void OnPttOnChanged(bool value)
    {
        OnPropertyChanged(nameof(PttLit));
        TogglePttCommand.NotifyCanExecuteChanged();
        if (_swrTxInhibited && value)
        {
            AppendLog("PTT blocked — SWR fault active (RESET meter first)");
            Dispatcher.UIThread.Post(() => { if (_swrTxInhibited && PttOn) PttOn = false; });
            return;
        }
        UpdateRemoteDigitalTxGuard();
        UpdateShowExternalSwrFace();
        // User (or forced) drop of PTT cancels auto-release ownership
        if (!value && _keyerPlayOwnsPtt)
        {
            _keyerPlayOwnsPtt = false;
            try { _keyerPlayPttReleaseCts?.Cancel(); } catch { /* ignore */ }
        }
        if (_suppressTransmitCommands) return;
        if (!CanOperate() || TxSetByServer) return;

        _ = SendPttAsync(value);
        MaybeZeroAlcMeterOnRx();
    }

    partial void OnTuneModeChanged(bool value)
    {
        ToggleTuneCommand.NotifyCanExecuteChanged();
        if (_swrTxInhibited && value)
        {
            AppendLog("TUN blocked — SWR fault active (RESET meter first)");
            Dispatcher.UIThread.Post(() => { if (_swrTxInhibited && TuneMode) TuneMode = false; });
            return;
        }
        UpdateRemoteDigitalTxGuard();
        UpdateShowExternalSwrFace();
        // WPF 11.1.3 port: with 2 TONE armed, TUN sends the two-tone test signal in SSB instead of a carrier
        if (value && TwoToneArmed && !_suppressTransmitCommands)
        {
            StartTwoToneTx();
            return;
        }
        if (!value && _twoToneActive)
        {
            StopTwoToneTx();
            return;
        }
        if (_suppressTransmitCommands)
        {
            if (value)
                ModeText = "TUNE";
            return;
        }

        if (value)
        {
            // Remember mode to restore when TUN released
            string cur = (ModeText ?? "USB").Trim();
            if (!string.Equals(cur, "TUNE", StringComparison.OrdinalIgnoreCase) && cur.Length > 0)
                _modeBeforeTune = cur;
            ModeText = "TUNE";
            if (CanOperate() && !TxSetByServer)
                _ = ApplyTuneOnAsync();
        }
        else
        {
            string restore = string.IsNullOrWhiteSpace(_modeBeforeTune) ? "USB" : _modeBeforeTune;
            if (string.Equals(ModeText, "TUNE", StringComparison.OrdinalIgnoreCase))
                ModeText = restore;
            if (CanOperate() && !TxSetByServer)
                _ = ApplyTuneOffAsync(restore);
        }

        MaybeZeroAlcMeterOnRx();
    }

    /// <summary>
    /// Remote Digital only. While not keyed the mic sends zeros. While keyed, receive playback
    /// is silence (jitter buffer keeps running) and the mic sends zeros for 400 ms after key-down,
    /// then a 5 ms fade-in. Key-up fades out over 5 ms. Phones remote is left alone.
    /// PTT here includes the button, CAT TX;, and the CTS/DCD line. TUNE includes CAT AC111;.
    /// </summary>
    private void UpdateRemoteDigitalTxGuard()
    {
        bool inDigital = RemoteAudio && RemoteDigitalAudio;
        bool keyed = PttOn || TuneMode;
        bool guard = inDigital && keyed;
        if (RemoteAf != null)
        {
            RemoteAf.DigitalPath = inDigital;
            RemoteAf.SetTxGuard(keyed);
        }
        if (guard == _remoteTxGuard)
            return;
        _remoteTxGuard = guard;
        AppendLog(guard
            ? "Remote AF: TX guard — RX playback muted, mic dump 400 ms"
            : "Remote AF: TX guard off");
    }

    private async Task SendPttAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetTransmitAsync(on).ConfigureAwait(true);
            bool cw = string.Equals((ModeText ?? "").Trim(), "CW", StringComparison.OrdinalIgnoreCase);
            if (on && cw)
            {
                StatusText = "PTT latched (CW: PA still needs keyer/paddle)";
                AppendLog("PTT ON sent (0xBA) — in CW mode Proficio keys PA from keyer line, not host PTT");
            }
            else
            {
                StatusText = on ? "PTT ON" : "PTT OFF";
                AppendLog($"PTT {(on ? "ON" : "OFF")} (CMD_SET_TX_ON 0xBA)");
            }
        }
        catch (Exception ex)
        {
            AppendLog($"PTT error: {ex.Message}");
            _suppressTransmitCommands = true;
            PttOn = false;
            _suppressTransmitCommands = false;
        }
    }

    /// <summary>
    /// 2 TONE button (WPF 11.1.3 port): arms the two-tone test. TUN then keys SSB (USB unless already
    /// USB/LSB) with 700 + 1900 Hz from trans in place of the mic (0x88), through the voice path
    /// (ALC, filter, drive). Level = SSB power slider. Stays armed until pressed again or Disconnect.
    /// </summary>
    [ObservableProperty] private bool _twoToneArmed;
    private bool _twoToneActive;
    private string _twoTonePrevMode = "USB";
    private bool _twoToneModeChanged;

    [RelayCommand(CanExecute = nameof(CanToggleTune))]
    private void ToggleTwoTone()
    {
        if (TuneMode)
        {
            AppendLog("2 TONE: turn TUN off first");
            return;
        }
        TwoToneArmed = !TwoToneArmed;
        AppendLog($"2 TONE {(TwoToneArmed ? "armed (TUN sends two tones)" : "off")}");
    }

    private static bool IsSsbModeText(string? m) =>
        string.Equals(m, "USB", StringComparison.OrdinalIgnoreCase)
        || string.Equals(m, "LSB", StringComparison.OrdinalIgnoreCase);

    private void StartTwoToneTx()
    {
        _twoToneActive = true;
        _twoTonePrevMode = string.IsNullOrWhiteSpace(ModeText) ? "USB" : ModeText.Trim();
        _twoToneModeChanged = !IsSsbModeText(_twoTonePrevMode);
        if (_twoToneModeChanged)
            ModeText = "USB";
        string mode = ModeText ?? "USB";
        if (CanOperate() && !TxSetByServer)
            _ = StartTwoToneTxAsync(_twoToneModeChanged ? mode : null);
        AppendLog($"2 TONE TX on ({mode}{(_twoToneModeChanged ? ", switched from " + _twoTonePrevMode : "")})");
    }

    private async Task StartTwoToneTxAsync(string? setMode)
    {
        if (_radio == null) return;
        try
        {
            if (setMode != null)
            {
                await _radio.SetModeAsync(setMode).ConfigureAwait(true);
                await Task.Delay(50).ConfigureAwait(true);
            }
            await _radio.SetTwoToneAsync(true).ConfigureAwait(true);
            await _radio.SetTransmitAsync(true).ConfigureAwait(true);
            StatusText = "2 TONE TX on";
        }
        catch (Exception ex)
        {
            AppendLog($"2 TONE start error: {ex.Message}");
        }
    }

    private void StopTwoToneTx()
    {
        _twoToneActive = false;
        bool restore = _twoToneModeChanged;
        _twoToneModeChanged = false;
        if (restore)
            ModeText = _twoTonePrevMode;
        if (!_suppressTransmitCommands && CanOperate() && !TxSetByServer)
            _ = StopTwoToneTxAsync(restore ? _twoTonePrevMode : null);
        AppendLog($"2 TONE TX off{(restore ? ", mode back to " + _twoTonePrevMode : "")}");
        MaybeZeroAlcMeterOnRx();
    }

    private async Task StopTwoToneTxAsync(string? restoreMode)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetTransmitAsync(false).ConfigureAwait(true);
            await _radio.SetTwoToneAsync(false).ConfigureAwait(true);
            if (restoreMode != null)
                await _radio.SetModeAsync(restoreMode).ConfigureAwait(true);
            StatusText = "2 TONE TX off";
        }
        catch (Exception ex)
        {
            AppendLog($"2 TONE stop error: {ex.Message}");
        }
    }

    private async Task ApplyTuneOnAsync()
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
            await _radio.SetTunePowerAsync(TunePowerPercent).ConfigureAwait(true);
            await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);
            StatusText = $"TUN ON (Tune Power {TunePowerPercent}%)";
            AppendLog($"TUN ON — mode TUNE, rig tune, power {TunePowerPercent}%");
        }
        catch (Exception ex)
        {
            AppendLog($"TUN on error: {ex.Message}");
            _suppressTransmitCommands = true;
            TuneMode = false;
            _suppressTransmitCommands = false;
        }
    }

    private async Task ApplyTuneOffAsync(string restoreMode)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
            await _radio.SetModeAsync(restoreMode).ConfigureAwait(true);
            StatusText = $"TUN OFF → {restoreMode}";
            AppendLog($"TUN OFF — restored mode {restoreMode}");
        }
        catch (Exception ex)
        {
            AppendLog($"TUN off error: {ex.Message}");
        }
    }

    /// <summary>Force RX: PTT and TUN off (disconnect / safety).</summary>
    private async Task ForceTxOffAsync()
    {
        if (_radio == null) return;
        try
        {
            if (PttOn || TuneMode)
                AppendLog("Forcing PTT/TUN off…");
            await _radio.SetTransmitAsync(false).ConfigureAwait(true);
            await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
            if (_twoToneActive || TwoToneArmed)
                await _radio.SetTwoToneAsync(false).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog($"Force TX off: {ex.Message}");
        }
    }

    private string ActiveModeString =>
        UseVfoA
            ? (ModeText ?? "USB")
            : (VfoBModeText ?? "USB");

    private bool IsTuneBankActive() =>
        string.Equals(ActiveModeString, "TUNE", StringComparison.OrdinalIgnoreCase);

    private bool IsCwBankActive() =>
        string.Equals(ActiveModeString, "CW", StringComparison.OrdinalIgnoreCase);

    private bool IsAmBankActive() =>
        string.Equals(ActiveModeString, "AM", StringComparison.OrdinalIgnoreCase);

    private bool IsFmBankActive() =>
        string.Equals(ActiveModeString, "FM", StringComparison.OrdinalIgnoreCase);

    private bool IsSsbBankActive() =>
        !IsTuneBankActive() && !IsCwBankActive() && !IsAmBankActive() && !IsFmBankActive();

    private string ResolveOperatePowerBank()
    {
        string m = (ActiveModeString ?? "").Trim().ToUpperInvariant();
        return m switch
        {
            "TUNE" => "TUNE",
            "CW" => "CW",
            "AM" => "AM",
            "FM" => "FM",
            _ => "SSB"
        };
    }

    private void SyncRfPowerFromMode(bool force = false)
    {
        OnPropertyChanged(nameof(RfPowerBankLabel));
        int target = ResolveOperatePowerBank() switch
        {
            "TUNE" => TunePowerPercent,
            "CW" => CwPowerPercent,
            "AM" => AmCarrierPercent,
            "FM" => FmPowerPercent,
            _ => SsbPowerPercent
        };

        if (!force && RfPower == target) return;
        _syncingRfMirror = true;
        try { RfPower = target; }
        finally { _syncingRfMirror = false; }
    }

    private async Task SendTunePowerAsync(int percent)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetTunePowerAsync(percent).ConfigureAwait(true);
            AppendLog($"Sent Tune Power {percent}%");
        }
        catch (Exception ex) { AppendLog($"Tune power error: {ex.Message}"); }
    }

    private async Task SendCwPowerAsync(int percent)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetCwPowerAsync(percent).ConfigureAwait(true);
            AppendLog($"Sent CW Power {percent}%");
        }
        catch (Exception ex) { AppendLog($"CW power error: {ex.Message}"); }
    }

    private async Task SendSsbPowerAsync(int percent)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetSsbPowerAsync(percent).ConfigureAwait(true);
            AppendLog($"Sent SSB Power {percent}%");
        }
        catch (Exception ex) { AppendLog($"SSB power error: {ex.Message}"); }
    }

    private async Task SendAmCarrierAsync(int percent)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetAmCarrierAsync(percent).ConfigureAwait(true);
            AppendLog($"Sent AM Carrier {percent}%");
        }
        catch (Exception ex) { AppendLog($"AM carrier error: {ex.Message}"); }
    }

    private async Task SendFmPowerAsync(int percent)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetFmPowerAsync(percent).ConfigureAwait(true);
            AppendLog($"Sent FM Power {percent}%");
        }
        catch (Exception ex) { AppendLog($"FM power error: {ex.Message}"); }
    }

    private void ApplyReportedPower(Action apply)
    {
        _suppressPowerSend = true;
        try { apply(); }
        finally { _suppressPowerSend = false; }
        SyncRfPowerFromMode();
    }

    // ----- Connect -----

    [RelayCommand]
    private async Task ToggleConnectAsync()
    {
        if (IsConnected)
            await Disconnect().ConfigureAwait(true);
        else
            await ConnectAsync().ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private async Task ConnectAsync()
    {
        if (IsConnected || IsBusy) return;

        IsBusy = true;
        StatusText = "Connecting…";
        NotifyOperateCommands();

        try
        {
            // Ron 2026-11-05: this client never writes the host's mscc.ini (PROFICIO-MKII is set by
            // mscc-init on the host). The checkbox is kept in this client's own settings only.
            AppendLog(ExternalElectronicKeyer
                ? "PROFICIO-MKII=0 (legacy / external electronic keyer)"
                : "PROFICIO-MKII=1 (MKII internal keyer)");

            Host = Host.Trim();
            if (string.IsNullOrWhiteSpace(Host))
            {
                StatusText = "Host required.";
                return;
            }

            if (!TryParsePort(RemotePortText, out int remotePort))
            {
                StatusText = "Port must be 1–65535.";
                return;
            }

            if (!TryParsePort(LocalPortText, out int localPort))
            {
                StatusText = "Local RX port must be 1–65535.";
                return;
            }

            // Normalize displayed text after parse
            RemotePortText = remotePort.ToString(CultureInfo.InvariantCulture);
            LocalPortText = localPort.ToString(CultureInfo.InvariantCulture);

            if (_serverStopTask != null)
            {
                try { await _serverStopTask.WaitAsync(TimeSpan.FromSeconds(15)).ConfigureAwait(true); }
                catch { /* continue */ }
                _serverStopTask = null;
            }

            DisposeRadio();
            _packetsReceived = 0;
            _keepAlivesReceived = 0;
            _launchStartedThisConnect = false;
            _panPacketsReceived = 0;
            _spectrumFrames = 0;
            _spectrumFrameCounter = 0;
            ResetStartupTuneFlags();
            CurrentSpectrum = null;
            UpdatePacketStats();

            bool launchSubsystems = false;
            if (LaunchServers && IsLocalHost(Host))
            {
                if (OperatingSystem.IsWindows())
                {
                    var setup = WindowsHost?.EvaluateLocalSetup();
                    if (setup == null || setup.Missing.Count > 0)
                    {
                        string items = setup == null
                            ? "Phones Out"
                            : string.Join(", ", setup.Missing);
                        AppendLog("Launch: setup needed: " + items);
                        await MsccDialog.AlertAsync($"Setup needed: {items}. Open SETTINGS.").ConfigureAwait(true);
                        StatusText = "Setup needed in SETTINGS.";
                        return;
                    }

                    string? folder = WindowsServerFolder.Resolve();
                    if (folder == null)
                    {
                        AppendLog("Launch: servers not found");
                        await MsccDialog.AlertAsync(
                            "ms-sdr, mscc-recv and Mscc-trans were not found beside MSCC-AV.exe.")
                            .ConfigureAwait(true);
                        StatusText = "Servers not found.";
                        return;
                    }

                    var missingRuntime = WindowsRuntimeCheck.Missing(
                        folder,
                        Environment.GetFolderPath(Environment.SpecialFolder.SystemX86));
                    if (missingRuntime.Count > 0)
                    {
                        string msg = "A Windows component the radio servers need is missing: "
                            + string.Join(", ", missingRuntime)
                            + ". Reinstall MSCC-AV.";
                        AppendLog(msg);
                        await MsccDialog.AlertAsync(msg).ConfigureAwait(true);
                        launchSubsystems = false;
                    }
                    else
                    {
                        UdpRadioService.ServerFolder = folder;
                        launchSubsystems = true;
                        AppendLog("Launch: " + folder);
                    }
                }
                else
                {
                    await EnsureLocalServersAsync().ConfigureAwait(true);
                }
            }

            AppendLog($"Connect → {Host}:{remotePort} (RX {localPort})");
            // A Windows ms-sdr reads SWR_METER_TO_GUI / SWR_METER_IP at startup, so when this client launches the servers the ini is cleaned before StartAsync.
            if (launchSubsystems && OperatingSystem.IsWindows())
                ClearWindowsSwrIniIp();
            _radio = new UdpRadioService(Host, remotePort, localPort);
            WireRadioEvents(_radio);
            await _radio.StartAsync(launchSubsystems: launchSubsystems).ConfigureAwait(true);
            if (launchSubsystems && OperatingSystem.IsWindows())
                await WarnIfServerExitedAsync(_radio).ConfigureAwait(true);
            if (launchSubsystems)
            {
                _serversOurs = true;
                _launchStartedThisConnect = true;
                _serversLaunchedUtc = DateTime.UtcNow;
                _keepAliveGraceUsed = false;
            }

            IsConnected = true;
            StatusText = $"Connected {Host}:{remotePort}";
            AppendLog(_serversOurs ? "Connected (servers started by this client)." : "Connected.");
            RememberRecentHost(Host);
            // Server reports still paint the screen (cmd-091). The startup tune below
            // is the one extra send: current VFO, mode, and last-used filters, so a
            // radio swap actually tunes. Pan / smoothing / audio / NB stay as they were.
            // Sticky SPECTRUM RESOLUTION (0x5F) also heals silent spectrum if a prior
            // client left refresh blocks at 0.
            await ApplyPanResolutionAsync("connect").ConfigureAwait(true);
            await ApplySpectrumSmoothingAsync(_spectrumSmoothing, "connect").ConfigureAwait(true);
            PushAudioToRadio("connect");
            PushNbToRadio("connect");
            if (RemoteAudio)
                StartRemoteAf("connect");
            ScheduleIdentityAskIfMissing();
            // After the pan / smoothing / audio / NB pushes. Frequency, mode, and
            // last-used filters go as one startup tune (the band-button sequence),
            // once the FW model and a real VFO frequency are both known.
            await SendStartupTuneOnceAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            IsConnected = false;
            StatusText = $"Connect failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
            DisposeRadio();
        }
        finally
        {
            IsBusy = false;
            NotifyOperateCommands();
            OnPropertyChanged(nameof(ConnectButtonText));
        }
    }

    private async Task WarnIfServerExitedAsync(UdpRadioService radio)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        UdpRadioService.LaunchedServerState? exited = null;
        while (true)
        {
            foreach (var state in radio.LaunchedServerStates())
            {
                if (!state.Exited)
                    continue;
                exited = state;
                break;
            }

            if (exited != null || DateTime.UtcNow >= deadline)
                break;
            await Task.Delay(200).ConfigureAwait(true);
        }

        if (exited == null)
            return;

        string dll = exited.Value.ExitCode == -1073741515 ? ": a required DLL is missing" : "";
        string msg = exited.Value.Name
            + " exited (code " + exited.Value.ExitCode + ")"
            + dll
            + ". Logs: %LocalAppData%\\" + ClientSettingsStore.AppFolderName + "\\server\\logs";
        AppendLog(msg);
        await MsccDialog.AlertAsync(msg).ConfigureAwait(true);
    }

    private bool CanConnect() => !IsConnected && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task Disconnect()
    {
        if (IsBusy) return;
        IsBusy = true;
        CancelIdentityAsk();
        try
        {
            await PrepareDisconnectAsync(closeWindow: false).ConfigureAwait(true);
            AppendLog(_serversOurs
                ? "Disconnect (stopping servers this client started)."
                : "Disconnect (servers not started by this client - left running).");
            if (RemoteAudio && _radio != null)
            {
                try
                {
                    PushRemoteOffAndLocalAsync("disconnect").GetAwaiter().GetResult();
                }
                catch { /* ignore */ }
                StopRemoteAf(closeWindow: true);
            }
            // Best-effort clear TX before dropping UDP session
            try
            {
                ForceTxOffAsync().GetAwaiter().GetResult();
            }
            catch
            {
                // ignore
            }

            _suppressTransmitCommands = true;
            PttOn = false;
            TuneMode = false;
            _suppressTransmitCommands = false;
            TxSetByServer = false;
            TwoToneArmed = false;   // WPF 11.1.3 port: 2 TONE is never armed after Stop

            ForceStopPowerCal("disconnect");
            if (_radioCalHasStore)
                ClearRadioCalLamps();   // WPF 11.1.0 port: next radio may have no store
            ForceStopAmpCal("disconnect");
            LeaveRxIqSession("disconnect");
            ForceStopTxIqSession("disconnect");
            ForceStopFreqCal("disconnect");
            DisposeRadio();
            if (_serversOurs)
            {
                _serverStopTask = StopLocalServersAsync();
                await _serverStopTask.ConfigureAwait(true);
                _serverStopTask = null;
            }
            ResetStartupTuneFlags();
            IsConnected = false;
            StatusText = IdleStatusText();
            FrequencyText = "—";
            SmeterText = "—";
            SMeter = 0;
            AlcText = "—";
            ResetAlcMeter();
            BandText = "—";
            CurrentSpectrum = null;
            // RIT stays on screen (RIT_ON / RIT_OFFSET). It is not pushed at the next
            // connect; the server's RIT wins until the user moves the control.
        }
        finally
        {
            IsBusy = false;
            NotifyOperateCommands();
            OnPropertyChanged(nameof(ConnectButtonText));
        }
    }

    private bool CanDisconnect() => IsConnected && !IsBusy;

    private static bool IsUnsetVersion(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return true;
        string t = v.Trim();
        return t is "--" or "—" or "–";
    }

    /// <summary>WPF port: 2.5 s after connect, ask if FW or Core is still unset.</summary>
    private void ScheduleIdentityAskIfMissing()
    {
        CancelIdentityAsk();
        _identityAskPromptedThisConnect = false;
        if (!IsUnsetVersion(FirmwareText) && !IsUnsetVersion(CoreVersionText))
        {
            AppendLog("Identity: FW and Core already set — no prompt");
            return;
        }
        _identityAskTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(IdentityAskDelaySeconds) };
        _identityAskTimer.Tick += OnIdentityAskTimerTick;
        _identityAskTimer.Start();
        AppendLog($"Identity: waiting {IdentityAskDelaySeconds:0.#}s for FW/Core");
    }

    private void CancelIdentityAsk()
    {
        if (_identityAskTimer == null) return;
        _identityAskTimer.Stop();
        _identityAskTimer.Tick -= OnIdentityAskTimerTick;
        _identityAskTimer = null;
    }

    private async void OnIdentityAskTimerTick(object? sender, EventArgs e)
    {
        CancelIdentityAsk();
        if (_identityAskPromptedThisConnect) return;
        if (!IsConnected || _radio == null) return;
        bool fwMissing = IsUnsetVersion(FirmwareText);
        bool coreMissing = IsUnsetVersion(CoreVersionText);
        if (!fwMissing && !coreMissing)
        {
            AppendLog("Identity: FW and Core arrived — no prompt");
            return;
        }
        _identityAskPromptedThisConnect = true;
        var result = await MsccDialog.YesNoAsync(
            "Radio firmware / core version not received. Request identity now?",
            "MSCC").ConfigureAwait(true);
        if (!IsConnected || _radio == null)
            return;
        if (result == MsccDialog.Result.Yes)
        {
            AppendLog("Identity ask: Yes — requesting 0xB2 / 0xB3 / 0xFE");
            _ = RequestIdentityNowAsync();
        }
        else
        {
            AppendLog("Identity ask: No — keep last-session gating/title");
        }
    }

    private async Task RequestIdentityNowAsync()
    {
        if (_radio == null || !IsConnected) return;
        try
        {
            await _radio.RequestIdentityAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog($"Identity request failed: {ex.Message}");
        }
    }

    private async Task EnsureLocalServersAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            AppendLog("Launch: Linux and macOS only");
            return;
        }

        if (LocalServerLauncher.AllRunning())
        {
            _serversOurs = false;
            AppendLog("Launch: servers already running - connect only (not ours)");
            return;
        }

        int before = LocalServerLauncher.RunningCount();
        var missing = LocalServerLauncher.MissingSetupItems();
        if (missing.Count > 0)
        {
            string msg = "MSCC is not set up on this computer yet. Run MSCC Init (menu: MSCC Init), then try again.";
            AppendLog("Launch: " + msg + " missing=" + string.Join(",", missing));
            await MsccDialog.AlertAsync(msg).ConfigureAwait(true);
        }

        StatusText = "Starting servers...";
        string? ctl = LocalServerLauncher.ResolveDesktopCtl();
        string? mscc = LocalServerLauncher.ResolveMscc();
        string? vac = LocalServerLauncher.ResolveVirtualAudio();
        if (ctl != null || mscc != null)
        {
            // SWR_METER_TO_GUI=1 and an empty SWR_METER_IP only, and only when this client is about to launch the servers.
            var wrote = LinuxSwrIniSync.Apply(null);
            AppendLog(wrote.Message);
            if (wrote.SwrMeterOff)
                NoteSwrMeterOff();
            else if (wrote.Ok)
                _swrMeterOffNoted = false;
        }
        if (ctl != null)
        {
            AppendLog("Launch: mscc-desktop-ctl start");
            await LocalServerLauncher.RunAsync(ctl, "start", s => AppendLog(s), TimeSpan.FromSeconds(30)).ConfigureAwait(true);
        }
        else if (mscc != null)
        {
            if (vac != null)
            {
                try
                {
                    await LocalServerLauncher.RunAsync(vac, "", s => AppendLog(s), TimeSpan.FromSeconds(15)).ConfigureAwait(true);
                }
                catch (Exception ex) { AppendLog("Launch: virtual-audio " + ex.Message); }
            }
            AppendLog("Launch: mscc start");
            await LocalServerLauncher.RunAsync(mscc, "start", s => AppendLog(s), TimeSpan.FromSeconds(30)).ConfigureAwait(true);
        }
        else
        {
            StatusText = "mscc not installed - start the servers with MSCC Start";
            AppendLog("Launch: mscc not installed - start the servers with MSCC Start");
            AppendLog("Launch: no start command - not ours");
        }

        bool startRan = ctl != null || mscc != null;
        if (startRan && before < 3)
        {
            _serversOurs = true;
            _launchStartedThisConnect = true;
            _serversLaunchedUtc = DateTime.UtcNow;
            _keepAliveGraceUsed = false;
            if (before > 0)
                AppendLog($"Launch: partial ({before} of 3 running) - mscc start fills in, marked ours");
        }
        else if (!startRan)
            _serversOurs = false;

        StatusText = "Waiting for servers...";
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (!LocalServerLauncher.AllRunning() && DateTime.UtcNow < deadline)
            await Task.Delay(250).ConfigureAwait(true);
        await Task.Delay(3000).ConfigureAwait(true);
    }

    private async Task StopLocalServersAsync()
    {
        if (OperatingSystem.IsWindows())
            return;
        string? ctl = LocalServerLauncher.ResolveDesktopCtl();
        string? mscc = LocalServerLauncher.ResolveMscc();
        if (ctl != null)
            await LocalServerLauncher.RunAsync(ctl, "stop", s => AppendLog(s), TimeSpan.FromSeconds(20)).ConfigureAwait(true);
        else if (mscc != null)
            await LocalServerLauncher.RunAsync(mscc, "stop", s => AppendLog(s), TimeSpan.FromSeconds(20)).ConfigureAwait(true);
        _serversOurs = false;
    }

    internal async Task PrepareDisconnectAsync(bool closeWindow)
    {
        // Before abort: abort clears _freqCalRestorePending, which would look like the tab is still open.
        bool keepOpen = !closeWindow && _freqCalTabActive && !_freqCalRestorePending;
        if (FreqCalInProgress && _radio != null)
        {
            try { await _radio.AbortCalibrationAsync().ConfigureAwait(true); }
            catch { /* best effort */ }
            AppendLog(closeWindow ? "Freq Cal: run aborted (close)" : "Freq Cal: run aborted (disconnect)");
            EndFreqCalAbortDrain(closeWindow ? "close" : "disconnect");
            ResetFreqCalSessionOnStop();
            FreqCalStatus = "STOPPED";
            SetFreqCalStatusColor("idle");
        }
        if (_freqCalEntryHeld)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
                await LeaveFreqCalTab(sendToRadio: IsConnected, tabStillOpen: keepOpen)
                    .WaitAsync(cts.Token).ConfigureAwait(true);
            }
            catch { /* bounded */ }
        }
        await ClearUserSplitOnDisconnectAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Fire mscc stop before any await on window close. An async Closing handler can
    /// exit the process before PrepareForCloseAsync reaches the stop.
    /// </summary>
    public void KickOwnedServerStop()
    {
        if (!_serversOurs)
            return;
        string log = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ClientSettingsStore.AppFolderName, "logs", "mscc-launch.log");
        try { LocalServerLauncher.StartDetachedStop(log); }
        catch { /* still mark not-ours so we don't double-stop */ }
        AppendLog("Launch: close - mscc stop started (log: " + log + ")");
        _serversOurs = false;
    }

    public async Task PrepareForCloseAsync()
    {
        try
        {
            ResetStartupTuneFlags();
            CancelIdentityAsk();
            KickOwnedServerStop();
            await PrepareDisconnectAsync(closeWindow: true).ConfigureAwait(true);
            // Main window closing: stop Remote AF + CAT and close the Remote window too.
            try { StopRemoteAf(closeWindow: true); } catch { /* ignore */ }
            if (IsConnected)
            {
                SaveLastUsedForCurrentBand();
                try { ForceTxOffAsync().GetAwaiter().GetResult(); } catch { /* ignore */ }
                ForceStopPowerCal("close");
                ForceStopAmpCal("close");
                LeaveRxIqSession("close");
                ForceStopTxIqSession("close");
                ForceStopFreqCal("close");
                DisposeRadio();
                IsConnected = false;
            }
            KickOwnedServerStop();
        }
        catch (Exception ex)
        {
            AppendLog("PrepareForClose: " + ex.Message);
        }
    }

    /// <summary>
    /// Smooth ALC for the needle (WPF-style rolling mean). Maps 0–1000 legacy → 0–100.
    /// </summary>
    private void ApplyAlcMeterSample(int raw)
    {
        int sample = raw > 100 ? Math.Clamp(raw / 10, 0, 100) : Math.Clamp(raw, 0, 100);

        _alcSampleRing[_alcSampleIndex] = sample;
        _alcSampleIndex = (_alcSampleIndex + 1) % _alcSampleRing.Length;
        if (_alcSampleCount < _alcSampleRing.Length)
            _alcSampleCount++;

        long sum = 0;
        for (int i = 0; i < _alcSampleCount; i++)
            sum += _alcSampleRing[i];

        AlcValue = (sum + _alcSampleCount / 2.0) / _alcSampleCount;
        AlcText = ((int)Math.Round(AlcValue)).ToString(CultureInfo.InvariantCulture);
        KickAlcIdleTimer();
    }

    private void MaybeZeroAlcMeterOnRx()
    {
        if (PttOn || TuneMode)
            return;
        _alcIdleTimer?.Stop();
        if (AlcValue != 0 || _alcSampleCount != 0)
        {
            ResetAlcMeter();
            AppendLog("ALC meter zeroed (PTT/TUN off → RX)");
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
                AppendLog($"ALC meter zeroed (no samples for {AlcIdleTimeoutSeconds}s)");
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
        AlcText = "0";
    }

    /// <summary>
    /// Map radio dBm (CMD_GET_SET_SMETER) to analog units 0–15 (WPF Db_to_Smeter).
    /// S9 = −73 dBm; S1–S9 at 6 dB/S-unit; above S9 in 10 dB steps (capped at 12 / S9+30).
    /// </summary>
    private static int DbToSmeter(int dbm)
    {
        if (dbm <= -130)
            return 0;

        if (dbm <= -73)
        {
            // cmd-070: nearest S unit, a tie goes up (WPF): −76…−73 = S9, −82…−77 = S8.
            int smeterValue = 9 + (int)Math.Floor((dbm + 73) / 6.0 + 0.5);
            return smeterValue < 1 ? 1 : smeterValue;
        }

        // Above S9: 10 dB steps (S9+10, S9+20, S9+30)
        int dbOverS9 = dbm + 73;
        int overValue = (dbOverS9 + 5) / 10; // round nearest
        if (overValue <= 0)
            return 9;
        if (overValue >= 3)
            return 12; // firmware limit
        return 9 + overValue;
    }

    /// <summary>
    /// cmd-073: smooth needle. dBm → fractional S units on the meter's own scale:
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

    private static string FormatSmeterReading(int units)
    {
        if (units <= 0) return "S0";
        if (units <= 9) return $"S{units}";
        return $"S9+{(units - 9) * 10}";
    }

    private void ApplySmeterSample(int dbm)
    {
        SMeterDbm = dbm;
        int units = DbToSmeter(dbm);
        SMeter = DbToSmeterNeedle(dbm); // cmd-073: smooth needle (was the whole S unit)
        SmeterText = FormatSmeterReading(units);
    }

    public Task TuneFromSpectrumAsync(long frequencyHz)
    {
        // WPF port: AUTO SNAP — 1 kHz rounds to nearest (half up), 500 / 100 Hz round down; not in CW
        var sw = SpectrumDisplaySettings.Instance;
        if (sw.AutoSnap && !string.Equals(ActiveModeString, "CW", StringComparison.OrdinalIgnoreCase))
        {
            long snapped = ApplyAutoSnap(frequencyHz, sw.AutoSnapStepHz);
            if (snapped != frequencyHz)
            {
                AppendLog($"AUTO SNAP: {frequencyHz} → {snapped} (step={sw.AutoSnapStepHz} Hz)");
                frequencyHz = snapped;
            }
        }
        return ApplyFrequencyAsync(frequencyHz, "click-to-tune");
    }

    internal static long ApplyAutoSnap(long freqHz, int snap)
    {
        if (freqHz < 0) freqHz = 0;
        if (snap <= 0) return freqHz;
        int delta = (int)(freqHz % snap);
        if (delta == 0) return freqHz;
        if (snap == 1000)
            return delta > snap / 2 ? freqHz + (snap - delta) : freqHz - delta;
        return freqHz - delta;
    }

    // ── Main window placement (Ron 2026-11-05): restored at start, saved when moved / resized ──
    private int _windowX, _windowY, _windowWidth, _windowHeight;
    private bool _windowMaximized;

    /// <summary>Saved placement; width 0 = nothing saved yet (use the default size).</summary>
    internal (int X, int Y, int Width, int Height, bool Maximized) SavedWindowPlacement =>
        (_windowX, _windowY, _windowWidth, _windowHeight, _windowMaximized);

    /// <summary>Called by MainWindow when it moves, resizes or (un)maximizes.</summary>
    internal void RememberWindowPlacement(int x, int y, int width, int height, bool maximized)
    {
        if (maximized)
        {
            if (_windowMaximized) return;
            _windowMaximized = true;   // keep the last normal size for un-maximize
        }
        else
        {
            if (!_windowMaximized && _windowX == x && _windowY == y
                && _windowWidth == width && _windowHeight == height) return;
            _windowMaximized = false;
            _windowX = x; _windowY = y;
            _windowWidth = width; _windowHeight = height;
        }
        ScheduleSaveClientSettings();
    }

    // ── WPF port: TIME DISPLAY clock bar (LOCAL / UTC) above the spectrum ──
    [ObservableProperty] private bool _timeDisplayOn;
    [ObservableProperty] private string _localTimeDisplay = "";
    [ObservableProperty] private string _localDateDisplay = "";
    [ObservableProperty] private string _utcTimeDisplay = "";
    [ObservableProperty] private string _utcDateDisplay = "";
    private DispatcherTimer? _clockTimer;

    partial void OnTimeDisplayOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (value)
        {
            UpdateTimeDisplays();
            if (_clockTimer == null)
            {
                _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _clockTimer.Tick += (_, _) => UpdateTimeDisplays();
                _clockTimer.Start();
            }
        }
        else
        {
            _clockTimer?.Stop();
            _clockTimer = null;
        }
    }

    private void UpdateTimeDisplays()
    {
        var now = DateTime.Now;
        var utc = DateTime.UtcNow;
        LocalTimeDisplay = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        LocalDateDisplay = now.ToString("dd.MM.yy", CultureInfo.InvariantCulture);
        UtcTimeDisplay = utc.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        UtcDateDisplay = utc.ToString("dd.MM.yy", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// VFO A mouse wheel with left-rail Step (fallback when not over a digit).
    /// </summary>
    public Task NudgeFrequencyAsync(int direction) =>
        NudgeFrequencyByDigitAsync(direction, GetCurrentStepHz(), quantize: false, vfoA: UseVfoA);

    public long GetCurrentStepHz() => StepChoicesHz[_stepIndex];

    /// <summary>
    /// Digit-position wheel: step = 10^n from hovered digit; quantize zeros lower digits (WPF style).
    /// Tunes the VFO under the pointer and selects it if needed.
    /// </summary>
    public async Task NudgeFrequencyByDigitAsync(int direction, long stepHz, bool quantize, bool vfoA)
    {
        if (direction == 0 || stepHz <= 0)
            return;

        // Split keeps the receiver on VFO A. A VFO B wheel updates the TX frequency only.
        if (!vfoA && SplitOn && !IsFmOffsetActive())
        {
            long currentB = _vfoBFrequencyHz;
            long baseB = quantize ? currentB - (currentB % stepHz) : currentB;
            long txHz = Math.Clamp(baseB + direction * stepHz, 10_000, 60_000_000);
            _vfoBFrequencyHz = txHz;
            VfoBDisplayMhz = FormatMhz(txHz);
            if (_radio != null && IsConnected)
            {
                try
                {
                    await _radio.SetSplitTxFreqAsync(txHz).ConfigureAwait(true);
                    StatusText = $"Split TX B {FormatMhz(txHz)}";
                    AppendLog($"Split TX B {txHz} [{(quantize ? $"digit±{stepHz}" : $"wheel±{stepHz}")}]");
                }
                catch (Exception ex)
                {
                    StatusText = $"Split TX failed: {ex.Message}";
                    AppendLog($"ERROR: {ex.Message}");
                }
            }
            ScheduleSaveClientSettings();
            return;
        }

        // Select the VFO being tuned
        if (vfoA && !UseVfoA)
            await SelectVfoAsync(useVfoA: true).ConfigureAwait(true);
        else if (!vfoA && UseVfoA)
            await SelectVfoAsync(useVfoA: false).ConfigureAwait(true);

        long current = vfoA ? _frequencyHz : _vfoBFrequencyHz;
        long baseFreq = quantize ? current - (current % stepHz) : current;
        long hz = Math.Clamp(baseFreq + direction * stepHz, 10_000, 60_000_000);
        await ApplyFrequencyAsync(hz, quantize ? $"digit±{stepHz}" : $"wheel±{stepHz}").ConfigureAwait(true);
    }

    // ----- Frequency (live) -----

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task SetFrequencyAsync()
    {
        if (!TryParseMhz(FrequencyMhzEdit, out long hz))
        {
            StatusText = "Invalid MHz";
            return;
        }
        await ApplyFrequencyAsync(hz, "Set").ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task TuneUpAsync()
    {
        long step = StepChoicesHz[_stepIndex];
        long hz = Math.Clamp(_frequencyHz + step, 10_000, 60_000_000);
        await ApplyFrequencyAsync(hz, $"+{FormatStep(step)}").ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task TuneDownAsync()
    {
        long step = StepChoicesHz[_stepIndex];
        long hz = Math.Clamp(_frequencyHz - step, 10_000, 60_000_000);
        await ApplyFrequencyAsync(hz, $"-{FormatStep(step)}").ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void CycleStep()
    {
        _stepIndex = (_stepIndex + 1) % StepChoicesHz.Length;
        StepLabel = FormatStep(StepChoicesHz[_stepIndex]);
        AppendLog($"Step → {StepLabel}");
        ScheduleSaveClientSettings();
        // The server never reports step. WPF sends it when the user changes it, not at connect.
        if (_radio != null)
            _ = _radio.SetStepAsync(_stepIndex);
    }

    /// <summary>Cycle active low cut; send when connected; refresh spectrum passband marker.</summary>
    [RelayCommand]
    private void CycleLowCut()
    {
        _lowCutIndex = (_lowCutIndex + 1) % LowCutLabels.Length;
        LowCutLabel = LowCutLabels[_lowCutIndex];
        int hz = LowCutHzValues[_lowCutIndex];
        RefreshSpectrumFilterOverlay();
        ScheduleSaveClientSettings();
        ScheduleSaveLastUsed();
        if (CanOperate())
            _ = SendFilterLowAsync(hz);
        else
            AppendLog($"Lo cut → {LowCutLabel} (not connected)");
    }

    private static int HighCutCount(string mode) => IsDigUMode(mode) ? 7 : 5;

    private static int NormalizeHighCut(int idx, string mode)
    {
        string m = CanonicalMode(mode);
        if (m == "DIG-U")
            return ((idx % 7) + 7) % 7;
        if (string.IsNullOrEmpty(m) || m == "TUNE")
            return Math.Clamp(idx, 0, 6);
        if (idx < 0)
            return ((idx % 5) + 5) % 5;
        return idx > 4 ? 4 : idx;
    }

    private void CoerceHighCutForMode(string reason)
    {
        int n = NormalizeHighCut(_highCutIndex, ActiveModeString);
        if (n == _highCutIndex)
            return;
        int old = _highCutIndex;
        _highCutIndex = n;
        HighCutLabel = HighCutLabels[_highCutIndex];
        RefreshSpectrumFilterOverlay();
        if (CanOperate())
            _ = SendFilterHighAsync(HighCutHzValues[_highCutIndex]);
        AppendLog($"Hi cut {HighCutLabels[Math.Clamp(old, 0, HighCutLabels.Length - 1)]} is DIG-U only -> {HighCutLabel} ({reason})");
        ScheduleSaveClientSettings();
    }

    [RelayCommand]
    private void CycleHighCut()
    {
        string mode = ActiveModeString;
        int n = HighCutCount(mode);
        _highCutIndex = (NormalizeHighCut(_highCutIndex, mode) + 1) % n;
        HighCutLabel = HighCutLabels[_highCutIndex];
        int hz = HighCutHzValues[_highCutIndex];
        RefreshSpectrumFilterOverlay();
        ScheduleSaveClientSettings();
        ScheduleSaveLastUsed();
        if (CanOperate())
            _ = SendFilterHighAsync(hz);
        else
            AppendLog($"Hi cut → {HighCutLabel} (not connected)");
    }

    [RelayCommand]
    private void CycleCwFilter()
    {
        _cwFilterIndex = (_cwFilterIndex + 1) % CwFilterLabels.Length;
        CwFilterLabel = CwFilterLabels[_cwFilterIndex];
        RefreshSpectrumFilterOverlay();
        ScheduleSaveClientSettings();
        ScheduleSaveLastUsed();
        if (CanOperate())
            _ = SendCwFilterAsync(_cwFilterIndex);
        else
            AppendLog($"CW filter → {CwFilterLabel} (not connected)");
    }

    private async Task SendFilterLowAsync(int hz)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetFilterLowAsync(hz).ConfigureAwait(true);
            AppendLog($"Sent Lo cut {hz} Hz ({LowCutLabel})");
        }
        catch (Exception ex) { AppendLog($"Lo cut error: {ex.Message}"); }
    }

    private async Task SendFilterHighAsync(int hz)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetFilterHighAsync(hz).ConfigureAwait(true);
            AppendLog($"Sent Hi cut {hz} Hz ({HighCutLabel})");
        }
        catch (Exception ex) { AppendLog($"Hi cut error: {ex.Message}"); }
    }

    private async Task SendCwFilterAsync(int index)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetCwFilterAsync(index).ConfigureAwait(true);
            AppendLog($"Sent CW filter index {index} ({CwFilterLabel})");
        }
        catch (Exception ex) { AppendLog($"CW filter error: {ex.Message}"); }
    }

    // ----- RX/TX tab default filters + TX BW -----

    partial void OnLowCutDefaultIndexChanged(int value)
    {
        if (_suppressDefaultFilterSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, LowCutOptions.Count - 1);
        _ = SendDefaultFilterAsync(
            () => _radio.SetDefaultLowCutAsync(value),
            $"Default Lo cut index {value} ({LowCutOptions[value]})");
    }

    partial void OnHighCutDefaultIndexChanged(int value)
    {
        if (_suppressDefaultFilterSend || !CanOperate() || _radio == null) return;
        if (value < 0 || value > 4)
        {
            AppendLog($"Default Hi cut send ignored: {value}");
            return;
        }
        _ = SendDefaultFilterAsync(
            () => _radio.SetDefaultHighCutAsync(value),
            $"Default Hi cut index {value} ({HighCutOptions[value]})");
    }

    partial void OnCwFilterDefaultIndexChanged(int value)
    {
        if (_suppressDefaultFilterSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, CwFilterOptions.Count - 1);
        _ = SendDefaultFilterAsync(
            () => _radio.SetDefaultCwFilterAsync(value),
            $"Default CW filter index {value} ({CwFilterOptions[value]})");
    }

    partial void OnTxDefaultIndexChanged(int value)
    {
        if (_suppressDefaultFilterSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, TxOptions.Count - 1);
        _ = SendDefaultFilterAsync(
            () => _radio.SetDefaultTxAsync(value),
            $"Default TX index {value} ({TxOptions[value]})");
    }

    partial void OnTxBandwidthIndexChanged(int value)
    {
        if (!CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, TxOptions.Count - 1);
        _ = SendDefaultFilterAsync(
            () => _radio.SetTxBandwidthAsync(value),
            $"TX BW index {value} ({TxOptions[value]})");
    }

    private async Task SendDefaultFilterAsync(Func<Task> send, string okMsg)
    {
        try
        {
            await send().ConfigureAwait(true);
            AppendLog($"Sent {okMsg}");
        }
        catch (Exception ex)
        {
            AppendLog($"Filter default error: {ex.Message}");
        }
    }

    private void ApplyReportedDefaultIndex(Action apply)
    {
        _suppressDefaultFilterSend = true;
        try { apply(); }
        finally { _suppressDefaultFilterSend = false; }
    }

    private static bool TryParsePort(string? text, out int port)
    {
        port = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        if (!int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port))
            return false;
        return port is >= 1 and <= 65535;
    }

    // ----- AGC / AMP / CMP / MON / NB / NR / AN -----

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void CycleAgc() => AgcLevel = (AgcLevel + 1) % 3;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void ToggleAmp() => AmpOn = !AmpOn;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void SelectQrp()
    {
        if (!AmpOn) return;
        AmpOn = false;
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void SelectFullPower()
    {
        if (AmpOn) return;
        AmpOn = true;
    }

    [RelayCommand(CanExecute = nameof(CanToggleCompression))]
    private void ToggleCompression() => CompressionOn = !CompressionOn;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void ToggleMonitor() => MonitorOn = !MonitorOn;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void ToggleNb() => NbOn = !NbOn;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void ToggleNr() => NrOn = !NrOn;

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private void ToggleAn() => AnOn = !AnOn;

    partial void OnAgcLevelChanged(int value)
    {
        value = Math.Clamp(value, 0, 2);
        AgcButtonText = value switch
        {
            1 => "MED",
            2 => "FST",
            _ => "SLO"
        };
        ScheduleSaveClientSettings();
        if (_suppressAgcCommand || !CanOperate()) return;
        _ = SendAgcLevelAsync(value);
    }

    partial void OnAgcFastReleaseChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAgcCommand || !CanOperate()) return;
        _ = SendAgcFastReleaseAsync(Math.Clamp(value, 0, 2000));
    }

    partial void OnAmpOnChanged(bool value)
    {
        OnPropertyChanged(nameof(IsPowerCalTabEnabled));
        OnPropertyChanged(nameof(IsAmpCalTabEnabled));
        OnPropertyChanged(nameof(IsTxIqTabEnabled));
        OnPropertyChanged(nameof(PowerCalTabHint));
        OnPropertyChanged(nameof(AmpCalTabHint));
        OnPropertyChanged(nameof(TxIqTabHint));
        OnPropertyChanged(nameof(QrpMode));
        OnPropertyChanged(nameof(FullPower));
        ScheduleSaveClientSettings();
        AppendLog($"PA path: AMP/Full Power={(value ? "on" : "off")} (QRP={!value})");

        // Mutual exclusion with cal sessions
        if (value)
        {
            ForceStopPowerCal("AMP on");
            ForceStopTxIqSession("AMP on — TX IQ requires QRP");
        }
        else
            ForceStopAmpCal("AMP off");

        if (_suppressAmpCommand || !CanOperate()) return;
        _ = SendAmpAsync(value);
    }

    // WPF cmd-074 port: no ALC button; trans keeps ALC always on, the client never sends ALC on/off.
    partial void OnAlcOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
    }

    partial void OnSmeterHoldChanged(bool value)
    {
        if (!_suppressSettingsSave)
            AppendLog($"Meter: S HOLD={(value ? "on" : "off")} Peak={(SmeterPeak ? "on" : "off")}");
        ScheduleSaveClientSettings();
    }

    partial void OnSmeterPeakChanged(bool value)
    {
        if (!_suppressSettingsSave)
            AppendLog($"Meter: S HOLD={(SmeterHold ? "on" : "off")} Peak={(value ? "on" : "off")}");
        ScheduleSaveClientSettings();
    }

    partial void OnSmeterShowDbmChanged(bool value) => ScheduleSaveClientSettings();

    partial void OnAlcHoldChanged(bool value)
    {
        if (!_suppressSettingsSave)
            AppendLog($"Meter: ALC HOLD={(value ? "on" : "off")} Peak={(AlcPeak ? "on" : "off")}");
        ScheduleSaveClientSettings();
    }

    partial void OnAlcPeakChanged(bool value)
    {
        if (!_suppressSettingsSave)
            AppendLog($"Meter: ALC HOLD={(AlcHold ? "on" : "off")} Peak={(value ? "on" : "off")}");
        ScheduleSaveClientSettings();
    }

    partial void OnCompressionOnChanged(bool value)
    {
        // Remember preferred CMP only while on phones (P); digital forces CMP off.
        if (!_suppressCompressionCommand && !IsDigitalAudio)
            _sessionCompressionOn = value;
        ScheduleSaveClientSettings();

        if (_suppressCompressionCommand || !CanOperate()) return;
        _ = SendCompressionStateAsync(value);
    }

    // ----- Audio levels + path -----

    partial void OnPVolumeChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAudioSend || !CanOperate()) return;
        _ = SendAudioAsync(
            () => _radio!.SetPhonesVolumeLevelAsync(Math.Clamp(value, 0, 100)),
            $"Phones Vol {value}");
    }

    partial void OnPMicGainChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAudioSend || !CanOperate()) return;
        _ = SendAudioAsync(
            () => _radio!.SetPhonesMicGainLevelAsync(Math.Clamp(value, 0, 100)),
            $"Phones Mic {value}");
    }

    partial void OnDVolumeChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAudioSend || !CanOperate()) return;
        if (RemoteAudio)
        {
            AppendLog($"Digital Vol {value} skipped (Remote)");
            return;
        }
        _ = SendAudioAsync(
            () => _radio!.SetDigitalVolumeLevelAsync(Math.Clamp(value, 0, 100)),
            $"Digital Vol {value}");
    }

    partial void OnDMicGainChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAudioSend || !CanOperate()) return;
        if (RemoteAudio)
        {
            AppendLog($"Digital Mic {value} skipped (Remote MSA1)");
            return;
        }
        _ = SendAudioAsync(
            () => _radio!.SetDigitalMicGainLevelAsync(Math.Clamp(value, 0, 100)),
            $"Digital Mic {value}");
    }

    private byte LocalAudioOpcode() =>
        IsDigitalAudio ? Opcodes.DIGITAL_SOUND_DEVICE : Opcodes.PHONES_SOUND_DEVICE;

    private byte RemoteWireOpcode() =>
        RemoteDigitalAudio ? Opcodes.REMOTE_DIGITAL_SOUND_DEVICE : Opcodes.REMOTE_SOUND_DEVICE;

    internal float RemoteMicVolumeLinear() =>
        (RemoteDigitalAudio ? RemoteDigitalMicVolume : RemoteMicVolume) / 100f;

    partial void OnRemoteMicVolumeChanged(int value) => ScheduleSaveClientSettings();
    partial void OnRemoteDigitalMicVolumeChanged(int value) => ScheduleSaveClientSettings();

    /// <summary>Send the noise blanker state (0x80 / 0x81 / 0x82) at every connect, so recv
    /// always matches what the client shows (recv starts with NB on until told). As WPF 11.10.</summary>
    private void PushNbToRadio(string reason)
    {
        if (_radio == null) return;
        int pulse = Math.Clamp(NbPulse, 50, 510);
        int thr = Math.Clamp(NbThreshold, 1, 1000);
        _ = SendNbPulseAsync(pulse);
        _ = SendNbThresholdAsync(thr);
        _ = SendNbOnAsync(NbOn);
        AppendLog($"NB pushed ({reason}): {(NbOn ? "ON" : "OFF")}, pulse {pulse} uS, threshold {thr}");
    }

    private void PushAudioToRadio(string reason)
    {
        if (_suppressAudioSend) return;
        if (_radio == null || !IsConnected)
        {
            AppendLog($"Audio not sent (not connected) ({reason})");
            return;
        }

        if (RemoteAudio)
        {
            var ip = _radio.GetLocalIPv4ToRemote();
            if (ip is null)
            {
                AppendLog($"Remote RX HOST failed — no IPv4 route to {Host} ({reason})");
                return;
            }
            _lastRemoteRxHost = ip;
            _ = PushRemoteRxAndModeAsync(ip, enable: true, reason);
        }
        else
            _ = PushRemoteOffAndLocalAsync(reason);
    }

    private async Task PushRemoteRxAndModeAsync(System.Net.IPAddress ip, bool enable, string reason)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetRemoteRxAsync(ip, MsccAudioProtocol.DefaultPort, enable, RemoteMonitorAtRadio)
                .ConfigureAwait(true);
            _remoteRxSent = enable;
            if (enable)
            {
                byte mode = RemoteWireOpcode();
                await _radio.SetAudioDeviceAsync(mode).ConfigureAwait(true);
                string label = mode == Opcodes.REMOTE_DIGITAL_SOUND_DEVICE ? "R-Digital (3)" : "R-Phones (2)";
                AppendLog($"Remote RX HOST={ip}:9100 enable=1 monitor={(RemoteMonitorAtRadio ? 1 : 0)} → {label} ({reason})");
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Remote RX send failed: {ex.Message}");
        }
    }

    private async Task PushRemoteOffAndLocalAsync(string reason)
    {
        if (_radio == null) return;
        try
        {
            if (_remoteRxSent)
            {
                var ip = _lastRemoteRxHost ?? _radio.GetLocalIPv4ToRemote()
                         ?? System.Net.IPAddress.Loopback;
                await _radio.SetRemoteRxAsync(ip, MsccAudioProtocol.DefaultPort, enable: false, RemoteMonitorAtRadio)
                    .ConfigureAwait(true);
                _remoteRxSent = false;
            }
            byte local = LocalAudioOpcode();
            await _radio.SetAudioDeviceAsync(local).ConfigureAwait(true);
            AppendLog($"Remote RX off → {(local == 0 ? "Digital (0)" : "Phones (1)")} ({reason})");
        }
        catch (Exception ex)
        {
            AppendLog($"Remote RX off failed: {ex.Message}");
        }
    }

    partial void OnIsDigitalAudioChanged(bool value)
    {
        OnPropertyChanged(nameof(AudioPathButtonText));
        OnPropertyChanged(nameof(IsPhonesAudio));
        OnPropertyChanged(nameof(RemoteAudioCheckboxEnabled));
        ToggleCompressionCommand.NotifyCanExecuteChanged();
        ScheduleSaveClientSettings();

        if (_suppressAudioSend) return;

        if (value)
        {
            if (CompressionOn)
            {
                CompressionOn = false;
                AppendLog("CMP forced OFF for digital audio (D)");
            }
        }
        else if (CanOperate())
        {
            if (CompressionOn != _sessionCompressionOn)
                CompressionOn = _sessionCompressionOn;
            else if (!_suppressCompressionCommand)
                _ = SendCompressionStateAsync(_sessionCompressionOn);
            AppendLog($"CMP restored for phones (P): {_sessionCompressionOn}");
        }

        // Local path must not poke Remote window / MSA1 seat.
        if (RemoteAudio)
            return;
        PushAudioToRadio(value ? "path→D" : "path→P");
    }

    partial void OnRemoteDigitalAudioChanged(bool value)
    {
        OnPropertyChanged(nameof(AudioPathButtonText));
        ScheduleSaveClientSettings();   // REMOTE_DIGITAL: next Remote opens on the same path
        if (!_suppressAudioSend)
            UpdateRemoteDigitalTxGuard();
        if (_suppressAudioSend || !RemoteAudio) return;
        PushAudioToRadio(value ? "R-path→D" : "R-path→P");
        ApplyRemoteAfDevicesAndRestart(value ? "R-path→D" : "R-path→P");
        if (value) StartRemoteCat(); else StopRemoteCat();
        _remoteAfWindow?.RefreshPath();
    }

    partial void OnRemoteAudioChanged(bool value)
    {
        OnPropertyChanged(nameof(AudioPathButtonText));
        OnPropertyChanged(nameof(DigitalControlsEnabled));
        OnPropertyChanged(nameof(LocalAudioPathEnabled));
        SelectPhonesAudioCommand.NotifyCanExecuteChanged();
        SelectDigitalAudioCommand.NotifyCanExecuteChanged();
        ScheduleSaveClientSettings();
        if (_suppressAudioSend) return;
        if (value && !IsRemoteAudioAllowed)
        {
            _suppressAudioSend = true;
            try { RemoteAudio = false; }
            finally { _suppressAudioSend = false; }
            AppendLog("Remote blocked: this computer's own servers own CAT (connected to " + (Host ?? "").Trim() + "). Connect-only to a remote host.");
            UpdateRemoteDigitalTxGuard();
            return;
        }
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
    }

    partial void OnRemoteMonitorAtRadioChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAudioSend) return;
        if (RemoteAudio && IsConnected)
            PushAudioToRadio("monitor");
    }

    internal void StartRemoteAf(string reason)
    {
        if (!IsRemoteAudioAllowed)
        {
            AppendLog($"Remote AF not started ({reason}): loopback / local CAT");
            return;
        }
        RemoteAf ??= new RemoteAfEngine();
        RemoteAf.Log -= OnRemoteAfEngineLog;
        RemoteAf.Log += OnRemoteAfEngineLog;
        RemoteAf.PlayVolume = RemotePlayVolume / 100f;
        RemoteAf.MicVolume = RemoteMicVolumeLinear();
        RemoteAf.PlayMuted = RemotePlayMute;
        AppendLog($"Remote AF stop-before-open ({reason})");
        try { RemoteAf.Stop(); } catch { /* ignore */ }
        ApplyRemoteAfDevices();
        RemoteAf.MicVolume = RemoteMicVolumeLinear();
        UpdateRemoteDigitalTxGuard();
        bool rxOk = false, micOk = false;
        string host = string.IsNullOrWhiteSpace(Host) ? "127.0.0.1" : Host.Trim();
        try
        {
            RemoteAf.StartRx(host);
            rxOk = true;
        }
        catch (Exception ex)
        {
            AppendLog("RX start: " + ex.Message);
        }
        try
        {
            RemoteAf.StartMic(host);
            micOk = true;
        }
        catch (Exception ex)
        {
            AppendLog("Mic start: " + ex.Message);
        }
        if (!rxOk || !micOk)
        {
            try { RemoteAf.Stop(); } catch { /* ignore */ }
            AppendLog($"Remote AF start aborted ({reason}) rxOk={rxOk} micOk={micOk} — stopped clean");
            ShowRemoteAfWindow();
            return;
        }
        string seat = RemoteDigitalAudio ? "Digital VAC" : "Phones";
        AppendLog($"Remote AF started ({reason}) {seat} TX host={host}:9101 micVol={RemoteAf.MicVolume:0.00}");
        if (RemoteDigitalAudio)
            StartRemoteCat();
        else
        {
            StopRemoteCat();
            AppendLog("CAT idle (phones remote — PTT/tune in MSCC)");
        }
        ShowRemoteAfWindow();
        UpdateRemoteDigitalTxGuard();
    }

    internal void StopRemoteAf(bool closeWindow)
    {
        StopRemoteCat();
        try { RemoteAf?.Stop(); } catch { /* ignore */ }
        if (closeWindow)
            CloseRemoteAfWindow();
        UpdateRemoteDigitalTxGuard();
    }

    private void StartRemoteCat()
    {
        try
        {
            RemoteCat?.Stop();
#if MSCC_WINDOWS_AUDIO
            if (OperatingSystem.IsWindows())
                RemoteCat = new WindowsKenwoodCat();
            else
                RemoteCat = new KenwoodCatPort();
#else
            RemoteCat = new KenwoodCatPort();
#endif
            RemoteCat.Log += OnRemoteAfEngineLog;
            var cat = RemoteCat.Engine;
            cat.GetFrequencyHz = () => _frequencyHz;
            cat.GetTransmitting = () => PttOn;
            cat.GetModeDigit = () => KenwoodTs2000.ModeDigitFromName(ModeText);
            cat.SetFrequencyHz = hz => Dispatcher.UIThread.Post(() => _ = ApplyFrequencyAsync(hz, "CAT FA"));
            cat.SetModeDigit = d => Dispatcher.UIThread.Post(() =>
            {
                string mode = KenwoodTs2000.ModeNameFromDigit(d, preferDigU: RemoteDigitalAudio);
                _ = SetModeAsync(mode);
            });
            cat.SetPtt = tx => Dispatcher.UIThread.Post(() => { PttOn = tx; });
            // WSJT-X right-click Tune (AC111;) = press TUN, as ms-sdr does locally.
            cat.GetTuning = () => TuneMode;
            cat.SetTune = on => Dispatcher.UIThread.Post(() => { if (TuneMode != on) TuneMode = on; });
            RemoteCat.Start();
#if MSCC_WINDOWS_AUDIO
            if (OperatingSystem.IsWindows())
                NoteWindowsCatOpenWarning();
#endif
        }
        catch (Exception ex)
        {
            AppendLog($"CAT start failed: {ex.Message}");
        }
    }

#if MSCC_WINDOWS_AUDIO
    [SupportedOSPlatform("windows")]
    private void NoteWindowsCatOpenWarning()
    {
        if (RemoteCat is WindowsKenwoodCat winCat && !string.IsNullOrEmpty(winCat.OpenWarning))
            StatusText = winCat.OpenWarning;
    }
#endif

    private void StopRemoteCat()
    {
        try
        {
            if (RemoteCat != null)
            {
                RemoteCat.Log -= OnRemoteAfEngineLog;
                RemoteCat.Stop();
                AppendLog("CAT closed (Remote off)");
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
#if !MSCC_WINDOWS_AUDIO
            if (!string.IsNullOrEmpty(PortAudioNative.LoadedLibraryPath))
                AppendLog($"PortAudio: {PortAudioNative.LoadedLibraryPath}");
#endif
            AppendLog($"R-Digital VAC {DescribeAf(RemoteAfEngine.PlayDevices, play, "play")} | {DescribeAf(RemoteAfEngine.MicDevices, mic, "mic")}");
        }
        else
        {
            RemoteAf.ApplyEq(RemoteEqEnabled, RemoteEqLowDb, RemoteEqMidDb, RemoteEqHighDb);
            AppendLog($"R-Phones {DescribeAf(RemoteAfEngine.PlayDevices, play, "play")} | {DescribeAf(RemoteAfEngine.MicDevices, mic, "mic")}");
        }
    }

    // Digital with nothing saved: the client's own pair first, then the server kit's VirtualA/B.
    private static readonly string[] DigiPlayDefaults = { "MSCC_Remote_RX", "MSCC Remote RX" };
    // PortAudio (Pulse) lists the internal name, e.g. "MSCC_Remote_TX.monitor".
    private static readonly string[] DigiMicDefaults = { "MSCC_Remote_TX.monitor", "Monitor of MSCC_Remote_TX" };

    /// <summary>Playback device for the current Remote path (saved name, then defaults).</summary>
    internal int ResolveRemotePlayDevice()
    {
        var devs = RemoteAfEngine.PlayDevices;
        if (RemoteDigitalAudio)
        {
            int i = FindSavedAfDevice(devs, RemoteDigiPlayDeviceName);
            if (i >= 0) return i;
#if MSCC_WINDOWS_AUDIO
            if (OperatingSystem.IsWindows())
                return ResolveWindowsCardDevice(devs, digital: true, play: true);
#endif
            foreach (string n in DigiPlayDefaults)
            {
                i = FindNamedAfDevice(devs, n);
                if (i >= 0) return i;
            }
            return FindNamedAfDevice(devs, LinuxDigitalIni.DigitalSpeaker);
        }
        int p = FindSavedAfDevice(devs, RemotePlayDeviceName);
        if (p >= 0) return p;
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return ResolveWindowsCardDevice(devs, digital: false, play: true);
#endif
        return RemotePlayDeviceIndex;
    }

    /// <summary>Capture device for the current Remote path (saved name, then defaults).</summary>
    internal int ResolveRemoteMicDevice()
    {
        var devs = RemoteAfEngine.MicDevices;
        if (RemoteDigitalAudio)
        {
            int i = FindSavedAfDevice(devs, RemoteDigiMicDeviceName);
            if (i >= 0) return i;
#if MSCC_WINDOWS_AUDIO
            if (OperatingSystem.IsWindows())
                return ResolveWindowsCardDevice(devs, digital: true, play: false);
#endif
            foreach (string n in DigiMicDefaults)
            {
                i = FindNamedAfDevice(devs, n);
                if (i >= 0) return i;
            }
            return FindNamedAfDevice(devs, LinuxDigitalIni.DigitalMic);
        }
        int m = FindSavedAfDevice(devs, RemoteMicDeviceName);
        if (m >= 0) return m;
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return ResolveWindowsCardDevice(devs, digital: false, play: false);
#endif
        return RemoteMicDeviceIndex;
    }

#if MSCC_WINDOWS_AUDIO
    /// <summary>
    /// Windows card, then VAC on Digital. Phones falls through to the default device (-1).
    /// Reads the host INI files. Does not write them.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static int ResolveWindowsCardDevice(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices,
        bool digital, bool play)
    {
        var card = WindowsAudioConfig.Load();
        string saved = digital
            ? (play ? card.DigitalSpeaker : card.DigitalMic)
            : (play ? card.OperatorSpeaker : card.OperatorMic);
        int i = FindWindowsNamedAfDevice(devices, saved);
        if (i >= 0) return i;
        if (digital)
        {
            i = FindVacAfDevice(devices);
            if (i >= 0) return i;
        }
        return -1;
    }

    /// <summary>WPF FindNamedAfDevice (MainViewModel.cs 1145-1161), on the MME tuple.</summary>
    [SupportedOSPlatform("windows")]
    private static int FindWindowsNamedAfDevice(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices,
        string savedKey)
    {
        string want = (savedKey ?? "").Trim();
        if (string.IsNullOrEmpty(want) || devices == null)
            return -1;
        foreach (var d in devices)
        {
            if (d.Index < 0) continue;
            string key = WindowsAudioConfig.ToMatchKey(d.Name);
            if (string.Equals(key, want, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(d.Name) && d.Name.Contains(want, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(key) && want.StartsWith(key, StringComparison.OrdinalIgnoreCase)))
                return d.Index;
        }
        return -1;
    }

    private static readonly string[] VacNameHints = { "CABLE", "VB-Audio", "Virtual Cable", "VirtualA", "VirtualB" };

    /// <summary>WPF FindVacAfDevice (MainViewModel.cs 1164-1178).</summary>
    private static int FindVacAfDevice(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices)
    {
        if (devices == null) return -1;
        foreach (var d in devices)
        {
            if (d.Index < 0 || string.IsNullOrEmpty(d.Name)) continue;
            foreach (string hint in VacNameHints)
            {
                if (d.Name.Contains(hint, StringComparison.OrdinalIgnoreCase))
                    return d.Index;
            }
        }
        return -1;
    }
#endif

    /// <summary>Remember a device picked in the Remote window, by name, for the current path.</summary>
    internal void SaveRemoteDeviceChoice(bool play, int index)
    {
        var devs = play ? RemoteAfEngine.PlayDevices : RemoteAfEngine.MicDevices;
        string key = AfDeviceKey(devs, index);
        if (RemoteDigitalAudio)
        {
            if (play) RemoteDigiPlayDeviceName = key;
            else RemoteDigiMicDeviceName = key;
        }
        else if (play)
        {
            RemotePlayDeviceIndex = index;
            RemotePlayDeviceName = key;
        }
        else
        {
            RemoteMicDeviceIndex = index;
            RemoteMicDeviceName = key;
        }
        AppendLog($"Remote {(RemoteDigitalAudio ? "Digital" : "Phones")} {(play ? "play" : "mic")} saved: {key}");
    }

    internal static string AfDeviceKey(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices, int index)
    {
        foreach (var d in devices)
            if (d.Index == index)
                return $"{d.Name}|{d.HostApi}";
        return "";
    }

    /// <summary>Exact name match; same host API first, else prefer PulseAudio.</summary>
    internal static int FindSavedAfDevice(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices, string saved)
    {
        if (string.IsNullOrWhiteSpace(saved) || devices == null)
            return -1;
        int bar = saved.LastIndexOf('|');
        string name = bar >= 0 ? saved[..bar] : saved;
        string api = bar >= 0 ? saved[(bar + 1)..] : "";
        int nameOnly = -1;
        foreach (var d in devices)
        {
            if (d.Index < 0 || !string.Equals(d.Name, name, StringComparison.Ordinal))
                continue;
            if (api.Length == 0 || string.Equals(d.HostApi, api, StringComparison.Ordinal))
                return d.Index;
            if (nameOnly < 0 || PortAudioNative.IsPulseApi(d.HostApi) || PortAudioNative.IsCoreAudioApi(d.HostApi))
                nameOnly = d.Index;
        }
        return nameOnly;
    }

    internal void ApplyRemoteAfDevicesAndRestart(string reason)
    {
        if (!RemoteAudio || RemoteAf == null) return;
        UpdateRemoteDigitalTxGuard();
        AppendLog($"Remote AF stop-before-restart ({reason})");
        try { RemoteAf.Stop(); } catch { /* ignore */ }
        ApplyRemoteAfDevices();
        RemoteAf.MicVolume = RemoteMicVolumeLinear();
        bool rxOk = false, micOk = false;
        string host = string.IsNullOrWhiteSpace(Host) ? "127.0.0.1" : Host.Trim();
        try
        {
            RemoteAf.StartRx(host);
            rxOk = true;
        }
        catch (Exception ex)
        {
            AppendLog("RX restart: " + ex.Message);
        }
        try
        {
            RemoteAf.StartMic(host);
            micOk = true;
        }
        catch (Exception ex)
        {
            AppendLog("Mic restart: " + ex.Message);
        }
        if (!rxOk || !micOk)
        {
            try { RemoteAf.Stop(); } catch { /* ignore */ }
            AppendLog($"Remote AF restart aborted ({reason}) rxOk={rxOk} micOk={micOk} — stopped clean");
            return;
        }
        AppendLog($"Remote AF devices restarted ({reason})");
    }

    internal static int FindNamedAfDevice(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices,
        string savedKey)
    {
        string want = (savedKey ?? "").Trim();
        if (string.IsNullOrEmpty(want) || devices == null)
            return -1;
        int bestIdx = -1;
        int bestScore = 0;
        string wantN = NormalizeAfName(want);
        bool wantMonitor = wantN.Contains(".monitor", StringComparison.Ordinal);
        foreach (var d in devices)
        {
            if (d.Index < 0) continue;
            string raw = d.Name ?? "";
            if (raw.Contains("MSCC_Digi_Mic", StringComparison.OrdinalIgnoreCase))
                continue;
            string key = LinuxDigitalIni.ToMatchKey(raw);
            string haveN = NormalizeAfName(string.IsNullOrEmpty(key) ? raw : key);
            int score = 0;
            if (string.Equals(haveN, wantN, StringComparison.Ordinal))
                score = 100;
            else if (haveN.StartsWith(wantN + " ", StringComparison.Ordinal) ||
                     haveN.StartsWith(wantN + "(", StringComparison.Ordinal))
                score = 90;
            else if (wantMonitor && haveN.Contains(wantN, StringComparison.Ordinal))
                score = 80;
            else if (!wantMonitor &&
                     (string.Equals(key, want, StringComparison.OrdinalIgnoreCase) ||
                      raw.Contains(want, StringComparison.OrdinalIgnoreCase)))
                score = 40;
            if (wantMonitor && !haveN.Contains(".monitor", StringComparison.Ordinal) &&
                !haveN.Contains("monitor of", StringComparison.Ordinal))
                score = 0;
            if (score <= 0)
                continue;
            if (PortAudioNative.IsPulseApi(d.HostApi) || PortAudioNative.IsCoreAudioApi(d.HostApi))
                score += 50;
            else if (PortAudioNative.IsAlsaApi(d.HostApi))
                score -= 10;
            if (d.InCh >= 32 || d.OutCh >= 32)
                score -= 30;
            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = d.Index;
            }
        }
        return bestIdx;
    }

    internal static string DescribeAf(
        IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> devices,
        int index, string savedKey)
    {
        foreach (var d in devices)
        {
            if (d.Index == index)
                return $"{savedKey} idx={index} name='{d.Name}' api={d.HostApi} in={d.InCh} out={d.OutCh}";
        }
        return $"{savedKey} idx={index}";
    }

    private static string NormalizeAfName(string name)
    {
        string s = (name ?? "").Trim().ToLowerInvariant();
        int paren = s.IndexOf('(');
        if (paren > 0)
            s = s[..paren].TrimEnd();
        return s.Replace('_', '.');
    }

    private void OnRemoteAfEngineLog(string msg)
    {
        AppendLog("Remote AF: " + msg);
        RemoteAfLog?.Invoke(msg);
    }

    private void ShowRemoteAfWindow()
    {
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                if (_remoteAfWindow != null)
                {
                    _remoteAfWindow.Show();
                    _remoteAfWindow.Activate();
                    return;
                }
                var w = new RemoteAfWindow { DataContext = this };
                w.Closed += (_, _) =>
                {
                    if (ReferenceEquals(_remoteAfWindow, w))
                        _remoteAfWindow = null;
                    AppendLog("Remote AF window closed (Remote still on)");
                };
                _remoteAfWindow = w;
                w.Show();
            }
            catch (Exception ex)
            {
                AppendLog($"Remote AF window FAILED: {ex.Message}");
            }
        });
    }

    private void CloseRemoteAfWindow()
    {
        try { _remoteAfWindow?.Close(); } catch { /* ignore */ }
        _remoteAfWindow = null;
    }

    private bool CanSelectLocalAudioPath() => !RemoteAudio;

    [RelayCommand]
    private void ToggleAudioDigital()
    {
        if (RemoteAudio) return;
        IsDigitalAudio = !IsDigitalAudio;
    }

    [RelayCommand(CanExecute = nameof(CanSelectLocalAudioPath))]
    private void SelectPhonesAudio()
    {
        if (RemoteAudio) return;
        if (IsDigitalAudio)
            IsDigitalAudio = false;
    }

    [RelayCommand(CanExecute = nameof(CanSelectLocalAudioPath))]
    private void SelectDigitalAudio()
    {
        if (RemoteAudio) return;
        if (!IsDigitalAudio)
            IsDigitalAudio = true;
    }

    [RelayCommand]
    private void ToggleRemoteAudio()
    {
        if (!RemoteAudio && !IsRemoteAudioAllowed)
            return;
        RemoteAudio = !RemoteAudio;
    }

    private async Task SendAudioAsync(Func<Task> send, string okMsg)
    {
        if (_radio == null) return;
        try
        {
            await send().ConfigureAwait(true);
            AppendLog($"Sent {okMsg}");
        }
        catch (Exception ex)
        {
            AppendLog($"Audio error: {ex.Message}");
        }
    }

    private void ApplyReportedAudio(Action apply)
    {
        _suppressAudioSend = true;
        try { apply(); }
        finally { _suppressAudioSend = false; }
    }

    // ----- RIT (left rail) -----

    partial void OnRitOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressRitSend) return;
        if (CanOperate())
            _ = SendRitAsync();
        else
            AppendLog($"RIT {(value ? "on" : "off")} (not connected)");
    }

    partial void OnRitOffsetChanged(int value)
    {
        if (_suppressRitSend) return;
        // Clamp to slider range used in UI
        int clamped = Math.Clamp(value, -500, 500);
        if (clamped != value)
        {
            _suppressRitSend = true;
            RitOffset = clamped;
            _suppressRitSend = false;
        }

        ScheduleSaveClientSettings();
        if (CanOperate())
            _ = SendRitAsync();
    }

    [RelayCommand]
    private void ClearRit()
    {
        // Slider only: the RIT checkbox stays as it is (Ron 2026-11-13).
        _suppressRitSend = true;
        RitOffset = 0;
        _suppressRitSend = false;
        if (CanOperate())
            _ = SendRitAsync();
        AppendLog("Clear RIT: offset reset to 0");
    }

    private async Task SendRitAsync()
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetRitAsync(RitOn, RitOffset).ConfigureAwait(true);
            AppendLog($"Sent RIT {(RitOn ? "on" : "off")} offset {RitOffset} Hz");
        }
        catch (Exception ex)
        {
            AppendLog($"RIT error: {ex.Message}");
        }
    }

    // ----- CW tab + right-rail speed/pitch -----

    [RelayCommand]
    private void IncCwSpeed() => CwSpeed = Math.Clamp(CwSpeed + 1, 5, 60);

    [RelayCommand]
    private void DecCwSpeed() => CwSpeed = Math.Clamp(CwSpeed - 1, 5, 60);

    public string CwMemTextWpmLabel =>
        CwMemTextWpm <= 0 ? "Off" : CwMemTextWpm.ToString(CultureInfo.InvariantCulture);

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

    [RelayCommand]
    private void IncCwHold() => CwHold = Math.Clamp(CwHold + 10, 1, 500);

    [RelayCommand]
    private void DecCwHold() => CwHold = Math.Clamp(CwHold - 10, 1, 500);

    [RelayCommand]
    private void CycleCwPitch()
    {
        CwPitchIndex = (CwPitchIndex + 1) % CwPitchOptions.Count;
    }

    /// <summary>
    /// Avalonia is connect-only (does not spawn backends). "Local host" means loopback —
    /// we still write this machine's mscc.ini, but the operator must restart ms-sdr here.
    /// </summary>
    private bool IsLoopbackHost
    {
        get
        {
            string h = (Host ?? "").Trim();
            if (string.IsNullOrEmpty(h)) return true;
            return IsLocalHost(h);
        }
    }

    partial void OnExternalElectronicKeyerChanged(bool value)
    {
        if (_suppressCwSend || _suppressSettingsSave) return;
        ScheduleSaveClientSettings();
        OnPropertyChanged(nameof(PicKeyerControlsEnabled));
        OnPropertyChanged(nameof(KeyerMemPanelEnabled));

        // Ron 2026-11-05: no mscc.ini write; PROFICIO-MKII on the host is set by mscc-init.
        string mode = value ? "legacy / external (PROFICIO-MKII=0)" : "MKII internal (PROFICIO-MKII=1)";
        AppendLog($"External electronic keyer: {(value ? "ON" : "OFF")} → {mode}" +
                  " (client setting only; set PROFICIO-MKII on the host with mscc-init)");

        if (!IsConnected)
        {
            if (!IsLoopbackHost)
            {
                AppendLog(
                    "Remote host: set PROFICIO-MKII on radio PC (Windows: Start-MsccServers.bat legacy|mkii; " +
                    "Linux: mscc-init) before Connect.");
            }
            else
            {
                AppendLog("Local host: restart ms-sdr after this change so PROFICIO-MKII is re-read.");
            }
            return;
        }

        // Connect-only: disconnect; never auto-spawn backends.
        string hostMode = value ? "legacy (PROFICIO-MKII=0)" : "MKII (PROFICIO-MKII=1)";
        if (IsLoopbackHost)
        {
            AppendLog(
                $"Session will disconnect. Restart local backends for {hostMode}, then Connect " +
                "(Windows: Start-MsccServers.bat legacy|mkii or restart services).");
            StatusText = "Disconnected — restart local ms-sdr, then Connect";
        }
        else
        {
            AppendLog(
                $"Session will disconnect. On radio PC set {hostMode} and restart ms-sdr, then Connect. " +
                "Windows: Start-MsccServers.bat legacy|mkii. Linux: mscc-init. " +
                "If host already matches, just Connect again.");
            StatusText = "Disconnected — restart host backends if needed, then Connect";
        }
        _ = Disconnect();
    }

    partial void OnCwSpeedChanged(int value)
    {
        int wpm = Math.Clamp(value, 5, 60);
        if (wpm != value)
        {
            _suppressCwSend = true;
            CwSpeed = wpm;
            _suppressCwSend = false;
            return;
        }

        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        _ = SendCwAsync(() => _radio.SetCwWpmAsync(wpm), $"CW speed {wpm} WPM");
    }

    partial void OnCwMemTextWpmChanged(int value)
    {
        int clamped = ClientSettingsStore.ClampCwMemTextWpm(value);
        if (clamped != value)
        {
            _suppressCwSend = true;
            CwMemTextWpm = clamped;
            _suppressCwSend = false;
            return;
        }

        OnPropertyChanged(nameof(CwMemTextWpmLabel));
        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        string label = clamped <= 0 ? "Off" : clamped.ToString(CultureInfo.InvariantCulture);
        _ = SendCwAsync(() => _radio.SetKeyerMemTextWpmAsync(clamped),
            $"CW Farnsworth (memory text WPM) {label}");
    }

    partial void OnCwKeyerModeChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, CwKeyerModeOptions.Count - 1);
        _ = SendCwAsync(() => _radio.SetCwKeyerModeAsync(value),
            $"CW keyer {CwKeyerModeOptions[value]}");
    }

    partial void OnCwSpacingChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, CwSpacingOptions.Count - 1);
        _ = SendCwAsync(() => _radio.SetCwSpacingAsync(value),
            $"CW spacing {CwSpacingOptions[value]}");
    }

    partial void OnCwPaddleChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, CwPaddleOptions.Count - 1);
        _ = SendCwAsync(() => _radio.SetCwPaddleAsync(value),
            $"CW paddle {CwPaddleOptions[value]}");
    }

    partial void OnCwWeightIndexChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (ExternalElectronicKeyer) return;
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        value = Math.Clamp(value, 0, CwWeightValues.Length - 1);
        int weight = CwWeightValues[value];
        _ = SendCwAsync(() => _radio.SetCwWeightAsync(weight), $"CW weight {weight}");
    }

    partial void OnCwPitchIndexChanged(int value)
    {
        value = Math.Clamp(value, 0, CwPitchOptions.Count - 1);
        CwPitchLabel = CwPitchOptions[value];
        RefreshSpectrumFilterOverlay();
        if (!_freqCalHoldingCw)
            ScheduleSaveClientSettings();

        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        // WPF: send CW filter BW first, then pitch INDEX (0–3), not Hz
        _ = SendCwPitchAsync(value);
    }

    partial void OnCwHoldChanged(int value)
    {
        int hold = Math.Clamp(value, 1, 500);
        if (hold != value)
        {
            _suppressCwSend = true;
            CwHold = hold;
            _suppressCwSend = false;
            return;
        }

        ScheduleSaveClientSettings();
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        _ = SendCwAsync(() => _radio.SetCwTxHoldAsync(hold), $"CW hold {hold} ms");
    }

    partial void OnCwQskChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressCwSend || !CanOperate() || _radio == null) return;
        _ = SendCwAsync(() => _radio.SetCwQskAsync(value), $"CW QSK {(value ? "on" : "off")}");
    }

    partial void OnCwPhonesChanged(bool value)
    {
        // Local sticky only. Do not send CMD_SET_CW_MODE (0x70): on the Pi that
        // opcode is the USB radio-mode parameter, not a CW phones flag.
        _ = value;
        ScheduleSaveClientSettings();
    }

    // ----- Keyer CQ memory (R = store, P = play) -----

    public string KeyerMem0Count => $"{SanitizeKeyerMem(KeyerMem0).Length}/48";
    public string KeyerMem1Count => $"{SanitizeKeyerMem(KeyerMem1).Length}/48";
    public string KeyerMem2Count => $"{SanitizeKeyerMem(KeyerMem2).Length}/48";
    public string KeyerMem3Count => $"{SanitizeKeyerMem(KeyerMem3).Length}/48";

    partial void OnKeyerMem0Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem0Count));
        if (!_suppressCwSend) ScheduleSaveClientSettings();
    }

    partial void OnKeyerMem1Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem1Count));
        if (!_suppressCwSend) ScheduleSaveClientSettings();
    }

    partial void OnKeyerMem2Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem2Count));
        if (!_suppressCwSend) ScheduleSaveClientSettings();
    }

    partial void OnKeyerMem3Changed(string value)
    {
        OnPropertyChanged(nameof(KeyerMem3Count));
        if (!_suppressCwSend) ScheduleSaveClientSettings();
    }

    private static string SanitizeKeyerMem(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var sb = new System.Text.StringBuilder(Math.Min(text.Length, Opcodes.KEYER_MEM_MAX_CHARS));
        foreach (char c in text)
        {
            if (c is < (char)0x20 or > (char)0x7E) continue;
            sb.Append(c);
            if (sb.Length >= Opcodes.KEYER_MEM_MAX_CHARS) break;
        }
        return sb.ToString();
    }

    private string GetKeyerMemText(int slot) => slot switch
    {
        0 => KeyerMem0,
        1 => KeyerMem1,
        2 => KeyerMem2,
        3 => KeyerMem3,
        _ => ""
    };

    /// <summary>R — store text box for slot 0..3 to keyer EEPROM (no auto-play).</summary>
    [RelayCommand]
    private async Task RecordKeyerMem(object? parameter)
    {
        if (!TryParseKeyerSlot(parameter, out int slot)) return;
        if (ExternalElectronicKeyer)
        {
            KeyerMemStatus = "Disabled — external electronic keyer (legacy)";
            return;
        }
        if (!CanOperate() || _radio == null)
        {
            KeyerMemStatus = "Not connected";
            AppendLog("Keyer mem R: not connected");
            return;
        }
        if (KeyerMemBusy) return;

        string text = SanitizeKeyerMem(GetKeyerMemText(slot));
        KeyerMemBusy = true;
        KeyerMemStatus = $"Storing slot {slot}…";
        AppendLog($"Keyer mem R slot {slot}: \"{text}\" ({text.Length} chars)");
        try
        {
            await _radio.KeyerMemoryStoreAsync(slot, text).ConfigureAwait(true);
            ScheduleSaveClientSettings();
            KeyerMemStatus = $"Stored slot {slot} ({text.Length} chars)";
            AppendLog($"Keyer mem R slot {slot}: store sequence sent OK");
        }
        catch (Exception ex)
        {
            KeyerMemStatus = $"Store slot {slot} failed";
            AppendLog($"Keyer mem R error: {ex.Message}");
        }
        finally
        {
            KeyerMemBusy = false;
        }
    }

    /// <summary>P — assert host PTT (if free), select slot, play once. Paddle aborts on radio.</summary>
    [RelayCommand]
    private async Task PlayKeyerMem(object? parameter)
    {
        if (!TryParseKeyerSlot(parameter, out int slot)) return;
        if (ExternalElectronicKeyer)
        {
            KeyerMemStatus = "Disabled — external electronic keyer (legacy)";
            return;
        }
        if (!CanOperate() || _radio == null)
        {
            KeyerMemStatus = "Not connected";
            AppendLog("Keyer mem P: not connected");
            return;
        }
        if (KeyerMemBusy) return;

        // Cancel any previous auto-PTT release from an earlier play
        CancelKeyerPlayPttRelease(releasePtt: false);

        string text = SanitizeKeyerMem(GetKeyerMemText(slot));
        bool assertedPtt = false;
        // Proficio only runs TX_Main (host TX_Request / software PTT → PA) when mode is NOT CW.
        // In CW, RF is keyed only by the PIC keyer line (paddle / memory play). Host PTT would
        // only light the UI red and confuse operators — skip it when already in CW.
        bool modeIsCw = string.Equals((ModeText ?? "").Trim(), "CW", StringComparison.OrdinalIgnoreCase);

        if (TxSetByServer)
        {
            AppendLog("Keyer mem P: server owns TX — not asserting PTT");
        }
        else if (TuneMode)
        {
            AppendLog("Keyer mem P: releasing TUN before play");
            TuneMode = false;
        }

        if (modeIsCw)
        {
            AppendLog("Keyer mem P: CW mode — host PTT does not key PA; play uses keyer line");
            _keyerPlayOwnsPtt = false;
        }
        else if (!TxSetByServer && CanUserControlTransmit)
        {
            // Non-CW: assert host PTT so voice-path TX_Request is set (same as PTT button).
            if (!PttOn)
            {
                try
                {
                    _suppressTransmitCommands = true;
                    PttOn = true;
                    _suppressTransmitCommands = false;
                    await SendPttAsync(true).ConfigureAwait(true);
                    assertedPtt = true;
                    _keyerPlayOwnsPtt = true;
                    AppendLog("Keyer mem P: PTT ON for memory play (non-CW mode)");
                }
                catch (Exception ex)
                {
                    AppendLog($"Keyer mem P: PTT on failed: {ex.Message}");
                }
            }
            else
            {
                _keyerPlayOwnsPtt = false;
                AppendLog("Keyer mem P: PTT already on (user latch)");
            }
        }

        KeyerMemStatus = modeIsCw
            ? $"Play slot {slot} (CW — keyer keys TX)…"
            : assertedPtt
                ? $"PTT on — play slot {slot}…"
                : $"Play slot {slot}…";
        AppendLog($"Keyer mem P slot {slot}: SELECT + PLAY (0x9C)");
        try
        {
            await _radio.KeyerMemoryPlayAsync(slot).ConfigureAwait(true);
            int playMs = EstimateKeyerPlayDurationMs(text, CwSpeed);
            KeyerMemStatus = modeIsCw
                ? $"Play sent slot {slot} — listen for keyer CW (paddle aborts)"
                : assertedPtt
                    ? $"Playing slot {slot} (~{playMs / 1000.0:0.0}s) — PTT auto-off"
                    : $"Play sent for slot {slot}";
            AppendLog($"Keyer mem P slot {slot}: play sequence sent OK (est. {playMs} ms)");

            if (_keyerPlayOwnsPtt)
                ScheduleKeyerPlayPttRelease(playMs);
        }
        catch (Exception ex)
        {
            KeyerMemStatus = $"Play slot {slot} failed";
            AppendLog($"Keyer mem P error: {ex.Message}");
            if (_keyerPlayOwnsPtt)
                await ReleaseKeyerPlayPttAsync().ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Rough PARIS-style duration so PTT can drop after memory play finishes.
    /// ~12 element units per character, 7 for space; unit = 1200/WPM ms. +0.5s pad.
    /// </summary>
    private static int EstimateKeyerPlayDurationMs(string text, int wpm)
    {
        wpm = Math.Clamp(wpm, 5, 60);
        int units = 0;
        foreach (char c in text)
            units += c is ' ' or '\t' ? 7 : 12;
        if (units < 12) units = 12; // empty / short — still leave a second of TX
        int ms = units * 1200 / wpm + 500;
        return Math.Clamp(ms, 1000, 180_000);
    }

    private void CancelKeyerPlayPttRelease(bool releasePtt)
    {
        try { _keyerPlayPttReleaseCts?.Cancel(); } catch { /* ignore */ }
        try { _keyerPlayPttReleaseCts?.Dispose(); } catch { /* ignore */ }
        _keyerPlayPttReleaseCts = null;
        if (releasePtt && _keyerPlayOwnsPtt)
            _ = ReleaseKeyerPlayPttAsync();
    }

    private void ScheduleKeyerPlayPttRelease(int delayMs)
    {
        CancelKeyerPlayPttRelease(releasePtt: false);
        var cts = new CancellationTokenSource();
        _keyerPlayPttReleaseCts = cts;
        _ = ReleaseKeyerPlayPttAfterDelayAsync(delayMs, cts.Token);
    }

    private async Task ReleaseKeyerPlayPttAfterDelayAsync(int delayMs, CancellationToken ct)
    {
        try
        {
            await Task.Delay(delayMs, ct).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (ct.IsCancellationRequested || !_keyerPlayOwnsPtt) return;
        await ReleaseKeyerPlayPttAsync().ConfigureAwait(true);
    }

    private async Task ReleaseKeyerPlayPttAsync()
    {
        if (!_keyerPlayOwnsPtt) return;
        _keyerPlayOwnsPtt = false;
        if (!PttOn || TxSetByServer || _radio == null) return;
        try
        {
            _suppressTransmitCommands = true;
            PttOn = false;
            _suppressTransmitCommands = false;
            await SendPttAsync(false).ConfigureAwait(true);
            AppendLog("Keyer mem P: PTT OFF (play complete estimate)");
            if (KeyerMemStatus.StartsWith("Playing", StringComparison.OrdinalIgnoreCase)
                || KeyerMemStatus.Contains("auto-off", StringComparison.OrdinalIgnoreCase))
                KeyerMemStatus = "Play done — PTT released";
        }
        catch (Exception ex)
        {
            AppendLog($"Keyer mem P: PTT off failed: {ex.Message}");
        }
    }

    private static bool TryParseKeyerSlot(object? parameter, out int slot)
    {
        slot = 0;
        switch (parameter)
        {
            case int i:
                slot = i;
                break;
            case string s when int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed):
                slot = parsed;
                break;
            default:
                return false;
        }
        return slot is >= 0 and <= 3;
    }

    private async Task SendCwPitchAsync(int pitchIndex)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetCwFilterAsync(_cwFilterIndex).ConfigureAwait(true);
            await _radio.SetCwPitchAsync(pitchIndex).ConfigureAwait(true);
            AppendLog($"Sent CW pitch {CwPitchLabel} (index {pitchIndex})");
        }
        catch (Exception ex)
        {
            AppendLog($"CW pitch error: {ex.Message}");
        }
    }

    private async Task SendCwAsync(Func<Task> send, string okMsg)
    {
        if (_radio == null) return;
        try
        {
            await send().ConfigureAwait(true);
            AppendLog($"Sent {okMsg}");
        }
        catch (Exception ex)
        {
            AppendLog($"CW error: {ex.Message}");
        }
    }

    private void ApplyReportedCw(Action apply)
    {
        _suppressCwSend = true;
        try { apply(); }
        finally { _suppressCwSend = false; }
    }

    // ----- Favorites tab (client-side session memory) -----

    partial void OnFavoriteBandFilterChanged(string value) => RefreshFavoritesForBand();

    partial void OnSelectedFavoriteChanged(FavoriteEntry? value)
    {
        if (value != null && !string.IsNullOrWhiteSpace(value.Name))
            FavoriteNameInput = value.Name;
    }

    private void ApplyFavoriteLabels(FavoriteEntry e)
    {
        e.LowCutLabel = IndexLabel(LowCutLabels, e.LowCutIndex);
        e.HighCutLabel = IndexLabel(HighCutLabels, e.HighCutIndex);
        e.CwFilterLabel = IndexLabel(CwFilterLabels, e.CwFilterIndex);
    }

    private static string IndexLabel(string[] options, int index)
    {
        if (options.Length == 0) return index.ToString(CultureInfo.InvariantCulture);
        return options[Math.Clamp(index, 0, options.Length - 1)];
    }

    private static string NormalizeFavoriteBand(string? band, long frequencyHz = 0)
    {
        string b = (band ?? "").Trim().ToLowerInvariant();
        if (b is "gen" or "general") return "gen";
        if (!string.IsNullOrEmpty(b) && b is not ("?" or "—" or "-"))
            return b;
        string fromFreq = BandNameForFrequency(frequencyHz);
        return fromFreq is "?" or "—" ? "40m" : fromFreq;
    }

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

    private void SyncFavoriteBandFilterFromRadio()
    {
        string nb = NormalizeFavoriteBand(BandText, _frequencyHz);
        if (FavoriteBandChoices.Any(b => string.Equals(b, nb, StringComparison.OrdinalIgnoreCase)) &&
            !string.Equals(FavoriteBandFilter, nb, StringComparison.OrdinalIgnoreCase))
        {
            FavoriteBandFilter = nb;
        }
    }

    /// <summary>Apply Lo/Hi/CW indices locally and send when connected.</summary>
    private void ApplyFilterIndices(int lowIdx, int highIdx, int cwIdx, bool send, string? modeForHi = null, bool sendWhileBusy = false)
    {
        _lowCutIndex = Math.Clamp(lowIdx, 0, LowCutLabels.Length - 1);
        _highCutIndex = NormalizeHighCut(highIdx, modeForHi ?? ActiveModeString);
        _cwFilterIndex = Math.Clamp(cwIdx, 0, CwFilterLabels.Length - 1);
        LowCutLabel = LowCutLabels[_lowCutIndex];
        HighCutLabel = HighCutLabels[_highCutIndex];
        CwFilterLabel = CwFilterLabels[_cwFilterIndex];
        RefreshSpectrumFilterOverlay();

        if (!send) return;
        // Startup tune runs while Connect is still busy. CanOperate is false then;
        // sendWhileBusy still puts 0xD0 / 0xD1 / 0xDB on the wire.
        if (!sendWhileBusy && !CanOperate()) return;
        if (_radio == null) return;
        _ = SendFilterLowAsync(LowCutHzValues[_lowCutIndex]);
        _ = SendFilterHighAsync(HighCutHzValues[_highCutIndex]);
        _ = SendCwFilterAsync(_cwFilterIndex);
    }

    [RelayCommand]
    private void SaveFavorite()
    {
        string name = (FavoriteNameInput ?? "").Trim();
        if (string.IsNullOrEmpty(name) ||
            string.Equals(name, "NAME", StringComparison.OrdinalIgnoreCase))
        {
            StatusText = "Enter a favorite name.";
            AppendLog("Favorite SAVE: name required");
            return;
        }

        if (name.Length > 32)
            name = name[..32];

        string band = NormalizeFavoriteBand(BandText, _frequencyHz);
        var entry = new FavoriteEntry
        {
            Name = name,
            Band = band,
            FrequencyHz = _frequencyHz,
            Mode = string.IsNullOrWhiteSpace(ModeText) ? "USB" : ModeText,
            LowCutIndex = _lowCutIndex,
            HighCutIndex = _highCutIndex,
            CwFilterIndex = _cwFilterIndex,
            Vfo = UseVfoA ? "A" : "B"
        };
        ApplyFavoriteLabels(entry);

        var existing = Favorites.FirstOrDefault(f =>
            string.Equals(NormalizeFavoriteBand(f.Band, f.FrequencyHz), band, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            int idx = Favorites.IndexOf(existing);
            Favorites[idx] = entry;
            AppendLog($"Favorite updated: [{band}] {name}");
        }
        else
        {
            Favorites.Add(entry);
            AppendLog($"Favorite added: [{band}] {name} @ {entry.FrequencyDisplay} MHz {entry.Mode}");
        }

        FavoriteBandFilter = band;
        RefreshFavoritesForBand();
        SelectedFavorite = entry;
        PersistFavorites();
        StatusText = $"Saved favorite [{band}] {name}";
    }

    [RelayCommand]
    private async Task RecallFavoriteAsync()
    {
        if (SelectedFavorite == null)
        {
            StatusText = "Select a favorite to recall.";
            AppendLog("Favorite RECALL: nothing selected");
            return;
        }

        var fav = SelectedFavorite;
        if (IsConnected && !IsCalibrationOrIqSessionActive())
            SaveLastUsedForCurrentBand();
        string band = NormalizeFavoriteBand(fav.Band, fav.FrequencyHz);

        // Local UI first
        _frequencyHz = fav.FrequencyHz;
        UpdateFrequencyUi(fav.FrequencyHz);
        ModeText = NoFm(fav.Mode, fav.FrequencyHz);
        NotifyModeFlags();
        BandText = band is "—" or "?" ? BandNameForFrequency(fav.FrequencyHz) : band;
        ApplyFilterIndices(fav.LowCutIndex, fav.HighCutIndex, fav.CwFilterIndex, send: CanOperate(), modeForHi: NoFm(fav.Mode, fav.FrequencyHz));
        FavoriteNameInput = fav.Name;
        FavoriteBandFilter = NormalizeFavoriteBand(BandText, fav.FrequencyHz);

        if (string.Equals(fav.Vfo, "B", StringComparison.OrdinalIgnoreCase) && UseVfoA)
            AppendLog("Favorite VFO B noted — dual-VFO switch not wired yet; applying on VFO A");

        if (CanOperate())
        {
            await ApplyFrequencyAsync(fav.FrequencyHz, $"fav {fav.Name}").ConfigureAwait(true);
            await SetModeAsync(fav.Mode).ConfigureAwait(true);
            // Filters already sent by ApplyFilterIndices
        }
        else
        {
            AppendLog($"Favorite recalled locally (not connected): [{band}] {fav.Name}");
        }

        StatusText = $"Recalled [{band}] {fav.Name}";
        AppendLog($"Favorite recalled: [{band}] {fav.Name} VFO{fav.Vfo} {fav.FrequencyDisplay} {fav.Mode}");
    }

    [RelayCommand]
    private void DeleteFavorite()
    {
        if (SelectedFavorite == null)
        {
            StatusText = "Select a favorite to delete.";
            AppendLog("Favorite DELETE: nothing selected");
            return;
        }

        var fav = SelectedFavorite;
        string band = NormalizeFavoriteBand(fav.Band, fav.FrequencyHz);
        Favorites.Remove(fav);
        SelectedFavorite = null;
        RefreshFavoritesForBand();
        PersistFavorites();
        StatusText = $"Deleted [{band}] {fav.Name}";
        AppendLog($"Favorite deleted: [{band}] {fav.Name}");
    }

    // ----- QRP CAL + AMP CAL -----

    private void InitPowerCalBandStatuses()
    {
        PowerCalBandStatuses.Clear();
        foreach (int n in CalBandNumbers)
        {
            PowerCalBandStatuses.Add(new PowerCalBandItem
            {
                BandNumber = n,
                BandLabel = n.ToString(CultureInfo.InvariantCulture),
                IsCalibrated = false,
                IsSelected = false
            });
        }

        PowerCalSelectedBand = 0;
        PowerCalSliderValue = 0;
        PowerCalStepLabel = "CALIBRATION STEP: —";
        PowerCalTxOn = false;
        PowerCalCalibrating = false;
        PowerCalAcceptPrompt = false;
    }

    private void InitAmpCalBandStatuses()
    {
        AmpCalBandStatuses.Clear();
        foreach (int n in CalBandNumbers)
        {
            AmpCalBandStatuses.Add(new PowerCalBandItem
            {
                BandNumber = n,
                BandLabel = n.ToString(CultureInfo.InvariantCulture),
                IsCalibrated = false,
                IsSelected = false
            });
        }

        AmpCalSelectedBand = 0;
        AmpCalSliderValue = -99;
        AmpCalStepLabel = "STEP: 0";
        AmpCalTxOn = false;
        AmpCalCalibrating = false;
        AmpCalAcceptPrompt = false;
    }

    private static long GetCalFrequencyHz(int bandNumber) => bandNumber switch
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

    /// <summary>TX IQ freqs — must match ms-sdr iq_calibration_freqs[].</summary>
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

    private static int AmpCalStepFromSlider(int sliderValue) => 100 + Math.Clamp(sliderValue, -99, 0);

    partial void OnPowerCalTxOnChanged(bool value)
    {
        OnPropertyChanged(nameof(PowerCalTxButtonText));
        OnPropertyChanged(nameof(PowerCalTxButtonEnabled));
    }

    partial void OnPowerCalCalibratingChanged(bool value)
    {
        OnPropertyChanged(nameof(PowerCalCalibrateButtonText));
        OnPropertyChanged(nameof(PowerCalTxButtonEnabled));
    }

    partial void OnAmpCalTxOnChanged(bool value)
    {
        OnPropertyChanged(nameof(AmpCalTxButtonText));
        OnPropertyChanged(nameof(AmpCalTxButtonEnabled));
    }

    partial void OnAmpCalCalibratingChanged(bool value)
    {
        OnPropertyChanged(nameof(AmpCalCalibrateButtonText));
        OnPropertyChanged(nameof(AmpCalTxButtonEnabled));
    }

    /// <summary>
    /// WPF 11.1.0 port: true once ms-sdr (3.189+ / Pi 3.188+) reported that the radio has a
    /// calibration store (0x2D). Then the QRP CAL lamps follow the radio's power mask.
    /// </summary>
    private bool _radioCalHasStore;

    /// <summary>Radio band bit (MSCC order) for a QRP CAL band in meters, or -1.</summary>
    private static int RadioCalBitForBand(int meters) => meters switch
    {
        10 => 0, 12 => 1, 15 => 2, 17 => 3, 20 => 4, 30 => 5,
        40 => 6, 60 => 7, 80 => 8, 160 => 9, 630 => 10, 2200 => 11,
        _ => -1
    };

    /// <summary>
    /// 0x2D: what the radio holds. Kind 3 (power) drives the QRP CAL lamps:
    /// green = the radio holds a saved value for that band, off = default (factory) value.
    /// Without a store (older firmware) the lamps stay as set in this session.
    /// </summary>
    private void ApplyRadioCalStatus(int kind, bool hasStore, int mask)
    {
        string kindName = kind switch { 1 => "RX IQ", 2 => "TX IQ", 3 => "power", _ => $"kind {kind}" };
        AppendLog($"Radio cal status: {kindName} store={hasStore} mask=0x{mask:X4}");
        if (!hasStore) WarnFirmwareUpdate();
        if (kind != 3) return;      // RX / TX IQ lamps: not in WPF either
        if (!hasStore)
        {
            if (_radioCalHasStore)
                ClearRadioCalLamps();
            return;
        }
        _radioCalHasStore = true;
        foreach (var item in PowerCalBandStatuses)
        {
            int bit = RadioCalBitForBand(item.BandNumber);
            item.IsCalibrated = bit >= 0 && (mask & (1 << bit)) != 0;
        }
    }

    /// <summary>Next radio may have no store: clear the lamps until ms-sdr reports again.</summary>
    private void ClearRadioCalLamps()
    {
        _radioCalHasStore = false;
        foreach (var item in PowerCalBandStatuses)
            item.IsCalibrated = false;
    }

    private void SetPowerCalBandCalibrated(int bandNumber, bool calibrated)
    {
        if (_radioCalHasStore) return;  // lamps follow the radio's mask (0x2D)
        var item = PowerCalBandStatuses.FirstOrDefault(b => b.BandNumber == bandNumber);
        if (item == null) return;
        item.IsCalibrated = calibrated;
        AppendLog($"QRP cal status: {bandNumber}m → {(calibrated ? "calibrated" : "not calibrated")}");
    }

    private void SetAmpCalBandCalibrated(int bandNumber, bool calibrated)
    {
        var item = AmpCalBandStatuses.FirstOrDefault(b => b.BandNumber == bandNumber);
        if (item == null) return;
        item.IsCalibrated = calibrated;
        AppendLog($"AMP cal status: {bandNumber}m → {(calibrated ? "calibrated" : "not calibrated")}");
    }

    /// <summary>
    /// Last frequency for QRP/AMP cal: current VFO if it is already on this band,
    /// else last-used for the active VFO, else the main-tab band default.
    /// </summary>
    private long ResolvePowerCalFrequencyHz(int band)
    {
        string key = band.ToString(CultureInfo.InvariantCulture);
        if (!TryBandDefaultHz(key, out long defaultHz, out string label))
            return 0;

        long current = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string currentBand = BandNameForFrequency(current);
        if (string.Equals(NormalizeBandLabel(currentBand), NormalizeBandLabel(label), StringComparison.OrdinalIgnoreCase))
            return current;

        var (lastFreq, _, _, _, _) = BandLastUsedStore.Load(label, forVfoB: !UseVfoA);
        if (lastFreq is >= 10_000 and <= 60_000_000)
        {
            string recallBand = BandNameForFrequency(lastFreq);
            if (string.Equals(NormalizeBandLabel(recallBand), NormalizeBandLabel(label), StringComparison.OrdinalIgnoreCase)
                || recallBand is "?" or "—")
                return lastFreq;
        }

        return defaultHz;
    }

    /// <summary>Ham band of the active VFO, and only if this radio's HF/LF buttons allow it.</summary>
    private bool TryActiveCalBand(out int band)
    {
        band = 0;
        long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string name = BandNameForFrequency(hz);
        if (name is "—" or "?" or "-" || string.IsNullOrWhiteSpace(name))
            return false;
        string key = name.EndsWith('m') || name.EndsWith('M') ? name[..^1] : name;
        if (!int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out band))
            return false;
        if (Array.IndexOf(CalBandNumbers, band) < 0)
            return false;
        if (band is 2200 or 630)
            return LfBandsEnabled;
        return HfBandsEnabled;
    }

    /// <summary>Open QRP CAL already on the current band: 0xA1, then 0xB6 of the current VFO.</summary>
    public Task PreparePowerCalTab()
    {
        if (!TryActiveCalBand(out int band))
            return Task.CompletedTask;
        return SelectPowerCalBandAsync(band, force: true);
    }

    /// <summary>Open AMP CAL already on the current band: same picker, then 0xB6 and 0xF9.</summary>
    public Task PrepareAmpCalTab()
    {
        if (!TryActiveCalBand(out int band))
            return Task.CompletedTask;
        return SelectAmpCalBandAsync(band, force: true);
    }

    [RelayCommand]
    private Task SelectPowerCalBand(int band) => SelectPowerCalBandAsync(band, force: false);

    private async Task SelectPowerCalBandAsync(int band, bool force)
    {
        if (band <= 0) return;
        if (PowerCalTxOn || PowerCalCalibrating)
        {
            await MsccDialog.AlertAsync("Turn TX OFF before changing band.").ConfigureAwait(true);
            StatusText = "TX ON — set TX off before band change";
            AppendLog("QRP cal: band change blocked (TX on)");
            return;
        }

        if (!force && PowerCalSelectedBand == band) return;

        long calFreq = ResolvePowerCalFrequencyHz(band);

        PowerCalSelectedBand = band;
        foreach (var item in PowerCalBandStatuses)
            item.IsSelected = item.BandNumber == band;

        if (calFreq > 0 && CanOperate() && _radio != null)
        {
            try
            {
                await _radio.SetBandPowerBandAsync(band).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"QRP cal band error: {ex.Message}");
            }
            await ApplyFrequencyAsync(calFreq, $"qrp-cal {band}m").ConfigureAwait(true);
            AppendLog($"QRP cal band {band}m → 0xA1, 0xB6 {calFreq}");
        }
        else if (calFreq > 0)
        {
            _frequencyHz = calFreq;
            UpdateFrequencyUi(calFreq);
            BandText = band + "m";
            AppendLog($"QRP cal band {band}m selected (not connected) f={calFreq}");
        }
        else
            AppendLog($"QRP cal band {band}m selected (not connected)");
    }

    /// <summary>Called from the slider ValueChanged so 0xA2 goes out while dragging (not only on release).</summary>
    public void ApplyPowerCalSliderLive(double raw)
    {
        int value = (int)Math.Round(Math.Clamp(raw, 0, 100));
        if (PowerCalSliderValue != value)
            PowerCalSliderValue = value;
        else
            SendPowerCalDrive(value);
    }

    partial void OnPowerCalSliderValueChanged(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (!_suppressPowerCalSlider)
            PowerCalStepLabel = $"CALIBRATION STEP: {value}";
        SendPowerCalDrive(value);
    }

    private void SendPowerCalDrive(int value)
    {
        if (_suppressPowerCalSlider || !PowerCalCalibrating || !CanOperate() || _radio == null)
            return;

        _ = SendCalAsync(
            () => _radio.SetBandPowerPowerAsync(value),
            $"QRP cal power 0xA2={value}");
    }

    private void ApplyBandPowerReport(int step)
    {
        step = Math.Clamp(step, 0, 100);
        _powerCalPreviousReceivedStep = step;
        if (PowerCalCalibrating)
        {
            PowerCalStepLabel = $"CALIBRATION STEP: {PowerCalSliderValue}";
            AppendLog($"QRP cal step 0xB4={step} (ignored while calibrating)");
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
        AppendLog($"QRP cal step from server 0xB4={step}");
    }

    /// <summary>WPF MessageBox: dummy load / matched antenna, once per session.</summary>
    private async Task<bool> EnsureCalLoadWarningAsync()
    {
        if (PowerCalLoadConfirmed)
            return true;
        bool yes = await MsccDialog.ConfirmAsync(
            "IS A WELL MATCHED ANTENNA OR DUMMY LOAD ATTACHED?\n\n" +
            "A 50Ω 5W OR BETTER DUMMY LOAD IS PREFERRED",
            "MSCC").ConfigureAwait(true);
        if (yes)
            PowerCalLoadConfirmed = true;
        return yes;
    }

    [RelayCommand]
    private async Task TogglePowerCalTxAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "FREQUENCY CALIBRATION IN PROGRESS.";
            return;
        }
        if (PowerCalCalibrating)
        {
            await MsccDialog.AlertAsync("Finish or cancel CALIBRATE first.").ConfigureAwait(true);
            StatusText = "Finish CALIBRATE first";
            return;
        }

        if (PowerCalSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("Select a Band").ConfigureAwait(true);
            StatusText = "Select a band for QRP CAL";
            return;
        }

        if (!PowerCalTxOn && !await EnsureCalLoadWarningAsync().ConfigureAwait(true))
            return;

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        bool turnOn = !PowerCalTxOn;
        try
        {
            if (turnOn)
            {
                await EndUserSplitForSessionAsync("QRP cal TX").ConfigureAwait(true);
                RememberModeBeforePowerCal();
                await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
                ModeText = "TUNE";
                await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);
                await _radio.SetCalibrationTuneAsync(true).ConfigureAwait(true);
            }
            else
                await ReleasePowerCalTuneAsync().ConfigureAwait(true);
            PowerCalTxOn = turnOn;
            AppendLog(turnOn
                ? $"QRP cal TX ON → TUNE, 0xA6 1, 0xAC 1 band={PowerCalSelectedBand}"
                : $"QRP cal TX OFF → 0xAC 0, 0xA6 0, mode {ModeText} band={PowerCalSelectedBand}");
        }
        catch (Exception ex)
        {
            AppendLog($"QRP cal TX error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task TogglePowerCalCalibrateAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "FREQUENCY CALIBRATION IN PROGRESS.";
            return;
        }
        if (PowerCalSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("Select a Band").ConfigureAwait(true);
            StatusText = "Select a band for QRP CAL";
            return;
        }

        if (PowerCalTxOn && !PowerCalCalibrating)
        {
            await MsccDialog.AlertAsync("TX ON. SET TX OFF BEFORE CALIBRATE").ConfigureAwait(true);
            StatusText = "TX ON — set TX off before CALIBRATE";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        if (!PowerCalCalibrating)
        {
            if (!await EnsureCalLoadWarningAsync().ConfigureAwait(true))
                return;

            await EndUserSplitForSessionAsync("QRP cal").ConfigureAwait(true);

            PowerCalAcceptPrompt = false;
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

            try
            {
                RememberModeBeforePowerCal();
                await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
                ModeText = "TUNE";
                await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);
                await _radio.SetBandPowerPowerAsync(0).ConfigureAwait(true);
                await _radio.SetCalibrationTuneAsync(true).ConfigureAwait(true);
                AppendLog($"QRP cal CALIBRATE START band={PowerCalSelectedBand} → TUNE, 0xA6 1, 0xA2 0, 0xAC 1");
            }
            catch (Exception ex)
            {
                AppendLog($"QRP cal start error: {ex.Message}");
            }
        }
        else
        {
            try
            {
                await ReleasePowerCalTuneAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"QRP cal stop TX error: {ex.Message}");
            }

            // WPF 11.1.0 port: slider steps were live only; the save happens on Yes (SAVE THIS CALIBRATION?).
            _powerCalFinalStep = Math.Clamp(PowerCalSliderValue, 0, 100);
            PowerCalCalibrating = false;
            PowerCalTxOn = false;
            _powerCalPendingBand = PowerCalSelectedBand;

            _suppressPowerCalSlider = true;
            try
            {
                PowerCalStepLabel = $"CALIBRATION STEP: {_powerCalFinalStep}";
            }
            finally
            {
                _suppressPowerCalSlider = false;
            }

            PowerCalSavePromptText =
                $"Save step {_powerCalFinalStep} for {_powerCalPendingBand} m (stored in the radio)?";
            PowerCalAcceptPrompt = true;
            StatusText = "Save this QRP calibration?";
            AppendLog($"QRP cal CALIBRATE STOP band={PowerCalSelectedBand} step={_powerCalFinalStep} → 0xAC 0, 0xA6 0, mode {ModeText}");
        }
    }

    /// <summary>WPF 11.1.0 port: step to save when the operator answers Yes.</summary>
    private int _powerCalFinalStep;

    [ObservableProperty] private string _powerCalSavePromptText = "Save this calibration?";

    /// <summary>Yes: 0xA2 | 0x8000 — ms-sdr writes the radio, trans writes power_cal.ini.</summary>
    [RelayCommand]
    private async Task AcceptPowerCalAsync()
    {
        int band = _powerCalPendingBand;
        int step = _powerCalFinalStep;
        PowerCalAcceptPrompt = false;
        _powerCalPendingBand = 0;
        if (band <= 0) return;
        if (CanOperate() && _radio != null)
        {
            try
            {
                await _radio.SaveBandPowerAsync(step).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"QRP cal save error: {ex.Message}");
                StatusText = "QRP cal save failed";
                return;
            }
        }
        _powerCalPreviousReceivedStep = step;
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
        if (_radioCalHasStore)
            AppendLog($"QRP cal SAVE band={band}m step={step} (lamp follows the radio, 0x2D)");
        else
        {
            SetPowerCalBandCalibrated(band, true);
            AppendLog($"QRP cal SAVE band={band}m step={step} (no radio store: local lamp)");
        }
        StatusText = $"QRP cal saved: {band}m step {step}";
    }

    /// <summary>No: go back to the value from before the session (live only, nothing saved).</summary>
    [RelayCommand]
    private async Task CancelPowerCalAsync()
    {
        int band = _powerCalPendingBand;
        PowerCalAcceptPrompt = false;
        _powerCalPendingBand = 0;
        int restore = Math.Clamp(_powerCalPreviousReceivedStep, 0, 100);
        if (CanOperate() && _radio != null)
        {
            try
            {
                await _radio.SetBandPowerPowerAsync(restore).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"QRP cal cancel restore error: {ex.Message}");
            }
        }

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

        StatusText = "Calibration not saved. Previous value restored.";
        AppendLog($"QRP cal NOT SAVED band={band}m restore 0xA2={restore} (live)");
    }

    /// <summary>Keep the real mode when TX and CALIBRATE run in sequence (do not save TUNE over USB).</summary>
    private void RememberModeBeforePowerCal()
    {
        string cur = (ModeText ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cur))
        {
            _modeBeforePowerCal = "USB";
            return;
        }
        if (!string.Equals(cur, "TUNE", StringComparison.OrdinalIgnoreCase))
            _modeBeforePowerCal = cur;
    }

    /// <summary>0xAC off, 0xA6 off, then the mode from before QRP CAL (blank or TUNE → USB).</summary>
    private async Task ReleasePowerCalTuneAsync()
    {
        if (_radio == null || !IsConnected) return;
        await _radio.SetCalibrationTuneAsync(false).ConfigureAwait(true);
        await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
        string restore = string.IsNullOrWhiteSpace(_modeBeforePowerCal) ||
                         string.Equals(_modeBeforePowerCal, "TUNE", StringComparison.OrdinalIgnoreCase)
            ? "USB"
            : _modeBeforePowerCal;
        await _radio.SetModeAsync(restore).ConfigureAwait(true);
        ModeText = restore;
    }

    public void ForceStopPowerCal(string reason)
    {
        if (!PowerCalTxOn && !PowerCalCalibrating && !PowerCalAcceptPrompt) return;
        if (_radio != null && IsConnected)
        {
            try { _ = ReleasePowerCalTuneAsync(); }
            catch { /* best effort */ }
            if ((PowerCalCalibrating || PowerCalAcceptPrompt) && PowerCalSelectedBand > 0)
            {
                // WPF 11.1.0 port: stopped mid-session = not saved; put the previous value back (live only)
                int restore = Math.Clamp(_powerCalPreviousReceivedStep, 0, 100);
                try { _ = _radio.SetBandPowerPowerAsync(restore); }
                catch { /* best effort */ }
                AppendLog($"QRP cal stopped during CALIBRATE: not saved, restore 0xA2={restore}");
            }
        }

        PowerCalTxOn = false;
        PowerCalCalibrating = false;
        PowerCalAcceptPrompt = false;
        _powerCalPendingBand = 0;
        AppendLog($"QRP cal forced stop ({reason})");
    }

    [RelayCommand]
    private Task SelectAmpCalBand(int band) => SelectAmpCalBandAsync(band, force: false);

    private async Task SelectAmpCalBandAsync(int band, bool force)
    {
        if (band <= 0) return;
        if (AmpCalTxOn || AmpCalCalibrating)
        {
            await MsccDialog.AlertAsync("Turn TX OFF before changing band.").ConfigureAwait(true);
            StatusText = "TX ON — set TX off before band change";
            AppendLog("AMP cal: band change blocked (TX on)");
            return;
        }

        if (!force && AmpCalSelectedBand == band) return;

        AmpCalSelectedBand = band;
        foreach (var item in AmpCalBandStatuses)
            item.IsSelected = item.BandNumber == band;

        long freq = ResolvePowerCalFrequencyHz(band);
        if (freq <= 0)
        {
            AppendLog($"AMP cal band {band}: no cal frequency");
            return;
        }

        if (CanOperate() && _radio != null)
        {
            try
            {
                await ApplyFrequencyAsync(freq, $"amp-cal {band}m").ConfigureAwait(true);
                await _radio.SetAmplifierInitializeAsync(band).ConfigureAwait(true);
                await _radio.SetAmplifierPowerAsync(100).ConfigureAwait(true);
                AppendLog($"AMP cal band {band}m → 0xB6 {freq}, 0xF9, 0xFA 100");
            }
            catch (Exception ex)
            {
                AppendLog($"AMP cal band error: {ex.Message}");
            }
        }
        else
        {
            _frequencyHz = freq;
            UpdateFrequencyUi(freq);
            BandText = band + "m";
            AppendLog($"AMP cal band {band}m selected (not connected)");
        }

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
    }

    public void ApplyAmpCalSliderLive(double raw)
    {
        int value = (int)Math.Round(Math.Clamp(raw, -99, 0));
        if (AmpCalSliderValue != value)
            AmpCalSliderValue = value;
        else
            SendAmpCalDrive(value);
    }

    partial void OnAmpCalSliderValueChanged(int value)
    {
        value = Math.Clamp(value, -99, 0);
        int step = AmpCalStepFromSlider(value);
        if (!_suppressAmpCalSlider)
            AmpCalStepLabel = $"STEP: {step}";
        SendAmpCalDrive(value);
    }

    private void SendAmpCalDrive(int value)
    {
        if (_suppressAmpCalSlider || !AmpCalCalibrating || !CanOperate() || _radio == null)
            return;
        int step = AmpCalStepFromSlider(value);
        _ = SendCalAsync(
            () => _radio.SetPotentiaCalibrationAsync(value),
            $"AMP cal 0x08={value} (STEP {step})");
    }

    [RelayCommand]
    private async Task ToggleAmpCalTxAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "FREQUENCY CALIBRATION IN PROGRESS.";
            return;
        }
        if (AmpCalCalibrating)
        {
            await MsccDialog.AlertAsync("Finish or cancel CALIBRATE first.").ConfigureAwait(true);
            StatusText = "Finish CALIBRATE first";
            return;
        }

        if (AmpCalSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("Select a Band").ConfigureAwait(true);
            StatusText = "Select a band for AMP CAL";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        if (!AmpCalTxOn)
        {
            if (!await EnsureCalLoadWarningAsync().ConfigureAwait(true))
                return;
            try
            {
                await EndUserSplitForSessionAsync("amp cal TX").ConfigureAwait(true);
                _modeBeforeAmpCal = string.IsNullOrWhiteSpace(ModeText) ? "USB" : ModeText;
                await _radio.SetTunePowerAsync(100).ConfigureAwait(true);
                await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
                ModeText = "TUNE";
                await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);
                AmpCalTxOn = true;
                AppendLog($"AMP cal TX ON band={AmpCalSelectedBand}");
            }
            catch (Exception ex)
            {
                AppendLog($"AMP cal TX error: {ex.Message}");
            }
        }
        else
        {
            await StopAmpCalTuneCarrierAsync("TX button").ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task ToggleAmpCalCalibrateAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "FREQUENCY CALIBRATION IN PROGRESS.";
            return;
        }
        if (AmpCalSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("Select a Band").ConfigureAwait(true);
            StatusText = "Select a band for AMP CAL";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        // Stop path
        if (AmpCalCalibrating || AmpCalTxOn)
        {
            bool wasCal = AmpCalCalibrating;
            int band = AmpCalSelectedBand;
            await StopAmpCalTuneCarrierAsync(wasCal ? "CALIBRATE stop" : "CALIBRATE (was TX)").ConfigureAwait(true);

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

            if (wasCal && band > 0)
            {
                _ampCalPendingBand = band;
                AmpCalAcceptPrompt = true;
                StatusText = "Accept this AMP calibration?";
            }
            return;
        }

        // Start requires QRP cal green for band
        var xcvCal = PowerCalBandStatuses.FirstOrDefault(b => b.BandNumber == AmpCalSelectedBand);
        if (xcvCal == null || !xcvCal.IsCalibrated)
        {
            await MsccDialog.AlertAsync("QRP CAL not done for this band (green lamp required).").ConfigureAwait(true);
            StatusText = "QRP CAL not done for this band";
            AppendLog("AMP cal blocked: QRP cal lamp not green for band");
            return;
        }

        if (!await EnsureCalLoadWarningAsync().ConfigureAwait(true))
            return;

        try
        {
            await EndUserSplitForSessionAsync("amp cal").ConfigureAwait(true);
            _modeBeforeAmpCal = string.IsNullOrWhiteSpace(ModeText) ? "USB" : ModeText;
            await _radio.SetTunePowerAsync(100).ConfigureAwait(true);
            await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
            ModeText = "TUNE";
            await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);

            AmpCalCalibrating = true;
            AmpCalTxOn = true;
            AmpCalAcceptPrompt = false;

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

            await _radio.SetPotentiaCalibrationAsync(-99).ConfigureAwait(true);
            AppendLog($"AMP cal CALIBRATE START band={AmpCalSelectedBand}");
        }
        catch (Exception ex)
        {
            AppendLog($"AMP cal start error: {ex.Message}");
        }
    }

    private async Task StopAmpCalTuneCarrierAsync(string reason)
    {
        if (_radio != null && IsConnected)
        {
            try
            {
                await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
                string restore = string.IsNullOrWhiteSpace(_modeBeforeAmpCal) ||
                                 string.Equals(_modeBeforeAmpCal, "TUNE", StringComparison.OrdinalIgnoreCase)
                    ? "USB"
                    : _modeBeforeAmpCal;
                await _radio.SetModeAsync(restore).ConfigureAwait(true);
                ModeText = restore;
            }
            catch (Exception ex)
            {
                AppendLog($"AMP cal stop error: {ex.Message}");
            }
        }

        AmpCalTxOn = false;
        AmpCalCalibrating = false;
        AppendLog($"AMP cal tune/TX OFF ({reason})");
    }

    [RelayCommand]
    private void AcceptAmpCal()
    {
        if (_ampCalPendingBand > 0)
            SetAmpCalBandCalibrated(_ampCalPendingBand, true);
        AmpCalAcceptPrompt = false;
        StatusText = $"AMP cal accepted: {_ampCalPendingBand}m";
        _ampCalPendingBand = 0;
    }

    [RelayCommand]
    private void RejectAmpCal()
    {
        if (_ampCalPendingBand > 0)
            SetAmpCalBandCalibrated(_ampCalPendingBand, false);
        AmpCalAcceptPrompt = false;
        StatusText = $"AMP cal rejected: {_ampCalPendingBand}m";
        _ampCalPendingBand = 0;
    }

    [RelayCommand]
    private void CancelAmpCal()
    {
        AmpCalAcceptPrompt = false;
        StatusText = "AMP cal cancelled (lamp unchanged)";
        AppendLog($"AMP cal CANCEL band={_ampCalPendingBand}m");
        _ampCalPendingBand = 0;
    }

    private void ForceStopAmpCal(string reason)
    {
        if (!AmpCalTxOn && !AmpCalCalibrating && !AmpCalAcceptPrompt) return;
        if (_radio != null && IsConnected)
        {
            try
            {
                _ = _radio.SetAutoTuneAsync(false);
            }
            catch { /* best effort */ }
        }

        AmpCalTxOn = false;
        AmpCalCalibrating = false;
        AmpCalAcceptPrompt = false;
        _ampCalPendingBand = 0;
        AppendLog($"AMP cal forced stop ({reason})");
    }

    private async Task SendCalAsync(Func<Task> send, string okMsg)
    {
        if (_radio == null) return;
        try
        {
            await send().ConfigureAwait(true);
            AppendLog($"Sent {okMsg}");
        }
        catch (Exception ex)
        {
            AppendLog($"Cal error: {ex.Message}");
        }
    }

    // ----- RX IQ + TX IQ -----

    partial void OnRxIqSessionActiveChanged(bool value) =>
        OnPropertyChanged(nameof(RxIqStartButtonText));

    partial void OnTxIqTxOnChanged(bool value)
    {
        OnPropertyChanged(nameof(TxIqTxButtonText));
        OnPropertyChanged(nameof(TxIqBandSelectEnabled));
    }

    private static int? TryParseAmateurBandMeters(string? band)
    {
        if (string.IsNullOrWhiteSpace(band)) return null;
        string b = band.Trim().ToLowerInvariant();
        if (b is "gen" or "user" or "?" or "—") return null;
        if (b.EndsWith('m'))
            b = b[..^1];
        if (!int.TryParse(b, NumberStyles.Integer, CultureInfo.InvariantCulture, out int meters))
            return null;
        return meters is 2200 or 630 or 160 or 80 or 60 or 40 or 30 or 20 or 17 or 15 or 12 or 10
            ? meters
            : null;
    }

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
        if (RxIqUp24k) f += 24_000;
        f += RxIqFreqOffsetHz;
        return f;
    }

    private void RefreshRxIqFreqDisplay() =>
        RxIqFreqDisplay = FormatIqFreqDisplay(ComputeRxIqTuneFreqHz());

    private async Task ApplyRxIqTuneFrequencyAsync()
    {
        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        long total = ComputeRxIqTuneFreqHz();
        if (total <= 0) return;
        RefreshRxIqFreqDisplay();
        if (CanOperate() && _radio != null)
        {
            try
            {
                await _radio.SetFrequencyAsync(total).ConfigureAwait(true);
                _frequencyHz = total;
                UpdateFrequencyUi(total);
                AppendLog($"RX IQ LO → {total}");
            }
            catch (Exception ex)
            {
                AppendLog($"RX IQ tune error: {ex.Message}");
            }
        }
        else
        {
            _frequencyHz = total;
            UpdateFrequencyUi(total);
        }
    }

    partial void OnRxIqUp24kChanged(bool value)
    {
        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        _ = ApplyRxIqTuneFrequencyAsync();
        RxIqStatus = value ? "UP 24 kHz ON — LO +24 000 Hz." : "UP 24 kHz OFF.";
    }

    partial void OnRxIqFreqOffsetHzChanged(int value)
    {
        int clamped = Math.Clamp(value, -1000, 2009);
        if (clamped != value)
        {
            _suppressRxIqFreqTune = true;
            RxIqFreqOffsetHz = clamped;
            _suppressRxIqFreqTune = false;
            return;
        }

        if (!RxIqSessionActive || _suppressRxIqFreqTune) return;
        _ = ApplyRxIqTuneFrequencyAsync();
    }

    partial void OnRxIqOffsetChanged(int value)
    {
        if (_suppressRxIqOffset || !RxIqSessionActive) return;
        int v = Math.Clamp(value, -200, 200);
        if (v != value)
        {
            _suppressRxIqOffset = true;
            RxIqOffset = v;
            _suppressRxIqOffset = false;
            return;
        }

        if (!CanOperate() || _radio == null) return;
        _ = SendCalAsync(() => _radio.SetIqOffsetAsync(v), $"RX IQ offset 0x52={v}");
    }

    [RelayCommand]
    private async Task StartRxIqAsync()
    {
        if (RxIqSessionActive)
        {
            LeaveRxIqSession("START off");
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            StatusText = "Connect first";
            return;
        }

        string bandKey = NormalizeFavoriteBand(BandText, _frequencyHz);
        int? meters = TryParseAmateurBandMeters(bandKey);
        if (meters is null)
        {
            StatusText = "Invalid band — select amateur band first";
            RxIqStatus = "INVALID BAND (general). Return to MAIN and select an amateur band.";
            AppendLog($"RX IQ START blocked: band={bandKey}");
            return;
        }

        long baseFreq = _frequencyHz > 0 ? _frequencyHz : GetCalFrequencyHz(meters.Value);
        if (baseFreq <= 0)
            baseFreq = GetCalFrequencyHz(meters.Value);
        if (baseFreq <= 0)
        {
            StatusText = "No frequency for this band";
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

        try
        {
            await EndUserSplitForSessionAsync("RX IQ").ConfigureAwait(true);
            // 0x55 RX_IQBD FIRST, then 0x58 band (Ron 2026-11-11): ms-sdr routes 0x58 by the last
            // 0x55, so band first after a TX I/Q session took the TX path. Same order as TX I/Q.
            await _radio.SetIqCalibrationRxTxAsync(txIq: false).ConfigureAwait(true);
            await _radio.SetIqBandAsync(meters.Value).ConfigureAwait(true);
            await _radio.SetFrequencyAsync(_rxIqBaseFreqHz).ConfigureAwait(true);
            _frequencyHz = _rxIqBaseFreqHz;
            UpdateFrequencyUi(_rxIqBaseFreqHz);
            BandText = RxIqBandLabel;

            RxIqSessionActive = true;
            RxIqResetAllPrompt = false;
            RxIqStatus = $"ACTIVE — {RxIqBandLabel} {RxIqFreqDisplay}. Adjust I/Q OFFSET, then SAVE.";
            AppendLog($"RX IQ START: band={meters.Value}m base={_rxIqBaseFreqHz} → 0x58 + 0x55 RX");
        }
        catch (Exception ex)
        {
            AppendLog($"RX IQ start error: {ex.Message}");
            StatusText = $"RX IQ failed: {ex.Message}";
        }
    }

    private void LeaveRxIqSession(string reason)
    {
        if (!RxIqSessionActive && !RxIqCommitting)
            return;

        RxIqCommitting = false;
        RxIqSessionActive = false;
        RxIqResetAllPrompt = false;
        _suppressRxIqOffset = true;
        _suppressRxIqFreqTune = true;
        try
        {
            RxIqOffset = 0;
        }
        finally
        {
            _suppressRxIqOffset = false;
            _suppressRxIqFreqTune = false;
        }

        // 0x58 band 0 = no band: recv forgets the RX I/Q band, so later I/Q changes are ignored
        // until the next START (as WPF, Ron 2026-11-14).
        if (_radio != null)
        {
            try { _ = _radio.SetIqBandAsync(0); } catch { /* ignore */ }
        }
        RxIqStatus = $"Session ended ({reason}). Press START to re-enter.";
        AppendLog($"RX IQ LEAVE ({reason})");
    }

    [RelayCommand]
    private async Task ZeroRxIqOffsetAsync()
    {
        if (!RxIqSessionActive || _radio == null)
        {
            StatusText = "Start RX IQ first";
            return;
        }

        _suppressRxIqOffset = true;
        try { RxIqOffset = 0; }
        finally { _suppressRxIqOffset = false; }

        try
        {
            await _radio.SetIqOffsetAsync(0).ConfigureAwait(true);
            await _radio.CommitIqAsync().ConfigureAwait(true);
            RxIqCommitting = true;
            RxIqStatus = "Offset ZERO + COMMIT sent (0x52, 0x57)…";
            AppendLog("RX IQ ZERO + COMMIT");
        }
        catch (Exception ex)
        {
            AppendLog($"RX IQ zero error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ResetRxIqFreq()
    {
        _suppressRxIqFreqTune = true;
        try { RxIqFreqOffsetHz = 0; }
        finally { _suppressRxIqFreqTune = false; }

        if (RxIqSessionActive)
        {
            _ = ApplyRxIqTuneFrequencyAsync();
            RxIqStatus = $"LO fine cleared — freq {RxIqFreqDisplay}.";
        }
        else
        {
            RefreshRxIqFreqDisplay();
            RxIqStatus = "LO fine offset cleared.";
        }
        AppendLog("RX IQ RESET FREQ");
    }

    [RelayCommand]
    private async Task ApplyRxIqAsync()
    {
        if (!RxIqSessionActive || _radio == null)
        {
            StatusText = "Start RX IQ first";
            return;
        }

        // WPF cmd-076 / 11.1.0 port: ask first; No = nothing saved.
        if (!await MsccDialog.ConfirmAsync("SAVE THE CURRENT I/Q VALUE?", "MSCC").ConfigureAwait(true))
        {
            AppendLog("RX IQ SAVE cancelled");
            RxIqStatus = "SAVE cancelled - value NOT saved. Press SAVE and choose Yes to save.";
            return;
        }

        try
        {
            RxIqCommitting = true;
            RxIqStatus = "SAVING… (0x57)";
            await _radio.CommitIqAsync().ConfigureAwait(true);
            AppendLog($"RX IQ APPLY (0x57) band={_rxIqBandMeters} offset={RxIqOffset}");
        }
        catch (Exception ex)
        {
            RxIqCommitting = false;
            AppendLog($"RX IQ apply error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ResetAllRxIq()
    {
        if (!RxIqSessionActive)
        {
            StatusText = "Start RX IQ first";
            return;
        }

        RxIqResetAllPrompt = true;
        RxIqStatus = "Confirm APPLY ALL (applies current I/Q to every band)?";
    }

    [RelayCommand]
    private async Task ConfirmResetAllRxIqAsync()
    {
        RxIqResetAllPrompt = false;
        if (!RxIqSessionActive || _radio == null) return;
        try
        {
            await _radio.SetIqOffsetAsync(RxIqOffset).ConfigureAwait(true);
            await _radio.ResetAllIqBandsAsync(rxIq: true).ConfigureAwait(true);
            RxIqStatus = "APPLY ALL sent — all bands set to current I/Q offset (0x8D).";
            AppendLog($"RX IQ RESET ALL offset={RxIqOffset}");
        }
        catch (Exception ex)
        {
            AppendLog($"RX IQ reset-all error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void CancelResetAllRxIq()
    {
        RxIqResetAllPrompt = false;
        RxIqStatus = "APPLY ALL cancelled - nothing changed.";
    }

    private void EnsureTxIqBandItems()
    {
        if (TxIqBandItems.Count > 0) return;
        foreach (int n in TxIqBandNumbers)
        {
            TxIqBandItems.Add(new PowerCalBandItem
            {
                BandNumber = n,
                BandLabel = n.ToString(CultureInfo.InvariantCulture),
                IsCalibrated = false,
                IsSelected = false
            });
        }
    }

    private void ForceStopTxIqSession(string reason)
    {
        if (!TxIqTxOn && !TxIqCommitting && !TxIqResetAllPrompt) return;
        if (_radio != null && IsConnected)
        {
            try
            {
                _ = _radio.SetAutoTuneAsync(false);
                _ = _radio.SetIqCalibrationTuneAsync(false);
            }
            catch { /* best effort */ }
        }

        TxIqTxOn = false;
        TxIqCommitting = false;
        TxIqResetAllPrompt = false;
        AppendLog($"TX IQ session stop ({reason})");
    }

    [RelayCommand]
    private async Task SelectTxIqBandAsync(int band)
    {
        if (AmpOn)
        {
            StatusText = "TX IQ requires QRP (AMP off)";
            return;
        }

        if (TxIqTxOn)
        {
            StatusText = "Turn TX OFF before band change";
            return;
        }

        if (band <= 0) return;
        EnsureTxIqBandItems();
        foreach (var item in TxIqBandItems)
            item.IsSelected = item.BandNumber == band;
        TxIqSelectedBand = band;

        long freq = GetTxIqFrequencyHz(band);
        _suppressTxIqOffset = true;
        try { TxIqOffset = 0; }
        finally { _suppressTxIqOffset = false; }
        _suppressTxIqPhase = true;   /* trans reports the band's phase (0x2B) right after 0x58 */
        try { TxIqPhase = 0; }
        finally { _suppressTxIqPhase = false; }

        if (CanOperate() && _radio != null)
        {
            try
            {
                if (freq > 0)
                    await ApplyFrequencyAsync(freq, $"tx-iq {band}m").ConfigureAwait(true);
                await _radio.SetIqCalibrationRxTxAsync(true).ConfigureAwait(true);
                await _radio.SetIqBandAsync(band).ConfigureAwait(true);
                TxIqStatus = $"{band}M @ {freq / 1_000_000.0:F3} MHz — set power, then TX ON.";
                AppendLog($"TX IQ band {band}m freq={freq} (ms-sdr iq_calibration_freqs)");
            }
            catch (Exception ex)
            {
                AppendLog($"TX IQ band error: {ex.Message}");
            }
        }
        else
        {
            if (freq > 0)
            {
                _frequencyHz = freq;
                UpdateFrequencyUi(freq);
                BandText = band + "m";
            }
            TxIqStatus = $"{band}M selected (not connected).";
        }
    }

    partial void OnTxIqOffsetChanged(int value)
    {
        if (_suppressTxIqOffset || !TxIqTxOn || TxIqSelectedBand <= 0) return;
        int v = Math.Clamp(value, -200, 200);
        if (v != value)
        {
            _suppressTxIqOffset = true;
            TxIqOffset = v;
            _suppressTxIqOffset = false;
            return;
        }

        if (!CanOperate() || _radio == null) return;
        _ = SendCalAsync(() => _radio.SetIqOffsetAsync(v), $"TX IQ offset 0x52={v}");
    }

    partial void OnTxIqPhaseChanged(int value)
    {
        if (_suppressTxIqPhase || !TxIqTxOn || TxIqSelectedBand <= 0) return;
        int v = Math.Clamp(value, -400, 400);
        if (v != value)
        {
            _suppressTxIqPhase = true;
            try { TxIqPhase = v; }
            finally { _suppressTxIqPhase = false; }
        }
        if (!CanOperate() || _radio == null) return;
        _ = SendCalAsync(() => _radio.SetIqPhaseAsync(v), $"TX IQ phase 0x2A={v} ({v * 0.05:F2} deg)");
    }

    partial void OnTxIqPowerChanged(int value)
    {
        if (TxIqSelectedBand <= 0) return;
        if (!CanOperate() || _radio == null) return;
        int p = Math.Clamp(value, 0, 100);
        _ = SendCalAsync(() => _radio.SetTunePowerAsync(p), $"TX IQ power {p}%");
    }

    [RelayCommand]
    private async Task ToggleTxIqTxAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "FREQUENCY CALIBRATION IN PROGRESS.";
            return;
        }
        if (AmpOn)
        {
            await MsccDialog.AlertAsync("TX IQ balance requires QRP mode (AMP off).").ConfigureAwait(true);
            StatusText = "TX IQ requires QRP (AMP off)";
            return;
        }

        if (TxIqSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("SELECT A BAND").ConfigureAwait(true);
            StatusText = "Select a band for TX IQ";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        if (!TxIqTxOn)
        {
            if (!await EnsureCalLoadWarningAsync().ConfigureAwait(true))
                return;
            try
            {
                await EndUserSplitForSessionAsync("TX IQ").ConfigureAwait(true);
                _modeBeforeTxIq = string.IsNullOrWhiteSpace(ModeText) ? "USB" : ModeText;
                long freq = GetTxIqFrequencyHz(TxIqSelectedBand);
                if (freq > 0)
                {
                    _frequencyHz = freq;
                    UpdateFrequencyUi(freq);
                }
                await _radio.SetIqCalibrationRxTxAsync(true).ConfigureAwait(true);
                await _radio.SetIqBandAsync(TxIqSelectedBand).ConfigureAwait(true);
                await _radio.SetTunePowerAsync(TxIqPower).ConfigureAwait(true);
                await _radio.SetModeAsync("TUNE").ConfigureAwait(true);
                ModeText = "TUNE";
                await _radio.SetAutoTuneAsync(true).ConfigureAwait(true);
                await _radio.SetIqCalibrationTuneAsync(true).ConfigureAwait(true);
                TxIqTxOn = true;
                TxIqStatus =
                    $"TX ON @ {freq / 1_000_000.0:F3} MHz — null image with OFFSET, then SAVE or TX OFF.";
                AppendLog($"TX IQ TX ON band={TxIqSelectedBand} freq={freq} power={TxIqPower}");
            }
            catch (Exception ex)
            {
                AppendLog($"TX IQ TX error: {ex.Message}");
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
        if (_radio != null && IsConnected)
        {
            try
            {
                await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
                await _radio.SetIqCalibrationTuneAsync(false).ConfigureAwait(true);
                string restore = string.IsNullOrWhiteSpace(_modeBeforeTxIq) ||
                                 string.Equals(_modeBeforeTxIq, "TUNE", StringComparison.OrdinalIgnoreCase)
                    ? "USB"
                    : _modeBeforeTxIq;
                await _radio.SetModeAsync(restore).ConfigureAwait(true);
                ModeText = restore;
            }
            catch (Exception ex)
            {
                AppendLog($"TX IQ stop error: {ex.Message}");
            }
        }

        TxIqTxOn = false;
        AppendLog("TX IQ TX OFF");
    }

    [RelayCommand]
    private async Task ApplyTxIqAsync()
    {
        if (AmpOn)
        {
            await MsccDialog.AlertAsync("TX IQ balance requires QRP mode (AMP off).").ConfigureAwait(true);
            StatusText = "TX IQ requires QRP (AMP off)";
            return;
        }

        if (TxIqSelectedBand <= 0)
        {
            await MsccDialog.AlertAsync("Select a Band").ConfigureAwait(true);
            StatusText = "Select a band for TX IQ";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            await MsccDialog.AlertAsync("Connect first").ConfigureAwait(true);
            StatusText = "Connect first";
            return;
        }

        if (!await MsccDialog.ConfirmAsync("SAVE THE CURRENT I/Q VALUE?", "MSCC").ConfigureAwait(true))
            return;

        try
        {
            TxIqCommitting = true;
            TxIqStatus = "SAVING…";
            await _radio.CommitIqAsync().ConfigureAwait(true);
            AppendLog($"TX IQ COMMIT (0x57) band={TxIqSelectedBand} offset={TxIqOffset} phase={TxIqPhase}");
        }
        catch (Exception ex)
        {
            TxIqCommitting = false;
            AppendLog($"TX IQ apply error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ResetAllTxIq()
    {
        if (AmpOn)
        {
            StatusText = "TX IQ requires QRP (AMP off)";
            return;
        }

        if (TxIqTxOn)
        {
            StatusText = "Turn TX OFF before reset";
            return;
        }

        TxIqResetAllPrompt = true;
        TxIqStatus = "Confirm factory RESET ALL I/Q bands?";
    }

    [RelayCommand]
    private async Task ConfirmResetAllTxIqAsync()
    {
        TxIqResetAllPrompt = false;
        if (!CanOperate() || _radio == null) return;
        try
        {
            await _radio.ResetAllIqBandsAsync(rxIq: false).ConfigureAwait(true);
            _suppressTxIqOffset = true;
            try { TxIqOffset = 0; }
            finally { _suppressTxIqOffset = false; }
            _suppressTxIqPhase = true;
            try { TxIqPhase = 0; }
            finally { _suppressTxIqPhase = false; }
            TxIqStatus = "Factory reset of all I/Q bands requested.";
            AppendLog("TX IQ RESET ALL (0x8D)");
            // ms-sdr 3.196: the factory values also go into the radio = calibrated to factory. OK only.
            await MsccDialog.AlertAsync("CALIBRATED TO FACTORY VALUES").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog($"TX IQ reset-all error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void CancelResetAllTxIq()
    {
        TxIqResetAllPrompt = false;
        TxIqStatus = "RESET ALL cancelled.";
    }

    private void OnIqOperationComplete(int op)
    {
        if (RxIqCommitting)
        {
            RxIqCommitting = false;
            RxIqStatus = op switch
            {
                1 => "SAVE/ZERO succeeded (IQ_OPERATION_COMPLETE).",
                0 => "SAVE/ZERO failed (IQ_OPERATION_COMPLETE).",
                _ => $"SAVE complete (operand={op})."
            };
            AppendLog($"RX IQ 0x56 op={op}");
            return;
        }

        if (!TxIqCommitting) return;
        TxIqCommitting = false;
        TxIqStatus = op switch
        {
            1 => "SAVE succeeded (IQ_OPERATION_COMPLETE).",
            0 => "SAVE failed (IQ_OPERATION_COMPLETE).",
            _ => $"SAVE complete (operand={op})."
        };
        AppendLog($"TX IQ 0x56 op={op}");
    }

    private void OnIqValueReported(int v)
    {
        int clamped = Math.Clamp(v, -200, 200);
        if (RxIqSessionActive)
        {
            _suppressRxIqOffset = true;
            try { RxIqOffset = clamped; }
            finally { _suppressRxIqOffset = false; }
            AppendLog($"RX IQ value from server: {v}");
            return;
        }

        if (TxIqSelectedBand <= 0 && !TxIqTxOn) return;
        _suppressTxIqOffset = true;
        try { TxIqOffset = clamped; }
        finally { _suppressTxIqOffset = false; }
        AppendLog($"TX IQ value from server: {v}");
    }

    /// <summary>WPF 10.30.0 port: TX I/Q phase in use (0x2B), steps of 0.05 deg.</summary>
    private void OnIqPhaseReported(int v)
    {
        if (RxIqSessionActive) return;
        if (TxIqSelectedBand <= 0 && !TxIqTxOn) return;
        _suppressTxIqPhase = true;
        try { TxIqPhase = Math.Clamp(v, -400, 400); }
        finally { _suppressTxIqPhase = false; }
        AppendLog($"TX IQ phase from server: {v}");
    }

    // ----- FREQ CAL -----

    partial void OnFreqCalLooseChanged(bool value) =>
        OnPropertyChanged(nameof(FreqCalLooseButtonText));

    partial void OnFreqCalManualModeChanged(bool value)
    {
        OnPropertyChanged(nameof(FreqCalManualButtonText));
        OnPropertyChanged(nameof(FreqCalActionsEnabled));
        OnPropertyChanged(nameof(FreqCalManualButtonEnabled));
        OnPropertyChanged(nameof(FreqCalPpmEnabled));
    }

    partial void OnFreqCalInProgressChanged(bool value)
    {
        OnPropertyChanged(nameof(FreqCalActionsEnabled));
        OnPropertyChanged(nameof(FreqCalManualButtonEnabled));
        OnPropertyChanged(nameof(FreqCalPpmEnabled));
        OnPropertyChanged(nameof(FreqCalAutoCheckEnabled));
        OnPropertyChanged(nameof(IsPowerCalTabEnabled));
        OnPropertyChanged(nameof(IsAmpCalTabEnabled));
        OnPropertyChanged(nameof(IsTxIqTabEnabled));
        OnPropertyChanged(nameof(PowerCalTabHint));
        OnPropertyChanged(nameof(AmpCalTabHint));
        OnPropertyChanged(nameof(TxIqTabHint));
    }

    partial void OnFreqCalAutoModePromptChanged(bool value)
    {
        OnPropertyChanged(nameof(FreqCalActionsEnabled));
        OnPropertyChanged(nameof(FreqCalManualButtonEnabled));
    }

    partial void OnFreqCalManualAcceptPromptChanged(bool value)
    {
        OnPropertyChanged(nameof(FreqCalActionsEnabled));
        OnPropertyChanged(nameof(FreqCalPpmEnabled));
    }

    [RelayCommand]
    private async Task ToggleFreqCalLooseAsync()
    {
        FreqCalLoose = !FreqCalLoose;
        if (!CanOperate() || _radio == null) return;
        try
        {
            await _radio.SetCalLooseAsync(FreqCalLoose).ConfigureAwait(true);
            AppendLog($"Freq Cal: {(FreqCalLoose ? "LOOSE" : "TIGHT")}");
        }
        catch (Exception ex)
        {
            AppendLog($"Freq Cal loose error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void FreqCalAuto()
    {
        if (_freqCalAbortDrainPending)
        {
            AppendLog("Freq Cal: AUTO ignored (drain pending)");
            return;
        }
        if (FreqCalManualMode)
        {
            StatusText = "Exit MANUAL before AUTO";
            return;
        }

        if (FreqCalInProgress)
        {
            StatusText = "Calibration already in progress";
            return;
        }

        if (!CanOperate())
        {
            StatusText = "Connect first";
            return;
        }

        FreqCalResetPrompt = false;
        FreqCalAutoModePrompt = true;
        FreqCalStatus = "Choose COARSE or FINE…";
    }

    [RelayCommand]
    private Task FreqCalAutoCoarseAsync() => StartFreqCalAutoAsync(coarse: true);

    [RelayCommand]
    private Task FreqCalAutoFineAsync() => StartFreqCalAutoAsync(coarse: false);

    [RelayCommand]
    private void FreqCalAutoCancel()
    {
        FreqCalAutoModePrompt = false;
        FreqCalStatus = "AUTO cancelled";
        AppendLog("Freq Cal: AUTO cancelled");
    }

    private async Task StartFreqCalAutoAsync(bool coarse)
    {
        FreqCalAutoModePrompt = false;
        if (!CanOperate() || _radio == null)
        {
            StatusText = "Connect first";
            return;
        }

        await EndUserSplitForSessionAsync("freq cal").ConfigureAwait(true);
        await ForceCwForFreqCalAsync().ConfigureAwait(true);

        _freqCalProgressSteps = 0;
        int freqHz = 0;
        if (_frequencyHz > 0 && _frequencyHz <= int.MaxValue)
            freqHz = (int)_frequencyHz;

        FreqCalProgress = 0;
        FreqCalInProgress = true;
        _freqCalIsAuto = true;
        _lastCalDelta = 0;
        FreqCalStatus = coarse ? "RUNNING COARSE — WAIT" : "RUNNING FINE — WAIT";
        SetFreqCalStatusColor("busy");

        try
        {
            await _radio.SetCalLooseAsync(FreqCalLoose).ConfigureAwait(true);
            await _radio.SetCalCheckAsync(false).ConfigureAwait(true);
            await _radio.SetCalModeAsync(coarse ? 0 : 1).ConfigureAwait(true);
            await _radio.StartCalibrateAsync(freqHz).ConfigureAwait(true);
            AppendLog($"Freq Cal: AUTO start ({(coarse ? "COARSE" : "FINE")}, loose={FreqCalLoose}, f={freqHz})");
        }
        catch (Exception ex)
        {
            FreqCalInProgress = false;
            _freqCalIsAuto = false;
            FreqCalStatus = "AUTO FAILED";
            AppendLog($"Freq Cal: AUTO start error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ToggleFreqCalManualAsync()
    {
        if (FreqCalInProgress)
        {
            StatusText = "Calibration in progress";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            StatusText = "Connect first";
            return;
        }

        if (!FreqCalManualMode)
        {
            try
            {
                await EndUserSplitForSessionAsync("freq cal manual").ConfigureAwait(true);
                ResetFreqCalManualPpmUi(sendToRadio: false);
                await _radio.SetForceCalibrationAsync(true).ConfigureAwait(true);
                FreqCalManualMode = true;
                FreqCalStatus = "MANUAL CALIBRATION";
                AppendLog("Freq Cal: entered MANUAL");
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal manual start error: {ex.Message}");
            }
        }
        else
        {
            FlushFreqCalManualPpmPending(force: true);
            FreqCalManualAcceptPrompt = true;
            FreqCalStatus = "Accept this MANUAL calibration?";
        }
    }

    [RelayCommand]
    private async Task AcceptFreqCalManualAsync()
    {
        FreqCalManualAcceptPrompt = false;
        if (_radio != null && IsConnected)
        {
            try
            {
                await _radio.SetForceCalibrationAsync(false).ConfigureAwait(true);
                await _radio.SetCalibrationFinishedAsync(true).ConfigureAwait(true);
                _freqCalResetPendingAuto = false;
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal manual accept error: {ex.Message}");
            }
        }

        FreqCalManualMode = false;
        ResetFreqCalManualPpmUi(sendToRadio: false);
        FreqCalStatus = "MANUAL CALIBRATED";
        AppendLog("Freq Cal: MANUAL accepted");
    }

    [RelayCommand]
    private async Task RejectFreqCalManualAsync()
    {
        FreqCalManualAcceptPrompt = false;
        if (_radio != null && IsConnected)
        {
            try
            {
                await _radio.SetForceCalibrationAsync(false).ConfigureAwait(true);
                await _radio.SetCalibrationFinishedAsync(false).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal manual reject error: {ex.Message}");
            }
        }

        FreqCalManualMode = false;
        ResetFreqCalManualPpmUi(sendToRadio: false);
        FreqCalStatus = "NOT CALIBRATED";
        AppendLog("Freq Cal: MANUAL rejected");
    }

    [RelayCommand]
    private void FreqCalPpmMinus() => StepFreqCalManualPpm(-1);

    [RelayCommand]
    private void FreqCalPpmPlus() => StepFreqCalManualPpm(+1);

    private void StepFreqCalManualPpm(int delta)
    {
        if (!FreqCalManualMode) return;
        int next = Math.Clamp(FreqCalManualPpm + delta, FreqCalManualPpmMin, FreqCalManualPpmMax);
        if (next == FreqCalManualPpm) return;
        FreqCalManualPpm = next;
        ScheduleFreqCalManualPpmSend();
    }

    private void ResetFreqCalManualPpmUi(bool sendToRadio)
    {
        FreqCalManualPpm = 0;
        _freqCalManualPpmLastSent = int.MinValue;
        StopFreqCalManualPpmTimer();
        if (sendToRadio && _radio != null && IsConnected)
            _ = SendCalAsync(() => _radio.SetCalSetCoarseAsync(0), "Freq Cal PPM 0");
    }

    private void ScheduleFreqCalManualPpmSend()
    {
        var elapsed = (DateTime.UtcNow - _freqCalManualPpmLastSendUtc).TotalMilliseconds;
        if (elapsed >= FreqCalManualPpmMinIntervalMs)
        {
            FlushFreqCalManualPpmPending(force: true);
            return;
        }

        if (_freqCalManualPpmTimer == null)
        {
            _freqCalManualPpmTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _freqCalManualPpmTimer.Tick += (_, _) =>
            {
                var wait = (DateTime.UtcNow - _freqCalManualPpmLastSendUtc).TotalMilliseconds;
                if (wait >= FreqCalManualPpmMinIntervalMs)
                    FlushFreqCalManualPpmPending(force: true);
            };
        }

        if (!_freqCalManualPpmTimer.IsEnabled)
            _freqCalManualPpmTimer.Start();
    }

    private void FlushFreqCalManualPpmPending(bool force)
    {
        if (!force && (DateTime.UtcNow - _freqCalManualPpmLastSendUtc).TotalMilliseconds < FreqCalManualPpmMinIntervalMs)
            return;

        StopFreqCalManualPpmTimer();
        if (!FreqCalManualMode || _radio == null || !IsConnected) return;
        if (FreqCalManualPpm == _freqCalManualPpmLastSent) return;

        int val = FreqCalManualPpm;
        _freqCalManualPpmLastSent = val;
        _freqCalManualPpmLastSendUtc = DateTime.UtcNow;
        _ = SendCalAsync(() => _radio.SetCalSetCoarseAsync(val), $"Freq Cal PPM {val}");
    }

    private void StopFreqCalManualPpmTimer()
    {
        if (_freqCalManualPpmTimer is { IsEnabled: true })
            _freqCalManualPpmTimer.Stop();
    }

    [RelayCommand]
    private async Task FreqCalCheckAsync()
    {
        if (_freqCalAbortDrainPending)
        {
            AppendLog("Freq Cal: CHECK ignored (drain pending)");
            return;
        }
        if (FreqCalInProgress)
        {
            StatusText = "Calibration already in progress";
            return;
        }

        if (!CanOperate() || _radio == null)
        {
            StatusText = "Connect first";
            return;
        }

        if (_freqCalResetPendingAuto)
        {
            bool ok = await MsccDialog.OkCancelAsync(
                "Calibration was reset. Run AUTO first.\n\nClick OK to run CHECK anyway, or Cancel.",
                "MSCC").ConfigureAwait(true);
            if (!ok)
                return;
        }

        await EndUserSplitForSessionAsync("freq cal").ConfigureAwait(true);
        await ForceCwForFreqCalAsync().ConfigureAwait(true);

        _freqCalProgressSteps = 0;
        FreqCalProgress = 0;
        FreqCalInProgress = true;
        _freqCalIsAuto = false;
        _lastCalDelta = 0;
        FreqCalStatus = "CHECKING — WAIT";
        SetFreqCalStatusColor("busy");

        try
        {
            await _radio.SetCalLooseAsync(FreqCalLoose).ConfigureAwait(true);
            AppendLog($"Freq Cal: LOOSE={(FreqCalLoose ? "on" : "off")} before CHECK");
            await _radio.SetCalCheckAsync(true).ConfigureAwait(true);
            AppendLog("Freq Cal: CHECK started");
        }
        catch (Exception ex)
        {
            FreqCalInProgress = false;
            FreqCalStatus = "CHECK FAILED";
            AppendLog($"Freq Cal CHECK error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void FreqCalReset()
    {
        if (FreqCalInProgress || FreqCalManualMode)
        {
            StatusText = "Finish cal session first";
            return;
        }

        FreqCalResetPrompt = true;
        FreqCalStatus = "Confirm RESET?";
    }

    [RelayCommand]
    private async Task ConfirmFreqCalResetAsync()
    {
        FreqCalResetPrompt = false;
        if (!CanOperate() || _radio == null)
        {
            StatusText = "Connect first";
            return;
        }

        try
        {
            await _radio.SetCalResetAsync(true).ConfigureAwait(true);
            _freqCalResetPendingAuto = true;
            FreqCalStatus = "RESET";
            SetFreqCalStatusColor("idle");
            AppendLog("Freq Cal: RESET");
        }
        catch (Exception ex)
        {
            AppendLog($"Freq Cal reset error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void CancelFreqCalReset()
    {
        FreqCalResetPrompt = false;
        FreqCalStatus = "OK";
    }

    /// <summary>
    /// AUTO/CHECK need CW demod + 200 Hz filter + 600 Hz pitch (Goertzel listens at ~600 Hz).
    /// Also re-sends VFO so LO matches pitch-offset path after mode change.
    /// </summary>
    private async Task ForceCwForFreqCalAsync()
    {
        if (_radio == null || !IsConnected)
            return;

        string currentMode = (ActiveModeString ?? "").Trim();
        if (!string.Equals(currentMode, "CW", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await _radio.SetModeAsync("CW").ConfigureAwait(true);
                if (UseVfoA)
                {
                    ModeText = "CW";
                    NotifyModeFlags();
                }
                else
                    VfoBModeText = "CW";
                RefreshSpectrumFilterOverlay();
                SyncRfPowerFromMode();
                AppendLog("Freq Cal: mode → CW (for Goertzel / 600 Hz pitch path)");
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal mode CW error: {ex.Message}");
            }
        }

        // Labels: 1.8k=0, 400=1, 200=2
        if (_cwFilterIndex != 2)
        {
            _cwFilterIndex = 2;
            CwFilterLabel = CwFilterLabels[2];
            RefreshSpectrumFilterOverlay();
            await SendCwFilterAsync(2).ConfigureAwait(true);
        }

        // Pitch index 1 = 600 Hz (must be index, not Hz)
        if (CwPitchIndex != 1)
        {
            // Set without double-send: property change sends pitch
            CwPitchIndex = 1;
        }
        else
        {
            // Ensure radio has 600 Hz even if UI already showed it
            try
            {
                await _radio.SetCwPitchAsync(1).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal pitch error: {ex.Message}");
            }
        }

        long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        if (hz > 0)
        {
            try
            {
                await _radio.SetFrequencyAsync(hz).ConfigureAwait(true);
                AppendLog($"Freq Cal: re-sent freq {hz} after CW setup");
            }
            catch (Exception ex)
            {
                AppendLog($"Freq Cal retune error: {ex.Message}");
            }
        }

        RefreshSpectrumFilterOverlay();
    }

    private void OnFreqCalStatusReported(int value)
    {
        bool wasInProgress = FreqCalInProgress;
        bool wasAuto = _freqCalIsAuto;
        FreqCalInProgress = false;
        _freqCalIsAuto = false;

        if (!wasInProgress)
        {
            AppendLog($"Freq Cal: status {value}");
            return;
        }

        string statusText = wasAuto
            ? (value == 1 ? "AUTO COMPLETED" : "AUTO FAILED")
            : (value == 1 ? "CHECK COMPLETED" : "CHECK FAILED");

        if (_lastCalDelta != 0 && Math.Abs(_lastCalDelta) < 10_000)
        {
            statusText += $"  {_lastCalDelta} Hz";
            _lastCalDelta = 0;
        }

        if (wasAuto && value == 1)
            _freqCalResetPendingAuto = false;
        if (value == 1)
            FreqCalProgress = 100;
        if (!wasAuto && value != 1)
        {
            statusText = "CHECK FAILED\nError may be more than 50 Hz. Run AUTO (COARSE).";
            SetFreqCalStatusColor("fail");
        }
        else
            SetFreqCalStatusColor(value == 1 ? "ok" : "fail");

        FreqCalStatus = statusText;
        AppendLog($"Freq Cal: {(wasAuto ? "AUTO" : "CHECK")} status={value}");
        if (_freqCalRestorePending)
        {
            _freqCalRestorePending = false;
            _ = LeaveFreqCalTab(sendToRadio: true);
        }
    }

    private void OnFreqCalDeltaReported(int value)
    {
        _lastCalDelta = value;
        string st = FreqCalStatus ?? "";
        if ((st.StartsWith("CHECK COMPLETED", StringComparison.Ordinal) ||
             st.StartsWith("CHECK FAILED", StringComparison.Ordinal) ||
             st.StartsWith("AUTO COMPLETED", StringComparison.Ordinal) ||
             st.StartsWith("AUTO FAILED", StringComparison.Ordinal)) &&
            Math.Abs(value) < 10_000 &&
            !st.Contains("Hz", StringComparison.Ordinal))
        {
            FreqCalStatus = st + $"  {value} Hz";
            _lastCalDelta = 0;
        }

        AppendLog($"Freq Cal: Delta {value} Hz");
    }

    private void ForceStopFreqCal(string reason)
    {
        if (!FreqCalInProgress && !FreqCalManualMode && !FreqCalAutoModePrompt &&
            !FreqCalManualAcceptPrompt && !FreqCalResetPrompt)
            return;

        StopFreqCalManualPpmTimer();
        if (_radio != null && IsConnected && FreqCalManualMode)
        {
            try
            {
                _ = _radio.SetForceCalibrationAsync(false);
                _ = _radio.SetCalibrationFinishedAsync(false);
            }
            catch { /* best effort */ }
        }

        FreqCalInProgress = false;
        _freqCalIsAuto = false;
        FreqCalManualMode = false;
        FreqCalAutoModePrompt = false;
        FreqCalManualAcceptPrompt = false;
        FreqCalResetPrompt = false;
        ResetFreqCalManualPpmUi(sendToRadio: false);
        FreqCalStatus = "STOPPED";
        SetFreqCalStatusColor("idle");
        _freqCalProgressSteps = 0;
        FreqCalProgress = 0;
        EndFreqCalAbortDrain("disconnect");
        AppendLog($"Freq Cal forced stop ({reason})");
    }

    private void SetFreqCalStatusColor(string kind)
    {
        FreqCalStatusBrush = kind switch
        {
            "busy" => FaceBrush("UiFaceWarnTextBrush", "#FFD08A"),
            "fail" => new SolidColorBrush(Color.Parse("#FF5555")),
            _ => FaceBrush("UiFaceOkTextBrush", "#A8EBC8"),
        };
        OnPropertyChanged(nameof(FreqCalStatusBrush));
    }

    private static IBrush FaceBrush(string key, string fallback)
    {
        if (Application.Current?.TryGetResource(key, null, out var value) == true && value is IBrush brush)
            return brush;
        return new SolidColorBrush(Color.Parse(fallback));
    }

    public async Task<bool> EnterFreqCalTab()
    {
        if (_freqCalRestorePending)
        {
            _freqCalRestorePending = false;
            AppendLog("Freq Cal: deferred restore cancelled (tab re-entered)");
        }
        _freqCalTabActive = true;
        if (!IsConnected || string.IsNullOrWhiteSpace(ActiveModeString))
        {
            AppendLog("Freq Cal ENTER: idle / mode unknown — hold later");
            return false;
        }
        if (_freqCalHoldingCw)
            return false;

        _freqCalModeSaved = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        _freqCalFilterSaved = _cwFilterIndex;
        _freqCalPitchSaved = CwPitchIndex;
        _freqCalSavedVfoA = UseVfoA;
        _freqCalHoldingCw = true;
        _freqCalEntryHeld = true;
        if (!_freqCalZoomHeld)
        {
            // WPF 11.1.2 port: cal signal easy to see at 4x; the left-panel zoom still works.
            _freqCalSavedZoom = SpectrumZoom;
            _freqCalZoomHeld = true;
            SpectrumZoom = 4.0;
        }
        _suppressLastUsedSave = true;
        try
        {
            await ForceCwForFreqCalAsync().ConfigureAwait(true);
        }
        finally
        {
            _suppressLastUsedSave = false;
        }
        AppendLog($"Freq Cal ENTER: mode {_freqCalModeSaved} → CW, filter/pitch saved");
        return true;
    }

    public void DeferFreqCalRestore() => _freqCalRestorePending = true;

    /// <summary>WPF 11.1.2 port: left-panel SPECTRUM ZOOM from before FREQ CAL (the tab opens at 4x).</summary>
    private double _freqCalSavedZoom = 1.0;
    private bool _freqCalZoomHeld;

    private void RestoreFreqCalZoom()
    {
        if (!_freqCalZoomHeld) return;
        _freqCalZoomHeld = false;
        SpectrumZoom = _freqCalSavedZoom;
    }

    /// <summary>
    /// FREQ CAL tab still selected after Connect: re-apply CW even if DIG-U overlay ate the USB report.
    /// </summary>
    private void MaybeReenterFreqCalTab()
    {
        if (!_freqCalTabActive || _freqCalHoldingCw || !IsConnected)
            return;
        _ = ReenterFreqCalTabAfterConnectAsync();
    }

    private async Task ReenterFreqCalTabAfterConnectAsync()
    {
        bool applied = await EnterFreqCalTab().ConfigureAwait(true);
        if (applied)
            AppendLog("Freq Cal: Start with tab open, re-applied CW/600/200");
    }

    public async Task LeaveFreqCalTab(bool sendToRadio = true, bool tabStillOpen = false)
    {
        _freqCalTabActive = tabStillOpen;
        if (!tabStillOpen)
            RestoreFreqCalZoom();   // WPF 11.1.2 port: main-screen zoom back
        if (!_freqCalHoldingCw)
        {
            _freqCalEntryHeld = false;
            return;
        }
        string restore = _freqCalModeSaved;
        int filt = _freqCalFilterSaved;
        int pitch = _freqCalPitchSaved;
        _freqCalHoldingCw = false;
        _freqCalEntryHeld = false;
        _suppressLastUsedSave = true;
        try
        {
            if (sendToRadio && IsConnected && _radio != null)
            {
                _cwFilterIndex = Math.Clamp(filt, 0, CwFilterLabels.Length - 1);
                CwFilterLabel = CwFilterLabels[_cwFilterIndex];
                await SendCwFilterAsync(_cwFilterIndex).ConfigureAwait(true);
                CwPitchIndex = Math.Clamp(pitch, 0, Math.Max(0, CwPitchOptions.Count - 1));
                if (!string.Equals(restore, "CW", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(restore))
                {
                    await _radio.SetModeAsync(restore).ConfigureAwait(true);
                    if (_freqCalSavedVfoA)
                    {
                        ModeText = restore;
                        NotifyModeFlags();
                    }
                    else
                        VfoBModeText = restore;
                    RefreshSpectrumFilterOverlay();
                    SyncRfPowerFromMode();
                }
            }
            else
            {
                _cwFilterIndex = Math.Clamp(filt, 0, CwFilterLabels.Length - 1);
                CwFilterLabel = CwFilterLabels[_cwFilterIndex];
                CwPitchIndex = Math.Clamp(pitch, 0, Math.Max(0, CwPitchOptions.Count - 1));
                if (!string.IsNullOrWhiteSpace(restore) &&
                    !string.Equals(restore, "CW", StringComparison.OrdinalIgnoreCase))
                {
                    if (_freqCalSavedVfoA)
                    {
                        ModeText = restore;
                        NotifyModeFlags();
                    }
                    else
                        VfoBModeText = restore;
                }
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Freq Cal LEAVE error: {ex.Message}");
        }
        finally
        {
            _suppressLastUsedSave = false;
        }
        AppendLog($"Freq Cal LEAVE: restored mode {restore}, filter {filt}, pitch {pitch}");
    }

    [RelayCommand]
    private void FreqCalStop()
    {
        if (!FreqCalInProgress)
            return;
        AppendLog(_freqCalIsAuto ? "Freq Cal: STOP pressed during AUTO" : "Freq Cal: STOP pressed during CHECK");
        if (_radio != null)
        {
            try { _ = _radio.AbortCalibrationAsync(); }
            catch (Exception ex) { AppendLog("Freq Cal STOP: " + ex.Message); }
        }
        ResetFreqCalSessionOnStop();
        BeginFreqCalAbortDrain();
    }

    private void ResetFreqCalSessionOnStop()
    {
        FreqCalInProgress = false;
        _freqCalIsAuto = false;
        _freqCalRestorePending = false;
        FreqCalProgress = 0;
        _freqCalProgressSteps = 0;
        _lastCalDelta = 0;
        FreqCalStatus = "STOPPED";
        SetFreqCalStatusColor("idle");
    }

    private void BeginFreqCalAbortDrain()
    {
        _freqCalAbortDrainPending = true;
        OnPropertyChanged(nameof(FreqCalAbortDrainPending));
        OnPropertyChanged(nameof(FreqCalAutoCheckEnabled));
        FreqCalStatus = "STOPPED — wait…";
        SetFreqCalStatusColor("idle");
        _freqCalAbortDrainTimer?.Stop();
        _freqCalAbortDrainTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(36) };
        _freqCalAbortDrainTimer.Tick += (_, _) => EndFreqCalAbortDrain("client timeout");
        _freqCalAbortDrainTimer.Start();
        AppendLog("Freq Cal: STOP - waiting for server drain");
    }

    private void EndFreqCalAbortDrain(string why)
    {
        if (!_freqCalAbortDrainPending)
            return;
        _freqCalAbortDrainPending = false;
        _freqCalAbortDrainTimer?.Stop();
        _freqCalAbortDrainTimer = null;
        OnPropertyChanged(nameof(FreqCalAbortDrainPending));
        OnPropertyChanged(nameof(FreqCalAutoCheckEnabled));
        if ((FreqCalStatus ?? "").StartsWith("STOPPED", StringComparison.Ordinal))
        {
            FreqCalStatus = "STOPPED";
            SetFreqCalStatusColor("idle");
        }
        AppendLog($"Freq Cal: drain done ({why})");
    }

    private void OnCalAbortStateReported(int value)
    {
        if (value == 1)
            EndFreqCalAbortDrain("server");
        else if (value == 2)
        {
            if (FreqCalInProgress)
            {
                ResetFreqCalSessionOnStop();
                BeginFreqCalAbortDrain();
            }
            AppendLog("Freq Cal: start refused by server (drain pending)");
        }
    }

    partial void OnCompressionChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressCompressionCommand || !CanOperate()) return;
        _ = SendCompressionLevelAsync(Math.Clamp(value, 0, 24));
    }

    partial void OnMonitorOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressMonitorCommand || !CanOperate()) return;
        _ = SendMonitorAsync(value);
    }

    partial void OnNbOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressNbCommand || !CanOperate()) return;
        _ = SendNbOnAsync(value);
    }

    partial void OnNbPulseChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressNbCommand || !CanOperate()) return;
        _ = SendNbPulseAsync(Math.Clamp(value, 50, 510));
    }

    partial void OnNbThresholdChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressNbCommand || !CanOperate()) return;
        _ = SendNbThresholdAsync(Math.Clamp(value, 1, 1000));
    }

    partial void OnNrOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressNrCommand || !CanOperate()) return;
        _ = SendNrOnAsync(value);
    }

    partial void OnNrLevelChanged(int value)
    {
        ScheduleSaveClientSettings();
        if (_suppressNrCommand || !CanOperate() || !NrOn) return;
        _ = SendNrLevelAsync(Math.Clamp(value, 0, 100));
    }

    partial void OnAnOnChanged(bool value)
    {
        ScheduleSaveClientSettings();
        if (_suppressAnCommand || !CanOperate()) return;
        _ = SendAnOnAsync(value);
    }

    private async Task SendAgcLevelAsync(int level)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetAgcLevelAsync(level).ConfigureAwait(true);
            AppendLog($"AGC → {AgcButtonText} ({level})");
        }
        catch (Exception ex) { AppendLog($"AGC error: {ex.Message}"); }
    }

    private async Task SendAgcFastReleaseAsync(int ms)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetAgcFastReleaseAsync(ms).ConfigureAwait(true);
            AppendLog($"AGC Fast Release {ms} ms");
        }
        catch (Exception ex) { AppendLog($"AGC fast error: {ex.Message}"); }
    }

    private async Task SendAmpAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetPaBypassAsync(on).ConfigureAwait(true);
            AppendLog($"AMP {(on ? "ON (QRO)" : "OFF (QRP)")}");
        }
        catch (Exception ex) { AppendLog($"AMP error: {ex.Message}"); }
    }

    private async Task SendCompressionStateAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetCompressionStateAsync(on).ConfigureAwait(true);
            AppendLog($"CMP {(on ? "ON" : "OFF")}");
        }
        catch (Exception ex) { AppendLog($"CMP error: {ex.Message}"); }
    }

    private async Task SendCompressionLevelAsync(int level)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetCompressionLevelAsync(level).ConfigureAwait(true);
            AppendLog($"CMP level {level}");
        }
        catch (Exception ex) { AppendLog($"CMP level error: {ex.Message}"); }
    }

    private async Task SendMonitorAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetMonitorAsync(on).ConfigureAwait(true);
            AppendLog($"MON {(on ? "ON" : "OFF")}");
        }
        catch (Exception ex) { AppendLog($"MON error: {ex.Message}"); }
    }

    private async Task SendNbOnAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetNbOnAsync(on).ConfigureAwait(true);
            AppendLog($"NB {(on ? "ON" : "OFF")}");
        }
        catch (Exception ex) { AppendLog($"NB error: {ex.Message}"); }
    }

    private async Task SendNbPulseAsync(int us)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetNbPulseWidthAsync(us).ConfigureAwait(true);
            AppendLog($"NB pulse {us} µs");
        }
        catch (Exception ex) { AppendLog($"NB pulse error: {ex.Message}"); }
    }

    private async Task SendNbThresholdAsync(int thr)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetNbThresholdAsync(thr).ConfigureAwait(true);
            AppendLog($"NB thr {thr}");
        }
        catch (Exception ex) { AppendLog($"NB thr error: {ex.Message}"); }
    }

    private async Task SendNrOnAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetNrOnAsync(on, NrLevel).ConfigureAwait(true);
            AppendLog($"NR {(on ? $"ON level={NrLevel}" : "OFF")}");
        }
        catch (Exception ex) { AppendLog($"NR error: {ex.Message}"); }
    }

    private async Task SendNrLevelAsync(int level)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetNrLevelAsync(level).ConfigureAwait(true);
            AppendLog($"NR level {level}");
        }
        catch (Exception ex) { AppendLog($"NR level error: {ex.Message}"); }
    }

    private async Task SendAnOnAsync(bool on)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetAutoNotchOnAsync(on).ConfigureAwait(true);
            AppendLog($"AN {(on ? "ON" : "OFF")}");
        }
        catch (Exception ex) { AppendLog($"AN error: {ex.Message}"); }
    }

    private async Task ApplyFrequencyAsync(long hz, string reason)
    {
        long oldHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string oldKey = FilterBandKey(oldHz);

        // Update local VFO state even when offline
        if (UseVfoA)
        {
            _frequencyHz = hz;
            UpdateFrequencyUi(hz);
            /* Keep VFO-B display in sync for FM offset (even offline / before radio send). */
            if (IsFmOffsetActive())
                UpdateLocalFmVfoBFromA(hz);
        }
        else
        {
            _vfoBFrequencyHz = hz;
            VfoBDisplayMhz = FormatMhz(hz);
        }

        BandText = BandNameForFrequency(hz);
        if (!string.Equals(BandText, "gen", StringComparison.OrdinalIgnoreCase) &&
            !reason.StartsWith("gen ", StringComparison.OrdinalIgnoreCase))
            _onGenBand = false;

        string newKey = FilterBandKey(hz);
        if (oldKey != newKey && !string.IsNullOrEmpty(oldKey)
            && IsConnected
            && !_suppressLastUsedSave
            && !IsCalibrationOrIqSessionActive()
            && !ReasonSkipsFilterBandChange(reason))
        {
            _lastUsedSaveTimer?.Stop();
            SaveLastUsedBand(oldKey, oldHz);
            LoadFiltersForActiveBand();
        }

        if (IsConnected && hz > 0)
        {
            string personalityMode = UseVfoA ? ModeText : VfoBModeText;
            BandLastUsedStore.RememberLastPersonalityFreq(hz, personalityMode);
        }

        // Debounced last-used for on-air tuning only (not band switch / cal / IQ sessions)
        if (ShouldUpdateLastUsed(reason))
            ScheduleSaveLastUsed();

        // Connect safety updates the screen only. It must not send, must not log
        // "Sent VFO… freq" (that line means the radio was tuned), and must not
        // queue a send of its own. SendStartupTuneOnceAsync is the one wire send,
        // after IsConnected, including when this return happened during the
        // server-exit wait (IsConnected still false).
        if (string.Equals(reason, "fw-personality", StringComparison.Ordinal))
        {
            ScheduleSaveClientSettings();
            return;
        }

        if (_radio == null || !IsConnected)
        {
            ScheduleSaveClientSettings();
            return;
        }

        try
        {
            await _radio.SetFrequencyAsync(hz).ConfigureAwait(true);
            // PTT release returns to G_Split_RX_FREQ. Keep it on the VFO A frequency just sent.
            if (UseVfoA && SplitOn)
                await _radio.SetSplitRxFreqAsync(hz).ConfigureAwait(true);
            SyncFavoriteBandFilterFromRadio();
            StatusText = $"Freq {(UseVfoA ? "A" : "B")} {FormatMhz(hz)}";
            AppendLog($"Sent VFO{(UseVfoA ? "A" : "B")} freq {hz} [{reason}]");
            if (IsFmOffsetActive() && UseVfoA)
                await ApplyFmOffsetPolicyAsync().ConfigureAwait(true);
            ScheduleSaveClientSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"Freq failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    private bool IsFmOffsetActive() =>
        !FmSimplex &&
        (ModeIsFm || string.Equals(ModeText, "FM", StringComparison.OrdinalIgnoreCase));

    private void UpdateLocalFmVfoBFromA(long rxHz)
    {
        long tx = rxHz - FmTxOffsetHz;
        if (tx < 0) tx = 0;
        _vfoBFrequencyHz = tx;
        VfoBDisplayMhz = FormatMhz(tx);
        VfoBModeText = "FM";
    }

    /// <summary>These tunes save and load filters themselves, or must not move the filter set.</summary>
    private static bool ReasonSkipsFilterBandChange(string reason)
    {
        if (reason.StartsWith("band ", StringComparison.OrdinalIgnoreCase)) return true;
        if (reason.StartsWith("fw-personality", StringComparison.OrdinalIgnoreCase)) return true;
        if (reason.StartsWith("qrp-cal", StringComparison.OrdinalIgnoreCase)) return true;
        if (reason.StartsWith("amp-cal", StringComparison.OrdinalIgnoreCase)) return true;
        if (reason.StartsWith("tx-iq", StringComparison.OrdinalIgnoreCase)) return true;
        if (reason.StartsWith("rx-iq", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// Last-used band memory is for MAIN on-air use only — not QRP/AMP cal or RX/TX IQ.
    /// </summary>
    private bool ShouldUpdateLastUsed(string reason)
    {
        if (_suppressLastUsedSave) return false;
        if (!IsConnected) return false;
        if (IsCalibrationOrIqSessionActive()) return false;
        if (reason.StartsWith("band ", StringComparison.OrdinalIgnoreCase)) return false;
        if (reason.StartsWith("qrp-cal", StringComparison.OrdinalIgnoreCase)) return false;
        if (reason.StartsWith("amp-cal", StringComparison.OrdinalIgnoreCase)) return false;
        if (reason.StartsWith("tx-iq", StringComparison.OrdinalIgnoreCase)) return false;
        if (reason.StartsWith("rx-iq", StringComparison.OrdinalIgnoreCase)) return false;
        if (reason.StartsWith("gen ", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    private bool IsCalibrationOrIqSessionActive() =>
        PowerCalCalibrating || PowerCalTxOn || PowerCalAcceptPrompt
        || AmpCalCalibrating || AmpCalTxOn || AmpCalAcceptPrompt
        || TxIqTxOn || RxIqSessionActive
        || FreqCalInProgress || FreqCalManualMode;

    private bool VfoRowBlocked()
    {
        if (IsCalibrationOrIqSessionActive())
        {
            StatusText = "VFO buttons are off during calibration / IQ.";
            return true;
        }
        if (IsFmOffsetActive())
        {
            StatusText = "FM offset controls VFO B. Check Simplex to use VFO buttons.";
            return true;
        }
        return false;
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task CopyVfoAToB()
    {
        if (VfoRowBlocked())
            return;
        if (_frequencyHz <= 0)
        {
            StatusText = "Set VFO A first.";
            return;
        }

        long oldHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string oldKey = FilterBandKey(oldHz);
        bool activeChanges = !UseVfoA;

        _vfoBFrequencyHz = _frequencyHz;
        VfoBDisplayMhz = FormatMhz(_frequencyHz);

        bool bandChanged = false;
        if (activeChanges)
        {
            string newKey = FilterBandKey(_vfoBFrequencyHz);
            bandChanged = oldKey != newKey && IsConnected && !IsCalibrationOrIqSessionActive();
            if (bandChanged)
            {
                _lastUsedSaveTimer?.Stop();
                SaveLastUsedBand(oldKey, oldHz);
            }
        }

        VfoBModeText = ModeText;
        if (bandChanged)
            LoadFiltersForActiveBand();
        try
        {
            if (!UseVfoA)
                await PushActiveVfoToRadioAsync(force: false).ConfigureAwait(true);
            if (SplitOn && _radio != null)
                await _radio.SetSplitTxFreqAsync(_vfoBFrequencyHz).ConfigureAwait(true);
            AppendLog($"A>B {FormatMhz(_vfoBFrequencyHz)} {VfoBModeText}");
            ScheduleSaveClientSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"A>B failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task CopyVfoBToA()
    {
        if (VfoRowBlocked())
            return;
        if (_vfoBFrequencyHz <= 0)
        {
            StatusText = "Set VFO B first.";
            return;
        }

        long oldHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string oldKey = FilterBandKey(oldHz);
        bool activeChanges = UseVfoA;

        _frequencyHz = _vfoBFrequencyHz;
        UpdateFrequencyUi(_frequencyHz);

        bool bandChanged = false;
        if (activeChanges)
        {
            string newKey = FilterBandKey(_frequencyHz);
            bandChanged = oldKey != newKey && IsConnected && !IsCalibrationOrIqSessionActive();
            if (bandChanged)
            {
                _lastUsedSaveTimer?.Stop();
                SaveLastUsedBand(oldKey, oldHz);
            }
        }

        ModeText = VfoBModeText;
        NotifyModeFlags();
        if (bandChanged)
            LoadFiltersForActiveBand();
        try
        {
            if (UseVfoA)
                await PushActiveVfoToRadioAsync(force: false).ConfigureAwait(true);
            if (SplitOn && _radio != null)
                await _radio.SetSplitRxFreqAsync(_frequencyHz).ConfigureAwait(true);
            AppendLog($"B>A {FormatMhz(_frequencyHz)} {ModeText}");
            ScheduleSaveClientSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"B>A failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task SwapVfos()
    {
        if (VfoRowBlocked())
            return;
        if (_frequencyHz <= 0)
        {
            StatusText = "Set VFO A first.";
            return;
        }
        if (_vfoBFrequencyHz <= 0)
        {
            StatusText = "Set VFO B first.";
            return;
        }

        long oldHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string oldKey = FilterBandKey(oldHz);

        long aHz = _frequencyHz;
        string aMode = ModeText ?? "";
        string bMode = VfoBModeText ?? "";
        _frequencyHz = _vfoBFrequencyHz;
        UpdateFrequencyUi(_frequencyHz);
        _vfoBFrequencyHz = aHz;
        VfoBDisplayMhz = FormatMhz(aHz);

        string newKey = FilterBandKey(UseVfoA ? _frequencyHz : _vfoBFrequencyHz);
        bool bandChanged = oldKey != newKey && IsConnected && !IsCalibrationOrIqSessionActive();
        if (bandChanged)
        {
            _lastUsedSaveTimer?.Stop();
            SaveLastUsedBand(oldKey, oldHz);
        }

        ModeText = bMode;
        VfoBModeText = aMode;
        NotifyModeFlags();
        if (bandChanged)
            LoadFiltersForActiveBand();
        try
        {
            await PushActiveVfoToRadioAsync(force: false).ConfigureAwait(true);
            if (SplitOn && _radio != null)
            {
                await _radio.SetSplitRxFreqAsync(_frequencyHz).ConfigureAwait(true);
                await _radio.SetSplitTxFreqAsync(_vfoBFrequencyHz).ConfigureAwait(true);
            }
            AppendLog($"A<>B A={FormatMhz(_frequencyHz)} {ModeText} B={FormatMhz(_vfoBFrequencyHz)} {VfoBModeText}");
            ScheduleSaveClientSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"A<>B failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task ToggleSplit()
    {
        if (VfoRowBlocked())
            return;
        if (_radio == null)
            return;

        try
        {
            if (SplitOn)
            {
                await _radio.SetSplitAsync(false).ConfigureAwait(true);
                SplitOn = false;
                AppendLog("Split off");
                StatusText = "Split off";
                return;
            }

            if (_frequencyHz <= 0)
            {
                StatusText = "Set VFO A first.";
                return;
            }
            if (_vfoBFrequencyHz <= 0)
            {
                StatusText = "Set VFO B first.";
                return;
            }

            if (!UseVfoA)
                await SelectVfoAsync(true).ConfigureAwait(true);

            await _radio.SetSplitRxFreqAsync(_frequencyHz).ConfigureAwait(true);
            await _radio.SetSplitTxFreqAsync(_vfoBFrequencyHz).ConfigureAwait(true);
            await _radio.SetSplitAsync(true).ConfigureAwait(true);
            SplitOn = true;
            AppendLog($"Split on — RX A={FormatMhz(_frequencyHz)} TX B={FormatMhz(_vfoBFrequencyHz)}");
            StatusText = "Split on";
        }
        catch (Exception ex)
        {
            StatusText = $"Split failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    /// <summary>Server keeps G_Split across sessions. Turn a user split off before the link drops.</summary>
    private async Task ClearUserSplitOnDisconnectAsync()
    {
        if (!SplitOn)
            return;
        if (_radio != null && IsConnected)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
                await _radio.SetSplitAsync(false).WaitAsync(cts.Token).ConfigureAwait(true);
                AppendLog("Split off");
            }
            catch (Exception ex)
            {
                AppendLog($"Split off (disconnect) failed: {ex.Message}");
            }
        }
        SplitOn = false;
    }

    /// <summary>A cal/IQ session must transmit on its own frequency. Drop a user split first.</summary>
    private async Task EndUserSplitForSessionAsync(string session)
    {
        if (!SplitOn)
            return;
        if (_radio != null && IsConnected)
        {
            try
            {
                await _radio.SetSplitAsync(false).ConfigureAwait(true);
                AppendLog($"Split off ({session})");
            }
            catch (Exception ex)
            {
                AppendLog($"Split off ({session}) failed: {ex.Message}");
            }
        }
        SplitOn = false;
    }

    [RelayCommand]
    private Task SelectVfoA() => SelectVfoAsync(useVfoA: true);

    [RelayCommand]
    private Task SelectVfoB() => SelectVfoAsync(useVfoA: false);

    /// <summary>Activate VFO A or B: CMD_SET_VFO then push that VFO's freq/mode.</summary>
    public async Task SelectVfoAsync(bool useVfoA)
    {
        if (UseVfoA == useVfoA)
            return;

        bool clearedSplit = false;
        if (!useVfoA && SplitOn)
        {
            if (_radio != null && IsConnected)
            {
                try { await _radio.SetSplitAsync(false).ConfigureAwait(true); }
                catch (Exception ex) { AppendLog($"Split off error: {ex.Message}"); }
            }
            SplitOn = false;
            clearedSplit = true;
            AppendLog("Split off");
        }

        // Remember last-used for the VFO we're leaving (not during cal/IQ)
        if (!IsCalibrationOrIqSessionActive())
            SaveLastUsedForCurrentBand();

        UseVfoA = useVfoA;
        OnPropertyChanged(nameof(UseVfoB));
        CoerceHighCutForMode("SelectVfo");
        AppendLog($"Select VFO {(useVfoA ? "A" : "B")}");
        await PushActiveVfoToRadioAsync(force: false).ConfigureAwait(true);
        if (!IsCalibrationOrIqSessionActive())
        {
            _lastUsedSaveTimer?.Stop();
            LoadFiltersForActiveBand();
        }
        ScheduleSaveClientSettings();
        if (clearedSplit)
            StatusText = "Split off — VFO B selected";
    }

    /// <summary>CMD_SET_VFO + freq + mode for the UI-selected VFO.</summary>
    private async Task PushActiveVfoToRadioAsync(bool force)
    {
        long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string mode = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");

        if (hz > 0)
            BandText = BandNameForFrequency(hz);
        CoerceHighCutForMode("PushVfo");
        RefreshSpectrumFilterOverlay();
        SyncRfPowerFromMode(force: true);
        if (UseVfoA)
            NotifyModeFlags();

        if (!CanOperate() || _radio == null)
            return;

        try
        {
            byte vfo = UseVfoA ? Opcodes.VFO_A : Opcodes.VFO_B;
            await _radio.SetActiveVfoAsync(vfo).ConfigureAwait(true);
            await Task.Delay(10).ConfigureAwait(true);
            // Idle Connect: freq 0 / empty mode — wait for radio reports (do not send USB).
            if (hz > 0)
                await _radio.SetFrequencyAsync(hz).ConfigureAwait(true);
            if (!string.IsNullOrWhiteSpace(mode))
                await _radio.SetModeAsync(NoFm(mode, hz)).ConfigureAwait(true);
            StatusText = $"VFO {(UseVfoA ? "A" : "B")} active";
            string modeLabel = string.IsNullOrWhiteSpace(mode) ? "(mode pending)" : mode;
            AppendLog($"VFO {(UseVfoA ? "A" : "B")} → {FormatMhz(hz)} {modeLabel}{(force ? " (connect)" : "")}");
        }
        catch (Exception ex)
        {
            AppendLog($"Push VFO error: {ex.Message}");
        }
    }

    partial void OnUseVfoAChanged(bool value) => OnPropertyChanged(nameof(UseVfoB));

    [RelayCommand(CanExecute = nameof(CanOperate))]
    private async Task SetModeAsync(string? mode)
    {
        if (_radio == null || string.IsNullOrWhiteSpace(mode)) return;
        string m = mode.Trim();
        string wanted = m;
        m = NoFm(m, UseVfoA ? _frequencyHz : _vfoBFrequencyHz);
        if (m != wanted)
            AppendLog($"Mode {wanted} is not available in this release; using {m}");
        string prevMode = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        bool wasFm = string.Equals(prevMode, "FM", StringComparison.OrdinalIgnoreCase);
        bool nowFm = string.Equals(m, "FM", StringComparison.OrdinalIgnoreCase);

        // If TUN is latched, exit tune without restoring old mode — apply the user's choice.
        if (TuneMode && !string.Equals(m, "TUNE", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await _radio.SetAutoTuneAsync(false).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                AppendLog($"TUN release error: {ex.Message}");
            }

            _suppressTransmitCommands = true;
            TuneMode = false;
            _suppressTransmitCommands = false;
            _modeBeforeTune = m;
        }

        try
        {
            if (nowFm && !wasFm && !_fmOffsetSnapshotValid)
            {
                _fmSavedVfoBHz = _vfoBFrequencyHz;
                _fmSavedVfoBMode = VfoBModeText ?? "USB";
                _fmOffsetSnapshotValid = true;
            }

            await _radio.SetModeAsync(m).ConfigureAwait(true);
            if (UseVfoA)
            {
                ModeText = m;
                NotifyModeFlags();
            }
            else
            {
                VfoBModeText = m;
            }

            CoerceHighCutForMode("SetMode");
            ApplyDigUAudioPolicy(prevMode, m);

            if (nowFm)
            {
                await SendFmPowerAsync(Math.Clamp(FmPowerPercent, 0, 100)).ConfigureAwait(true);
                SplitOn = false;
                await ApplyFmOffsetPolicyAsync().ConfigureAwait(true);
            }
            else if (wasFm)
                await ClearFmSplitAsync().ConfigureAwait(true);

            RefreshSpectrumFilterOverlay();
            SyncRfPowerFromMode();
            long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
            if (IsConnected && hz > 0)
                BandLastUsedStore.RememberLastPersonalityFreq(hz, m);
            if (!IsCalibrationOrIqSessionActive())
                SaveLastUsedForCurrentBand();
            StatusText = $"Mode {m} (VFO {(UseVfoA ? "A" : "B")})";
            AppendLog($"Sent mode {m} VFO{(UseVfoA ? "A" : "B")}");
            ScheduleSaveClientSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"Mode failed: {ex.Message}";
            AppendLog($"ERROR: {ex.Message}");
        }
    }

    /// <summary>
    /// FM offset policy: Simplex → split off. Else VFO-B = A−100 kHz and split RX=A / TX=B.
    /// </summary>
    private async Task ApplyFmOffsetPolicyAsync()
    {
        try
        {
            if (FmSimplex)
            {
                if (_radio != null && IsConnected)
                {
                    await _radio.SetSplitAsync(false).ConfigureAwait(true);
                    AppendLog("FM Simplex — split off (TX=RX on VFO-A)");
                }
                return;
            }

            // Policy uses VFO-A as RX even if B was active — switch listen to A.
            if (!UseVfoA)
            {
                UseVfoA = true;
                if (_radio != null && IsConnected)
                    await PushActiveVfoToRadioAsync(force: true).ConfigureAwait(true);
            }

            long rx = _frequencyHz;
            UpdateLocalFmVfoBFromA(rx);
            long tx = _vfoBFrequencyHz;

            if (_radio == null || !IsConnected)
                return;

            await _radio.SetSplitRxFreqAsync(rx).ConfigureAwait(true);
            await _radio.SetSplitTxFreqAsync(tx).ConfigureAwait(true);
            await _radio.SetSplitAsync(true).ConfigureAwait(true);
            AppendLog($"FM offset — RX A={FormatMhz(rx)}  TX B={FormatMhz(tx)} (−100 kHz split)");
        }
        catch (Exception ex)
        {
            AppendLog($"FM offset error: {ex.Message}");
        }
    }

    private async Task ClearFmSplitAsync()
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetSplitAsync(false).ConfigureAwait(true);
            SplitOn = false;
            if (_fmOffsetSnapshotValid)
            {
                _vfoBFrequencyHz = _fmSavedVfoBHz;
                VfoBDisplayMhz = FormatMhz(_fmSavedVfoBHz);
                VfoBModeText = _fmSavedVfoBMode;
                _fmOffsetSnapshotValid = false;
            }
            AppendLog("FM left — split off");
        }
        catch (Exception ex)
        {
            AppendLog($"FM split clear error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SelectBandAsync(string? bandKey)
    {
        if (string.IsNullOrWhiteSpace(bandKey)) return;
        if (!TryBandDefaultHz(bandKey, out long defaultHz, out string label)) return;

        // Respect radio-model gating (disabled buttons should not fire)
        string k = bandKey.Trim().ToLowerInvariant();
        if ((k is "2200" or "630") && !LfBandsEnabled) return;
        if (k is not ("2200" or "630") && !HfBandsEnabled) return;

        // Remember where we were on the band we're leaving (e.g. 14.074 on 20m) — not during cal/IQ
        if (!IsCalibrationOrIqSessionActive())
            SaveLastUsedForCurrentBand();

        bool forVfoB = !UseVfoA;
        var (lastFreq, lastMode, lastLow, lastHigh, lastCw) =
            BandLastUsedStore.Load(label, forVfoB);
        long hz = defaultHz;
        if (lastFreq is >= 10_000 and <= 60_000_000)
        {
            string recallBand = BandNameForFrequency(lastFreq);
            // Accept if still maps to this band (or unknown edge — keep last freq)
            if (string.Equals(NormalizeBandLabel(recallBand), NormalizeBandLabel(label), StringComparison.OrdinalIgnoreCase)
                || recallBand is "?" or "—")
                hz = lastFreq;
        }

        string mode = !string.IsNullOrWhiteSpace(lastMode)
            ? lastMode
            : DefaultModeForFrequency(hz);

        _onGenBand = false;
        _suppressLastUsedSave = true;
        try
        {
            await ApplyFrequencyAsync(hz, $"band {label}").ConfigureAwait(true);
            if (CanOperate())
                await SetModeAsync(mode).ConfigureAwait(true);
            else
            {
                ModeText = mode;
                NotifyModeFlags();
            }

            if (lastLow >= 0 || lastHigh >= 0 || lastCw >= 0)
            {
                int lo = lastLow >= 0 ? lastLow : _lowCutIndex;
                int hi = lastHigh >= 0 ? lastHigh : _highCutIndex;
                int cw = lastCw >= 0 ? lastCw : _cwFilterIndex;
                ApplyFilterIndices(lo, hi, cw, send: CanOperate());
            }

            BandText = label;
        }
        finally
        {
            _suppressLastUsedSave = false;
        }

        SaveLastUsedForCurrentBand();
        ScheduleSaveClientSettings();
    }

    /// <summary>Ham-band name, or GEN for any other frequency the last-used store accepts.</summary>
    private static string FilterBandKey(long hz)
    {
        string name = BandNameForFrequency(hz);
        if (name != "—")
            return name;
        if (hz is >= 10_000 and <= 60_000_000)
            return "GEN";
        return "";
    }

    /// <summary>Put the active VFO's saved filters for its current band on screen. Leave the screen alone when that slot is empty.</summary>
    private void LoadFiltersForActiveBand()
    {
        long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string key = FilterBandKey(hz);
        if (string.IsNullOrEmpty(key))
            return;
        var (_, _, lo, hi, cw) = BandLastUsedStore.Load(key, forVfoB: !UseVfoA);
        if (lo >= 0 || hi >= 0 || cw >= 0)
        {
            ApplyFilterIndices(
                lo >= 0 ? lo : _lowCutIndex,
                hi >= 0 ? hi : _highCutIndex,
                cw >= 0 ? cw : _cwFilterIndex,
                send: CanOperate());
        }
    }

    /// <summary>Write the filters on screen into one band slot for the active VFO. Skips an empty mode.</summary>
    private void SaveLastUsedBand(string band, long hz)
    {
        if (string.IsNullOrEmpty(band))
            return;
        string mode = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        if (string.IsNullOrWhiteSpace(mode))
            return;
        BandLastUsedStore.Save(band, hz, mode, _lowCutIndex, _highCutIndex, _cwFilterIndex, forVfoB: !UseVfoA);
        AppendLog($"SaveLastUsed: {(UseVfoA ? "VFOA" : "VFOB")} band={band} f={hz} mode={mode}");
    }

    /// <summary>Persist last-used freq/mode/filters for the active VFO's current band.</summary>
    private void SaveLastUsedForCurrentBand()
    {
        if (_suppressLastUsedSave) return;
        if (IsCalibrationOrIqSessionActive()) return;
        // Idle ctor/UI must not write 40m@7.100/USB over DIG-U last-used.
        if (!IsConnected) return;
        long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        if (hz <= 0) return;

        string band = FilterBandKey(hz);
        if (string.IsNullOrEmpty(band))
            return;

        string mode = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        if (string.IsNullOrWhiteSpace(mode))
            return;

        BandLastUsedStore.Save(band, hz, mode, _lowCutIndex, _highCutIndex, _cwFilterIndex, forVfoB: !UseVfoA);
        AppendLog($"SaveLastUsed: {(UseVfoA ? "VFOA" : "VFOB")} band={band} f={hz} mode={mode}");
    }

    private void ScheduleSaveLastUsed()
    {
        if (_suppressLastUsedSave || IsCalibrationOrIqSessionActive()) return;
        if (_lastUsedSaveTimer == null)
        {
            _lastUsedSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _lastUsedSaveTimer.Tick += (_, _) =>
            {
                _lastUsedSaveTimer.Stop();
                SaveLastUsedForCurrentBand();
            };
        }

        _lastUsedSaveTimer.Stop();
        _lastUsedSaveTimer.Start();
    }

    private static string CanonicalMode(string? mode)
    {
        string u = (mode ?? "").Trim().ToUpperInvariant().Replace('_', '-');
        return u switch
        {
            "" => "",
            "USB" or "U" or "2" => "USB",
            "LSB" or "L" or "1" => "LSB",
            "AM" or "A" or "0" => "AM",
            "CW" or "C" or "3" => "CW",
            "TUNE" or "T" or "4" => "TUNE",
            "DIG-U" or "DIGU" or "DIG" => "DIG-U",
            "FM" or "F" or "5" => "FM",
            _ => u
        };
    }

    /// <summary>FM is not available in this release. A request for FM becomes the normal mode for that frequency.</summary>
    private string NoFm(string? mode, long hz)
        => CanonicalMode(mode) == "FM" ? DefaultModeForFrequency(hz) : (mode ?? "");

    private static bool IsDigUMode(string? mode) => CanonicalMode(mode) == "DIG-U";
    private static bool IsUsbMode(string? mode) => CanonicalMode(mode) == "USB";
    private static bool IsModeUnset(string? mode) => string.IsNullOrWhiteSpace(mode);

    /// <summary>
    /// DIG-U overlay on USB RF. Per-band last-used MODE (if present) decides alone.
    /// LAST_HF/LF DIG-U is only used when band is unknown or that band's mode is empty.
    /// Already-DIG-U keeps the overlay on a USB echo.
    /// </summary>
    private bool ShouldKeepDigUOnUsbReport()
    {
        string current = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        if (IsDigUMode(current))
            return true;
        long freq = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string band = BandText ?? "";
        if (string.IsNullOrWhiteSpace(band) || band is "—" or "?" or "-")
            band = BandNameForFrequency(freq);
        bool bandKnown = !string.IsNullOrWhiteSpace(band) && band is not "—" and not "?" and not "-";
        if (bandKnown)
        {
            var (_, m, _, _, _) = BandLastUsedStore.Load(band, forVfoB: !UseVfoA);
            if (!string.IsNullOrWhiteSpace(m))
                return IsDigUMode(m);
        }
        if (freq <= 0)
            return false;
        string personality = BandLastUsedStore.IsLfPersonalityFreq(freq)
            ? BandLastUsedStore.LastLfMode
            : BandLastUsedStore.LastHfMode;
        return IsDigUMode(personality);
    }

    /// <summary>DIG-U: force Audio D. Leaving DIG-U restores prior P/D.</summary>
    private void ApplyDigUAudioPolicy(string oldMode, string newMode)
    {
        bool oldDig = IsDigUMode(oldMode);
        bool newDig = IsDigUMode(newMode);
        if (newDig && !oldDig)
        {
            _audioBeforeDigU = IsDigitalAudio;
            if (!IsDigitalAudio)
            {
                IsDigitalAudio = true;
                AppendLog("DIG-U: Audio → D (digital); CMP forced off if it was on");
            }
        }
        else if (oldDig && !newDig)
        {
            if (_audioBeforeDigU is bool prev && IsDigitalAudio != prev)
            {
                IsDigitalAudio = prev;
                AppendLog($"Left DIG-U: Audio restored to {(prev ? "D" : "P")}");
            }
            _audioBeforeDigU = null;
        }
    }

    /// <summary>Apply DIG-U overlay without sending USB to the radio or writing last-used.</summary>
    private void ApplyDigUOverlay(string reason)
    {
        string prev = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        if (!IsDigUMode(prev))
            ApplyDigUAudioPolicy(prev, "DIG-U");
        if (UseVfoA)
        {
            ModeText = "DIG-U";
            NotifyModeFlags();
        }
        else
            VfoBModeText = "DIG-U";
        RefreshSpectrumFilterOverlay();
        SyncRfPowerFromMode();
        AppendLog($"DIG-U overlay restore ({reason})");
    }

    /// <summary>
    /// After FrequencyReported (band gold synced). Restore DIG-U from per-band last-used
    /// (LAST_HF/LF only if band mode empty). Does not LoadLastUsed (no outgoing tune).
    /// </summary>
    private void TryRestoreDigUAfterFreqKnown()
    {
        string mode = UseVfoA ? (ModeText ?? "") : (VfoBModeText ?? "");
        if (!IsUsbMode(mode) && !IsModeUnset(mode))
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
        if (_deferUsbModeReport && IsModeUnset(mode))
        {
            _deferUsbModeReport = false;
            if (UseVfoA)
            {
                ModeText = "USB";
                NotifyModeFlags();
            }
            else
                VfoBModeText = "USB";
            RefreshSpectrumFilterOverlay();
            SyncRfPowerFromMode();
            AppendLog("ModeReported USB: applied after freq known");
        }
        else
            _deferUsbModeReport = false;
    }

    private static string NormalizeBandLabel(string? band)
    {
        string b = (band ?? "").Trim().ToLowerInvariant();
        if (b.EndsWith('m') && b.Length > 1) return b;
        return b;
    }

    // ----- Radio model + GEN -----

    partial void OnIsGeminusRadioModelChanged(bool value)
    {
        OnPropertyChanged(nameof(HfBandsEnabled));
        OnPropertyChanged(nameof(LfBandsEnabled));
        OnPropertyChanged(nameof(GenButtonTip));
    }

    /// <summary>
    /// Map 0xB2 major to Geminus/Proficio band gating. Unknown / "--" leaves INI last-used.
    /// </summary>
    private void ApplyRadioModelFromFirmware(string firmwareVersion)
    {
        if (!TryParseFirmwareMajor(firmwareVersion, out int major))
            return;
        if (!TryFirmwareMajorToGeminus(major, out bool geminus))
        {
            AppendLog($"Radio model: FW {firmwareVersion} major {major} unknown — keep last-used gating");
            return;
        }

        ApplyRadioModelSelection(geminus, fromFirmware: true);
        _fwRadioModelApplied = true;
        _ = RetuneIfIllegalForRadioPersonalityAsync(geminus);
        _ = SendStartupTuneOnceAsync();
    }

    /// <summary>
    /// Set model, S/W bank, GEN list, band gray. Persist RADIO_MODEL.
    /// Manual toggle stays until the next 0xB2 (FW wins on each report).
    /// </summary>
    private void ApplyRadioModelSelection(bool nowGeminus, bool fromFirmware)
    {
        if (IsGeminusRadioModel != nowGeminus)
            IsGeminusRadioModel = nowGeminus;
        else
        {
            OnPropertyChanged(nameof(HfBandsEnabled));
            OnPropertyChanged(nameof(LfBandsEnabled));
            OnPropertyChanged(nameof(GenButtonTip));
        }

        SpectrumDisplaySettings.Instance.SwitchRadioModel(nowGeminus);
        SyncGenButtonForRadioModel();
        ScheduleSaveClientSettings();
        string how = fromFirmware ? "from FW" : "manual";
        AppendLog(nowGeminus
            ? $"Radio model: Geminus ({how}) — LF waterfall bank; HF grayed; 2200/630 on"
            : $"Radio model: Proficio ({how}) — HF waterfall bank; LF grayed; GEN=WWV/CHU/RWM/USER");
    }

    /// <summary>
    /// If reported freq is illegal for this FW personality, show LAST_HF / LAST_LF (or ship default).
    /// Idle freq 0 is legal (cmd-027) — no retune until a real VFO report.
    /// Display only. The wire send is <see cref="SendStartupTuneOnceAsync"/>, once per connect.
    /// </summary>
    private async Task RetuneIfIllegalForRadioPersonalityAsync(bool geminus)
    {
        long freq = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        if (!StartupTune.IsIllegal(geminus, freq))
            return;

        long target = StartupTune.LegalFrequency(
            geminus,
            freq,
            BandLastUsedStore.LastLfFreq,
            BandLastUsedStore.LastHfFreq,
            BandLastUsedStore.DefaultLastLfFreq,
            BandLastUsedStore.DefaultLastHfFreq);
        string mode = geminus ? BandLastUsedStore.LastLfMode : BandLastUsedStore.LastHfMode;
        AppendLog(
            $"Connect safety: {freq} Hz illegal for {(geminus ? "Geminus" : "Proficio")} → {target}");
        await ApplyFrequencyAsync(target, "fw-personality").ConfigureAwait(true);
        if (string.IsNullOrWhiteSpace(mode))
            return;
        if (UseVfoA)
        {
            ModeText = NoFm(mode, target);
            NotifyModeFlags();
        }
        else
            VfoBModeText = NoFm(mode, target);
    }

    /// <summary>
    /// One 0xB6 + 0xB7 + last-used filters per connect, after IsConnected, the FW
    /// model, and a real VFO frequency are all known. Whichever arrives last runs
    /// this. Freq 0 does not send and does not consume the once-flag. A later
    /// freq or FW report on the same connect does not send again.
    /// </summary>
    private async Task SendStartupTuneOnceAsync()
    {
        if (_startupTuneSent || !IsConnected || !_fwRadioModelApplied || _radio == null)
            return;

        long active = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        if (active <= 0)
            return;

        await RetuneIfIllegalForRadioPersonalityAsync(IsGeminusRadioModel).ConfigureAwait(true);
        if (_startupTuneSent || _radio == null)
            return;

        active = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        string? currentMode = UseVfoA ? ModeText : VfoBModeText;
        var target = StartupTune.Resolve(new StartupTune.Request(
            Connected: true,
            ModelKnown: true,
            AlreadySent: false,
            Geminus: IsGeminusRadioModel,
            ActiveFreqHz: active,
            CurrentMode: currentMode,
            LastLfFreq: BandLastUsedStore.LastLfFreq,
            LastHfFreq: BandLastUsedStore.LastHfFreq,
            DefaultLastLfFreq: BandLastUsedStore.DefaultLastLfFreq,
            DefaultLastHfFreq: BandLastUsedStore.DefaultLastHfFreq,
            LastLfMode: BandLastUsedStore.LastLfMode,
            LastHfMode: BandLastUsedStore.LastHfMode));
        if (!target.Send || target.FrequencyHz <= 0)
            return;

        // Consume before the first await so a freq report during the send cannot start a second tune.
        _startupTuneSent = true;

        if ((UseVfoA ? _frequencyHz : _vfoBFrequencyHz) != target.FrequencyHz)
            await ApplyFrequencyAsync(target.FrequencyHz, "fw-personality").ConfigureAwait(true);
        if (_radio == null)
            return;

        string band = FilterBandKey(target.FrequencyHz);
        var (_, _, lastLow, lastHigh, lastCw) =
            BandLastUsedStore.Load(band, forVfoB: !UseVfoA);
        bool sendFilters = StartupTune.HasStoredFilters(lastLow, lastHigh, lastCw);
        var filters = StartupTune.FilterIndices(
            lastLow, lastHigh, lastCw, _lowCutIndex, _highCutIndex, _cwFilterIndex);

        try
        {
            await _radio.SetFrequencyAsync(target.FrequencyHz).ConfigureAwait(true);
            // The save inside SetModeAsync writes the screen filters to the per-band entry.
            // Put the stored filters on the screen first so that save writes the right values.
            if (sendFilters)
            {
                ApplyFilterIndices(
                    filters.Low, filters.High, filters.Cw,
                    send: false, modeForHi: target.Mode);
            }
            await SetModeAsync(target.Mode).ConfigureAwait(true);
            if (sendFilters)
            {
                ApplyFilterIndices(
                    filters.Low, filters.High, filters.Cw,
                    send: true, modeForHi: target.Mode, sendWhileBusy: true);
            }

            AppendLog(StartupTune.LogLine(target.FrequencyHz, target.Mode));
        }
        catch (Exception ex)
        {
            AppendLog($"Startup tune error: {ex.Message}");
        }
    }

    /// <summary>New connect and window close both start with the startup tune unsent.</summary>
    private void ResetStartupTuneFlags()
    {
        _startupTuneSent = false;
        _fwRadioModelApplied = false;
        _startupIllegalEpisodeSent = false;
    }

    /// <summary>
    /// After the startup tune, one SelectBandAsync per illegal episode.
    /// The band key is the legal target (LAST_LF / LAST_HF or the ship default), not the illegal report.
    /// </summary>
    private async Task MaybeSendIllegalBandCorrectionAsync(long reportedHz)
    {
        if (!_startupTuneSent || !_fwRadioModelApplied)
            return;

        long legal = StartupTune.LegalFrequency(
            IsGeminusRadioModel,
            reportedHz,
            BandLastUsedStore.LastLfFreq,
            BandLastUsedStore.LastHfFreq,
            BandLastUsedStore.DefaultLastLfFreq,
            BandLastUsedStore.DefaultLastHfFreq);
        var flags = new StartupTune.ConnectFlags(
            StartupTuneSent: true,
            ModelKnown: true,
            IllegalEpisodeSent: _startupIllegalEpisodeSent);
        var step = StartupTune.OnReportedFrequency(flags, IsGeminusRadioModel, reportedHz, legal);
        if (!step.SendBand || string.IsNullOrEmpty(step.BandKey))
        {
            _startupIllegalEpisodeSent = step.Next.IllegalEpisodeSent;
            return;
        }

        if (!StartupBandKeyAllowed(step.BandKey))
            return;

        _startupIllegalEpisodeSent = true;
        await SelectBandAsync(step.BandKey).ConfigureAwait(true);
    }

    private bool StartupBandKeyAllowed(string key)
    {
        string k = key.Trim().ToLowerInvariant();
        if (k is "2200" or "630")
            return LfBandsEnabled;
        return HfBandsEnabled;
    }

    [RelayCommand]
    private Task SelectGen() => ApplyGenAsync(rotate: _onGenBand);

    /// <summary>
    /// GEN band: first press uses current slot; while on GEN, each press rotates presets.
    /// </summary>
    private async Task ApplyGenAsync(bool rotate)
    {
        var opts = IsGeminusRadioModel ? GenOptionsGeminus : GenOptionsProficio;
        int idx = IsGeminusRadioModel ? _genIndexGeminus : _genIndexProficio;
        idx = Math.Clamp(idx, 0, opts.Length - 1);

        if (rotate)
            idx = (idx + 1) % opts.Length;

        if (IsGeminusRadioModel)
            _genIndexGeminus = idx;
        else
            _genIndexProficio = idx;

        var opt = opts[idx];
        GenButtonText = opt.Label;
        _onGenBand = true;

        if (!CanOperate())
        {
            _frequencyHz = opt.Freq;
            UpdateFrequencyUi(opt.Freq);
            BandText = "gen";
            ModeText = DefaultModeForFrequency(opt.Freq);
            NotifyModeFlags();
            AppendLog($"GEN {opt.Label} @ {opt.Freq} (not connected)");
            ScheduleSaveClientSettings();
            return;
        }

        await ApplyFrequencyAsync(opt.Freq, $"gen {opt.Label}").ConfigureAwait(true);
        await SetModeAsync(DefaultModeForFrequency(opt.Freq)).ConfigureAwait(true);
        BandText = "gen";
        string model = IsGeminusRadioModel ? "Geminus" : "Proficio";
        AppendLog(rotate
            ? $"GEN ({model}) rotated → {opt.Label} @ {opt.Freq}"
            : $"GEN ({model}) → {opt.Label} @ {opt.Freq}");
        ScheduleSaveClientSettings();
    }

    private void SyncGenButtonForRadioModel()
    {
        var opts = IsGeminusRadioModel ? GenOptionsGeminus : GenOptionsProficio;
        int idx = IsGeminusRadioModel ? _genIndexGeminus : _genIndexProficio;
        idx = Math.Clamp(idx, 0, opts.Length - 1);
        if (IsGeminusRadioModel)
            _genIndexGeminus = idx;
        else
            _genIndexProficio = idx;
        GenButtonText = opts[idx].Label;
    }

    internal int PanResolutionIndex => _panResolutionIndex;

    /// <summary>WPF cmd-075 port: S/W SMOOTHING (time constant = value x 25 ms; 0 = light 2-frame average).</summary>
    internal int SpectrumSmoothing => _spectrumSmoothing;

    internal void SetSpectrumSmoothingFromUi(int value)
    {
        int v = Math.Clamp(value, 0, 100);
        if (_spectrumSmoothing == v) return;
        _spectrumSmoothing = v;
        ScheduleSaveClientSettings();
        ApplySpectrumSmoothing("S/W");
    }

    /// <summary>WPF cmd-075 port: send the S/W SMOOTHING value (0xDA) to the host.</summary>
    internal void ApplySpectrumSmoothing(string reason = "settings")
    {
        if (!CanOperate() || _radio == null) return;
        _ = ApplySpectrumSmoothingAsync(_spectrumSmoothing, reason);
    }

    private async Task ApplySpectrumSmoothingAsync(int v, string reason)
    {
        if (_radio == null) return;
        try
        {
            await _radio.SetPanadapterSmoothingAsync(v).ConfigureAwait(true);
            AppendLog($"Spectrum smoothing {v} ({reason})");
        }
        catch (Exception ex) { AppendLog($"Spectrum smoothing error: {ex.Message}"); }
    }

    /// <summary>S/W ListBox changed the sticky index — persist and apply UDP.</summary>
    internal void SetPanResolutionIndexFromUi(int index)
    {
        if (index < 0 || index > 2) return;
        if (_panResolutionIndex == index) return;
        _panResolutionIndex = index;
        ScheduleSaveClientSettings();
        ApplyPanResolution("S/W");
    }

    internal void ApplyPanResolution(string reason = "settings")
    {
        _ = ApplyPanResolutionAsync(reason);
    }

    private async Task ApplyPanResolutionAsync(string reason)
    {
        int idx = ClientSettingsStore.ClampPanResolutionIndex(_panResolutionIndex);
        int bins = ClientSettingsStore.PanResolutionBins(idx);
        string label = ClientSettingsStore.PanResolutionLabel(idx);
        try
        {
            if (_radio != null)
                await _radio.SetPanResolutionAsync(bins).ConfigureAwait(true);
            PostToUi(ClearAllWaterfallHistories);
            AppendLog($"Pan resolution ({reason}): {label} → {bins} bins");
        }
        catch (Exception ex)
        {
            AppendLog($"Pan resolution apply warning: {ex.Message}");
        }
    }

    /// <summary>
    /// 1.6.87: as WPF OnServerKeepAliveLost. Yes = keep running and wait for the server again;
    /// No = close MSCC (main window close, so the Remote window closes and settings are saved).
    /// Closing the box with its X counts as Yes.
    /// </summary>
    private async Task AskAfterKeepAliveLostAsync()
    {
        AppendLog("Server keep-alive LOST - showing warning");
        var result = await MsccDialog.YesNoAsync(
            "No \"I'm Alive\" (keep-alive) messages have been received from the server for several seconds.\n\n" +
            "The server may have stopped, crashed, or the network link may be down.\n\n" +
            "Yes = Continue running (wait for the server again)\n" +
            "No  = Close MSCC",
            "MSCC - Server Not Responding").ConfigureAwait(true);

        if (result != MsccDialog.Result.No)
        {
            AppendLog("Keep-alive warning: user chose Continue");
            try { _radio?.ResetKeepAliveWatch(); } catch { /* ignore */ }
            return;
        }

        AppendLog("Keep-alive warning: user chose Close - closing MSCC");
        try
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desk)
            {
                if (desk.MainWindow != null)
                    desk.MainWindow.Close();
                else
                    desk.Shutdown();
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Close after keep-alive loss error: {ex.Message}");
        }
    }

    private static void ClearAllWaterfallHistories()
    {
        try
        {
            Window? w = null;
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desk)
                w = desk.MainWindow;
            if (w == null) return;
            ClearWaterfallsWalk(w);
        }
        catch { /* ignore */ }
    }

    private static void ClearWaterfallsWalk(Visual vis)
    {
        if (vis is SpectrumDisplayControl spec)
            spec.ClearWaterfall();
        foreach (var child in vis.GetVisualChildren())
            ClearWaterfallsWalk(child);
    }

    // ----- Sticky client settings -----

    private void LoadClientSettings()
    {
        _suppressSettingsSave = true;
        try
        {
            var s = ClientSettingsStore.Load();
            Host = string.IsNullOrWhiteSpace(s.Host) ? Host : s.Host;
            ReplaceRecentHosts(ClientSettingsStore.NormalizeHostRecent(Host, s.HostRecent));
            RemotePortText = string.IsNullOrWhiteSpace(s.RemotePortText) ? RemotePortText : s.RemotePortText;
            LocalPortText = string.IsNullOrWhiteSpace(s.LocalPortText) ? LocalPortText : s.LocalPortText;
            LaunchServers = s.LaunchServers;
            AutoStart = s.AutoStart;
            IsGeminusRadioModel = s.IsGeminusRadioModel;
            _genIndexProficio = Math.Clamp(s.GenIndexProficio, 0, GenOptionsProficio.Length - 1);
            _genIndexGeminus = Math.Clamp(s.GenIndexGeminus, 0, GenOptionsGeminus.Length - 1);
            SyncGenButtonForRadioModel();

            // Idle until Connect: do not paint last freq/mode/band (WPF cmd-024).
            // Reports + DIG-U overlay restore after FrequencyReported.

            if (s.LastVfoBFrequencyHz > 0)
            {
                _vfoBFrequencyHz = s.LastVfoBFrequencyHz;
                VfoBDisplayMhz = FormatMhz(_vfoBFrequencyHz);
                if (!string.IsNullOrWhiteSpace(s.LastVfoBMode))
                    VfoBModeText = NoFm(s.LastVfoBMode.Trim(), _vfoBFrequencyHz);
                _lastSavedVfoBHz = _vfoBFrequencyHz;
                _lastSavedVfoBMode = VfoBModeText ?? "";
                AppendLog($"VFO B restored: f={_vfoBFrequencyHz} mode={VfoBModeText}");
            }
            UseVfoA = true;
            OnPropertyChanged(nameof(UseVfoB));
            AppendLog("VFO A active at startup (VFO B kept for when you click it)");

            // Operate UI state (pushed to radio on Connect)
            _stepIndex = Math.Clamp(s.StepIndex, 0, StepChoicesHz.Length - 1);
            StepLabel = FormatStep(StepChoicesHz[_stepIndex]);
            ApplyFilterIndices(s.LowCutIndex, s.HighCutIndex, s.CwFilterIndex, send: false);

            _suppressAudioSend = true;
            PVolume = Math.Clamp(s.PVolume, 0, 100);
            PMicGain = Math.Clamp(s.PMicGain, 0, 100);
            DVolume = Math.Clamp(s.DVolume, 0, 100);
            DMicGain = Math.Clamp(s.DMicGain, 0, 100);
            IsDigitalAudio = s.IsDigitalAudio;
            RemoteAudio = s.RemoteAudio;
            RemoteDigitalAudio = s.RemoteDigitalAudio;
            RemoteMonitorAtRadio = s.RemoteMonitorAtRadio;
            RemotePlayVolume = Math.Clamp(s.RemotePlayVolume, 0, 100);
            RemoteMicVolume = Math.Clamp(s.RemoteMicVolume, 0, 100);
            RemoteDigitalMicVolume = Math.Clamp(s.RemoteDigitalMicVolume, 0, 100);
            RemotePlayMute = s.RemotePlayMute;
            RemoteEqEnabled = s.RemoteEqEnabled;
            RemoteEqLowDb = s.RemoteEqLowDb;
            RemoteEqMidDb = s.RemoteEqMidDb;
            RemoteEqHighDb = s.RemoteEqHighDb;
            RemotePlayDeviceIndex = s.RemotePlayDeviceIndex;
            RemoteMicDeviceIndex = s.RemoteMicDeviceIndex;
            RemotePlayDeviceName = s.RemotePlayDeviceName ?? "";
            RemoteMicDeviceName = s.RemoteMicDeviceName ?? "";
            RemoteDigiPlayDeviceName = s.RemoteDigiPlayDeviceName ?? "";
            RemoteDigiMicDeviceName = s.RemoteDigiMicDeviceName ?? "";
            FmSimplex = s.FmSimplex;
            _suppressAudioSend = false;
            OnPropertyChanged(nameof(IsRemoteAudioAllowed));
            OnPropertyChanged(nameof(RemoteAudioCheckboxEnabled));

            _suppressRitSend = true;
            RitOffset = s.RitOffset;
            RitOn = s.RitOn;
            _suppressRitSend = false;

            _suppressCwSend = true;
            CwKeyerMode = Math.Clamp(s.CwKeyerMode, 0, Math.Max(0, CwKeyerModeOptions.Count - 1));
            CwSpacing = Math.Clamp(s.CwSpacing, 0, Math.Max(0, CwSpacingOptions.Count - 1));
            // Farnsworth sticky — applied before other CW fields that may send
            CwMemTextWpm = ClientSettingsStore.ClampCwMemTextWpm(s.CwMemTextWpm);
            CwPaddle = Math.Clamp(s.CwPaddle, 0, Math.Max(0, CwPaddleOptions.Count - 1));
            CwWeightIndex = Math.Clamp(s.CwWeightIndex, 0, CwWeightValues.Length - 1);
            CwPitchIndex = Math.Clamp(s.CwPitchIndex, 0, Math.Max(0, CwPitchOptions.Count - 1));
            CwPitchLabel = CwPitchOptions[CwPitchIndex];
            CwHold = Math.Clamp(s.CwHold, 1, 500);
            CwQsk = s.CwQsk;
            CwPhones = s.CwPhones;
            CwSpeed = Math.Clamp(s.CwSpeed, 5, 60);
            KeyerMem0 = s.KeyerMem0 ?? "";
            KeyerMem1 = s.KeyerMem1 ?? "";
            KeyerMem2 = s.KeyerMem2 ?? "";
            KeyerMem3 = s.KeyerMem3 ?? "";
            ExternalElectronicKeyer = s.ExternalElectronicKeyer;
            _suppressCwSend = false;
            OnPropertyChanged(nameof(PicKeyerControlsEnabled));
            OnPropertyChanged(nameof(KeyerMemPanelEnabled));

            _suppressPowerSend = true;
            TunePowerPercent = Math.Clamp(s.TunePowerPercent, 0, 100);
            CwPowerPercent = Math.Clamp(s.CwPowerPercent, 0, 100);
            SsbPowerPercent = Math.Clamp(s.SsbPowerPercent, 0, 100);
            AmCarrierPercent = Math.Clamp(s.AmCarrierPercent, 0, 100);
            FmPowerPercent = Math.Clamp(s.FmPowerPercent, 0, 100);
            _suppressPowerSend = false;
            SyncRfPowerFromMode();

            _suppressCompressionCommand = true;
            Compression = Math.Clamp(s.Compression, 0, 24);
            CompressionOn = s.CompressionOn && !s.IsDigitalAudio;
            _sessionCompressionOn = s.CompressionOn;
            _suppressCompressionCommand = false;

            _suppressAgcCommand = true;
            AgcLevel = Math.Clamp(s.AgcLevel, 0, 2);
            AgcFastRelease = Math.Clamp(s.AgcFastRelease, 0, 2000);
            _suppressAgcCommand = false;

            _suppressNbCommand = true;
            NbOn = s.NbOn;
            NbPulse = Math.Clamp(s.NbPulse, 50, 510);
            NbThreshold = Math.Clamp(s.NbThreshold, 1, 1000);
            _suppressNbCommand = false;

            _suppressNrCommand = true;
            NrOn = s.NrOn;
            NrLevel = Math.Clamp(s.NrLevel, 0, 100);
            _suppressNrCommand = false;

            _suppressAnCommand = true;
            AnOn = s.AnOn;
            _suppressAnCommand = false;

            _suppressMonitorCommand = true;
            MonitorOn = s.MonitorOn;
            _suppressMonitorCommand = false;

            _suppressAmpCommand = true;
            AmpOn = s.AmpOn;
            _suppressAmpCommand = false;

            _suppressAlcCommand = true;
            AlcOn = s.AlcOn;
            _suppressAlcCommand = false;

            SmeterHold = s.SmeterHold;
            SmeterPeak = s.SmeterPeak;
            SmeterShowDbm = s.SmeterDbm;
            AlcHold = s.AlcHold;
            AlcPeak = s.AlcPeak;
            _panResolutionIndex = ClientSettingsStore.ClampPanResolutionIndex(s.PanResolutionIndex);
            _spectrumSmoothing = Math.Clamp(s.SpectrumSmoothing, 0, 100);

            long activeHz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
            BandText = BandNameForFrequency(activeHz);

            // Dual HF/LF S/W banks + global zoom / dB CAL
            SpectrumDisplaySettings.Instance.LoadBanks(
                s.HfBank,
                s.LfBank,
                s.IsGeminusRadioModel,
                s.DbCalRelative,
                s.SpectrumZoom);
            SpectrumZoom = SpectrumDisplaySettings.Instance.ZoomFactor;
            // WPF port: S/W extras + per-band levels
            SpectrumDisplaySettings.Instance.LoadExtras(s.ViewDbLabels, s.PeakMarker, s.AutoSnap,
                s.AutoSnapStepHz, s.WaterfallTimeMarker,
                s.BandLevels.ToDictionary(kv => kv.Key, kv => new SwBandLevels
                {
                    Baseline = kv.Value.Baseline,
                    WaterfallHighDb = kv.Value.WaterfallHighDb,
                    WaterfallLowDb = kv.Value.WaterfallLowDb,
                    WaterfallGain = kv.Value.WaterfallGain,
                    WaterfallZero = kv.Value.WaterfallZero,
                }, StringComparer.OrdinalIgnoreCase),
                s.SpectrumSplitPercent);
            SpectrumDisplaySettings.Instance.ApplyBand(BandText);
            TimeDisplayOn = s.TimeDisplayOn;
            _windowX = s.WindowX; _windowY = s.WindowY;
            _windowWidth = s.WindowWidth; _windowHeight = s.WindowHeight;
            _windowMaximized = s.WindowMaximized;

            AppearanceSettings.Instance.LoadFrom(
                s.SpectrumBackground,
                s.SpectrumBackgroundRgb,
                s.SpectrumFill,
                s.SpectrumLine,
                s.UiBackground,
                s.UiBackgroundRgb,
                s.UiButton,
                s.UiButtonRgb,
                s.UiPanel,
                s.UiAccent,
                s.UiAccentRgb);
            SyncAppearanceUiFromSettings();
            BacklightPercent = Math.Clamp(s.BacklightPercent, 20, 100);
            // Custom files first, so a saved custom name resolves. The ini backlight wins at startup.
            SkinManager.LoadCustom();
            string skinName = SkinManager.CanonicalName(s.Skin);
            ReloadCustomSkinChoices(skinName);
            SelectedSkinName = skinName;
            SkinManager.Apply(skinName);
            SetFreqCalStatusColor("idle");

            FavoriteBandFilter = NormalizeFavoriteBand(BandText, activeHz);
            AppendLog(
                $"Loaded settings (model={(IsGeminusRadioModel ? "Geminus" : "Proficio")}, " +
                $"VFO={(UseVfoA ? "A" : "B")}, S/W bank={(IsGeminusRadioModel ? "LF" : "HF")})");
        }
        finally
        {
            _suppressSettingsSave = false;
        }
    }

    private void ScheduleSaveClientSettings()
    {
        if (_suppressSettingsSave) return;
        if (_settingsSaveTimer == null)
        {
            _settingsSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _settingsSaveTimer.Tick += (_, _) =>
            {
                _settingsSaveTimer.Stop();
                SaveClientSettingsNow();
            };
        }

        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }

    private void SaveClientSettingsNow()
    {
        if (_suppressSettingsSave) return;
        var sw = SpectrumDisplaySettings.Instance;
        var app = AppearanceSettings.Instance;
        sw.CaptureLiveToActiveBank();
        // Snapshot on UI thread, write INI off UI thread
        var s = new ClientSettings
        {
            Host = Host ?? "127.0.0.1",
            HostRecent = RecentHosts.ToList(),
            RemotePortText = RemotePortText ?? "8888",
            LocalPortText = LocalPortText ?? "8889",
            LaunchServers = LaunchServers,
            AutoStart = AutoStart,
            IsGeminusRadioModel = IsGeminusRadioModel,
            LastFrequencyHz = _frequencyHz,
            LastMode = (_freqCalHoldingCw && _freqCalSavedVfoA)
                ? _freqCalModeSaved
                : (ModeText ?? ""),
            LastVfoBFrequencyHz = VfoBHzToPersist(),
            LastVfoBMode = VfoBModeToPersist(),
            UseVfoA = true,
            StepIndex = _stepIndex,
            LowCutIndex = _lowCutIndex,
            HighCutIndex = _highCutIndex,
            CwFilterIndex = _freqCalHoldingCw ? _freqCalFilterSaved : _cwFilterIndex,
            PVolume = PVolume,
            PMicGain = PMicGain,
            DVolume = DVolume,
            DMicGain = DMicGain,
            IsDigitalAudio = IsDigitalAudio,
            RemoteAudio = RemoteAudio,
            RemoteDigitalAudio = RemoteDigitalAudio,
            RemoteMonitorAtRadio = RemoteMonitorAtRadio,
            RemotePlayVolume = RemotePlayVolume,
            RemoteMicVolume = RemoteMicVolume,
            RemoteDigitalMicVolume = RemoteDigitalMicVolume,
            RemotePlayMute = RemotePlayMute,
            RemoteEqEnabled = RemoteEqEnabled,
            RemoteEqLowDb = RemoteEqLowDb,
            RemoteEqMidDb = RemoteEqMidDb,
            RemoteEqHighDb = RemoteEqHighDb,
            RemotePlayDeviceIndex = RemotePlayDeviceIndex,
            RemoteMicDeviceIndex = RemoteMicDeviceIndex,
            RemotePlayDeviceName = RemotePlayDeviceName,
            RemoteMicDeviceName = RemoteMicDeviceName,
            RemoteDigiPlayDeviceName = RemoteDigiPlayDeviceName,
            RemoteDigiMicDeviceName = RemoteDigiMicDeviceName,
            FmSimplex = FmSimplex,
            RitOn = RitOn,
            RitOffset = RitOffset,
            CwKeyerMode = CwKeyerMode,
            CwSpacing = CwSpacing,
            CwPaddle = CwPaddle,
            CwWeightIndex = CwWeightIndex,
            CwPitchIndex = _freqCalHoldingCw ? _freqCalPitchSaved : CwPitchIndex,
            CwHold = CwHold,
            CwQsk = CwQsk,
            CwPhones = CwPhones,
            CwSpeed = CwSpeed,
            CwMemTextWpm = ClientSettingsStore.ClampCwMemTextWpm(CwMemTextWpm),
            KeyerMem0 = SanitizeKeyerMem(KeyerMem0),
            KeyerMem1 = SanitizeKeyerMem(KeyerMem1),
            KeyerMem2 = SanitizeKeyerMem(KeyerMem2),
            KeyerMem3 = SanitizeKeyerMem(KeyerMem3),
            ExternalElectronicKeyer = ExternalElectronicKeyer,
            TunePowerPercent = TunePowerPercent,
            CwPowerPercent = CwPowerPercent,
            SsbPowerPercent = SsbPowerPercent,
            AmCarrierPercent = AmCarrierPercent,
            FmPowerPercent = FmPowerPercent,
            Compression = Compression,
            CompressionOn = _sessionCompressionOn || CompressionOn,
            AgcLevel = AgcLevel,
            AgcFastRelease = AgcFastRelease,
            NbOn = NbOn,
            NbPulse = NbPulse,
            NbThreshold = NbThreshold,
            NrOn = NrOn,
            NrLevel = NrLevel,
            AnOn = AnOn,
            MonitorOn = MonitorOn,
            AmpOn = AmpOn,
            AlcOn = AlcOn,
            SmeterHold = SmeterHold,
            SmeterPeak = SmeterPeak,
            SmeterDbm = SmeterShowDbm,
            AlcHold = AlcHold,
            AlcPeak = AlcPeak,
            SpectrumZoom = sw.ZoomFactor,
            DbCalRelative = sw.DbCalRelative,
            PanResolutionIndex = ClientSettingsStore.ClampPanResolutionIndex(_panResolutionIndex),
            SpectrumSmoothing = Math.Clamp(_spectrumSmoothing, 0, 100),
            GridMaxDb = sw.GridMaxDb,
            GridMinDb = sw.GridMinDb,
            WaterfallHighDb = sw.WaterfallHighDb,
            WaterfallLowDb = sw.WaterfallLowDb,
            ViewGrid = sw.ViewGrid,
            ShowWaterfall = sw.ShowWaterfall,
            WaterfallDirectionNormal = sw.WaterfallDirectionNormal,
            WaterfallPalette = sw.WaterfallPalette,
            HfBank = sw.HfBank.Clone(),
            LfBank = sw.LfBank.Clone(),
            ViewDbLabels = sw.ViewDbLabels,
            PeakMarker = sw.PeakMarker,
            AutoSnap = sw.AutoSnap,
            AutoSnapStepHz = sw.AutoSnapStepHz,
            WaterfallTimeMarker = sw.WaterfallTimeMarker,
            SpectrumSplitPercent = sw.SpectrumSplitPercent,
            TimeDisplayOn = TimeDisplayOn,
            WindowX = _windowX,
            WindowY = _windowY,
            WindowWidth = _windowWidth,
            WindowHeight = _windowHeight,
            WindowMaximized = _windowMaximized,
            BandLevels = sw.BandLevels.ToDictionary(kv => kv.Key,
                kv => new SpectrumSwBandLevelsDto(kv.Value.Baseline, kv.Value.WaterfallHighDb,
                    kv.Value.WaterfallLowDb, kv.Value.WaterfallGain, kv.Value.WaterfallZero),
                StringComparer.OrdinalIgnoreCase),
            SpectrumBackground = app.SpectrumBackground,
            SpectrumBackgroundRgb = app.SpectrumBackgroundRgb,
            SpectrumFill = app.SpectrumFill,
            SpectrumLine = app.SpectrumLine,
            UiBackground = app.UiBackground,
            UiBackgroundRgb = app.UiBackgroundRgb,
            UiButton = app.UiButton,
            UiButtonRgb = app.UiButtonRgb,
            UiPanel = app.UiPanel,
            UiAccent = app.UiAccent,
            UiAccentRgb = app.UiAccentRgb,
            BacklightPercent = BacklightPercent,
            Skin = SelectedSkinName,
            GenIndexProficio = _genIndexProficio,
            GenIndexGeminus = _genIndexGeminus,
        };
        if (s.LastVfoBFrequencyHz != _lastSavedVfoBHz ||
            !string.Equals(s.LastVfoBMode ?? "", _lastSavedVfoBMode, StringComparison.Ordinal))
        {
            AppendLog($"VFO B saved: f={s.LastVfoBFrequencyHz} mode={s.LastVfoBMode}");
            _lastSavedVfoBHz = s.LastVfoBFrequencyHz;
            _lastSavedVfoBMode = s.LastVfoBMode ?? "";
        }
        _ = Task.Run(() => ClientSettingsStore.Save(s));
    }

    private long VfoBHzToPersist()
    {
        if (_freqCalHoldingCw && !_freqCalSavedVfoA)
            return _vfoBFrequencyHz > 0 ? _vfoBFrequencyHz : (_lastSavedVfoBHz > 0 ? _lastSavedVfoBHz : _vfoBFrequencyHz);
        if (!UseVfoA && IsCalibrationOrIqSessionActive())
            return _lastSavedVfoBHz > 0 ? _lastSavedVfoBHz : _vfoBFrequencyHz;
        return (_vfoBFrequencyHz > 0 && !string.IsNullOrWhiteSpace(VfoBModeText))
            ? _vfoBFrequencyHz
            : _lastSavedVfoBHz > 0 ? _lastSavedVfoBHz : _vfoBFrequencyHz;
    }

    private string VfoBModeToPersist()
    {
        if (_freqCalHoldingCw && !_freqCalSavedVfoA)
            return _freqCalModeSaved;
        if (!UseVfoA && IsCalibrationOrIqSessionActive())
            return !string.IsNullOrEmpty(_lastSavedVfoBMode) ? _lastSavedVfoBMode : (VfoBModeText ?? "");
        return (_vfoBFrequencyHz > 0 && !string.IsNullOrWhiteSpace(VfoBModeText))
            ? (VfoBModeText ?? "")
            : (!string.IsNullOrEmpty(_lastSavedVfoBMode) ? _lastSavedVfoBMode : (VfoBModeText ?? ""));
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
        RefreshFavoritesForBand();
        AppendLog($"Favorites loaded: {Favorites.Count}");
    }

    private void PersistFavorites()
    {
        FavoritesStore.Save(Favorites);
    }

    partial void OnHostChanged(string value)
    {
        OnPropertyChanged(nameof(ConnectToolTip));
        OnPropertyChanged(nameof(IsRemoteAudioAllowed));
        OnPropertyChanged(nameof(RemoteAudioCheckboxEnabled));
        OnPropertyChanged(nameof(LaunchOptionEnabled));
        RefreshIdleStatusText();
        if (RemoteAudio && !IsRemoteAudioAllowed)
            RemoteAudio = false;
        ScheduleSaveClientSettings();
    }
    partial void OnLaunchServersChanged(bool value)
    {
        OnPropertyChanged(nameof(ConnectToolTip));
        RefreshIdleStatusText();
        ScheduleSaveClientSettings();
    }
    partial void OnAutoStartChanged(bool value) => ScheduleSaveClientSettings();
    partial void OnRemotePortTextChanged(string value) => ScheduleSaveClientSettings();
    partial void OnLocalPortTextChanged(string value) => ScheduleSaveClientSettings();

    /// <summary>VFO and meter cream brightness, 20 to 100. Digits stay dark.</summary>
    [ObservableProperty] private int _backlightPercent = 100;

    public double BacklightDimOpacity => Math.Clamp((100 - BacklightPercent) * 0.006, 0, 0.48);

    partial void OnBacklightPercentChanged(int value)
    {
        int p = Math.Clamp(value, 20, 100);
        if (p != value)
        {
            BacklightPercent = p;
            return;
        }
        OnPropertyChanged(nameof(BacklightDimOpacity));
        ScheduleSaveClientSettings();
    }

    // ----- UI appearance (SETTINGS tab) -----
    public string[] UiBackgroundNames => UiChromeTheme.ColorNames;
    public string[] UiPanelNames => UiChromeTheme.PanelColorNames;
    public string[] UiButtonNames => UiChromeTheme.ColorNames;
    public string[] UiAccentNames => UiChromeTheme.AccentColorNames;

    [ObservableProperty] private string _selectedUiBackground = "BLACK";
    [ObservableProperty] private string _selectedUiPanel = "AUTO";
    [ObservableProperty] private string _selectedUiButton = "YELLOW";
    [ObservableProperty] private string _selectedUiAccent = "AUTO";
    [ObservableProperty] private string _uiBackgroundRgbText = "#1C1C1C";
    [ObservableProperty] private string _uiButtonRgbText = "#FFCC00";
    [ObservableProperty] private string _uiPanelRgbText = "#2A2A2A";
    [ObservableProperty] private string _uiAccentRgbText = "#00FFAA";
    [ObservableProperty] private int _uiBgR = 0x1C;
    [ObservableProperty] private int _uiBgG = 0x1C;
    [ObservableProperty] private int _uiBgB = 0x1C;
    [ObservableProperty] private int _uiBtnR = 0xFF;
    [ObservableProperty] private int _uiBtnG = 0xCC;
    [ObservableProperty] private int _uiBtnB;
    [ObservableProperty] private int _uiAccR;
    [ObservableProperty] private int _uiAccG = 0xFF;
    [ObservableProperty] private int _uiAccB = 0xAA;
    [ObservableProperty] private bool _uiPanelListEnabled = true;
    [ObservableProperty] private bool _showUiBackgroundRgb;
    [ObservableProperty] private bool _showUiButtonRgb;
    [ObservableProperty] private bool _showUiAccentRgb;

    partial void OnSelectedUiBackgroundChanged(string value)
    {
        if (_loadingAppearance || string.IsNullOrWhiteSpace(value)) return;
        if (UiChromeTheme.IsCustom(value))
        {
            AppearanceSettings.Instance.SetUiBackgroundRgb((byte)UiBgR, (byte)UiBgG, (byte)UiBgB);
        }
        else
        {
            AppearanceSettings.Instance.SetUiBackground(value);
        }
    }

    partial void OnSelectedUiPanelChanged(string value)
    {
        if (_loadingAppearance || string.IsNullOrWhiteSpace(value)) return;
        AppearanceSettings.Instance.SetUiPanel(value);
    }

    partial void OnSelectedUiButtonChanged(string value)
    {
        if (_loadingAppearance || string.IsNullOrWhiteSpace(value)) return;
        if (UiChromeTheme.IsCustom(value))
        {
            AppearanceSettings.Instance.SetUiButtonRgb((byte)UiBtnR, (byte)UiBtnG, (byte)UiBtnB);
        }
        else
        {
            AppearanceSettings.Instance.SetUiButton(value);
        }
    }

    partial void OnSelectedUiAccentChanged(string value)
    {
        if (_loadingAppearance || string.IsNullOrWhiteSpace(value)) return;
        if (UiChromeTheme.IsCustom(value))
        {
            AppearanceSettings.Instance.SetUiAccentRgb((byte)UiAccR, (byte)UiAccG, (byte)UiAccB);
        }
        else
        {
            AppearanceSettings.Instance.SetUiAccent(value);
        }
    }

    partial void OnUiBgRChanged(int value) => ApplyUiBackgroundRgbFromSliders();
    partial void OnUiBgGChanged(int value) => ApplyUiBackgroundRgbFromSliders();
    partial void OnUiBgBChanged(int value) => ApplyUiBackgroundRgbFromSliders();
    partial void OnUiBtnRChanged(int value) => ApplyUiButtonRgbFromSliders();
    partial void OnUiBtnGChanged(int value) => ApplyUiButtonRgbFromSliders();
    partial void OnUiBtnBChanged(int value) => ApplyUiButtonRgbFromSliders();
    partial void OnUiAccRChanged(int value) => ApplyUiAccentRgbFromSliders();
    partial void OnUiAccGChanged(int value) => ApplyUiAccentRgbFromSliders();
    partial void OnUiAccBChanged(int value) => ApplyUiAccentRgbFromSliders();

    private void ApplyUiBackgroundRgbFromSliders()
    {
        if (_loadingAppearance) return;
        if (!UiChromeTheme.IsCustom(SelectedUiBackground)) return;
        AppearanceSettings.Instance.SetUiBackgroundRgb(
            (byte)Math.Clamp(UiBgR, 0, 255),
            (byte)Math.Clamp(UiBgG, 0, 255),
            (byte)Math.Clamp(UiBgB, 0, 255));
    }

    private void ApplyUiButtonRgbFromSliders()
    {
        if (_loadingAppearance) return;
        if (!UiChromeTheme.IsCustom(SelectedUiButton)) return;
        AppearanceSettings.Instance.SetUiButtonRgb(
            (byte)Math.Clamp(UiBtnR, 0, 255),
            (byte)Math.Clamp(UiBtnG, 0, 255),
            (byte)Math.Clamp(UiBtnB, 0, 255));
    }

    private void ApplyUiAccentRgbFromSliders()
    {
        if (_loadingAppearance) return;
        if (!UiChromeTheme.IsCustom(SelectedUiAccent)) return;
        AppearanceSettings.Instance.SetUiAccentRgb(
            (byte)Math.Clamp(UiAccR, 0, 255),
            (byte)Math.Clamp(UiAccG, 0, 255),
            (byte)Math.Clamp(UiAccB, 0, 255));
    }

    [ObservableProperty] private string _selectedSkinName = "Steel";

    public ObservableCollection<SkinChoice> CustomSkins { get; } = new();

    public bool HasCustomSkins => CustomSkins.Count > 0;

    public bool IsSteelSelected => string.Equals(SelectedSkinName, "Steel", StringComparison.Ordinal);
    public bool IsClassicSelected => string.Equals(SelectedSkinName, "Classic", StringComparison.Ordinal);
    public bool IsDarkSelected => string.Equals(SelectedSkinName, "Dark", StringComparison.Ordinal);
    public bool IsOliveSelected => string.Equals(SelectedSkinName, "Olive", StringComparison.Ordinal);

    public bool IsCustomSkinSelected => SkinManager.Get(SelectedSkinName).IsCustom;

    public string DeleteSkinToolTip => IsCustomSkinSelected
        ? "Delete the selected custom skin."
        : "Built-in skins cannot be deleted.";

    partial void OnSelectedSkinNameChanged(string value)
    {
        OnPropertyChanged(nameof(IsSteelSelected));
        OnPropertyChanged(nameof(IsClassicSelected));
        OnPropertyChanged(nameof(IsDarkSelected));
        OnPropertyChanged(nameof(IsOliveSelected));
        OnPropertyChanged(nameof(IsCustomSkinSelected));
        OnPropertyChanged(nameof(DeleteSkinToolTip));
        foreach (var choice in CustomSkins)
            choice.IsSelected = string.Equals(choice.Name, value, StringComparison.OrdinalIgnoreCase);
    }

    private void ReloadCustomSkinChoices(string selectedName)
    {
        CustomSkins.Clear();
        foreach (var skin in SkinManager.CustomSkins)
        {
            CustomSkins.Add(new SkinChoice(skin.Name, skin.Tag)
            {
                IsSelected = string.Equals(skin.Name, selectedName, StringComparison.OrdinalIgnoreCase),
            });
        }
        OnPropertyChanged(nameof(HasCustomSkins));
    }

    /// <summary>Save As: remember the skin, select it, apply it, and store its backlight.</summary>
    public void AcceptCustomSkin(Skin skin)
    {
        SkinManager.AddOrReplaceCustom(skin);
        SkinChoice? existing = null;
        foreach (var choice in CustomSkins)
        {
            if (string.Equals(choice.Name, skin.Name, StringComparison.OrdinalIgnoreCase))
            {
                existing = choice;
                break;
            }
        }
        if (existing != null && !string.Equals(existing.Name, skin.Name, StringComparison.Ordinal))
        {
            CustomSkins.Remove(existing);
            existing = null;
        }
        if (existing == null)
        {
            var choice = new SkinChoice(skin.Name, skin.Tag);
            int at = 0;
            while (at < CustomSkins.Count &&
                   string.Compare(CustomSkins[at].Name, skin.Name, StringComparison.OrdinalIgnoreCase) < 0)
                at++;
            CustomSkins.Insert(at, choice);
        }
        OnPropertyChanged(nameof(HasCustomSkins));
        SelectedSkinName = skin.Name;
        SkinManager.Apply(skin);
        if (skin.BacklightPercent is int p)
            BacklightPercent = p;
        ScheduleSaveClientSettings();
    }

    /// <summary>After the skin file is gone: drop it from the list. The active skin falls back to Steel.</summary>
    public void DeleteCustomSkin(string name)
    {
        bool wasSelected = string.Equals(SelectedSkinName, name, StringComparison.OrdinalIgnoreCase);
        SkinManager.RemoveCustom(name);
        for (int i = CustomSkins.Count - 1; i >= 0; i--)
        {
            if (string.Equals(CustomSkins[i].Name, name, StringComparison.OrdinalIgnoreCase))
                CustomSkins.RemoveAt(i);
        }
        OnPropertyChanged(nameof(HasCustomSkins));
        if (wasSelected)
            SelectSkin("Steel");
    }

    [RelayCommand]
    private void SelectSkin(string? name)
    {
        var skin = SkinManager.Get(name);
        SelectedSkinName = skin.Name;
        SkinManager.Apply(skin);
        if (skin.IsCustom && skin.BacklightPercent is int p)
            BacklightPercent = p;
        ScheduleSaveClientSettings();
    }

    /// <summary>Restore defaults: Steel, and the hidden chrome keys go back to the factory set.</summary>
    [RelayCommand]
    private void RestoreSkinDefaults() => ResetUiChrome();

    [RelayCommand]
    private void ResetUiChrome()
    {
        AppearanceSettings.Instance.ResetUiChromeDefaults();
        SyncAppearanceUiFromSettings();
        SelectedSkinName = "Steel";
        SkinManager.Apply("Steel");
        ScheduleSaveClientSettings();
    }

    [RelayCommand]
    private void ClearLog()
    {
        LogLines.Clear();
        try
        {
            DebugMonitor.ResetLogFile();
        }
        catch
        {
            // ignore
        }

        // Always show the clear marker even if pause is on
        bool paused = LogUiPaused;
        LogUiPaused = false;
        AppendLog("Log cleared (RESET LOGS).");
        LogUiPaused = paused;
    }

    // ----- Radio events -----

    private void WireRadioEvents(UdpRadioService radio)
    {
        radio.PacketReceived += e =>
        {
            int pkts = Interlocked.Increment(ref _packetsReceived);
            if (e.Opcode == Opcodes.CMD_SET_KEEP_ALIVE)
            {
                int n = Interlocked.Increment(ref _keepAlivesReceived);
                if (n == 1 && _launchStartedThisConnect)
                    PostToUi(() => AppendLog("Launch: server alive (first keep-alive)"));
            }
            else if (e.Opcode == Opcodes.CMD_GET_SET_PANADAPTER)
            {
                int d5 = Interlocked.Increment(ref _panPacketsReceived);
                if (d5 == 1)
                    PostToUi(() => AppendLog("Panadapter packets arriving (0xD5)…"));
            }
            // Throttle stats UI — every packet under pan flood saturates the dispatcher.
            if (pkts == 1 || (pkts % 25) == 0)
                PostToUi(UpdatePacketStats);
        };

        radio.FrequencyReported += hz =>
            PostToUi(() =>
            {
                if (UseVfoA)
                {
                    _frequencyHz = hz;
                    UpdateFrequencyUi(hz);
                }
                else
                {
                    _vfoBFrequencyHz = hz;
                    VfoBDisplayMhz = FormatMhz(hz);
                }
                string name = BandNameForFrequency(hz);
                if (name is not "—" and not "?")
                    BandText = name;
                // Do NOT save last-used or RememberLast on this path.
                // Do NOT LoadLastUsed (would send tune). DIG-U overlay only.
                AppendLog($"Frequency reported from backend: {hz}");
                TryRestoreDigUAfterFreqKnown();
                MaybeReenterFreqCalTab();
                // Captured before the startup tune so the report that sends it does not
                // also send a mid-session band correction.
                bool startupAlreadySent = _startupTuneSent;
                if (_fwRadioModelApplied)
                    _ = RetuneIfIllegalForRadioPersonalityAsync(IsGeminusRadioModel);
                // Armed at connect when the VFO was still 0. One send; a later report does not repeat it.
                _ = SendStartupTuneOnceAsync();
                if (startupAlreadySent)
                    _ = MaybeSendIllegalBandCorrectionAsync(hz);
            });

        radio.ModeReported += mode =>
            PostToUi(() =>
            {
                string reported = (mode ?? "").Trim();
                // Radio RF is USB for DIG-U (0xB7). Startup USB often arrives before band/freq.
                if (IsUsbMode(reported))
                {
                    long hz = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
                    if (hz <= 0)
                    {
                        _deferUsbModeReport = true;
                        AppendLog("ModeReported USB: deferred until freq known");
                        return;
                    }
                    if (ShouldKeepDigUOnUsbReport())
                    {
                        ApplyDigUOverlay("ModeReported USB");
                        MaybeReenterFreqCalTab();
                        return;
                    }
                }
                _deferUsbModeReport = false;
                if (UseVfoA)
                {
                    ModeText = reported;
                    NotifyModeFlags();
                }
                else
                {
                    VfoBModeText = reported;
                }
                RefreshSpectrumFilterOverlay();
                if (!IsDigUMode(UseVfoA ? ModeText : VfoBModeText))
                    CoerceHighCutForMode("ModeReported");
                MaybeReenterFreqCalTab();
                AppendLog($"Mode reported: {reported} (VFO {(UseVfoA ? "A" : "B")})");
            });

        radio.DefaultLowCutIndexReported += idx =>
            PostToUi(() => ApplyReportedDefaultIndex(() =>
            {
                LowCutDefaultIndex = Math.Clamp(idx, 0, LowCutOptions.Count - 1);
                AppendLog($"Default Lo cut reported: {LowCutDefaultIndex}");
            }));

        radio.DefaultHighCutIndexReported += idx =>
            PostToUi(() => ApplyReportedDefaultIndex(() =>
            {
                if (idx < 0 || idx > 4)
                {
                    AppendLog($"Default Hi cut reported: {idx} ignored (DIG-U live index)");
                    return;
                }
                HighCutDefaultIndex = idx;
                AppendLog($"Default Hi cut reported: {HighCutDefaultIndex}");
            }));

        radio.DefaultCwFilterIndexReported += idx =>
            PostToUi(() => ApplyReportedDefaultIndex(() =>
            {
                CwFilterDefaultIndex = Math.Clamp(idx, 0, CwFilterOptions.Count - 1);
                AppendLog($"Default CW filter reported: {CwFilterDefaultIndex}");
            }));

        radio.DefaultTxIndexReported += idx =>
            PostToUi(() => ApplyReportedDefaultIndex(() =>
            {
                TxDefaultIndex = Math.Clamp(idx, 0, TxOptions.Count - 1);
                AppendLog($"Default TX reported: {TxDefaultIndex}");
            }));

        radio.SmeterReported += dbm =>
            PostToUi(() => ApplySmeterSample(dbm));

        radio.AlcReported += a =>
            PostToUi(() => ApplyAlcMeterSample(a));

        radio.BandReported += band =>
            PostToUi(() =>
            {
                BandText = band;
                SyncFavoriteBandFilterFromRadio();
                AppendLog($"Band reported: {band}");
            });

        radio.BandPowerReported += step =>
            PostToUi(() => ApplyBandPowerReport(step));

        radio.IqOperationCompleteReported += op =>
            PostToUi(() => OnIqOperationComplete(op));

        radio.IqValueReported += v =>
            PostToUi(() => OnIqValueReported(v));

        radio.IqPhaseReported += v =>
            PostToUi(() => OnIqPhaseReported(v));

        // WPF 11.1.0 port: radio calibration status (0x2D). Power (kind 3) drives the QRP CAL lamps.
        // ms-sdr WiFi SWR → GUI (SWR_METER_TO_GUI=1): FWD / REV / SWR (+ fault 0x0F).
        // Meter off in Settings: no force-RX, no FWD face. One warning on the fault edge.
        radio.RadioSwrMeterReported += r => PostToUi(() => OnRadioSwrMeterReported(r));

        radio.RadioCalStatusReported += (kind, hasStore, mask) =>
            PostToUi(() => ApplyRadioCalStatus(kind, hasStore, mask));

        radio.CalProgressReported += v =>
            PostToUi(() =>
            {
                if (!FreqCalInProgress)
                {
                    AppendLog($"Freq Cal progress {v} ignored (not running)");
                    return;
                }
                FreqCalProgress = Math.Min(++_freqCalProgressSteps, 100);
            });

        radio.CalStatusReported += v =>
            PostToUi(() => OnFreqCalStatusReported(v));

        radio.CalDeltaReported += v =>
            PostToUi(() => OnFreqCalDeltaReported(v));

        radio.CalAbortStateReported += v =>
            PostToUi(() => OnCalAbortStateReported(v));

        radio.CoreVersionReported += v =>
            PostToUi(() =>
            {
                CoreVersionText = v;
                AppendLog($"Core: {v}");
            });

        radio.FirmwareVersionReported += v =>
            PostToUi(() =>
            {
                FirmwareText = v;
                AppendLog($"FW: {v}");
                ApplyRadioModelFromFirmware(v);
            });

        radio.TransverterReported += on =>
            PostToUi(() =>
            {
                _suppressTransverterSend = true;
                try { TransverterOn = on; }
                finally { _suppressTransverterSend = false; }
                AppendLog($"Transverter reported: {on}");
            });

        radio.TunePowerReported += v =>
            PostToUi(() => ApplyReportedPower(() =>
            {
                TunePowerPercent = Math.Clamp(v, 0, 100);
                AppendLog($"Tune power reported: {v}%");
            }));

        radio.CwPowerReported += v =>
            PostToUi(() => ApplyReportedPower(() =>
            {
                CwPowerPercent = Math.Clamp(v, 0, 100);
                AppendLog($"CW power reported: {v}%");
            }));

        radio.SsbPowerReported += v =>
            PostToUi(() => ApplyReportedPower(() =>
            {
                SsbPowerPercent = Math.Clamp(v, 0, 100);
                AppendLog($"SSB power reported: {v}%");
            }));

        radio.AmCarrierReported += v =>
            PostToUi(() => ApplyReportedPower(() =>
            {
                AmCarrierPercent = Math.Clamp(v, 0, 100);
                AppendLog($"AM carrier reported: {v}%");
            }));

        radio.TxSetByServerReported += v =>
            PostToUi(() =>
            {
                // Ownership only. Do not light PTT/TUN or enter TuneMode (host digi TX is not client TUNE).
                TxSetByServer = v;
                AppendLog($"TxSetByServer reported: {v} (server owns TX; PTT/TUN not mirrored)");
                if (v)
                    StatusText = "Server owns TX — PTT/TUN locked";
            });

        radio.PaBypassReported += ampOn =>
            PostToUi(() =>
            {
                _suppressAmpCommand = true;
                AmpOn = ampOn;
                _suppressAmpCommand = false;
                AppendLog($"AMP from server: {(ampOn ? "ON" : "OFF")}");
            });

        radio.AgcLevelReported += level =>
            PostToUi(() =>
            {
                _suppressAgcCommand = true;
                AgcLevel = Math.Clamp(level, 0, 2);
                _suppressAgcCommand = false;
                AppendLog($"AGC from server: {AgcButtonText}");
            });

        radio.AgcFastReleaseReported += ms =>
            PostToUi(() =>
            {
                _suppressAgcCommand = true;
                AgcFastRelease = Math.Clamp(ms, 0, 2000);
                _suppressAgcCommand = false;
            });

        radio.CompressionStateReported += on =>
            PostToUi(() =>
            {
                _suppressCompressionCommand = true;
                CompressionOn = on;
                if (!IsDigitalAudio)
                    _sessionCompressionOn = on;
                _suppressCompressionCommand = false;
            });

        radio.PhonesVolumeLevelReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                PVolume = Math.Clamp(v, 0, 100);
            }));

        radio.PhonesMicGainLevelReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                PMicGain = Math.Clamp(v, 0, 100);
            }));

        radio.DigitalVolumeLevelReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                DVolume = Math.Clamp(v, 0, 100);
            }));

        radio.DigitalMicGainLevelReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                if (RemoteAudio && v <= 0)
                {
                    AppendLog($"Digital Mic reported {v} (ignored 0 while Remote)");
                    return;
                }
                DMicGain = Math.Clamp(v, 0, 100);
            }));

        radio.SpeakerVolumeReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                if (IsDigitalAudio) DVolume = Math.Clamp(v, 0, 100);
                else PVolume = Math.Clamp(v, 0, 100);
            }));

        radio.MicVolumeReported += v =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                /* Host CMD_SET_MIC_VOLUME is phones Mic_Volume (often 0). Do not
                 * write Digital MIC — that zeros remote WSJT TX. */
                if (!IsDigitalAudio) PMicGain = Math.Clamp(v, 0, 100);
            }));

        radio.AudioDigitalModeReported += isDigital =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                if (RemoteAudio)
                {
                    AppendLog($"Audio mode reported: {(isDigital ? "D" : "P")} (ignored while Remote)");
                    return;
                }
                IsDigitalAudio = isDigital;
                AppendLog($"Audio mode reported: {(isDigital ? "D" : "P")}");
            }));

        radio.AudioDeviceReported += dev =>
            PostToUi(() => ApplyReportedAudio(() =>
            {
                // Remote (2/3) is a client overlay — do not adopt it as local Digital/Phones sticky.
                if (dev == Opcodes.REMOTE_SOUND_DEVICE ||
                    dev == Opcodes.REMOTE_DIGITAL_SOUND_DEVICE ||
                    RemoteAudio)
                {
                    AppendLog($"Audio device reported: {dev} (ignored for local sticky; Remote={RemoteAudio})");
                    return;
                }
                IsDigitalAudio = dev == Opcodes.DIGITAL_SOUND_DEVICE;
                string label = dev == Opcodes.DIGITAL_SOUND_DEVICE ? "D" : "P";
                AppendLog($"Audio device reported: {dev} ({label})");
            }));

        // CW tab bidirectional reports
        radio.CwKeyerModeReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwKeyerMode = Math.Clamp(v, 0, CwKeyerModeOptions.Count - 1);
            }));

        radio.CwMemTextWpmReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwMemTextWpm = ClientSettingsStore.ClampCwMemTextWpm(v);
                AppendLog($"CwMemTextWpm (Farnsworth) reported: {(CwMemTextWpm <= 0 ? "Off" : CwMemTextWpm.ToString(CultureInfo.InvariantCulture))}");
            }));

        radio.CwSpacingReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwSpacing = Math.Clamp(v, 0, CwSpacingOptions.Count - 1);
            }));

        radio.CwPaddleReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwPaddle = Math.Clamp(v, 0, CwPaddleOptions.Count - 1);
            }));

        radio.CwWeightReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                int idx = Array.IndexOf(CwWeightValues, v);
                if (idx >= 0) CwWeightIndex = idx;
            }));

        radio.CwWpmReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwSpeed = Math.Clamp(v, 5, 60);
            }));

        radio.CwTxHoldReported += v =>
            PostToUi(() => ApplyReportedCw(() =>
            {
                CwHold = Math.Clamp(v, 1, 500);
            }));

        radio.CompressionLevelReported += level =>
            PostToUi(() =>
            {
                _suppressCompressionCommand = true;
                Compression = Math.Clamp(level, 0, 24);
                _suppressCompressionCommand = false;
            });

        radio.MonitorReported += on =>
            PostToUi(() =>
            {
                _suppressMonitorCommand = true;
                MonitorOn = on;
                _suppressMonitorCommand = false;
            });

        radio.NbEnableReported += on =>
            PostToUi(() =>
            {
                _suppressNbCommand = true;
                NbOn = on;
                _suppressNbCommand = false;
            });

        radio.NbPulseWidthReported += us =>
            PostToUi(() =>
            {
                _suppressNbCommand = true;
                NbPulse = Math.Clamp(us, 50, 510);
                _suppressNbCommand = false;
            });

        radio.NbThresholdReported += thr =>
            PostToUi(() =>
            {
                _suppressNbCommand = true;
                NbThreshold = Math.Clamp(thr, 1, 1000);
                _suppressNbCommand = false;
            });

        radio.NrValueReported += nrValue =>
            PostToUi(() =>
            {
                _suppressNrCommand = true;
                try
                {
                    if (nrValue == 0)
                        NrOn = false;
                    else
                    {
                        NrLevel = Math.Clamp(nrValue, 0, 100);
                        NrOn = true;
                    }
                }
                finally { _suppressNrCommand = false; }
            });

        radio.AutoNotchReported += on =>
            PostToUi(() =>
            {
                _suppressAnCommand = true;
                AnOn = on;
                _suppressAnCommand = false;
            });

        radio.ProficioTempReported += t =>
            PostToUi(() => ProficioTempText = $"{t:0.0} °C");

        radio.HeatSinkTempReported += t =>
            PostToUi(() => { HeatSinkTempC = t; HeatSinkSeen = true; });

        // ms-sdr server messages (0x0B/0x30): SWR METER FAULT, thread failures, bias ...
        radio.ServerErrorReported += text => PostToUi(() => OnServerErrorReported(text));

        radio.PaddleFarnsworthReported += on =>
            PostToUi(() =>
            {
                _suppressPaddleFarnsCommand = true;   // the server's value: don't send it back
                try { CwPaddleFarnsworth = on; }
                finally { _suppressPaddleFarnsCommand = false; }
                AppendLog($"Paddle Farnsworth reported: {(on ? "ON" : "OFF")}");
            });

        radio.AmpTempReported += t =>
            PostToUi(() => PaTempText = $"{t:0.0} °C");

        radio.AmpCurrentReported += ma =>
            PostToUi(() => PaCurrentText = $"{ma} mA");

        radio.ServerKeepAliveLost += () =>
            PostToUi(() =>
            {
                if (_serversOurs && !_keepAliveGraceUsed && _keepAlivesReceived == 0 &&
                    (DateTime.UtcNow - _serversLaunchedUtc).TotalSeconds < 45)
                {
                    _keepAliveGraceUsed = true;
                    try { _radio?.ResetKeepAliveWatch(); } catch { /* ignore */ }
                    AppendLog("Launch: cold start - keep-alive grace extended");
                    return;
                }
                StatusText = "WARNING: keep-alive lost";
                AppendLog("Server keep-alive lost.");
                _ = AskAfterKeepAliveLostAsync();
            });

        radio.SpectrumUpdated += update =>
        {
            _spectrumFrameCounter = (_spectrumFrameCounter + 1) % SpectrumRefreshDivisor;
            if (_spectrumFrameCounter != 0) return;

            var enriched = EnrichSpectrum(update);
            int n = Interlocked.Increment(ref _spectrumFrames);
            PostToUi(() =>
            {
                CurrentSpectrum = enriched;
                if (n == 1)
                {
                    AppendLog($"Spectrum: {enriched.Data.Length} bins");
                    StatusText = "Connected — spectrum OK";
                }
                if (n % 50 == 0) UpdatePacketStats();
            });
        };
    }

    private SpectrumUpdate EnrichSpectrum(SpectrumUpdate update)
    {
        string m = UseVfoA
            ? (ModeText ?? "").Trim().ToUpperInvariant()
            : (VfoBModeText ?? "").Trim().ToUpperInvariant();
        GetFilterOffsets(m, out int low, out int high);
        int pitchHz = m is "CW"
            ? CwPitchValues[Math.Clamp(CwPitchIndex, 0, CwPitchValues.Length - 1)]
            : 0;
        long center = UseVfoA ? _frequencyHz : _vfoBFrequencyHz;
        return update with
        {
            CenterFrequencyHz = center > 0 ? center : update.CenterFrequencyHz,
            SpanHz = update.SpanHz > 0 ? update.SpanHz : SpectrumUpdate.DefaultPanadapterSpanHz,
            FilterLowHz = low,
            FilterHighHz = high,
            CwPitchHz = pitchHz,
            MinDb = -140f,
            MaxDb = 0f
        };
    }

    /// <summary>Push current Lo/Hi/CW into the spectrum passband marker (WPF sideband mapping).</summary>
    private void RefreshSpectrumFilterOverlay()
    {
        if (CurrentSpectrum != null)
            CurrentSpectrum = EnrichSpectrum(CurrentSpectrum);
    }

    private void GetFilterOffsets(string mode, out int lowHz, out int highHz)
    {
        int lo = LowCutHzValues[Math.Clamp(_lowCutIndex, 0, LowCutHzValues.Length - 1)];
        int hi = HighCutHzValues[NormalizeHighCut(_highCutIndex, mode)];
        int cw = CwFilterHzValues[Math.Clamp(_cwFilterIndex, 0, CwFilterHzValues.Length - 1)];
        string m = (mode ?? "").Trim().ToUpperInvariant();

        switch (m)
        {
            case "LSB":
                // LSB: high audio cut → outer (more negative); low audio cut → inner
                lowHz = -hi;
                highHz = -lo;
                break;
            case "CW":
                lowHz = -cw / 2;
                highHz = +cw / 2;
                break;
            case "AM":
            case "FM":
                lowHz = -hi;
                highHz = +hi;
                break;
            case "TUNE":
                lowHz = -100;
                highHz = 100;
                break;
            default:
                // USB / DIG-U / other
                lowHz = +lo;
                highHz = +hi;
                break;
        }
    }

    private void UpdateFrequencyUi(long hz)
    {
        FrequencyText = FormatFrequency(hz);
        FrequencyMhzEdit = FormatMhz(hz);
        FrequencyDisplayMhz = FormatMhz(hz);
    }

    private void UpdatePacketStats()
    {
        PacketStatsText = $"Pkts {_packetsReceived} | KA {_keepAlivesReceived} | D5 {_panPacketsReceived} | Spec {_spectrumFrames}";
    }

    private void OnDebugLogMessage(string message) =>
        PostToUi(() =>
        {
            AppendLog(message, fromCore: true);
        });

    private static void PostToUi(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess()) action();
        else Dispatcher.UIThread.Post(action);
    }

    internal void AppendLog(string line, bool fromCore = false)
    {
        if (LogUiPaused && fromCore)
            return;

        string stamp = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        LogLines.Add($"[{stamp}] {line}");
        while (LogLines.Count > 800)
            LogLines.RemoveAt(0);
        if (OperatingSystem.IsMacOS() && IsMacKeptLine(line))
        {
            lock (MacKeptLogLines)
            {
                MacKeptLogLines.Add($"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}] {line}");
                while (MacKeptLogLines.Count > 300)
                    MacKeptLogLines.RemoveAt(0);
            }
        }
    }

    /// <summary>macOS Server Status window: PortAudio / Launch / Init MSCC / server lines, kept past the 800-line log.</summary>
    internal List<string> MacKeptLogLines { get; } = new();

    private static bool IsMacKeptLine(string line) =>
        line.Contains("PortAudio", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("Launch", StringComparison.Ordinal)
        || line.StartsWith("Init MSCC", StringComparison.Ordinal)
        || line.Contains("[mscc]", StringComparison.Ordinal);

    private static string FormatFrequency(long hz)
    {
        if (hz >= 1_000_000)
            return (hz / 1_000_000.0).ToString("0.000000", CultureInfo.InvariantCulture) + " MHz";
        if (hz >= 1_000)
            return (hz / 1_000.0).ToString("0.000", CultureInfo.InvariantCulture) + " kHz";
        return hz + " Hz";
    }

    private static string FormatMhz(long hz) =>
        (hz / 1_000_000.0).ToString("0.000000", CultureInfo.InvariantCulture);

    partial void OnFrequencyDisplayMhzChanged(string value) => ApplyVfoFace(value, vfoA: true);

    partial void OnVfoBDisplayMhzChanged(string value) => ApplyVfoFace(value, vfoA: false);

    /// <summary>
    /// "14.074000" → big "14.074", small "000", band text from the whole Hz value.
    /// FrequencyDisplayMhz / VfoBDisplayMhz stay the full six-decimal string.
    /// </summary>
    private void ApplyVfoFace(string value, bool vfoA)
    {
        SplitVfoDisplay(value, out string mhzKhz, out string hzDigits, out long hz);
        string band = BandPlanService.Describe(hz);
        if (vfoA)
        {
            VfoAMhzKhz = mhzKhz;
            VfoAHz = hzDigits;
            VfoABandText = band;
        }
        else
        {
            VfoBMhzKhz = mhzKhz;
            VfoBHz = hzDigits;
            VfoBBandText = band;
        }
    }

    private static void SplitVfoDisplay(string value, out string mhzKhz, out string hzDigits, out long hz)
    {
        mhzKhz = "";
        hzDigits = "";
        hz = 0;
        if (string.IsNullOrWhiteSpace(value))
            return;

        string text = value.Trim();
        int dot = text.IndexOf('.');
        string whole = dot >= 0 ? text[..dot] : text;
        string frac = dot >= 0 ? text[(dot + 1)..] : "";
        if (frac.Length < 6)
            frac = frac.PadRight(6, '0');
        mhzKhz = whole + "." + frac[..3];
        hzDigits = frac.Substring(3, 3);

        if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal mhz))
        {
            decimal hzDec = Math.Round(mhz * 1_000_000m, 0, MidpointRounding.AwayFromZero);
            if (hzDec > 0)
                hz = (long)hzDec;
        }
    }

    private static string FormatStep(long hz) => hz switch
    {
        10 => "10 Hz",
        100 => "100 Hz",
        1_000 => "1 kHz",
        10_000 => "10 kHz",
        100_000 => "100 kHz",
        _ => hz + " Hz"
    };

    private static bool TryParseMhz(string text, out long hz)
    {
        hz = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim().ToLowerInvariant().Replace("mhz", "").Replace(" ", "");
        if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz) &&
            !double.TryParse(t, NumberStyles.Float, CultureInfo.CurrentCulture, out mhz))
            return false;
        if (mhz <= 0 || mhz > 60) return false;
        hz = (long)Math.Round(mhz * 1_000_000.0);
        return hz >= 10_000;
    }

    private static string BandNameForFrequency(long hz) => hz switch
    {
        >= 135_000 and < 138_000 => "2200m",
        >= 470_000 and < 480_000 => "630m",
        >= 1_800_000 and < 2_000_000 => "160m",
        >= 3_500_000 and < 4_000_000 => "80m",
        >= 5_000_000 and < 5_500_000 => "60m",
        >= 7_000_000 and < 7_300_000 => "40m",
        >= 10_100_000 and < 10_150_000 => "30m",
        >= 14_000_000 and < 14_350_000 => "20m",
        >= 18_068_000 and < 18_168_000 => "17m",
        >= 21_000_000 and < 21_450_000 => "15m",
        >= 24_890_000 and < 24_990_000 => "12m",
        >= 28_000_000 and < 29_700_000 => "10m",
        _ => "—"
    };

    /// <summary>Default mode for band defaults / GEN (WPF-style).</summary>
    public static string DefaultModeForFrequency(long hz)
    {
        if (hz < 1_000_000) return "USB"; // LF cal carriers
        if (hz < 10_000_000) return "LSB"; // 160–40 typically LSB
        return "USB";
    }

    private static bool TryBandDefaultHz(string key, out long hz, out string label)
    {
        switch (key.Trim().ToLowerInvariant())
        {
            case "2200": hz = 136_000; label = "2200m"; return true;
            case "630": hz = 474_200; label = "630m"; return true;
            case "160": hz = 1_800_000; label = "160m"; return true;
            case "80": hz = 3_500_000; label = "80m"; return true;
            case "60": hz = 5_350_000; label = "60m"; return true;
            case "40": hz = 7_000_000; label = "40m"; return true;
            case "30": hz = 10_100_000; label = "30m"; return true;
            case "20": hz = 14_000_000; label = "20m"; return true;
            case "17": hz = 18_100_000; label = "17m"; return true;
            case "15": hz = 21_000_000; label = "15m"; return true;
            case "12": hz = 24_900_000; label = "12m"; return true;
            case "10": hz = 28_000_000; label = "10m"; return true;
            default: hz = 0; label = ""; return false;
        }
    }

    private void DisposeRadio()
    {
        CancelIdentityAsk();
        if (_radio == null) return;
        try { _radio.Stop(); } catch (Exception ex) { AppendLog($"Stop: {ex.Message}"); }
        try { _radio.Dispose(); } catch { /* ignore */ }
        _radio = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_freqCalEntryHeld)
            _ = LeaveFreqCalTab(sendToRadio: false);
        CancelKeyerPlayPttRelease(releasePtt: false);
        _keyerPlayOwnsPtt = false;
        _clockTimer?.Stop();
        DebugMonitor.LogMessage -= OnDebugLogMessage;
        SpectrumDisplaySettings.Instance.Changed -= OnSpectrumSettingsChanged;
        AppearanceSettings.Instance.Changed -= OnAppearanceSettingsChanged;
        if (_alcIdleTimer != null)
        {
            _alcIdleTimer.Stop();
            _alcIdleTimer = null;
        }

        StopFreqCalManualPpmTimer();
        _freqCalManualPpmTimer = null;
        if (_settingsSaveTimer != null)
        {
            _settingsSaveTimer.Stop();
            _settingsSaveTimer = null;
        }

        if (_lastUsedSaveTimer != null)
        {
            _lastUsedSaveTimer.Stop();
            _lastUsedSaveTimer = null;
        }

        if (!IsCalibrationOrIqSessionActive())
            SaveLastUsedForCurrentBand();
        SaveClientSettingsNow();
        DisposeRadio();
    }
}

/// <summary>Settings host table: empty and "(not set…)" placeholders show as an em dash. Does not change the stored value.</summary>
public sealed class HostDeviceTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Show(value as string);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public static string Show(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        string t = value.Trim();
        if (t.StartsWith("(", StringComparison.Ordinal)) return "—";
        return t;
    }
}

/// <summary>True when <see cref="HostDeviceTextConverter.Show"/> is a real device string.</summary>
public sealed class HostDeviceLiveConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => HostDeviceTextConverter.Show(value as string) != "—";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
