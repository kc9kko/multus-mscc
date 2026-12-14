using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MSCC.Avalonia.Services;
using MSCC.Avalonia.ViewModels;

namespace MSCC.Avalonia.Views;

/// <summary>
/// macOS "Init MSCC": the mscc-init wizard as a window. Writes the same ~/.local/mscc/*.ini files.
/// Built in code (no .axaml) so it stays out of the shared Windows / Linux views.
/// </summary>
internal sealed class MacInitWindow : Window
{
    private readonly MainViewModel? _vm;
    private readonly MacHostConfig.Settings _s;
    private readonly TextBox _serial = new() { Width = 220 };
    private readonly CheckBox _mkii = new() { Content = "Proficio MKII transceiver (not a legacy Proficio)" };
    private readonly CheckBox _keyer = new() { Content = "Proficio MKII keyer installed" };
    private readonly ComboBox _cat = new() { Width = 360 };
    private readonly ComboBox _pin = new() { Width = 360 };
    private readonly ComboBox _opSpeaker = new() { Width = 360 };
    private readonly ComboBox _opMic = new() { Width = 360 };
    private readonly ComboBox _digSpeaker = new() { Width = 360 };
    private readonly ComboBox _digMic = new() { Width = 360 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 11 };

    private List<string> _ports = new();
    private List<string> _outs = new();
    private List<string> _ins = new();

    public MacInitWindow(MainViewModel? vm)
    {
        _vm = vm;
        _s = MacHostConfig.Load();
        Title = "Init MSCC";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this.Bind(BackgroundProperty, this.GetResourceObservable("UiWindowBackgroundBrush"));
        this.Bind(ForegroundProperty, this.GetResourceObservable("UiFaceTextBrush"));

        _pin.ItemsSource = new[]
        {
            "0 = none (CAT only, no pin PTT)",
            "1 = CTS (digital app asserts RTS on the other end)",
            "2 = DCD",
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("150,*"),
            RowSpacing = 8,
            ColumnSpacing = 8,
        };
        int row = 0;
        void AddRow(string label, Control c)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var t = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            Grid.SetRow(t, row); Grid.SetColumn(t, 0);
            Grid.SetRow(c, row); Grid.SetColumn(c, 1);
            grid.Children.Add(t); grid.Children.Add(c);
            row++;
        }

        var findSerial = new Button { Content = "Find radio", Margin = new Thickness(8, 0, 0, 0) };
        findSerial.Click += (_, _) => FindSerial();
        var serialRow = new StackPanel { Orientation = Orientation.Horizontal };
        serialRow.Children.Add(_serial);
        serialRow.Children.Add(findSerial);

        AddRow("Radio USB serial", serialRow);
        AddRow("Radio", _mkii);
        AddRow("Keyer", _keyer);
        AddRow("Kenwood CAT port", _cat);
        AddRow("PTT pin sense", _pin);
        AddRow("Phones speaker", _opSpeaker);
        AddRow("Phones mic", _opMic);
        AddRow("Digital out", _digSpeaker);
        AddRow("Digital in", _digMic);

        _cat.SelectionChanged += (_, _) =>
        {
            bool pty = SelectedPort() == MacHostConfig.Pty;
            _pin.IsEnabled = !pty;
            if (pty) _pin.SelectedIndex = 0;
        };

