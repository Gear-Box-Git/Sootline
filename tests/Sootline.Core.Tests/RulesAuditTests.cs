using System.Numerics;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

/// <summary>One test per rule of the brief that no other test proves in the running race. docs/RULES_AUDIT.md points here by name.</summary>
public class RulesRaceTests
{
    static float At(List<(float t, RaceEvent e)> l, Ev k) => l.First(x => x.e.Kind == k).t;
    static bool Any(List<(float t, RaceEvent e)> l, Ev k) => l.Any(x => x.e.Kind == k);

    // ---------------------------------------------------------------- turbo
    [Fact] public void TurboLastsThreeSecondsAndAddsTwentyTwoPercent()
    {
        var sim = Bench.Sim("stacks1", 1); var c = sim.Put(0, 3750); c.TurboTank = c.TurboCapacity; float top = 0; var l = sim.Go(4, (_, i) => { top = MathF.Max(top, c.ForwardSpeed); return i with { Turbo = true }; });
        Assert.InRange(At(l, Ev.TurboEmpty) - At(l, Ev.TurboOn), 2.95f, 3.05f); Assert.InRange(top / sim.TopSpeed, 1.20f, 1.225f);
    }
    [Fact] public void TurboRefillsAtEachNewLapAndOnlyOnce()
    {
        var sim = Bench.Sim("stacks1", 1); var c = sim.Put(0, sim.Course.LapLength - 20); c.TurboTank = 0; var l = sim.Go(1); Assert.True(Any(l, Ev.LapDone)); Assert.Equal(c.TurboCapacity, c.TurboTank); Assert.Equal(2, c.Lap);
        // Back over the line and across it again: no second refill and no second lap.
        c.TurboTank = 1; sim.Put(0, 15, lap: 2); c.Vel = -c.Vel; l = sim.Go(.5f, (_, _) => default); Assert.True(c.Progress < sim.Course.LapLength); c.Vel = c.Fwd * 80; l = sim.Go(1); Assert.True(c.Progress > sim.Course.LapLength); Assert.False(Any(l, Ev.LapDone)); Assert.Equal((2, 1f), (c.Lap, c.TurboTank));
    }

