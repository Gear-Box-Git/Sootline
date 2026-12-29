using System.Numerics;
namespace Sootline.Core.Tests;

/// <summary>Sets craft down exactly where a rule can be tried, so each test asks one question. Also linked into tools/Sim.</summary>
public static class Bench
{
    public static RaceSim Sim(string course, int n = 2, SpeedClass cls = SpeedClass.Rated, RaceMode mode = RaceMode.Race, int laps = 0, bool weapons = true, Func<int, int>? team = null, ulong seed = 1, Func<int, CraftStats>? stats = null)
    {
        var s = new RaceSim(new RaceConfig { Course = TestCourses.Get(course), Class = cls, Mode = mode, Laps = laps, Weapons = weapons, Seed = seed, Countdown = 0, Entrants = [.. Enumerable.Range(0, n).Select(i => new Entrant { PilotId = "p" + i, Team = team?.Invoke(i) ?? -1, Stats = stats?.Invoke(i) ?? new() })] });
        s.Tick(new CraftInput[n]); return s;
    }
    /// <summary>On the main road at s, rolling. speed is a share of class top speed.</summary>
    public static Craft Put(this RaceSim sim, int i, float s, float lat = 0, float speed = 1, int lap = 1)
    {
        var c = sim.Craft[i]; var f = sim.Course.Main.At(s); c.RouteId = 0; c.S = s; c.Lat = lat; c.Fwd = f.Fwd; c.Up = f.Up; c.Pos = f.Pos + f.Right * lat + f.Up * Tuning.HoverHeight; c.Vel = f.Fwd * sim.TopSpeed * speed; c.Speed = c.ForwardSpeed = sim.TopSpeed * speed;
        if (f.Kind == SurfaceKind.Water) c.Pos.Y = sim.Water!.Height(c.Pos.X, c.Pos.Z, sim.Time) + Tuning.HoverHeight;
        c.Progress = sim.Course.Main.Closed ? (lap - 1) * (double)sim.Course.LapLength + s : s - sim.StartLine; c.Lap = lap; c.State = CraftState.Racing; c.Airborne = false; c.AirTime = 0; c.StuckTime = 0; return c;
    }
    public static void Charge(this Craft c, float left = Tuning.ChargeTime, int from = -1) { c.Charged = true; c.ChargeLeft = left; c.ChargeFrom = from; }
    /// <summary>Runs with everyone on the centre line, letting edit change any input, until done says stop. Returns every event with its race clock.</summary>
    public static List<(float t, RaceEvent e)> Go(this RaceSim sim, float seconds, Func<int, CraftInput, CraftInput>? edit = null, Func<bool>? done = null, Func<int, float>? lane = null)
    {
        var p = new CruisePilot(); var inp = new CraftInput[sim.Craft.Length]; var all = new List<(float, RaceEvent)>();
        for (int t = 0; t < seconds * 60 && done?.Invoke() != true; t++)
        {
            foreach (var c in sim.Craft) { var i = p.Think(sim, c) with { Turbo = false };
                if (lane != null) { var to = sim.Course.Main.At(c.S + 30); var d = to.Pos + to.Right * lane(c.Index) - c.Pos; i.Steer = Handling.Pursue(MathF.Atan2(Vector3.Dot(d, c.Right), Vector3.Dot(d, c.Fwd)), d.Length(), c.Speed).steer; i.AirLeft = i.AirRight = 0; }
                inp[c.Index] = edit?.Invoke(c.Index, i) ?? i; }
            sim.Tick(inp); foreach (var e in sim.Events) all.Add((sim.Clock, e));
        }
        return all;
    }
}
