using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MSCC.Core.Logging;

namespace MSCC.Core.Protocol;

/// <summary>
/// Low-level UDP transport for communicating with the MSCC backend servers.
/// Uses modern async patterns (ReadOnlyMemory) and proper CancellationToken support.
/// </summary>
public sealed class UdpRadioTransport : IDisposable
{
    private UdpClient _udpClient;
    private readonly IPEndPoint _remoteEndPoint;
    private CancellationTokenSource? _cts;
    private readonly int _localPort;
    private bool _disposed;
    private long _droppedPackets;
    private HashSet<IPAddress>? _localUnicast;
    private DateTime _localUnicastUtc;
    private readonly HashSet<IPAddress> _loggedDropSenders = new();

    public event EventHandler<RadioPacketReceivedEventArgs>? PacketReceived;

    public bool IsConnected { get; private set; }

    /// <summary>Datagrams dropped because the sender was not the connected host.</summary>
    public long DroppedPackets => Interlocked.Read(ref _droppedPackets);

    public UdpRadioTransport(string remoteIp, int remotePort, int localPort = 0)
    {
        var addr = ResolveHostOrIp(remoteIp);
        _remoteEndPoint = new IPEndPoint(addr, remotePort);
        _localPort = localPort;
        if (localPort > 0)
        {
            _udpClient = new UdpClient(localPort);  // binds receive to specific port (like original GUI_PORT)
        }
        else
        {
            _udpClient = new UdpClient();           // ephemeral port
        }

        // Panadapter (0xD5) shares this socket with keep-alives. Default OS UDP buffers
        // are small; once spectrum flows, KA packets get dropped → server Session_Release
        // → client "keep-alive lost". Enlarge before Start.
        try
        {
            _udpClient.Client.ReceiveBufferSize = 4 * 1024 * 1024;
            _udpClient.Client.SendBufferSize = 256 * 1024;
        }
        catch
        {
            /* best-effort — some platforms clamp */
        }
    }

