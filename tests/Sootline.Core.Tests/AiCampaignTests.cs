using Sootline.Core;
using Xunit;
using static Sootline.Core.Tests.AiTests;
namespace Sootline.Core.Tests;

// Questions that take many races to answer, one class each so they run side by side.
public class AiFinishTests
{
    [Fact] public void EveryoneFinishesEveryCourse()
    {
        var ids = CourseLibrary.Ids.Concat(TestCourses.Ids).ToArray();
        var fails = Many(ids.Length * 2, k =>
        {
            var id = ids[k / 2]; var cls = k % 2 == 0 ? SpeedClass.Rated : SpeedClass.Unlicensed; var (sim, f) = Setup(id, 3, cls: cls); Run(sim, f, null, 900);
            var bad = sim.Craft.Where(c => !c.Finished).Select(c => c.PilotId).ToArray(); return bad.Length == 0 ? "" : $"{id} {cls}: {string.Join(",", bad)}";
        });
        Assert.All(fails, f => Assert.Equal("", f));
    }
}

public class AiGrudgeTests
{
    /// <summary>Shots, slams and wall slams that landed on or were aimed at Seven. Charges go to whoever is near when they must go, and would drown the difference.</summary>
    static (int shots, int slams) Attacks(string course, int races, float grudge)
    {
        var n = Many(races, k =>
        {
            var (sim, f) = Setup(course, (ulong)k + 70, turn: k); int seven = Slot(sim, "seven"), shots = 0, slams = 0; foreach (var p in f) if (p.Profile.Id != "seven") p.Mind.Grudge[seven] = grudge;
            Run(sim, f, () => { foreach (var e in sim.Events) if (e.B == seven && e.A != seven) { if (e.Kind == Ev.Fired) shots++; if (e.Kind == Ev.SlamHit) slams++; } });
            return (shots, slams);
        });
        return (n.Sum(x => x.shots), n.Sum(x => x.slams));
    }
    [Fact] public void AlliesHoldFireAndFeudsDoNot()
    {
        var (fs, fl) = Attacks("stacks1", 24, -3); var (ss, sl) = Attacks("stacks1", 24, 0); var (es, el) = Attacks("stacks1", 24, 5);
        Assert.True((fs + fl) * 8 < ss + sl, $"allies {fs}+{fl}, strangers {ss}+{sl}"); Assert.True(es + el > ss + sl, $"feud {es}+{el}, strangers {ss}+{sl}");
    }
    [Fact] public void AlliesDoNotSlamSevenInAStorm()
    {
        var (fs, fl) = Attacks("t-works", 32, -3); var (ss, sl) = Attacks("t-works", 32, 0);
        Assert.True(sl > 10, $"strangers slammed only {sl} times"); Assert.True(fl * 8 <= sl, $"allies slammed {fl} times, strangers {sl}"); Assert.True((fs + fl) * 4 < ss + sl, $"allies {fs}+{fl}, strangers {ss}+{sl}");
    }
}

public class AiLevelTests
{
    [Fact] public void DifficultyDecidesWhereAnAverageSevenFinishes()
    {
        // sootsim batch gives the exact numbers over hundreds of races. This only catches a level that has slipped.
        double Mean(Difficulty d) => Many(32, k => { var (sim, f) = Setup(k % 2 == 0 ? "stacks1" : "works1", (ulong)k + 100, d, turn: k); Run(sim, f); return sim.Craft[Slot(sim, "seven")].Place; }).Average();
        double easy = Mean(Difficulty.Easy), normal = Mean(Difficulty.Normal), hard = Mean(Difficulty.Hard);
        Assert.InRange(easy, 1, 3.4); Assert.InRange(normal, 3, 5.6); Assert.InRange(hard, 4.6, 7);
        Assert.True(easy < normal && normal < hard, $"{easy} {normal} {hard}");
    }
    [Fact] public void SeasonSkillRisesWithTheStoryAndTheDifficulty()
    {
        foreach (var d in Enum.GetValues<Difficulty>()) for (float s = 0; s < 1; s += .1f) Assert.True(RivalProfile.Level(s + .1f, d) > RivalProfile.Level(s, d));
        Assert.True(RivalProfile.Level(.5f, Difficulty.Easy) < RivalProfile.Level(.5f, Difficulty.Normal) && RivalProfile.Level(.5f, Difficulty.Normal) < RivalProfile.Level(.5f, Difficulty.Hard));
        var (sim, _) = Setup("stacks1", 1); int seven = Slot(sim, "seven"), vex = Slot(sim, "vex"); var f = Rivals.Field(sim, .5f, Difficulty.Normal, i => i == vex ? 4 : i == seven ? 9 : 0);
        Assert.Equal(4, f[vex].Mind.Grudge[seven]); Assert.All(f[seven].Mind.Grudge, g => Assert.Equal(0, g)); Assert.All(f, p => Assert.Equal(RivalProfile.Level(.5f, Difficulty.Normal), p.Mind.Level));
    }
}

