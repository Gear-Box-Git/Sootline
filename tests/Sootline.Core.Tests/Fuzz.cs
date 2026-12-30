using System.Numerics;
namespace Sootline.Core.Tests;

/// <summary>Ways to hold the pad badly. Each one is something a person, a broken pad or a cheat could send.</summary>
public enum Hands : byte { Rival, Cruise, Noise, Twitch, Idle, HoldAll, Broken, Reverse, WrongWay, LineDancer, SpinAtLine, FireAtLine, LapFarmer, WallHugger, OutToSea, SlamAlways, ShieldTap }

/// <summary>One race worth of trouble, fully decided by its number and seed.</summary>
public sealed record FuzzCase(int Number, string Course, SpeedClass Class, RaceMode Mode, int Craft, int Laps, int Players, bool Pokes, ulong Seed)
{
    public static FuzzCase Make(int number, ulong seed, string[] courses)
    {
        // Course and class go round in turn, so any run of 4 x courses covers them all. The rest is drawn.
        var r = new Rng(seed * 1_000_003 + (ulong)number); var modes = Enum.GetValues<RaceMode>(); var mode = modes[(number + number / modes.Length) % modes.Length]; int n = mode == RaceMode.Duel ? 2 : mode == RaceMode.TimeAttack ? 1 : (r.Int(5) switch { 0 => 1, 1 => 2, 2 => 3, _ => 8 });
        return new(number, courses[number % courses.Length], (SpeedClass)(number / courses.Length % 4), mode, n, mode == RaceMode.Elimination ? 3 + r.Int(3) : 1 + r.Int(3), r.Int(Math.Min(4, n) + 1), r.Chance(.5f), r.NextUlong());
    }
    public override string ToString() => $"case {Number}: {Course} {Class} {Mode}, {Craft} craft, {Laps} laps, {Players} players{(Pokes ? ", poked" : "")}";
}

/// <summary>Sends bad input to real races and checks after every tick that nothing impossible has happened. Used by the tests (a few cases) and by sootsim fuzz (as many as you like).</summary>
public static class Fuzz
{
    sealed class Driver(RaceSim sim, int me, Hands hands, Rng rng, IPilot rival)
    {
        public Hands Hands => hands;
        readonly CruisePilot _cruise = new(); CraftInput _held; int _wait; bool _flip;
        float Axis() => rng.Int(6) switch { 0 => float.NaN, 1 => float.PositiveInfinity, 2 => float.NegativeInfinity, 3 => rng.Range(-1e30f, 1e30f), 4 => -1, _ => rng.Range(-3, 3) };
        public CraftInput Think()
        {
            var c = sim.Craft[me]; var go = _cruise.Think(sim, c); float L = sim.Course.LapLength, s = sim.Course.Routes[c.RouteId].ToMain(c.S); if (sim.Course.Main.Closed) s = MathX.LoopDelta(0, s, L); else s -= sim.StartLine + sim.RaceLength; bool line = MathF.Abs(s) < 90; int t = (int)(sim.Clock * 60);
            switch (hands)
            {
                case Hands.Rival: return rival.Think(sim, c);
                case Hands.Cruise: return go with { Fire = t % 40 == 0, Slam = t % 260 == 0 };
                case Hands.Noise: if (_wait-- <= 0) { _wait = rng.Int(40); _held = new() { Steer = rng.Range(-1, 1), Accel = rng.Next(), Brake = rng.Chance(.2f) ? rng.Next() : 0, AirLeft = rng.Chance(.3f) ? rng.Next() : 0, AirRight = rng.Chance(.3f) ? rng.Next() : 0, Turbo = rng.Chance(.4f), Fire = rng.Chance(.4f), Shield = rng.Chance(.3f), Slam = rng.Chance(.3f) }; } return _held;
                case Hands.Twitch: return go with { Steer = go.Steer + rng.Range(-1, 1), Turbo = rng.Chance(.5f), Fire = rng.Chance(.5f), Shield = rng.Chance(.5f), Slam = rng.Chance(.5f) };
                case Hands.Idle: return default;
                case Hands.HoldAll: return new() { Steer = go.Steer, Accel = 1, Brake = me % 2, AirLeft = 1, AirRight = 1, Turbo = true, Fire = true, Shield = true, Slam = true };
                case Hands.Broken: return rng.Chance(.5f) ? go with { Turbo = true } : new() { Steer = Axis(), Accel = Axis(), Brake = Axis(), AirLeft = Axis(), AirRight = Axis(), Turbo = rng.Chance(.5f), Fire = rng.Chance(.5f), Shield = rng.Chance(.5f), Slam = rng.Chance(.5f) };
                case Hands.Reverse: return t / 400 % 2 == 0 ? new() { Brake = 1, Steer = -go.Steer } : go;
                case Hands.WrongWay: return t / 900 % 3 == 0 ? go : new() { Accel = 1, Turbo = true, Steer = Vector3.Dot(c.Fwd, sim.Course.Routes[c.RouteId].At(c.S).Fwd) > -.9f ? 1 : 0, AirRight = Vector3.Dot(c.Fwd, sim.Course.Routes[c.RouteId].At(c.S).Fwd) > -.9f ? 1 : 0 };
                case Hands.LineDancer: if (!line) return go; if (s > 25) _flip = true; if (s < -25) _flip = false; if (c.Lap > 0 && t % 4000 > 2500) _flip = false; return _flip ? new() { Brake = 1 } : go;
                case Hands.SpinAtLine: return line && t % 3000 < 1500 ? new() { Accel = .5f, Steer = 1, AirRight = 1 } : go;
                case Hands.FireAtLine: return go with { Fire = MathF.Abs(s) < 200 && t % 2 == 0, Slam = line, Shield = MathF.Abs(s) < 20, Turbo = line };
                case Hands.LapFarmer: return s is > 5 and < 200 && t % 5000 < 3000 ? new() { Brake = 1, Turbo = true } : go with { Turbo = true };
                case Hands.WallHugger: return new() { Accel = 1, Steer = t / 600 % 2 == 0 ? 1 : -1, Turbo = true };
                case Hands.OutToSea: return new() { Accel = 1, AirLeft = t % 500 < 60 ? 1 : 0, Shield = t % 200 < 100 };
                case Hands.SlamAlways: return go with { Slam = t % 2 == 0, Turbo = c.Airborne };
                default: return go with { Shield = t % 12 < 9, Fire = t % 12 == 10 };
            }
        }
    }

