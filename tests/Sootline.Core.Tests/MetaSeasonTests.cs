using Sootline.Core;
using Xunit;
using static Sootline.Core.Tests.MetaGrudgeTests;
namespace Sootline.Core.Tests;

public class MetaSeasonTests
{
    static readonly Course Road = CourseLibrary.Get("stacks1");
    /// <summary>Runs an event on paper with Seven at the given place.</summary>
    static RaceReport Go(Campaign c, int number, int place, Action<RaceWatch, RaceConfig>? during = null, float time = 9999, bool charged = false)
    {
        var e = c.Event(number); var cfg = c.Build(e, Road, c.NextSeed()); var w = c.Watch(cfg); during?.Invoke(w, cfg);
        int me = Array.FindIndex(cfg.Entrants, x => x.PilotId == "seven"); var order = Enumerable.Range(0, cfg.Entrants.Length).Where(i => i != me).ToList(); order.Insert(Math.Min(place - 1, order.Count), me);
        return c.Complete(e, [.. order.Select((i, k) => new ResultRow(i, cfg.Entrants[i].PilotId, cfg.Entrants[i].Player, k + 1, i == me ? time : 200 + k, 60, RaceSim.PlacePoints[k] * (charged && i == me ? 2 : 1), charged && i == me, true, 0, 0))], w, cfg);
    }
    static ResultRow[] DuelRows(string rival, int me, int them) => [new(0, rival, -1, them, 50, 50, 0, false, true, 0, 0), new(1, "seven", 0, me, 50, 50, 0, false, true, 0, 0)];
    static void HitRival(RaceWatch w, RaceConfig c, string id, int n) { int a = Array.FindIndex(c.Entrants, x => x.PilotId == "seven"), b = Array.FindIndex(c.Entrants, x => x.PilotId == id); for (int i = 0; i < n; i++) w.Consume(Hit(a, b), i); }
    static Campaign Feud(string rival = "vex")
    {
        var c = new Campaign(new()); c.Data.Grudges.Rivals[rival].Score = 3; Go(c, 1, 1, (w, cfg) => HitRival(w, cfg, rival, 1)); Assert.Equal(rival, c.Data.Duel?.Rival); return c;
    }

