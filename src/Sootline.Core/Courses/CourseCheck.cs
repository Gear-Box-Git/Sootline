using System.Numerics;
namespace Sootline.Core;

/// <summary>Drives a chosen line through one alternate route, or keeps to the main road. For tests and course design, not a rival.</summary>
public sealed class RoutePilot(int branch, float approachLane = 0, float branchLane = 0, bool turnBack = false) : IPilot
{
    readonly CruisePilot _cruise = new(); bool _was;
    public CraftInput Think(RaceSim sim, Craft me)
    {
        if (branch == 0) return _cruise.Think(sim, me) with { Turbo = false };
        var b = sim.Course.Routes[branch]; var main = sim.Course.Main;
        var at = sim.Course.Routes[me.RouteId]; float look = 12 + me.Speed * .32f, mainS = at.ToMain(me.S);
        float rel = main.Closed ? MathX.LoopDelta(b.MainStart, mainS, main.Length) : mainS - b.MainStart;
        if (me.RouteId == branch) _was = true;
        if (turnBack && _was && me.RouteId == branch && me.S < b.JoinIn * .8f) return Aim(me, main.At(mainS + look), 0, at);
        if (me.RouteId == branch)
        {
            if (me.S + look < b.Length) return Aim(me, b.At(me.S + look), branchLane * MathF.Max(0, b.At(me.S + look).Half - 3.2f), at);
            var on = main.At(b.MainEnd + me.S + look - b.Length); return Aim(me, on, Merge(main, b, me.S + look - b.Length), at);
        }
        float side = MathF.Sign(Vector3.Dot(b.At(MathF.Max(1, b.JoinIn)).Pos - main.At(b.MainIn).Pos, main.At(b.MainIn).Right));
        float past = main.Closed ? MathX.LoopDelta(b.MainEnd, mainS, main.Length) : mainS - b.MainEnd;
        if (_was && past > -40 && past + look < MergeOver) return Aim(me, main.At(mainS + look), Merge(main, b, past + look), at);
        if (_was || rel < -340 || rel > b.MainIn - b.MainStart) return _cruise.Think(sim, me) with { Turbo = false };
        // Drift across in good time: at speed nobody can swerve into a mouth.
        if (rel + look < -60) { var f = main.At(mainS + look); return Aim(me, f, MathX.Lerp(approachLane, side * (f.Half - 3.4f), MathX.SmoothStep(-300, -60, rel + look)), at); }
        // Take the outside edge of the road before the mouth, then follow the branch and lean on its side so the change-over happens early.
        if (rel + look < 0) { var f = main.At(mainS + look); return Aim(me, f, side * (f.Half - 3.4f), at); }
        return Aim(me, b.At(b.FromMain(b.MainStart + rel + look)), side * MathF.Min(3, b.At(0).Half * .3f), at);
    }
    const float MergeOver = 240;
    /// <summary>Lane d metres past the join: from where the branch came out, easing to the middle.</summary>
    static float Merge(Route main, Route b, float d)
    {
        var f = main.At(b.MainEnd); return Vector3.Dot(b.At(b.Length).Pos - f.Pos, f.Right) * (1 - MathX.SmoothStep(0, MergeOver, d));
    }
    static CraftInput Aim(Craft me, TrackFrame f, float lane, Route r)
    {
        var to = f.Pos + f.Right * lane - me.Pos;
        float ang = MathF.Atan2(Vector3.Dot(to, me.Right), Vector3.Dot(to, me.Fwd));
        var (steer, ab) = Handling.Pursue(ang, to.Length(), me.Speed, me.Stats.Grip);
        float curv = 0; for (int i = 0; i < 6; i++) curv = MathF.Max(curv, MathF.Abs(r.At(me.S + me.Speed * i * .24f).Curvature));
        float safe = Handling.CornerSpeed(curv, 1, 1);
        return new CraftInput { Accel = me.Speed > safe * 1.06f ? 0 : 1, Brake = me.Speed > safe * 1.12f ? .7f : 0, Steer = steer, AirLeft = MathF.Max(0, -ab), AirRight = MathF.Max(0, ab) };
    }
}

public sealed record DriveReport(float BestLap, float WinTime, float LastTime, int WallHits, float HardestHit, int Resets, int GatesMissed, int Launches, bool AllFinished);
public sealed record BranchReport(bool Entered, bool Returned, int Resets, int WallHits, float Time);

