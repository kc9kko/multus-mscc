using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MSCC.Avalonia.Services;

namespace MSCC.Avalonia.ViewModels;

/// <summary>Missing items block Connect with Launch Servers. Warnings only show on the card.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSetupStatus
{
    public List<string> Missing { get; } = new();
    public List<string> Warnings { get; } = new();
}

/// <summary>
/// SETTINGS "Audio and CAT" on Windows. Lists load on open and on Refresh.
/// A real dropdown or PIN change saves. Apply saves all five host files.
/// </summary>
[SupportedOSPlatform("windows")]
public partial class WindowsHostSettingsViewModel : ViewModelBase
{
    private const string NotDetectedSuffix = " (not detected)";
    private const string SavedStatus = "Saved. Disconnect, then Connect to apply.";
    private const string FailedStatus = "Save failed. Check %LocalAppData%\\" + ClientSettingsStore.AppFolderName + "\\server permissions.";

    private int _suppress;
    private WindowsCommPortConfig.Settings _comm = new();

    public ObservableCollection<WindowsAudioConfig.DeviceChoice> PhonesOutDevices { get; } = new();
    public ObservableCollection<WindowsAudioConfig.DeviceChoice> PhonesMicDevices { get; } = new();
    public ObservableCollection<WindowsAudioConfig.DeviceChoice> DigitalOutDevices { get; } = new();
    public ObservableCollection<WindowsAudioConfig.DeviceChoice> DigitalInDevices { get; } = new();
    public ObservableCollection<string> ComPorts { get; } = new();
    public IReadOnlyList<int> BaudRates => WindowsCommPortConfig.BaudRates;

    [ObservableProperty] private WindowsAudioConfig.DeviceChoice? _selectedPhonesOut;
    [ObservableProperty] private WindowsAudioConfig.DeviceChoice? _selectedPhonesMic;
    [ObservableProperty] private WindowsAudioConfig.DeviceChoice? _selectedDigitalOut;
    [ObservableProperty] private WindowsAudioConfig.DeviceChoice? _selectedDigitalIn;
    [ObservableProperty] private string? _selectedComPort;
    [ObservableProperty] private int _baudIndex = 3;
    [ObservableProperty] private bool _pttViaPin;
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private string _setupLine = "";

    public bool ShowSetupLine => !string.IsNullOrEmpty(SetupLine);

    /// <summary>
    /// Setup warning for the host config seed. Null when mscc.ini is present.
    /// </summary>
    public static string? ConfigSeedWarning(bool sourceMissing, bool msccIniExists)
    {
        if (sourceMissing)
            return "init-files not found beside MSCC-AV.exe";
        if (!msccIniExists)
            return "mscc.ini missing (seeding failed; see the log)";
        return null;
    }

    public WindowsHostSettingsViewModel()
    {
        Reload();
    }

    partial void OnSetupLineChanged(string value) => OnPropertyChanged(nameof(ShowSetupLine));

    partial void OnSelectedPhonesOutChanged(WindowsAudioConfig.DeviceChoice? value)
    {
        if (_suppress > 0) return;
        // Blank stays blank until the operator chooses a device.
        if (value == null) return;
        OnUserChanged();
    }

    partial void OnSelectedPhonesMicChanged(WindowsAudioConfig.DeviceChoice? value)
    {
        if (_suppress > 0 || value == null) return;
        OnUserChanged();
    }

    partial void OnSelectedDigitalOutChanged(WindowsAudioConfig.DeviceChoice? value)
    {
        if (_suppress > 0 || value == null) return;
        OnUserChanged();
    }

    partial void OnSelectedDigitalInChanged(WindowsAudioConfig.DeviceChoice? value)
    {
        if (_suppress > 0 || value == null) return;
        OnUserChanged();
    }

    partial void OnSelectedComPortChanged(string? value)
    {
        if (_suppress > 0 || string.IsNullOrEmpty(value)) return;
        OnUserChanged();
    }