    [Fact] public void WinningEveryEventEndsTheSeason()
    {
        var c = new Campaign(new());
        for (int n = 1; n <= 16; n++) { Assert.Equal(n, c.Current); if (n < 16) Assert.Equal(EventState.Locked, c.State(n + 1)); var r = Go(c, n, 1, time: 1); Assert.True(r.Met); Assert.Equal(n == 16 ? Ending.Balanced : Ending.None, r.Ending); }
        Assert.True(c.Data.SeasonWon); Assert.Equal(3, c.Data.TopClass); Assert.Equal(SeasonPlan.CourseIds.Order(), c.Data.Courses.Order()); Assert.Contains("line", c.Garage.Paints); Assert.Equal("seven", c.Table()[0].Id); Assert.Equal(14, c.Table()[0].Wins);
        Assert.Equal(Ending.None, Go(c, 16, 1).Ending); Assert.Equal(1, Totals.Get(c.Data.Totals, Stat.SeasonsWon));
    }
    [Fact] public void ComingLastForeverStillReachesAnEnding()
    {
        var c = new Campaign(new()); int races = 0;
        while (!c.Data.SeasonWon && races++ < 200) { if (c.Data.Duel != null) c.CompleteDuel(null); Go(c, c.Current, 8); }
        Assert.True(c.Data.SeasonWon); Assert.InRange(races, 16, 60); Assert.True(c.Garage.Scrap > MetaRules.StartScrap);
    }
    [Fact] public void TargetsEaseAfterTheSecondMissAndThenMarlSigns()
    {
        var c = new Campaign(new()); Go(c, 1, 1); Go(c, 2, 1, time: 1); var e = c.Event(3); Assert.Equal("6th or better", c.TargetText(e, Road)); Assert.False(Go(c, 3, 8).Met); Assert.Equal("6th or better", c.TargetText(e, Road)); Go(c, 3, 8); Assert.Equal("7th or better", c.TargetText(e, Road)); Assert.Equal(EventState.Locked, c.State(4));
        var r = Go(c, 3, 8); Assert.True(r.Vouched); Assert.Equal(EventState.Vouched, c.State(3)); Assert.Equal(EventState.Open, c.State(4)); Assert.True(Go(c, 3, 2).Met); Assert.Equal(EventState.Done, c.State(3));
    }
    [Fact] public void TheFinaleEasesFastAndThenOnlyAsksToArrive()
    {
        var e = SeasonPlan.Get(16); Assert.Equal([1, 3, 5, 8, 8], Enumerable.Range(0, 5).Select(m => SeasonPlan.NeededPlace(e, m)));
        var c = new Campaign(new()); c.Data.Events["16"] = new() { Misses = 3 }; Assert.Equal("Reach the sea", c.TargetText(e, Road)); c.Data.Events["16"].Misses = 1; Assert.Equal("3rd or better", c.TargetText(e, Road));
    }
    [Fact] public void AnEasedGoalIsExplained()
    {
        var c = new Campaign(new()); for (int i = 1; i < 16; i++) c.Data.Events[i.ToString()] = new() { Done = true }; var e = c.Event(16);
        Assert.Contains("next try asks for less", c.EaseNote(e)); Assert.Null(c.NextTry(e, Road)); Go(c, 16, 4); Assert.Contains("one try", c.EaseNote(e)); Assert.Equal("Next try asks for less: 3rd or better.", c.NextTry(e, Road));
        c.Data.Events["16"].Misses = 3; Assert.Contains("reach the sea", c.NextTry(e, Road)); c.Data.Events["16"].Done = true; Assert.Null(c.EaseNote(e)); Assert.Null(c.NextTry(e, Road));
        c = new Campaign(new()); e = c.Event(1); Assert.Null(c.EaseNote(e)); Go(c, 1, 8); Assert.Null(c.NextTry(e, Road)); Go(c, 1, 8); Assert.Contains("One more miss", c.NextTry(e, Road)); Assert.NotNull(c.EaseNote(e));
        Assert.Equal("her left engine", Speech.Of("vex", "Vex's left engine")); Assert.Equal("Latch's spare", Speech.Of("vex", "Latch's spare"));
    }
    [Fact] public void LockedEventsAndDoubleRecordingAreRefused()
    {
        var c = new Campaign(new()); Assert.False(c.CanEnter(2)); Assert.Throws<InvalidOperationException>(() => Go(c, 5, 1)); var e = c.Event(1); var cfg = c.Build(e, Road, 1); var w = c.Watch(cfg); var rows = cfg.Entrants.Select((x, i) => new ResultRow(i, x.PilotId, x.Player, i + 1, 1, 1, 1, false, true, 0, 0)).ToArray();
        c.Complete(e, rows, w, cfg); Assert.Throws<InvalidOperationException>(() => c.Complete(e, rows, w, cfg));
    }
    [Fact] public void RestartingLeavesNoTrace()
    {
        var c = new Campaign(new()); var cfg = c.Build(c.Event(1), Road, 1); var w = c.Watch(cfg); HitRival(w, cfg, "vex", 2); Assert.Equal(2, c.Data.Grudges.Score("vex")); Assert.Empty(c.Data.Grudges.Scars); Assert.Null(c.Record(1)); Assert.True(c.CanEnter(1));
    }
    [Fact] public void ScrapFollowsPlaceAndRepeatsPayLess()
    {
        var c = new Campaign(new()); int s = c.Garage.Scrap; Go(c, 1, 1); Assert.Equal(s + 140 + 30, c.Garage.Scrap); var again = Go(c, 1, 1); Assert.Equal(56, again.Scrap.Sum(l => l.Amount)); // bonus is paid once
        Assert.False(Go(c, 1, 8).Met);
    }
    [Fact] public void BestRunCountsInTheTableWithDoubledPoints()
    {
        var c = new Campaign(new()); Go(c, 1, 2, charged: true); Go(c, 1, 5); Assert.Equal(24, c.Table().Single(r => r.Id == "seven").Points); Assert.Equal(1, c.Table()[0].Place); Assert.Equal("seven", c.Table()[0].Id);
    }
    [Fact] public void TimeGoalComesFromTheRoad()
    {
        var c = new Campaign(new()); Go(c, 1, 1); float need = SeasonPlan.NeededTime(c.Event(2), Road.LapLength, 3, 0); Assert.False(Go(c, 2, 1, time: need + .1f).Met); Assert.True(Go(c, 2, 1, time: need - .1f).Met); Assert.Equal(1, Totals.Get(c.Data.Totals, Stat.Wins));
        // A plain centre-line driver must land near the target, or the bell is either a gift or a wall.
        var sim = new RaceSim(c.Build(c.Event(2), Road, 1)); RaceTests.Run(sim); Assert.InRange(sim.Results()[0].Time / need, .85f, 1.08f);
    }
    [Fact] public void TeamsPairSevenWithTheirBestFriend()
    {
        var c = new Campaign(new()); var cfg = c.Build(c.Event(7), Road, 5); Assert.Equal(["hob", "seven"], cfg.Entrants.Where(e => e.Team == 0).Select(e => e.PilotId).Order()); Assert.All(cfg.Entrants.GroupBy(e => e.Team), g => Assert.Equal(2, g.Count())); Assert.Equal("seven", cfg.Entrants[5].PilotId);
    }

