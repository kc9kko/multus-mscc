using System.Net;
using System.Net.Sockets;
using MSCC.Core.Protocol;

namespace MSCC.Avalonia.RemoteAudio;

public sealed class UdpAudioReceiver : IDisposable
{
    private UdpClient? _udp;
    private CancellationTokenSource? _cts;
    private Thread? _thread;
    private readonly JitterBuffer _buffer;

    public event Action<string>? Log;
    public event Action<AudioPacketHeader>? PacketAccepted;

    public JitterBuffer Buffer => _buffer;
    public bool IsRunning { get; private set; }
    public int ListenPort { get; private set; }
    public int BadPackets { get; private set; }
    public long DroppedPackets => Interlocked.Read(ref _droppedPackets);

    private HostSourceFilter? _filter;
    private string _hostLabel = "";
    private long _droppedPackets;
    private readonly HashSet<IPAddress> _loggedDropSenders = new();

    public UdpAudioReceiver(JitterBuffer buffer) => _buffer = buffer;

    public void Start(int port, string host)
    {
        Stop();
        ListenPort = port;
        BadPackets = 0;
        Interlocked.Exchange(ref _droppedPackets, 0);
        _loggedDropSenders.Clear();
        _hostLabel = (host ?? "").Trim();
        _filter = new HostSourceFilter(_hostLabel);
        /* ReuseAddress: MSCC kill→relaunch can leave the port briefly busy. */
        _udp = new UdpClient();
        _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _udp.Client.ReceiveBufferSize = 1 << 20;
        _udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
        _cts = new CancellationTokenSource();
        IsRunning = true;
        var token = _cts.Token;
        _thread = new Thread(() => ReceiveLoop(token))
        {
            IsBackground = true,
            Name = "MsccUdpAudio",
            Priority = ThreadPriority.AboveNormal,
        };
        _thread.Start();
        Log?.Invoke($"Listening UDP port {port}");
    }

    public void Stop()
    {
        IsRunning = false;
        try { _cts?.Cancel(); } catch { /* ignore */ }
        try { _udp?.Close(); } catch { /* ignore */ }
        try { _thread?.Join(200); } catch { /* ignore */ }
        _udp?.Dispose();
        _cts?.Dispose();
        _udp = null;
        _cts = null;
        _thread = null;
        _buffer.Clear();
        Log?.Invoke("Receiver stopped");
    }

    private void ReceiveLoop(CancellationToken token)
    {
        var remote = new System.Net.IPEndPoint(System.Net.IPAddress.Any, 0);
        while (!token.IsCancellationRequested && _udp is not null)
        {
            try
            {
                var data = _udp.Receive(ref remote);
                if (_filter is not null && !_filter.Accept(remote.Address))
                {
                    NoteDropped(remote.Address);
                    continue;
                }
                if (!MsccAudioProtocol.TryParseHeader(data, out var hdr))
                {
                    BadPackets++;
                    continue;
                }
                var payload = data.AsSpan(MsccAudioProtocol.HeaderSize, MsccAudioProtocol.PayloadBytes(hdr));
                _buffer.Push(hdr, payload);
                PacketAccepted?.Invoke(hdr);
            }
            catch (SocketException)
            {
                if (token.IsCancellationRequested) break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                    Log?.Invoke($"Receive error: {ex.Message}");
            }
        }
    }

    private void NoteDropped(IPAddress sender)
    {
        if (sender.IsIPv4MappedToIPv6)
            sender = sender.MapToIPv4();
        Interlocked.Increment(ref _droppedPackets);
        if (_loggedDropSenders.Count >= 16 || !_loggedDropSenders.Add(sender))
            return;
        Log?.Invoke($"Audio: ignored packets from {sender} (not the connected host {_hostLabel})");
    }

    public void Dispose() => Stop();
}
