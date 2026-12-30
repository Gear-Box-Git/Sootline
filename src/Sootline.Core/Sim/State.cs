using System.Numerics;
namespace Sootline.Core;

// Everything that changes during a race, listed once for both directions. Network play copies and corrects races with it.
// StateTests fails when a field is added to the race and forgotten here.

public sealed partial class Craft
{
    public void Sync(StateIo io)
    {
        Input.Sync(io); io.V(ref Pos); io.V(ref Vel); io.V(ref Fwd); io.V(ref Up); io.F(ref Steer); io.F(ref Speed); io.F(ref ForwardSpeed);
        byte st = (byte)State; io.Y(ref st); State = st <= (byte)CraftState.Waiting ? (CraftState)st : CraftState.Racing; io.F(ref StateTime);
        io.S(ref RouteId); io.F(ref S); io.F(ref Lat); io.F(ref Height); io.D(ref Progress); io.S(ref Lap); io.F(ref LapStart); io.F(ref LastLap); io.F(ref BestLap);
        io.S(ref Place); io.F(ref FinishTime); io.I(ref NextGate); io.I(ref GatesMissed); io.F(ref AirTime);
        io.F(ref TurboTank); io.F(ref ShieldTank); io.F(ref Hull); io.F(ref ShieldAge);
        int n = ShotCount; io.S(ref n); ShotCount = Math.Clamp(n, 0, _shots.Length); for (int i = 0; i < _shots.Length; i++) { byte k = (byte)_shots[i]; io.Y(ref k); _shots[i] = k <= (byte)PadKind.Turbo ? (PadKind)k : PadKind.Slug; }
        io.F(ref FireCd); io.F(ref SlamCd); io.F(ref SlamAnim); io.F(ref HitSlow); io.F(ref Protect); io.F(ref WaterSlow); io.F(ref Draft); io.F(ref StuckTime);
        io.I(ref Wrecks); io.I(ref HitsTaken); io.I(ref HitsLanded); io.F(ref Wobble); io.F(ref SpinAngle); io.F(ref ShoveTime); io.S(ref ShoveBy); io.F(ref OutTime); io.F(ref Astray); io.S(ref Quarter);
        io.F(ref ChargeLeft); io.F(ref ChargeImmune); io.S(ref ChargeFrom);
        byte a = Bits(Airborne, TurboOn, ShieldUp, ShieldLocked, Finished, Salvage, TurboWas, _firePrev), b = Bits(_slamPrev, Charged, FinishedCharged); io.Y(ref a); io.Y(ref b);
        Airborne = On(a, 0); TurboOn = On(a, 1); ShieldUp = On(a, 2); ShieldLocked = On(a, 3); Finished = On(a, 4); Salvage = On(a, 5); TurboWas = On(a, 6); _firePrev = On(a, 7); _slamPrev = On(b, 0); Charged = On(b, 1); FinishedCharged = On(b, 2);
    }
    static byte Bits(params ReadOnlySpan<bool> v) { int b = 0; for (int i = 0; i < v.Length; i++) if (v[i]) b |= 1 << i; return (byte)b; }
    static bool On(byte b, int i) => (b >> i & 1) != 0;
    /// <summary>True when every number can be used to go on from and every index points at something.</summary>
    internal bool Sound(RaceSim sim) =>
        float.IsFinite(Pos.LengthSquared() + Vel.LengthSquared() + Fwd.LengthSquared() + Up.LengthSquared() + S + Lat + Speed) && double.IsFinite(Progress) && RouteId >= 0 && RouteId < sim.Course.Routes.Length
        && (sim.Course.Gates.Length == 0 ? NextGate == 0 : NextGate >= 0 && NextGate < sim.Course.Gates.Length) && ShoveBy >= -1 && ShoveBy < sim.Craft.Length && ChargeFrom >= -1 && ChargeFrom < sim.Craft.Length && Place >= 1 && Place <= sim.Craft.Length;
}

public sealed partial class Rocket
{
    public void Sync(StateIo io)
    {
        io.I(ref Id); byte k = (byte)Kind; io.Y(ref k); Kind = k <= (byte)PadKind.Turbo ? (PadKind)k : PadKind.Slug; io.S(ref Owner); io.B(ref Reflected); io.S(ref Target); io.S(ref Aim); io.V(ref Pos); io.V(ref Vel); io.S(ref RouteId); io.F(ref S); io.F(ref Lat); io.F(ref Age);
        io.B(ref Dead); io.F(ref Top); io.F(ref Burn); io.F(ref TimeToTarget); for (int i = 0; i < Impact.Length; i++) io.F(ref Impact[i]); io.I(ref Told);
    }
    internal bool Sound(RaceSim sim) { int n = sim.Craft.Length; return Owner >= 0 && Owner < n && Target >= -1 && Target < n && Aim >= -1 && Aim < n && RouteId >= 0 && RouteId < sim.Course.Routes.Length && float.IsFinite(Pos.LengthSquared() + Vel.LengthSquared() + S + Lat) && Vel.LengthSquared() > 1e-4f; }
}

