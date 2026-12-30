using System.Numerics;
using Xunit;
namespace Sootline.Core.Tests;

/// <summary>Knockout races among friends: quicker, never a player sitting out, and always a winner.</summary>
public class SalvageTests
{
    static RaceSim Party(string course, int people, int n = 8, SpeedClass cls = SpeedClass.Rated, int laps = 5, ulong seed = 1)
    {
        var s = new RaceSim(new RaceConfig { Course = TestCourses.Get(course), Class = cls, Mode = RaceMode.Elimination, Laps = laps, Seed = seed, Countdown = 0, Entrants = [.. Enumerable.Range(0, n).Select(i => new Entrant { PilotId = Pilots.All[i].Id, Player = i < people ? i : -1 })] });
        s.Tick(new CraftInput[n]); return s;
    }
    /// <summary>Player 0 leads by a long way, player 1 is last and goes out as soon as this returns.</summary>
    static RaceSim OneOut(out Craft me, int n = 6, string course = "stacks1")
    {
        var sim = Party(course, 3, n); float L = sim.Course.LapLength; sim.Put(0, L - 60); for (int i = 2; i < n; i++) sim.Put(i, L - 100 - i * 40); sim.Put(1, L - 700); me = sim.Craft[1];
        sim.Go(5, done: () => sim.Craft[1].Out); Assert.True(me.Salvage && me.State == CraftState.Eliminated); return sim;
    }

