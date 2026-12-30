using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
namespace Sootline.Net;

/// <summary>
/// Asks a public server which address the internet sees for our socket (STUN, RFC 8489). The server learns that address and nothing else.
/// Only used when a player opens or joins a game over the internet.
/// </summary>
public sealed class Stun(IDatagrams net)
{
    public static readonly (string host, int port)[] Servers = [("stun.cloudflare.com", 3478), ("stun.l.google.com", 19302)];
    const uint Cookie = 0x2112A442; readonly byte[] _id = MakeId(); List<IPEndPoint> _at = []; Task<List<IPEndPoint>>? _names; double _asked = -99, _began = -1;
    static byte[] MakeId() { var b = new byte[12]; System.Security.Cryptography.RandomNumberGenerator.Fill(b); return b; }
    /// <summary>What the internet sees, or null while nobody has answered.</summary>
    public IPEndPoint? Outside { get; private set; }
    /// <summary>Two servers saw two different ports. Then this router gives every friend another door, and a code cannot name the right one.</summary>
    public bool Shifting { get; private set; }
    public bool Failed { get; private set; }
    /// <summary>servers is for tests. Without it the public ones are looked up in the background.</summary>
    public void Begin(double now, IEnumerable<IPEndPoint>? servers = null) { _began = now; Failed = false; if (servers != null) _at = [.. servers]; else if (_at.Count == 0 && _names == null) _names = Task.Run(Look); }
    static async Task<List<IPEndPoint>> Look() { var l = new List<IPEndPoint>(); foreach (var (h, p) in Servers) try { var a = await Dns.GetHostAddressesAsync(h, AddressFamily.InterNetwork); if (a.Length > 0) l.Add(new(a[0], p)); } catch (SocketException) { } return l; }
    /// <summary>Asks again twice a second until there is an answer, then every fifteen seconds, which keeps the router's door open.</summary>
    public void Update(double now)
    {
        if (_began < 0) return; if (_names is { IsCompleted: true } t) { _at = t.IsCompletedSuccessfully ? t.Result : []; _names = null; if (_at.Count == 0) Failed = true; }
        if (Outside == null && now - _began > 6) Failed = true; if (now - _asked < (Outside == null ? .5 : 15) || _at.Count == 0) return; _asked = now;
        Span<byte> q = stackalloc byte[20]; q.Clear(); q[1] = 1; BinaryPrimitives.WriteUInt32BigEndian(q[4..], Cookie); _id.CopyTo(q[8..]); foreach (var a in _at) net.Send(q, a);
    }
    /// <summary>True if this datagram was an answer to us.</summary>
    public bool Take(ReadOnlySpan<byte> d)
    {
        if (_began < 0 || d.Length < 20 || d[0] != 1 || d[1] != 1 || BinaryPrimitives.ReadUInt32BigEndian(d[4..]) != Cookie || !d.Slice(8, 12).SequenceEqual(_id)) return false;
        for (int at = 20; at + 4 <= d.Length;)
        {
            int kind = BinaryPrimitives.ReadUInt16BigEndian(d[at..]), n = BinaryPrimitives.ReadUInt16BigEndian(d[(at + 2)..]); at += 4; if (at + n > d.Length) break;
            if (kind is 0x0020 or 0x0001 && n >= 8 && d[at + 1] == 1)
            {
                int port = BinaryPrimitives.ReadUInt16BigEndian(d[(at + 2)..]); uint ip = BinaryPrimitives.ReadUInt32BigEndian(d[(at + 4)..]); if (kind == 0x0020) { port ^= (int)(Cookie >> 16); ip ^= Cookie; }
                var b = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(b, ip); var seen = new IPEndPoint(new IPAddress(b), port); if (port == 0) return true; if (Outside != null && Outside.Address.Equals(seen.Address) && Outside.Port != port) Shifting = true; Outside = Shifting ? Outside : seen; Failed = false; return true;
            }
            at += n + 3 & ~3;
        }
        return true;
    }
}
