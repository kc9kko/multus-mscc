using System.Runtime.Versioning;
using NAudio.Wave;
using MSCC.Avalonia.Services;
using MSCC.Core.Protocol;

namespace MSCC.Avalonia.RemoteAudio;

/// <summary>MME playback through WaveOutEvent. DeviceNumber is the winmm index; -1 is the default.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsPhonePlayer : IDisposable, IRemotePhonePlayer
{
    private readonly JitterBuffer _buffer;
    private readonly PlaybackEq _eq = new();
    private IWavePlayer? _player;
    private NetworkWaveProvider? _provider;
    private int _sampleRate = MsccAudioProtocol.DefaultSampleRate;
    private float _volume = 1f;
    private bool _muted;
    private bool _txSilence;

    public event Action<string>? Log;

    public bool IsPlaying => _player is not null;
    public bool IsRunning => _player is not null;
    public string? DeviceName { get; private set; }
    public PlaybackEq Eq => _eq;

    /// <summary>Local phones volume 0..1 (sample scale; works for WaveOut and WASAPI).</summary>
    public float Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0f, 1f);
            if (_provider is not null)
                _provider.Volume = _volume;
        }
    }

    /// <summary>Mute phones output without changing <see cref="Volume"/>.</summary>
    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            if (_provider is not null)
                _provider.Muted = value;
        }
    }

    /// <summary>Digital TX guard. Separate from <see cref="Muted"/> so key-up restores the slider mute.</summary>
    public bool TxSilence
    {
        get => _txSilence;
        set
        {
            _txSilence = value;
            if (_provider is not null)
                _provider.TxSilence = value;
        }
    }
    public int BufferedMs
    {
        get
        {
            int samples = _buffer.QueuedSamples;
            int ch = Math.Max(1, _buffer.SourceChannels);
            int frames = samples / ch;
            return _sampleRate > 0 ? frames * 1000 / _sampleRate : 0;
        }
    }

    public WindowsPhonePlayer(JitterBuffer buffer)
    {
        _buffer = buffer;
    }

    public static IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> ListPlayDevices()
    {
        var list = new List<(int, string, string, int, int)>
        {
            (-1, "Default Windows playback device", "", 0, 0),
        };
        foreach (var d in WindowsAudioConfig.GetOutputDevices())
            list.Add((d.MmeIndex, d.DisplayName, "MME", 0, d.Channels));
        return list;
    }

    public void Start(int sampleRate, int channels, int deviceIndex, int jitterMs)
    {
        Stop();
        _sampleRate = sampleRate > 0 ? sampleRate : MsccAudioProtocol.DefaultSampleRate;
        int ch = channels is 1 or 2 ? channels : 1;

        _buffer.PrebufferSamples = Math.Max(
            _sampleRate / 20,
            _sampleRate * Math.Max(50, jitterMs) / 1000 * ch);

        _eq.SetSampleRate(_sampleRate);
        _provider = new NetworkWaveProvider(_buffer, _sampleRate, _eq)
        {
            Volume = _volume,
            Muted = _muted,
            TxSilence = _txSilence,
        };

        string display = "Default Windows playback device";
        if (deviceIndex >= 0)
        {
            foreach (var d in ListPlayDevices())
            {
                if (d.Index == deviceIndex)
                {
                    display = d.Name;
                    break;
                }
            }
        }

        var wo = new WaveOutEvent
        {
            DeviceNumber = deviceIndex,
            DesiredLatency = Math.Clamp(jitterMs, 50, 200),
            NumberOfBuffers = 3,
        };
        wo.Init(_provider);
        _player = wo;
        DeviceName = display;

        _player.Play();
        Log?.Invoke($"Playing {_sampleRate} Hz (stereo out, src ch={ch}) → {DeviceName} (devIndex={deviceIndex})");
    }

    public void Stop()
    {
        try { _player?.Stop(); } catch { /* ignore */ }
        _player?.Dispose();
        _player = null;
        _provider = null;
        DeviceName = null;
    }

    public void Dispose() => Stop();
}