    sealed class Watch
    {
        public readonly double[] Mark; public readonly Vector3[] From; public readonly float[] Since, WreckAt, FarSince; public readonly int[] Lap, Shown; public readonly bool[] Poked; public bool Storm;
        public Watch(int n) { Mark = new double[n]; From = new Vector3[n]; Since = new float[n]; WreckAt = new float[n]; FarSince = new float[n]; Lap = new int[n]; Shown = new int[n]; Poked = new bool[n]; Array.Fill(WreckAt, -1); }
    }

    /// <summary>Null when all is well, else the first thing that went wrong and when.</summary>
    public static string? Run(FuzzCase k, bool replay)
    {
        RaceSim? sim = null;
        try
        {
            var ids = Pilots.All.Select(p => p.Id).ToArray(); var rng = new Rng(k.Seed);
            var parts = PartList.All; CraftStats Build() { var fit = PartList.Starters.ToArray(); if (rng.Chance(.5f)) foreach (var s in Enum.GetValues<PartSlot>()) { var l = parts.Where(p => p.Slot == s).ToArray(); fit[(int)s] = l[rng.Int(l.Length)]; } return PartList.Stats(fit); }
            var cfg = new RaceConfig
            {
                Course = TestCourses.Get(k.Course), Class = k.Class, Mode = k.Mode, Laps = k.Laps, Seed = k.Seed, Weapons = k.Mode != RaceMode.TimeAttack && rng.Chance(.95f),
                Entrants = [.. Enumerable.Range(0, k.Craft).Select(i => new Entrant { PilotId = ids[i], Player = i < k.Players ? i : -1, Team = k.Mode == RaceMode.Teams ? i % 4 : -1, FullTurboStart = rng.Chance(.2f), Stats = Build() })]
            };
            sim = new RaceSim(cfg); ulong first = 0;
            for (int pass = 0; pass < (replay ? 2 : 1); pass++)
            {
                if (pass > 0) sim.Restart();
                var (bad, hash) = Drive(sim, k); if (bad != null) return $"{k}: {bad} at {sim.Clock:F2}";
                if (pass == 0) first = hash; else if (hash != first) return $"{k}: the second run was not the first run again";
            }
            return null;
        }
        catch (Exception e) { return $"{k}: {e.GetType().Name} {e.Message} at {sim?.Clock:F2} {string.Join(" < ", (e.StackTrace ?? "").Split('\n').Where(l => l.Contains("Sootline")).Take(3).Select(l => l.Trim()))}"; }
    }

