using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using MSCC.Avalonia.Services;
using MSCC.Avalonia.ViewModels;
using MSCC.Avalonia.Views;

namespace MSCC.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        // macOS app menu title and "Quit" item use Application.Name (it showed "Avalonia Application").
        if (OperatingSystem.IsMacOS())
        {
            Name = "MSCC-AV";
            // Must be set here, as App.axaml would: Avalonia reads the app menu once at startup and
            // builds its default ("About Avalonia") when none is set yet. Set later, it was ignored.
            BuildMacAppMenu();
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        AppDataMigration.RunOnce();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (OperatingSystem.IsWindows())
            {
                // Stay alive with no real main window until the first-launch question
                // and the seeder have finished. The view model reads the config folder.
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var holder = new Window
                {
                    Title = "MSCC-AV",
                    Width = 1,
                    Height = 1,
                    Opacity = 0,
                    ShowInTaskbar = true,
                    ShowActivated = false,
                    CanResize = false,
                    WindowStartupLocation = WindowStartupLocation.Manual,
                };
                desktop.MainWindow = holder;
                Dispatcher.UIThread.Post(() =>
                {
                    if (!OperatingSystem.IsWindows())
                        return;
                    _ = FinishWindowsStartupAsync(desktop, holder);
                });
            }
            else
            {
                // Closing the main window ends the app even if a side window (Remote) is open.
                desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
                desktop.MainWindow = new MainWindow
                {
                    DataContext = new MainViewModel(),
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// macOS: the MSCC items in the MSCC-AV app menu (the bold menu next to the Apple menu).
    /// Avalonia adds its own Hide / Quit items after these.
    /// </summary>
    private void BuildMacAppMenu()
    {
        // The main window does not exist yet; each item finds it when clicked.
        NativeMenuItem Item(string header, Action<MainWindow> action)
        {
            var item = new NativeMenuItem(header);
            item.Click += (_, _) =>
            {
                if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: MainWindow w })
                    action(w);
            };
            return item;
        }

        var menu = new NativeMenu();
        menu.Items.Add(Item("Init MSCC…", w => w.ShowMacInit()));
        menu.Items.Add(Item("Server Status and Log…", w => w.ShowMacStatus()));
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(Item("Open Config Folder", _ => MacHostConfig.OpenInFinder(MacHostConfig.ConfigDir)));
        menu.Items.Add(Item("Open Server Logs Folder", _ => MacHostConfig.OpenInFinder(MacHostConfig.ServerLogDir)));
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(Item("Show Debug Log", w => w.ShowMacDebugLog()));
        NativeMenu.SetMenu(this, menu);
    }

    /// <summary>
    /// Dialog, then copy, then seed, then the main window. The dispatcher is already pumping.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static async Task FinishWindowsStartupAsync(
        IClassicDesktopStyleApplicationLifetime desktop,
        Window holder)
    {
        try
        {
            var screen = holder.Screens?.Primary;
            if (screen != null)
            {
                var area = screen.WorkingArea;
                holder.Position = new PixelPoint(area.X + (area.Width / 2), area.Y + (area.Height / 2));
            }
        }
        catch
        {
            // The question still has an owner.
        }

        try
        {
            await PrepareWindowsConfigAsync().ConfigureAwait(true);
        }
        catch
        {
            // Never stop startup.
        }

        var main = new MainWindow
        {
            DataContext = new MainViewModel(),
        };
        desktop.MainWindow = main;
        main.Show();
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        try { holder.Close(); } catch { /* holder already closed */ }
        WindowsConfigSeeder.FlushPendingLog();
    }

    /// <summary>
    /// One question when older settings exist, then the seeder. Asked once.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static async Task PrepareWindowsConfigAsync()
    {
        bool asked = false;
        try
        {
            string serverDir = WindowsAudioConfig.ConfigDirectory;
            if (WindowsSettingsMigration.ShouldOffer(serverDir, WindowsSettingsMigration.LegacyServerDirectory))
            {
                asked = true;
                var answer = await MsccDialog.YesNoAsync(
                    "Found existing MSCC settings and calibration on this PC. Copy them to MSCC-AV so you do not have to recalibrate?",
                    "MSCC-AV").ConfigureAwait(true);

                WindowsSettingsMigration.Result? copy = null;
                if (answer == MsccDialog.Result.Yes)
                {
                    copy = WindowsSettingsMigration.Run(
                        WindowsSettingsMigration.LegacyServerDirectory,
                        WindowsSettingsMigration.LegacyClientDirectory,
                        serverDir,
                        WindowsSettingsMigration.ClientDirectoryFor(serverDir));
                    if (copy.Errors.Count > 0)
                    {
                        string more = copy.Errors.Count > 1
                            ? $" {copy.Errors.Count - 1} more files also failed."
                            : "";
                        await MsccDialog.AlertAsync(
                            $"Could not copy {copy.Errors[0].FileName}.{more} MSCC-AV will continue with defaults for what is missing.",
                            "MSCC-AV").ConfigureAwait(true);
                    }
                }

                string answerWord = answer == MsccDialog.Result.Yes ? "Yes" : "No";
                int copied = copy?.Copied.Count ?? 0;
                int skipped = copy?.Skipped.Count ?? 0;
                int errors = copy?.Errors.Count ?? 0;
                string names = copy == null ? "" : string.Join(", ", copy.Errors.ConvertAll(e => e.FileName));
                WindowsConfigSeeder.Note(
                    $"Settings copy: answer={answerWord} copied={copied} skipped={skipped} errors={errors}"
                    + (errors > 0 ? " files=" + names : ""));
            }
        }
        catch
        {
            WindowsConfigSeeder.Note("Settings copy failed.");
        }

        SeedWindowsConfig();

        if (!asked)
            return;

        try
        {
            string serverDir = WindowsAudioConfig.ConfigDirectory;
            Directory.CreateDirectory(serverDir);
            string flag = Path.Combine(serverDir, WindowsConfigSeeder.SeedCompleteFlag);
            if (!File.Exists(flag))
                File.WriteAllText(flag, "Asked once.\n");
        }
        catch
        {
            // Never stop startup. The question is not repeated once the flag exists.
        }
    }

    /// <summary>
    /// Seed missing host config from init-files. Exceptions stay inside the seeder.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static void SeedWindowsConfig()
    {
        try
        {
            WindowsConfigSeeder.SeedFromInstall(WindowsAudioConfig.ConfigDirectory);
        }
        catch
        {
            // Never stop startup.
        }
    }
}
