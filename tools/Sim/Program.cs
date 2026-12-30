using System.Diagnostics;
using System.Globalization;
using Sootline.Core;
using Sootline.Core.Tests;
using Sootline.Sim;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

const string Usage = """
sootsim race  [course] [class] [--seed S] [--difficulty easy|normal|hard] [--seven average|good] [--grudges] [--laps N] [--no-weapons] [--mode race|teams|..] [--log] [--follow pilot --from s --to s]
sootsim batch [--races N] [--courses all|test|id,id] [--class all|rated,..] [--seed S] [--difficulty ..] [--seven ..] [--grudges] [--mode all|race,teams,elimination,party,duel,timetrial] [--threads N] [--out folder]
             --difficulty also takes a list or all. --races is per course, class, difficulty and mode
sootsim line  [course] [class] [--step n]   racing line, corners, jumps and branches
sootsim solo  [course] [class] [--races N] [--log] [--trace]   lone pace by skill level, with wall hits or a full trace
sootsim handling [--feel] [--courses all|id,id] [--class ..] [--races N]   stick response, and drivers with and without lifting and air brakes
sootsim threat [--races N] [--courses ..] [--class ..]   seconds a victim gets between a rocket being fired and it arriving
sootsim spots  [course] [class] [--races N] [--where metres]   where craft hit things, stand still or need rescue, in 50 m steps. --where prints each case near there
sootsim who    [--races N] [--courses ..] [--class ..] [--grudges]   what sets the seven rivals apart, seen from outside, and a blind test
sootsim season [--seasons N] [--difficulty ..] [--style all|average|rough|clean|reformed|good]   whole seasons through real races
sootsim goals  [--races N] [--difficulty ..|all] [--levels .1,.2] [--style a,b] [--events 1,2]   how often each place comes up in every season event, as CSV
sootsim duels  [--races N] [--difficulty ..] [--style average|good|..]   one duel against each rival at each event of the season
sootsim nights [--races N] [--cases N] [--class ..] [--threads N]   whole party evenings for 2, 3 and 4 players: how often a race leads to a duel
sootsim fuzz  [--cases N] [--from K] [--seed S] [--courses all|test|id,id] [--threads N]   bad driving, broken input and bad luck; every tick is checked. --cases 1 --from K repeats one case
Races is per course and class. Courses starting with t- are small test courses.
""";
if (args.Length == 0) { Console.WriteLine(Usage); return 0; }
string? Opt(string k) { int i = Array.IndexOf(args, "--" + k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
bool Flag(string k) => Array.IndexOf(args, "--" + k) >= 0;
var plain = new List<string>(); for (int i = 1; i < args.Length; i++) { if (!args[i].StartsWith("--")) plain.Add(args[i]); else if (args[i] is not ("--grudges" or "--log" or "--no-weapons" or "--trace" or "--feel")) i++; }
T[] Many<T>(string? s, T one) where T : struct, Enum => s == null ? [one] : s == "all" ? Enum.GetValues<T>() : [.. s.Split(',').Select(x => Enum.Parse<T>(x, true))];
var levels = Many(Opt("difficulty"), Difficulty.Normal); var kinds = Many(Opt("mode"), Kind.Race);
var opt = new RunOptions(levels[0], Opt("seven") ?? "average", Flag("grudges"), !Flag("no-weapons"), int.Parse(Opt("laps") ?? "0"), kinds[0]);
ulong seed = ulong.Parse(Opt("seed") ?? "1"); int threads = int.Parse(Opt("threads") ?? "3");
SpeedClass Class(string s) => Enum.Parse<SpeedClass>(s, true);

switch (args[0])
{
    case "race":
        {
            var names = Array.Empty<string>();
            var follow = Opt("follow"); float from = float.Parse(Opt("from") ?? "0"), to = float.Parse(Opt("to") ?? "999");
            var log = RaceRun.Run(plain.ElementAtOrDefault(0) ?? "stacks1", Class(plain.ElementAtOrDefault(1) ?? "rated"), seed, opt, !Flag("log") && follow == null ? null : (Action<RaceSim>)(sim =>
            {
                if (follow != null) { if (sim.Clock >= from && sim.Clock <= to && (int)(sim.Clock * 60) % 6 == 0) { var c = Array.Find(sim.Craft, c => c.PilotId == follow)!; Console.WriteLine($"{sim.Clock,7:F1} {follow} P{c.Place} road {c.RouteId} s {c.S:F0} lat {c.Lat:F1} v {c.Speed:F0} across {System.Numerics.Vector3.Dot(c.Vel, sim.Course.Routes[c.RouteId].At(c.S).Right):F0} {(c.Airborne ? "air" : "")} slow {c.HitSlow:F1} {string.Join(' ', sim.Craft.Where(o => o != c && MathF.Abs(o.S - c.S) < 40).Select(o => $"{o.PilotId} {o.S - c.S:F0}/{o.Lat - c.Lat:F0}"))}"); } if (!Flag("log")) return; }
                foreach (var e in sim.Events)
                    if (e.Kind is not (Ev.CountdownBeep or Ev.TurboOn or Ev.TurboEmpty or Ev.Launched or Ev.Landed or Ev.ChargeTick or Ev.GatePassed))
                        Console.WriteLine($"{sim.Clock,7:F2} {e.Kind,-15} {(e.A >= 0 ? sim.Craft[e.A].PilotId : "-"),-6} {(e.B >= 0 ? sim.Craft[e.B].PilotId : ""),-6} {e.Value:F2} {(e.Kind == Ev.Reset ? $"at {sim.Craft[e.A].S:F0} on road {sim.Craft[e.A].RouteId}" : "")}");
            }));
            foreach (var c in log.Craft.OrderBy(c => c.Place)) Console.WriteLine($"{c.Place} {c.Pilot,-6} grid {c.Grid} {c.Time:F2} best {c.BestLap:F2} hits {c.Hits}/{c.HitsTaken} slams {c.SlamHits}/{c.Slams} shields {c.Shields} walls {c.WallHits} resets {c.Resets} wrecks {c.Wrecks} branches {c.Branches} air {c.Air:F1} charge {c.Strikes}s {c.Passed}p {c.Grounded}g {c.Burst}b gates missed {c.GatesMissed}");
            Console.WriteLine($"lead changes {log.LeadChanges}, overtakes {log.Overtakes}, {log.ThinkMicros:F2} us per craft per tick, {log.ThinkBytes} bytes, max hunters {log.MaxHunters}. {log.Failure ?? "ok"}");
            return log.Failure == null ? 0 : 1;
        }
    case "batch":
        {
            var which = Opt("courses") ?? "all"; var ids = which switch { "all" => CourseLibrary.Ids.ToArray(), "test" => TestCourses.Ids, _ => which.Split(',') };
            var cs = Opt("class") ?? "rated"; var classes = cs == "all" ? Enum.GetValues<SpeedClass>() : [.. cs.Split(',').Select(Class)]; int races = int.Parse(Opt("races") ?? "40");
            var jobs = (from c in ids from k in classes from d in levels from m in kinds from r in Enumerable.Range(0, races) select (c, k, o: opt with { Difficulty = d, Kind = m }, s: seed + (ulong)(r + races * (Array.IndexOf(ids, c) * classes.Length + Array.IndexOf(classes, k))))).ToArray(); // Every course and class draws its own grids. Difficulties and modes share them, so they compare.
            var logs = new RaceLog[jobs.Length]; var sw = Stopwatch.StartNew();
            Parallel.For(0, jobs.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => logs[i] = RaceRun.Run(jobs[i].c, jobs[i].k, jobs[i].s, jobs[i].o));
            var md = Report.Markdown(logs, opt, sw.Elapsed.TotalSeconds); Console.WriteLine(md);
            if (Opt("out") is { } dir) { Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "report.md"), md); File.WriteAllText(Path.Combine(dir, "report.json"), Report.Json(logs, opt)); }
            return logs.Any(l => l.Failure != null) ? 1 : 0;
        }
    case "nights":
        {
            int races = int.Parse(Opt("races") ?? "8"), cases = int.Parse(Opt("cases") ?? "6"); var ids = CourseLibrary.Ids.Where(c => c != "haul").ToArray(); var cls = Class(Opt("class") ?? "rated"); var all = new RaceLog[cases * 3][];
            Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => all[i] = RaceRun.Night([.. Enumerable.Range(0, races).Select(k => ids[(i * 3 + k) % ids.Length])], cls, seed + (ulong)i, opt, 2 + i % 3));
            for (int n = 2; n <= 4; n++) { var l = all.Where((_, i) => 2 + i % 3 == n).ToArray(); int r = l.Sum(x => x.Length), d = l.Sum(x => x.Count(y => y.DuelTime >= 0)); Console.WriteLine($"{n} players: {d} duels after {r} races, {100.0 * d / r:F0}%. By race: {string.Join(" ", Enumerable.Range(0, races).Select(k => l.Count(x => x[k].DuelTime >= 0)))} of {l.Length}"); }
            foreach (var f in all.SelectMany(x => x).Where(x => x.Failure != null)) Console.WriteLine($"{f.Course} {f.Seed}: {f.Failure}"); return 0;
        }
    case "fuzz":
        {
            var which = Opt("courses") ?? "all"; string[] ids = which switch { "all" => [.. CourseLibrary.Ids, .. TestCourses.Ids], "test" => TestCourses.Ids, _ => which.Split(',') }; int from = int.Parse(Opt("from") ?? "0"), cases = int.Parse(Opt("cases") ?? "840"), done = 0; var sw = Stopwatch.StartNew(); var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
            Parallel.For(from, from + cases, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => { if (Fuzz.Run(FuzzCase.Make(i, seed, ids), true) is { } b) { bad.Add(b); Console.WriteLine("FAIL " + b); } if (Interlocked.Increment(ref done) % 100 == 0) Console.WriteLine($"{done} done, {bad.Count} failed, {sw.Elapsed.TotalSeconds:F0} s"); });
            Console.WriteLine($"{cases} cases, each run twice, {ids.Length} courses, seed {seed}: {bad.Count} failed. {sw.Elapsed.TotalSeconds:F0} s."); return bad.IsEmpty ? 0 : 1;
        }
    case "line":
        {
            var course = RaceRun.Course(plain.ElementAtOrDefault(0) ?? "stacks1"); var cls = Class(plain.ElementAtOrDefault(1) ?? "rated"); var sw = Stopwatch.StartNew(); var book = LineBook.For(course, cls);
            Console.WriteLine($"{course.Name} {course.LapLength:F0} m, solved in {sw.ElapsedMilliseconds} ms");
            foreach (var l in book.Lines)
            {
                Console.WriteLine($"route {l.Route.Id} {l.Route.Name}: {l.Route.Length:F0} m, {l.Time:F2} s{(l.Route.IsMain ? "" : $" against {book.MainTime[l.Route.Id]:F2} s on the main road, {l.Route.MainStart:F0} to {l.Route.MainEnd:F0}")}, slowest {l.Points.Min(p => p.V):F0} m/s, tightest {1 / l.Points.Max(p => MathF.Abs(p.K)):F0} m, corners {l.Points.Max(p => p.Corner)}");
                foreach (var g in l.Gaps) Console.WriteLine($"  jump {g.S0:F0}-{g.S1:F0} needs {g.MinV:F0} m/s");
                if (l.Route.IsMain) for (int i = 0; i < l.Points.Length; i += (Opt("step") is { } st ? int.Parse(st) : 25)) { var p = l.Points[i]; Console.WriteLine($"  {i * l.Route.SampleStep,6:F0} y {p.Y,6:F1} [{p.Lo,6:F1} {p.Hi,6:F1}] k {p.K,8:F4} centre {l.Route.Samples[i].Curvature,8:F4} v {p.V,4:F0} corner {p.Corner} at {l.Route.Samples[i].Pos.X:F0} {l.Route.Samples[i].Pos.Y:F0} {l.Route.Samples[i].Pos.Z:F0}"); }
            }
            return 0;
        }
    case "solo":
        {
            // Pure pace: one craft alone at several skill levels.
            var id = plain.ElementAtOrDefault(0) ?? "stacks1"; var cls = Class(plain.ElementAtOrDefault(1) ?? "rated"); int races = int.Parse(Opt("races") ?? "8");
            foreach (float k in new[] { .2f, .3f, .45f, .6f, .75f, .88f, 1f })
            {
                double time = 0, best = 0, dist = 0, lost = 0, walls = 0, missed = 0, air = 0; int done = 0;
                for (int r = 0; r < races; r++)
                {
                    var sim = new RaceSim(new RaceConfig { Course = RaceRun.Course(id), Class = cls, Seed = seed + (ulong)r, Entrants = [new Entrant { PilotId = "seven" }] });
                    var p = Rivals.Field(sim, opt.Difficulty, null, _ => new RivalProfile { Id = "solo", Fixed = PilotSkill.Flat(k) })[0]; var inp = new CraftInput[1]; var me = sim.Craft[0]; int resets = 0;
                    while (!sim.Over && sim.Clock < 500) { inp[0] = p.Think(sim, me); sim.Tick(inp); if (Flag("trace") && r == 0 && k > .8f && k < .9f && (int)(sim.Clock * 60) % 6 == 0) Console.WriteLine($"{sim.Clock:F1} {p.Trace()}"); dist += me.Finished ? 0 : me.Speed / 60; if (me.Airborne) air += 1 / 60.0; foreach (var e in sim.Events) { if (e.Kind == Ev.Reset) resets++; if (e.Kind == Ev.WallHit) walls++; if (Flag("log") && e.Kind is Ev.WallHit or Ev.GateMissed && r == 0) Console.WriteLine($"  {e.Kind} {sim.Clock:F2} route {me.RouteId} s {me.S:F0} lat {me.Lat:F1} v {me.Speed:F0} {e.Value:F2} {(me.Airborne ? "air" : "")}"); } }
                    if (me.Finished) { done++; time += me.FinishTime; best += me.BestLap; }
                    lost += resets; missed += me.GatesMissed;
                }
                Console.WriteLine($"skill {k:F2}: {time / done:F2} s, best lap {best / done:F2}, driven {dist / races:F0} m, walls {walls / races:F1}, resets {lost / races:F1}, gates missed {missed / races:F1}, air {air / races:F1} s, finished {done}/{races}");
            }
            return 0;
        }
    case "handling":
        {
            // Stick response on an empty pan, then what lifting and air brakes are worth.
            HandlingBench.Feel(); if (Flag("feel")) return 0; Console.WriteLine();
            var which = Opt("courses") ?? "all"; HandlingBench.Styles_(which == "all" ? CourseLibrary.Ids.Where(i => i != "haul").ToArray() : which.Split(','), Opt("class") is { } k ? [.. k.Split(',').Select(Class)] : Enum.GetValues<SpeedClass>(), int.Parse(Opt("races") ?? "4"));
            return 0;
        }
    case "threat":
        {
            // Only rockets that reached someone count. The warning cannot come before the launch, so launch to arrival is all the time there is.
            var ids = Opt("courses") is null or "all" ? CourseLibrary.Ids.ToArray() : Opt("courses")!.Split(','); int races = int.Parse(Opt("races") ?? "10"); Console.WriteLine("| Class | Rocket | Fired | Arrivals | Under .4 s % | Under .6 s % | Under .8 s % | Median s | 10th percentile s | Hit % of arrivals | Hit % of fired | Not the target % | Shot from m (p10, median) | Warnings a rocket | Bystanders: no warning % | warned under .4 s % | median warning s |\n|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
            foreach (var cls in Opt("class") is { } tc && tc != "all" ? [.. tc.Split(',').Select(Class)] : Enum.GetValues<SpeedClass>())
            {
                var all = new List<(int kind, float t, bool hit, float from, bool meant, float told)>(); var fired = new int[2]; var warnings = new int[2];
                Parallel.ForEach(from c in ids from r in Enumerable.Range(0, races) select (c, r), new ParallelOptions { MaxDegreeOfParallelism = threads }, j =>
                {
                    var born = new Dictionary<int, (float t, int kind, float from, int at)>(); var told = new Dictionary<(int, int), float>(); var mine = new List<(int, float, bool, float, bool, float)>(); var shots = new int[2]; var warned = new int[2];
                    RaceRun.Run(j.c, cls, seed + (ulong)j.r, opt, sim =>
                    {
                        foreach (var e in sim.Events)
                            if (e.Kind == Ev.Warning) { told[(e.C, e.B)] = sim.Clock; warned[(int)e.Value]++; }
                            else if (e.Kind == Ev.Fired) { born[e.C] = (sim.Clock, (int)e.Value, e.B < 0 ? -1 : System.Numerics.Vector3.Distance(sim.Craft[e.A].Pos, sim.Craft[e.B].Pos), e.B); shots[(int)e.Value]++; }
                            else if (e.Kind is Ev.RocketHit or Ev.RocketBlocked or Ev.RocketReflected && born.Remove(e.C, out var b)) mine.Add((b.kind, sim.Clock - b.t, e.Kind == Ev.RocketHit, b.from, b.at == (e.Kind == Ev.RocketHit ? e.B : e.A), told.TryGetValue((e.C, e.Kind == Ev.RocketHit ? e.B : e.A), out var w) ? sim.Clock - w : 0));
                    });
                    lock (all) { all.AddRange(mine); fired[0] += shots[0]; fired[1] += shots[1]; warnings[0] += warned[0]; warnings[1] += warned[1]; }
                });
                foreach (int k in new[] { 0, 1 })
                {
                    var t = all.Where(x => x.kind == k).OrderBy(x => x.t).ToArray(); if (t.Length == 0) continue; var m = t.Where(x => x.from >= 0).Select(x => x.from).Order().ToArray(); var by = t.Where(x => !x.meant).Select(x => x.told).Order().ToArray();
                    Console.WriteLine($"| {cls} | {(PadKind)k} | {fired[k]} | {t.Length} | {t.Count(x => x.t < .4f) * 100 / t.Length} | {t.Count(x => x.t < .6f) * 100 / t.Length} | {t.Count(x => x.t < .8f) * 100 / t.Length} | {t[t.Length / 2].t:F2} | {t[t.Length / 10].t:F2} | {t.Count(x => x.hit) * 100 / t.Length} | {t.Count(x => x.hit) * 100 / fired[k]} | {t.Count(x => !x.meant) * 100 / t.Length} | {m[m.Length / 10]:F0}, {m[m.Length / 2]:F0} | {(float)warnings[k] / fired[k]:F2} | {by.Count(x => x == 0) * 100 / Math.Max(1, by.Length)} | {by.Count(x => x < .4f) * 100 / Math.Max(1, by.Length)} | {(by.Length == 0 ? 0 : by[by.Length / 2]):F2} |");
                    if (Flag("log")) foreach (var x in t.Where(x => x.t < .8f)) Console.WriteLine($"  {x.t:F2} from {x.from:F0} m {(x.hit ? "hit" : "stopped")} {(x.meant ? "" : "someone else")}");
                }
            }
            return 0;
        }
    case "spots":
        {
            var id = plain.ElementAtOrDefault(0) ?? "stacks2"; var cls = Class(plain.ElementAtOrDefault(1) ?? "unlicensed"); int races = int.Parse(Opt("races") ?? "12"); float where = float.Parse(Opt("where") ?? "-1");
            var at = new SortedDictionary<(int route, int s), (int walls, double hard, int slow, int resets, double lat, double speed, double shoved, double after)>(); var said = new List<string>();
            Parallel.For(0, races, new ParallelOptions { MaxDegreeOfParallelism = threads }, r => RaceRun.Run(id, cls, seed + (ulong)r, opt, sim =>
            {
                void Add(Craft c, int w, float hard, int slow, int reset, string what)
                {
                    lock (at)
                    {
                        var k = (c.RouteId, (int)(c.S / 50) * 50); at.TryGetValue(k, out var v); at[k] = (v.walls + w, v.hard + hard, v.slow + slow, v.resets + reset, v.lat + w * c.Lat, v.speed + w * c.Speed, v.shoved + (w > 0 && c.ShoveTime > 0 ? 1 : 0), v.after + (w > 0 && c.HitSlow > 0 ? 1 : 0));
                        if (where >= 0 && c.RouteId == 0 && MathF.Abs(c.S - where) < 60 && said.Count < 60) said.Add($"seed {seed + (ulong)r} {sim.Clock:F1} {c.PilotId} {what} {hard:F2} s {c.S:F0} lat {c.Lat:F1} v {c.Speed:F0} shove {c.ShoveTime:F1} slow {c.HitSlow:F1}");
                    }
                }
                foreach (var e in sim.Events) if (e.Kind == Ev.WallHit) Add(sim.Craft[e.A], 1, e.Value, 0, 0, "wall"); else if (e.Kind == Ev.Reset) Add(sim.Craft[e.A], 0, 0, 0, 1, "rescue");
                if (sim.Clock > 4) foreach (var c in sim.Craft) if (c.State == CraftState.Racing && c.Speed < 12) Add(c, 0, 0, 1, 0, "slow");
            }));
            Console.WriteLine("| Road | From m | Hits a race | Mean force | Mean lat | Mean speed | After a shove % | After a rocket % | Standing s a race | Rescues |\n|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
            foreach (var (k, v) in at.Where(x => x.Value.walls > races / 6 || x.Value.resets > 0 || x.Value.slow > 30)) Console.WriteLine($"| {k.route} | {k.s} | {(double)v.walls / races:F1} | {v.hard / Math.Max(1, v.walls):F2} | {v.lat / Math.Max(1, v.walls):F1} | {v.speed / Math.Max(1, v.walls):F0} | {100 * v.shoved / Math.Max(1, v.walls):F0} | {100 * v.after / Math.Max(1, v.walls):F0} | {v.slow / 60.0 / races:F2} | {v.resets} |");
            Console.WriteLine($"{at.Values.Sum(v => v.walls) / (double)races:F1} hits a race"); foreach (var l in said) Console.WriteLine(l); return 0;
        }
    case "who":
        {
            var ids = Opt("courses") is null or "all" ? CourseLibrary.Ids.Where(c => c != "haul").ToArray() : Opt("courses")!.Split(',');
            Personality.Run(ids, Class(Opt("class") ?? "rated"), int.Parse(Opt("races") ?? "12"), seed, opt, threads); return 0;
        }
    case "duels":
        {
            // Every rival at every event that can end in a duel, with the parts a fourth place on every night would have paid for.
            int n = int.Parse(Opt("races") ?? "4"); var ev = SeasonPlan.Events.Where(e => e.CourseId != "haul" && !e.Solo && e.Number > 1).ToArray(); var ids = Pilots.All.Skip(1).Select(p => p.Id).ToArray(); var st = SeasonRunner.Style(Opt("style") ?? "average");
            var won = new int[ev.Length, ids.Length]; double gap = 0, near = 0;
            Parallel.ForEach(from e in Enumerable.Range(0, ev.Length) from w in Enumerable.Range(0, ids.Length) from r in Enumerable.Range(0, n) select (e, w, r), new ParallelOptions { MaxDegreeOfParallelism = threads }, j =>
            {
                var e = ev[j.e]; var c = new Campaign(new ProfileSave { RacesStarted = (int)seed * 1000 + j.r * 100 + j.w * 10 + j.e });
                foreach (var x in SeasonPlan.Events.TakeWhile(x => x.Number <= e.Number)) { c.Data.Events[x.Number.ToString()] = new() { Done = true }; c.Garage.Scrap += (int)(MetaRules.ActPurse[x.Act - 1] * MetaRules.PlaceShare[3]); SeasonRunner.Shop(c); }
                c.Data.Grudges.Get(ids[j.w]).Score = 4; c.Data.Duel = new() { Rival = ids[j.w], CourseId = Modes.DuelCourse(e.CourseId), Event = e.Number };
                var cfg = c.BuildDuel(CourseLibrary.Get(c.Data.Duel.CourseId), c.NextSeed()); var rows = SeasonRunner.Race(cfg, c.Watch(cfg), c, c.RivalSkill(e), opt.Difficulty, st).Results();
                bool win = Campaign.Outcome(rows, MetaRules.Seven, ids[j.w]) == DuelOutcome.Won; float g = MathF.Abs(rows[0].Time - rows[1].Time);
                lock (won) { if (win) won[j.e, j.w]++; gap += g; if (g < 1) near++; }
            });
            Console.WriteLine($"Duels won by {st.Name} hands on {opt.Difficulty}, %, {n} each.\n\n| Event |" + string.Concat(ids.Select(i => $" {i} |")) + " All |\n|---|" + string.Concat(ids.Select(_ => "--:|")) + "--:|");
            for (int e = 0; e < ev.Length; e++) Console.WriteLine($"| {ev[e].Number} {ev[e].Name} |" + string.Concat(ids.Select((_, w) => $" {won[e, w] * 100 / n} |")) + $" {Enumerable.Range(0, ids.Length).Sum(w => won[e, w]) * 100 / (n * ids.Length)} |");
            Console.WriteLine("| All |" + string.Concat(ids.Select((_, w) => $" {Enumerable.Range(0, ev.Length).Sum(e => won[e, w]) * 100 / (n * ev.Length)} |")) + $" {won.Cast<int>().Sum() * 100 / (n * won.Length)} |\n\nMean gap at the line {gap / (n * won.Length):F1} s, under a second {near * 100 / (n * won.Length):F0}%."); return 0;
        }
    case "goals":
        {
            // Where each kind of player comes in every event of the season, over a range of rival levels, with the parts a fourth place on every night would have paid for.
            int n = int.Parse(Opt("races") ?? "24"); var hands = (Opt("style") ?? "beginner,average,good").Split(',').Select(SeasonRunner.Style).ToArray(); var only = Opt("events")?.Split(',').Select(int.Parse).ToArray(); var ev = SeasonPlan.Events.Where(e => only?.Contains(e.Number) ?? true).ToArray();
            float[] at = Opt("levels") is { } lv ? [.. lv.Split(',').Select(float.Parse)] : []; int cols = at.Length > 0 ? at.Length : levels.Length; var got = new int[ev.Length, hands.Length, cols, 9]; var over = new List<float>[ev.Length, hands.Length]; for (int e = 0; e < ev.Length; e++) for (int h = 0; h < hands.Length; h++) over[e, h] = [];
            Parallel.ForEach(from e in Enumerable.Range(0, ev.Length) from h in Enumerable.Range(0, hands.Length) from k in Enumerable.Range(0, cols) from r in Enumerable.Range(0, n) where !ev[e].Solo || k == 0 select (e, h, k, r), new ParallelOptions { MaxDegreeOfParallelism = threads }, j =>
            {
                var e = ev[j.e]; var c = new Campaign(new ProfileSave { RacesStarted = (int)seed * 1000 + j.r * 20 + j.e }); foreach (var x in SeasonPlan.Events.TakeWhile(x => x.Number < e.Number)) { c.Data.Events[x.Number.ToString()] = new() { Done = true }; c.Garage.Scrap += (int)(MetaRules.ActPurse[x.Act - 1] * MetaRules.PlaceShare[3]); SeasonRunner.Shop(c); }
                var d = at.Length > 0 ? opt.Difficulty : levels[j.k]; float skill = at.Length > 0 ? (at[j.k] - RivalProfile.Level(0, d)) / (RivalProfile.Level(1, d) - RivalProfile.Level(0, d)) : e.RivalSkill;
                var course = CourseLibrary.Get(e.CourseId); var cfg = c.Build(e, course, c.NextSeed()); var w = c.Watch(cfg); var sim = SeasonRunner.Race(cfg, w, c, skill, d, hands[j.h]); var rows = sim.Results(); float need = SeasonPlan.NeededTime(e, course.LapLength, sim.Laps, 0); var rep = c.Complete(e, rows, w, cfg);
                lock (got) { got[j.e, j.h, j.k, e.Solo ? rep.Met ? 1 : 8 : rep.Place]++; if (e.Solo) over[j.e, j.h].Add(rows[0].Time / need); }
            });
            Console.WriteLine("event,hands," + (at.Length > 0 ? "level" : "difficulty") + ",p1,p2,p3,p4,p5,p6,p7,p8");
            for (int e = 0; e < ev.Length; e++) for (int h = 0; h < hands.Length; h++) for (int k = 0; k < (ev[e].Solo ? 1 : cols); k++) Console.WriteLine($"{ev[e].Number},{hands[h].Name},{(at.Length > 0 ? at[k].ToString() : levels[k].ToString())}," + string.Join(",", Enumerable.Range(1, 8).Select(p => got[e, h, k, p])) + (ev[e].Solo ? $" time over target {over[e, h].Average():F3}, worst {over[e, h].Max():F3}" : ""));
            return 0;
        }
    case "season":
        {
            int n = int.Parse(Opt("seasons") ?? "20"); var st = Opt("style") ?? "all"; var styles = SeasonRunner.Styles.Where(s => st == "all" || st.Split(',').Contains(s.Name)).ToArray(); bool ok = true;
            Console.WriteLine($"{n} seasons a style on {opt.Difficulty}.\n\n| Style | Feuds | Allies | Balanced | Races | Misses | Signed through | Duels (range) | Duels won % | Hits by Seven a race | Hits on Seven a race | Covers a season | Scrap spent + left | Mean score at the end | Most feuds, allies at once |\n|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
            var all = new List<(SeasonStyle s, SeasonLog[] l)>();
            foreach (var s in styles)
            {
                var l = new SeasonLog[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => l[i] = SeasonRunner.Play(s, opt.Difficulty, seed + (ulong)i)); all.Add((s, l)); ok &= l.All(x => x.Finished);
                int End(Ending e) => l.Count(x => x.Ending == e) * 100 / n;
                Console.WriteLine($"| {s.Name} | {End(Ending.Feuds)} | {End(Ending.Allies)} | {End(Ending.Balanced)} | {l.Average(x => x.Races):F1} | {l.Average(x => x.Misses):F1} | {l.Average(x => x.Vouched):F1} | {l.Average(x => x.Duels):F1} ({l.Min(x => x.Duels)}-{l.Max(x => x.Duels)}) | {l.Sum(x => x.DuelsWon) * 100 / Math.Max(1, l.Sum(x => x.Duels))} | {l.Average(x => (float)x.HitsBySeven / x.Races):F1} | {l.Average(x => (float)x.HitsOnSeven / x.Races):F1} | {l.Average(x => x.Covers):F1} | {l.Average(x => x.Spent):F0} + {l.Average(x => x.ScrapLeft):F0} | {l.Average(x => x.Scores.Values.Average()):F1} | {l.Average(x => x.PeakFeuds):F1}, {l.Average(x => x.PeakAllies):F1} |");
            }
            Console.WriteLine("\nBy event: share meeting the goal at the first try %, mean place then (time over target for the bells), mean tries.\n\n| Event | Goal |" + string.Concat(all.Select(a => $" {a.s.Name} |")) + "\n|---|---|" + string.Concat(all.Select(_ => "--:|")));
            foreach (var e in SeasonPlan.Events) Console.WriteLine($"| {e.Number} {e.Name} | {(e.Goal.Kind == GoalKind.Time ? "time" : "first " + e.Goal.Place)} |" + string.Concat(all.Select(a => $" {a.l.Count(x => x.First[e.Number]) * 100 / n}, {(e.Goal.Kind == GoalKind.Time ? a.l.Average(x => x.TimeOverNeed[e.Number]).ToString("F3") : a.l.Average(x => x.Place[e.Number]).ToString("F1"))}, {a.l.Average(x => x.Tries[e.Number]):F1} |")));
            Console.WriteLine("\nScrap in hand after shopping, and parts wanted but out of reach, by event. Duels won by act.\n");
            foreach (var (s, l) in all) Console.WriteLine($"{s.Name}: " + string.Join(" ", Enumerable.Range(1, 16).Select(i => $"{l.Average(x => x.ScrapAt[i]):F0}/{l.Average(x => x.Wanted[i]):F1}")) + ". Income " + $"{l.Average(x => x.Income.Sum()):F0}" + ". Duels " + string.Join(", ", Enumerable.Range(1, 4).Select(i => $"act {i} {l.Sum(x => x.WonIn[i])} of {l.Sum(x => x.DuelsIn[i])}")));
            foreach (var (s, l) in all) Console.WriteLine($"\n{s.Name}: feuds/allies after each event " + string.Join(" ", Enumerable.Range(1, 16).Select(i => $"{l.Average(x => x.FeudsAt[i]):F1}/{l.Average(x => x.AlliesAt[i]):F1}")) + ". Scores " + string.Join(" ", l[0].Scores.Keys.Select(k => $"{k} {l.Average(x => x.Scores[k]):F1}")));
            return ok ? 0 : 1;
        }
    default: Console.WriteLine(Usage); return 1;
}
