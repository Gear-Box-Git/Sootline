using System.Diagnostics;
using Sootline.Core;
// sootsim race <course> [class] : one race with a text report
var id = args.Length > 1 ? args[1] : "stacks1"; var cls = args.Length > 2 ? Enum.Parse<SpeedClass>(args[2], true) : SpeedClass.Rated;
var course = CourseLibrary.Get(id);
var sim = new RaceSim(new RaceConfig { Course = course, Class = cls, Entrants = [.. Enumerable.Range(0, 8).Select(i => new Entrant { PilotId = "p" + i })] });
var p = new CruisePilot(); var inp = new CraftInput[8]; var sw = Stopwatch.StartNew(); int ticks = 0;
var counts = new Dictionary<Ev, int>(); float maxH = 0; double sumV = 0;
while (!sim.Over && ticks < 60 * 900)
{
    foreach (var c in sim.Craft) inp[c.Index] = p.Think(sim, c);
    sim.Tick(inp); ticks++;
    foreach (var e in sim.Events) counts[e.Kind] = counts.GetValueOrDefault(e.Kind) + 1;
    maxH = MathF.Max(maxH, sim.Craft[0].Height < 90 ? sim.Craft[0].Height : 0); sumV += sim.Craft[0].Speed;
}
Console.WriteLine($"{course.Name}: lap {course.LapLength:F0} m, minR {1 / course.Main.Samples.Max(s => MathF.Abs(s.Curvature)):F0} m, {ticks} ticks in {sw.ElapsedMilliseconds} ms, mean v {sumV / ticks:F1}, maxH {maxH:F1}");
foreach (var r in sim.Results()) Console.WriteLine($"{r.Place} {r.PilotId} {r.Time:F2} best {r.BestLap:F2} pts {r.Points} hits {r.HitsLanded} wrecks {r.Wrecks}");
Console.WriteLine(string.Join(", ", counts.Select(k => $"{k.Key}={k.Value}")));