/// <summary>Rules every shipped course must obey, plus the drives that prove it. Used by tools/CourseMap and the tests.</summary>
public static class CourseCheck
{
    public const float MinRadius = 85, AirBrakeRadius = 58, MaxSlope = .27f, OverUnder = 12, SideRoom = 6;
    /// <summary>Marks whose Lat 0 stands over the road and that craft drive through or under. Everything else must stand clear.</summary>
    public static readonly HashSet<string> Spans = ["trussbridge", "overpass", "pipetunnel", "coilring", "rig", "craneyard", "crane", "lightningarray", "dam", "wreckyard"];

    /// <summary>Geometry problems in plain words. Empty means the course passes.</summary>
    public static List<string> Geometry(Course c)
    {
        var bad = new List<string>(); var main = c.Main;
        void Say(string s) { if (bad.Count < 60) bad.Add(s); }
        foreach (var r in c.Routes)
        {
            string n = r.IsMain ? "main" : r.Name; int m = r.Samples.Length; float step = r.SampleStep;
            // Bends: a radius under 85 m must be a deliberate, isolated air-brake corner.
            float run = 0, worst = 0, at = 0; int tight = 0;
            for (int i = 0; i < m; i++)
            {
                var f = r.Samples[i]; float k = MathF.Abs(f.Curvature);
                if (k > 1 / MinRadius) { run += step; if (k > worst) { worst = k; at = i * step; } }
                else if (run > 0) { tight++; if (1 / worst < AirBrakeRadius) Say($"{n}: radius {1 / worst:F0} m at {at:F0}"); run = 0; worst = 0; }
                float sl = MathF.Asin(Math.Clamp(f.Fwd.Y, -1, 1));
                if (MathF.Abs(MathF.Tan(sl)) > MaxSlope) Say($"{n}: slope {MathF.Tan(sl):P0} at {i * step:F0}");
                if (!r.Closed && i == m - 1) break;
                var g = r.Samples[(i + 1) % m];
                if (Vector3.Dot(f.Fwd, g.Fwd) < .9945f) Say($"{n}: kink at {i * step:F0}");
                if (MathF.Abs(g.Curvature - f.Curvature) > .0035f) Say($"{n}: abrupt bend at {i * step:F0}");
                if (Vector3.Dot(f.Up, g.Up) < .994f) Say($"{n}: abrupt bank at {i * step:F0}");
                if (MathF.Abs(g.Half - f.Half) > 2.2f) Say($"{n}: width steps at {i * step:F0}");
                if (f.Kind == SurfaceKind.Water && c.Water is { } w)
                {
                    if (MathF.Abs(f.Pos.Y - w.BaseY) > 3.6f) Say($"{n}: water route {f.Pos.Y - w.BaseY:F1} m off the surface at {i * step:F0}");
                    float edge = MathF.Max(MathF.Abs(f.Pos.X - w.Centre.X), MathF.Abs(f.Pos.Z - w.Centre.Y)) + f.Half + 42;
                    if (edge > w.Size * .5f) Say($"{n}: leaves the wave field by {edge - w.Size * .5f:F0} m at {i * step:F0}");
                }
            }
            if (tight > (r.IsMain ? 4 : 2)) Say($"{n}: {tight} air-brake corners, too many");
            if (r.IsMain) continue;
            float main2 = r.MainEnd - r.MainStart;
            if (r.JoinIn < 40 || r.JoinIn > 330 || r.Length - r.JoinOut < 40 || r.Length - r.JoinOut > 330) Say($"{n}: joins take {r.JoinIn:F0} m and {r.Length - r.JoinOut:F0} m");
            foreach (float s in new[] { 0f, r.JoinIn * .5f, r.JoinIn, r.JoinOut, (r.JoinOut + r.Length) * .5f, r.Length })
            {
                var f = r.At(s); var g = main.At(main.Project(f.Pos, r.ToMain(s))); float h = Vector3.Dot(f.Pos - g.Pos, g.Up);
                if (f.Kind == SurfaceKind.Road && g.Kind == SurfaceKind.Road && MathF.Abs(h) > .5f) Say($"{n}: height mismatch {h:F2} m at {s:F0}");
            }
            foreach (float s in new[] { 0f, r.Length })
            {
                var f = r.At(s); var g = main.At(r.ToMain(s));
                if (MathF.Abs(Vector3.Dot(f.Pos - g.Pos, g.Right)) + f.Half > g.Half + 1.5f && g.Kind != SurfaceKind.Water) Say($"{n}: mouth hangs over the edge at {s:F0}");
                if (Vector3.Dot(f.Fwd, g.Fwd) < .99f) Say($"{n}: mouth is not parallel at {s:F0}");
            }
        }
        Clearance(c, Say);
        for (int i = 0; i < c.Pads.Length; i++)
        {
            var p = c.Pads[i]; var f = c.Routes[p.Route].At(p.S);
            if (p.S < 0 || p.S > c.Routes[p.Route].Length || MathF.Abs(p.Lat) > f.Half - 2 || f.Kind == SurfaceKind.Gap) Say($"pad {i} ({p.Kind}) is off the road");
            foreach (var o in c.Obstacles) { var d = f.Pos + f.Right * p.Lat - o.Pos; if (new Vector2(d.X, d.Z).Length() < o.Radius + 4 && MathF.Abs(d.Y) < o.Height) Say($"pad {i} is inside a {o.Look}"); }
        }
        // Grid: straight and level behind the line, and enough road to sort out before the first bend.
        for (float s = -90; s <= 160; s += 5) { var f = main.At(main.Closed ? s : s + 90); if (MathF.Abs(f.Curvature) > .0012f || MathF.Abs(f.Fwd.Y) > .03f && s <= 20 || f.Kind == SurfaceKind.Gap) { Say($"grid is not on a straight at {s:F0}"); break; } }
        foreach (var g in c.Gates)
        {
            var f = main.At(g.S);
            if (MathF.Abs(g.Lat) + g.HalfGap > f.Half + 2) Say($"gate at {g.S:F0} is wider than the course");
            foreach (var o in c.Obstacles) { var d = o.Pos - f.Pos; if (MathF.Abs(Vector3.Dot(d, f.Fwd)) < o.Radius + 14 && MathF.Abs(Vector3.Dot(d, f.Right) - g.Lat) < g.HalfGap + o.Radius - 1) Say($"gate at {g.S:F0} is blocked by a {o.Look}"); }
        }
        foreach (var o in c.Obstacles)
        {
            float s = main.ProjectGlobal(o.Pos); var f = main.At(s); float lat = Vector3.Dot(o.Pos - f.Pos, f.Right);
            if (MathF.Abs(lat) < f.Half && MathF.Abs(lat) - o.Radius < 9) Say($"{o.Look} at {s:F0} blocks the middle of the course");
        }
        foreach (var k in c.Landmarks)
        {
            var f = main.At(k.S); if (Spans.Contains(k.Look) && MathF.Abs(k.Lat) < f.Half) { if (k.Size < f.Half * 2) Say($"{k.Look} at {k.S:F0} is narrower than the course"); continue; }
            var p = f.Pos + f.Right * k.Lat;
            foreach (var r in c.Routes) for (int i = 0; i < r.Samples.Length; i++)
                {
                    var q = r.Samples[i]; float d = Vector2.Distance(new(p.X, p.Z), new(q.Pos.X, q.Pos.Z));
                    if (d < q.Half + k.Size * .5f + 2) { Say($"{k.Look} at {k.S:F0} lat {k.Lat:F0} stands in {r.Name} at {i * r.SampleStep:F0}"); break; }
                }
        }
        return bad;
    }

