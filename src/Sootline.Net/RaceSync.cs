using System.Numerics;
using Sootline.Core;
namespace Sootline.Net;

/// <summary>
/// How a race runs on many machines at once.
/// The host's race is the real one. It takes everybody's input, drives the computer's craft, and tells the others what everybody did in each tick.
/// A guest repeats those ticks in a race of its own, the truth. On screen it shows a second race that runs a little ahead, with the guest's newest input
/// already in it, so their own craft answers at once. Whenever more of the truth is known, the shown race starts again from there.
/// Every machine works out the same race from the same input. Should two processors ever round differently, the host also sends the state itself,
/// part by part, and each round puts everything right again.
/// </summary>
static class Ticks
{
    /// <summary>What changed since the tick before: which craft, which of its six bytes, and those bytes.</summary>
    public static void Sync(StateIo io, CraftInput[] was, CraftInput[] now, StateIo a, StateIo b)
    {
        Span<byte> x = stackalloc byte[6], y = stackalloc byte[6]; byte craft = 0;
        if (!io.Reading) for (int i = 0; i < now.Length; i++) if (!was[i].Equals(now[i])) craft |= (byte)(1 << i);
        io.Y(ref craft);
        for (int i = 0; i < now.Length; i++)
        {
            if ((craft >> i & 1) == 0) { if (io.Reading) now[i] = was[i]; continue; }
            was[i].Sync(a.Write()); a.Bytes.CopyTo(x); byte bits = 0;
            if (!io.Reading) { now[i].Sync(b.Write()); b.Bytes.CopyTo(y); for (int k = 0; k < 6; k++) if (x[k] != y[k]) bits |= (byte)(1 << k); }
            io.Y(ref bits); for (int k = 0; k < 6; k++) if ((bits >> k & 1) != 0) { io.Y(ref y[k]); x[k] = y[k]; }
            if (io.Reading) now[i].Sync(a.Read(x));
        }
    }
}

/// <summary>The host's side of a race. One tick: ask Remote for each guest, tick the race, then call Ticked with what was used.</summary>
public sealed class HostRace(RaceSim sim, byte id)
{
    /// <summary>Longest a guest's last input is repeated when nothing arrives, in ticks. After that the computer drives until they are back.</summary>
    public const int Patience = 45;
    const int Room = 760;
    sealed class Guest { public int Seat, Craft, Got, Told, Margin = 99, MarginNow = 99, Since; public readonly SortedDictionary<int, CraftInput> Next = []; public CraftInput Last; public bool Fire, Slam, Shield, Heard; }
    readonly Dictionary<object, Guest> _guests = []; readonly List<CraftInput[]> _log = [new CraftInput[sim.Craft.Length]]; readonly StateIo _w = new(), _r = new(), _a = new(16), _b = new(16); int _part;
    public RaceSim Sim => sim; public byte Id => id; public int Tick => _log.Count - 1;
    /// <summary>who is any object that stands for the guest's line. seat is their player number.</summary>
    public void Seat(object who, int seat) { int c = Array.FindIndex(sim.Craft, x => x.Player == seat); _guests[who] = new() { Seat = seat, Craft = c }; }
    public void Leave(object who) => _guests.Remove(who);

    /// <summary>Input of a guest for the tick about to run, or null if the computer has to drive their craft.</summary>
    public CraftInput? Remote(int seat)
    {
        foreach (var g in _guests.Values)
        {
            if (g.Seat != seat || g.Craft < 0) continue; int t = Tick + 1; if (!g.Heard) return null;
            if (++g.Since > 30) { g.Margin = g.MarginNow; g.MarginNow = 99; g.Since = 0; } g.MarginNow = Math.Min(g.MarginNow, g.Got - t);
            while (g.Next.Count > 0 && g.Next.First().Key is var k && k < t) g.Next.Remove(k);
            if (g.Next.Remove(t, out var i)) g.Last = i; else if (t - g.Got > Patience) return null; else i = g.Last;
            // A press that came too late still counts, a tick or two after it was made.
            i.Fire |= g.Fire; i.Slam |= g.Slam; i.Shield |= g.Shield; g.Fire = g.Slam = g.Shield = false; return i;
        }
        return null;
    }
    /// <summary>used must be Rounded, or guests would drive by other numbers than the host.</summary>
    public void Ticked(CraftInput[] used) => _log.Add([.. used]);

    public void Take(object who, ReadOnlySpan<byte> data)
    {
        if (!_guests.TryGetValue(who, out var g)) return; _r.Read(data); byte race = 0, n = 0; int told = 0, newest = 0; _r.Y(ref race); _r.I(ref told); _r.I(ref newest); _r.Y(ref n);
        if (_r.Bad || race != id || told < 0 || told > Tick || newest < 0 || newest > Tick + 600) return; g.Told = Math.Max(g.Told, told); g.Heard = true;
        for (int k = 0; k < n; k++)
        {
            var i = default(CraftInput); i.Sync(_r); if (_r.Bad) return; int t = newest - k; if (t <= g.Got) continue;
            if (t > Tick) g.Next[t] = i; else { g.Fire |= i.Fire && !g.Last.Fire; g.Slam |= i.Slam && !g.Last.Slam; g.Shield |= i.Shield && !g.Last.Shield; }
        }
        // Input that is late still tells what the guest is doing now.
        if (newest > g.Got) { if (newest <= Tick && n > 0) { var i = default(CraftInput); _r.Read(data); _r.Raw(10); i.Sync(_r); g.Last = i with { Fire = false, Slam = false }; } g.Got = newest; }
    }

