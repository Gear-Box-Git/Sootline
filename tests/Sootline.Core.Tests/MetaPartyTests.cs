using Sootline.Core;
using Xunit;
using static Sootline.Core.Tests.MetaGrudgeTests;
namespace Sootline.Core.Tests;

public class MetaPartyTests
{
    static readonly PartyRacer[] Four = [new("p1", "Player 1", true), new("p2", "Player 2", true), new("doc", "Doc", false), new("hob", "Hob", false)];
    static PartyGrudges New(DebtBook? b = null, RaceMode m = RaceMode.Race) => new(b ?? new(), Four, m);

    [Fact] public void AHitIsOwedAndBothSidesAreTold()
    {
        var g = New(); g.Consume(Hit(1, 0), 1); g.Consume(Hit(1, 0), 2);
        Assert.Equal(2, g.Owes(1, 0)); Assert.Equal(2, g.BonusPoints(1)); Assert.Equal(new PartyTag(1, 2, "Player 2 owes you 2"), g.Tags(0).Single()); Assert.Equal("Player 1 is coming for you", g.Warnings(1).Single().Text); Assert.Empty(g.Tags(1)); Assert.Empty(g.Warnings(0));
        Assert.Same(g.Tags(0), g.Tags(0));
    }
    [Fact] public void ThreeIsTheMostAnyoneOwes()
    {
        var g = New(); for (int i = 0; i < 5; i++) g.Consume(Hit(1, 0), i);
        Assert.Equal(3, g.Owes(1, 0)); Assert.Equal(3, g.BonusPoints(1)); Assert.Equal(PartyEvent.AtCap, g.Changes[^1].What); Assert.Equal(0, g.Changes[^1].Points);
    }
    [Fact] public void PaybackClearsOneAndPaysWithoutANewMark()
    {
        var g = New(); g.Consume(Hit(1, 0), 1); g.Consume(Hit(1, 0), 2); g.Consume(Hit(0, 1), 3);
        Assert.Equal(1, g.Owes(1, 0)); Assert.Equal(0, g.Owes(0, 1)); Assert.Equal(2, g.BonusPoints(0)); var c = g.Changes[^1]; Assert.Equal((PartyEvent.Payback, MetaRules.PaybackTurbo, 1), (c.What, c.Turbo, c.Marks));
        g.Consume(Hit(0, 1), 4); Assert.Equal("Player 1 and Player 2 are square", g.Changes[^1].Text); g.Consume(Hit(0, 1), 5); Assert.Equal(1, g.Owes(0, 1)); Assert.Equal(5, g.BonusPoints(0));
    }
    [Fact] public void ReflectedRocketsPayButNeverMark()
    {
        var g = New(); var back = new List<RaceEvent> { E(Ev.RocketHit, 0, 1, 1) }; g.Consume(back, 1); Assert.Equal(0, g.Owes(0, 1)); Assert.Equal(1, g.BonusPoints(0));
        g.Consume(Hit(1, 0), 2); g.Consume(back, 3); Assert.Equal(0, g.Owes(1, 0)); Assert.Equal(3, g.BonusPoints(0));
        for (int i = 0; i < 3; i++) g.Consume(Hit(0, 1), i); int p = g.BonusPoints(0); g.Consume(back, 9); Assert.Equal(p, g.BonusPoints(0));
    }
    [Theory] [InlineData(0, 1)] [InlineData(1, 0)]
    public void ShieldingClearsAMarkEitherWay(int shield, int saved)
    {
        var g = New(); g.Consume(Hit(1, 0), 1); g.Consume(Hit(1, 0), 1); g.Consume([E(Ev.RocketCovered, shield, saved, 0, 2)], 2); Assert.Equal(1, g.Owes(1, 0)); Assert.Equal(PartyEvent.Covered, g.Changes[^1].What);
        g.Consume([E(Ev.RocketCovered, 2, 3, 0, 0)], 3); Assert.Equal(PartyEvent.CoveredOnly, g.Changes[^1].What); Assert.Equal(0, g.Owes(2, 3) + g.Owes(3, 2));
    }
    [Fact] public void BumpsLightningAndTeamMatesAreFree()
    {
        var g = new PartyGrudges(new(), [Four[0] with { Team = 1 }, Four[1] with { Team = 1 }, Four[2], Four[3]]); g.Consume([E(Ev.Bump, 0, 2), E(Ev.ChargeBurst, -1, 2), E(Ev.ChargeBurst, 0, 1)], 1); Assert.Empty(g.Changes); Assert.Equal(0, g.BonusPoints(0));
        var d = New(null, RaceMode.Duel); d.Consume(Hit(0, 1), 1); Assert.Empty(d.Changes);
    }
    [Fact] public void RandomNightsKeepTheRules()
    {
        // Debts between a pair only ever run one way, stay within 0-3, and survive a trip through the book.
        var rng = new Rng(4); var book = new DebtBook();
        for (int race = 0; race < 60; race++)
        {
            var g = New(book);
            for (int i = 0; i < 60; i++) { int a = rng.Int(4), b = rng.Int(4); if (a == b) continue; g.Consume(rng.Chance(.2f) ? [E(Ev.RocketCovered, a, b)] : [E(Ev.RocketHit, a, b, rng.Chance(.2f) ? 1 : 0)], i); for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) { Assert.InRange(g.Owes(x, y), 0, 3); if (x != y) Assert.True(g.Owes(x, y) == 0 || g.Owes(y, x) == 0); } }
            g.Commit(); for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) if (x != y) Assert.Equal(g.Owes(x, y), book.Owes(Four[x].Id, Four[y].Id));
        }
    }
    [Fact] public void DuelGoesToTheLargestDebtWithAPlayerInIt()
    {
        var g = New(); g.Consume(Hit(1, 0), 1); Assert.Null(g.FindDuel()); for (int i = 0; i < 3; i++) g.Consume(Hit(2, 3), 2); Assert.Null(g.FindDuel());
        g.Consume(Hit(2, 0), 3); g.Consume(Hit(2, 0), 3); Assert.Equal((0, 2), (g.FindDuel()!.Owed, g.FindDuel()!.Debtor));
        g.Consume(Hit(1, 0), 4); g.Consume(Hit(2, 1), 5); g.Consume(Hit(2, 1), 5); Assert.Equal((0, 1), (g.FindDuel()!.Owed, g.FindDuel()!.Debtor)); // equal debts: two players first
        g.Consume(Hit(3, 1), 6); g.Consume(Hit(3, 1), 6); g.Consume(Hit(3, 1), 6); Assert.Equal((1, 3, 3), (g.FindDuel()!.Owed, g.FindDuel()!.Debtor, g.FindDuel()!.Marks));
        Assert.Equal("Hob hit Player 2 with a slam.", g.FindDuel()!.Reason);
    }

    static ResultRow[] Rows(RaceConfig c, params int[] order) => [.. order.Select((craft, i) => new ResultRow(craft, c.Entrants[craft].PilotId, c.Entrants[craft].Player, i + 1, 100 + i, 30, i < 8 ? RaceSim.PlacePoints[i] : 0, false, true, 0, 0))];
    static (PartySession s, int a, int b) Night(Crew? crew = null, int hits = 2)
    {
        var s = crew != null ? PartySession.ForCrew(crew, 3) : PartySession.Guests(["seven", "vex", "doc"], 3); var cfg = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated);
        int a = Array.FindIndex(cfg.Entrants, e => e.Player == 0), b = Array.FindIndex(cfg.Entrants, e => e.Player == 1); for (int i = 0; i < hits; i++) s.Live!.Consume(Hit(b, a), i);
        s.FinishRace(Rows(cfg, 0, 1, 2, 3, 4, 5, 6, 7)); return (s, a, b);
    }
    [Fact] public void GridIsFullAndNobodyDrivesTwice()
    {
        var s = PartySession.Guests(["seven", "vex"], 1); var c = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.Equal(8, c.Entrants.Length); Assert.Equal(8, c.Entrants.Select(e => e.PilotId).Distinct().Count()); Assert.Equal([0, 1], c.Entrants.Where(e => e.Player >= 0).Select(e => e.Player).Order());
        Assert.Throws<ArgumentException>(() => PartySession.Guests(["vex", "vex"], 1)); Assert.Throws<ArgumentException>(() => PartySession.Guests(["vex"], 1));
    }
    [Fact] public void RightGuessStartsFullOnceAndWinnerBorrowsAPart()
    {
        var (s, _, _) = Night(); Assert.Equal(("p1", "p2", 2), (s.Duel!.Owed, s.Duel.Debtor, s.Duel.Marks)); Assert.Throws<InvalidOperationException>(() => s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated));
        Assert.False(s.Bet("p1", "p1")); Assert.False(s.Bet("doc", "p1")); Assert.False(s.Bet("p3", "hob")); Assert.True(s.Bet("p3", "p2")); Assert.True(s.Bet("p3", "p1"));
        var d = s.BuildDuel(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.Equal((1, 2, RaceMode.Duel), (d.Laps, d.Entrants.Length, d.Mode));
        Assert.Equal("main.vex", s.FinishDuel("p1")!.Id); Assert.Equal("main.vex", s.Loadout("p1")[0].Id); Assert.Equal("main.yard", s.Loadout("p2")[0].Id); Assert.Equal(0, s.Book.Owes("p2", "p1"));
        Entrant Three(RaceConfig c) => c.Entrants.Single(e => e.Player == 2); var c1 = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.True(Three(c1).FullTurboStart); Assert.Single(c1.Entrants, e => e.FullTurboStart);
        s.FinishRace(Rows(c1, 0, 1, 2, 3, 4, 5, 6, 7)); Assert.DoesNotContain(s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated).Entrants, e => e.FullTurboStart);
    }
    [Fact] public void TiedPartyDuelMovesNothingAndLeavesOneMark()
    {
        var (s, _, _) = Night(hits: 3); s.Bet("p3", "p1"); Assert.Null(s.FinishDuel(null)); Assert.Equal(1, s.Book.Owes("p2", "p1")); Assert.False(s.StartsFull("p3")); Assert.Equal("main.vex", s.Loadout("p2")[0].Id);
    }
    [Fact] public void LosingTheBorrowedPartGivesItBack()
    {
        var (s, _, _) = Night(); s.FinishDuel("p1");
        var rest = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.Null(s.FinishRace(Rows(rest, 0, 1, 2, 3, 4, 5, 6, 7)));
        s.Book.Set("p2", "p1", 2, "x"); var c = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.NotNull(s.FinishRace(Rows(c, 0, 1, 2, 3, 4, 5, 6, 7)));
        Assert.Contains(s.Spoils("p1"), p => p.Id == "main.vex"); Assert.Equal("main.vex", s.FinishDuel("p2", "main.vex")!.Id); Assert.Equal("main.vex", s.Loadout("p2")[0].Id);
    }
    [Fact] public void BonusPointsJoinTheTableAndTheLeaderStartsLast()
    {
        var (s, _, b) = Night(hits: 1); Assert.Null(s.Duel); Assert.Equal(RaceSim.PlacePoints[b] + 1, s.Table.Table().Single(r => r.Id == "p2").Points); string lead = s.Table.Table()[0].Id; s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); Assert.Equal(lead, s.IdOf(7));
    }
    [Fact] public void CrewsKeepDebtsBetweenNightsUntilWiped()
    {
        var all = new CrewsSave(); var crew = all.Add("Friday", [("Ada", "seven"), ("Bo", "vex"), ("Cy", "doc")]); var other = all.Add("Work", [("Di", "seven"), ("Ed", "hob")]);
        var (s, _, _) = Night(crew); s.SkipDuel(); Assert.Equal(2, crew.Book.Owes("crew1.2", "crew1.1"));
        var next = PartySession.ForCrew(crew, 9); next.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); int me = Enumerable.Range(0, 8).First(i => next.IdOf(i) == "crew1.1"); Assert.Equal("Bo owes you 2", next.Live!.Tags(me).Single().Text);
        Assert.Equal(2, crew.Nights); Assert.Empty(other.Book.Debts); crew.Book.Wipe(); Assert.Empty(crew.Book.Debts); Assert.True(all.Remove("crew1")); Assert.Single(all.Crews);
    }
    [Fact] public void PaybackTurboReachesTheCraftAndDuelsFitInAMinute()
    {
        var s = PartySession.Guests(["seven", "vex"], 1); var course = CourseLibrary.Get("stacks1"); var sim = new RaceSim(s.BuildRace(course, SpeedClass.Rated)); RaceTests.Run(sim, 600); var g = s.Live!;
        sim.Craft[0].TurboTank = 1; sim.Events.Clear(); sim.Events.Add(E(Ev.SlamHit, 1, 0)); g.Consume(sim); sim.Events.Clear(); sim.Events.Add(E(Ev.SlamHit, 0, 1)); g.Consume(sim); Assert.Equal(1 + MetaRules.PaybackTurbo, sim.Craft[0].TurboTank, 3);
        sim.Events.Clear(); g.Consume(sim); Assert.Equal(1 + MetaRules.PaybackTurbo, sim.Craft[0].TurboTank, 3);

        for (int i = 0; i < 2; i++) g.Consume(Hit(1, 0), 1); var cfg = sim.Config; s.FinishRace(Rows(cfg, 0, 1, 2, 3, 4, 5, 6, 7)); if (s.Duel == null) { s.Book.Set("p1", "p2", 2, "x"); s.BuildRace(course, SpeedClass.Rated); s.FinishRace(Rows(cfg, 0, 1, 2, 3, 4, 5, 6, 7)); }
        var duel = new RaceSim(s.BuildDuel(course, SpeedClass.Rated)); var p = new CruisePilot(); var inp = new CraftInput[2]; while (!PartySession.DuelOver(duel)) { inp[0] = p.Think(duel, duel.Craft[0]); inp[1] = p.Think(duel, duel.Craft[1]); duel.Tick(inp); }
        Assert.True(duel.Clock <= MetaRules.PartyDuelLimit + .1f); Assert.True(duel.Craft.Any(c => c.Finished), $"no finish by {duel.Clock:0.0} in {duel.Config.Class}"); Assert.InRange(PartySession.DuelWinner(duel), 0, 1);
    }

    [Fact] public void TableTiesUseCountbackThenLatestThenShare()
    {
        ResultRow R(int c, int place, int pts) => new(c, "x" + c, -1, place, 0, 0, pts, false, true, 0, 0);
        var t = new Championship(); string Id(int c) => "x" + c;
        t.Add([R(0, 1, 15), R(1, 2, 12), R(2, 2, 12)], Id); t.Add([R(0, 3, 10), R(1, 2, 12), R(2, 2, 12)], Id, [0, 1, 1]); var r = t.Table();
        Assert.Equal(["x0", "x1", "x2"], r.Select(x => x.Id)); Assert.Equal([1, 2, 2], r.Select(x => x.Place)); Assert.All(r, x => Assert.Equal(25, x.Points));
        t = new(); t.Add([R(0, 1, 15), R(1, 2, 12)], Id); t.Add([R(1, 1, 15), R(0, 2, 12)], Id); Assert.Equal("x1", t.Table()[0].Id); Assert.Equal(2, t.Table()[1].Place);
    }
    [Fact] public void ChargedFinishDoublesPlacePointsOnly()
    {
        var sim = RaceTests.Make(n: 2); RaceTests.Run(sim); sim.Craft[1].FinishedCharged = true; var rows = sim.Results(); var me = rows.Single(r => r.Craft == 1); Assert.True(me.DoubledByCharge); Assert.Equal(RaceSim.PlacePoints[me.Place - 1] * 2, me.Points);
        var t = new Championship(); t.Add(rows, i => "c" + i, [0, 3]); Assert.Equal(me.Points + 3, t.Table().Single(r => r.Id == "c1").Points);
    }
    [Fact] public void LevelTeamsAreSplitByTheirBestCraft()
    {
        ResultRow R(int c, int place, int pts) => new(c, "", -1, place, 0, 0, pts, false, true, 0, 0);
        var t = Championship.Teams([R(0, 1, 15), R(1, 2, 12), R(2, 3, 10), R(3, 6, 4), R(4, 7, 7)], c => c switch { 0 or 3 => 0, 1 or 4 => 1, _ => 2 }); Assert.Equal((0, 1, 19), t[0]); Assert.Equal((1, 2, 19), t[1]); Assert.Equal((2, 3, 10), t[2]);
    }

    [Fact] public void ADuelIsFollowedByARaceWithoutOne()
    {
        var (s, a, b) = Night(); Assert.NotNull(s.Duel); s.FinishDuel(s.Duel!.Owed); var owed = new List<bool>();
        for (int i = 0; i < 4; i++) { s.Book.Set("p1", "p3", 3, "Again."); var cfg = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); var d = s.FinishRace(Rows(cfg, 0, 1, 2, 3, 4, 5, 6, 7)); owed.Add(d != null); if (d != null) { Assert.Equal(("p3", "p1", 3), (d.Owed, d.Debtor, d.Marks)); if (i == 1) s.FinishDuel(d.Owed); else s.SkipDuel(); } }
        Assert.Equal([false, true, false, true], owed);
    }

    [Fact] public void ACrewMayPlayWithOneAway()
    {
        var crew = new Crew { Id = "c", Name = "Crew", Members = [new() { Id = "c.1", Name = "Ada", Pilot = "seven" }, new() { Id = "c.2", Name = "Bo", Pilot = "vex" }, new() { Id = "c.3", Name = "Cy", Pilot = "doc" }] };
        crew.Book.Set("c.3", "c.1", 3, "Old score."); var s = PartySession.ForCrew(crew, 5, ["c.2", "c.1"]);
        Assert.Equal(["c.2", "c.1"], s.Seats.Select(x => x.Id)); Assert.Equal("Cy", s.NameOf("c.3")); var cfg = s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated);
        Assert.Equal(8, cfg.Entrants.Select(e => e.PilotId).Distinct().Count()); Assert.DoesNotContain("c.3", Enumerable.Range(0, 8).Select(s.IdOf));
        Assert.Null(s.FinishRace(Rows(cfg, 0, 1, 2, 3, 4, 5, 6, 7))); Assert.Equal(3, crew.Book.Owes("c.3", "c.1")); Assert.Equal(3, crew.Members.Count);
    }

    [Fact] public void NobodyKnockedOutWaitsAMinute()
    {
        var s = PartySession.Guests(["seven", "vex"], 2); var sim = new RaceSim(s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated, RaceMode.Elimination, 5)); var p = new CruisePilot(); var inp = new CraftInput[8]; float outAt = -1;
        Assert.Equal(float.PositiveInfinity, sim.EndsIn);
        for (int t = 0; t < 60 * 900 && !sim.Over; t++)
        {
            foreach (var c in sim.Craft) inp[c.Index] = c.Player == 0 ? default : p.Think(sim, c); sim.Tick(inp);
            if (outAt < 0 && sim.Craft.Any(c => c.Player == 0 && c.State == CraftState.Eliminated)) { outAt = sim.Clock; Assert.InRange(sim.EndsIn, Tuning.WaitOut - 1, Tuning.WaitOut); }
        }
        Assert.True(sim.Over && outAt > 0); Assert.InRange(sim.Clock - outAt, 30.5f, 60f); Assert.Equal(0, sim.EndsIn);
    }
}
