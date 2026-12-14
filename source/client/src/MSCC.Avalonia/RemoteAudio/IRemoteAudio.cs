using MSCC.Core.Protocol;

namespace MSCC.Avalonia.RemoteAudio;

/// <summary>Playback side of <see cref="RemoteAfEngine"/>. Linux and Windows already expose these members.</summary>
public interface IRemotePhonePlayer
{
    event Action<string>? Log;
    void Start(int sampleRate, int channels, int deviceIndex, int jitterMs);
    void Stop();
    float Volume { get; set; }
    bool Muted { get; set; }
    bool TxSilence { get; set; }
    PlaybackEq Eq { get; }
    int BufferedMs { get; }
    bool IsRunning { get; }
}

/// <summary>Capture side of <see cref="RemoteAfEngine"/>. The fourth argument matches the Linux sender.</summary>
public interface IRemoteMicSender
{
    event Action<string>? Log;
    bool DigitalPath { get; set; }
    void SetTxGuard(bool keyed);
    bool IsRunning { get; }
    float Volume { get; set; }
    void Start(string host, int port, int deviceIndex, int sampleRate = MsccAudioProtocol.DefaultSampleRate);
    void Stop();
}

/// <summary>Remote CAT. Linux is a PTY; Windows is a COM port. Same members either way.</summary>
public interface IRemoteCat
{
    KenwoodTs2000 Engine { get; }
    event Action<string>? Log;
    bool IsOpen { get; }
    string? PortName { get; }
    int PttPin { get; }
    void Start();
    void Stop();
}
