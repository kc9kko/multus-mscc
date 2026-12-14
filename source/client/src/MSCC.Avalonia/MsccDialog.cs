using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;

namespace MSCC.Avalonia;

/// <summary>Simple owner-centered Yes/No/Cancel dialogs (WPF MessageBox stand-in).</summary>
internal static class MsccDialog
{
    /// <summary>
    /// Tests supply a stand-in so no window opens. Production leaves this null.
    /// Assigned here so the field is not an unused-null warning; tests replace it by reflection.
    /// </summary>
    internal static Func<string, string, Task>? AlertNonModalForTest = null;

    public enum Result
    {
        Cancel = 0,
        No = 1,
        Yes = 2,
        Ok = 3
    }

    public static Task AlertAsync(string message, string title = "MSCC")
        => ShowAsync(title, message, ok: true).ContinueWith(_ => { });

    /// <summary>
    /// Same window as <see cref="AlertAsync"/>, owned by the main window, but not modal.
    /// Completes when the window closes (OK, Esc, or X).
    /// </summary>
    public static async Task AlertNonModalAsync(string message, string title)
    {
        if (AlertNonModalForTest != null)
        {
            await AlertNonModalForTest(message, title).ConfigureAwait(true);
            return;
        }

        await ShowAsync(title, message, ok: true, modal: false).ConfigureAwait(true);
    }

    public static async Task<bool> ConfirmAsync(string message, string title = "MSCC")
        => await ShowAsync(title, message, yesNo: true) == Result.Yes;

    /// <summary>Yes / No; closing the window with its X gives Cancel.</summary>
    public static Task<Result> YesNoAsync(string message, string title = "MSCC")
        => ShowAsync(title, message, yesNo: true);

    private static IBrush FaceBrush(string key, string fallback)
    {
        if (Application.Current?.TryGetResource(key, null, out var value) == true && value is IBrush brush)
            return brush;
        return new SolidColorBrush(Color.Parse(fallback));
    }

    public static Task<Result> YesNoCancelAsync(string message, string title = "MSCC")
        => ShowAsync(title, message, yesNoCancel: true);

    /// <summary>
    /// Three captions. The first is the default (Result.Yes), the second is Result.No,
    /// and the third or the window X is Result.Cancel.
    /// </summary>
    public static Task<Result> ChooseAsync(string message, string title, string yes, string no, string cancel)
        => ShowAsync(title, message, yesNoCancel: true, yesCaption: yes, noCaption: no, cancelCaption: cancel);

    public static async Task<bool> OkCancelAsync(string message, string title = "MSCC")
        => await ShowAsync(title, message, okCancel: true) == Result.Ok;

    /// <summary>OK returns the typed text. Cancel, Esc, or the window X returns null.</summary>
    public static async Task<string?> PromptAsync(string message, string title = "MSCC", string initial = "")
    {
        var owner = Owner();
        string? result = null;

        var win = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false,
            Background = new SolidColorBrush(Color.Parse("#FF2B2B2B")),
        };

        var text = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Foreground = FaceBrush("UiInputTextBrush", "#FFFFFFFF"),
            FontSize = 13,
            Margin = new Thickness(16, 16, 16, 8),
        };

        var box = new TextBox
        {
            Text = initial ?? "",
            Margin = new Thickness(16, 0, 16, 0),
            Background = FaceBrush("UiInputFillBrush", "#FF1E1E1E"),
            Foreground = FaceBrush("UiInputTextBrush", "#FFFFFFFF"),
            BorderBrush = FaceBrush("UiInputBorderBrush", "#FF888888"),
            CaretBrush = FaceBrush("UiInputTextBrush", "#FFFFFFFF"),
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(16, 8, 16, 16),
        };

        var ok = new Button
        {
            Content = "OK",
            MinWidth = 80,
            Height = 28,
            IsDefault = true,
        };
        ok.Classes.Add("mscc-bar");
        ok.Classes.Add("mscc-nobar");
        ok.Click += (_, _) =>
        {
            result = box.Text ?? "";
            win.Close();
        };

        var cancel = new Button
        {
            Content = "Cancel",
            MinWidth = 80,
            Height = 28,
            IsCancel = true,
        };
        cancel.Classes.Add("mscc-bar");
        cancel.Classes.Add("mscc-nobar");
        cancel.Click += (_, _) => win.Close();

        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        win.Content = new StackPanel { Children = { text, box, buttons } };
        win.Opened += (_, _) => box.Focus();

        if (owner != null)
            await win.ShowDialog(owner);
        else
        {
            win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            win.Closed += (_, _) => tcs.TrySetResult();
            win.Show();
            await tcs.Task.ConfigureAwait(true);
        }

        return result;
    }

    private static async Task<Result> ShowAsync(
        string title,
        string message,
        bool ok = false,
        bool yesNo = false,
        bool yesNoCancel = false,
        bool okCancel = false,
        string? yesCaption = null,
        string? noCaption = null,
        string? cancelCaption = null,
        bool modal = true)
    {
        var owner = Owner();
        var chosen = Result.Cancel;

        var win = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false,
            Background = new SolidColorBrush(Color.Parse("#FF2B2B2B")),
        };

        var text = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Foreground = FaceBrush("UiInputTextBrush", "#FFFFFFFF"),
            FontSize = 13,
            Margin = new Thickness(16, 16, 16, 8),
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(16, 8, 16, 16),
        };

        Button Add(string caption, Result result, bool isDefault = false, bool isCancel = false)
        {
            var b = new Button
            {
                Content = caption,
                MinWidth = 80,
                Height = 28,
                IsDefault = isDefault,
                IsCancel = isCancel,
            };
            b.Classes.Add("mscc-bar");
            b.Classes.Add("mscc-nobar");
            b.Click += (_, _) =>
            {
                chosen = result;
                win.Close();
            };
            buttons.Children.Add(b);
            return b;
        }

        if (ok)
            Add("OK", Result.Ok, isDefault: true, isCancel: true);
        else if (okCancel)
        {
            Add("OK", Result.Ok, isDefault: true);
            Add("Cancel", Result.Cancel, isCancel: true);
        }
        else if (yesNoCancel)
        {
            Add(yesCaption ?? "Yes", Result.Yes, isDefault: true);
            Add(noCaption ?? "No", Result.No);
            Add(cancelCaption ?? "Cancel", Result.Cancel, isCancel: true);
        }
        else
        {
            Add("Yes", Result.Yes, isDefault: true);
            Add("No", Result.No, isCancel: true);
        }

        win.Content = new StackPanel { Children = { text, buttons } };

        if (owner != null && modal)
            await win.ShowDialog(owner);
        else
        {
            if (owner == null)
                win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (owner != null)
                win.Show(owner);
            else
                win.Show();
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            win.Closed += (_, _) => tcs.TrySetResult();
            await tcs.Task.ConfigureAwait(true);
        }

        return chosen;
    }

    private static Window? Owner()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desk)
            return desk.MainWindow;
        return null;
    }
}