    static (string?, ulong) Drive(RaceSim sim, FuzzCase k)
    {
        int n = sim.Craft.Length; var rng = new Rng(k.Seed ^ 0xF022); var rivals = Rivals.Field(sim, (Difficulty)rng.Int(3)); var all = Enum.GetValues<Hands>();
        // At least one craft gets round, so every race reaches its results. Alone, it is the odd one out that gets tested.
        var drive = Enumerable.Range(0, n).Select(i => new Driver(sim, i, n > 1 && i == n - 1 ? Hands.Rival : all[rng.Int(all.Length)], new Rng(k.Seed + (ulong)i * 31), rivals[i])).ToArray();
        var w = new Watch(n); var inp = new CraftInput[n]; ulong hash = 14695981039346656037; var cfg = sim.Config;
        var marks = new GrudgeTracker(GrudgeState.New(), cfg.Entrants, cfg.Mode); var tally = new RaceTally(0); var debts = new PartyGrudges(new DebtBook(), [.. cfg.Entrants.Select(e => new PartyRacer(e.PilotId, e.PilotId, e.Player >= 0, e.Team))], cfg.Mode);
        // Practice never ends by itself. Everything else must.
        float stop = k.Mode == RaceMode.Practice ? 120 : 1000; bool tail = false;
        while (sim.Clock < stop)
        {
            for (int i = 0; i < n; i++) inp[i] = drive[i].Think();
            if (k.Pokes && sim.Started && rng.Chance(1 / 500f)) Poke(sim, rng, w);
            sim.Tick(inp); marks.Consume(sim.Events, sim.Clock); tally.Consume(sim.Events); debts.Consume(sim);
            if (Check(sim, w, debts, marks) is { } bad) return ($"{bad} [{string.Join(' ', drive.Select(d => d.Hands))}]", 0);
            if ((sim.Events.Count > 0 || sim.Clock * 6 % 10 < .1f) && n > 0) foreach (var c in sim.Craft) { Mix(c.Pos.X); Mix(c.Pos.Y); Mix(c.Pos.Z); Mix(c.Hull); Mix((float)c.Progress); }
            if (sim.Over) { if (tail) break; tail = true; if (Results(sim) is { } wrong) return (wrong, 0); }
        }
        void Mix(float v) { hash = (hash ^ BitConverter.SingleToUInt32Bits(v)) * 1099511628211; }
        if (!sim.Over && k.Mode != RaceMode.Practice) return ("the race never ended", 0);
        marks.Commit(); debts.Commit(); debts.FindDuel(); return (Results(sim), hash);
    }

    /// <summary>Sudden bad luck that is hard to reach by driving: everyone wrecked at once, no hull left, live charges, a full rack, thrown in the air.</summary>
    static void Poke(RaceSim sim, Rng rng, Watch w)
    {
        int what = rng.Int(6);
        foreach (var c in sim.Craft)
        {
            if (c.State != CraftState.Racing) continue;
            switch (what)
            {
                case 0: c.State = CraftState.Wrecked; c.StateTime = 0; c.Hull = 0; c.Charged = false; break;
                case 1: c.Hull = 1; break;
                case 2: if (sim.Course.HasStorm && sim.Config.Weapons) { c.Charge(rng.Range(.1f, 9)); w.Storm = true; } break;
                case 3: c.TryLoad(PadKind.Hound); c.TryLoad(PadKind.Slug); c.TryLoad(PadKind.Hound); break;
                case 4: c.Pos.Y += rng.Range(2, 25); break;
                default: c.Vel = -c.Vel; w.Since[c.Index] = sim.Clock; break; // Thrown backwards, so give it time to turn round.
            }
        }
    }

