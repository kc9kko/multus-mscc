using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using MSCC.Avalonia.RemoteAudio;
using MSCC.Avalonia.ViewModels;

namespace MSCC.Avalonia.Views;

public partial class RemoteAfWindow : Window
{
    private MainViewModel? _vm;
    private bool _ready;

    public RemoteAfWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
        Closed += OnClosed;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        ScreenFit.CapToWorkingArea(this);
        _vm = DataContext as MainViewModel;
        if (_vm == null)
        {
            LogBox.Text = "No ViewModel.";
            return;
        }

        PlayDeviceCombo.Items.Clear();
        foreach (var d in RemoteAfEngine.PlayDevices)
            PlayDeviceCombo.Items.Add(new ComboBoxItem
            {
                Content = string.IsNullOrEmpty(d.HostApi) ? d.Name : $"{d.Name}  [{d.HostApi}]",
                Tag = d.Index
            });
        MicDeviceCombo.Items.Clear();
        foreach (var d in RemoteAfEngine.MicDevices)
            MicDeviceCombo.Items.Add(new ComboBoxItem
            {
                Content = string.IsNullOrEmpty(d.HostApi) ? d.Name : $"{d.Name}  [{d.HostApi}]",
                Tag = d.Index
            });

        PlayVolumeSlider.Value = _vm.RemotePlayVolume;
        MuteCheck.IsChecked = _vm.RemotePlayMute;
        EqEnableCheck.IsChecked = _vm.RemoteEqEnabled;
        EqLowSlider.Value = _vm.RemoteEqLowDb;
        EqMidSlider.Value = _vm.RemoteEqMidDb;
        EqHighSlider.Value = _vm.RemoteEqHighDb;