    partial void OnBaudIndexChanged(int value)
    {
        if (_suppress > 0 || value < 0) return;
        OnUserChanged();
    }

    partial void OnPttViaPinChanged(bool value)
    {
        if (_suppress > 0) return;
        OnUserChanged();
    }

    [RelayCommand]
    private void Refresh() => Reload();

    [RelayCommand]
    private void Apply()
    {
        StatusText = SaveAll() ? SavedStatus : FailedStatus;
        UpdateSetupLine();
    }

    /// <summary>Same rules as WPF local setup, plus a warning when mscc.ini was never seeded.</summary>
    public WindowsSetupStatus EvaluateLocalSetup()
    {
        var status = new WindowsSetupStatus();

        var comm = WindowsCommPortConfig.Load();
        string port = (comm.PortName ?? "").Trim();
        if (string.IsNullOrEmpty(port) ||
            string.Equals(port, "COM0", StringComparison.OrdinalIgnoreCase))
        {
            status.Warnings.Add("No COM port");
        }
        else
        {
            var ports = WindowsCommPortConfig.GetAvailablePorts();
            bool present = ports.Any(p =>
                string.Equals(p, WindowsCommPortConfig.NormalizePortName(port), StringComparison.OrdinalIgnoreCase));
            if (!present)
                status.Warnings.Add($"{port} not found");
        }

        string speaker = WindowsAudioConfig.ReadIni(WindowsAudioConfig.OperatorSpeakerFile).Trim();
        var outs = WindowsAudioConfig.GetOutputDevices();
        if (string.IsNullOrEmpty(speaker) ||
            outs.Count == 0 ||
            !WindowsAudioConfig.SavedKeyMatchesDevice(speaker, outs))
        {
            status.Missing.Add("Phones Out");
        }

        string mic = WindowsAudioConfig.ReadIni(WindowsAudioConfig.OperatorMicFile).Trim();
        var ins = WindowsAudioConfig.GetInputDevices();
        if (string.IsNullOrEmpty(mic) ||
            ins.Count == 0 ||
            !WindowsAudioConfig.SavedKeyMatchesDevice(mic, ins))
        {
            status.Warnings.Add("Phones Mic not set (TX voice off)");
        }

        string digOut = WindowsAudioConfig.ReadIni(WindowsAudioConfig.DigitalSpeakerFile).Trim();
        string digIn = WindowsAudioConfig.ReadIni(WindowsAudioConfig.DigitalMicFile).Trim();
        if (string.IsNullOrEmpty(digOut) || !WindowsAudioConfig.SavedKeyMatchesDevice(digOut, outs) ||
            string.IsNullOrEmpty(digIn) || !WindowsAudioConfig.SavedKeyMatchesDevice(digIn, ins))
        {
            status.Warnings.Add("Digital not set");
        }

        string msccIni = Path.Combine(WindowsAudioConfig.ConfigDirectory, "mscc.ini");
        string? seedWarning = ConfigSeedWarning(
            WindowsConfigSeeder.LastResult?.SourceMissing == true,
            File.Exists(msccIni));
        if (seedWarning != null)
            status.Warnings.Add(seedWarning);

        foreach (string copyWarning in AppDataMigration.SetupWarnings)
            status.Warnings.Add(copyWarning);

        return status;
    }

    private void OnUserChanged()
    {
        StatusText = SaveAll() ? SavedStatus : FailedStatus;
        UpdateSetupLine();
    }

    private void Reload()
    {
        _suppress++;
        try
        {
            var saved = WindowsAudioConfig.Load();
            var outs = WindowsAudioConfig.GetOutputDevices();
            var ins = WindowsAudioConfig.GetInputDevices();
            FillAudio(PhonesOutDevices, outs, saved.OperatorSpeaker, allowNone: false, v => SelectedPhonesOut = v);
            FillAudio(PhonesMicDevices, ins, saved.OperatorMic, allowNone: true, v => SelectedPhonesMic = v);
            FillAudio(DigitalOutDevices, outs, saved.DigitalSpeaker, allowNone: true, v => SelectedDigitalOut = v);
            FillAudio(DigitalInDevices, ins, saved.DigitalMic, allowNone: true, v => SelectedDigitalIn = v);

            _comm = WindowsCommPortConfig.Load();
            FillPorts(_comm.PortName);
            BaudIndex = Math.Clamp(_comm.BaudRateIndex, 0, WindowsCommPortConfig.BaudRates.Length - 1);
            PttViaPin = _comm.Pin != 0;
            UpdateSetupLine();
        }
        finally
        {
            _suppress--;
        }
    }

