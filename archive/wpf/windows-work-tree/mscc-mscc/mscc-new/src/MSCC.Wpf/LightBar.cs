using System.Windows;

namespace MSCC.Wpf;

/// <summary>
/// Light-bar rule (2026-11-29, port of Stew's Avalonia cmd-120): the bar under a light-bar button
/// means "this button shows a state that stays after you let go". Buttons that only act once
/// (copy, save, reset, step a value) set <c>wpf:LightBar.NoBar="True"</c>; MsccGoldButtonStyle then
/// hides the bar and centres the text. A button must never have NoBar and a lit-state trigger.
/// </summary>
public static class LightBar
{
    public static readonly DependencyProperty NoBarProperty = DependencyProperty.RegisterAttached(
        "NoBar", typeof(bool), typeof(LightBar), new FrameworkPropertyMetadata(false));

    public static bool GetNoBar(DependencyObject d) => (bool)d.GetValue(NoBarProperty);

    public static void SetNoBar(DependencyObject d, bool value) => d.SetValue(NoBarProperty, value);
}