    // ---------------------------------------------------------------- rockets, shield, hits
    [Fact] public void SlugsFlyStraightHoundsTurnAndThreeIsTheMost()
    {
        foreach (var kind in new[] { PadKind.Slug, PadKind.Hound })
        {
            var sim = Bench.Sim("stacks1"); var a = sim.Put(0, 3750, -8); var b = sim.Put(1, 3840, 8); Assert.True(a.TryLoad(kind)); var l = sim.Go(3, (i, x) => new CraftInput { Accel = 1, Fire = i == 0 }, () => sim.Rockets.Count == 0 && a.ShotCount == 0);
            Assert.Single(l, x => x.e.Kind == Ev.Fired); Assert.Equal(kind == PadKind.Hound, Any(l, Ev.RocketHit));
        }
        var c = Bench.Sim("stacks1").Craft[0]; for (int i = 0; i < 3; i++) Assert.True(c.TryLoad(PadKind.Slug)); Assert.False(c.TryLoad(PadKind.Hound)); Assert.Equal(3, c.ShotCount);
    }
    [Fact] public void PadsLoadTheRack()
    {
        var sim = Bench.Sim("stacks1", 1); var pad = sim.Course.Pads.First(p => p.Route == 0 && p.Kind == PadKind.Hound); var c = sim.Put(0, pad.S - 10, pad.Lat); var l = sim.Go(.4f, (_, _) => new CraftInput { Accel = 1 }); Assert.True(Any(l, Ev.PadTaken)); Assert.Equal((1, PadKind.Hound), (c.ShotCount, c.Shot(0)));
    }
    static (RaceSim, List<(float t, RaceEvent e)>) Shot(Func<RaceSim, Rocket, bool> raise)
    {
        var sim = Bench.Sim("stacks1"); var a = sim.Put(0, 3300); sim.Put(1, 3400); a.TryLoad(PadKind.Hound); bool up = false;
        var l = sim.Go(6, (i, x) => { if (i == 0) return x with { Fire = true }; up |= sim.Rockets.Exists(r => !r.Reflected && raise(sim, r)); return x with { Shield = up }; }); return (sim, l);
    }
    [Fact] public void AShieldHeldAbsorbsAndARaiseInTheLastFifthReturnsTheRocket()
    {
        var (_, early) = Shot((_, r) => r.TimeToTarget < 1); Assert.True(Any(early, Ev.RocketBlocked)); Assert.False(Any(early, Ev.RocketReflected)); Assert.False(Any(early, Ev.RocketHit));
        var (sim, late) = Shot((_, r) => r.TimeToTarget < .16f); Assert.True(Any(late, Ev.RocketReflected)); Assert.InRange(At(late, Ev.RocketReflected) - At(late, Ev.ShieldUp), 0, Tuning.PerfectWindow);
        var back = late.First(x => x.e.Kind == Ev.RocketHit).e; Assert.Equal((1, 0, 1f), (back.A, back.B, back.Value)); Assert.Equal(75, sim.Craft[0].Hull);
        var (_, none) = Shot((_, _) => false); Assert.True(Any(none, Ev.RocketHit));
    }
    [Fact] public void AnEmptyShieldStaysDownUntilTheButtonIsReleased()
    {
        // Emptied by time, by a slam or by covering a neighbour: holding on never earns a new perfect window.
        foreach (int how in new[] { 0, 1, 2 })
        {
            var sim = Bench.Sim("stacks1", 3); var a = sim.Put(0, 3748); var b = sim.Put(1, 3750, 7); var x = sim.Put(2, how == 2 ? 3650 : 3000, 0); sim.Tick([default, default, default]);
            b.ShieldTank = how == 0 ? .5f : .35f; if (how == 2) x.TryLoad(PadKind.Hound); int ticks = 0;
            int raised = 0, empty = 0; var l = sim.Go(4, lane: i => i == 1 ? 7 : 0, edit: (i, k) => k with { Shield = i == 1 && (how != 2 || b.ShieldUp || sim.Rockets.Exists(r => r.TimeToTarget < .2f) || raised > 0), Slam = how == 1 && i == 0 && ++ticks > 4, Fire = i == 2 }, done: () => { foreach (var e in sim.Events) if (e.A == 1) { if (e.Kind == Ev.ShieldUp) raised++; if (e.Kind == Ev.ShieldEmpty) empty++; } return false; });
            Assert.True(l.Exists(z => z.e.Kind == (how == 0 ? Ev.ShieldEmpty : how == 1 ? Ev.RocketBlocked : Ev.RocketCovered) && z.e.A == 1), $"way {how}: " + string.Join(", ", l.Where(z => z.e.Kind != Ev.Bump).Select(z => $"{z.t:F2} {z.e.Kind} {z.e.A} {z.e.B}")));
            Assert.True(raised == 1 && empty == 1 && !b.ShieldUp && b.ShieldLocked, $"way {how}: raised {raised}, empty {empty}, locked {b.ShieldLocked}");
        }
    }
    [Fact] public void AHitSlowsThenProtectsAndGivesSomeTurbo()
    {
        var sim = Bench.Sim("stacks1"); var a = sim.Put(0, 3750); var b = sim.Put(1, 3830); a.TryLoad(PadKind.Hound); b.TurboTank = 0; sim.Go(4, (i, x) => x with { Fire = i == 0 }, () => sim.Events.Exists(e => e.Kind == Ev.RocketHit));
        Assert.Equal(75, b.Hull); Assert.Equal(Tuning.HitTurboGift, b.TurboTank); Assert.True(b.HitSlow > 1.15f); float slow = 0, safe = 0, low = 9;
        sim.Go(4, null, () => { if (b.HitSlow > 0) { slow += Tuning.Dt; low = MathF.Min(low, b.ForwardSpeed / sim.TopSpeed); } if (!b.CanBeHit) safe += Tuning.Dt; return false; });
        Assert.InRange(slow, 1.15f, 1.25f); Assert.InRange(safe - slow, 1.45f, 1.55f); Assert.InRange(low, .55f, .75f);
        // While protected nothing lands.
        b.Protect = 1; a = sim.Put(0, 3950); sim.Put(1, 4010); a.TryLoad(PadKind.Hound); float hull = b.Hull; sim.Go(.9f, (i, x) => x with { Fire = i == 0 }); Assert.Equal(hull, b.Hull);
    }
    [Fact] public void FourHitsWreckAndAWreckCostsThreeSeconds()
    {
        var sim = Bench.Sim("stacks1"); var b = sim.Craft[1]; int hits = 0;
        for (int k = 0; k < 4; k++) { var a = sim.Put(0, 3750); sim.Put(1, 3810); b.Protect = 0; a.TryLoad(PadKind.Hound); a.FireCd = 0; sim.Go(.1f, (_, _) => default); hits += sim.Go(3, (i, x) => x with { Fire = i == 0 }, () => sim.Events.Exists(e => e.Kind is Ev.RocketHit)).Count(x => x.e.Kind == Ev.RocketHit); if (k < 3) Assert.Equal(CraftState.Racing, b.State); }
        Assert.Equal(4, hits); Assert.Equal(CraftState.Wrecked, b.State); float t0 = sim.Clock; var l = sim.Go(5); Assert.InRange(At(l, Ev.Rejoined) - t0, 2.95f, 3.05f); Assert.Equal(b.HullCapacity, b.Hull); Assert.Equal(1, b.Wrecks);
    }
    [Fact] public void AWreckThatFallsIntoAGapStillWaitsItsThreeSeconds()
    {
        var sim = Bench.Sim("t-gaps", 1); var c = sim.Put(0, 745, speed: .6f); c.Hull = 0; c.State = CraftState.Wrecked; c.StateTime = 0; float t0 = sim.Clock; bool fell = false; sim.Go(5, null, () => { fell |= sim.Events.Exists(e => e.Kind == Ev.Reset); return c.State == CraftState.Racing; }); Assert.True(fell); Assert.InRange(sim.Clock - t0, 2.95f, 3.05f); Assert.True(c.Hull > 0);
    }

