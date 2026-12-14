using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MSCC.Core.Domain;
using MSCC.Wpf.ViewModels;

namespace MSCC.Wpf;

/// <summary>
/// Tuning knob window (Ron 2026-11-28). Drag round the knob or roll the wheel over it.
/// 100 steps per turn (3.6 degrees a step); each step = the client's STEP on the active VFO,
/// rounded like the spectrum wheel (lower digits go to 0 first). A fast spin multiplies the steps.
/// Steps are collected and sent every 30 ms so a fast spin does not flood the server.
/// </summary>
public partial class TuningKnobWindow : Window
{
    private const double DegreesPerStep = 3.6;
    private static TuningKnobWindow? _open;

    private readonly MainViewModel _vm;
    private readonly RotateTransform _spin = new(0, 100, 100);
    private readonly DispatcherTimer _sendTimer;
    private bool _dragging;
    private double _lastAngle;
    private double _carryDegrees;
    private DateTime _lastMove;
    private int _pendingSteps;
    private VfoState? _watched;

    /// <summary>KNOB button: opens the knob, or closes it when it is already open.</summary>
    public static void Toggle(Window owner, MainViewModel vm)
    {
        if (_open != null) { _open.Close(); return; }
        ShowFor(owner, vm);
    }

    public static void ShowFor(Window owner, MainViewModel vm)
    {
        if (_open != null)
        {
            if (_open.WindowState == WindowState.Minimized) _open.WindowState = WindowState.Normal;
            _open.Activate();
            return;
        }
        _open = new TuningKnobWindow(vm) { Owner = owner };
        _open.Show();
        vm.KnobVisible = true;
    }

    private TuningKnobWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BuildKnob();