public sealed partial class WaterField
{
    readonly bool _borrowed;
    /// <summary>True for a view on another race’s sea.</summary>
    public bool Lent => _borrowed;
    /// <summary>A second view on this sea for looking a few ticks ahead. It shares the grid, so it costs nothing, and it leaves no wakes.</summary>
    internal WaterField Lend(WaterSpec spec) => new(spec, this);
    /// <summary>Walls and swell. The grid of a million points is not in here: every machine carves its own from the same wakes.</summary>
    public void Sync(StateIo io, int craft)
    {
        float amp = SwellAmp; int level = SwellLevel; io.F(ref amp); io.F(ref _swellTo); io.S(ref level); SwellAmp = amp; SwellLevel = level;
        int n = Walls.Count; io.S(ref n); n = Math.Clamp(n, 0, 8); if (io.Reading) Walls.Clear();
        for (int i = 0; i < n; i++)
        {
            var w = io.Reading ? default : Walls[i]; io.V(ref w.Pos); io.V(ref w.Dir); io.F(ref w.Age); io.S(ref w.Owner); io.B(ref w.Spent); io.F(ref w.SpentAge);
            if (io.Reading && !io.Bad && w.Owner >= 0 && w.Owner < craft && float.IsFinite(w.Pos.LengthSquared() + w.Dir.LengthSquared() + w.Age)) Walls.Add(w);
        }
    }
}

public sealed partial class RaceSim
{
    /// <summary>A race that runs a few ticks ahead of this one. It starts as a copy, and Load brings it back in step. It shares this race’s sea.</summary>
    public RaceSim Ahead() { var s = new RaceSim(Config, Water); s.CopyFrom(this); return s; }
    readonly StateIo _copy = new();
    /// <summary>Takes over the whole state of a race with the same config.</summary>
    public void CopyFrom(RaceSim o)
    {
        _copy.Write(); o.SyncRest(_copy); foreach (var c in o.Craft) c.Sync(_copy); o.SyncRockets(_copy);
        _copy.Again(); SyncRest(_copy); foreach (var c in Craft) c.Sync(_copy); SyncRockets(_copy);
    }

    /// <summary>Everything but craft and rockets.</summary>
    void SyncRest(StateIo io)
    {
        float time = Time; bool over = Over; int lap = LeaderLap; io.F(ref time); io.B(ref over); io.S(ref lap); Time = time; Over = over; LeaderLap = lap;
        Rng.Sync(io); io.S(ref _finished); io.I(ref _nextRocket); io.F(ref _overTimer); io.S(ref _outs); io.F(ref _quiet); io.S(ref _drills); io.F(ref _grace); io.F(ref _sinceWinner);
        io.F(ref _strikeWait); io.S(ref _strikeTarget); io.F(ref _strikeWarn); if (_strikeTarget < -1 || _strikeTarget >= Craft.Length) _strikeTarget = -1;
        for (int i = 0; i < Order.Length; i++) io.S(ref Order[i]);
        for (int i = 0; i < PadTimers.Length; i++) io.F(ref PadTimers[i]);
        Water?.Sync(io, Craft.Length);
    }
    void SyncRockets(StateIo io)
    {
        int n = Rockets.Count; io.S(ref n); if (!io.Reading) { foreach (var r in Rockets) r.Sync(io); return; }
        // Rockets are reused, or looking ahead sixty times a second would make garbage all race.
        n = Math.Clamp(n, 0, 64); while (Rockets.Count > n) { _spare.Push(Rockets[^1]); Rockets.RemoveAt(Rockets.Count - 1); }
        while (Rockets.Count < n) Rockets.Add(_spare.Count > 0 ? _spare.Pop() : new Rocket(Craft.Length));
        foreach (var r in Rockets) r.Sync(io); Rockets.RemoveAll(r => io.Bad || !r.Sound(this));
    }
    readonly Stack<Rocket> _spare = [];

    /// <summary>
    /// The race in parts small enough for one datagram each: part i is craft i, then come the rockets, then all the rest. The host sends them in turn. Each
    /// stands for itself, so a lost one is made good by the next round.
    /// </summary>
    public int Parts => Craft.Length + 2;
    public void SyncPart(StateIo io, int part) { if (part < Craft.Length) Craft[part].Sync(io); else if (part == Craft.Length) SyncRockets(io); else SyncRest(io); }
    /// <summary>
    /// Takes over one part. Returns true if anything differed from what was here. Data that makes no sense is refused and changes nothing.
    /// </summary>
    public bool ReadPart(ReadOnlySpan<byte> data, int part)
    {
        if (part < 0 || part >= Parts) return false; _part.Write(); SyncPart(_part, part); if (_part.Bytes.SequenceEqual(data)) return false;
        _was.Read(_part.Bytes); _part.Read(data); SyncPart(_part, part); if (!_part.Bad && _part.Left == 0 && Fine()) return true; SyncPart(_was, part); return false;
        bool Fine()
        {
            if (part < Craft.Length) return Craft[part].Sound(this); if (part == Craft.Length) return true; if (!float.IsFinite(Time) || Time < 0) return false;
            int seen = 0; foreach (int i in Order) { if (i < 0 || i >= Craft.Length) return false; seen |= 1 << i; } return seen == (1 << Craft.Length) - 1;
        }
    }
    readonly StateIo _part = new(2048), _was = new(2048);
}
