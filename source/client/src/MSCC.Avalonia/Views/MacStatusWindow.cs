using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using MSCC.Avalonia.Services;
using MSCC.Avalonia.ViewModels;

namespace MSCC.Avalonia.Views;

/// <summary>
/// macOS "Server Status &amp; Log": which PortAudio library MSCC-AV loaded, whether ms-sdr,
/// sdrcore-recv and sdrcore-trans are running (pid and start time), refreshed every 2 s,
/// and the PortAudio / Launch / Init lines from the app log (which keeps them even after
/// the 800-line debug log has scrolled them away).
/// </summary>
internal sealed class MacStatusWindow : Window
{
    private readonly MainViewModel? _vm;
    private readonly TextBlock _checked = new() { FontSize = 11, Opacity = 0.8 };
    private readonly TextBlock _portAudio = new() { TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Menlo, Monaco, monospace"), FontSize = 12 };
    private readonly StackPanel _servers = new() { Spacing = 4 };
    private readonly TextBox _log = new()
    {
        IsReadOnly = true,
        AcceptsReturn = true,
        TextWrapping = TextWrapping.NoWrap,
        FontFamily = new FontFamily("Menlo, Monaco, monospace"),
        FontSize = 11,
        Height = 220,
    };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public MacStatusWindow(MainViewModel? vm)
    {
        _vm = vm;
        Title = "MSCC Server Status & Log";
        Width = 760;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this.Bind(BackgroundProperty, this.GetResourceObservable("UiWindowBackgroundBrush"));
        this.Bind(ForegroundProperty, this.GetResourceObservable("UiFaceTextBrush"));

        Button B(string text, Action a)
        {
            var b = new Button { Content = text };
            b.Click += (_, _) => a();
            return b;
        }
        var buttons = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var b in new[]
                 {
                     B("Refresh", Refresh),
                     B("Open config folder", () => MacHostConfig.OpenInFinder(MacHostConfig.ConfigDir)),
                     B("Open server logs", () => MacHostConfig.OpenInFinder(MacHostConfig.ServerLogDir)),
                     B("Close", Close),
                 })
        {
            b.Margin = new Thickness(0, 0, 8, 0);
            buttons.Children.Add(b);
        }

        var root = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        root.Children.Add(new TextBlock { Text = "SERVER STATUS", FontSize = 15, FontWeight = FontWeight.Bold });
        root.Children.Add(_checked);
        root.Children.Add(new TextBlock { Text = "PortAudio", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 6, 0, 0) });
        root.Children.Add(_portAudio);
        root.Children.Add(new TextBlock { Text = "Servers", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 6, 0, 0) });
        root.Children.Add(_servers);
        root.Children.Add(new TextBlock
        {
            Text = "Config: " + MacHostConfig.ConfigDir + "    Server logs: " + MacHostConfig.ServerLogDir +
                   " and ~/ms-sdr.log, ~/sdrcore-recv.log, ~/sdrcore-trans.log",
            FontSize = 11, Opacity = 0.8, TextWrapping = TextWrapping.Wrap,
        });
        root.Children.Add(new TextBlock { Text = "Log (PortAudio, Launch, Init MSCC lines)", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 6, 0, 0) });
        root.Children.Add(_log);
        root.Children.Add(buttons);
        Content = root;

        _timer.Tick += (_, _) => Refresh();
        Opened += (_, _) => { Refresh(); _timer.Start(); };
        Closed += (_, _) => _timer.Stop();
    }

    private void Refresh()
    {
        _checked.Text = "Checked " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        string path = MacHostConfig.PortAudioPath(out string err);
        _portAudio.Text = path.Length > 0
            ? "PortAudio: " + path + (path.Contains(".app/Contents/MacOS/", StringComparison.Ordinal) ? "   (bundled in MSCC-AV.app)" : "")
            : "PortAudio: not loaded" + (err.Length > 0 ? " - " + err : "");

        _servers.Children.Clear();
        foreach (var s in MacHostConfig.Servers())
        {
            var dot = new TextBlock
            {
                Text = "●",
                Foreground = s.Running ? Brushes.LimeGreen : Brushes.OrangeRed,
                Width = 18,
                VerticalAlignment = VerticalAlignment.Center,
            };
            string when = s.Started is { } t ? "started " + t.ToString("yyyy-MM-dd HH:mm:ss") : "";
            var text = new TextBlock
            {
                Text = s.Running ? $"{s.Name,-14} running   pid {s.Pid,-7} {when}" : $"{s.Name,-14} stopped",
                FontFamily = new FontFamily("Menlo, Monaco, monospace"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(dot);
            line.Children.Add(text);
            _servers.Children.Add(line);
        }

        if (_vm != null)
        {
            List<string> lines;
            lock (_vm.MacKeptLogLines)
                lines = _vm.MacKeptLogLines.TakeLast(200).ToList();
            string text = string.Join("\n", lines);
            if (text != _log.Text)
            {
                _log.Text = text;
                _log.CaretIndex = text.Length;
            }
        }
    }
}