    // ---------------------------------------------------------------- slam
    [Fact] public void SlamShovesOnceEveryFourSeconds()
    {
        var sim = Bench.Sim("stacks1"); sim.Put(0, 3750, -3); var b = sim.Put(1, 3750, 3); int beat = 0; var l = sim.Go(9, (i, x) => x with { Slam = i == 0 && beat++ % 2 == 0 });
        var t = l.Where(x => x.e.Kind == Ev.Slammed).Select(x => x.t).ToArray(); Assert.Equal(3, t.Length); Assert.InRange(t[1] - t[0], 3.95f, 4.06f); Assert.InRange(t[2] - t[1], 3.95f, 4.06f); Assert.True(Any(l, Ev.SlamHit)); Assert.True(b.HitsTaken > 0);
        sim = Bench.Sim("stacks1"); sim.Put(0, 3750, -3); b = sim.Put(1, 3750, 3); sim.Go(.3f, (i, x) => x with { Slam = i == 0 }); Assert.True(b.Lat > 5, $"shoved to {b.Lat}");
    }
    [Fact] public void TeamMatesPassThroughEachOthersAttacks()
    {
        var sim = Bench.Sim("stacks1", team: _ => 0); var a = sim.Put(0, 3750); var b = sim.Put(1, 3800); a.TryLoad(PadKind.Slug); a.TryLoad(PadKind.Hound); int beat = 0; var l = sim.Go(3, (i, x) => x with { Fire = i == 0 && beat++ % 3 == 0 }); Assert.Equal(2, l.Count(x => x.e.Kind == Ev.Fired)); Assert.Equal(0, b.HitsTaken);
        sim.Put(0, 4000, -3); sim.Put(1, 4000, 3); sim.Go(1, (i, x) => x with { Slam = i == 0 }); Assert.Equal(0, b.HitsTaken);
        sim = Bench.Sim("sump1", team: _ => 0); sim.Put(0, 400); b = sim.Put(1, 355); l = sim.Go(2, (i, x) => x with { Slam = i == 0 }); Assert.True(Any(l, Ev.WaterWall)); Assert.False(Any(l, Ev.WaterWallHit)); Assert.Equal(0, b.HitsTaken);
    }
    [Fact] public void CoveringSomeoneWhoCannotBeHitEarnsNothing()
    {
        var sim = Bench.Sim("stacks1", 3); var a = sim.Put(0, 3750); sim.Put(1, 3795); var g = sim.Put(2, 3798, 8); a.TryLoad(PadKind.Hound); sim.Craft[1].Protect = 9; float tank = g.ShieldTank; var l = sim.Go(2, lane: i => i == 2 ? 8 : 0, edit: (i, x) => x with { Fire = i == 0, Shield = i == 2 && sim.Rockets.Exists(r => r.TimeToTarget < .5f) }); Assert.True(Any(l, Ev.RocketExpired) && Any(l, Ev.ShieldUp) && !Any(l, Ev.RocketCovered), string.Join(", ", l.Select(z => $"{z.t:F2} {z.e.Kind} {z.e.A} {z.e.B} {z.e.Value}")));
    }