    /// <summary>What this guest needs next: every tick they have not confirmed, and one part of the state. Call it once per frame.</summary>
    public ReadOnlySpan<byte> For(object who)
    {
        if (!_guests.TryGetValue(who, out var g)) return default; _w.Write(); byte race = id; int from = g.Told + 1, top = Tick; sbyte m = (sbyte)Math.Clamp(Math.Min(g.Margin, g.MarginNow), -100, 100); byte mb = unchecked((byte)m); _w.Y(ref race); _w.I(ref top); _w.Y(ref mb); _w.I(ref from);
        int t = from; for (; t <= Tick && _w.Length < Room; t++) { byte more = 1; _w.Y(ref more); Ticks.Sync(_w, _log[t - 1], _log[t], _a, _b); } byte end = 0; _w.Y(ref end);
        // The state belongs to the newest tick, so it only helps if that tick is in here too.
        if (t > Tick && Tick > 0) { byte p = (byte)_part; _w.Y(ref p); sim.SyncPart(_w, _part); }
        return _w.Bytes;
    }
    /// <summary>Goes on to the next part of the state. Call after all guests have been served.</summary>
    public void Served() => _part = (_part + 1) % sim.Parts;
    public (int margin, int behind) About(object who) => _guests.TryGetValue(who, out var g) ? (Math.Min(g.Margin, g.MarginNow), Tick - g.Told) : (0, 0);
}

/// <summary>A guest's side of a race. seat is their player number, or -1 to watch.</summary>
public sealed class GuestRace
{
    /// <summary>Furthest the picture runs ahead of what is known, in ticks. Beyond that it waits for the host.</summary>
    public const int Furthest = 42; const int Target = 2, CatchUp = 240;
    readonly byte _id; readonly int _me; readonly StateIo _w = new(), _r = new(), _a = new(16), _b = new(16);
    readonly List<CraftInput[]> _log; readonly Dictionary<int, (int part, byte[] data)> _parts = []; readonly CraftInput[] _mine = new CraftInput[256]; readonly CraftInput[] _guess; readonly List<(Ev kind, int b, int at)> _told = []; readonly Vector3[] _old;
    int _top, _margin = 99; float _calm; bool _fresh; double _acc;
    /// <summary>What is known to have happened.</summary>
    public RaceSim Truth { get; }
    /// <summary>What is on screen.</summary>
    public RaceSim Shown { get; }
    public int Known { get; private set; } public int Now { get; private set; }
    /// <summary>How far each craft on screen was moved when the shown race started again. The picture eases it away.</summary>
    public Vector3[] Jump { get; }
    /// <summary>What to show and play in this tick: the driver's own deeds at once, everything else when it is known.</summary>
    public List<RaceEvent> Events { get; } = [];
    /// <summary>State parts that differed from ours. Stays 0 between machines that calculate alike.</summary>
    public int Repairs { get; private set; }
    /// <summary>Nothing new from the host for so long that the picture stands still.</summary>
    public bool Waiting => Now - Known >= Furthest;
    /// <summary>The host has begun.</summary>
    public bool Started => _log.Count > 1;

    public GuestRace(RaceConfig cfg, byte id, int seat)
    {
        _id = id; Truth = new RaceSim(cfg); Shown = Truth.Ahead(); _me = seat < 0 ? -1 : Array.FindIndex(cfg.Entrants, e => e.Player == seat); int n = cfg.Entrants.Length; _log = [new CraftInput[n]]; _guess = new CraftInput[n]; Jump = new Vector3[n]; _old = new Vector3[n];
    }

    public void Take(ReadOnlySpan<byte> data)
    {
        _r.Read(data); byte race = 0, m = 0; int top = 0, from = 0; _r.Y(ref race); _r.I(ref top); _r.Y(ref m); _r.I(ref from); if (_r.Bad || race != _id || from < 1 || from > _log.Count || top > 60 * 60 * 30) return;
        int t = from; bool got = false;
        for (byte more = 0; ; t++)
        {
            _r.Y(ref more); if (_r.Bad) return; if (more == 0) break; var now = new CraftInput[_guess.Length]; Ticks.Sync(_r, _log[t - 1], now, _a, _b); if (_r.Bad) return; if (t == _log.Count) { _log.Add(now); got = true; }
        }
        if (top >= _top) { _top = top; _margin = unchecked((sbyte)m); }
        if (t > top && _r.Left > 1) { byte p = 0; _r.Y(ref p); if (top > Known) _parts[top] = (p, _r.Raw(_r.Left).ToArray()); }
        _fresh |= got;
    }