    private static IPAddress ResolveHostOrIp(string hostOrIp)
    {
        if (IPAddress.TryParse(hostOrIp, out var ip))
            return ip;

        try
        {
            var addrs = Dns.GetHostAddresses(hostOrIp);
            // Prefer IPv4
            var ipv4 = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            if (ipv4 != null) return ipv4;
            return addrs.FirstOrDefault() ?? throw new ArgumentException($"Could not resolve host '{hostOrIp}' to any IP address.");
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Invalid IP address or hostname '{hostOrIp}': {ex.Message}", ex);
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (IsConnected)
            return;

        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Only bind if we didn't already bind to a specific port in the ctor
        // (original binds rx socket to fixed GUI_PORT; we support that via localPort)
        if (_localPort == 0)
        {
            _udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        }

        IsConnected = true;

        DebugMonitor.MonitorTextBoxText($" UdpTransport started: remote={_remoteEndPoint} localBindPort={_localPort}");

        _ = ReceiveLoopAsync(_cts.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var result = await _udpClient.ReceiveAsync(token);
                if (!AcceptSender(result.RemoteEndPoint))
                    continue;

                var data = result.Buffer;

                if (data.Length >= 1)
                {
                    byte opcode = data[0];
                    byte[] payload = data.Length > 1 ? data[1..] : Array.Empty<byte>();

                    PacketReceived?.Invoke(this, new RadioPacketReceivedEventArgs(opcode, payload));
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                DebugMonitor.MonitorTextBoxText($" UdpTransport receive error: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// True when the sender is the connected host, or both ends are this computer.
    /// IP only: the servers reply from more than one socket.
    /// </summary>
    private bool AcceptSender(IPEndPoint from)
    {
        IPAddress sender = ToV4(from.Address);
        IPAddress remote = ToV4(_remoteEndPoint.Address);
        if (sender.Equals(remote))
            return true;

        if (!IsThisComputer(remote))
        {
            NoteDropped(sender, remote);
            return false;
        }

        if (IPAddress.IsLoopback(sender) || LocalUnicastContains(sender))
            return true;

        NoteDropped(sender, remote);
        return false;
    }

    private bool IsThisComputer(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip))
            return true;
        return LocalUnicastContains(ip);
    }

    /// <summary>
    /// Local unicast addresses, built once. Rebuilt only after a miss when the list is older than 30 seconds.
    /// </summary>
    private bool LocalUnicastContains(IPAddress ip)
    {
        if (_localUnicast == null)
            _localUnicast = CollectLocalUnicast();
        if (_localUnicast.Contains(ip))
            return true;
        if ((DateTime.UtcNow - _localUnicastUtc).TotalSeconds <= 30)
            return false;

        _localUnicast = CollectLocalUnicast();
        return _localUnicast.Contains(ip);
    }

    private HashSet<IPAddress> CollectLocalUnicast()
    {
        var set = new HashSet<IPAddress>();
        try
        {
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                IPInterfaceProperties props;
                try
                {
                    props = nic.GetIPProperties();
                }
                catch
                {
                    continue;
                }

                foreach (UnicastIPAddressInformation uni in props.UnicastAddresses)
                {
                    IPAddress ip = ToV4(uni.Address);
                    if (IPAddress.Any.Equals(ip) || IPAddress.IPv6Any.Equals(ip))
                        continue;
                    if (IPAddress.None.Equals(ip) || IPAddress.IPv6None.Equals(ip))
                        continue;
                    set.Add(ip);
                }
            }
        }
        catch
        {
            // An empty list still accepts an exact remote match and loopback-to-loopback.
        }

        _localUnicastUtc = DateTime.UtcNow;
        return set;
    }

    private static IPAddress ToV4(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            return address.MapToIPv4();
        return address;
    }

    private void NoteDropped(IPAddress sender, IPAddress remote)
    {
        Interlocked.Increment(ref _droppedPackets);
        if (_loggedDropSenders.Count >= 16 || !_loggedDropSenders.Add(sender))
            return;

        DebugMonitor.MonitorTextBoxText(
            $" UdpTransport: ignored packets from {sender} (not the connected host {remote})");
    }

    /// <summary>
    /// Sends a raw payload to the remote endpoint.
    /// </summary>
    public async Task SendAsync(byte opcode, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
            throw new InvalidOperationException("Transport has not been started.");

        // Build message: [opcode][payload...]
        byte[] message = new byte[payload.Length + 1];
        message[0] = opcode;

        if (!payload.IsEmpty)
            payload.Span.CopyTo(message.AsSpan(1));

        string opcodeName = Opcodes.GetName(opcode);

        // Suppress logging for keep-alive (0xF4 "I'm Alive") messages per user request.
        // These are sent ~1x per second and were flooding the log.
        // All other sends (freq, mode, filters, power, etc.) continue to be logged verbosely.
        if (opcode != Opcodes.CMD_SET_KEEP_ALIVE)
        {
            DebugMonitor.MonitorTextBoxText($" UdpTransport send: opcode 0x{opcode:X2} ({opcodeName}) len={message.Length} payload={BitConverter.ToString(message, 1, Math.Min(8, message.Length-1))}{(message.Length > 9 ? "..." : "")}");
        }

        await _udpClient.SendAsync(message.AsMemory(), _remoteEndPoint, cancellationToken);
    }

    // Convenience overloads (kept for easier migration from old code)
    public Task SendAsync(byte opcode, byte[] payload, CancellationToken cancellationToken = default)
        => SendAsync(opcode, payload.AsMemory(), cancellationToken);

    public Task SendAsync(byte opcode, short data, CancellationToken cancellationToken = default)
        => SendAsync(opcode, BitConverter.GetBytes(data), cancellationToken);

    public Task SendAsync(byte opcode, int data, CancellationToken cancellationToken = default)
        => SendAsync(opcode, BitConverter.GetBytes(data), cancellationToken);

    public Task SendAsync(byte opcode, string data, int maxLength, CancellationToken cancellationToken = default)
    {
        byte[] ascii = System.Text.Encoding.ASCII.GetBytes(data);
        int length = Math.Min(ascii.Length, maxLength);
        return SendAsync(opcode, ascii.AsMemory(0, length), cancellationToken);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        IsConnected = false;

        try { _cts?.Cancel(); } catch { }
        try { _udpClient?.Dispose(); } catch { }
        try { _cts?.Dispose(); } catch { }

        _cts = null;
        _udpClient = null;
    }
}

/// <summary>
/// Event arguments for packets received from the radio backend.
/// </summary>
public sealed class RadioPacketReceivedEventArgs : EventArgs
{
    public byte Opcode { get; }
    public byte[] Payload { get; }

    public RadioPacketReceivedEventArgs(byte opcode, byte[] payload)
    {
        Opcode = opcode;
        Payload = payload ?? Array.Empty<byte>();
    }
}