    // ---------------------------------------------------------------- the works
    [Fact] public void ALiveChargeIsTwelvePercentFasterAndBurstsAfterNineSeconds()
    {
        var sim = Bench.Sim("works1", 1); var c = sim.Put(0, 50); float top = 0; var l = sim.Go(60, null, () => { if (c.Charged && c.Draft < .01f) top = MathF.Max(top, c.ForwardSpeed); return sim.Events.Exists(e => e.Kind == Ev.ChargeBurst); });
        Assert.InRange(At(l, Ev.ChargeBurst) - At(l, Ev.Strike), 8.95f, 9.05f); Assert.InRange(top / sim.TopSpeed, 1.10f, 1.125f); Assert.Equal(CraftState.Spinning, c.State); Assert.Equal(75, c.Hull);
        float t0 = sim.Clock; sim.Go(5, null, () => c.State == CraftState.Racing); Assert.InRange(sim.Clock - t0, 2.95f, 3.05f);
    }
    [Theory] [InlineData(24, 0, 5, true)] [InlineData(-20, 0, 5, true)] [InlineData(27, 0, 5, false)] [InlineData(18, 8, 5, false)] [InlineData(15, 0, .5f, true)]
    public void AChargePassesToAnAlignedMastWithinTwentyFiveMetres(float ahead, float beside, float left, bool passes)
    {
        var sim = Bench.Sim("t-works"); var a = sim.Put(0, 300, speed: .5f); var b = sim.Put(1, 300 + ahead, beside, .5f); a.Charge(left); var l = sim.Go(.1f, (i, x) => new CraftInput { Fire = i == 0 });
        Assert.Equal(passes, b.Charged); Assert.Equal(!passes, a.Charged); if (!passes) return; var e = l.Single(x => x.e.Kind == Ev.ChargePassed).e; Assert.InRange(e.Value, MathF.Max(2, left - .1f), MathF.Max(2, left)); Assert.Equal(0, b.ChargeFrom);
    }
    [Fact] public void SlamOrAWreckGroundsTheChargeAndTheLineDoublesIt()
    {
        var sim = Bench.Sim("t-works", 1); var c = sim.Put(0, 300); c.Charge(); Assert.True(Any(sim.Go(.1f, (_, x) => x with { Slam = true }), Ev.ChargeGrounded)); Assert.False(c.Charged);
        sim = Bench.Sim("t-works"); var a = sim.Put(0, 300); var b = sim.Put(1, 360); b.Hull = 10; b.Charge(); a.TryLoad(PadKind.Hound); var l = sim.Go(3, (i, x) => x with { Fire = i == 0 }); Assert.True(Any(l, Ev.Wrecked)); Assert.True(Any(l, Ev.ChargeGrounded)); Assert.False(b.Charged);
        sim = Bench.Sim("t-works"); a = sim.Put(0, sim.Course.LapLength - 30, lap: 3); sim.Put(1, 300); a.Charge(); sim.Go(1); Assert.True(a.Finished && a.FinishedCharged && !a.Charged); var r = sim.Results()[0]; Assert.Equal((0, 30, true), (r.Craft, r.Points, r.DoubledByCharge));
    }
    [Fact] public void OneChargeInLapOneTwoInLapTwoThreeInLapThree()
    {
        // Nobody passes, slams or grounds, so the storm keeps as many alive as it may.
        var sim = Bench.Sim("works1", 8); var most = new int[4]; sim.Go(400, (_, x) => x with { Shield = false }, () => { int live = sim.Craft.Count(c => c.Charged) + (sim.PendingStrike.craft >= 0 ? 1 : 0), lap = Math.Clamp(sim.LeaderLap, 1, 3); most[lap] = Math.Max(most[lap], live); return sim.Craft[sim.Order[0]].Finished; });
        Assert.Equal([1, 2, 3], most[1..]);
    }

