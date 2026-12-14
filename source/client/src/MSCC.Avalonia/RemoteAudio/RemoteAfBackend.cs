namespace MSCC.Avalonia.RemoteAudio;

/// <summary>Windows MME when this build has NAudio; otherwise the Linux PortAudio classes.</summary>
internal static class RemoteAfBackend
{
    public static IRemotePhonePlayer CreatePlayer(JitterBuffer jitter)
    {
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return new WindowsPhonePlayer(jitter);
#endif
        return new LinuxPhonePlayer(jitter);
    }

    public static IRemoteMicSender CreateMic()
    {
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return new WindowsMicSender();
#endif
        return new LinuxMicSender();
    }

    public static IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> PlayDevices()
    {
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return WindowsPhonePlayer.ListPlayDevices();
#endif
        return LinuxPhonePlayer.ListPlayDevices();
    }

    public static IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> MicDevices()
    {
#if MSCC_WINDOWS_AUDIO
        if (OperatingSystem.IsWindows())
            return WindowsMicSender.ListCaptureDevices();
#endif
        return LinuxMicSender.ListCaptureDevices();
    }
}
