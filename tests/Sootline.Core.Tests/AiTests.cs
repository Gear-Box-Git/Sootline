using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class AiTests
{
    static readonly string[] Everyone = [.. Pilots.All.Select(p => p.Id)];

    internal static (RaceSim sim, RivalPilot[] field) Setup(string course, ulong seed, Difficulty d = Difficulty.Normal, Action<RivalMind[]>? mood = null, SpeedClass cls = SpeedClass.Rated, int turn = 0)
    {
        // Rotate the grid so no result depends on who starts where.
        var ids = Enumerable.Range(0, 8).Select(i => Everyone[(i * 3 + turn) % 8]).ToArray();
        var sim = new RaceSim(new RaceConfig { Course = TestCourses.Get(course), Class = cls, Seed = seed, Entrants = [.. ids.Select(p => new Entrant { PilotId = p })] });
        var minds = Enumerable.Range(0, 8).Select(_ => new RivalMind(8, d)).ToArray(); mood?.Invoke(minds);
        return (sim, Rivals.Field(sim, d, i => minds[i]));
    }
    internal static void Run(RaceSim sim, RivalPilot[] field, Action? each = null, float until = 420)
    {
        var inp = new CraftInput[field.Length];
        while (!sim.Over && sim.Clock < until) { for (int i = 0; i < field.Length; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp); each?.Invoke(); }
    }
    internal static int Slot(RaceSim sim, string id) => Array.FindIndex(sim.Craft, c => c.PilotId == id);
    /// <summary>Independent races on all cores. Each race is itself single-threaded and repeatable.</summary>
    internal static T[] Many<T>(int n, Func<int, T> race) { var r = new T[n]; Parallel.For(0, n, i => r[i] = race(i)); return r; }

    [Fact] public void TheSameSeedGivesTheSameRace()
    {
        foreach (var course in new[] { "stacks1", "t-works", "t-sump" })
        {
            var (a, pa) = Setup(course, 9); var (b, pb) = Setup(course, 9); Run(a, pa, null, 70); Run(b, pb, null, 70);
            for (int i = 0; i < 8; i++) { Assert.Equal(a.Craft[i].Pos, b.Craft[i].Pos); Assert.Equal(a.Craft[i].Progress, b.Craft[i].Progress); Assert.Equal(a.Craft[i].HitsTaken, b.Craft[i].HitsTaken); }
        }
        var (c, pc) = Setup("stacks1", 10); var (d, pd) = Setup("stacks1", 9); Run(c, pc, null, 70); Run(d, pd, null, 70);
        Assert.NotEqual(c.Craft[0].Progress, d.Craft[0].Progress);
    }

    [Fact] public void NoMoreThanTwoRivalsEverHuntOneCraft()
    {
        var worst = Many(10, k =>
        {
            // Everyone hates Seven, which is the worst case for the rule.
            var (sim, f) = Setup(k % 2 == 0 ? "stacks1" : "t-works", (ulong)k + 1, Difficulty.Hard, turn: k); int seven = Slot(sim, "seven"), most = 0; foreach (var p in f) if (p.Profile.Id != "seven") p.Mind.Grudge[seven] = 5;
            Run(sim, f, () =>
            {
                for (int v = 0; v < 8; v++)
                {
                    int owners = 0; for (int o = 0; o < 8; o++) foreach (var r in sim.Rockets) if (r.Owner == o && r.Aim == v && !r.Reflected) { owners++; break; }
                    most = Math.Max(most, Math.Max(owners, f[0].Board.Hunters(v)));
                }
            });
            return most;
        });
        Assert.All(worst, w => Assert.InRange(w, 1, HuntBoard.MaxHunters));
    }

    [Fact] public void AShotThatFindsSomeoneElseCountsAtOnce()
    {
        // Seven rivals: 1 and 2 hunt craft 5, and 3 means craft 4 but its slug finds 5.
        var (sim, f) = Setup("stacks1", 3); var b = f[0].Board; for (int i = 0; i < 300; i++) sim.Tick(new CraftInput[8]); b.Refresh(); foreach (int i in Enumerable.Range(0, 8)) b.Drop(i);
        Assert.True(b.Hunt(1, 5, 9) && b.Hunt(2, 5, 9) && b.Hunt(3, 4, 9)); Assert.False(b.Hunt(6, 5, 9)); sim.Rockets.Clear(); Rocket Shot(int by) => new(8) { Owner = by, Aim = 5, Target = 5, Pos = sim.Craft[by].Pos + new System.Numerics.Vector3(0, 400, 0), Vel = System.Numerics.Vector3.UnitY };
        sim.Rockets.Add(Shot(2)); sim.Rockets.Add(Shot(3)); sim.Tick(new CraftInput[8]); b.Refresh(); Assert.Equal((-1, 5, 5), (b.Quarry(1), b.Quarry(2), b.Quarry(3))); Assert.Equal(2, b.Hunters(5));
    }
    /// <summary>Two long races on the open sea where a slug once made a third hunter.</summary>
    [Theory] [InlineData(SpeedClass.Unsafe, 117, Difficulty.Hard)] [InlineData(SpeedClass.Unlicensed, 120, Difficulty.Easy)] [InlineData(SpeedClass.Rated, 5, Difficulty.Normal)]
    public void NorOnTheLongHaul(SpeedClass cls, int seed, Difficulty d)
    {
        var most = Many(3, k => { var (sim, f) = Setup("haul", (ulong)(seed + k), d, cls: cls, turn: k); int m = 0; Run(sim, f, () => { for (int v = 0; v < 8; v++) m = Math.Max(m, f[0].Board.Hunters(v)); }); return m; }); Assert.All(most, m => Assert.InRange(m, 0, HuntBoard.MaxHunters));
    }

    [Fact] public void AVictimGetsABreather()
    {
        var early = Many(8, k =>
        {
            var (sim, f) = Setup("stacks1", (ulong)k + 40, turn: k); var last = new float[8]; Array.Fill(last, -99); int soon = 0;
            Run(sim, f, () =>
            {
                foreach (var e in sim.Events)
                {
                    if (e.Kind == Ev.Fired && e.B >= 0 && sim.Clock - last[e.B] < 3f) soon++;
                    if (e.Kind is Ev.RocketHit or Ev.SlamHit) last[e.B] = sim.Clock;
                }
            });
            return soon;
        });
        Assert.Equal(0, early.Sum());
    }

    [Fact] public void PersonalitiesShowInWhatTheyDo()
    {
        var kinds = new[] { Ev.SlamHit, Ev.RocketReflected, Ev.ShieldUp, Ev.ChargePassed, Ev.ChargeGrounded };
        // Sixteen races gave only two throws each, so chance decided. Forty-eight are enough.
        var totals = Many(48, k =>
        {
            var (sim, f) = Setup(k % 2 == 0 ? "stacks1" : "t-works", (ulong)k + 200, turn: k); var n = new int[kinds.Length, 8];
            Run(sim, f, () => { foreach (var e in sim.Events) { int q = Array.IndexOf(kinds, e.Kind); if (q >= 0 && e.A >= 0) n[q, Array.IndexOf(Everyone, sim.Craft[e.A].PilotId)]++; } });
            return n;
        });
        int T(Ev e, string id) => totals.Sum(t => t[Array.IndexOf(kinds, e), Array.IndexOf(Everyone, id)]);
        string Top(Ev e) => Everyone.MaxBy(id => T(e, id))!;
        Assert.Equal("latch", Top(Ev.SlamHit)); Assert.Equal("doc", Top(Ev.ShieldUp));
        Assert.True(T(Ev.RocketReflected, "silas") > T(Ev.RocketReflected, "hob")); Assert.True(T(Ev.SlamHit, "doc") * 4 < T(Ev.SlamHit, "latch"));
        Assert.Equal(0, T(Ev.ChargePassed, "hob")); Assert.True(T(Ev.ChargeGrounded, "hob") > T(Ev.ChargeGrounded, "quill"));
    }

    [Fact] public void ExpertsAreAtHome()
    {
        // Results at home are a matter for campaigns (sootsim batch). Here: nobody drives those places better on paper.
        foreach (var d in Enum.GetValues<Difficulty>())
        {
            void Best(string who, Place place, Func<PilotSkill, float> f) => Assert.Equal(Everyone.Where(id => id != "seven").Max(id => f(RivalProfile.Get(id).SkillAt(d, place))), f(RivalProfile.Get(who).SkillAt(d, place)));
            Best("quill", Place.Works, s => s.Drive); Best("quill", Place.Works, s => s.Storm); Best("nan", Place.Sump, s => s.Drive); Best("nan", Place.Sump, s => s.Water);
        }
    }

    [Fact] public void ThinkingMakesNoGarbage()
    {
        var (sim, f) = Setup("t-works", 5); var inp = new CraftInput[8]; long bytes = 0; string seen = "";
        for (int t = 0; t < 60 * 60; t++)
        {
            long a = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 8; i++) inp[i] = f[i].Think(sim, sim.Craft[i]);
            a = GC.GetAllocatedBytesForCurrentThread() - a; if (t > 600 && a != 0) { bytes += a; seen += $"tick {t}: {a}, "; }
            sim.Tick(inp);
        }
        Assert.True(bytes == 0, $"{bytes} bytes. {seen}");
    }

    [Fact] public void RivalsJumpGapsUseBranchesAndThreadGates()
    {
        var (gaps, g) = Setup("t-gaps", 6); int resets = 0; var used = new HashSet<int>();
        Run(gaps, g, () => { foreach (var e in gaps.Events) if (e.Kind == Ev.Reset) resets++; foreach (var c in gaps.Craft) used.Add(c.RouteId); });
        Assert.InRange(resets, 0, 3); Assert.Contains(1, used);
        var (sump, s) = Setup("t-sump", 6); Run(sump, s);
        // Five gates, three laps, eight craft: 120 chances.
        Assert.InRange(sump.Craft.Sum(c => c.GatesMissed), 0, 24);
    }

    [Fact] public void NobodySpeedsUpForBeingBehind()
    {
        // The same rival, alone at the front and then far behind a faster craft. No weapons, so only the place differs.
        float Run(float other)
        {
            var sim = new RaceSim(new RaceConfig { Course = CourseLibrary.Get("stacks1"), Weapons = false, Laps = 2, Seed = 4, Entrants = [new() { PilotId = "seven", Stats = new() { Speed = other } }, new() { PilotId = "vex" }] });
            var p = Rivals.Field(sim, Difficulty.Hard); var cruise = new CruisePilot(); var inp = new CraftInput[2];
            while (!sim.Craft[1].Finished) { inp[0] = cruise.Think(sim, sim.Craft[0]) with { Accel = other }; inp[1] = p[1].Think(sim, sim.Craft[1]); sim.Tick(inp); Assert.True(sim.Clock < 400); }
            Assert.Equal(other < 1 ? 1 : 2, sim.Craft[1].Place); return sim.Craft[1].FinishTime;
        }
        float ahead = Run(.5f), behind = Run(1.4f); Assert.InRange(behind / ahead, .985f, 1.03f);
    }
    [Fact] public void FinishedCraftKeepRollingWithoutTrouble()
    {
        var (sim, f) = Setup("t-haul", 2); int trouble = 0; Run(sim, f, () => { foreach (var e in sim.Events) if (e.Kind == Ev.Reset && sim.Craft[e.A].Finished || e.Kind == Ev.Fired && sim.Craft[e.A].Finished) trouble++; });
        Assert.Equal(0, trouble); Assert.All(sim.Craft, c => Assert.True(c.S <= sim.Course.LapLength + 1));
    }

    [Fact] public void LinesStayOnTheRoad()
    {
        foreach (var id in CourseLibrary.Ids.Concat(TestCourses.Ids)) foreach (var l in LineBook.For(TestCourses.Get(id), SpeedClass.Unsafe).Lines)
                for (int i = 0; i < l.Points.Length; i++)
                {
                    ref var p = ref l.Points[i]; Assert.True(float.IsFinite(p.Y + p.K + p.V) && p.V > 20, $"{id} {l.Route.Name} {i}");
                    Assert.InRange(MathF.Abs(p.Y), 0, l.Route.Samples[i].Half);
                }
    }
}