public class SeasonStyleTests
{
    /// <summary>Whole seasons on real courses. sootsim season gives the shares; this checks that temper, not luck, picks the ending.</summary>
    [Fact] public void HowYouRaceDecidesHowItEnds()
    {
        string[] styles = ["rough", "clean"]; var logs = Many(2, k => SeasonRunner.Play(SeasonRunner.Style(styles[k % 2]), Difficulty.Normal, (ulong)k + 1));
        Assert.All(logs, l => Assert.True(l.Finished)); Assert.All(logs, l => Assert.InRange(l.Races, 16, 45));
        var rough = logs.Where(l => l.Style == "rough").ToArray(); var clean = logs.Where(l => l.Style == "clean").ToArray();
        Assert.All(rough, l => Assert.Equal(Ending.Feuds, l.Ending)); Assert.All(clean, l => Assert.NotEqual(Ending.Feuds, l.Ending)); Assert.All(rough, l => Assert.InRange(l.Duels, 3, 9)); Assert.True(clean.Average(l => l.Duels) < 3);
    }
}

public class CombatEventTests
{
    static RaceSim Pair(string course = "stacks1") => new(new RaceConfig { Course = CourseLibrary.Get(course), Seed = 3, Entrants = [new Entrant { PilotId = "a" }, new Entrant { PilotId = "b" }] });

    [Fact] public void EveryRocketWarnsWhoeverItHitsOnceAndInTime()
    {
        var bad = Many(6, k =>
        {
            var (sim, f) = Setup(k % 2 == 0 ? "stacks1" : "stacks3", (ulong)k + 300, turn: k); var warned = new HashSet<(int, int)>(); int wrong = 0, seen = 0;
            Run(sim, f, () =>
            {
                foreach (var e in sim.Events)
                {
                    if (e.Kind == Ev.Fired) warned.RemoveWhere(w => w.Item1 == e.C);
                    if (e.Kind == Ev.Warning) { seen++; if (!warned.Add((e.C, e.B)) || e.A < 0 || e.B < 0 || e.A == e.B || (PadKind)(int)e.Value is not (PadKind.Slug or PadKind.Hound)) wrong++; }
                    // A rocket sent back at its owner needs no second warning; any other hit must have had one.
                    if (e.Kind == Ev.RocketHit && e.Value < .5f && !warned.Contains((e.C, e.B))) wrong++;
                }
            });
            return seen > 5 ? wrong : 99;
        });
        Assert.All(bad, b => Assert.Equal(0, b));
    }

    [Theory] [InlineData(true)] [InlineData(false)]
    public void AShoveIntoAWallHurtsMoreAndSaysSo(bool wall)
    {
        var sim = Pair(); var idle = new CraftInput[2]; while (!sim.Started) sim.Tick(idle);
        for (int i = 0; i < 90; i++) sim.Tick([new CraftInput { Accel = .6f }, new CraftInput { Accel = .6f }]);
        // Side by side, the victim on the right: two metres off the barrier, or in the middle of the road.
        Craft a = sim.Craft[0], b = sim.Craft[1]; var at = sim.Course.Main.At(a.S); float lat = wall ? at.Half - Tuning.CraftRadius - 2 : 4;
        void Put(Craft c, float l) { c.Pos = at.Pos + at.Right * l + at.Up * Tuning.HoverHeight; c.Vel = at.Fwd * 40; }
        Put(a, lat - 6); Put(b, lat); sim.Tick([new CraftInput(), new CraftInput()]); float hull = b.Hull; RaceEvent? hit = null;
        for (int i = 0; i < 50; i++) { sim.Tick([new CraftInput { Slam = i == 0 }, new CraftInput()]); foreach (var e in sim.Events) if (e.Kind == Ev.WallSlam) { Assert.Null(hit); hit = e; } }
        if (!wall) { Assert.Null(hit); Assert.InRange(hull - b.Hull, 5, Tuning.SlamDamage + .1f); return; }
        Assert.Equal((0, 1), (hit!.Value.A, hit.Value.B)); Assert.True(hit.Value.Value > 0); Assert.True(hull - b.Hull > Tuning.SlamDamage + 1);
    }
}
