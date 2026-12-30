using System.Numerics;
using Sootline.Core;
using Sootline.Core.Tests;
namespace Sootline.Sim;

/// <summary>Measures how the craft answers the stick, and what lifting and air brakes are worth on real courses.</summary>
public static class HandlingBench
{
    /// <summary>One huge flat square, so nothing but the craft shapes the numbers.</summary>
    static readonly Course Pan = new CourseBuilder("t-pan", "Pan", Place.Stacks, "Flat.").Via(.5f, 0, 900).Corner(-9000, -9000, 3000, 0, 900).Corner(9000, -9000, 3000, 0, 900).Corner(9000, 9000, 3000, 0, 900).Corner(-9000, 9000, 3000, 0, 900).Build();

    static (RaceSim sim, Craft me) Rolling(SpeedClass cls)
    {
        var sim = new RaceSim(new RaceConfig { Course = Pan, Class = cls, Weapons = false, Entrants = [new Entrant { PilotId = "seven" }] }); var inp = new CraftInput[1];
        while (sim.Clock < .1f) sim.Tick(inp);
        var c = sim.Craft[0]; c.Vel = c.Fwd * sim.TopSpeed; inp[0].Accel = 1; for (int i = 0; i < 120; i++) sim.Tick(inp); return (sim, c);
    }
    static float Heading(Vector3 v, Vector3 f0, Vector3 r0) => MathF.Atan2(Vector3.Dot(v, r0), Vector3.Dot(v, f0));

