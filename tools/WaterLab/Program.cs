using System.Diagnostics;
using System.Numerics;
using Sootline.Core;
// waterlab [class] [pilot: cruise|weave|gate] [seed] : one Sump race with a per-lap report on how the water behaves.
var cls = args.Length > 0 ? Enum.Parse<SpeedClass>(args[0], true) : SpeedClass.Rated;
string kind = args.Length > 1 ? args[1] : "cruise"; ulong seed = args.Length > 2 ? ulong.Parse(args[2]) : 1;
var course = CourseLibrary.Get(args.Length > 3 ? args[3] : "sumptest"); bool slam = args.Contains("slam");
var sim = new RaceSim(new RaceConfig { Course = course, Class = cls, Seed = seed, Weapons = slam || args.Contains("weapons"), Entrants = [.. Enumerable.Range(0, 8).Select(i => new Entrant { PilotId = "p" + i })] });
var cruise = new CruisePilot(); var inp = new CraftInput[8]; var sw = new Stopwatch(); int ticks = 0; double worstMs = 0;
int laps = sim.Laps; var L = new Acc[laps + 1, 8]; var hist = new int[laps + 1, 9]; var airs = new List<float>[laps + 1]; for (int i = 0; i <= laps; i++) airs[i] = [];
var lt = new float[laps + 1, 8]; var prevV = new Vector3[8]; int bad = 0; var hush = new int[8]; float maxY = 0; var cnt = new Dictionary<Ev, int>();
if (args.Contains("map")) Console.WriteLine($"x {course.Main.Samples.Min(s => s.Pos.X)}..{course.Main.Samples.Max(s => s.Pos.X)} z {course.Main.Samples.Min(s => s.Pos.Z)}..{course.Main.Samples.Max(s => s.Pos.Z)}");
var shape = new List<string>(); int shaped = 0; float water0 = 0; if (!course.Main.Closed) while (course.Main.At(water0).Kind != SurfaceKind.Water) water0 += 20;
while (!sim.Over && ticks < 60 * 900)
{
    foreach (var c in sim.Craft)
    {
        inp[c.Index] = Drive(c);
        if (slam && c.Index < 3 && sim.Clock > 8 && ticks % 300 == c.Index * 100) inp[c.Index].Slam = true;
        prevV[c.Index] = c.Vel;
    }
    double t0 = sw.Elapsed.TotalMilliseconds; sw.Start(); sim.Tick(inp); sw.Stop(); worstMs = Math.Max(worstMs, sw.Elapsed.TotalMilliseconds - t0); ticks++;
    // Twice a lap the hills ahead of the leader are measured from trough to crest, along three lanes.
    var ld = sim.Craft[sim.Order[0]]; int half = course.Main.Closed ? (int)(ld.Progress / course.LapLength * 2) : ld.S < water0 ? 0 : (int)((ld.S - water0) / (course.LapLength - water0) * 6);
    if (half > shaped) { shaped = half; Measure(half, ld); }
    foreach (var e in sim.Events)
    {
        cnt[e.Kind] = cnt.GetValueOrDefault(e.Kind) + 1;
        if (e.A < 0 || e.A > 7) continue; int lap = Math.Clamp(sim.Craft[e.A].Lap, 0, laps);
        if (e.Kind == Ev.LapDone) lt[lap - 1, e.A] = e.Value;
        if (e.Kind == Ev.Landed) { airs[lap].Add(e.Value); L[lap, sim.Craft[e.A].Place - 1].Leaps++; }
        if (e.Kind == Ev.Reset) L[lap, sim.Craft[e.A].Place - 1].Resets++;
        if (e.Kind == Ev.GateMissed) L[lap, sim.Craft[e.A].Place - 1].Missed++;
    }
    foreach (var e in sim.Events) if (e.Kind is Ev.Bump or Ev.WallHit or Ev.SlamHit or Ev.WaterWallHit or Ev.RocketHit or Ev.Reset or Ev.Rejoined or Ev.Slammed) { if (e.A >= 0) hush[e.A] = ticks + 20; if (e.B >= 0) hush[e.B] = ticks + 20; }
    foreach (var c in sim.Craft)
    {
        if (!float.IsFinite(c.Pos.X + c.Pos.Y + c.Pos.Z + c.Vel.X + c.Vel.Y + c.Vel.Z)) bad++;
        if (c.Finished || c.Lap < 1) continue;
        ref var a = ref L[c.Lap, c.Place - 1]; a.N++; a.V += c.Speed; if (c.Airborne) a.Air++;
        float g = sim.Water!.Grid(c.Pos.X, c.Pos.Z); a.G2 += g * g; float h = sim.Water.Height(c.Pos.X, c.Pos.Z, sim.Time) - sim.Water.BaseY; a.H2 += h * h; a.HMax = MathF.Max(a.HMax, MathF.Abs(h));
        float ay = MathF.Abs(c.Vel.Y - prevV[c.Index].Y) / Tuning.Dt; if (ticks > hush[c.Index]) { a.Ay = MathF.Max(a.Ay, ay); if (ay > 150) a.Hard++; }
        maxY = MathF.Max(maxY, c.Height); a.Up2 += 1 - c.Up.Y;
    }
}
Console.WriteLine($"{course.Name} {cls} {kind}: lap {course.LapLength:F0} m, minR {1 / course.Main.Samples.Max(s => MathF.Abs(s.Curvature)):F0}, tick {sw.Elapsed.TotalMilliseconds / ticks:F3} ms worst {worstMs:F2}, bad {bad}, max height over water {maxY:F1}");
Console.WriteLine("lap place  time   mean v  air%  leaps  med  p90  rmsGrid rmsH  maxH  worstAy hard resets missed");
for (int lap = 1; lap <= laps; lap++)
{
    for (int g = 0; g < 3; g++)
    {
        // by place held at the time, which is what decides whose water you meet
        int[] who = g == 0 ? [0] : g == 1 ? [1, 2, 3, 4] : [5, 6, 7];
        var A = new Acc(); float time = 0; foreach (var i in who) { A.Add(L[lap, i]); time += lt[lap, sim.Order[i]]; }
        var name = g == 0 ? "first" : g == 1 ? "2-5  " : "6-8  "; float n = Math.Max(1, A.N);
        Console.WriteLine($"{lap}   {name} {time / who.Length,6:F2} {A.V / n,6:F1} {100f * A.Air / n,5:F1} {(float)A.Leaps / who.Length,5:F1}              {MathF.Sqrt(A.G2 / n),5:F2} {MathF.Sqrt(A.H2 / n),5:F2} {A.HMax,5:F1} {A.Ay,7:F0} {A.Hard,4} {A.Resets,3} {A.Missed,3}");
    }
    airs[lap].Sort(); var s = airs[lap];
    if (s.Count > 0) Console.WriteLine($"    leaps {s.Count}: median {s[s.Count / 2]:F2} p90 {s[(int)(s.Count * .9)]:F2} max {s[^1]:F2} in0.4-1.2 {100 * s.Count(x => x is >= .4f and <= 1.2f) / s.Count}%");
}
Console.WriteLine(string.Join(", ", cnt.Select(k => $"{k.Key}={k.Value}")));
Console.WriteLine(string.Join(" ", sim.Results().Select(r => $"{r.PilotId}:{r.Time:F1}")));