        double l = SpectrumWaterfallSettings.KnobLeft, t = SpectrumWaterfallSettings.KnobTop;
        if (!double.IsNaN(l) && !double.IsNaN(t) &&
            l > SystemParameters.VirtualScreenLeft - 50 && l < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50 &&
            t > SystemParameters.VirtualScreenTop - 20 && t < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
        {
            Left = l; Top = t;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        _sendTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _sendTimer.Tick += (_, _) => FlushSteps();
        _sendTimer.Start();

        KnobCanvas.MouseLeftButtonDown += OnKnobDown;
        KnobCanvas.MouseMove += OnKnobMove;
        KnobCanvas.MouseLeftButtonUp += OnKnobUp;
        KnobCanvas.LostMouseCapture += (_, _) => _dragging = false;
        KnobCanvas.MouseWheel += OnKnobWheel;

        _vm.PropertyChanged += OnVmChanged;
        _vm.RadioState.PropertyChanged += OnRadioStateChanged;
        WatchActiveVfo();
        Closed += (_, _) =>
        {
            _sendTimer.Stop();
            FlushSteps();
            _vm.PropertyChanged -= OnVmChanged;
            _vm.RadioState.PropertyChanged -= OnRadioStateChanged;
            if (_watched != null) _watched.PropertyChanged -= OnVfoChanged;
            SpectrumWaterfallSettings.KnobLeft = Left;
            SpectrumWaterfallSettings.KnobTop = Top;
            SpectrumWaterfallSettings.Save();
            _open = null;
            _vm.KnobVisible = false;   // X, KNOB again or main window closing: bar off
        };
    }

    // ── drawing ──────────────────────────────────────────────────────────────

    private void BuildKnob()
    {
        var c = KnobCanvas;
        // Outer skirt with tick marks
        c.Children.Add(Circle(100, 100, 98, new SolidColorBrush(Color.FromRgb(0x0E, 0x10, 0x12)), Brushes.Black, 1));
        for (int i = 0; i < 60; i++)
        {
            double a = i * 6 * Math.PI / 180;
            double r1 = 92, r2 = i % 5 == 0 ? 84 : 88;
            c.Children.Add(new Line
            {
                X1 = 100 + r1 * Math.Sin(a), Y1 = 100 - r1 * Math.Cos(a),
                X2 = 100 + r2 * Math.Sin(a), Y2 = 100 - r2 * Math.Cos(a),
                Stroke = new SolidColorBrush(Color.FromArgb(0xA0, 0xC8, 0xC8, 0xC8)),
                StrokeThickness = i % 5 == 0 ? 1.6 : 0.8,
                IsHitTestVisible = false,
            });
        }

        // Turning part: rubber ring, finger dimples, metal cap, dot
        var turning = new Canvas { Width = 200, Height = 200, RenderTransform = _spin, IsHitTestVisible = false };
        var rubber = new RadialGradientBrush { GradientOrigin = new Point(0.4, 0.35) };
        rubber.GradientStops.Add(new GradientStop(Color.FromRgb(0x3A, 0x3D, 0x42), 0));
        rubber.GradientStops.Add(new GradientStop(Color.FromRgb(0x15, 0x16, 0x18), 1));
        turning.Children.Add(Circle(100, 100, 80, rubber, Brushes.Black, 1.5));
        for (int i = 0; i < 24; i++)
        {
            double a = i * 15 * Math.PI / 180;
            turning.Children.Add(Circle(100 + 74 * Math.Sin(a), 100 - 74 * Math.Cos(a), 2.2,
                new SolidColorBrush(Color.FromRgb(0x0A, 0x0A, 0x0B)), null, 0));
        }
        var cap = new LinearGradientBrush(Color.FromRgb(0x9A, 0xA2, 0xAC), Color.FromRgb(0x3A, 0x40, 0x48), 60);
        turning.Children.Add(Circle(100, 100, 56, cap, new SolidColorBrush(Color.FromRgb(0x20, 0x22, 0x26)), 1.5));
        var capShine = new RadialGradientBrush { GradientOrigin = new Point(0.35, 0.3) };
        capShine.GradientStops.Add(new GradientStop(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF), 0));
        capShine.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.7));
        turning.Children.Add(Circle(100, 100, 56, capShine, null, 0));
        // Finger dimple on the cap (the indicator)
        var dimple = new RadialGradientBrush { GradientOrigin = new Point(0.6, 0.65) };
        dimple.GradientStops.Add(new GradientStop(Color.FromRgb(0x4A, 0x50, 0x58), 0));
        dimple.GradientStops.Add(new GradientStop(Color.FromRgb(0x22, 0x25, 0x2A), 1));
        turning.Children.Add(Circle(100, 62, 11, dimple, new SolidColorBrush(Color.FromRgb(0x18, 0x1A, 0x1D)), 1));
        turning.Children.Add(Circle(100, 28, 3.2, new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x2A)), null, 0));
        c.Children.Add(turning);
    }

    private static Ellipse Circle(double cx, double cy, double r, Brush? fill, Brush? stroke, double thick)
    {
        var e = new Ellipse { Width = 2 * r, Height = 2 * r, Fill = fill, Stroke = stroke, StrokeThickness = thick, IsHitTestVisible = false };
        Canvas.SetLeft(e, cx - r);
        Canvas.SetTop(e, cy - r);
        return e;
    }

    // ── input ────────────────────────────────────────────────────────────────

    private double AngleAt(MouseEventArgs e)
    {
        Point p = e.GetPosition(KnobCanvas);
        return Math.Atan2(p.X - 100, 100 - p.Y) * 180 / Math.PI;   // 0 = top, clockwise positive
    }

    private void OnKnobDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _lastAngle = AngleAt(e);
        _lastMove = DateTime.UtcNow;
        _carryDegrees = 0;
        KnobCanvas.CaptureMouse();
        e.Handled = true;
    }

    private void OnKnobMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        double a = AngleAt(e);
        double d = a - _lastAngle;
        if (d > 180) d -= 360;
        if (d < -180) d += 360;
        _lastAngle = a;

        DateTime now = DateTime.UtcNow;
        double secs = Math.Max(0.001, (now - _lastMove).TotalSeconds);
        _lastMove = now;
        double speed = Math.Abs(d) / secs;          // degrees per second
        int accel = speed > 1440 ? 10 : speed > 720 ? 5 : speed > 360 ? 2 : 1;

        _spin.Angle = (_spin.Angle + d) % 360;
        _carryDegrees += d;
        int steps = (int)(_carryDegrees / DegreesPerStep);
        if (steps != 0)
        {
            _carryDegrees -= steps * DegreesPerStep;
            _pendingSteps += steps * accel;
        }
    }

    private void OnKnobUp(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        KnobCanvas.ReleaseMouseCapture();
        FlushSteps();
    }

    private void OnKnobWheel(object sender, MouseWheelEventArgs e)
    {
        int steps = e.Delta > 0 ? 1 : -1;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) steps *= 10;
        _spin.Angle = (_spin.Angle + steps * DegreesPerStep) % 360;
        _pendingSteps += steps;
        e.Handled = true;
    }

    private void FlushSteps()
    {
        int steps = _pendingSteps;
        if (steps == 0) return;
        _pendingSteps = 0;
        var vfo = _vm.RadioState.ActiveVfo;
        if (vfo == null || vfo.FrequencyHz <= 0) return;
        long stepHz = _vm.GetCurrentStepHz();
        long current = vfo.FrequencyHz;
        long baseFreq = stepHz > 0 ? current - (current % stepHz) : current;
        // As the spectrum wheel: going down from an unrounded frequency, the rounding is the first step.
        if (steps < 0 && baseFreq != current) steps++;
        long newFreq = Math.Max(0, baseFreq + steps * stepHz);
        if (newFreq != current)
            _vm.SetVfoFrequency(vfo, newFreq);
    }

    // ── display ──────────────────────────────────────────────────────────────

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.StepLabel)) UpdateText();
    }

    private void OnRadioStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RadioState.ActiveVfo)) Dispatcher.BeginInvoke(WatchActiveVfo);
    }

    private void WatchActiveVfo()
    {
        if (_watched != null) _watched.PropertyChanged -= OnVfoChanged;
        _watched = _vm.RadioState.ActiveVfo;
        if (_watched != null) _watched.PropertyChanged += OnVfoChanged;
        UpdateText();
    }

    private void OnVfoChanged(object? sender, PropertyChangedEventArgs e) => Dispatcher.BeginInvoke(UpdateText);

    private void UpdateText()
    {
        var vfo = _vm.RadioState.ActiveVfo;
        bool isB = ReferenceEquals(vfo, _vm.RadioState.VfoB);
        VfoLabel.Text = isB ? "VFO B" : "VFO A";
        if (vfo != null)
        {
            FreqMain.Text = vfo.FrequencyMhzKhzDisplay;
            FreqHz.Text = vfo.FrequencyHzDisplay;
        }
        StepText.Text = "STEP " + _vm.StepLabel + "   (wheel: 1 step, Ctrl = 10)";
    }
}