    [Fact] public void EveryoneDrivesThePartsTheyShow()
    {
        var c = new Campaign(new()); c.Garage.Owned.AddRange(["main.vex", "wing.broad"]); c.Garage.TryFit("wing.broad"); c.Garage.RivalLost["vex"] = ["main.vex"]; c.Garage.RivalWon["nan"] = ["coil.triple"];
        foreach (var e in SeasonPlan.Events)
            foreach (var x in c.Build(e, Road, 3).Entrants)
            {
                Assert.Equal(Enum.GetValues<PartSlot>().Length, x.Parts!.Length); Assert.Equal(PartList.Stats(x.Parts.Select(PartList.Get)), x.Stats);
                if (x.PilotId == "vex") Assert.DoesNotContain("main.vex", x.Parts); else if (x.PilotId == "nan") Assert.Contains("coil.triple", x.Parts); else if (x.PilotId == "seven") Assert.Contains("wing.broad", x.Parts); else Assert.Contains(PartList.Signature(x.PilotId).Id, x.Parts);
            }
    }
    [Fact] public void APartWonInADuelIsGoneFromTheirCraftUntilItIsGivenBack()
    {
        var c = Feud(); string[] Vex() => c.Build(c.Event(1), Road, 3).Entrants.First(x => x.PilotId == "vex").Parts!; Assert.Contains("main.vex", c.BuildDuel(Road, 1).Entrants[0].Parts!);
        c.CompleteDuel(DuelRows("vex", 1, 2)); Assert.DoesNotContain("main.vex", Vex()); c.Decide(PartChoice.Return); Assert.Contains("main.vex", Vex());
    }

