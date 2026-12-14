using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MSCC.Avalonia.RemoteAudio;

/// <summary>Minimal PortAudio C API for Linux (libportaudio.so.2 / Pulse) and macOS (libportaudio.2.dylib / Core Audio).</summary>
internal static class PortAudioNative
{
    /// <summary>Which libportaudio was loaded (Linux). Empty until first resolve.</summary>
    internal static string LoadedLibraryPath { get; private set; } = "";

    static PortAudioNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(PortAudioNative).Assembly, (name, assembly, path) =>
        {
            if (name != Lib) return IntPtr.Zero;
            if (OperatingSystem.IsMacOS())
                return ResolveMacPortAudio(assembly, path);
            if (!OperatingSystem.IsLinux())
                return IntPtr.Zero;

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] candidates =
            {
                "/usr/local/lib/libportaudio.so.2",
                "/usr/local/lib/libportaudio.so",
                Path.Combine(home, "portaudio-install/lib/libportaudio.so.2"),
                Path.Combine(home, "portaudio-install/lib/libportaudio.so"),
            };
            foreach (string p in candidates)
            {
                if (string.IsNullOrEmpty(p) || !File.Exists(p))
                    continue;
                if (NativeLibrary.TryLoad(p, out var abs))
                {
                    LoadedLibraryPath = p;
                    Debug.WriteLine("PortAudio loaded: " + p);
                    return abs;
                }
            }
            if (NativeLibrary.TryLoad("libportaudio.so.2", assembly, path, out var h))
            {
                LoadedLibraryPath = "libportaudio.so.2 (bare)";
                return h;
            }
            if (NativeLibrary.TryLoad("libportaudio.so", assembly, path, out h))
            {
                LoadedLibraryPath = "libportaudio.so (bare)";
                return h;
            }
            return IntPtr.Zero;
        });
    }

    public const uint Float32 = 0x00000001;
    public const uint FramesUnspecified = 0;
    public const int NoDevice = -1;
    public const int NoError = 0;

    private const string Lib = "portaudio";

    [StructLayout(LayoutKind.Sequential)]
    public struct StreamParameters
    {
        public int device;
        public int channelCount;
        public uint sampleFormat;
        public double suggestedLatency;
        public IntPtr hostApiSpecificStreamInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeviceInfo
    {
        public int structVersion;
        public IntPtr name;
        public int hostApi;
        public int maxInputChannels;
        public int maxOutputChannels;
        public double defaultLowInputLatency;
        public double defaultLowOutputLatency;
        public double defaultHighInputLatency;
        public double defaultHighOutputLatency;
        public double defaultSampleRate;
    }

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_Initialize();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_Terminate();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_GetDeviceCount();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_GetDefaultOutputDevice();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_GetDefaultInputDevice();

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr Pa_GetDeviceInfo(int device);

    [StructLayout(LayoutKind.Sequential)]
    public struct HostApiInfo
    {
        public int structVersion;
        public int type;
        public IntPtr name;
        public int deviceCount;
        public int defaultInputDevice;
        public int defaultOutputDevice;
    }

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr Pa_GetHostApiInfo(int hostApi);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr Pa_GetErrorText(int errorCode);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_OpenStream(
        out IntPtr stream,
        IntPtr inputParameters,
        IntPtr outputParameters,
        double sampleRate,
        uint framesPerBuffer,
        uint streamFlags,
        IntPtr streamCallback,
        IntPtr userData);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_StartStream(IntPtr stream);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_StopStream(IntPtr stream);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_CloseStream(IntPtr stream);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_WriteStream(IntPtr stream, float[] buffer, uint frames);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Pa_ReadStream(IntPtr stream, float[] buffer, uint frames);

    public static string Err(int code)
    {
        try
        {
            var p = Pa_GetErrorText(code);
            return p == IntPtr.Zero ? $"PaError {code}" : Marshal.PtrToStringAnsi(p) ?? $"PaError {code}";
        }
        catch
        {
            return $"PaError {code}";
        }
    }

    public static string DeviceName(int device)
    {
        var p = Pa_GetDeviceInfo(device);
        if (p == IntPtr.Zero) return $"#{device}";
        var info = Marshal.PtrToStructure<DeviceInfo>(p);
        return Marshal.PtrToStringAnsi(info.name) ?? $"#{device}";
    }

    public static DeviceInfo? Info(int device)
    {
        var p = Pa_GetDeviceInfo(device);
        if (p == IntPtr.Zero) return null;
        return Marshal.PtrToStructure<DeviceInfo>(p);
    }

    public static string HostApiName(int hostApi)
    {
        try
        {
            var p = Pa_GetHostApiInfo(hostApi);
            if (p == IntPtr.Zero) return "?";
            var info = Marshal.PtrToStructure<HostApiInfo>(p);
            return Marshal.PtrToStringAnsi(info.name) ?? "?";
        }
        catch
        {
            return "?";
        }
    }

    public static bool IsPulseApi(string hostApiName) =>
        (hostApiName ?? "").Contains("Pulse", StringComparison.OrdinalIgnoreCase);

    /// <summary>macOS: libportaudio.2.dylib bundled in the .app first, then Homebrew (Apple Silicon, Intel).</summary>
    private static IntPtr ResolveMacPortAudio(System.Reflection.Assembly assembly, DllImportSearchPath? path)
    {
        string[] candidates =
        {
            Path.Combine(AppContext.BaseDirectory, "libportaudio.2.dylib"),
            Path.Combine(AppContext.BaseDirectory, "libportaudio.dylib"),
            "/opt/homebrew/opt/portaudio/lib/libportaudio.2.dylib",
            "/opt/homebrew/lib/libportaudio.2.dylib",
            "/usr/local/opt/portaudio/lib/libportaudio.2.dylib",
            "/usr/local/lib/libportaudio.2.dylib",
        };
        foreach (string p in candidates)
        {
            if (!File.Exists(p))
                continue;
            if (NativeLibrary.TryLoad(p, out var h))
            {
                LoadedLibraryPath = p;
                Debug.WriteLine("PortAudio loaded: " + p);
                return h;
            }
        }
        if (NativeLibrary.TryLoad("libportaudio.2.dylib", assembly, path, out var bare))
        {
            LoadedLibraryPath = "libportaudio.2.dylib (bare)";
            return bare;
        }
        return IntPtr.Zero;
    }

    /// <summary>macOS host API ("Core Audio"). Scored like Pulse on Linux when matching saved devices.</summary>
    public static bool IsCoreAudioApi(string hostApiName) =>
        (hostApiName ?? "").Contains("Core Audio", StringComparison.OrdinalIgnoreCase);

    public static bool IsAlsaApi(string hostApiName) =>
        (hostApiName ?? "").Contains("ALSA", StringComparison.OrdinalIgnoreCase);

    private static int _ref;
    internal static readonly object Gate = new();

    public static void AddRef()
    {
        lock (Gate)
        {
            if (Interlocked.Increment(ref _ref) == 1)
            {
                int e = Pa_Initialize();
                if (e != NoError)
                {
                    Interlocked.Decrement(ref _ref);
                    throw new InvalidOperationException("PortAudio init: " + Err(e));
                }
            }
        }
    }

    public static void Release()
    {
        lock (Gate)
        {
            if (Interlocked.Decrement(ref _ref) == 0)
            {
                try { Pa_Terminate(); } catch { /* ignore */ }
            }
        }
    }
}
