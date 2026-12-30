using System.Net;
using Sootline.Core;
namespace Sootline.Net;

/// <summary>A game that answered. Same is false if it runs another version of Sootline, so it can be shown but not joined.</summary>
public sealed record FoundGame(IPEndPoint At, ushort Key, ulong Id, string Host, int Players, int Most, bool Racing, string Version, bool Same) { public double Seen { get; internal set; } }

/// <summary>
/// Finds games on the local network without anyone typing an address. It calls out once a second on every network this machine is in, and hosts
/// answer. Nothing leaves the local network, and hosts do not answer strangers.
/// </summary>
public sealed class LanFinder(IDatagrams net, string version, Func<IEnumerable<IPAddress>>? where = null) : IDisposable
{
    /// <summary>Hosts take the first free one. Four, so that several can run on one machine.</summary>
    public static readonly int[] Ports = [47624, 47625, 47626, 47627];
    /// <summary>The question is as long as the longest answer, so nobody can use hosts to amplify traffic.</summary>
    internal const int AskSize = 320;
    readonly List<FoundGame> _all = []; double _asked = -1; readonly byte[] _buf = new byte[Wire.Most]; readonly StateIo _io = new(); readonly Func<IEnumerable<IPAddress>> _where = where ?? UdpDatagrams.Everywhere; IPAddress[] _to = []; double _looked = -1;
    /// <summary>Games heard in the last few seconds, in the order they were found.</summary>
    public IReadOnlyList<FoundGame> Games => _all;
    public int Version { get; private set; }
    public void Update(double now)
    {
        if (_asked < 0 || now - _asked >= 1)
        {
            _asked = now; if (_looked < 0 || now - _looked > 10) { _looked = now; _to = [.. _where()]; }
            Wire.Start(_io, Packet.Find); _io.Put(new byte[AskSize - _io.Length]); foreach (var a in _to) foreach (int p in Ports) net.Send(_io.Bytes, new(a, p));
        }
        for (int n; (n = net.Receive(_buf, out var from)) >= 0;)
        {
            if (!Wire.Open(_io, _buf.AsSpan(0, n), out var k) || k != Packet.Here || !UdpDatagrams.Near(from.Address)) continue;
            ushort key = 0; ulong id = 0; string host = "", ver = ""; byte players = 0, most = 0, racing = 0; _io.H(ref key); _io.L(ref id); Wire.Text(_io, ref host); Wire.Text(_io, ref ver); _io.Y(ref players); _io.Y(ref most); _io.Y(ref racing); if (_io.Bad) continue;
            var g = new FoundGame(from, key, id, Names.Clean(host), players, most, racing != 0, ver, ver == version) { Seen = now }; int i = _all.FindIndex(x => x.Id == id);
            // One game answers on several networks. The first address that worked is kept while it still answers.
            if (i < 0) { if (_all.Count >= 32) continue; _all.Add(g); Version++; } else { var o = _all[i]; if (!o.At.Equals(from) && now - o.Seen < 2.5) continue; if ((o with { Seen = 0 }) != (g with { Seen = 0 })) Version++; _all[i] = g; }
        }
        if (_all.RemoveAll(g => now - g.Seen > 3.5) > 0) Version++;
    }
    internal static void Answer(StateIo io, ushort key, ulong id, string host, string version, int players, int most, bool racing) { Wire.Start(io, Packet.Here); byte a = (byte)players, b = (byte)most, c = racing ? (byte)1 : (byte)0; io.H(ref key); io.L(ref id); Wire.Text(io, ref host); Wire.Text(io, ref version); io.Y(ref a); io.Y(ref b); io.Y(ref c); }
    public void Dispose() => net.Dispose();
}

public static class Names
{
    public const int Longest = 12;
    /// <summary>A name that is safe to draw: letters, digits and a few signs, at most twelve.</summary>
    public static string Clean(string? s) { var t = new string([.. (s ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or '.').Take(Longest)]).Trim(); return t == "" ? "Driver" : t; }
}
