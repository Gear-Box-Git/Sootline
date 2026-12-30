using System.Net;
using Sootline.Core;
namespace Sootline.Net;

/// <summary>First bytes of every datagram.</summary>
public enum Packet : byte { Find = 1, Here, Knock, Welcome, Refuse, Data, Bye, Punch }

public static class Wire
{
    public const ushort Magic = 0x5C07; public const int Most = 4096;
    public static StateIo Start(StateIo io, Packet kind) { io.Write(); ushort m = Magic; byte k = (byte)kind; io.H(ref m); io.Y(ref k); return io; }
    public static bool Open(StateIo io, ReadOnlySpan<byte> data, out Packet kind) { io.Read(data); ushort m = 0; byte k = 0; io.H(ref m); io.Y(ref k); kind = (Packet)k; return !io.Bad && m == Magic; }
    /// <summary>Short text, at most 200 bytes.</summary>
    public static void Text(StateIo io, ref string s)
    {
        byte n = 0; if (io.Reading) { io.Y(ref n); s = System.Text.Encoding.UTF8.GetString(io.Raw(n)); return; }
        var b = System.Text.Encoding.UTF8.GetBytes(s); if (b.Length > 200) b = b[..200]; n = (byte)b.Length; io.Y(ref n); io.Put(b);
    }
}

/// <summary>
/// The line to one other machine. Letters arrive once, whole and in order, however often they have to be sent again. Flashes are sent once and may be
/// lost. Every datagram carries a secret of 64 bits that only the two ends know, so nobody else can speak on this line.
/// </summary>
public sealed class Link(IDatagrams net, IPEndPoint to, ulong token, double now)
{
    const int Piece = 1000, Window = 32, LargestLetter = 1 << 18;
    sealed class Out { public ushort Id; public bool Last; public byte[] Data = []; public double Sent = -1; }
    readonly Queue<Out> _wait = []; readonly List<Out> _air = []; readonly Dictionary<ushort, (bool last, byte[] data)> _early = []; readonly List<byte> _letter = []; readonly StateIo _w = new(), _r = new();
    ushort _nextOut, _nextIn; uint _echo; double _echoAt = -1, _heard = now, _said = -1; bool _owe;
    public IPEndPoint To { get; private set; } = to; public ulong Token => token;
    /// <summary>Round trip in seconds, smoothed. .1 until the first answer.</summary>
    public double Trip { get; private set; } = .1; bool _known;
    public double Heard => _heard; public bool Broken { get; private set; }
    public Queue<byte[]> Letters { get; } = []; public Queue<byte[]> Flashes { get; } = [];
    public bool Idle => _wait.Count == 0 && _air.Count == 0;

    public void Post(ReadOnlySpan<byte> letter)
    {
        for (int at = 0; ;) { int n = Math.Min(Piece, letter.Length - at); at += n; _wait.Enqueue(new() { Id = _nextOut++, Last = at >= letter.Length, Data = letter.Slice(at - n, n).ToArray() }); if (at >= letter.Length) break; }
    }
    /// <summary>Sends this once, now.</summary>
    public void Flash(ReadOnlySpan<byte> data, double now) { Head(now); byte k = 2; _w.Y(ref k); _w.Put(data); net.Send(_w.Bytes, To); }

    void Head(double now)
    {
        Wire.Start(_w, Packet.Data); ulong t = token; _w.L(ref t); uint stamp = Stamp(now), echo = _echoAt < 0 ? 0 : _echo + (uint)Math.Max(0, (now - _echoAt) * 10000); int a = unchecked((int)stamp), b = unchecked((int)echo); _w.I(ref a); _w.I(ref b);
        ushort next = _nextIn; int bits = 0; for (int i = 0; i < 32; i++) if (_early.ContainsKey((ushort)(_nextIn + 1 + i))) bits |= 1 << i; _w.H(ref next); _w.I(ref bits); _said = now; _owe = false;
    }
    /// <summary>Tenths of a millisecond. Never zero, which means nothing to echo.</summary>
    static uint Stamp(double now) => (uint)(ulong)(now * 10000) | 1;

    /// <summary>Sends what is due: new letters, letters nobody has confirmed, and a sign of life four times a second.</summary>
    public void Pump(double now)
    {
        while (_wait.Count > 0 && _air.Count < Window) _air.Add(_wait.Dequeue()); double again = Math.Clamp(Trip * 1.5 + .03, .06, 1);
        for (int i = 0; i < _air.Count; i++)
        {
            var o = _air[i]; if (o.Sent >= 0 && now - o.Sent < again) continue; o.Sent = now; Head(now); byte k = 1, last = o.Last ? (byte)1 : (byte)0; ushort id = o.Id; _w.Y(ref k); _w.H(ref id); _w.Y(ref last); _w.Put(o.Data); net.Send(_w.Bytes, To);
        }
        if (_owe || now - _said > .25) { Head(now); byte k = 0; _w.Y(ref k); net.Send(_w.Bytes, To); }
    }

    /// <summary>A datagram whose secret has been checked against Token.</summary>
    public void Take(ReadOnlySpan<byte> data, IPEndPoint from, double now)
    {
        if (!Wire.Open(_r, data, out var kind) || kind != Packet.Data) return; ulong t = 0; int stamp = 0, echo = 0, bits = 0; ushort next = 0; byte what = 0; _r.L(ref t); _r.I(ref stamp); _r.I(ref echo); _r.H(ref next); _r.I(ref bits); _r.Y(ref what); if (_r.Bad || t != token) return;
        // A router may give a friend a new port in the middle of a game. The secret proves that it is still them.
        _heard = now; if (!To.Equals(from)) To = from; if (_echoAt < 0 || unchecked(stamp - (int)_echoStamp) > 0) { _echoStamp = unchecked((uint)stamp); _echo = _echoStamp; _echoAt = now; }
        if (echo != 0) { double trip = unchecked((int)(Stamp(now) - (uint)echo)) / 10000.0; if (trip is >= -.001 and < 10) { trip = Math.Max(0, trip); Trip = _known ? Trip + (trip - Trip) * .1 : trip; _known = true; } }
        for (int i = _air.Count - 1; i >= 0; i--) { int d = (short)(_air[i].Id - next); if (d < 0 || d is >= 1 and <= 32 && (bits >> d - 1 & 1) != 0) _air.RemoveAt(i); }
        if (what == 2) { if (Flashes.Count < 512) Flashes.Enqueue(_r.Raw(_r.Left).ToArray()); return; }
        if (what != 1) return; ushort id = 0; byte last = 0; _r.H(ref id); _r.Y(ref last); if (_r.Bad) return; _owe = true; int off = (short)(id - _nextIn); if (off < 0 || off > Window) return; _early[id] = (last != 0, _r.Raw(_r.Left).ToArray());
        while (_early.Remove(_nextIn, out var p)) { _nextIn++; _letter.AddRange(p.data); if (_letter.Count > LargestLetter) { Broken = true; _letter.Clear(); return; } if (p.last) { Letters.Enqueue([.. _letter]); _letter.Clear(); } }
    }
    uint _echoStamp;
    /// <summary>Tells the other end that this line is closed, three times, because one may be lost.</summary>
    public void Hang() { Wire.Start(_w, Packet.Bye); ulong t = token; _w.L(ref t); for (int i = 0; i < 3; i++) net.Send(_w.Bytes, To); }
}
