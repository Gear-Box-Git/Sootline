using System.Numerics;
using Xunit;
namespace Sootline.Core.Tests;

public class LessonTests
{
    static Lesson Of(Skill s) => SeasonPlan.Events.SelectMany(e => e.Lessons).First(l => l.Skill == s);
    static RaceEvent E(Ev k, int a, int b = -1, float v = 0) => new(k, a, b, v, Vector3.Zero);
    [Fact] public void TheShieldIsLearntByStoppingARocket()
    {
        var l = Of(Skill.Shield); Assert.False(l.Shows(E(Ev.ShieldUp, 0), 0)); Assert.True(l.Shows(E(Ev.RocketBlocked, 0, 1), 0)); Assert.True(l.Shows(E(Ev.RocketReflected, 0, 1), 0)); Assert.False(l.Shows(E(Ev.RocketBlocked, 1, 0), 0));
        // A slam or a wall of water met with the shield is something else.
        Assert.False(l.Shows(E(Ev.RocketBlocked, 0, 1, 1), 0)); Assert.False(l.Shows(E(Ev.RocketBlocked, 0, 1, 2), 0));
        l = Of(Skill.Cover); Assert.False(l.Shows(E(Ev.ShieldUp, 0), 0)); Assert.True(l.Shows(E(Ev.RocketCovered, 0, 1), 0)); Assert.True(Of(Skill.Strike).Shows(E(Ev.Strike, -1, 0), 0)); Assert.True(Of(Skill.Elimination).Shows(E(Ev.Eliminated, 5), 0));
    }
    static RaceSim Drill(int craft) { var s = new RaceSim(new RaceConfig { Course = TestCourses.Get("stacks1"), Laps = 9, Countdown = 0, Drill = craft, Entrants = [.. Enumerable.Range(0, 3).Select(i => new Entrant { PilotId = "p" + i })] }); s.Tick(new CraftInput[3]); return s; }
    [Fact] public void ARocketComesForWhoeverIsLearningTheShield()
    {
        var sim = Drill(0); sim.Put(0, 500); sim.Put(1, 400); sim.Put(2, 700); Assert.DoesNotContain(sim.Go(20), x => x.e.Kind == Ev.Fired); // lap 1 is quiet
        sim = Drill(0); sim.Put(0, 500, lap: 2); sim.Put(1, 400, lap: 2); sim.Put(2, 700, lap: 2); var l = sim.Go(100); var shots = l.Where(x => x.e.Kind == Ev.Fired).ToList(); Assert.InRange(shots.Count, 1, Tuning.DrillShots); Assert.All(shots, x => Assert.Equal((1, 0), (x.e.A, x.e.B)));
        foreach (var s in shots) { float hit = l.First(x => x.t > s.t && x.e.Kind is Ev.RocketHit or Ev.RocketExpired).t; Assert.True(hit - s.t > 1.2f, $"only {hit - s.t} s to see it coming: " + string.Join(", ", l.Where(x => x.t >= s.t && x.t < s.t + 5).Select(x => $"{x.t:0.0} {x.e.Kind} {x.e.A} {x.e.B} {x.e.Value}"))); }
        // Two rockets answered are enough.
        sim = Drill(0); sim.Put(0, 500, lap: 2); sim.Put(1, 400, lap: 2); sim.Put(2, 700, lap: 2); bool hunted = false; l = sim.Go(140, (i, x) => { hunted = false; foreach (var r in sim.Rockets) hunted |= r.Impact[0] < 1; return i == 0 ? x with { Shield = hunted } : x; });
        Assert.Equal(2, l.Count(x => x.e is { A: 0, Kind: Ev.RocketBlocked or Ev.RocketReflected })); Assert.Equal(2, l.Count(x => x.e.Kind == Ev.Fired));
        Assert.DoesNotContain(Drill(-1).Go(100), x => x.e.Kind == Ev.Fired);
    }
    [Fact] public void OnlyTheNightThatTeachesTheShieldAsksForOne()
    {
        var c = new Campaign(new ProfileSave()); int At(int n) { var e = c.Event(n); return c.Build(e, CourseLibrary.Get(e.CourseId), 1).Drill; }
        Assert.Equal(MetaRules.GridSlotSeven, At(4)); Assert.Equal(-1, At(3)); c.Learn(Skill.Shield); Assert.NotEqual(-1, At(4)); c.Learn(Skill.Reflect); Assert.Equal(-1, At(4));
    }
}