    public static void Feel()
    {
        Console.WriteLine("| Class | Stick to 90% nose rate s | to 90% path rate s | Release to 10% path rate s | Heading carried on after release deg | Flat radius m | speed kept % | Full air brake radius m | speed kept after 2 s % | 6 m sideways: 5 m done s | settled s | overshoot m | .15 stick for .25 s moves m in 1 s | Wall at 10 deg: speed kept % | s to be straight and at 95% |\n|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
        foreach (var cls in Enum.GetValues<SpeedClass>())
        {
            // Step in, hold, release
            var (sim, c) = Rolling(cls); var f0 = c.Fwd; var r0 = c.Right; var nose = new List<float>(); var path = new List<float>(); var inp = new CraftInput[1]; var speeds = new List<float>(); int hold = 240, rel = 90;
            for (int t = 0; t < hold + rel; t++) { inp[0] = new CraftInput { Accel = 1, Steer = t < hold ? 1 : 0 }; sim.Tick(inp); nose.Add(Heading(c.Fwd, f0, r0)); path.Add(Heading(c.Vel, f0, r0)); speeds.Add(c.Speed); }
            static float Turn(List<float> a, int t) { float d = a[t] - a[t - 1]; return MathF.Abs(d) > 3 ? 0 : d * 60; }
            float full = Turn(path, hold - 1), fullN = Turn(nose, hold - 1); int n90 = Enumerable.Range(1, hold).First(t => Turn(nose, t) > .9f * fullN), p90 = Enumerable.Range(1, hold).First(t => Turn(path, t) > .9f * full), p10 = Enumerable.Range(hold, rel).First(t => Turn(path, t) < .1f * full) - hold;
            float carry = 0; for (int t = hold; t < hold + rel; t++) carry += Turn(path, t) / 60; float flat = speeds[hold - 1] / full, keep = speeds[hold - 1] / sim.TopSpeed;
            // Full stick and full air brake
            (sim, c) = Rolling(cls); f0 = c.Fwd; r0 = c.Right; path.Clear(); for (int t = 0; t < 120; t++) { inp[0] = new CraftInput { Accel = 1, Steer = 1, AirRight = 1 }; sim.Tick(inp); path.Add(Heading(c.Vel, f0, r0)); }
            float abR = c.Speed / Turn(path, 60), abKeep = c.Speed / sim.TopSpeed;
            // Lane change under a sensible hand
            (sim, c) = Rolling(cls); f0 = c.Fwd; r0 = c.Right; var p0 = c.Pos; float over = 0; int settled = 0, there = 0;
            for (int t = 0; t < 240; t++) { float x = Vector3.Dot(c.Pos - p0, r0), vx = Vector3.Dot(c.Vel, r0), want = Math.Clamp((6 - x) * 3f - vx * .35f, -22, 22), psi = Heading(c.Fwd, f0, r0); inp[0] = new CraftInput { Accel = 1, Steer = Math.Clamp((want / c.Speed - psi) * 6f, -1, 1) }; sim.Tick(inp); over = MathF.Max(over, x - 6); if (there == 0 && x > 5) there = t; if (MathF.Abs(x - 6) > .6f || MathF.Abs(vx) > 2) settled = t; }
            // Small correction
            (sim, c) = Rolling(cls); r0 = c.Right; p0 = c.Pos; for (int t = 0; t < 60; t++) { inp[0] = new CraftInput { Accel = 1, Steer = t < 15 ? .15f : 0 }; sim.Tick(inp); } float nudge = Vector3.Dot(c.Pos - p0, r0);
            // Wall: real road, steer into it, then a plain driver takes over
            var road = new RaceSim(new RaceConfig { Course = CourseLibrary.Get("stacks1"), Class = cls, Weapons = false, Entrants = [new Entrant { PilotId = "seven" }] }); var w = road.Craft[0]; while (road.Clock < .1f) road.Tick(new CraftInput[1]);
            var g = road.Course.Main.At(3700); w.Pos = g.Pos + g.Up * Tuning.HoverHeight; w.S = 3700; w.Fwd = Vector3.Normalize(g.Fwd + g.Right * MathF.Tan(10 * MathF.PI / 180)); w.Vel = w.Fwd * road.TopSpeed; w.Progress = 3700 - road.Course.LapLength; var pilot = Rivals.Field(road, Difficulty.Normal, null, _ => RivalProfile.Get("seven"))[0];
            float low = 9, back = 9; bool hit = false; int hitAt = 0; for (int t = 0; t < 400; t++) { inp[0] = hit ? pilot.Think(road, w) with { Turbo = false } : new CraftInput { Accel = 1 }; road.Tick(inp); if (!hit && road.Events.Any(e => e.Kind == Ev.WallHit)) { hit = true; hitAt = t; } if (hit) { low = MathF.Min(low, w.Speed / road.TopSpeed); if (w.Speed > .95f * road.TopSpeed && t > hitAt + 5 && MathF.Abs(Vector3.Dot(w.Vel, road.Course.Main.At(w.S).Right)) < 4) { back = (t - hitAt) / 60f; break; } } }
            Console.WriteLine($"| {cls} | {n90 / 60f:F2} | {p90 / 60f:F2} | {p10 / 60f:F2} | {carry * 57.3f:F1} | {flat:F0} | {keep * 100:F0} | {abR:F0} | {abKeep * 100:F0} | {there / 60f:F2} | {settled / 60f:F2} | {over:F1} | {nudge:F1} | {low * 100:F0} | {back:F2} |");
        }
    }

    sealed record Style(string Name, float Skill, float AirBrake, bool Lift, bool Air = true);
    static readonly Style[] Styles = [new("ace", 1, 1, true), new("ace, no air brakes", 1, 0, true), new("ace, never lifts", 1, 1, false), new("ace, neither", 1, 0, false), new("average", .6f, 1, true), new("beginner", .2f, 1, true), new("beginner, stick only", .2f, 0, false)];
    public static void Styles_(string[] courses, SpeedClass[] classes, int races)
    {
        Console.WriteLine("| Class | Course | Driver | Time s | Loss % | Walls | Wall speed lost, sum | Resets | Lift or brake % of time | Air brake % of time |\n|---|---|---|--:|--:|--:|--:|--:|--:|--:|");
        foreach (var cls in classes)
        {
            var sum = new double[Styles.Length, 7];
            foreach (var id in courses)
            {
                var row = new double[Styles.Length, 7];
                Parallel.For(0, Styles.Length * races, new ParallelOptions { MaxDegreeOfParallelism = 3 }, job =>
                {
                    int k = job / races; var st = Styles[k]; var sim = new RaceSim(new RaceConfig { Course = TestCourses.Get(id), Class = cls, Seed = (ulong)(job % races) + 3, Weapons = false, Entrants = [new Entrant { PilotId = "seven" }] });
                    var p = Rivals.Field(sim, Difficulty.Normal, null, _ => new RivalProfile { Id = "solo", Fixed = PilotSkill.Flat(st.Skill), AirBrake = st.AirBrake })[0]; var inp = new CraftInput[1]; var me = sim.Craft[0]; var r = new double[7]; int ticks = 0;
                    while (!me.Finished && sim.Clock < 900)
                    {
                        inp[0] = p.Think(sim, me); if (!st.Lift) { inp[0].Accel = 1; inp[0].Brake = 0; } if (st.AirBrake == 0) inp[0].AirLeft = inp[0].AirRight = 0;
                        float was = me.Speed; sim.Tick(inp); if (!sim.Started) continue; ticks++; if (inp[0].Accel < .5f) r[4]++; if (inp[0].AirLeft + inp[0].AirRight > .1f) r[5]++;
                        foreach (var e in sim.Events) if (e.Kind == Ev.WallHit) { r[1]++; r[2] += MathF.Max(0, was - me.Speed); } else if (e.Kind == Ev.Reset) r[3]++;
                    }
                    r[0] = me.Finished ? me.FinishTime : 900; r[4] *= 100.0 / ticks; r[5] *= 100.0 / ticks; lock (row) for (int i = 0; i < 7; i++) row[k, i] += r[i] / races;
                });
                for (int k = 0; k < Styles.Length; k++) { Print(cls, id, k, row); for (int i = 0; i < 7; i++) sum[k, i] += row[k, i]; }
            }
            if (courses.Length > 1) for (int k = 0; k < Styles.Length; k++) { for (int i = 0; i < 7; i++) sum[k, i] /= courses.Length; }
            if (courses.Length > 1) for (int k = 0; k < Styles.Length; k++) Print(cls, "**all**", k, sum);
        }
        static void Print(SpeedClass cls, string id, int k, double[,] v) => Console.WriteLine($"| {cls} | {id} | {Styles[k].Name} | {v[k, 0]:F1} | {(v[k, 0] / v[0, 0] - 1) * 100:F1} | {v[k, 1]:F1} | {v[k, 2]:F0} | {v[k, 3]:F1} | {v[k, 4]:F0} | {v[k, 5]:F0} |");
    }
}
