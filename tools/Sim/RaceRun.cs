using System.Diagnostics;
using Sootline.Core;
using Sootline.Core.Tests;
namespace Sootline.Sim;

/// <summary>What one craft did in one race.</summary>
public sealed class CraftLog
{
    public string Pilot = ""; public int Place, Grid; public float Time, BestLap; public bool Finished;
    public int Hits, HitsTaken, HitsOnSeven, HitsOnFeuds, HitsOnAllies, Fired, Slams, SlamHits, Shields, Blocks, Perfects, Covers, WallHits, Wrecks, Resets, Bumps, Launches, Branches, Pads, GatesMissed, WaterWalls, WaterWallHits;
    public int ByRocket, BySlam, ByWater, ByCharge; public int Strikes, Passed, Grounded, Burst; public bool ChargedFinish;
    public float Stuck, LongStuck, Air, Lead; public bool Out;
}

/// <summary>The ways to race a campaign covers. Party has two to four seats, live debts and a real duel when one is owed.</summary>
public enum Kind : byte { Race, Teams, Elimination, Party, Duel, TimeTrial }

public sealed class RaceLog
{
    public Kind Kind; public Difficulty Difficulty; public float DuelTime = -1; public int Marks, Paybacks;
    public string Course = ""; public SpeedClass Class; public ulong Seed; public string? Failure; public float Clock; public int LeadChanges, Overtakes, MaxHunters;
    public double ThinkMicros; public long Ticks, ThinkBytes; public CraftLog[] Craft = []; public float[] Times = [];
}

public sealed record RunOptions(Difficulty Difficulty, string Seven, bool Grudges, bool Weapons, int Laps, Kind Kind = Kind.Race);

public static class RaceRun
{
    public static readonly string[] Pilots = [.. Sootline.Core.Pilots.All.Select(p => p.Id)];
    public static Course Course(string id) => TestCourses.Get(id);

    public static RaceLog Run(string course, SpeedClass cls, ulong seed, RunOptions o, Action<RaceSim>? each = null, PartySession? night = null)
    {
        var log = new RaceLog { Course = course, Class = cls, Seed = seed, Kind = o.Kind, Difficulty = o.Difficulty };
        try { Go(log, o, each, night); } catch (Exception e) { log.Failure = "exception: " + e.GetType().Name + " " + e.Message + " @" + e.StackTrace?.Split('\n')[0].Trim(); }
        return log;
    }

    /// <summary>One evening with the same people: race after race, each with its duel, debts and lent parts carried on.</summary>
    public static RaceLog[] Night(string[] courses, SpeedClass cls, ulong seed, RunOptions o, int seats)
    {
        var rng = new Rng(seed * 17 + 3); var p = (string[])Pilots.Clone(); for (int i = p.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (p[i], p[j]) = (p[j], p[i]); }
        var night = PartySession.Guests(p[..seats], seed); return [.. courses.Select((c, i) => Run(c, cls, seed * 100 + (ulong)i, o with { Kind = Kind.Party }, null, night))];
    }