    // ---------------------------------------------------------------- the sump, routes, edges
    [Fact] public void AirIsFasterThanWaterAndAMissedBuoySlowsYou()
    {
        var sim = Bench.Sim("sump1"); float on = 0, air = 0; sim.Put(0, 100); sim.Go(1.5f, (_, _) => new CraftInput { Accel = 1 }); on = sim.Craft[0].ForwardSpeed; var c = sim.Put(0, 100); c.Pos.Y += 30; sim.Go(1.2f, (_, _) => new CraftInput { Accel = 1 }); air = c.ForwardSpeed; Assert.True(air > on * 1.05f, $"{on} on the water, {air} in the air");
        var g = sim.Course.Gates[0]; c = sim.Put(0, g.S - 20, g.Lat + g.HalfGap + 4); sim.Put(1, g.S - 20, g.Lat); var l = sim.Go(1.5f, (_, _) => new CraftInput { Accel = 1 }); Assert.Contains(l, x => x.e.Kind == Ev.GateMissed && x.e.A == 0); Assert.Contains(l, x => x.e.Kind == Ev.GatePassed && x.e.A == 1); Assert.True(c.ForwardSpeed < sim.Craft[1].ForwardSpeed * .85f);
    }
    [Fact] public void FasterRoadsStayShutToSlowerClasses()
    {
        int shut = 0; foreach (var id in CourseLibrary.Ids) { var c = CourseLibrary.Get(id); for (int b = 1; b < c.Routes.Length; b++) if (c.Routes[b].MinClass > SpeedClass.Rated) { shut++; Assert.False(CourseCheck.DriveBranch(c, b, true, c.Routes[b].MinClass - 1).Entered, $"{id} {c.Routes[b].Name}"); Assert.True(CourseCheck.DriveBranch(c, b, true, c.Routes[b].MinClass).Entered); } }
        Assert.All(new[] { "stacks1", "stacks2", "stacks3" }, id => Assert.True(CourseLibrary.Get(id).Routes.Count(r => r.MinClass > SpeedClass.Rated) >= 2)); Assert.True(shut >= 15);
    }
    [Fact] public void TheLongHaulRunsThroughAllThreePlacesWithoutLaps()
    {
        var c = CourseLibrary.Get("haul"); Assert.False(c.Main.Closed); Assert.Equal(1, Bench.Sim("haul", 1).Laps); Assert.Equal([Place.Stacks, Place.Works, Place.Sump], c.Main.Samples.Select(s => s.Zone).Distinct());
    }
    [Fact] public void AWreckCanSlideOverTheLineAndABurstCannotUndoAFinish()
    {
        var sim = Bench.Sim("t-works", 2); float L = sim.Course.LapLength; var c = sim.Put(0, L - 12, lap: 3); sim.Put(1, 300); c.State = CraftState.Wrecked; c.Hull = 0; c.StateTime = 0; var l = sim.Go(6); Assert.True(c.Finished); Assert.Equal(CraftState.Finished, c.State); Assert.False(Any(l, Ev.Rejoined)); Assert.Equal(1, sim.Results()[0].Place); Assert.Equal(0, sim.Results()[0].Craft);
        sim = Bench.Sim("t-works", 2); c = sim.Put(0, L - 12, lap: 3); sim.Put(1, 300); c.State = CraftState.Spinning; c.StateTime = 0; sim.Go(1); Assert.True(c.Finished); Assert.Equal(0, c.SpinAngle);
    }
    [Fact] public void TiesShareThePlaceAndThePoints()
    {
        var sim = Bench.Sim("stacks1", 4); float L = sim.Course.LapLength; for (int i = 0; i < 4; i++) sim.Put(i, L - (i < 2 ? 10 : 60), i * 4 - 6, lap: 3); sim.Go(3, (_, _) => new CraftInput { Accel = 1 }); var r = sim.Results(); Assert.Equal([1, 1, 3, 3], r.Select(x => x.Place)); Assert.Equal([15, 15, 10, 10], r.Select(x => x.Points));
    }
    [Fact] public void TwoOnOneTickAreSplitByTheInstantTheyCross()
    {
        var sim = Bench.Sim("stacks1"); float L = sim.Course.LapLength; sim.Put(0, L - 3.0f, -5, lap: 3); sim.Put(1, L - 2.7f, 5, lap: 3); sim.Go(1, (_, _) => new CraftInput { Accel = 1 }); var r = sim.Results(); Assert.Equal((1, 0), (r[0].Craft, r[1].Craft)); Assert.True(r[1].Time - r[0].Time is > .001f and < Tuning.Dt); Assert.Equal((1, 2), (r[0].Place, r[1].Place));
    }
    static float ResetAfter(RaceSim sim, int i, Func<int, CraftInput, CraftInput> hands, float limit = 6)
    { float t0 = sim.Clock; var l = sim.Go(limit, hands, () => sim.Events.Exists(e => e.Kind == Ev.Reset && e.A == i)); return l.Any(x => x.e.Kind == Ev.Reset && x.e.A == i) ? sim.Clock - t0 : 99; }
    [Fact] public void StuckAndLostCraftAreBackWithinTwoSeconds()
    {
        // Held still, off the bottom of a jump, far out at sea, and flat out the wrong way.
        var sim = Bench.Sim("sump1", 1); var rock = sim.Course.Obstacles[0]; var c = sim.Put(0, 300); float wait = 0; for (int t = 0; t < 180 && !sim.Events.Exists(e => e.Kind == Ev.Reset); t++) { c.Pos = new(rock.Pos.X, c.Pos.Y, rock.Pos.Z + 1); c.Vel = default; sim.Tick([new CraftInput { Accel = 1 }]); wait += Tuning.Dt; } Assert.InRange(wait, .5f, 2);
        sim = Bench.Sim("t-gaps", 1); sim.Put(0, 758, speed: .1f); Assert.InRange(ResetAfter(sim, 0, (_, _) => new CraftInput { Accel = .3f }), .2f, 2.5f);
        sim = Bench.Sim("sump1", 1); c = sim.Put(0, 1700, 58 + 30); c.Fwd = sim.Course.Main.At(1700).Right; c.Vel = c.Fwd * 60; Assert.InRange(ResetAfter(sim, 0, (_, _) => new CraftInput { Accel = 1 }), .5f, 2.1f);
        foreach (float v in new[] { .1f, 1 }) { sim = Bench.Sim("stacks1", 1); c = sim.Put(0, 4400); c.Fwd = -c.Fwd; c.Vel = c.Fwd * sim.TopSpeed * v; Assert.InRange(ResetAfter(sim, 0, (_, _) => new CraftInput { Accel = 1 }), .5f, 2.1f); Assert.True(Vector3.Dot(c.Fwd, sim.Course.Main.At(c.S).Fwd) > .9f); }
    }
    [Fact] public void ACraftPutBackBeforeAJumpCanClearIt()
    {
        foreach (var id in CourseLibrary.Ids.Concat(TestCourses.Ids)) foreach (var cls in Enum.GetValues<SpeedClass>())
            {
                var c = TestCourses.Get(id); int i = Array.FindIndex(c.Main.Samples, s => s.Kind == SurfaceKind.Gap); if (i < 0) continue; float s = i * c.Main.SampleStep;
                var sim = Bench.Sim(id, 1, cls); sim.Put(0, s - 4, speed: .1f); var l = sim.Go(20, null, () => sim.Craft[0].Progress > s + 120); int n = l.Count(x => x.e.Kind == Ev.Reset); Assert.True(sim.Craft[0].Progress > s + 120 && n <= 1, $"{id} {cls}: {n} resets");
            }
    }

