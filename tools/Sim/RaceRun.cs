using System.Diagnostics;
using Sootline.Core;
using Sootline.Core.Tests;
namespace Sootline.Sim;

/// <summary>What one craft did in one race.</summary>
public sealed class CraftLog
{
    public string Pilot = ""; public int Place, Grid; public float Time, BestLap; public bool Finished;
    public int Hits, HitsTaken, HitsOnSeven, HitsOnFeuds, HitsOnAllies, Fired, Slams, SlamHits, Shields, Blocks, Perfects, Covers, WallHits, Wrecks, Resets, Bumps, Launches, Branches, Pads, GatesMissed, WaterWalls, WaterWallHits;
    public int Strikes, Passed, Grounded, Burst; public bool ChargedFinish;
    public float Stuck, Air, Lead;
}

public sealed class RaceLog
{
    public string Course = ""; public SpeedClass Class; public ulong Seed; public string? Failure; public float Clock; public int LeadChanges, Overtakes, MaxHunters;
    public double ThinkMicros; public long Ticks, ThinkBytes; public CraftLog[] Craft = []; public float[] Times = [];
}

public sealed record RunOptions(Difficulty Difficulty, string Seven, bool Grudges, bool Weapons, int Laps);

public static class RaceRun
{
    public static readonly string[] Pilots = [.. Sootline.Core.Pilots.All.Select(p => p.Id)];
    public static Course Course(string id) => TestCourses.Get(id);

    public static RaceLog Run(string course, SpeedClass cls, ulong seed, RunOptions o, Action<RaceSim>? each = null)
    {
        var log = new RaceLog { Course = course, Class = cls, Seed = seed };
        try { Go(log, o, each); } catch (Exception e) { log.Failure = "exception: " + e.GetType().Name + " " + e.Message + " @" + e.StackTrace?.Split('\n')[0].Trim(); }
        return log;
    }

    static void Go(RaceLog log, RunOptions o, Action<RaceSim>? each)
    {
        var grid = (string[])Pilots.Clone(); var rng = new Rng(log.Seed * 31 + 5);
        for (int i = grid.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (grid[i], grid[j]) = (grid[j], grid[i]); }
        var sim = new RaceSim(new RaceConfig { Course = Course(log.Course), Class = log.Class, Seed = log.Seed, Weapons = o.Weapons, Laps = o.Laps, Entrants = [.. grid.Select(p => new Entrant { PilotId = p })] });
        int n = sim.Craft.Length;
        // A mid-season mood: a few feuds and one or two friendships.
        var minds = new RivalMind[n];
        for (int i = 0; i < n; i++) { minds[i] = new RivalMind(n, o.Difficulty); if (o.Grudges) for (int j = 0; j < n; j++) if (j != i) minds[i].Grudge[j] = rng.Chance(.18f) ? rng.Range(2, 5) : rng.Chance(.12f) ? -2 : rng.Range(-1, 1); }
        var feud = new int[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) feud[i, j] = minds[i].Grudge[j] >= 2 ? 1 : minds[i].Ally(j) ? -1 : 0;
        var pilots = Rivals.Field(sim, o.Difficulty, i => minds[i], i => grid[i] == "seven" && o.Seven == "good" ? RivalProfile.Get("seven-good") : null);
        var inp = new CraftInput[n]; var c = log.Craft = [.. grid.Select((p, i) => new CraftLog { Pilot = p, Grid = i + 1 })];
        int leader = -1; var place = new int[n]; var route = new int[n]; var by = new HashSet<int>(); long think = 0;
        while (!sim.Over && log.Ticks < 60 * 900)
        {
            long mem = GC.GetAllocatedBytesForCurrentThread(), t0 = Stopwatch.GetTimestamp();
            for (int i = 0; i < n; i++) inp[i] = pilots[i].Think(sim, sim.Craft[i]);
            think += Stopwatch.GetTimestamp() - t0; log.ThinkBytes += GC.GetAllocatedBytesForCurrentThread() - mem;
            sim.Tick(inp); log.Ticks++; each?.Invoke(sim);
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
                if (sim.Clock > 3 && k.State == CraftState.Racing && k.Speed < 12) c[i].Stuck += Tuning.Dt;
                if (k.Airborne) c[i].Air += Tuning.Dt;
                if (k.RouteId != route[i]) { if (k.RouteId != 0) c[i].Branches++; route[i] = k.RouteId; }
            }
            for (int v = 0; v < n; v++) { by.Clear(); foreach (var r in sim.Rockets) if (!r.Reflected && r.Target == v) by.Add(r.Owner); log.MaxHunters = Math.Max(log.MaxHunters, Math.Max(by.Count, pilots[0].Board.Hunters(v))); }
        }
        log.Clock = sim.Clock; log.ThinkMicros = think * 1e6 / Stopwatch.Frequency / (log.Ticks * n);
        foreach (var r in sim.Results())
        {
            var k = c[r.Craft]; k.Place = r.Place; k.Time = r.Time; k.BestLap = r.BestLap; k.Finished = r.Finished; k.ChargedFinish = r.DoubledByCharge; k.Hits = r.HitsLanded; k.HitsTaken = sim.Craft[r.Craft].HitsTaken;
            if (!r.Finished) log.Failure ??= $"unfinished: {r.PilotId}";
        }
        log.Times = [.. c.Select(k => k.Time).Order()];
        // Nobody should need half as long again as the ideal lap times suggest.
        if (sim.Clock > 60 + 1.5f * LineBook.For(sim.Course, sim.Config.Class).Main.Time * sim.Laps) log.Failure ??= "over time";
    }

    static void Count(CraftLog[] c, in RaceEvent e, string[] grid)
    {
        switch (e.Kind)
        {
            case Ev.PadTaken: if (e.Value < 2) c[e.A].Pads++; break;
            case Ev.Fired: c[e.A].Fired++; break;
            case Ev.RocketHit: if (grid[e.B] == "seven") c[e.A].HitsOnSeven++; break;
            case Ev.RocketBlocked: c[e.A].Blocks++; break;
            case Ev.RocketReflected: c[e.A].Perfects++; break;
            case Ev.RocketCovered: c[e.A].Covers++; break;
            case Ev.Slammed: c[e.A].Slams++; break;
            case Ev.SlamHit: c[e.A].SlamHits++; if (grid[e.B] == "seven") c[e.A].HitsOnSeven++; break;
            case Ev.ShieldUp: c[e.A].Shields++; break;
            case Ev.WallHit: c[e.A].WallHits++; break;
            case Ev.Wrecked: c[e.B].Wrecks++; break;
            case Ev.Reset: c[e.A].Resets++; break;
            case Ev.Bump: c[e.A].Bumps++; c[e.B].Bumps++; break;
            case Ev.Launched: c[e.A].Launches++; break;
            case Ev.GateMissed: c[e.A].GatesMissed++; break;
            case Ev.WaterWall: c[e.A].WaterWalls++; break;
            case Ev.WaterWallHit: c[e.A].WaterWallHits++; break;
            case Ev.Strike: c[e.B].Strikes++; break;
            case Ev.ChargePassed: c[e.A].Passed++; break;
            case Ev.ChargeGrounded: c[e.A].Grounded++; break;
            case Ev.ChargeBurst: c[e.B].Burst++; break;
        }
    }
}