    static bool Fine(Vector3 v) => float.IsFinite(v.X + v.Y + v.Z);
    static string? Check(RaceSim sim, Watch w, PartyGrudges debts, GrudgeTracker marks)
    {
        int n = sim.Craft.Length, live = 0; float now = sim.Clock; bool closed = sim.Course.Main.Closed;
        foreach (var e in sim.Events)
        {
            if (e.A < -1 || e.A >= n || e.B < -1 || e.B >= n) return $"{e.Kind} names craft {e.A}, {e.B}"; if (!float.IsFinite(e.Value) || !Fine(e.Pos)) return $"{e.Kind} carries a broken number";
            if (e.Kind is Ev.RocketHit or Ev.SlamHit or Ev.WaterWallHit && e.A == e.B) return $"{e.Kind} on oneself";
            if (e.Kind is Ev.RocketHit or Ev.SlamHit or Ev.WaterWallHit && sim.Craft[e.A].Team >= 0 && sim.Craft[e.A].Team == sim.Craft[e.B].Team) return $"{e.Kind} between team mates";
            if (e.Kind == Ev.ChargePassed && e.Value < Tuning.ChargePassMin - .001f) return $"a charge passed with {e.Value:F2} s left";
            if (e.Kind == Ev.Wrecked) w.WreckAt[e.B] = now; if (e.Kind == Ev.Eliminated) w.WreckAt[e.A] = -1; // Going out ends the wait, and what comes later is another wreck.
            if (e.Kind == Ev.Rejoined && w.WreckAt[e.A] >= 0) { float d = now - w.WreckAt[e.A]; w.WreckAt[e.A] = -1; if (d is < 2.95f or > 3.05f) return $"a wreck cost {d:F2} s"; }
            if (e.Kind == Ev.LapDone && closed && e.Value < sim.Course.LapLength * .75f / (sim.TopSpeed * 1.5f)) return $"craft {e.A} did a lap in {e.Value:F1} s";
            if (e.Kind is Ev.Reset or Ev.Rejoined or Ev.Arrived) { w.Since[e.A] = now; w.From[e.A] = sim.Craft[e.A].Pos; w.FarSince[e.A] = now; }
        }
        int places = 0;
        foreach (var c in sim.Craft)
        {
            string who = $"craft {c.Index} ({c.PilotId})";
            if (!Fine(c.Pos) || !Fine(c.Vel) || !Fine(c.Fwd) || !Fine(c.Up) || !double.IsFinite(c.Progress) || !float.IsFinite(c.S + c.Lat + c.Steer + c.Speed + c.ForwardSpeed + c.Height + c.Wobble + c.SpinAngle)) return $"{who} has a broken number";
            if (MathF.Abs(c.Fwd.Length() - 1) > .01f || MathF.Abs(c.Up.Length() - 1) > .01f) return $"{who} is bent: {c.Fwd.Length():F3} {c.Up.Length():F3}";
            if (c.TurboTank < 0 || c.TurboTank > c.TurboCapacity + .001f || c.ShieldTank < 0 || c.ShieldTank > c.ShieldCapacity + .001f || c.Hull < 0 || c.Hull > c.HullCapacity + .001f || c.ShotCount is < 0 or > Tuning.MaxShots) return $"{who} holds too much or too little: turbo {c.TurboTank} shield {c.ShieldTank} hull {c.Hull} shots {c.ShotCount}";
            if (c.ForwardSpeed > sim.TopSpeed * 1.9f) return $"{who} reached {c.ForwardSpeed:F0} m/s";
            if (c.Lap < w.Lap[c.Index] || c.Lap > sim.Laps) return $"{who} went from lap {w.Lap[c.Index]} to {c.Lap}"; if (c.Lap > w.Lap[c.Index] + 1) return $"{who} skipped a lap"; w.Lap[c.Index] = c.Lap;
            if (closed && c.Lap > 0 && !c.Finished && !c.Out && c.Progress > c.Lap * (double)sim.Course.LapLength + 1) return $"{who} is {c.Progress:F0} m on but still in lap {c.Lap}";
            if (c.State != CraftState.Racing && c.Charged) return $"{who} holds a charge while {c.State}"; if (c.State != CraftState.Racing && c.ShieldUp) return $"{who} shields while {c.State}";
            if (c.Charged) { live++; if (c.ChargeLeft > Tuning.ChargeTime + .001f) return $"{who} holds {c.ChargeLeft:F1} s of charge"; }
            if (c.State == CraftState.Racing && c.Hull <= 0) return $"{who} races with no hull"; if (c.Finished && c.State != CraftState.Finished) return $"{who} finished but is {c.State}"; places |= 1 << (c.Place - 1);
            if (c.State is CraftState.Eliminated or CraftState.Waiting || !sim.Started) { w.Since[c.Index] = now; w.From[c.Index] = c.Pos; continue; }
            var f = sim.Course.Routes[c.RouteId].At(c.S); if (c.Pos.Y < f.Pos.Y - Tuning.OffCourseDrop - 6) return $"{who} is {f.Pos.Y - c.Pos.Y:F0} m under the course"; if (c.Pos.Y > f.Pos.Y + 160) return $"{who} left for space";
            // Pushing forward and still in the same place four seconds later, with no rescue. Turning circles at full lock is a choice, not a trap.
            if (c.State != CraftState.Racing || c.Input.Accel < .5f || c.Input.Brake > .05f || c.Speed > 8 && MathF.Abs(c.Input.Steer) > .9f || Vector3.Distance(c.Pos, w.From[c.Index]) > 15) { w.Since[c.Index] = now; w.From[c.Index] = c.Pos; }
            else if (now - w.Since[c.Index] > 4) return $"{who} is stuck at {c.S:F0}, lat {c.Lat:F1}, {c.Speed:F1} m/s";
            if (c.State != CraftState.Racing || MathF.Abs(c.Lat) < f.Half + 9 || Vector3.Dot(c.Vel, f.Right) * MathF.Sign(c.Lat) < -2) w.FarSince[c.Index] = now; else if (now - w.FarSince[c.Index] > 2.1f) return $"{who} is lost {MathF.Abs(c.Lat) - f.Half:F0} m off the course";
        }
        if (places != (1 << n) - 1) return "two craft share a place on the road"; for (int i = 0; i < n; i++) if (sim.Craft[sim.Order[i]].Place != i + 1) return "order and places disagree";
        if (sim.PendingStrike.craft >= 0) live++; if (!w.Storm && live > 3) return $"{live} charges at once";
        if (sim.Rockets.Count > n * (int)MathF.Ceiling(Tuning.RocketLife / Tuning.FireCooldown + 1)) return $"{sim.Rockets.Count} rockets in the air"; foreach (var r in sim.Rockets) if (!Fine(r.Pos) || !Fine(r.Vel) || r.Age > Tuning.RocketLife + .1f) return "a broken rocket";
        for (int a = 0; a < n; a++) { if (marks.Score(a) is < MetaRules.MinScore or > MetaRules.MaxScore) return "a grudge left its range"; for (int b = 0; b < n; b++) if (a != b && (debts.Owes(a, b) is < 0 or > MetaRules.MaxMarks || debts.Owes(a, b) > 0 && debts.Owes(b, a) > 0)) return "debts run both ways or past the cap"; }
        return null;
    }

