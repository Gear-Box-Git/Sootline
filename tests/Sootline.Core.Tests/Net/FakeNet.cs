using System.Net;
using Sootline.Net;
namespace Sootline.Core.Tests;

/// <summary>A made-up internet with its own clock: delay, jitter, loss and doubles, the same every time. Routers can be put in front of machines.</summary>
public sealed class FakeNet(int seed = 1)
{
    readonly Random _r = new(seed); readonly PriorityQueue<(byte[] data, IPEndPoint from, IPEndPoint to), (double, long)> _air = new(); long _n; public double Now;
    public double Delay = .02, Jitter = .005, Loss, Double; public long Bytes, Sent; public readonly Dictionary<string, long> BytesFrom = [];
    readonly Dictionary<IPEndPoint, Sock> _socks = []; readonly Dictionary<IPAddress, Router> _routers = [];
    /// <summary>Lets through only what answers someone the machine behind it has written to. Shifting: a new door for every partner.</summary>
    public sealed class Router(IPAddress outside, bool shifting = false)
    {
        public IPAddress Outside => outside; int _next = 40000; readonly Dictionary<(IPEndPoint, IPEndPoint?), int> _doors = []; readonly HashSet<(int, IPEndPoint)> _open = []; public readonly Dictionary<int, IPEndPoint> Fixed = [];
        public IPEndPoint Out(IPEndPoint inside, IPEndPoint to) { foreach (var (door, who) in Fixed) if (who.Equals(inside)) return new(outside, door); var k = (inside, shifting ? to : null); if (!_doors.TryGetValue(k, out int d)) _doors[k] = d = _next++; _open.Add((d, to)); return new(outside, d); }
        public IPEndPoint? In(IPEndPoint from, int door) => Fixed.TryGetValue(door, out var f) ? f : _open.Contains((door, from)) ? _doors.First(x => x.Value == door).Key.Item1 : null;
    }
    public void Put(IPAddress machine, Router r) => _routers[machine] = r;
    public Sock Open(string ip, int port) { var s = new Sock(this, new(IPAddress.Parse(ip), port)); _socks[s.At] = s; return s; }
    void Send(Sock from, ReadOnlySpan<byte> data, IPEndPoint to)
    {
        Sent++; Bytes += data.Length + 28; BytesFrom[from.At.Address.ToString()] = BytesFrom.GetValueOrDefault(from.At.Address.ToString()) + data.Length + 28; var src = from.At;
        if (_routers.TryGetValue(src.Address, out var r) && !UdpDatagrams.Near(to.Address)) src = r.Out(src, to);
        for (int k = 0; k < (_r.NextDouble() < Double ? 2 : 1); k++) if (_r.NextDouble() >= Loss) _air.Enqueue((data.ToArray(), src, to), (Now + Delay + _r.NextDouble() * Jitter, _n++));
    }
    public void Run(double until)
    {
        while (_air.TryPeek(out var p, out var at) && at.Item1 <= until)
        {
            _air.Dequeue(); IPEndPoint? to = p.to; if (_routers.Values.FirstOrDefault(r => r.Outside.Equals(p.to.Address)) is { } r) to = r.In(p.from, p.to.Port); if (to == null) continue;
            if (to.Address.Equals(IPAddress.Broadcast)) { foreach (var s in _socks.Values) if (s.At.Port == to.Port && UdpDatagrams.Near(p.from.Address)) s.In.Enqueue((p.data, p.from)); } else if (_socks.TryGetValue(to, out var q)) q.In.Enqueue((p.data, p.from));
        }
        Now = until;
    }
    public sealed class Sock(FakeNet net, IPEndPoint at) : IDatagrams
    {
        public readonly Queue<(byte[] data, IPEndPoint from)> In = []; public IPEndPoint At => at; public int Port => at.Port;
        /// <summary>Everything handed over was the receiver's own copy, so tests may look at it.</summary>
        public void Send(ReadOnlySpan<byte> data, IPEndPoint to) => net.Send(this, data, to);
        public int Receive(Span<byte> into, out IPEndPoint from) { from = null!; if (!In.TryDequeue(out var p)) return -1; from = p.from; int n = Math.Min(p.data.Length, into.Length); p.data.AsSpan(0, n).CopyTo(into); return n; }
        public void Dispose() => net._socks.Remove(at);
    }
}