    [Fact] public void FeudAtFourInterruptsTheSeason()
    {
        var c = Feud(); Assert.False(c.CanEnter(1)); var d = c.Data.Duel!; Assert.Equal("main.vex", d.RivalStake); Assert.Null(d.SevenStake); var cfg = c.BuildDuel(Road, 1); Assert.Equal((RaceMode.Duel, 1, 2), (cfg.Mode, cfg.Laps, cfg.Entrants.Length));
    }
    [Theory] [InlineData(PartChoice.Fit, 3)] [InlineData(PartChoice.Sell, 3)] [InlineData(PartChoice.Return, -2)]
    public void WinAndChoose(PartChoice choice, int score)
    {
        var c = Feud(); int scrap = c.Garage.Scrap; var r = c.CompleteDuel(DuelRows("vex", 1, 2)); Assert.Equal((DuelOutcome.Won, "main.vex"), (r.Outcome, r.PartWon)); Assert.False(c.CanEnter(2)); Assert.Equal(score, c.Decide(choice)); Assert.True(c.CanEnter(2));
        Assert.Equal(choice == PartChoice.Fit, c.HoldsPartOf("vex")); Assert.Equal(choice == PartChoice.Fit ? "main.vex" : "main.yard", c.Garage.Fit(PartSlot.Main).Id); Assert.Equal(choice == PartChoice.Sell ? 240 : 0, c.Garage.Scrap - scrap); Assert.Equal(choice == PartChoice.Return, c.Garage.RivalLoadout("vex", 1).Any(p => p.Id == "main.vex"));
        Assert.Equal(choice == PartChoice.Sell, c.Garage.Shop(1).Any(p => p.Id == "main.vex")); Assert.Throws<InvalidOperationException>(() => c.Decide(choice));
    }
    [Fact] public void FittedPartPlusOneHitBringsThemBackAfterTheCooldown()
    {
        var c = Feud(); c.CompleteDuel(DuelRows("vex", 1, 2)); c.Decide(PartChoice.Fit); Go(c, 1, 1, (w, cfg) => HitRival(w, cfg, "vex", 1)); Assert.Equal(4, c.Data.Grudges.Score("vex")); Assert.Null(c.Data.Duel); // still cooling off
        Go(c, 1, 1); Assert.Equal("vex", c.Data.Duel!.Rival); Assert.Equal("main.vex", c.Data.Duel.SevenStake); c.CompleteDuel(DuelRows("vex", 2, 1)); Assert.False(c.HoldsPartOf("vex")); Assert.Contains(c.Garage.RivalLoadout("vex", 1), p => p.Id == "main.vex"); Assert.Equal(0, c.Data.Grudges.Score("vex"));
    }
    [Fact] public void LosingCostsOnePartNeverProgressOrStarters()
    {
        var c = Feud(); c.Garage.Scrap = 1000; Assert.True(c.Garage.TryBuy("wing.broad", 1)); Assert.True(c.Garage.TryBuy("coil.triple", 1)); c.Garage.TryFit("wing.broad"); c.Garage.TryFit("coil.triple"); int at = c.Current, scrap = c.Garage.Scrap; // bought after the challenge: the stake is chosen again
        var r = c.CompleteDuel(null); Assert.Equal((DuelOutcome.Lost, "coil.triple"), (r.Outcome, r.PartLost)); Assert.Equal(["wing.broad"], c.Garage.Owned); Assert.Equal("coil.yard", c.Garage.Fit(PartSlot.Coil).Id); Assert.Equal((at, scrap), (c.Current, c.Garage.Scrap));
        Assert.Contains(c.Garage.RivalLoadout("vex", 1), p => p.Id == "coil.triple"); Assert.DoesNotContain(c.Garage.Shop(4), p => p.Id == "coil.triple"); Assert.Equal("coil.triple", c.Garage.RivalStake("vex", 1)); Assert.All(Enum.GetValues<PartSlot>(), s => Assert.NotNull(c.Garage.Fit(s)));
        c = Feud(); r = c.CompleteDuel(null); Assert.Null(r.PartLost); Assert.Equal(9, c.Garage.Loadout().Length);
    }
    [Fact] public void ThereIsAlwaysARaceBetweenDuels()
    {
        var c = Feud(); c.Data.Grudges.Rivals["nan"].Score = 5; c.CompleteDuel(null); for (int i = 0; i < MetaRules.DuelRest; i++) { Go(c, 1, 1); Assert.Null(c.Data.Duel); } Go(c, 1, 1); Assert.Equal("nan", c.Data.Duel!.Rival);
    }
    [Fact] public void ATieSwapsNothing()
    {
        var c = Feud(); c.Garage.Owned.Add("wing.broad"); var r = c.CompleteDuel(DuelRows("vex", 1, 1)); Assert.Equal((DuelOutcome.Tied, null, null), (r.Outcome, r.PartWon, r.PartLost)); Assert.Equal(["wing.broad"], c.Garage.Owned); Assert.Null(c.Data.Part); Assert.Equal(3, c.Data.Grudges.Score("vex")); Assert.True(c.CanEnter(1));
    }
    [Fact] public void ReturningAPartTheyWonFromYouLeavesItWithThem()
    {
        var c = Feud(); c.Garage.Owned.Add("wing.broad"); c.CompleteDuel(null); c.Data.Duel = new() { Rival = "vex", Event = 1, RivalStake = c.Garage.RivalStake("vex", 1) }; c.CompleteDuel(DuelRows("vex", 1, 2)); Assert.True(c.Data.Part!.WasMine); c.Decide(PartChoice.Return); Assert.Contains(c.Garage.RivalLoadout("vex", 1), p => p.Id == "wing.broad"); Assert.Contains(c.Garage.RivalLoadout("vex", 1), p => p.Id == "main.vex");
    }
    [Fact] public void ARivalWithNothingLeftPaysScrap()
    {
        var c = Feud(); foreach (var p in c.Garage.RivalLoadout("vex", 4)) if (!p.Essential) c.Garage.Owned.Add(p.Id); int s = c.Garage.Scrap; var r = c.CompleteDuel(DuelRows("vex", 1, 2)); Assert.Null(r.PartWon); Assert.Equal(s + Campaign.EmptyHandsPurse, c.Garage.Scrap); Assert.Null(c.Data.Part);
    }
    [Fact] public void SeasonTwoIsHarderAndKeepsTheParts()
    {
        var c = new Campaign(new()); Assert.Throws<InvalidOperationException>(c.StartNextSeason); c.Data.SeasonWon = true; c.Garage.Owned.Add("main.vex"); c.Garage.TryFit("main.vex"); c.Data.Grudges.Rivals["vex"].Score = 5; c.Data.Grudges.Rivals["hob"].Score = -3; c.Data.Events["1"] = new() { Done = true }; c.StartNextSeason();
        Assert.Equal((2, 1), (c.Data.Season, c.Current)); Assert.True(c.HoldsPartOf("vex")); Assert.Equal((2, -1), (c.Data.Grudges.Score("vex"), c.Data.Grudges.Score("hob"))); Assert.Equal(SpeedClass.Overdue, c.Event(1).Class); Assert.Equal(5, c.Event(1).Goal.Place); Assert.Equal((SpeedClass.Unlicensed, 1), (c.Event(16).Class, c.Event(16).Goal.Place));
    }