shape.ForEach(Console.WriteLine);

void Measure(int half, Craft ld)
{
    var hs = new List<float>(); var gaps = new List<float>(); float top = 0, low = 0, steep = 0; var w = sim.Water!;
    foreach (float lat in (float[])[-14, 0, 14])
    {
        float lastH = float.NaN, ext = float.NaN, extS = 0, seen = 0, lastCrest = -1; int dir = 0; float reach = course.Main.Closed ? course.LapLength : course.LapLength - ld.S;
        for (float s = 0; s < reach; s += 4)
        {
            var f = course.Main.At(ld.S + 60 + s); if (f.Kind != SurfaceKind.Water) continue; var p = f.Pos + f.Right * lat; float h = w.Height(p.X, p.Z, sim.Time) - w.BaseY; top = MathF.Max(top, h); low = MathF.Min(low, h);
            if (!float.IsNaN(lastH)) steep = MathF.Max(steep, MathF.Abs(h - lastH) / 4); lastH = h; if (float.IsNaN(ext)) { ext = seen = h; continue; }
            // An extreme counts once the water has turned back by .5 m.
            if (dir >= 0 && h > ext || dir <= 0 && h < ext) { ext = h; extS = s; if (dir == 0 && MathF.Abs(h - seen) > .5f) dir = MathF.Sign(h - seen); }
            else if (MathF.Abs(h - ext) > .5f && dir != 0) { hs.Add(MathF.Abs(ext - seen)); if (dir > 0) { if (lastCrest >= 0) gaps.Add(extS - lastCrest); lastCrest = extS; } seen = ext; ext = h; dir = -dir; }
        }
    }
    hs.Sort(); gaps.Sort(); shape.Add($"half-lap {half}: swell {w.SwellAmp:F2}, hills {hs.Count}, trough to crest median {(hs.Count > 0 ? hs[hs.Count / 2] : 0):F1} p90 {(hs.Count > 0 ? hs[(int)(hs.Count * .9)] : 0):F1} max {(hs.Count > 0 ? hs[^1] : 0):F1} m, crest {top:F1} trough {low:F1}, spacing {(gaps.Count > 0 ? gaps[gaps.Count / 2] : 0):F0} m, steepest {steep:F2}");
}
CraftInput Drive(Craft c)
{
    var i = cruise.Think(sim, c); if (kind == "cruise") return i;
    float lane;
    if (kind == "gate") lane = course.Gates[c.NextGate].Lat + (c.Index - 3.5f) * 1.6f;
    else lane = 16 * MathF.Sin(c.S / 90f + c.Index * 1.3f);
    var f = course.Main.At(c.S + 14 + c.Speed * .4f); var to = f.Pos + f.Right * lane - c.Pos;
    float ang = MathF.Atan2(Vector3.Dot(to, c.Right), Vector3.Dot(to, c.Fwd)), ab = MathX.Clamp01((MathF.Abs(ang) - .16f) * 5);
    i.Steer = Math.Clamp(ang * 3.2f, -1, 1); i.AirLeft = ang < 0 ? ab : 0; i.AirRight = ang > 0 ? ab : 0; return i;
}
struct Acc
{
    public int N, Air, Leaps, Resets, Missed, Hard; public float V, G2, H2, HMax, Ay, Up2;
    public void Add(in Acc o) { N += o.N; Air += o.Air; Leaps += o.Leaps; Resets += o.Resets; Missed += o.Missed; Hard += o.Hard; V += o.V; G2 += o.G2; H2 += o.H2; HMax = MathF.Max(HMax, o.HMax); Ay = MathF.Max(Ay, o.Ay); }
}
