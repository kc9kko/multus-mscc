using System.Diagnostics;

namespace MSCC.Avalonia.Services;

/// <summary>Start/stop local ms-sdr / sdrcore processes from MSCC UI (Launch checkbox).</summary>
internal static class LocalServerLauncher
{
    public static int RunningCount()
    {
        int n = 0;
        foreach (string name in new[] { "ms-sdr", "sdrcore-recv", "sdrcore-trans" })
        {
            try
            {
                if (Process.GetProcessesByName(name).Length > 0)
                    n++;
            }
            catch
            {
                // ignore
            }
        }
        return n;
    }

    public static bool AllRunning() => RunningCount() == 3;

    public static string? ResolveDesktopCtl()
    {
        // macOS has no systemd user units / desktop helper: mscc.sh does start and stop.
        if (OperatingSystem.IsMacOS())
            return null;
        const string p = "/usr/local/bin/mscc-desktop-ctl";
        return File.Exists(p) ? p : null;
    }

    public static string? ResolveMscc()
    {
        const string a = "/usr/local/bin/mscc";
        if (File.Exists(a)) return a;
        if (OperatingSystem.IsMacOS() && File.Exists("/opt/homebrew/bin/mscc"))
            return "/opt/homebrew/bin/mscc";
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // macOS: make -C source/servers-macos install puts helpers/mscc-macos.sh here.
        string b = Path.Combine(home, "mscc", "mscc.sh");
        return File.Exists(b) ? b : null;
    }

    public static string? ResolveVirtualAudio()
    {
        // Linux makes PulseAudio null sinks. On macOS use BlackHole; nothing to run.
        if (OperatingSystem.IsMacOS())
            return null;
        const string p = "/usr/local/bin/mscc-virtual-audio";
        return File.Exists(p) ? p : null;
    }

    public static IReadOnlyList<string> MissingSetupItems()
    {
        var missing = new List<string>();
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string msSdr = Path.Combine(home, "mscc", "ms-sdr");
        if (!File.Exists(msSdr) || !IsExecutable(msSdr))
            missing.Add("~/mscc/ms-sdr");
        // Launcher's copy of ~/.local/mscc/*.ini (this client never opens the host folder).
        string cfg = ClientSettingsStore.HostIniCopyDir;
        if (!Directory.Exists(cfg))
            missing.Add("~/.local/mscc/");
        else
        {
            if (!File.Exists(Path.Combine(cfg, "comm-port.ini")))
                missing.Add("~/.local/mscc/comm-port.ini");
            if (!File.Exists(Path.Combine(cfg, "operator-speaker.ini")))
                missing.Add("~/.local/mscc/operator-speaker.ini");
        }
        return missing;
    }

    private static bool IsExecutable(string path)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                return true;
            var m = File.GetUnixFileMode(path);
            return (m & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
        }
        catch
        {
            return true;
        }
    }

    public static async Task<int> RunAsync(string file, string args, Action<string> log, TimeSpan timeout)
    {
        var psi = new ProcessStartInfo
        {
            FileName = file,
            Arguments = args ?? "",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            CreateNoWindow = true,
        };
        StripLdLibraryPath(psi);
        using var p = new Process { StartInfo = psi };
        p.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) log(" [mscc] " + e.Data);
        };
        p.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) log(" [mscc] " + e.Data);
        };
        p.Start();
        try { p.StandardInput.Close(); } catch { /* ignore */ }
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await p.WaitForExitAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch { /* ignore */ }
            log(" [mscc] timed out");
            return -1;
        }
        return p.ExitCode;
    }

    public static void StartDetachedStop(string logFile)
    {
        string? ctl = ResolveDesktopCtl();
        string? mscc = ResolveMscc();
        string? file = ctl ?? mscc;
        if (file == null)
            return;
        string? dir = Path.GetDirectoryName(logFile);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        // ArgumentList: one -c token. Do not put the script in ProcessStartInfo.Arguments
        // (Unix parser splits on spaces and drops the stop).
        var psi = new ProcessStartInfo
        {
            FileName = "/bin/sh",
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add($"exec '{file}' stop >> '{logFile}' 2>&1");
        StripLdLibraryPath(psi);
        Process.Start(psi);
    }

    internal static void StripLdLibraryPath(ProcessStartInfo psi)
    {
        var drop = new HashSet<string>(StringComparer.Ordinal)
        {
            AppContext.BaseDirectory.TrimEnd('/', '\\'),
            "/opt/mscc-ui",
            "/opt/mscc-avalonia",
            "/opt/mscc-av",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "mscc-ui"),
        };
        // macOS: the servers carry an rpath to Homebrew; do not hand them the app bundle's dylibs.
        foreach (string key in new[] { "LD_LIBRARY_PATH", "DYLD_LIBRARY_PATH" })
        {
            if (!psi.Environment.TryGetValue(key, out string? cur) || string.IsNullOrEmpty(cur))
                continue;
            var kept = cur.Split(':', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.TrimEnd('/', '\\'))
                .Where(p => !drop.Contains(p))
                .ToList();
            if (kept.Count == 0)
                psi.Environment.Remove(key);
            else
                psi.Environment[key] = string.Join(":", kept);
        }
    }

    /// <summary>
    /// macOS only. Linux gets ~/.config/MSCC-AV/host from the /usr/bin/mscc-av launcher script;
    /// an .app has no launcher script, so copy the host's ~/.local/mscc/*.ini here at start.
    /// Same rule as Linux: the app reads only this copy, never ~/.local/mscc itself.
    /// </summary>
    public static void RefreshHostIniCopyOnMac()
    {
        if (!OperatingSystem.IsMacOS())
            return;
        try
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string src = Path.Combine(home, ".local", "mscc");
            string dst = ClientSettingsStore.HostIniCopyDir;
            Directory.CreateDirectory(dst);
            foreach (string old in Directory.GetFiles(dst, "*.ini"))
                File.Delete(old);
            if (!Directory.Exists(src))
                return;
            foreach (string f in Directory.GetFiles(src, "*.ini"))
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), overwrite: true);
        }
        catch
        {
            // Best effort, like the Linux launcher's cp ... || true
        }
    }
}
