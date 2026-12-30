using System.Collections;
using System.Reflection;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class RestartTests
{
    static RaceSim Sim(string course, HoldBack? wait = null) => new(new RaceConfig { Course = TestCourses.Get(course), Seed = 9, Wait = wait, Laps = 2, Entrants = [.. Pilots.All.Select(p => new Entrant { PilotId = p.Id })] });
    static void Run(RaceSim sim, int ticks)
    {
        var p = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[sim.Craft.Length];
        for (int t = 0; t < ticks && !sim.Over; t++) { for (int i = 0; i < p.Length; i++) inp[i] = p[i].Think(sim, sim.Craft[i]); sim.Tick(inp); }
    }
    /// <summary>First difference between two object graphs, by field. A new field that Restart forgets shows up here.</summary>
    internal static string? Differ(object? a, object? b, string path, HashSet<object> seen)
    {
        if (a == null || b == null) return a == b ? null : path;
        var t = a.GetType(); if (t != b.GetType()) return path;
        if (t.IsPrimitive || t.IsEnum || a is string) return a.Equals(b) ? null : $"{path}: {a} and {b}";
        if (a is Course or RaceConfig or StateIo or Stack<Rocket> or List<RaceEvent> || !t.IsValueType && !seen.Add(a)) return null;
        if (a is float[] fa) return fa.AsSpan().SequenceEqual((float[])b) ? null : path;
        if (a is IList la) { var lb = (IList)b; if (la.Count != lb.Count) return path + ".Count"; for (int i = 0; i < la.Count; i++) if (Differ(la[i], lb[i], $"{path}[{i}]", seen) is { } d) return d; return null; }
        foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) if (f.Name is not ("_borrowed" or "_slice" or "_laid") || a is not WaterField { Lent: true } && b is not WaterField { Lent: true }) if (Differ(f.GetValue(a), f.GetValue(b), $"{path}.{f.Name}", seen) is { } d) return d;
        return null;
    }

    [Theory, InlineData("t-works"), InlineData("t-sump"), InlineData("t-haul")]
    public void RestartLeavesNothingBehind(string course)
    {
        HoldBack? wait = course == "t-haul" ? new(7, 0, .3f, 100, 3, 5) : null;
        var used = Sim(course, wait); var craft = used.Craft[3]; Run(used, 60 * 100); used.Restart();
        Assert.Null(Differ(Sim(course, wait), used, "sim", [])); Assert.Same(craft, used.Craft[3]);
        // And the second run is the first run again.
        var once = Sim(course, wait); Run(once, 3000); Run(used, 3000);
        for (int i = 0; i < 8; i++) { Assert.Equal(once.Craft[i].Pos, used.Craft[i].Pos); Assert.Equal(once.Craft[i].Hull, used.Craft[i].Hull); }
    }

    [Fact] public void TheOneWhoWaitsJoinsAheadAndThenRacesByTheRules()
    {
        var sim = Sim("t-haul", new(7, 0, .5f, 140, 3, 5)); var p = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[8]; var late = sim.Craft[7]; var me = sim.Craft[0]; int arrived = 0; float worst = 0;
        while (!sim.Over && sim.Clock < 400)
        {
            for (int i = 0; i < 8; i++) inp[i] = p[i].Think(sim, sim.Craft[i]);
            sim.Tick(inp);
            if (arrived == 0 && late.State == CraftState.Waiting) { Assert.True(me.Progress < sim.RaceLength * .5f + 3); Assert.Equal(8, late.Place); Assert.False(late.CanBeHit); }
            foreach (var e in sim.Events)
            {
                if (e.Kind != Ev.Arrived) continue;
                arrived++; Assert.Equal((7, 0), (e.A, e.B)); Assert.InRange(late.Progress - me.Progress, 135, 200); Assert.Equal(3, late.ShotCount); Assert.True(late.Speed <= sim.TopSpeed); Assert.True(late.Place <= me.Place);
                foreach (var o in sim.Craft) if (o != late) Assert.True(System.Numerics.Vector3.Distance(o.Pos, late.Pos) > 2 * Tuning.CraftRadius);
            }
            if (arrived > 0) worst = MathF.Max(worst, late.Speed);
        }
        Assert.Equal(1, arrived); Assert.True(late.Finished);
        // Turbo, draft and charge together are the most anyone gets.
        Assert.True(worst < sim.TopSpeed * (1 + Tuning.TurboBoost + Tuning.ChargeBoost + Tuning.DraftBoost) * 1.05f, $"{worst}");
    }

    [Fact] public void GhostPaceMatchesTheRunItCameFrom()
    {
        var sim = new RaceSim(Modes.TimeTrial(CourseLibrary.Get("stacks1"), SpeedClass.Rated)); var rec = new GhostRecorder(0); var p = Rivals.Field(sim, Difficulty.Normal)[0]; var inp = new CraftInput[1]; var seen = new List<(double at, float clock)>();
        while (!sim.Craft[0].Finished) { inp[0] = p.Think(sim, sim.Craft[0]); sim.Tick(inp); rec.Tick(sim); if (sim.Clock > 3 && seen.Count < 40 * (int)(sim.Clock / 4)) seen.Add((sim.Craft[0].Progress, sim.Clock)); }
        for (int i = 0; i < 6; i++) { sim.Tick(inp); rec.Tick(sim); }
        var pace = new GhostPace(rec.Finish(sim)!, sim.Course);
        foreach (var (at, clock) in seen) Assert.InRange(pace.ClockAt(at) - clock, -.01f, .01f);
        Assert.Equal(sim.Craft[0].FinishTime, pace.ClockAt(1e9));
    }

    [Fact] public void OnlyTheLongHaulHoldsSomeoneBack()
    {
        var c = new Campaign(new ProfileSave());
        foreach (var e in SeasonPlan.Events)
        {
            var cfg = c.Build(e, CourseLibrary.Get(e.CourseId), 3); Assert.Equal(e.CourseId == "haul", cfg.Wait != null);
            if (cfg.Wait is not { } w) continue;
            Assert.Equal(c.EncounterFor(e)!.Rival, cfg.Entrants[w.Craft].PilotId); Assert.Equal(cfg.Entrants.Length - 1, w.Craft); Assert.Equal(MetaRules.Seven, cfg.Entrants[w.Quarry].PilotId); Assert.Equal(8, cfg.Entrants.Select(x => x.PilotId).Distinct().Count());
        }
    }

    [Fact] public void RestartForgetsMarksInSeasonAndParty()
    {
        var c = new Campaign(new ProfileSave()); var e = SeasonPlan.Get(3); var cfg = c.Build(e, CourseLibrary.Get(e.CourseId), 3); var w = c.Watch(cfg); int me = Array.FindIndex(cfg.Entrants, x => x.PilotId == "seven"), other = me == 0 ? 1 : 0;
        List<RaceEvent> hit = [new(Ev.SlamHit, me, other, 0, default)]; w.Consume(hit, 1); Assert.Single(w.Grudges.Changes); Assert.Equal(1, w.Tally[Stat.SlamHits]);
        w.Restart(); Assert.Empty(w.Grudges.Changes); Assert.Equal(0, w.Tally[Stat.SlamHits]); Assert.Equal(w.Grudges.StartScore(other), w.Grudges.Score(other));
        var night = PartySession.Guests(["seven", "vex"], 4); night.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); night.Live!.Consume(hit, 1); Assert.Single(night.Live.Changes);
        night.RestartRace(); Assert.Empty(night.Live!.Changes); Assert.All(night.Live.AllBonusPoints(), p => Assert.Equal(0, p));
    }
}