    [Fact] public void EndingsFollowTheGrudges()
    {
        Ending With(int feuds, int allies) { var g = GrudgeState.New(); int i = 0; foreach (var r in g.Rivals.Values) { r.Score = i < feuds ? 3 : i < feuds + allies ? -2 : 0; i++; } return Endings.Pick(g); }
        Assert.Equal(Ending.Feuds, With(4, 3)); Assert.Equal(Ending.Allies, With(3, 4)); Assert.Equal(Ending.Allies, With(3, 3)); Assert.Equal(Ending.Balanced, With(3, 2)); Assert.Equal(Ending.Balanced, With(0, 0)); foreach (var e in new[] { Ending.Feuds, Ending.Allies, Ending.Balanced }) Assert.NotEmpty(Endings.Card(e).text);
    }
    [Fact] public void EncounterIsWorstEnemyOrBestAlly()
    {
        var g = GrudgeState.New(); foreach (var r in g.Rivals.Values) r.Score = 0; Assert.Equal(("vex", EncounterKind.WorstEnemy), (Encounter.Pick(g).Rival, Encounter.Pick(g).Kind));
        g.Rivals["nan"].Score = -2; Assert.Equal(("nan", EncounterKind.BestAlly), (Encounter.Pick(g).Rival, Encounter.Pick(g).Kind)); g.Rivals["latch"].Score = 3; Assert.Equal(("latch", EncounterKind.WorstEnemy), (Encounter.Pick(g).Rival, Encounter.Pick(g).Kind)); Assert.Null(new Campaign(new()).EncounterFor(SeasonPlan.Get(1)));
        foreach (var p in Pilots.All.Skip(1)) { Assert.NotEmpty(Lines.For(p.Id, Moment.FinalEnemy)); Assert.NotEmpty(Lines.For(p.Id, Moment.FinalAlly)); }
    }
    [Fact] public void PaintsAreEarnedOnce()
    {
        var c = new Campaign(new()); c.Data.Totals["Wins"] = 4; var r = Go(c, 1, 1); Assert.Equal("lamp", r.Paints.Single().Id); Assert.Empty(Go(c, 1, 1).Paints); Assert.Equal(Paints.All.Length, Paints.All.Select(p => p.Body + p.Trim).Distinct().Count());
    }
    [Fact] public void VexsEngineReadsLikeTheCardInTheYard()
    {
        var (now, then) = new Garage().Preview(PartList.Get("main.vex")); Assert.Equal(new Bars(2, 3, 3, 2, 3), now); Assert.Equal(new Bars(4, 4, 3, 3, 2), then); Assert.StartsWith("Speed +6%, Pick-up -6%", PartList.Effects(PartList.Get("main.vex")));
        Assert.True(PartList.All.Count(p => !p.Essential) >= 30); Assert.Equal(PartList.All.Length, PartList.All.Select(p => p.Look).Distinct().Count());
    }
    [Fact] public void StatsNeverLeaveTheBand()
    {
        var s = PartList.Stats(PartList.All); foreach (var v in new[] { s.Speed, s.Accel, s.Turbo, s.Shield, s.Rockets, s.Grip, s.Hull, s.Slam }) Assert.InRange(v, .88f, 1.12f);
    }
    [Fact] public void BuyingAndSellingAlwaysCosts()
    {
        var g = new Garage(); Assert.False(g.TryBuy("main.kettle", 1)); g.Scrap = 220; Assert.False(g.TryBuy("main.longbarrel", 1)); Assert.True(g.TryBuy("main.kettle", 1)); Assert.False(g.TryBuy("main.kettle", 1)); g.TryFit("main.kettle"); Assert.True(g.TrySell("main.kettle")); Assert.Equal((110, "main.yard"), (g.Scrap, g.Fit(PartSlot.Main).Id)); Assert.False(g.TrySell("main.yard")); Assert.False(g.TryFit("main.vex"));
    }

