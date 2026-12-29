using System.Numerics;
using Sootline.Core;
namespace Sootline.Sim;

/// <summary>Could a player tell the seven rivals apart? Counts only what can be seen from another craft, then tests it: hide the names and guess them back from behaviour alone.</summary>
public static class Personality
{
    static readonly string[] Ids = [.. RaceRun.Pilots.Where(p => p != "seven")];
    /// <summary>What can be seen, per three minutes of racing unless it says otherwise.</summary>
    static readonly string[] Seen = ["rockets fired", "rocket carried s", "rocket shot from m", "slams that hit", "slams", "shield raised", "shield seconds", "raised before impact s", "thrown back", "covered others", "wall hits", "turn-offs taken", "turbo bursts", "turbo burst s", "in someone's way s", "beside someone s", "charge kept s", "charge passed", "charge grounded", "air s", "hits on whoever hit them", "eased off with someone behind s", "swings of the tail", "walls of water raised"];

    public static void Run(string[] courses, SpeedClass cls, int races, ulong seed, RunOptions o, int threads)
    {
        var rows = new List<(string course, int n, string who, double[] v)>(); int metrics = Seen.Length;
        Parallel.For(0, courses.Length * races, new ParallelOptions { MaxDegreeOfParallelism = threads }, job =>
        {
            var id = courses[job / races]; double[][]? sum = null, many = null; float[] loaded = [], shield = [], turbo = [], charged = [], swung = []; int[] lastBy = [], swing = []; double clock = 0; string[] who = [];
            RaceRun.Run(id, cls, seed + (ulong)job, o, sim =>
            {
                int n = sim.Craft.Length;
                if (sum == null) { who = [.. sim.Craft.Select(c => c.PilotId)]; sum = [.. who.Select(_ => new double[metrics])]; many = [.. who.Select(_ => new double[metrics])]; loaded = new float[n]; shield = new float[n]; turbo = new float[n]; charged = new float[n]; swung = new float[n]; swing = new int[n]; lastBy = new int[n]; Array.Fill(lastBy, -1); }
                void Add(int c, int k, double v) { sum![c][k] += v; many![c][k]++; }
                foreach (var e in sim.Events)
                    switch (e.Kind)
                    {
                        case Ev.Fired: Add(e.A, 0, 1); Add(e.A, 1, sim.Clock - loaded[e.A]); loaded[e.A] = sim.Clock; if (e.B >= 0) Add(e.A, 2, Vector3.Distance(sim.Craft[e.A].Pos, sim.Craft[e.B].Pos)); break;
                        case Ev.PadTaken: if (e.Value < 2 && sim.Craft[e.A].ShotCount == 1) loaded[e.A] = sim.Clock; break;
                        case Ev.SlamHit: Add(e.A, 3, 1); if (lastBy[e.A] == e.B) { Add(e.A, 20, 1); lastBy[e.A] = -1; } lastBy[e.B] = e.A; break;
                        case Ev.RocketHit: if (lastBy[e.A] == e.B) { Add(e.A, 20, 1); lastBy[e.A] = -1; } lastBy[e.B] = e.A; break;
                        case Ev.Slammed: Add(e.A, 4, 1); break;
                        case Ev.ShieldUp: Add(e.A, 5, 1); foreach (var r in sim.Rockets) if (r.Target == e.A && r.TimeToTarget < 3) { Add(e.A, 7, r.TimeToTarget); break; } break;
                        case Ev.RocketReflected: Add(e.A, 8, 1); break;
                        case Ev.RocketCovered: Add(e.A, 9, 1); break;
                        case Ev.WallHit: Add(e.A, 10, 1); break;
                        case Ev.WaterWall: Add(e.A, 23, 1); break;
                        case Ev.TurboOn: Add(e.A, 12, 1); break;
                        case Ev.ChargePassed: Add(e.A, 17, 1); break;
                        case Ev.ChargeGrounded: Add(e.A, 18, 1); break;
                    }
                if (sim.Clock < 3) return; clock = sim.Clock;
                for (int i = 0; i < n; i++)
                {
                    var c = sim.Craft[i]; if (c.Finished || !c.Active) continue; var s = sum[i];
                    if (c.ShieldUp) s[6] += Tuning.Dt;
                    if (c.TurboOn) turbo[i] += Tuning.Dt; else if (turbo[i] > 0) { Add(i, 13, turbo[i]); turbo[i] = 0; }
                    if (c.Charged) charged[i] += Tuning.Dt; else if (charged[i] > 0) { Add(i, 16, charged[i]); charged[i] = 0; }
                    if (c.Airborne) s[19] += Tuning.Dt;
                    int road = (int)shield[i]; if (road != c.RouteId) { if (c.RouteId != 0) Add(i, 11, 1); shield[i] = c.RouteId; }
                    float vl = Vector3.Dot(c.Vel, sim.Course.Routes[c.RouteId].At(c.S).Right); if (MathF.Abs(vl) > 4 && MathF.Sign(vl) != swing[i]) { if (sim.Clock - swung[i] < .6f) Add(i, 22, 1); swing[i] = MathF.Sign(vl); swung[i] = sim.Clock; }
                    bool way = false, beside = false, chased = false;
                    foreach (var q in sim.Craft)
                    {
                        if (q == c || !q.Active || q.RouteId != c.RouteId) continue; double d = c.Progress - q.Progress; float lat = MathF.Abs(c.Lat - q.Lat);
                        way |= d is > 5 and < 25 && lat < 2.5f; beside |= Math.Abs(d) < 7 && lat < 10; chased |= d is > 0 and < 28;
                    }
                    if (way) s[14] += Tuning.Dt; if (beside) s[15] += Tuning.Dt; if (chased && c.Input.Accel < .5f) s[21] += Tuning.Dt;
                }
            });
            if (sum == null) return;
            // Means of moments: over the times it happened. The rest per three minutes.
            for (int i = 0; i < sum.Length; i++) for (int k = 0; k < metrics; k++) if (k is 1 or 2 or 7 or 13 or 16) sum[i][k] = many![i][k] > 0 ? sum[i][k] / many[i][k] : double.NaN; else sum[i][k] *= 180 / clock;
            lock (rows) for (int i = 0; i < sum.Length; i++) rows.Add((id, job, who[i], sum[i]));
        });
        rows.Sort((a, b) => (a.n, a.who).CompareTo((b.n, b.who)));
        Console.WriteLine($"{courses.Length * races} races, {cls}, {o.Difficulty}. Per three minutes, or the mean of the times it happened.\n\n| Seen from outside | {string.Join(" | ", Ids)} |\n|---|{string.Concat(Ids.Select(_ => "--:|"))}");
        double Mean(string p, int k) => rows.Where(r => r.who == p && !double.IsNaN(r.v[k])).Select(r => r.v[k]).DefaultIfEmpty(0).Average();
        for (int k = 0; k < metrics; k++)
        {
            var m = Ids.Select(p => Mean(p, k)).ToArray(); double hi = m.Max(), lo = m.Min();
            Console.WriteLine($"| {Seen[k]} | {string.Join(" | ", m.Select(v => (v == hi ? "**" : v == lo ? "_" : "") + v.ToString(hi < 10 ? "F2" : "F1") + (v == hi ? "**" : v == lo ? "_" : "")))} |");
        }
        // The blind test. Learn from the even races, guess in the odd ones, from the mean of 1, 3 or 6 races on the same kind of course.
        var used = rows.Where(r => r.who != "seven").ToArray(); var mid = new double[metrics]; var dev = new double[metrics];
        for (int k = 0; k < metrics; k++) { var x = used.Select(r => r.v[k]).Where(v => !double.IsNaN(v)).ToArray(); if (x.Length == 0) { dev[k] = 1; continue; } mid[k] = x.Average(); }
        double Z(double v, int k) => double.IsNaN(v) ? 0 : v - mid[k];
        // Spread inside one pilot, so loud but erratic habits count for less than steady ones.
        for (int k = 0; k < metrics; k++) dev[k] = Math.Max(1e-3, Math.Sqrt(Ids.Average(p => { var x = used.Where(r => r.who == p && r.n % 2 == 0).Select(r => Z(r.v[k], k)).ToArray(); double a = x.Average(); return x.Average(v => (v - a) * (v - a)); })));
        var centre = Ids.ToDictionary(p => p, p => Enumerable.Range(0, metrics).Select(k => used.Where(r => r.who == p && r.n % 2 == 0).Average(r => Z(r.v[k], k)) / dev[k]).ToArray());
        Console.WriteLine($"\nBlind test: names hidden, guessed back from the table above. Chance is {100 / Ids.Length}%.\n\n| Races watched | All | {string.Join(" | ", Ids)} |\n|--:|--:|{string.Concat(Ids.Select(_ => "--:|"))}"); var miss = new int[Ids.Length, Ids.Length];
        foreach (int watch in new[] { 1, 3, 6 })
        {
            var right = new int[Ids.Length]; var tried = new int[Ids.Length];
            for (int p = 0; p < Ids.Length; p++)
            {
                var test = used.Where(r => r.who == Ids[p] && r.n % 2 == 1).ToArray(); var rng = new Rng((ulong)p + 9);
                for (int t = 0; t < 200; t++)
                {
                    var x = new double[metrics]; for (int w = 0; w < watch; w++) { var r = test[rng.Int(test.Length)]; for (int k = 0; k < metrics; k++) x[k] += Z(r.v[k], k) / dev[k] / watch; }
                    int guess = Enumerable.Range(0, Ids.Length).MinBy(q => centre[Ids[q]].Select((c, k) => (c - x[k]) * (c - x[k])).Sum()); tried[p]++; if (guess == p) right[p]++; if (watch == 3) miss[p, guess]++;
                }
            }
            Console.WriteLine($"| {watch} | {right.Sum() * 100 / tried.Sum()}% | {string.Join(" | ", right.Select((r, i) => r * 100 / tried[i] + "%"))} |");
        }
        Console.WriteLine($"\nMistakes after three races, in % (row is the pilot, column the guess).\n\n| | {string.Join(" | ", Ids)} |\n|---|{string.Concat(Ids.Select(_ => "--:|"))}");
        for (int p = 0; p < Ids.Length; p++) Console.WriteLine($"| {Ids[p]} | {string.Join(" | ", Enumerable.Range(0, Ids.Length).Select(q => miss[p, q] / 2))} |");
        // What marks each one out most.
        Console.WriteLine(); foreach (var p in Ids) Console.WriteLine($"{p}: " + string.Join(", ", Enumerable.Range(0, metrics).Select(k => (k, d: centre[p][k] - Ids.Where(q => q != p).Average(q => centre[q][k]))).OrderByDescending(x => Math.Abs(x.d)).Take(4).Select(x => $"{(x.d > 0 ? "more" : "less")} {Seen[x.k]} ({x.d:+0.0;-0.0})")));
    }
}
