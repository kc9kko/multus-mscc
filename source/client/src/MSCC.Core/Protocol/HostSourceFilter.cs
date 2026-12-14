using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace MSCC.Core.Protocol;

/// <summary>
/// True when the sender is the connected host, or both ends are this computer.
/// IP only. Same rule as <see cref="UdpRadioTransport"/> accept. The caller counts and logs drops.
/// </summary>
public sealed class HostSourceFilter
{
    private readonly IPAddress _host;
    private HashSet<IPAddress>? _localUnicast;
    private DateTime _localUnicastUtc;

    public HostSourceFilter(string host)
    {
        _host = ResolveOnce(host);
    }

    public bool Accept(IPAddress sender)
    {
        if (sender == null)
            return false;
        sender = ToV4(sender);
        IPAddress remote = ToV4(_host);
        if (sender.Equals(remote))
            return true;

        if (!IsThisComputer(remote))
            return false;

        if (IPAddress.IsLoopback(sender) || LocalUnicastContains(sender))
            return true;

        return false;
    }

    private static IPAddress ResolveOnce(string host)
    {
        host = (host ?? "").Trim();
        if (IPAddress.TryParse(host, out var parsed))
            return ToV4(parsed);

        // One lookup when the host is a name. Never from the receive loop.
        try
        {
            IPAddress[] addrs = Dns.GetHostAddresses(host);
            foreach (IPAddress addr in addrs)
            {
                if (addr.AddressFamily == AddressFamily.InterNetwork)
                    return addr;
            }
            if (addrs.Length > 0)
                return ToV4(addrs[0]);
        }
        catch
        {
            // An unresolvable name matches nothing.
        }

        return IPAddress.None;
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
}