        var rescan = new Button { Content = "Rescan devices" };
        rescan.Click += (_, _) => { Populate(keepSelection: true); _status.Text = "Devices rescanned."; };
        var openCfg = new Button { Content = "Open config folder" };
        openCfg.Click += (_, _) => MacHostConfig.OpenInFinder(MacHostConfig.ConfigDir);
        var save = new Button { Content = "Save", IsDefault = true, MinWidth = 90 };
        save.Click += (_, _) => Save();
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 90 };
        close.Click += (_, _) => Close();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(rescan);
        buttons.Children.Add(openCfg);
        buttons.Children.Add(save);
        buttons.Children.Add(close);

        var root = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        root.Children.Add(new TextBlock { Text = "INIT MSCC", FontSize = 15, FontWeight = FontWeight.Bold });
        root.Children.Add(new TextBlock
        {
            Text = "Writes the radio host files in " + MacHostConfig.ConfigDir + " (same files as mscc-init). " +
                   "PTY gives digital apps a Kenwood TS-2000 port at ~/ms-sdr-cat. Use BlackHole 2ch for Digital out / in.",
            TextWrapping = TextWrapping.Wrap, FontSize = 11, Opacity = 0.8,
        });
        root.Children.Add(grid);
        root.Children.Add(_status);
        root.Children.Add(buttons);
        Content = root;

        _serial.Text = _s.SerialNumber;
        _mkii.IsChecked = _s.ProficioMkii;
        _keyer.IsChecked = _s.KeyerInstalled;
        Populate(keepSelection: false);
        if (_s.SerialNumber is "" or "UNKNOWN")
            FindSerial();
    }

    private void FindSerial()
    {
        string? sn = MacHostConfig.FindRadioSerial();
        if (sn == null)
            _status.Text = "No Multus radio found on USB. You can still save CAT and audio settings.";
        else if (sn.Length == 0)
            _status.Text = "Multus radio found on USB, but it reports no serial number.";
        else
        {
            _serial.Text = sn;
            _status.Text = "Multus radio found on USB: serial " + sn;
        }
    }

    private string SelectedPort() =>
        _cat.SelectedIndex >= 0 && _cat.SelectedIndex < _ports.Count ? _ports[_cat.SelectedIndex] : MacHostConfig.Pty;

    private static string Pick(ComboBox box, List<string> names) =>
        box.SelectedIndex >= 0 && box.SelectedIndex < names.Count ? names[box.SelectedIndex] : "";

    private void Populate(bool keepSelection)
    {
        string port = keepSelection ? SelectedPort() : _s.CatPort;
        int pin = keepSelection ? Math.Max(0, _pin.SelectedIndex) : _s.Pin;
        string ops = keepSelection ? Pick(_opSpeaker, _outs) : _s.OperatorSpeaker;
        string opm = keepSelection ? Pick(_opMic, _ins) : _s.OperatorMic;
        string dgs = keepSelection ? Pick(_digSpeaker, _outs) : _s.DigitalSpeaker;
        string dgm = keepSelection ? Pick(_digMic, _ins) : _s.DigitalMic;

        _ports = MacHostConfig.SerialPorts();
        if (!string.IsNullOrWhiteSpace(port) && !_ports.Contains(port))
            _ports.Add(port);   // keep a saved port that is unplugged right now
        _cat.ItemsSource = _ports.Select(p => p == MacHostConfig.Pty ? "PTY  (digital apps use ~/ms-sdr-cat)" : p).ToList();
        _cat.SelectedIndex = Math.Max(0, _ports.IndexOf(port));
        _pin.SelectedIndex = Math.Clamp(pin, 0, 2);

        var devices = MacHostConfig.AudioDevices(out string err);
        _outs = devices.Where(d => d.OutCh > 0).Select(d => d.Name).Distinct().ToList();
        _ins = devices.Where(d => d.InCh > 0).Select(d => d.Name).Distinct().ToList();
        if (err.Length > 0)
            _status.Text = "PortAudio: " + err + "  (brew install portaudio, or use the signed MSCC-AV.app)";

        Fill(_opSpeaker, _outs, ops, null);
        Fill(_opMic, _ins, opm, null);
        Fill(_digSpeaker, _outs, dgs, "BlackHole");
        Fill(_digMic, _ins, dgm, "BlackHole");
    }

    /// <summary>Select the saved name (matched like the servers do: ini name = text before "("), else a hint, else the first.</summary>
    private static void Fill(ComboBox box, List<string> names, string saved, string? prefer)
    {
        box.ItemsSource = names.Select(n => n.Contains("Multus", StringComparison.OrdinalIgnoreCase)
                                            || n.Contains("Proficio", StringComparison.OrdinalIgnoreCase)
            ? n + "   ← radio I/Q (not phones)" : n).ToList();
        int i = -1;
        if (!string.IsNullOrWhiteSpace(saved))
            i = names.FindIndex(n => MacHostConfig.IniDeviceName(n).Equals(saved.Trim(), StringComparison.Ordinal));
        if (i < 0 && prefer != null)
            i = names.FindIndex(n => n.Contains(prefer, StringComparison.OrdinalIgnoreCase));
        if (i < 0 && names.Count > 0 && prefer == null)
            i = 0;
        box.SelectedIndex = i;
    }

    private void Save()
    {
        _s.SerialNumber = string.IsNullOrWhiteSpace(_serial.Text) ? "UNKNOWN" : _serial.Text.Trim();
        _s.ProficioMkii = _mkii.IsChecked == true;
        _s.KeyerInstalled = _keyer.IsChecked == true;
        _s.CatPort = SelectedPort();
        _s.Pin = Math.Max(0, _pin.SelectedIndex);
        _s.OperatorSpeaker = Pick(_opSpeaker, _outs);
        _s.OperatorMic = Pick(_opMic, _ins);
        _s.DigitalSpeaker = Pick(_digSpeaker, _outs);
        _s.DigitalMic = Pick(_digMic, _ins);
        try
        {
            var lines = MacHostConfig.Save(_s);
            LocalServerLauncher.RefreshHostIniCopyOnMac();
            if (_vm != null)
            {
                foreach (string l in lines) _vm.AppendLog("Init MSCC: " + l);
                if (_vm.RefreshHostAudioCommand.CanExecute(null))
                    _vm.RefreshHostAudioCommand.Execute(null);
            }
            bool running = MacHostConfig.Servers().Any(x => x.Running);
            _status.Text = "Saved " + lines.Count + " files to " + MacHostConfig.ConfigDir + "." +
                           (running ? " Restart the servers to use them (untick and tick Launch, or ~/mscc/mscc.sh restart)." : "");
        }
        catch (Exception ex)
        {
            _status.Text = "Save failed: " + ex.Message;
        }
    }
}