    static void Go(RaceLog log, RunOptions o, Action<RaceSim>? each, PartySession? night)
    {
        var grid = (string[])Pilots.Clone(); var rng = new Rng(log.Seed * 31 + 5);
        for (int i = grid.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (grid[i], grid[j]) = (grid[j], grid[i]); }
        RaceConfig cfg;
        if (o.Kind == Kind.Party) { night ??= PartySession.Guests(grid[..(2 + rng.Int(3))], log.Seed); cfg = night.BuildRace(Course(log.Course), log.Class, RaceMode.Race, o.Laps); grid = [.. cfg.Entrants.Select(e => e.PilotId)]; }
        else
        {
            var mode = o.Kind switch { Kind.Teams => RaceMode.Teams, Kind.Elimination => RaceMode.Elimination, Kind.Duel => RaceMode.Duel, Kind.TimeTrial => RaceMode.TimeAttack, _ => RaceMode.Race };
            if (o.Kind == Kind.Duel) grid = grid[..2]; if (o.Kind == Kind.TimeTrial) grid = grid[..1];
            cfg = new RaceConfig { Course = Course(log.Course), Class = log.Class, Mode = mode, Seed = log.Seed, Weapons = o.Weapons && o.Kind != Kind.TimeTrial, Laps = o.Laps > 0 ? o.Laps : mode == RaceMode.Elimination ? 5 : mode == RaceMode.Duel ? 1 : 0, Entrants = [.. grid.Select((p, i) => new Entrant { PilotId = p, Team = mode == RaceMode.Teams ? i % 4 : -1 })] };
        }
        var sim = new RaceSim(cfg);
        int n = sim.Craft.Length;
        // A mid-season mood: a few feuds and one or two friendships.
        var minds = new RivalMind[n];
        for (int i = 0; i < n; i++) { minds[i] = new RivalMind(n, o.Difficulty); if (o.Grudges) for (int j = 0; j < n; j++) if (j != i) minds[i].Grudge[j] = rng.Chance(.18f) ? rng.Range(2, 5) : rng.Chance(.12f) ? -2 : rng.Range(-1, 1); }
        var feud = new int[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) feud[i, j] = minds[i].Grudge[j] >= 2 ? 1 : minds[i].Ally(j) ? -1 : 0;
        var pilots = Rivals.Field(sim, o.Difficulty, i => minds[i], i => grid[i] == "seven" && o.Seven == "good" ? RivalProfile.Get("seven-good") : null);
        var inp = new CraftInput[n]; var c = log.Craft = [.. grid.Select((p, i) => new CraftLog { Pilot = p, Grid = i + 1 })];
        var wait = new float[n]; int leader = -1; var place = new int[n]; var route = new int[n]; var by = new HashSet<int>(); long think = 0;
        while (!sim.Over && log.Ticks < 60 * 900)
        {
            long mem = GC.GetAllocatedBytesForCurrentThread(), t0 = Stopwatch.GetTimestamp();
            for (int i = 0; i < n; i++) inp[i] = pilots[i].Think(sim, sim.Craft[i]);
            think += Stopwatch.GetTimestamp() - t0; log.ThinkBytes += GC.GetAllocatedBytesForCurrentThread() - mem;
            sim.Tick(inp); night?.Live!.Consume(sim); log.Ticks++; each?.Invoke(sim);
            foreach (var e in sim.Events)
            {
                Count(c, e, grid);
                if (e.A >= 0 && e.A != e.B && e.Kind is Ev.RocketHit or Ev.SlamHit or Ev.WaterWallHit) { if (feud[e.A, e.B] > 0) c[e.A].HitsOnFeuds++; else if (feud[e.A, e.B] < 0) c[e.A].HitsOnAllies++; }
            }
            if (sim.Clock > 3)
            {
                if (sim.Order[0] != leader) { if (leader >= 0) log.LeadChanges++; leader = sim.Order[0]; }
                c[leader].Lead += Tuning.Dt;
            }
            for (int i = 0; i < n; i++)
            {
                var k = sim.Craft[i];
                if (!float.IsFinite(k.Pos.X + k.Pos.Y + k.Pos.Z + k.Vel.X + k.Vel.Y + k.Vel.Z)) { log.Failure = $"NaN: {grid[i]} at {sim.Clock:F1}"; return; }
                if (sim.Clock > 3 && !k.Finished && k.Place < place[i]) log.Overtakes++;
                place[i] = k.Place;
                if (k.Finished || !sim.Started) continue;
                if (sim.Clock > 3 && k.State == CraftState.Racing && k.Speed < 12) { c[i].Stuck += Tuning.Dt; c[i].LongStuck = Math.Max(c[i].LongStuck, wait[i] += Tuning.Dt); } else wait[i] = 0;
                if (k.Airborne) c[i].Air += Tuning.Dt;
                if (k.RouteId != route[i]) { if (k.RouteId != 0) c[i].Branches++; route[i] = k.RouteId; }
            }
            for (int v = 0; v < n; v++) { by.Clear(); foreach (var r in sim.Rockets) if (!r.Reflected && r.Target == v) by.Add(r.Owner); log.MaxHunters = Math.Max(log.MaxHunters, Math.Max(by.Count, pilots[0].Board.Hunters(v))); }
        }
        log.Clock = sim.Clock; log.ThinkMicros = think * 1e6 / Stopwatch.Frequency / (log.Ticks * n);
        foreach (var r in sim.Results())
        {
            var k = c[r.Craft]; k.Place = r.Place; k.Time = r.Time; k.BestLap = r.BestLap; k.Finished = r.Finished; k.ChargedFinish = r.DoubledByCharge; k.Hits = r.HitsLanded; k.HitsTaken = sim.Craft[r.Craft].HitsTaken;
            k.Out = sim.Craft[r.Craft].State == CraftState.Eliminated;
            // A duel stops at the first one home, a party race once every seat is home. Whoever is still out keeps their place.
            if (!r.Finished && !k.Out && !(o.Kind == Kind.Duel && r.Place > 1) && !(o.Kind == Kind.Party && r.Player < 0)) log.Failure ??= $"unfinished: {r.PilotId}";
        }
        log.Times = [.. c.Where(k => k.Finished).Select(k => k.Time).Order()];
        // Nobody should need half as long again as the ideal lap times suggest.
        if (sim.Clock > 60 + 1.5f * LineBook.For(sim.Course, sim.Config.Class).Main.Time * sim.Laps) log.Failure ??= "over time";
        if (c.FirstOrDefault(k => k.LongStuck > 6) is { } slow) log.Failure ??= $"stood still: {slow.Pilot} for {slow.LongStuck:F1} s";
        if (c.FirstOrDefault(k => k.Resets > 4) is { } lost) log.Failure ??= $"lost again and again: {lost.Pilot}, {lost.Resets} rescues";
        if (log.MaxHunters > 2) log.Failure ??= $"{log.MaxHunters} hunters on one craft";
        if (o.Kind == Kind.Elimination && sim.Course.Main.Closed && c.Count(k => k.Out) != Math.Min(n - 1, sim.Laps - 1)) log.Failure ??= $"{c.Count(k => k.Out)} went out in {sim.Laps} laps";
        if (night != null) Settle(log, night, sim, o);
    }