        _vm.RemoteAfLog += AppendLog;
        RefreshPath();
        _ready = true;
        ApplyEq();
        StatusText.Text = _vm.RemoteAf?.Status ?? "—";
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_vm != null)
            _vm.RemoteAfLog -= AppendLog;
        _vm = null;
    }

    public void RefreshPath()
    {
        if (_vm == null) return;
        bool digi = _vm.RemoteDigitalAudio;
        Title = digi ? "Remote Digital" : "Remote Phones";
        TitleBlock.Text = digi ? "REMOTE DIGITAL" : "REMOTE PHONES";
        RxHeading.Text = digi ? "DIGITAL RX (VAC)" : "PHONES RX";
        MicHeading.Text = digi ? "DIGITAL MIC TX (VAC)" : "EQ / MIC TX";
        VacHint.Text = digi
            ? "WSJT-X: Input = monitor of the RX device above, Output = the device whose monitor is the mic above (e.g. MSCC_Remote_RX / MSCC_Remote_TX)."
            : "";
        VacHint.IsVisible = digi;
        string? catFallback = OperatingSystem.IsWindows() ? null : KenwoodCatPort.ResolveLinuxCatPath();
        string catPort = _vm.RemoteCat?.PortName ?? catFallback ?? "(none)";
        bool catOpen = _vm.RemoteCat?.IsOpen == true;
        string catClosed = OperatingSystem.IsWindows()
            ? $"CAT: not open ({catPort}). Virtual COM pair needed for WSJT-X."
            : $"CAT: not open ({catPort}). tty0tty busy if local ms-sdr holds it.";
        CatHint.Text = !digi
            ? "CAT idle — tune and PTT in MSCC."
            : catOpen
                ? $"CAT: TS-2000 on {catPort}. Freq/mode/PTT → radio via 8888. " +
                  (_vm.RemoteCat!.PttPin switch
                  {
                      1 => "PTT: CAT or RTS.",
                      2 => "PTT: CAT or DTR.",
                      _ => "PTT: CAT (PIN=0 in comm-port.ini).",
                  })
                : catClosed;
        EqPanel.IsVisible = !digi;
        MuteCheck.Content = digi ? "Mute VAC play" : "Mute phones";
        MicVolumeSlider.IsEnabled = true;
        int micPct = digi ? _vm.RemoteDigitalMicVolume : _vm.RemoteMicVolume;
        MicVolumeSlider.Value = micPct;
        MicVolumeLabel.Text = micPct.ToString();
        if (_vm.RemoteAf != null)
            _vm.RemoteAf.MicVolume = micPct / 100f;

        bool was = _ready;
        _ready = false;
        PathPhones.IsChecked = !digi;
        PathDigital.IsChecked = digi;
        // Saved choice for this path (by name), else the path's defaults.
        SelectByTag(PlayDeviceCombo, _vm.ResolveRemotePlayDevice());
        SelectByTag(MicDeviceCombo, _vm.ResolveRemoteMicDevice());
        _ready = was;
    }

    private static void SelectByTag(ComboBox box, int tag)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is ComboBoxItem it && it.Tag is int t && t == tag)
            {
                box.SelectedIndex = i;
                return;
            }
        }
        // Do not fall back to item 0 (often Sound Blaster) — leave unmatched.
    }

    private void AppendLog(string msg)
    {
        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            LogBox.Text += msg + "\n";
            if (LogBox.Text.Length > 8000)
                LogBox.Text = LogBox.Text[^4000..];
            LogBox.CaretIndex = LogBox.Text.Length;   // keep the newest line in view
        });
    }

    private void Path_Changed(object? sender, RoutedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        bool digi = PathDigital.IsChecked == true;
        if (_vm.RemoteDigitalAudio == digi) return;
        _vm.RemoteDigitalAudio = digi;
    }

    private void PlayDevice_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        if (PlayDeviceCombo.SelectedItem is ComboBoxItem { Tag: int idx })
        {
            if (_vm.RemoteAf != null)
                _vm.RemoteAf.PlayDeviceIndex = idx;
            _vm.SaveRemoteDeviceChoice(play: true, idx);
            _vm.ApplyRemoteAfDevicesAndRestart("play device");
        }
    }

    private void MicDevice_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        if (MicDeviceCombo.SelectedItem is ComboBoxItem { Tag: int idx })
        {
            if (_vm.RemoteAf != null)
                _vm.RemoteAf.MicDeviceIndex = idx;
            _vm.SaveRemoteDeviceChoice(play: false, idx);
            _vm.ApplyRemoteAfDevicesAndRestart("mic device");
        }
    }

    private void PlayVolume_Changed(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        int v = (int)Math.Round(e.NewValue);
        _vm.RemotePlayVolume = v;
        PlayVolumeLabel.Text = v.ToString();
        if (_vm.RemoteAf != null)
            _vm.RemoteAf.PlayVolume = v / 100f;
    }

    private void MicVolume_Changed(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        int v = (int)Math.Round(e.NewValue);
        MicVolumeLabel.Text = v.ToString();
        if (_vm.RemoteAf != null)
            _vm.RemoteAf.MicVolume = v / 100f;
        if (_vm.RemoteDigitalAudio)
            _vm.RemoteDigitalMicVolume = v;
        else
            _vm.RemoteMicVolume = v;
    }

    private void Mute_Changed(object? sender, RoutedEventArgs e)
    {
        if (!_ready || _vm == null) return;
        bool m = MuteCheck.IsChecked == true;
        _vm.RemotePlayMute = m;
        if (_vm.RemoteAf != null)
            _vm.RemoteAf.PlayMuted = m;
    }

    private void Eq_Changed(object? sender, RoutedEventArgs e) => ApplyEq();
    private void EqSlider_Changed(object? sender, RangeBaseValueChangedEventArgs e) => ApplyEq();

    private void ApplyEq()
    {
        if (!_ready || _vm == null) return;
        _vm.RemoteEqEnabled = EqEnableCheck.IsChecked == true;
        _vm.RemoteEqLowDb = (float)EqLowSlider.Value;
        _vm.RemoteEqMidDb = (float)EqMidSlider.Value;
        _vm.RemoteEqHighDb = (float)EqHighSlider.Value;
        _vm.RemoteAf?.ApplyEq(_vm.RemoteEqEnabled, _vm.RemoteEqLowDb, _vm.RemoteEqMidDb, _vm.RemoteEqHighDb);
    }

    private void ResetEq_Click(object? sender, RoutedEventArgs e)
    {
        EqEnableCheck.IsChecked = false;
        EqLowSlider.Value = 0;
        EqMidSlider.Value = 0;
        EqHighSlider.Value = 0;
        ApplyEq();
    }
}