    /// <summary>
    /// How many ticks the picture should move on after this much time. The clock runs up to eight per cent faster or slower, so that this machine's input
    /// reaches the host about two ticks before it is needed.
    /// </summary>
    public int Clock(double delta, double trip)
    {
        int have = _log.Count - 1; if (have < 1) { _acc = 0; return 0; } int lead = _me < 0 ? 0 : (int)Math.Ceiling(trip * Tuning.TickRate) + Target;
        if (Now == 0) { _calm = 1; return Math.Min(Furthest, lead) + Math.Max(1, have); }
        // Someone who only watches stays a tick behind the newest news, and guesses only to bridge a gap.
        double off = _me < 0 ? have - 1 - Now : _margin >= 99 ? 0 : Target - _margin; _calm -= (float)delta; int hop = 0;
        if (_calm <= 0 && off > 8) { hop = (int)Math.Min(off, 20); _calm = (float)trip + .7f; }
        if (Now < have - 1) hop = Math.Max(hop, have + lead - Now);
        _acc = Math.Min(_acc + delta * (1 + Math.Clamp(off, -7, 7) * .012), .25); int n = 0; while (_acc >= Tuning.Dt) { _acc -= Tuning.Dt; n++; } return n + hop;
    }
    /// <summary>Share of the next tick that has passed, for drawing between ticks.</summary>
    public float Between => (float)Math.Clamp(_acc / Tuning.Dt, 0, 1);

    /// <summary>
    /// Works in what the host has told, and starts the shown race again from there. Call before each Step. onTruth runs after every known tick, while its
    /// events can be read: grudges count here and nowhere else.
    /// </summary>
    public void Rewind(Action<RaceSim>? onTruth)
    {
        Events.Clear(); Array.Clear(Jump); if (!_fresh) return; int upTo = Math.Min(_log.Count - 1, Known + CatchUp);
        while (Known < upTo)
        {
            Truth.Tick(_log[Known + 1]); Known++; onTruth?.Invoke(Truth); foreach (var e in Truth.Events) if (!Own(e) || !Seen(e, Known, 12)) Events.Add(e);
            if (_parts.Remove(Known, out var p) && Truth.ReadPart(p.data, p.part)) Repairs++;
        }
        _fresh = Known < _log.Count - 1; if (_parts.Count > 64) foreach (int k in _parts.Keys.Where(k => k <= Known).ToArray()) _parts.Remove(k);
        bool behind = Now < Known; if (behind) Now = Known; for (int i = 0; i < _old.Length; i++) _old[i] = Shown.Craft[i].Pos;
        Shown.CopyFrom(Truth); for (int t = Known + 1; t <= Now; t++) Shown.Tick(Guess(t)); if (!behind) for (int i = 0; i < _old.Length; i++) Jump[i] = _old[i] - Shown.Craft[i].Pos;
    }
    /// <summary>Moves the shown race on by one tick with the driver's newest input. False while it has to wait for the host.</summary>
    public bool Step(CraftInput mine)
    {
        if (Waiting) return false; Now++; _mine[Now & 255] = mine.Rounded(); Shown.Tick(Guess(Now)); foreach (var e in Shown.Events) if (Own(e) && !Seen(e, Now, 12)) { Events.Add(e); _told.Add((e.Kind, e.B, Now)); }
        if (_told.Count > 64) _told.RemoveRange(0, 32); return true;
    }
    CraftInput[] Guess(int t) { _log[^1].CopyTo(_guess, 0); if (_me >= 0 && !Truth.Craft[_me].Finished) _guess[_me] = _mine[t & 255]; return _guess; }
    /// <summary>Things that come from the driver's own hands or from the starter's clock. They are right nearly always, and late they would feel wrong.</summary>
    bool Own(in RaceEvent e) => e.Kind is Ev.CountdownBeep or Ev.Go || _me >= 0 && e.A == _me && e.Kind is Ev.TurboOn or Ev.TurboEmpty or Ev.ShieldUp or Ev.ShieldEmpty or Ev.Fired or Ev.Slammed or Ev.WaterWall or Ev.Launched or Ev.Landed or Ev.WallHit or Ev.PadTaken;
    bool Seen(in RaceEvent e, int at, int near) { for (int i = _told.Count - 1; i >= 0; i--) { var (k, b, t) = _told[i]; if (k == e.Kind && b == e.B && Math.Abs(t - at) <= near && (k is not (Ev.WallHit or Ev.PadTaken) || Math.Abs(t - at) <= 5)) return true; } return false; }

    /// <summary>What the host needs from us: how much we know, and our input for the last ticks, newest first. Call it once per frame.</summary>
    public ReadOnlySpan<byte> ForHost()
    {
        _w.Write(); byte race = _id, n = (byte)(_me < 0 ? 0 : Math.Min(Math.Min(Now, 24), Math.Max(4, Now - Known + 4))); int told = _log.Count - 1, now = Now; _w.Y(ref race); _w.I(ref told); _w.I(ref now); _w.Y(ref n);
        for (int k = 0; k < n; k++) _mine[Now - k & 255].Sync(_w); return _w.Bytes;
    }
}