    private void FillAudio(
        ObservableCollection<WindowsAudioConfig.DeviceChoice> target,
        IReadOnlyList<WindowsAudioConfig.DeviceChoice> devices,
        string savedKey,
        bool allowNone,
        Action<WindowsAudioConfig.DeviceChoice?> setSelected)
    {
        target.Clear();
        if (allowNone)
            target.Add(new WindowsAudioConfig.DeviceChoice { DisplayName = "(none)", MatchKey = "" });
        foreach (var d in devices)
            target.Add(d);

        int idx = WindowsAudioConfig.FindBestIndex(devices, savedKey);
        if (allowNone)
            setSelected(idx >= 0 ? devices[idx] : target[0]);
        else
            setSelected(idx >= 0 ? devices[idx] : null);
    }

    private void FillPorts(string? savedPort)
    {
        ComPorts.Clear();
        var ports = WindowsCommPortConfig.GetAvailablePorts().ToList();
        string want = WindowsCommPortConfig.NormalizePortName(savedPort ?? "");
        if (!string.IsNullOrEmpty(want) &&
            !ports.Contains(want, StringComparer.OrdinalIgnoreCase) &&
            want.StartsWith("COM", StringComparison.OrdinalIgnoreCase))
        {
            ports.Add(want + NotDetectedSuffix);
        }

        foreach (string p in ports)
            ComPorts.Add(p);

        string? sel = null;
        for (int i = 0; i < ComPorts.Count; i++)
        {
            if (string.Equals(PortBase(ComPorts[i]), want, StringComparison.OrdinalIgnoreCase))
            {
                sel = ComPorts[i];
                break;
            }
        }
        if (sel == null && ComPorts.Count > 0)
            sel = ComPorts[0];
        SelectedComPort = sel;
    }

    private bool SaveAll()
    {
        var audio = new WindowsAudioConfig.Settings
        {
            OperatorSpeaker = SelectedPhonesOut?.MatchKey ?? "",
            OperatorMic = SelectedPhonesMic?.MatchKey ?? "",
            DigitalSpeaker = SelectedDigitalOut?.MatchKey ?? "",
            DigitalMic = SelectedDigitalIn?.MatchKey ?? "",
        };
        bool audioOk = WindowsAudioConfig.Save(audio);

        if (!string.IsNullOrEmpty(SelectedComPort))
            _comm.PortName = PortBase(SelectedComPort);
        if (BaudIndex >= 0 && BaudIndex < WindowsCommPortConfig.BaudRates.Length)
            _comm.BaudRateIndex = BaudIndex;
        _comm.Pin = PttViaPin ? 1 : 0;
        bool commOk = WindowsCommPortConfig.Save(_comm);
        return audioOk && commOk;
    }

    private void UpdateSetupLine()
    {
        var status = EvaluateLocalSetup();
        var parts = new List<string>();
        if (status.Missing.Count > 0)
            parts.Add("Missing: " + string.Join(", ", status.Missing));
        parts.AddRange(status.Warnings);
        SetupLine = string.Join("   ", parts);
    }

    /// <summary>Drop the " (not detected)" suffix before the name is written.</summary>
    private static string PortBase(string item)
    {
        string name = item ?? "";
        if (name.EndsWith(NotDetectedSuffix, StringComparison.OrdinalIgnoreCase))
            name = name[..^NotDetectedSuffix.Length];
        return WindowsCommPortConfig.NormalizePortName(name);
    }
}
