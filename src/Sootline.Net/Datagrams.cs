using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
namespace Sootline.Net;

/// <summary>Sends and receives single datagrams. The real one is a UDP socket; tests use a made-up network with delay and loss.</summary>
public interface IDatagrams : IDisposable
{
    int Port { get; }
    void Send(ReadOnlySpan<byte> data, IPEndPoint to);
    /// <summary>The next waiting datagram, or -1. Never blocks.</summary>
    int Receive(Span<byte> into, out IPEndPoint from);
}

public sealed class UdpDatagrams : IDatagrams
{
    readonly Socket _s; EndPoint _from = new IPEndPoint(IPAddress.Any, 0);
    public int Port { get; }
    public UdpDatagrams(int port = 0)
    {
        _s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true, ReceiveBufferSize = 1 << 19, SendBufferSize = 1 << 19 };
        // Without this, Windows reports a friend's closed port as an error on our own socket.
        if (OperatingSystem.IsWindows()) try { _s.IOControl(unchecked((int)0x9800000C), [0], null); } catch (SocketException) { }
        try { _s.Bind(new IPEndPoint(IPAddress.Any, port)); } catch { _s.Dispose(); throw; }
        Port = ((IPEndPoint)_s.LocalEndPoint!).Port;
    }
    /// <summary>A socket on the first free port of the game's own range, so that others on this network know where to ask. Any port if all are taken.</summary>
    public static UdpDatagrams ForHost() { foreach (int p in LanFinder.Ports) try { return new(p); } catch (SocketException) { } return new(); }
    public void Send(ReadOnlySpan<byte> data, IPEndPoint to) { try { _s.SendTo(data, SocketFlags.None, to); } catch (SocketException) { } catch (ObjectDisposedException) { } } // Lost, like any other lost datagram.
    public int Receive(Span<byte> into, out IPEndPoint from)
    {
        from = null!; for (int i = 0; i < 8; i++) try { if (_s.Available == 0) return -1; int n = _s.ReceiveFrom(into, SocketFlags.None, ref _from); from = (IPEndPoint)_from; return n; } catch (SocketException) { } catch (ObjectDisposedException) { return -1; }
        return -1;
    }
    public void Dispose() => _s.Dispose();

    /// <summary>Where to call so that everyone on every network of this machine hears it. This machine itself is included.</summary>
    public static List<IPAddress> Everywhere()
    {
        var l = new List<IPAddress> { IPAddress.Loopback, IPAddress.Broadcast };
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork && a.IPv4Mask is { } m)
                    { byte[] ip = a.Address.GetAddressBytes(), mask = m.GetAddressBytes(); for (int i = 0; i < 4; i++) ip[i] |= (byte)~mask[i]; var b = new IPAddress(ip); if (!l.Contains(b) && !b.Equals(a.Address)) l.Add(b); }
            }
        }
        catch (NetworkInformationException) { }
        return l;
    }
    /// <summary>An address on a home or office network or in a virtual one, or this machine. Never a stranger on the internet.</summary>
    public static bool Near(IPAddress a)
    {
        if (a.AddressFamily != AddressFamily.InterNetwork) return false; var b = a.GetAddressBytes();
        return b[0] is 10 or 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and < 32 || b[0] == 169 && b[1] == 254 || b[0] == 100 && b[1] is >= 64 and < 128;
    }
}
