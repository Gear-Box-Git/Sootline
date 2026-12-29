using System.Text;
using System.Text.Json;
using Sootline.Core;
namespace Sootline.Sim;

/// <summary>Boils a campaign down to one page of Markdown and one JSON file.</summary>
public static class Report
{
    static double Mean(IEnumerable<double> v) => v.DefaultIfEmpty(0).Average();
    static double Pct(List<double> sorted, double p) => sorted.Count == 0 ? 0 : sorted[Math.Clamp((int)(p * (sorted.Count - 1) + .5), 0, sorted.Count - 1)];

    public static string Markdown(RaceLog[] all, RunOptions o, double seconds)
    {
        var sb = new StringBuilder(); var bad = all.Where(r => r.Failure != null).ToArray(); var ok = all.Where(r => r.Failure == null).ToArray();
        sb.AppendLine($"# Campaign: {all.Length} races, {string.Join(", ", all.Select(r => r.Difficulty).Distinct())}, Seven plays {o.Seven}{(o.Grudges ? ", with grudges" : "")}{(o.Weapons ? "" : ", no weapons")}");
        sb.AppendLine($"\n{seconds:F1} s wall time. Failures: {bad.Length}. Pilots cost {Mean(all.Select(r => r.ThinkMicros)):F2} us per craft per tick and allocate {Mean(all.Select(r => (double)r.ThinkBytes / Math.Max(1, r.Ticks))):F1} bytes per tick. Most hunters on one craft: {all.Max(r => r.MaxHunters)}.");
        foreach (var g in bad.GroupBy(r => (r.Course, r.Class, r.Kind, r.Failure!.Split(" at ")[0])).Take(20)) sb.AppendLine($"- FAIL x{g.Count()} {g.Key.Course} {g.Key.Class} {g.Key.Kind} {g.First().Difficulty}: {g.First().Failure} (seed {g.First().Seed})");
        if (ok.Length == 0) return sb.ToString();

        if (all.Select(r => (r.Kind, r.Difficulty)).Distinct().Count() > 1)
        {
            sb.AppendLine("\n## Modes and difficulty\n\n| Mode | Difficulty | Races | Failures | Crossed the line % | Winner s | First to last s | Hits | Wrecks | Rescues | Longest at a standstill s | Seven's mean place |\n|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
            foreach (var g in all.GroupBy(r => (r.Kind, r.Difficulty)).OrderBy(g => g.Key))
            {
                var c = g.SelectMany(r => r.Craft).ToArray(); double A(Func<CraftLog, double> f) => (double)c.Sum(f) / g.Count(); var seven = c.Where(x => x.Pilot == "seven").ToArray(); var home = g.Where(r => r.Times.Length > 0).ToArray();
                sb.AppendLine($"| {g.Key.Kind} | {g.Key.Difficulty} | {g.Count()} | {g.Count(r => r.Failure != null)} | {100.0 * c.Count(x => x.Finished) / c.Length:F1} | {Mean(home.Select(r => (double)r.Times[0])):F1} | {Mean(home.Select(r => (double)(r.Times[^1] - r.Times[0]))):F1} | {A(x => x.Hits):F1} | {A(x => x.Wrecks):F2} | {A(x => x.Resets):F2} | {c.Max(x => x.LongStuck):F1} | {(g.Key.Kind == Kind.TimeTrial || seven.Length == 0 ? "-" : Mean(seven.Select(x => (double)x.Place)).ToString("F2"))} |");
            }
            var party = all.Where(r => r.Kind == Kind.Party).ToArray(); var duels = party.Where(r => r.DuelTime >= 0).ToArray();
            if (party.Length > 0) sb.AppendLine($"\nParty: {Mean(party.Select(r => (double)r.Marks)):F1} new debts and {Mean(party.Select(r => (double)r.Paybacks)):F1} paybacks a race. {duels.Length} of {party.Length} races led to a duel. Duels took {Mean(duels.Select(r => (double)r.DuelTime)):F1} s, longest {duels.Select(r => r.DuelTime).DefaultIfEmpty(0).Max():F1} s.");
            if (ok.Any(r => r.Kind == Kind.Race)) { ok = [.. ok.Where(r => r.Kind == Kind.Race)]; sb.AppendLine($"\nEverything below counts the {ok.Length} plain races only, all difficulties together."); }
        }
        ok = [.. ok.Where(r => r.Craft.Length == RaceRun.Pilots.Length)]; if (ok.Length == 0) return sb.ToString();

        sb.AppendLine("\n## Races\n\n| Course | Class | Races | Winner s | First to last s (p10-p90) | 1-2 s | Mean gap s | Lead changes | Overtakes | Hits | Slam hits | Wrecks | Resets | Wall hits | Stuck s |\n|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|");
        foreach (var g in ok.GroupBy(r => (r.Course, r.Class)))
        {
            var spread = g.Select(r => (double)(r.Times[^1] - r.Times[0])).Order().ToList();
            double S(Func<CraftLog, double> f) => Mean(g.Select(r => r.Craft.Sum(f)));
            sb.AppendLine($"| {g.Key.Course} | {g.Key.Class} | {g.Count()} | {Mean(g.Select(r => (double)r.Times[0])):F1} | {spread.Average():F1} ({Pct(spread, .1):F1}-{Pct(spread, .9):F1}) | {Mean(g.Select(r => (double)(r.Times[1] - r.Times[0]))):F2} | {spread.Average() / 7:F2} | {Mean(g.Select(r => (double)r.LeadChanges)):F1} | {Mean(g.Select(r => (double)r.Overtakes)):F0} | {S(c => c.Hits):F1} | {S(c => c.SlamHits):F1} | {S(c => c.Wrecks):F1} | {S(c => c.Resets):F2} | {S(c => c.WallHits):F1} | {S(c => c.Stuck):F1} |");
        }

        sb.AppendLine("\n## Wins by course (%)\n"); var courses = ok.Select(r => r.Course).Distinct().ToArray();
        sb.AppendLine($"| Pilot | All | {string.Join(" | ", courses)} | Podium | Mean place |\n|---|--:|{string.Concat(courses.Select(_ => "--:|"))}--:|--:|");
        foreach (var p in RaceRun.Pilots)
        {
            var mine = ok.Select(r => (r.Course, c: r.Craft.First(c => c.Pilot == p))).ToArray();
            string Win(string? k) { var m = mine.Where(x => k == null || x.Course == k).ToArray(); return $"{100.0 * m.Count(x => x.c.Place == 1) / m.Length:F0} ({m.Average(x => x.c.Place):F1})"; }
            sb.AppendLine($"| {p} | {Win(null)} | {string.Join(" | ", courses.Select(Win))} | {100.0 * mine.Count(x => x.c.Place <= 3) / mine.Length:F0} | {mine.Average(x => x.c.Place):F2} |");
        }

        sb.AppendLine("\n## Behaviour per race\n");
        var cols = new (string, Func<CraftLog, double>)[] { ("Shot pads", c => c.Pads), ("Fired", c => c.Fired), ("Hits", c => c.Hits), ("Taken", c => c.HitsTaken), ("by rocket", c => c.ByRocket), ("by slam", c => c.BySlam), ("by water wall", c => c.ByWater), ("by burst", c => c.ByCharge), ("On Seven", c => c.HitsOnSeven), ("On feuds", c => c.HitsOnFeuds), ("On allies", c => c.HitsOnAllies), ("Slams", c => c.Slams), ("Slam hits", c => c.SlamHits), ("Shields", c => c.Shields), ("Blocks", c => c.Blocks), ("Perfect", c => c.Perfects), ("Covers", c => c.Covers), ("Walls", c => c.WallHits), ("Bumps", c => c.Bumps), ("Wrecks", c => c.Wrecks), ("Resets", c => c.Resets), ("Branches", c => c.Branches), ("Air s", c => c.Air), ("Gates missed", c => c.GatesMissed), ("Water walls", c => c.WaterWalls), ("Strikes", c => c.Strikes), ("Passed", c => c.Passed), ("Grounded", c => c.Grounded), ("Burst", c => c.Burst), ("Charged finish", c => c.ChargedFinish ? 1 : 0), ("Led s", c => c.Lead) };
        sb.AppendLine($"| Pilot | {string.Join(" | ", cols.Select(c => c.Item1))} |\n|---|{string.Concat(cols.Select(_ => "--:|"))}");
        foreach (var p in RaceRun.Pilots) { var mine = ok.Select(r => r.Craft.First(c => c.Pilot == p)).ToArray(); sb.AppendLine($"| {p} | {string.Join(" | ", cols.Select(k => mine.Average(k.Item2).ToString("F2")))} |"); }
        return sb.ToString();
    }

    public static string Json(RaceLog[] all, RunOptions o) => JsonSerializer.Serialize(new { options = o, races = all }, new JsonSerializerOptions { IncludeFields = true, WriteIndented = false, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } });
}
