using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class CourseTests
{
    static readonly string[] Loops = ["stacks1", "stacks2", "stacks3", "works1", "works2", "works3", "sump1", "sump2", "sump3"], All = [.. Loops, "haul"];
    public static TheoryData<string> Ids => [.. All];
    public static TheoryData<string> LoopIds => [.. Loops];
    public static TheoryData<string, SpeedClass> ByClass { get { var t = new TheoryData<string, SpeedClass>(); foreach (var i in All) foreach (var c in Enum.GetValues<SpeedClass>()) t.Add(i, c); return t; } }
    public static TheoryData<string, int> Branches { get { var t = new TheoryData<string, int>(); foreach (var i in All) for (int b = 1; b < CourseLibrary.Get(i).Routes.Length; b++) t.Add(i, b); return t; } }

    [Theory, MemberData(nameof(Ids))] public void ObeysTheCourseRules(string id) => Assert.Empty(CourseCheck.Geometry(CourseLibrary.Get(id)));

    [Theory, MemberData(nameof(Ids))] public void IsDressedAndOffersAChoice(string id)
    {
        var c = CourseLibrary.Get(id);
        Assert.True(c.Routes.Length >= 3); Assert.Contains(c.Routes, r => !r.IsMain && r.MinClass == SpeedClass.Rated); Assert.Contains(c.Routes, r => r.MinClass > SpeedClass.Rated);
        Assert.True(c.Landmarks.Count(l => l.Name != "") >= 4); Assert.True(c.Pads.Count(p => p.Kind == PadKind.Turbo) >= 3); Assert.True(c.Blurb.Length > 20);
        Assert.Equal(c.Place is Place.Works or Place.Haul, c.HasStorm); Assert.Equal(c.Place is Place.Sump or Place.Haul, c.Water != null);
        if (c.Water != null) Assert.True(c.Gates.Length >= 10);
    }

    [Theory, MemberData(nameof(LoopIds))] public void LapTakesAboutAMinuteAtRated(string id) => Assert.InRange(CourseCheck.Drive(CourseLibrary.Get(id), SpeedClass.Rated).BestLap, 54.5f, 65);
    [Fact] public void TheHaulTakesSixMinutesAtUnsafe() => Assert.InRange(CourseCheck.Drive(CourseLibrary.Get("haul"), SpeedClass.Unsafe).WinTime, 345, 375);

    [Theory, MemberData(nameof(ByClass))] public void EightCraftFinishWithoutARescue(string id, SpeedClass cls)
    {
        // Second seed runs with weapons and storm live.
        foreach (bool live in new[] { false, true })
        {
            var d = CourseCheck.Drive(CourseLibrary.Get(id), cls, live ? 7ul : 1ul, live);
            Assert.True(d.AllFinished); Assert.Equal(0, d.Resets);
        }
    }

    [Theory, MemberData(nameof(Branches))] public void BranchCanBeDrivenAnyWay(string id, int branch)
    {
        var c = CourseLibrary.Get(id);
        for (var cls = c.Routes[branch].MinClass; cls <= SpeedClass.Unlicensed; cls++)
        {
            foreach (var (approach, lane) in new[] { (-7f, 0f), (0f, 0f), (7f, 0f), (0f, -1f), (0f, 1f) })
            {
                var t = CourseCheck.DriveBranch(c, branch, true, cls, approach, lane);
                Assert.True(t.Entered && t.Returned, $"{cls} approach {approach} lane {lane}: entered {t.Entered}, returned {t.Returned}"); Assert.Equal(0, t.Resets);
            }
            var back = CourseCheck.DriveBranch(c, branch, true, cls, turnBack: true);
            Assert.True(back.Returned); Assert.Equal(0, back.Resets);
        }
    }

    [Theory, MemberData(nameof(Branches))] public void BranchIsWorthItButNotEverything(string id, int branch)
    {
        var c = CourseLibrary.Get(id); var cls = c.Routes[branch].MinClass;
        float gain = CourseCheck.DriveBranch(c, branch, false, cls).Time - CourseCheck.DriveBranch(c, branch, true, cls).Time;
        // A gentle short cut may be worth a tenth if it also carries a pick-up.
        Assert.InRange(gain, c.Pads.Any(p => p.Route == branch) ? .1f : .15f, id == "haul" ? 2.1f : 1.6f);
    }

    [Theory, MemberData(nameof(Branches))] public void ChangingRouteNeverJumpsTheRaceOrder(string id, int branch)
    {
        var c = CourseLibrary.Get(id); var r = c.Routes[branch]; float last = r.MainStart;
        for (float s = 0; s <= r.Length; s += 2)
        {
            float m = r.ToMain(s); Assert.InRange(m - last, 0, 5); last = m; Assert.Equal(s, r.FromMain(m), .1f);
            if (s > r.JoinIn && s < r.JoinOut) continue;
            var f = r.At(s); Assert.InRange(MathF.Abs(MathX.LoopDelta(c.Main.Project(f.Pos, MathX.Wrap(m, c.LapLength)), m, c.LapLength)), 0, 14);
        }
    }

    [Fact] public void ACraftOffItsClassCannotUseAFasterRoute()
    {
        var c = CourseLibrary.Get("stacks1"); int b = Array.FindIndex(c.Routes, r => r.MinClass == SpeedClass.Unsafe);
        Assert.False(CourseCheck.DriveBranch(c, b, true, SpeedClass.Rated).Entered);
    }

    [Fact] public void TheCheckSeesACourseThatRunsIntoItself()
    {
        var c = new CourseBuilder("x", "x", Place.Stacks, "x").Via(.5f, 0).Corner(0, -600, 100, 0).Corner(600, -600, 100, 0).Corner(600, 0, 100, 0).Corner(-400, 0, 100, 0).Corner(-400, 500, 100, 0).Corner(0, 500, 100, 0).Build();
        Assert.Contains(CourseCheck.Geometry(c), s => s.Contains("needs"));
    }

    [Fact] public void LevelGatesAreAChoice()
    {
        var c = new CourseBuilder("g", "g", Place.Sump, "g").WithWater(new WaterSpec()).Via(.5f, 0, 50).Corner(-400, -500, 200, 0, 50).Corner(400, -500, 200, 0, 50).Corner(400, 500, 200, 0, 50).Corner(-400, 500, 200, 0, 50)
            .Gate(150, 0, 15).Gate(150, 34, 8).Gate(300, 34, 8).Build();
        var sim = RaceTestsSim(c); var p = new CruisePilot(); var inp = new CraftInput[1]; int passed = 0, missed = 0;
        while (sim.Craft[0].Progress < 400) { inp[0] = p.Think(sim, sim.Craft[0]); sim.Tick(inp); passed += sim.Events.Count(e => e.Kind == Ev.GatePassed); missed += sim.Events.Count(e => e.Kind == Ev.GateMissed); }
        Assert.Equal((1, 1), (passed, missed));
    }
    static RaceSim RaceTestsSim(Course c) => new(new RaceConfig { Course = c, Weapons = false, Entrants = [new Entrant { PilotId = "p" }] });

    [Fact] public void TheHaulRunsThroughAllThreePlacesAndStops()
    {
        var c = CourseLibrary.Get("haul"); var seen = new List<(Place, SurfaceKind)>();
        foreach (var s in c.Main.Samples) if (seen.Count == 0 || seen[^1] != (s.Zone, s.Kind)) seen.Add((s.Zone, s.Kind));
        Assert.Equal([(Place.Stacks, SurfaceKind.Road), (Place.Works, SurfaceKind.Road), (Place.Sump, SurfaceKind.Road), (Place.Sump, SurfaceKind.Water)], seen);
        int strikes = 0; float far = 0, drop = 0;
        CourseCheck.Drive(c, SpeedClass.Unsafe, 3, true, sim =>
        {
            foreach (var e in sim.Events) if (e.Kind == Ev.Strike) { strikes++; Assert.Equal(Place.Works, c.Main.At(c.Main.ProjectGlobal(e.Pos)).Zone); }
            foreach (var x in sim.Craft) { far = MathF.Max(far, x.S); if (x.S is > 28700 and < 29100) drop = MathF.Max(drop, MathF.Abs(x.Vel.Y)); }
        });
        Assert.True(strikes >= 5); Assert.True(far < c.LapLength, $"ran {far} of {c.LapLength}"); Assert.InRange(drop, 1, 25);
        // The stage for the last encounter: open water, no obstacles or gates, for at least 2 km before the finish.
        float finish = c.LapLength - c.Runoff;
        Assert.DoesNotContain(c.Gates, g => g.S > finish - 2800 && g.S < finish - 500);
        Assert.DoesNotContain(c.Obstacles, o => c.Main.ProjectGlobal(o.Pos) > finish - 2800);
        Assert.Contains(c.Landmarks, l => l.Name == "The Last Light" && l.S > finish - 2800);
    }
}