    /// <summary>No two parts of the course may touch unless one passes at least 12 m over the other.</summary>
    static void Clearance(Course c, Action<string> say)
    {
        const float Cell = 90; var grid = new Dictionary<(int, int), List<(Route r, int i)>>();
        foreach (var r in c.Routes) for (int i = 0; i < r.Samples.Length; i += 2)
            { var p = r.Samples[i].Pos; var key = ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Z / Cell)); if (!grid.TryGetValue(key, out var l)) grid[key] = l = []; l.Add((r, i)); }
        var told = new HashSet<(int, int, int, int)>();
        foreach (var ((gx, gz), list) in grid) foreach (var (r, i) in list)
                for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) if (grid.TryGetValue((gx + dx, gz + dz), out var near)) foreach (var (q, j) in near)
                            {
                                if (q.Id < r.Id || q == r && j <= i) continue;
                                var a = r.Samples[i]; var b = q.Samples[j]; float sa = i * r.SampleStep, sb = j * q.SampleStep;
                                float need = a.Half + b.Half + SideRoom, d = Vector2.Distance(new(a.Pos.X, a.Pos.Z), new(b.Pos.X, b.Pos.Z));
                                if (d >= need || MathF.Abs(a.Pos.Y - b.Pos.Y) >= OverUnder) continue;
                                if (q == r) { float ds = r.Closed ? MathF.Abs(MathX.LoopDelta(sa, sb, r.Length)) : MathF.Abs(sa - sb); if (ds < need * 1.7f) continue; }
                                else if (r.IsMain)
                                {
                                    // Near its own mouths a branch belongs beside the road.
                                    bool mouth = sb < q.JoinIn + 110 || sb > q.JoinOut - 110; float ds = c.Main.Closed ? MathF.Abs(MathX.LoopDelta(sa, q.ToMain(sb), r.Length)) : MathF.Abs(sa - q.ToMain(sb));
                                    if (mouth && ds < need * 1.7f + 40) continue;
                                }
                                if (told.Add((r.Id, q.Id, (int)(sa / 150), (int)(sb / 150)))) say($"{r.Name} at {sa:F0} is {d:F0} m from {q.Name} at {sb:F0} (needs {need:F0}), height apart {MathF.Abs(a.Pos.Y - b.Pos.Y):F0}");
                            }
    }

    /// <summary>A full race with eight centre-line drivers. No weapons unless asked, so only the course can hurt them.</summary>
    public static DriveReport Drive(Course c, SpeedClass cls, ulong seed = 1, bool weapons = false, Action<RaceSim>? watch = null)
    {
        var sim = new RaceSim(new RaceConfig { Course = c, Class = cls, Seed = seed, Weapons = weapons, Entrants = [.. Enumerable.Range(0, 8).Select(i => new Entrant { PilotId = "p" + i })] });
        var p = new CruisePilot(); var inp = new CraftInput[8]; int walls = 0, resets = 0, missed = 0, launches = 0; float hard = 0;
        while (!sim.Over && sim.Clock < 900)
        {
            foreach (var x in sim.Craft) inp[x.Index] = p.Think(sim, x);
            sim.Tick(inp); watch?.Invoke(sim);
            foreach (var e in sim.Events)
            {
                if (e.A >= 0 && sim.Craft[e.A].Finished) continue;
                if (e.Kind == Ev.WallHit) { walls++; hard = MathF.Max(hard, e.Value); }
                else if (e.Kind == Ev.Reset) resets++; else if (e.Kind == Ev.GateMissed) missed++; else if (e.Kind == Ev.Launched) launches++;
            }
        }
        var res = sim.Results();
        return new(res.Min(r => r.BestLap), res[0].Time, res[^1].Time, walls, hard, resets, missed, launches, res.All(r => r.Finished));
    }

    /// <summary>One craft, no turbo, timed from 200 m before the mouth to 200 m after the merge.</summary>
    public static BranchReport DriveBranch(Course c, int branch, bool take, SpeedClass cls, float approach = 0, float lane = 0, bool turnBack = false)
    {
        var sim = new RaceSim(new RaceConfig { Course = c, Class = cls, Weapons = false, Mode = RaceMode.Practice, Countdown = 0, Entrants = [new Entrant { PilotId = "p" }] });
        var b = c.Routes[branch]; var me = sim.Craft[0]; float L = c.LapLength, off = c.Main.Closed ? 0 : sim.StartLine;
        float from = b.MainStart - 200 - off, to = b.MainEnd + 200 - off;
        // Set down 500 m before the mouth at racing speed.
        float s0 = c.Main.Closed ? MathX.Wrap(b.MainStart - 500, L) : MathF.Max(5, b.MainStart - 500); var f = c.Main.At(s0);
        me.S = s0; me.Pos = f.Pos + f.Up * Tuning.HoverHeight; me.Fwd = f.Fwd; me.Up = f.Up; me.Vel = f.Fwd * sim.TopSpeed * .95f; me.Progress = b.MainStart - 500 - off; me.Lap = 1;
        var p = new RoutePilot(take ? branch : 0, approach, lane, turnBack); var inp = new CraftInput[1];
        bool entered = false; int resets = 0, walls = 0; float t0 = 0, t1 = 0;
        for (int t = 0; t < 60 * 90; t++)
        {
            inp[0] = p.Think(sim, me); double was = me.Progress; sim.Tick(inp);
            if (was < from && me.Progress >= from) t0 = t + (float)((from - was) / (me.Progress - was));
            entered |= me.RouteId == branch;
            foreach (var e in sim.Events) if (e.Kind == Ev.Reset) resets++; else if (e.Kind == Ev.WallHit) walls++;
            if (me.Progress >= to) { t1 = t + (float)((to - was) / (me.Progress - was)); break; }
        }
        return new(entered, me.RouteId == 0 && t1 > 0, resets, walls, (t1 - t0) * Tuning.Dt);
    }
}