    [Theory] [InlineData("stacks1", 4)] [InlineData("works1", 3)] [InlineData("sump1", 2)] [InlineData("stacks2", 4)]
    public void ANightOfKnockoutsKeepsEveryoneDrivingAndHasAWinner(string course, int people)
    {
        var sim = Party(course, people, cls: SpeedClass.Overdue); var field = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[8]; var idle = new float[8]; float most = 0;
        while (!sim.Over && sim.Clock < 900)
        {
            for (int i = 0; i < 8; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp);
            foreach (var c in sim.Craft) if (c.Player >= 0) { idle[c.Index] = c.State == CraftState.Eliminated ? idle[c.Index] + Tuning.Dt : 0; most = MathF.Max(most, idle[c.Index]); }
        }
        Assert.InRange(most, 0, Tuning.SalvageWait + 1); Assert.InRange(sim.Clock, 60, 230); var rows = sim.Results(); Assert.True(rows[0].Finished); Assert.Single(rows, r => r.Place == 1); Assert.Equal(8, rows.Select(r => r.Place).Distinct().Count());
        // It stopped because the players were settled, or somebody drove the whole way.
        int left = sim.Craft.Count(c => !c.Out), here = sim.Craft.Count(c => !c.Out && c.Player >= 0); Assert.True(left == 1 || here == 0 || here == 1 && left <= Tuning.LastFew || rows[0].Time > 0 && sim.Craft[rows[0].Craft].Lap == sim.Laps, $"{left} left, {here} of them players");
    }
    [Fact] public void OneGoesOutAtTheFirstLineAndThenThreeTimesALap()
    {
        var sim = Party("stacks1", 4); float L = sim.Course.LapLength; var at = new List<double>(); var field = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[8];
        while (!sim.Over && sim.Clock < 900) { for (int i = 0; i < 8; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); var (who, far) = sim.NextOut; sim.Tick(inp); foreach (var e in sim.Events) if (e.Kind == Ev.Eliminated) { at.Add(sim.Craft.Where(c => !c.Out).Max(c => c.Progress) / L); Assert.True(who >= 0 && far < 4); } }
        Assert.InRange(at.Count, 4, 7); for (int i = 0; i < at.Count; i++) Assert.Equal(1 + i / 3.0, at[i], 2); Assert.Equal((-1, 0f), sim.NextOut);
    }
    [Theory] [InlineData(1, 2)] [InlineData(3, 3)]
    public void OverOneLapItGoesByTheDistance(int people, int atLeast)
    {
        var sim = Party("stacks1", people, laps: 1); var field = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[8]; var at = new List<double>(); float L = sim.Course.LapLength;
        while (!sim.Over && sim.Clock < 300) { for (int i = 0; i < 8; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp); foreach (var e in sim.Events) if (e.Kind == Ev.Eliminated) at.Add(sim.Craft.Where(c => !c.Out).Max(c => c.Progress) / L); }
        Assert.InRange(at.Count, atLeast, 7); Assert.True(sim.Results()[0].Finished); for (int i = 0; i < at.Count; i++) { double want = people > 1 ? (i + 1) / 8.0 : .5 + i * .25; Assert.InRange(at[i], want, want + .002); }
    }
    [Fact] public void AloneItKeepsItsOldRhythmAndEndsWithThePlayer()
    {
        var sim = Party("stacks1", 1); float L = sim.Course.LapLength; sim.Put(0, 100); for (int i = 1; i < 8; i++) sim.Put(i, L - 60 - i * 20); sim.Go(.05f); Assert.Equal(0, sim.NextOut.craft); var l = sim.Go(9, done: () => sim.Over);
        Assert.Equal(CraftState.Eliminated, sim.Craft[0].State); Assert.False(sim.Craft[0].Salvage); Assert.True(sim.Over); Assert.Single(l, x => x.e.Kind == Ev.Eliminated); Assert.DoesNotContain(l, x => x.e.Kind == Ev.Salvaged);
    }
    [Fact] public void WhoeverGoesOutComesBackAmongTheField()
    {
        var sim = OneOut(out var me); int place = me.Place; float gone = me.OutTime; var l = sim.Go(Tuning.SalvageWait + .5f); var e = Assert.Single(l, x => x.e.Kind == Ev.Salvaged).e;
        Assert.Equal((1, 0f), (e.A, e.Value)); Assert.Equal(CraftState.Racing, me.State); Assert.True(me.Salvage && me.Out && !me.Fair); Assert.InRange((me.Pos - sim.Craft[e.B].Pos).Length(), 20, 160); Assert.InRange(me.Speed, sim.TopSpeed * .6f, sim.TopSpeed * 1.2f);
        Assert.Equal(me.TurboCapacity, me.TurboTank, 1); Assert.Equal((place, gone), (me.Place, me.OutTime)); Assert.Equal(6, me.Place);
        // It never counts laps, never wins and never holds the race up.
        me.Progress += sim.Course.LapLength * 9; int lap = me.Lap; sim.Go(1); Assert.Equal((lap, 6, false), (me.Lap, me.Place, me.Finished)); Assert.False(sim.Results().Single(r => r.Craft == 1).Finished); Assert.Equal(float.PositiveInfinity, sim.EndsIn);
    }
    [Fact] public void LosingTheFieldPutsItBack()
    {
        var sim = OneOut(out var me); sim.Go(Tuning.SalvageWait + .5f); var l = sim.Go(14, (i, x) => i == 1 ? default : x); Assert.Contains(l, x => x.e is { Kind: Ev.Salvaged, A: 1, Value: 1 });
        float near = sim.Craft.Where(c => !c.Out).Min(c => (c.Pos - me.Pos).Length()); Assert.InRange(near, 0, Tuning.SalvageRange + 250);
    }
    [Fact] public void SalvageShovesButNeitherHurtsNorBlocksAndRocketsPassIt()
    {
        var sim = OneOut(out var me); sim.Go(Tuning.SalvageWait + .5f); var o = sim.Craft[3]; float s = 300; void Side(float lat) { sim.Put(3, s, 0, lap: 2); sim.Put(1, s, lat); o.Protect = me.Protect = 0; }
        Side(4); float hull = o.Hull; var l = sim.Go(.2f, (i, x) => i == 1 ? x with { Slam = true } : x); Assert.Contains(l, x => x.e is { Kind: Ev.SlamHit, A: 1, B: 3 }); Assert.Equal(hull, o.Hull); Assert.InRange(me.SlamCd, Tuning.SalvageSlam - .3f, Tuning.SalvageSlam);
        // Contact moves the salvage, not the racer.
        Side(1.5f); o.Vel = me.Vel = sim.Course.Main.At(s).Fwd * 60; sim.Go(1 / 60f); Assert.True(MathF.Abs(me.Lat) > MathF.Abs(o.Lat) + 1, $"{me.Lat} {o.Lat}"); Assert.InRange(MathF.Abs(o.Lat), 0, .2f);
        // No rockets in hand, none on its tail, and one that meets it flies on.
        Assert.Equal(0, me.ShotCount); sim.Put(3, s, 0, lap: 2); sim.Put(1, s + 40, 0); me.Protect = 0; for (int i = 0; i < 6; i++) if (i is not (1 or 3)) sim.Put(i, s + 150, 6, lap: 2); Assert.NotEqual(1, sim.HoundTarget(o)); o.TryLoad(PadKind.Slug); l = sim.Go(1.5f, (i, x) => i == 3 ? x with { Fire = true } : x);
        Assert.Contains(l, x => x.e.Kind == Ev.Fired); Assert.DoesNotContain(l, x => x.e.Kind is Ev.RocketHit or Ev.Warning && x.e.B == 1);
    }
    [Fact] public void SalvageCanStillCoverAFriend()
    {
        var sim = OneOut(out var me); sim.Go(Tuning.SalvageWait + .5f); for (int i = 0; i < 6; i++) sim.Put(i, 1500 + i * 60, 0, lap: 2); var friend = sim.Put(2, 400, 0, lap: 2); sim.Put(1, 400, 5); var foe = sim.Put(3, 360, 0, lap: 2); friend.Protect = 0; foe.TryLoad(PadKind.Hound);
        var l = sim.Go(3, (i, x) => i == 1 ? x with { Shield = true } : i == 3 ? x with { Fire = true } : x, lane: i => i == 1 ? 5 : 0); Assert.Contains(l, x => x.e is { Kind: Ev.RocketCovered, A: 1, B: 2 });
    }
    [Fact] public void SalvageEarnsPointsForSettlingOnly()
    {
        var g = new PartyGrudges(new DebtBook(), [new("a", "Ada", true), new("b", "Bo", true), new("c", "Cy", true)]); static List<RaceEvent> E(Ev k, int a, int b) => [new(k, a, b, 0, Vector3.Zero)];
        g.Consume(E(Ev.SlamHit, 1, 0), 1); Assert.Equal(1, g.BonusPoints(1)); g.Consume(E(Ev.Eliminated, 0, -1), 2);
        g.Consume(E(Ev.SlamHit, 0, 1), 3); Assert.Equal((MetaRules.PaybackPoints, 0), (g.BonusPoints(0), g.Owes(1, 0)));
        g.Consume(E(Ev.SlamHit, 0, 2), 4); Assert.Equal((MetaRules.PaybackPoints, 1), (g.BonusPoints(0), g.Owes(0, 2))); g.Consume(E(Ev.SlamHit, 2, 0), 5); Assert.Equal(MetaRules.PaybackPoints, g.BonusPoints(2));
    }
    [Fact] public void ARestartForgetsWhoWasOut()
    {
        var sim = OneOut(out var me); sim.Go(4); sim.Restart(); Assert.False(me.Salvage || me.Out); Assert.Equal(CraftState.Racing, me.State); float L = sim.Course.LapLength; sim.Go(.1f); Assert.InRange(sim.NextOut.metres, L - 20, L * 1.2f);
    }
}
