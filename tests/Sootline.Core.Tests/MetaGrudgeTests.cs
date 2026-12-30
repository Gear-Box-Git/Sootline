using System.Numerics;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class MetaGrudgeTests
{
    // Craft: 0 seven, 1 vex, 2 doc, 3 hob
    internal static readonly string[] Ids = ["seven", "vex", "doc", "hob"];
    internal static Entrant[] Grid(params int[] teams) => [.. Ids.Select((p, i) => new Entrant { PilotId = p, Player = i == 0 ? 0 : -1, Team = teams.Length > i ? teams[i] : -1 })];
    internal static RaceEvent E(Ev k, int a, int b = -1, float v = 0, int c = -1) => new(k, a, b, v, Vector3.Zero, c);
    internal static List<RaceEvent> Hit(int a, int b) => [E(Ev.SlamHit, a, b)];
    static GrudgeState Blank() { var g = GrudgeState.New(); foreach (var r in g.Rivals.Values) r.Score = 0; return g; }
    static (GrudgeState, GrudgeTracker) New(int vex = 0, RaceMode mode = RaceMode.Race, params int[] teams) { var g = Blank(); g.Rivals["vex"].Score = vex; return (g, new(g, Grid(teams), mode)); }

    [Theory]
    [InlineData(Ev.SlamHit, true)] [InlineData(Ev.RocketHit, true)] [InlineData(Ev.WaterWallHit, true)] [InlineData(Ev.ChargeBurst, true)]
    [InlineData(Ev.Bump, false)] [InlineData(Ev.Wrecked, false)] [InlineData(Ev.ChargePassed, false)] [InlineData(Ev.RocketReflected, false)] [InlineData(Ev.RocketBlocked, false)] [InlineData(Ev.Overtake, false)]
    public void OnlyRealHitsLeaveMarks(Ev kind, bool marks)
    {
        var (_, t) = New(); t.Consume([E(kind, 0, 1)], 1); Assert.Equal(marks ? 1 : 0, t.Score(1)); Assert.Equal(marks ? 1 : 0, t.Changes.Count);
    }
    [Fact] public void ReasonNamesTheRocketThatWasFired()
    {
        var (g, t) = New();
        t.Consume([E(Ev.Fired, 0, 1, (int)PadKind.Slug, 6), E(Ev.Fired, 0, 1, (int)PadKind.Hound, 7)], 1); t.Consume([E(Ev.RocketHit, 0, 1, 0, 7)], 2);
        Assert.True(t.TryNext(out var c)); Assert.Equal("Vex +1: you hit her with a Hound", c.Text); Assert.False(t.TryNext(out _));
        t.Consume([E(Ev.RocketHit, 0, 1, 0, 6)], 3); t.Commit(); Assert.Equal("You hit her with a Slug.", g.Rivals["vex"].Reason);
    }
    [Fact] public void LightningNobodyPassedAndReflectedRocketsAreNobodysFault()
    {
        var (g, t) = New(); t.Consume([E(Ev.ChargeBurst, -1, 1), E(Ev.RocketHit, 0, 1, 1), E(Ev.ChargeBurst, 1, 1)], 1); t.Commit();
        Assert.Equal(0, g.Score("vex")); Assert.Empty(g.Scars); Assert.Empty(t.Changes);
    }
    [Fact] public void OneMessyRaceMovesARivalTwoAtMost()
    {
        var (g, t) = New(); for (int i = 0; i < 9; i++) t.Consume(Hit(0, 1), i);
        Assert.Equal(2, t.Score(1)); Assert.Equal(9, t.HitsBySeven(1)); Assert.Equal(0, t.Changes[^1].Delta); Assert.Contains("No change", t.Changes[^1].Text);
        t.Commit(); Assert.Equal(2, g.Score("vex")); Assert.Equal(9, g.Rivals["vex"].HitsBySeven); Assert.Equal(3, g.ScarsOn("vex").Count());
    }
    [Fact] public void FavourMakesRoomForAnotherHit()
    {
        var (_, t) = New(); for (int i = 0; i < 3; i++) t.Consume(Hit(0, 1), i); t.Consume([E(Ev.RocketCovered, 0, 1, 0, 2)], 4);
        Assert.Equal(1, t.Score(1)); Assert.Equal("Vex -1: you shielded her from Doc", t.Changes[^1].Text); t.Consume(Hit(0, 1), 5); Assert.Equal(2, t.Score(1));
    }
    [Fact] public void ScoresStayBetweenMinusThreeAndFive()
    {
        var (g, t) = New(4); t.Consume(Hit(0, 1), 1); t.Consume(Hit(0, 1), 2); t.Commit(); Assert.Equal(5, g.Score("vex"));
        (g, t) = New(-2); for (int i = 0; i < 4; i++) t.Consume([E(Ev.RocketCovered, 0, 1, 0, 2)], i); t.Commit(); Assert.Equal(-3, g.Score("vex"));
    }
    [Fact] public void BeingHitOrCoveredMovesNothingInTheRaceButIsMentioned()
    {
        var (g, t) = New(); t.Consume([E(Ev.SlamHit, 1, 0), E(Ev.RocketCovered, 2, 0, 0, 1), E(Ev.SlamHit, 1, 2)], 1);
        Assert.Equal(["Vex hit you with a slam", "Doc covered you"], t.Changes.Select(c => c.Text)); Assert.All(t.Changes, c => Assert.True(c.ByRival && c.Delta == 0));
        Assert.Equal(0, t.Score(1)); t.Commit(); Assert.Equal(1, g.Rivals["vex"].HitsOnSeven); Assert.Equal("vex", g.ScarsOn("seven").Single().By); Assert.Single(g.ScarsOn("doc"));
    }
    [Fact] public void LettingAHitGoSettlesItButMakesNoFriend()
    {
        var (g, t) = New(1); t.Consume(Hit(1, 0), 1); t.Commit(); Assert.Equal(0, g.Score("vex")); Assert.Equal("Vex -1: you did not hit back", t.Changes[^1].Text); Assert.Equal("You let her off.", g.Rivals["vex"].Reason);
        (g, t) = New(MetaRules.LetGoFloor); t.Consume(Hit(1, 0), 1); t.Commit(); Assert.Equal(0, g.Score("vex")); (g, t) = New(-1); t.Consume(Hit(1, 0), 1); t.Commit(); Assert.Equal(-1, g.Score("vex"));
        // Hitting back is not letting go, but whoever hit you more has had their share.
        (g, t) = New(); t.Consume(Hit(1, 0), 1); t.Consume(Hit(0, 1), 2); t.Commit(); Assert.Equal(1, g.Score("vex"));
        (g, t) = New(); t.Consume(Hit(1, 0), 1); t.Consume(Hit(1, 0), 2); t.Consume(Hit(0, 1), 3); t.Commit(); Assert.Equal(0, g.Score("vex"));
    }
    [Theory] [InlineData(2, 2)] [InlineData(1, 0)] [InlineData(0, 0)] [InlineData(-2, -2)] [InlineData(3, 3)] [InlineData(5, 5)]
    public void SmallGrudgesCoolWhenLeftAlone(int before, int after)
    {
        var (g, t) = New(before); g.Rivals["vex"].LastKind = MarkKind.Slam; t.Commit(); Assert.Equal(after, g.Score("vex")); Assert.Equal(before == after ? 0 : 1, t.Changes.Count);
        // The grudge a season opens with waits for its first real reason.
        (g, t) = New(before); t.Commit(); Assert.Equal(before, g.Score("vex"));
    }
    [Fact] public void NothingIsWrittenUntilTheRaceIsRunAndOnlyOnce()
    {
        var (g, t) = New(); t.Consume(Hit(0, 1), 1); Assert.Equal(0, g.Score("vex")); Assert.Equal(1, t.Score(1));
        t.Commit(); t.Commit(); t.Consume(Hit(0, 1), 2); Assert.Equal(1, g.Score("vex")); Assert.Equal(1, g.Races); Assert.Single(g.Scars);
    }
    [Fact] public void TeamMatesPracticeAndDuelsDoNotMoveScores()
    {
        var (g, t) = New(0, RaceMode.Teams, 0, 0, 1, 1); t.Consume([E(Ev.ChargeBurst, 0, 1), E(Ev.SlamHit, 0, 2)], 1); t.Commit(); Assert.Equal(0, g.Score("vex")); Assert.Equal(1, g.Score("doc"));
        (g, t) = New(0, RaceMode.Practice); t.Consume(Hit(0, 1), 1); t.Commit(); Assert.Equal(0, g.Score("vex")); Assert.Empty(g.Scars); Assert.Equal(0, g.Races);
        (g, t) = New(4, RaceMode.Duel); g.Rivals["doc"].Cooldown = 2; t.Consume(Hit(0, 1), 1); t.Commit(); Assert.Equal(4, g.Score("vex")); Assert.Single(g.Scars); Assert.Equal(2, g.Rivals["doc"].Cooldown);
    }
    [Fact] public void ChallengerIsTheAngriestThenTheFreshest()
    {
        var g = Blank(); Assert.Null(g.Challenger()); g.Set("doc", 4, MarkKind.Slam, "a"); g.Set("hob", 4, MarkKind.Slam, "b"); Assert.Equal("hob", g.Challenger());
        g.Set("vex", 5, MarkKind.Slam, "c"); g.Set("doc", 4, MarkKind.Slam, "d"); Assert.Equal("vex", g.Challenger()); g.Rivals["vex"].Cooldown = 1; Assert.Equal("doc", g.Challenger());
    }
    [Fact] public void ListReadsLikeTheYardBoard()
    {
        var g = Blank(); g.Set("vex", 4, MarkKind.PartFitted, "You took an engine."); g.Set("hob", -1, MarkKind.Favour, "You shielded him."); var r = g.Rows();
        Assert.Equal(("vex", "You took an engine. Wants a duel.", true), (r[0].Rival, r[0].Text, r[0].WantsDuel)); Assert.Equal("You shielded him. He'll cover you.", r[^1].Text);
    }
    [Fact] public void ScarsAreCappedAndKeepSevensStory()
    {
        var g = Blank(); g.AddScar("vex", "seven", MarkKind.Slam, 1); for (int i = 0; i < 30; i++) g.AddScar("vex", "doc", MarkKind.Slam, 1); for (int i = 0; i < 30; i++) g.AddScar("seven", "doc", MarkKind.Slam, 1);
        Assert.Equal(MetaRules.MaxScars, g.ScarsOn("vex").Count()); Assert.Equal(MetaRules.MaxScars, g.ScarsOn("seven").Count()); Assert.Contains(g.ScarsOn("vex"), s => s.By == "seven");
        Assert.All(g.Scars, s => Assert.InRange(s.Spot, 0, MetaRules.ScarSpots - 1)); Assert.True(g.ScarsOn("vex").Select(s => s.Spot).Distinct().Count() > 5);
    }
    [Fact] public void AngerGrowsStepByStep()
    {
        for (int s = -3; s < 5; s++) { var a = Attitude.For(s); var b = Attitude.For(s + 1); Assert.True(b.AimAtSeven >= a.AimAtSeven && b.SlamSeven >= a.SlamSeven && b.CoverSeven <= a.CoverSeven && b.HoldFire <= a.HoldFire); }
        Assert.Equal(0, Attitude.For(-3).AimAtSeven); Assert.Equal(1, Attitude.For(9).AimAtSeven);
    }
}
