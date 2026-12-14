namespace MSCC.Avalonia.Services;

/// <summary>
/// App-local C runtime next to the servers, or the 32-bit system folder.
/// A pure check: it does not start a process.
/// </summary>
public static class WindowsRuntimeCheck
{
    public static readonly string[] Required = { "msvcr100.dll", "vcruntime140.dll" };

    public static IReadOnlyList<string> Missing(string? serverFolder, string? systemX86)
    {
        var missing = new List<string>();
        foreach (string name in Required)
        {
            bool ok = !string.IsNullOrEmpty(serverFolder) && File.Exists(Path.Combine(serverFolder, name));
            if (!ok && !string.IsNullOrEmpty(systemX86) && File.Exists(Path.Combine(systemX86, name)))
                ok = true;
            if (!ok)
                missing.Add(name);
        }

        return missing;
    }
}