    [Fact] public void LinesNeverRepeatBackToBackAndUseTheWholePile()
    {
        for (ulong seed = 0; seed < 30; seed++) { var p = new LinePicker(seed); string last = ""; var seen = new HashSet<string>(); for (int i = 0; i < 60; i++) { var t = p.Pick("latch", Moment.HitYou)!.Text; Assert.NotEqual(last, t); last = t; if (i < 3) seen.Add(t); } Assert.Equal(3, seen.Count); }
        Assert.Null(new LinePicker(1).Pick("nobody", Moment.Win));
        // Lines that name a signature part stay out of it when some other part changed hands.
        foreach (var r in Pilots.All.Skip(1)) foreach (var m in new[] { Moment.DuelLost, Moment.PartFitted, Moment.PartSold, Moment.PartReturned }) { var p = new LinePicker(2); string last = ""; for (int i = 0; i < 30; i++) { var l = p.Pick(r.Id, m, ownPart: i % 3 == 0)!; Assert.True(i % 3 == 0 || !l.OwnPart); Assert.NotEqual(last, l.Text); last = l.Text; } }
        Assert.True(Campaign.IsOwnPart("vex", "main.vex")); Assert.False(Campaign.IsOwnPart("vex", "wing.broad")); Assert.False(Campaign.IsOwnPart("vex", null));
    }
    [Fact] public void RadioTellsFirstHitFromTheSecondAndLeavesGaps()
    {
        var c = new Campaign(new()); var cfg = c.Build(c.Event(3), Road, 4); var sim = new RaceSim(cfg); RaceTests.Run(sim, 400); var w = c.Watch(cfg); var radio = new Radio(w.Grudges, cfg, new(1)); int vex = Array.FindIndex(cfg.Entrants, e => e.PilotId == "vex"), me = 5;
        sim.Events.Clear(); sim.Events.Add(E(Ev.SlamHit, me, vex)); w.Consume(sim); Assert.True(radio.TryNext(sim, out var l)); Assert.Equal(("vex", Moment.GotHit), (l.Speaker, l.Moment)); w.Consume(sim); Assert.False(radio.TryNext(sim, out _));
        var p = new CruisePilot(); var inp = new CraftInput[8]; for (int i = 0; i < 200; i++) sim.Tick(inp); sim.Events.Clear(); sim.Events.Add(E(Ev.SlamHit, me, vex)); w.Consume(sim); Assert.True(radio.TryNext(sim, out l)); Assert.Equal(Moment.GotHitAgain, l.Moment);
        c.Garage.Owned.Add("main.vex"); c.Data.Grudges.Set("vex", 3, MarkKind.PartFitted, ""); Assert.Equal(Moment.WantsBack, Radio.Grid(c.Data.Grudges, c, new(1))!.Moment);
    }
    [Fact] public void ModesBuildLegalRaces()
    {
        Assert.All(Enum.GetValues<GameMode>(), m => Assert.Equal(m, Modes.Get(m).Mode)); var q = Modes.Quick(Road, SpeedClass.Unsafe, RaceMode.Teams, ["vex", "seven"], 3); Assert.Equal(8, q.Entrants.Select(e => e.PilotId).Distinct().Count()); Assert.All(q.Entrants.GroupBy(e => e.Team), g => Assert.Equal(2, g.Count())); Assert.Equal("vex", q.Entrants.Single(e => e.Player == 0).PilotId);
        Assert.Throws<ArgumentException>(() => Modes.Quick(Road, 0, 0, ["vex", "vex"], 1)); Assert.False(Modes.TimeTrial(Road, 0).Weapons); Assert.Equal("stacks1", Modes.DuelCourse("haul")); Assert.Equal(2, Modes.Duel(Road, 0, "seven", "nan", false, 1).Entrants.Length);
    }
}