    /// <summary>Ends a party race the way the game does, and drives the duel if someone is owed one.</summary>
    static void Settle(RaceLog log, PartySession night, RaceSim sim, RunOptions o)
    {
        log.Marks = night.Live!.Changes.Count(x => x.What == PartyEvent.NewMark); log.Paybacks = night.Live.Changes.Count(x => x.What == PartyEvent.Payback);
        if (night.FinishRace(sim.Results()) is not { } due) return;
        var duel = new RaceSim(night.BuildDuel(Course(Modes.DuelCourse(log.Course)), log.Class)); var pilots = Rivals.Field(duel, o.Difficulty); var inp = new CraftInput[2];
        while (!PartySession.DuelOver(duel)) { for (int i = 0; i < 2; i++) inp[i] = pilots[i].Think(duel, duel.Craft[i]); duel.Tick(inp); }
        log.DuelTime = duel.Clock; int w = PartySession.DuelWinner(duel); bool stake = w >= 0 && night.Spoils(w == 0 ? due.Debtor : due.Owed).Length > 0; var part = night.FinishDuel(w < 0 ? null : w == 0 ? due.Owed : due.Debtor);
        if (stake && part == null) log.Failure ??= "a won duel moved no part"; if (duel.Craft.All(k => !k.Finished)) log.Failure ??= $"nobody finished the duel in {duel.Clock:F0} s";
    }

    static void Count(CraftLog[] c, in RaceEvent e, string[] grid)
    {
        switch (e.Kind)
        {
            case Ev.PadTaken: if (e.Value < 2) c[e.A].Pads++; break;
            case Ev.Fired: c[e.A].Fired++; break;
            case Ev.RocketHit: c[e.B].ByRocket++; if (grid[e.B] == "seven") c[e.A].HitsOnSeven++; break;
            case Ev.RocketBlocked: c[e.A].Blocks++; break;
            case Ev.RocketReflected: c[e.A].Perfects++; break;
            case Ev.RocketCovered: c[e.A].Covers++; break;
            case Ev.Slammed: c[e.A].Slams++; break;
            case Ev.SlamHit: c[e.A].SlamHits++; c[e.B].BySlam++; if (grid[e.B] == "seven") c[e.A].HitsOnSeven++; break;
            case Ev.ShieldUp: c[e.A].Shields++; break;
            case Ev.WallHit: c[e.A].WallHits++; break;
            case Ev.Wrecked: c[e.B].Wrecks++; break;
            case Ev.Reset: c[e.A].Resets++; break;
            case Ev.Bump: c[e.A].Bumps++; c[e.B].Bumps++; break;
            case Ev.Launched: c[e.A].Launches++; break;
            case Ev.GateMissed: c[e.A].GatesMissed++; break;
            case Ev.WaterWall: c[e.A].WaterWalls++; break;
            case Ev.WaterWallHit: c[e.A].WaterWallHits++; c[e.B].ByWater++; break;
            case Ev.Strike: c[e.B].Strikes++; break;
            case Ev.ChargePassed: c[e.A].Passed++; break;
            case Ev.ChargeGrounded: c[e.A].Grounded++; break;
            case Ev.ChargeBurst: c[e.B].Burst++; c[e.B].ByCharge++; break;
        }
    }
}
