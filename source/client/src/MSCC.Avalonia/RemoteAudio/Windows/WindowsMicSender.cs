using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using NAudio.Wave;
using MSCC.Avalonia.Services;
using MSCC.Core.Protocol;

namespace MSCC.Avalonia.RemoteAudio;

/// <summary>
/// Captures local microphone and sends MSA1 UDP packets to the Pi (sdrcore-trans remote-mic).
/// TX host may be an IPv4 address or a DNS hostname (IPv4 A record).
/// WaveIn only enqueues. The send thread waits until ~60 ms is queued, then ships
/// one 10 ms MSA1 packet on that cadence and keeps the cushion for a late callback.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsMicSender : IDisposable, IRemoteMicSender
{
    private OrderedWaveIn? _waveIn;
    private UdpClient? _udp;
    private IPEndPoint? _ep;
    private readonly object _gate = new();
    private readonly short[] _ring = new short[FramesPerPacket * 50]; // 500 ms @ 48 kHz
    private int _ringRead;
    private int _ringWrite;
    private int _ringCount;
    private int _ringDrops;
    private int _underruns;
    private Thread? _sendThread;
    private volatile bool _sendRun;
    private ushort _seq;
    private float _volume = 1.0f;
    private int _sampleRate = MsccAudioProtocol.DefaultSampleRate;
    private long _packetsSent;
    private long _samplesSent;
    private int _peakAbs;
    private long _silenceUntilTicks;
    private int _idleSilence;
    private int _rampSamplesLeft;
    private bool _digitalPath;
    private bool _keyed;
    private bool _wasTransmitting;

    public const int DefaultTxPort = 9101;
    public const int FramesPerPacket = 480; // 10 ms @ 48 kHz
    public const int CaptureBufferMilliseconds = 10;
    public const int CaptureBufferCount = 8; // 80 ms in the driver so a short stall cannot drop
    public const int CushionMilliseconds = 60;
    public const int TxSilenceDumpMilliseconds = 400;
    public const int TxLevelRampSamples = 240; // 5 ms @ 48 kHz, raised cosine 0 → 1

    private static readonly float[] TxLevelRampGain = BuildTxLevelRamp();

    private static float[] BuildTxLevelRamp()
    {
        var gain = new float[TxLevelRampSamples];
        for (int i = 0; i < TxLevelRampSamples; i++)
            gain[i] = (float)(0.5 * (1.0 - Math.Cos(Math.PI * (i + 1) / TxLevelRampSamples)));
        return gain;
    }

    public event Action<string>? Log;

    /// <summary>Remote Digital only. Phones sends the mic as captured.</summary>
    public bool DigitalPath
    {
        get => _digitalPath;
        set
        {
            _digitalPath = value;
            ApplyDigitalGuard();
        }
    }

    /// <summary>
    /// Keyed = PTT or TUNE. While Digital and not keyed the mic sends zeros.
    /// A rising key-down while Digital dumps 400 ms. A repeat true does not restart that dump.
    /// </summary>
    public void SetTxGuard(bool keyed)
    {
        _keyed = keyed;
        ApplyDigitalGuard();
    }

    /// <summary>WPF ApplyDigitalGuard, split across DigitalPath and SetTxGuard.</summary>
    private void ApplyDigitalGuard()
    {
        bool transmitting = _digitalPath && _keyed;
        bool rising = transmitting && !_wasTransmitting;
        if (!_digitalPath)
        {
            CancelTxSilenceDump();
            CancelLevelRamp();
        }
        if (rising)
            BeginTxSilenceDump();
        _wasTransmitting = transmitting;
        SetIdleSilence(_digitalPath && !_keyed);
    }

    public bool IsRunning { get; private set; }
    public long PacketsSent => Interlocked.Read(ref _packetsSent);
    public long SamplesSent => Interlocked.Read(ref _samplesSent);
    public string? DeviceName { get; private set; }

    public float Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// For 400 ms, captured samples and anything already queued are sent as zero.
    /// Packet rate and sequence numbers are unchanged.
    /// </summary>
    public void BeginTxSilenceDump()
    {
        long until = Stopwatch.GetTimestamp()
            + (Stopwatch.Frequency * TxSilenceDumpMilliseconds) / 1000;
        Volatile.Write(ref _silenceUntilTicks, until);
        ZeroQueuedSamples();
    }

    /// <summary>Leave the post-key-down window. Used when Digital is left so Phones is not clipped.</summary>
    public void CancelTxSilenceDump()
    {
        Volatile.Write(ref _silenceUntilTicks, 0);
    }

    /// <summary>Phones path: open at full level. Digital arms the ramp again the next time it is silenced.</summary>
    public void CancelLevelRamp()
    {
        lock (_gate)
            _rampSamplesLeft = 0;
    }

    /// <summary>
    /// Digital receive: send zeros the whole time the radio is not keyed, including samples
    /// already queued. Packet rate and sequence numbers are unchanged.
    /// </summary>
    public void SetIdleSilence(bool silence)
    {
        Volatile.Write(ref _idleSilence, silence ? 1 : 0);
        if (silence)
            ZeroQueuedSamples();
    }

    private bool InTxSilenceDump()
    {
        long until = Volatile.Read(ref _silenceUntilTicks);
        return until != 0 && Stopwatch.GetTimestamp() < until;
    }

    private bool InIdleSilence() => Volatile.Read(ref _idleSilence) != 0;

    /// <summary>Replace queued samples with zero. Does not change how many are queued. Arms the open ramp.</summary>
    private void ZeroQueuedSamples()
    {
        lock (_gate)
        {
            int idx = _ringRead;
            for (int n = 0; n < _ringCount; n++)
            {
                _ring[idx] = 0;
                if (++idx >= _ring.Length)
                    idx = 0;
            }
            _rampSamplesLeft = TxLevelRampSamples;
        }
    }

    public static IReadOnlyList<(int Index, string Name, string HostApi, int InCh, int OutCh)> ListCaptureDevices()
    {
        var list = new List<(int, string, string, int, int)>
        {
            (-1, "Default Windows recording device", "", 0, 0),
        };
        foreach (var d in WindowsAudioConfig.GetInputDevices())
            list.Add((d.MmeIndex, d.DisplayName, "MME", d.Channels, 0));
        return list;
    }

    public void Start(string host, int port, int deviceIndex, int sampleRate = MsccAudioProtocol.DefaultSampleRate)
    {
        Stop();
        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException("Host is required.", nameof(host));
        if (port is < 1 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(port));

        _sampleRate = sampleRate > 0 ? sampleRate : MsccAudioProtocol.DefaultSampleRate;
        _seq = 0;
        Interlocked.Exchange(ref _packetsSent, 0);
        Interlocked.Exchange(ref _samplesSent, 0);
        lock (_gate)
        {
            _ringRead = 0;
            _ringWrite = 0;
            _ringCount = 0;
            _ringDrops = 0;
            _underruns = 0;
            _peakAbs = 0;
        }

        _udp = new UdpClient();
        var addr = ResolveHost(host.Trim());
        _ep = new IPEndPoint(addr, port);

        int waveDev = deviceIndex < 0 ? 0 : deviceIndex;
        // WaveInEvent: DeviceNumber -1 is not always valid; 0 = first device, use 0 for default map
        if (deviceIndex < 0)
            waveDev = 0;

        Exception? last = null;
        // Prefer mono 48 kHz; fall back to stereo then downmix
        foreach (var ch in new[] { 1, 2 })
        {
            OrderedWaveIn? wi = null;
            try
            {
                wi = new OrderedWaveIn
                {
                    DeviceNumber = waveDev,
                    WaveFormat = new WaveFormat(_sampleRate, 16, ch),
                    BufferMilliseconds = CaptureBufferMilliseconds,
                    NumberOfBuffers = CaptureBufferCount,
                };
                wi.DataAvailable += OnDataAvailable;
                wi.RecordingStopped += (_, e) =>
                {
                    if (e.Exception is not null)
                        Log?.Invoke("Mic stopped: " + e.Exception.Message);
                };
                IsRunning = true;
                wi.StartRecording();
                _waveIn = wi;
                string capName = (WaveInEvent.GetCapabilities(waveDev).ProductName ?? "").TrimEnd('\0').Trim();
                DeviceName = capName + (ch == 1 ? " (mono)" : " (stereo→mono)");
                last = null;
                break;
            }
            catch (Exception ex)
            {
                last = ex;
                IsRunning = false;
                try { wi?.Dispose(); } catch { /* ignore */ }
                _waveIn = null;
            }
        }

        if (_waveIn is null)
        {
            _udp.Dispose();
            _udp = null;
            throw last ?? new InvalidOperationException("Could not open microphone.");
        }

        _sendRun = true;
        _sendThread = new Thread(SendLoop)
        {
            IsBackground = true,
            Name = "MsccMicTx",
            Priority = ThreadPriority.AboveNormal,
        };
        _sendThread.Start();
        var resolved = _ep.Address.ToString();
        var hostNote = string.Equals(host.Trim(), resolved, StringComparison.OrdinalIgnoreCase)
            ? resolved
            : $"{host.Trim()} ({resolved})";
        Log?.Invoke($"Mic TX → {hostNote}:{port} MSA1 {_sampleRate} Hz mono, {FramesPerPacket} frames/pkt, device={DeviceName}");
    }

    /// <summary>
    /// Accepts IPv4 dotted-quad or DNS hostname. Prefers IPv4 (Pi / mscc path).
    /// </summary>
    public static IPAddress ResolveHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException("Host is required.", nameof(host));

        host = host.Trim();
        if (IPAddress.TryParse(host, out var parsed))
        {
            if (parsed.AddressFamily == AddressFamily.InterNetwork)
                return parsed;
            throw new ArgumentException(
                $"Host must be IPv4 or a hostname that resolves to IPv4 (got {parsed.AddressFamily}).",
                nameof(host));
        }

        IPAddress[] addrs;
        try
        {
            addrs = Dns.GetHostAddresses(host);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Could not resolve host '{host}': {ex.Message}", nameof(host), ex);
        }

        var ipv4 = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
        if (ipv4 is null)
            throw new ArgumentException($"Host '{host}' has no IPv4 address.", nameof(host));
        return ipv4;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (!IsRunning || e.BytesRecorded <= 0 || _waveIn is null)
            return;

        int bytesPerFrame = _waveIn.WaveFormat.Channels * 2;
        int frames = e.BytesRecorded / bytesPerFrame;
        if (frames <= 0)
            return;

        float vol = _volume;
        int srcCh = _waveIn.WaveFormat.Channels;

        lock (_gate)
        {
            /* A full ring means the send thread is stuck. Drop this callback
             * as one gap instead of blocking WaveIn and losing the driver buffers. */
            if (_ringCount + frames > _ring.Length)
            {
                _ringDrops += frames;
                return;
            }

            int bi = 0;
            for (int f = 0; f < frames; f++)
            {
                short mono;
                if (srcCh == 1)
                {
                    mono = (short)(e.Buffer[bi] | (e.Buffer[bi + 1] << 8));
                    bi += 2;
                }
                else
                {
                    short l = (short)(e.Buffer[bi] | (e.Buffer[bi + 1] << 8));
                    short r = (short)(e.Buffer[bi + 2] | (e.Buffer[bi + 3] << 8));
                    bi += 4;
                    /* VAC/WSJT often drives only the left channel. Averaging with
                     * silence halves amplitude (~6 dB, ~4× less RF). */
                    int al = l < 0 ? -l : l;
                    int ar = r < 0 ? -r : r;
                    mono = al >= ar ? l : r;
                }

                if (InTxSilenceDump() || InIdleSilence())
                {
                    mono = 0;
                    _rampSamplesLeft = TxLevelRampSamples;
                }
                else if (_rampSamplesLeft > 0)
                {
                    int i = TxLevelRampSamples - _rampSamplesLeft;
                    int v = (int)Math.Round(mono * TxLevelRampGain[i]);
                    if (v > short.MaxValue) v = short.MaxValue;
                    if (v < short.MinValue) v = short.MinValue;
                    mono = (short)v;
                    _rampSamplesLeft--;
                }

                if (vol < 0.999f)
                {
                    if (vol <= 0.001f)
                        mono = 0;
                    else
                    {
                        int v = (int)(mono * vol);
                        if (v > short.MaxValue) v = short.MaxValue;
                        if (v < short.MinValue) v = short.MinValue;
                        mono = (short)v;
                    }
                }

                int abs = mono < 0 ? -mono : (int)mono;
                if (abs > _peakAbs)
                    _peakAbs = abs;

                _ring[_ringWrite] = mono;
                _ringWrite++;
                if (_ringWrite >= _ring.Length)
                    _ringWrite = 0;
                _ringCount++;
                Interlocked.Increment(ref _samplesSent);
            }

            if (_ringCount >= FramesPerPacket)
                Monitor.Pulse(_gate);
        }
    }

    /// <summary>
    /// Samples to queue before the first packet, and the level the cadence
    /// refills to. About 60 ms at the capture rate. A late WaveIn callback
    /// spends this instead of opening a hole on the wire.
    /// </summary>
    private int CushionFrames()
    {
        int rate = _sampleRate > 0 ? _sampleRate : MsccAudioProtocol.DefaultSampleRate;
        int frames = rate * CushionMilliseconds / 1000;
        int packets = Math.Max(1, (frames + FramesPerPacket - 1) / FramesPerPacket);
        return packets * FramesPerPacket;
    }

    private void SendLoop()
    {
        var packet = new byte[MsccAudioProtocol.HeaderSize + FramesPerPacket * 2];
        var block = new short[FramesPerPacket];
        int cushion = CushionFrames();
        int highWater = cushion + (2 * FramesPerPacket);

        lock (_gate)
        {
            while (_sendRun && _ringCount < cushion)
                Monitor.Wait(_gate);
            if (!_sendRun)
                return;
        }

        long interval = (long)(Stopwatch.Frequency * (FramesPerPacket / (double)_sampleRate));
        if (interval < 1)
            interval = Stopwatch.Frequency / 100;
        var clock = Stopwatch.StartNew();
        long next = clock.ElapsedTicks;

        while (_sendRun)
        {
            WaitForTick(clock, next);
            if (!_sendRun)
                return;

            int queued;
            lock (_gate)
                queued = _ringCount;
            int nSend = queued > highWater ? 2 : 1;

            for (int s = 0; s < nSend; s++)
            {
                if (!TryTake(block))
                {
                    lock (_gate)
                        _underruns++;
                    break;
                }
                if (!SendPacket(packet, block))
                    return;
            }

            next += interval;
            long now = clock.ElapsedTicks;
            if (next < now)
                next = now + interval;
        }
    }

    private void WaitForTick(Stopwatch clock, long deadlineTicks)
    {
        while (_sendRun && clock.ElapsedTicks < deadlineTicks)
        {
            long remainTicks = deadlineTicks - clock.ElapsedTicks;
            int remainMs = (int)(remainTicks * 1000 / Stopwatch.Frequency);
            if (remainMs > 2)
            {
                lock (_gate)
                {
                    if (!_sendRun)
                        return;
                    Monitor.Wait(_gate, remainMs - 1);
                }
            }
            else
            {
                Thread.SpinWait(40);
            }
        }
    }

    private bool TryTake(short[] block)
    {
        lock (_gate)
        {
            if (_ringCount < FramesPerPacket)
                return false;
            for (int i = 0; i < FramesPerPacket; i++)
            {
                block[i] = _ring[_ringRead];
                _ringRead++;
                if (_ringRead >= _ring.Length)
                    _ringRead = 0;
            }
            _ringCount -= FramesPerPacket;
            return true;
        }
    }

    private bool SendPacket(byte[] packet, short[] block)
    {
        int payloadOff = MsccAudioProtocol.HeaderSize;
        for (int i = 0; i < FramesPerPacket; i++)
        {
            short mono = block[i];
            packet[payloadOff + i * 2] = (byte)(mono & 0xFF);
            packet[payloadOff + i * 2 + 1] = (byte)((mono >> 8) & 0xFF);
        }

        var udp = _udp;
        var ep = _ep;
        if (udp is null || ep is null)
            return false;

        var hdr = new AudioPacketHeader
        {
            Sequence = _seq++,
            FrameCount = (ushort)FramesPerPacket,
            Channels = 1,
            Format = MsccAudioProtocol.FormatS16Le,
            SampleRate = (uint)_sampleRate,
            Reserved = 0,
        };
        MsccAudioProtocol.WriteHeader(packet.AsSpan(0, MsccAudioProtocol.HeaderSize), hdr);
        try
        {
            udp.Send(packet, packet.Length, ep);
            long n = Interlocked.Increment(ref _packetsSent);
            if (n == 1 || n % 500 == 0)
            {
                int peak;
                int drops;
                int unders;
                lock (_gate)
                {
                    peak = _peakAbs;
                    _peakAbs = 0;
                    drops = _ringDrops;
                    _ringDrops = 0;
                    unders = _underruns;
                    _underruns = 0;
                }
                var (late, maxq) = _waveIn?.TakeTimingStats() ?? (0, 0);
                Log?.Invoke($"Mic TX {n} pkts → {ep} peak={peak} drops={drops} underruns={unders} late={late} maxq={maxq}");
            }
        }
        catch (Exception ex)
        {
            if (_sendRun)
                Log?.Invoke("Mic send error: " + ex.Message);
        }
        return true;
    }

    public void Stop()
    {
        IsRunning = false;
        _sendRun = false;
        lock (_gate)
            Monitor.PulseAll(_gate);
        try { _sendThread?.Join(TimeSpan.FromSeconds(2)); } catch { /* ignore */ }
        _sendThread = null;
        try
        {
            if (_waveIn is not null)
            {
                _waveIn.DataAvailable -= OnDataAvailable;
                _waveIn.StopRecording();
            }
        }
        catch { /* ignore */ }
        try { _waveIn?.Dispose(); } catch { /* ignore */ }
        _waveIn = null;
        try { _udp?.Dispose(); } catch { /* ignore */ }
        _udp = null;
        _ep = null;
        DeviceName = null;
        lock (_gate)
        {
            _ringRead = 0;
            _ringWrite = 0;
            _ringCount = 0;
        }
        Log?.Invoke("Mic TX stopped");
    }

    public void Dispose() => Stop();
}
