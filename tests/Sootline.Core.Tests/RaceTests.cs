using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class RaceTests
{
    internal static RaceSim Make(ulong seed = 1, string course = "stacks1", int n = 8, SpeedClass cls = SpeedClass.Rated) => new(new RaceConfig
    { Course = CourseLibrary.Get(course), Class = cls, Seed = seed, Entrants = [.. Enumerable.Range(0, n).Select(i => new Entrant { PilotId = "p" + i })] });
    internal static void Run(RaceSim sim, int maxTicks = 60 * 900)
    {
        var p = new CruisePilot(); var inp = new CraftInput[sim.Craft.Length];
        for (int t = 0; t < maxTicks && !sim.Over; t++) { foreach (var c in sim.Craft) inp[c.Index] = p.Think(sim, c); sim.Tick(inp); }
    }

    [Fact] public void EveryoneFinishesInAboutThreeMinutes()
    {
        var s = Make(); Run(s); var r = s.Results();
        Assert.True(s.Over); Assert.All(r, x => Assert.True(x.Finished)); Assert.InRange(r[0].Time, 150, 215);
        Assert.Equal(58, r.Sum(x => x.Points));
    }
    [Fact] public void SameInputsGiveTheSameRace()
    {
        var a = Make(5); var b = Make(5); Run(a, 4000); Run(b, 4000);
        for (int i = 0; i < 8; i++) { Assert.Equal(a.Craft[i].Pos, b.Craft[i].Pos); Assert.Equal(a.Craft[i].Progress, b.Craft[i].Progress); }
    }
}
