using Sootline.Core;
using Xunit;
using Xunit.Abstractions;
namespace Sootline.Core.Tests;

/// <summary>A whole season through the real race code, saved and reloaded between races, on the one course that is always present.</summary>
public class MetaCampaignRunTests(ITestOutputHelper log)
{
    /// <summary>Centre-line driving with a heavy trigger finger.</summary>
    sealed class Brawler : IPilot
    {
        readonly CruisePilot _drive = new();
        public CraftInput Think(RaceSim sim, Craft me) { var i = _drive.Think(sim, me); int beat = (int)(sim.Clock * 60) + me.Index * 37; i.Fire = beat % 90 == 0; i.Slam = beat % 420 == 0; i.Shield = beat % 300 < 25; return i; }
    }
    static RaceSim Run(RaceConfig cfg, RaceWatch w, Radio radio, List<Line> said)
    {
        var sim = new RaceSim(cfg); var p = new Brawler(); var inp = new CraftInput[cfg.Entrants.Length];
        while (!sim.Over) { foreach (var c in sim.Craft) inp[c.Index] = p.Think(sim, c); sim.Tick(inp); w.Consume(sim); if (radio.TryNext(sim, out var l)) said.Add(l); Assert.True(sim.Clock < 1000); }
        return sim;
    }
    [Fact] public void AFullSeasonRunsFromFirstLightToAnEnding()
    {
        var store = new SaveStore(new DiskFiles(Path.Combine(Path.GetTempPath(), "sootline-run-" + Guid.NewGuid().ToString("N")))); var road = CourseLibrary.Get("stacks1"); var pick = new LinePicker(1); store.SaveProfile(1, new()); int races = 0, duels = 0, lines = 0; Ending end = Ending.None;
        try
        {
            while (end == Ending.None && races < 60)
            {
                var c = new Campaign(store.LoadProfile(1).Value!); var said = new List<Line>();
                if (c.Data.Duel is { } d)
                {
                    duels++; var cfg = c.BuildDuel(road, c.NextSeed()); var w = c.Watch(cfg); var sim = Run(cfg, w, new(w.Grudges, cfg, pick), said); var r = c.CompleteDuel(sim.Results(), w); if (c.Data.Part != null) c.Decide((PartChoice)(duels % 3)); log.WriteLine($"   duel {d.Rival}: {r.Outcome}. {r.Text}");
                }
                else
                {
                    races++; var e = c.Event(c.Current); if (e.Mode != RaceMode.Elimination) e = e with { Laps = 1 }; // short nights keep the test quick
                    var cfg = c.Build(e, road, c.NextSeed()); var w = c.Watch(cfg); var sim = Run(cfg, w, new(w.Grudges, cfg, pick), said); var before = c.Data.Grudges.Rivals.ToDictionary(k => k.Key, k => k.Value.Score); var r = c.Complete(e, sim.Results(), w, cfg); end = r.Ending;
                    Assert.All(c.Data.Grudges.Rivals, k => Assert.True(Math.Abs(k.Value.Score - before[k.Key]) <= MetaRules.RaceSwing));
                    foreach (var p in c.Garage.Shop(c.Act).OrderBy(p => p.Price).ToList()) if (c.Garage.Scrap > p.Price && c.Garage.TryBuy(p.Id, c.Act)) { c.Garage.TryFit(p.Id); break; }
                    log.WriteLine($"{e.Number,2} {e.Name}: place {r.Place} of {r.Target} met {r.Met} vouched {r.Vouched}, scrap {c.Garage.Scrap}, marks {r.Grudges.Count(g => g.Delta != 0)}, lines {said.Count}, {string.Join(" ", c.Data.Grudges.Rows().Select(g => g.Rival + Speech.Signed(g.Score)))}");
                }
                lines += said.Count; for (int i = 1; i < said.Count; i++) Assert.NotEqual(said[i - 1].Text, said[i].Text); Assert.True(store.SaveProfile(1, c.Data).Ok);
            }
            Assert.NotEqual(Ending.None, end); Assert.True(lines > races); Assert.True(duels > 0); log.WriteLine($"{races} races, {duels} duels, {lines} lines, ending {end}");
        }
        finally { foreach (var f in Directory.GetDirectories(Path.GetTempPath(), "sootline-run-*")) Directory.Delete(f, true); }
    }
}