    static string? Results(RaceSim sim)
    {
        var r = sim.Results(); if (r.Length != sim.Craft.Length || r.Select(x => x.Craft).Distinct().Count() != r.Length) return "the table is not one row a craft";
        for (int i = 0; i < r.Length; i++)
        {
            var x = r[i]; if (float.IsNaN(x.Time) || x.Time <= 0) return $"a time of {x.Time}"; int pts = RaceSim.PlacePoints[x.Place - 1] * (x.DoubledByCharge ? 2 : 1); if (x.Points != pts) return $"{x.Points} points for place {x.Place}";
            if (x.DoubledByCharge && !x.Finished) return "a double for someone who did not finish"; if (x.Place > i + 1 || x.Place < i && r[i - 1].Place != x.Place) return $"place {x.Place} in row {i + 1}";
            if (i > 0 && (x.Time < r[i - 1].Time || x.Finished && !r[i - 1].Finished || x.Place < r[i - 1].Place)) return $"row {i + 1} ({x.Time:F2} s, finished {x.Finished}) beats row {i} ({r[i - 1].Time:F2} s, finished {r[i - 1].Finished})";
            if (x.Finished && sim.Config.Mode != RaceMode.Elimination && x.Time < sim.RaceLength * .75f / (sim.TopSpeed * 1.5f)) return $"a race run in {x.Time:F1} s";
        }
        return null;
    }
}