    // ---------------------------------------------------------------- inputs and small fields
    [Fact] public void BrokenAndOutsizeInputsAreMadeSafe()
    {
        float n = float.NaN, inf = float.PositiveInfinity; CraftInput[] bad = [new() { Steer = n, Accel = n, Brake = n, AirLeft = n, AirRight = n }, new() { Steer = inf, Accel = inf, Brake = -inf, AirLeft = inf, AirRight = -inf }, new() { Steer = -9e9f, Accel = 50, Brake = -50, AirLeft = 40, AirRight = -40 }];
        foreach (var id in new[] { "stacks1", "sump1" })
        {
            var sim = Bench.Sim(id, 4); sim.Go(3); for (int t = 0; t < 120; t++) sim.Tick([bad[0], bad[1], bad[2], new CraftInput { Accel = 1 }]); sim.Go(3);
            foreach (var c in sim.Craft) { Assert.True(float.IsFinite(c.Pos.LengthSquared() + c.Vel.LengthSquared() + c.Steer + c.S + c.Lat + c.Fwd.Length()) && double.IsFinite(c.Progress), $"{id} craft {c.Index}"); Assert.True(c.Speed > 20); }
        }
        // Pressing twice as hard must not work twice as well.
        float Stop(float brake) { var sim = Bench.Sim("stacks1", 1); var c = sim.Put(0, 3800); sim.Go(.5f, (_, _) => new CraftInput { Brake = brake }); return c.Speed; } Assert.Equal(Stop(1), Stop(30));
    }
    [Fact] public void TheLastOneLeftInAnEliminationWinsIt()
    {
        var sim = Bench.Sim("stacks1", 2, mode: RaceMode.Elimination, laps: 5); float L = sim.Course.LapLength; sim.Put(0, L - 40); sim.Put(1, L - 200); var l = sim.Go(5); Assert.Contains(l, x => x.e.Kind == Ev.Eliminated && x.e.A == 1); Assert.True(sim.Over); var r = sim.Results(); Assert.Equal((0, 1, true), (r[0].Craft, r[0].Place, r[0].Finished)); Assert.False(r[1].Finished);
        // Alone there is nobody to outlast, so the laps have to be driven.
        sim = Bench.Sim("stacks1", 1, mode: RaceMode.Elimination, laps: 5); sim.Go(3); Assert.False(sim.Over);
    }
    [Fact] public void AnEliminatedHolderGroundsTheChargeAndGoesQuiet()
    {
        var sim = Bench.Sim("t-works", 3, mode: RaceMode.Elimination, laps: 5); float L = sim.Course.LapLength; sim.Put(0, L - 40); sim.Put(1, L - 100); var c = sim.Put(2, L - 300); c.Charge(); var l = sim.Go(2, (i, x) => x with { Shield = i == 2 }); Assert.Contains(l, x => x.e.Kind == Ev.Eliminated && x.e.A == 2); Assert.Contains(l, x => x.e.Kind == Ev.ChargeGrounded && x.e.A == 2); Assert.False(c.Charged || c.ShieldUp || c.TurboOn);
    }
    [Fact] public void EstimatedTimesFollowThePlaces()
    {
        // The race stops while a slow craft leads a quick one that joined the queue late.
        var sim = Bench.Sim("stacks1", 4); float L = sim.Course.LapLength; sim.Put(0, L - 10, lap: 3); sim.Go(1); sim.Put(1, 3000, lap: 3); sim.Put(2, 2900, lap: 3); sim.Put(3, 100, lap: 1); sim.Go(1); var r = sim.Results(); for (int i = 1; i < r.Length; i++) Assert.True(r[i].Time >= r[i - 1].Time, $"{r[i - 1].Time} then {r[i].Time}");
    }
    [Theory] [InlineData(1)] [InlineData(2)]
    public void AShortJumpOffADeckEndsOnTheSeaNotUnderIt(int deck)
    {
        // Far too slow for the jump. There is open water below, so it costs time, not a rescue.
        var sim = Bench.Sim("sump3", 1, SpeedClass.Overdue); var c = sim.Put(0, 100); var r = sim.Course.Routes[deck]; var f = r.At(285); c.RouteId = deck; c.S = 285; c.Lat = 0; c.Fwd = f.Fwd; c.Up = f.Up; c.Pos = f.Pos + f.Up * Tuning.HoverHeight; c.Vel = f.Fwd * 45; c.Speed = c.ForwardSpeed = 45; float low = 0;
        var log = new List<Ev>(); var inp = new CraftInput[1]; var p = new CruisePilot();
        for (int t = 0; t < 420; t++) { inp[0] = p.Think(sim, c); sim.Tick(inp); foreach (var e in sim.Events) log.Add(e.Kind); low = MathF.Min(low, c.Pos.Y - sim.Water!.Height(c.Pos.X, c.Pos.Z, sim.Time)); }
        Assert.DoesNotContain(Ev.Reset, log); Assert.Contains(Ev.Landed, log); Assert.True(low > -1.5f, $"{low:F1} m under the water"); Assert.True(c.Speed > 40);
    }
    [Fact] public void AllWreckedTogetherAllComeBack()
    {
        foreach (var id in new[] { "stacks1", "works2", "sump2" }) { var sim = Bench.Sim(id, 8); sim.Go(8); foreach (var c in sim.Craft) { c.State = CraftState.Wrecked; c.StateTime = 0; c.Hull = 0; } var l = sim.Go(6); Assert.Equal(8, l.Count(x => x.e.Kind == Ev.Rejoined)); Assert.DoesNotContain(l, x => x.e.Kind == Ev.Reset); Assert.All(sim.Craft, c => Assert.True(c.State == CraftState.Racing && c.Speed > 20)); }
    }
    [Fact] public void ASlamInTheAirLandsAndASlamAcrossTheLineCounts()
    {
        var sim = Bench.Sim("sump1"); var c = sim.Put(0, 300); c.Pos.Y += 12; sim.Go(.2f); Assert.True(c.Airborne); float y = c.Vel.Y; sim.Go(.05f, (i, x) => x with { Slam = i == 0 }); Assert.True(c.Vel.Y < y - 15); Assert.InRange(sim.Go(3).First(x => x.e.Kind == Ev.Landed && x.e.A == 0).t, 0, 99);
        sim = Bench.Sim("stacks1"); float L = sim.Course.LapLength; var a = sim.Put(0, L - 60); var b = sim.Put(1, 40, lap: 2); a.TryLoad(PadKind.Hound); Assert.Equal(1, sim.HoundTarget(a)); Assert.True(Any(sim.Go(3, (i, x) => x with { Fire = i == 0 }), Ev.RocketHit)); Assert.Equal(75, b.Hull);
    }
    [Fact] public void ARocketFollowsItsTargetDownASideRoad()
    {
        var c = TestCourses.Get("t-gaps"); var sim = Bench.Sim("t-gaps"); var r = c.Routes[1]; var a = sim.Put(0, r.MainStart - 60); var b = sim.Put(1, r.MainStart); float s = r.JoinIn + 30; var f = r.At(s); b.RouteId = 1; b.S = s; b.Pos = f.Pos + f.Up * Tuning.HoverHeight; b.Fwd = f.Fwd; b.Vel = f.Fwd * 60; b.Progress = r.ToMain(s); a.TryLoad(PadKind.Hound);
        var l = sim.Go(4.5f, (i, x) => x with { Fire = i == 0 }, () => sim.Events.Exists(e => e.Kind is Ev.RocketHit or Ev.RocketExpired)); Assert.True(Any(l, Ev.Fired)); Assert.True(float.IsFinite(b.Pos.LengthSquared())); Assert.True(l.Exists(x => x.e.Kind is Ev.RocketHit), string.Join(", ", l.Select(z => $"{z.t:F2} {z.e.Kind} {z.e.A} {z.e.B} {z.e.Value}")));
    }
}
