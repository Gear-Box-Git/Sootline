using System.Numerics;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class WaterTests
{
    static WaterField Field() => new(new WaterSpec());
    static float Peak(WaterField w, float from = -200, float to = 200) { float m = 0; for (float z = from; z < to; z += 1) m = MathF.Max(m, MathF.Abs(w.Grid(0, z))); return m; }
    /// <summary>Drives a straight pass along x = 0 as a craft does, then lets the water rest.</summary>
    static void Pass(WaterField w, float rest)
    {
        const float k = MathX.Tau / Tuning.RollerLength; int n = 0;
        for (float z = 250; z > -250; z -= 80 * Tuning.Dt)
        {
            w.StampWake(new(0, 1, z), new(0, 0, -80), -z * k, Tuning.Dt); if (n++ % 4 == 0) w.StampRoller(new(0, z), new(0, -1), -z * k, k, Tuning.RollerHeight[w.SwellLevel], 80 * Tuning.Dt * 4, Tuning.RollerTake); w.Step(Tuning.Dt);
        }
        for (float t = 0; t < rest; t += Tuning.Dt) w.Step(Tuning.Dt);
    }

    [Fact] public void WakesPersistAndBuildEachLap()
    {
        var w = Field(); var seen = new List<float>();
        for (int lap = 1; lap <= 3; lap++) { w.SetLeaderLap(lap); seen.Add(Peak(w)); for (int craft = 0; craft < 8; craft++) Pass(w, 0); for (int t = 0; t < 60 * 45; t++) w.Step(Tuning.Dt); }
        // What each lap finds: flat water, low hills, and hills taller than a craft is long.
        Assert.Equal(0, seen[0]); Assert.InRange(seen[1], 1.8f, 3.2f); Assert.InRange(seen[2], seen[1] * 1.35f, 5f);
    }
    [Fact] public void HillsStayLongAndSmoothHoweverManyPass()
    {
        var w = Field(); w.SetLeaderLap(3); for (int i = 0; i < 40; i++) Pass(w, 0); for (int t = 0; t < 60 * 60; t++) w.Step(Tuning.Dt);
        float steep = 0, low = 0, high = 0; for (float z = -150; z < 150; z += 1) { steep = MathF.Max(steep, MathF.Abs(w.Grid(0, z + 1) - w.Grid(0, z))); low = MathF.Min(low, w.Grid(0, z)); high = MathF.Max(high, w.Grid(0, z)); }
        Assert.InRange(high - low, 5f, 8.5f); Assert.True(steep < .3f, $"steepest {steep}");
        // As tall 20 m to the side, so it is a hill and not a hump under one craft.
        float side = 0; for (float z = -150; z < 150; z += 1) side = MathF.Max(side, w.Grid(20, z)); Assert.True(side > high * .7f, $"{side} beside {high}");
    }
    [Fact] public void WakeStaysWithinItsCaps()
    {
        var w = Field(); w.SetLeaderLap(9);
        for (int i = 0; i < 80; i++) Pass(w, .2f);
        for (int i = 0; i < 60 * 60; i++) w.Step(Tuning.Dt);
        Assert.InRange(Peak(w), 3f, Tuning.RollerHeight[^1] + Tuning.FreshCap);
        for (float x = -400; x < 400; x += 7) for (float z = -400; z < 400; z += 7) Assert.InRange(w.Height(x, z, 33) - w.BaseY, -Tuning.WaveCap, Tuning.WaveCap);
        Assert.All(w.Total, h => Assert.True(float.IsFinite(h)));
    }
    [Fact] public void AWallStandsWellAboveTheTallestHill()
    {
        float full = 0; for (float a = 0; a < Tuning.WallLife; a += .1f) full = MathF.Max(full, WaterField.WallAmp(new WaterField.Wall { Age = a }));
        Assert.True(full > Tuning.RollerHeight[^1] * 1.4f, $"wall {full}");
    }
    [Fact] public void TheLastSeaGrowsTowardTheFinishAndIsFlatAtTheSlipway()
    {
        var sim = RaceTests.Make(1, "haul"); var m = sim.Course.Main; float Top(float a, float b) { float t = 0; for (float s = a; s < b; s += 5) t = MathF.Max(t, sim.Water!.Grid(m.At(s).Pos.X, m.At(s).Pos.Z)); return t; }
        Assert.True(Top(28890, 28930) < .3f); Assert.True(Top(29300, 30300) < 2); Assert.InRange(Top(34300, 36700), 3, 5);
        sim.Water!.Reset(); Assert.InRange(Top(34300, 36700), 3, 5);
    }
    [Fact] public void FreshWakeSettlesSoTheLeaderMeetsCalmerWater()
    {
        var sim = RaceTests.Make(1, "sumptest"); var p = new CruisePilot(); var inp = new CraftInput[8]; double lead = 0, tail = 0;
        for (int t = 0; t < 60 * 170 && !sim.Over; t++)
        {
            foreach (var c in sim.Craft) inp[c.Index] = p.Think(sim, c);
            sim.Tick(inp); if (sim.Clock < 5) continue;
            float G(int o) { var c = sim.Craft[sim.Order[o]]; return MathF.Pow(sim.Water!.Grid(c.Pos.X, c.Pos.Z), 2); }
            lead += G(0); tail += (G(5) + G(6) + G(7)) / 3;
        }
        Assert.InRange(Math.Sqrt(lead / tail), .6, .98);
    }

    [Fact] public void ARaceOnWaterStaysControlled()
    {
        var sim = RaceTests.Make(2, "sumptest"); var p = new CruisePilot(); var inp = new CraftInput[8];
        var leaps = new int[4]; var air = new float[4]; var good = new int[4]; int resets = 0; var vy = new float[8]; var hush = new int[8]; float worst = 0;
        for (int t = 0; t < 60 * 400 && !sim.Over; t++)
        {
            foreach (var c in sim.Craft) { inp[c.Index] = p.Think(sim, c); vy[c.Index] = c.Vel.Y; }
            sim.Tick(inp);
            foreach (var e in sim.Events)
            {
                if (e.Kind == Ev.Reset) resets++;
                if (e.Kind == Ev.Landed) { int l = Math.Clamp(sim.Craft[e.A].Lap, 1, 3); leaps[l]++; air[l] += e.Value; if (e.Value is >= .35f and <= 1.3f) good[l]++; }
                if (e.Kind is Ev.Bump or Ev.WallHit) { hush[e.A] = t + 20; if (e.B >= 0) hush[e.B] = t + 20; }
            }
            foreach (var c in sim.Craft)
            {
                Assert.True(float.IsFinite(c.Pos.X + c.Pos.Y + c.Pos.Z + c.Vel.LengthSquared()));
                if (t > hush[c.Index]) worst = MathF.Max(worst, MathF.Abs(c.Vel.Y - vy[c.Index]) / Tuning.Dt);
            }
        }
        Assert.All(sim.Results(), r => Assert.True(r.Finished)); Assert.Equal(0, resets);
        // At this speed every hill throws the craft from lap 2 on, so the growth shows in the time spent in the air.
        // Lap 1 stays down, lap 2 hops, lap 3 leaps from most hills of the lap and lands from nearly all within 1.3 s.
        Assert.True(leaps[1] <= 8 * 3, $"lap 1 leaps {leaps[1]}"); Assert.True(leaps[2] > leaps[1] && leaps[3] > leaps[2] && air[3] > air[2] * 1.4f, $"leaps {leaps[1]} {leaps[2]} {leaps[3]}, air {air[1]:F0} {air[2]:F0} {air[3]:F0}"); Assert.InRange(leaps[3], 8 * 20, 8 * 36); Assert.True(good[3] > leaps[3] * .85f, $"{good[3]} of {leaps[3]}");
        Assert.True(worst < 150, $"worst vertical acceleration {worst}");
    }

    static (RaceSim sim, List<RaceEvent> ev) WallRun(float gapFirst, float gapSecond, int ticks, out float firstMin, out float secondMin, out float secondAir, bool protectFirst = false)
    {
        var sim = RaceTests.Make(1, "sumptest", 3); var inp = new CraftInput[3]; var all = new List<RaceEvent>();
        while (!sim.Started) sim.Tick(inp);
        float[] at = [400, 400 - gapFirst, 400 - gapSecond];
        foreach (var c in sim.Craft)
        {
            var f = sim.Course.Main.At(at[c.Index]); c.Pos = f.Pos + Vector3.UnitY * (sim.Water!.Height(f.Pos.X, f.Pos.Z, sim.Time) + Tuning.HoverHeight);
            c.Fwd = f.Fwd; c.Vel = f.Fwd * 78; c.S = at[c.Index]; c.Lat = 0; c.Progress = c.S; c.Lap = 1; c.Speed = 78;
        }
        if (protectFirst) sim.Craft[1].Protect = 5;
        firstMin = secondMin = 99; secondAir = 0; var p = new CruisePilot();
        for (int t = 0; t < ticks; t++)
        {
            // Straight ahead on one line, so all three meet the same water.
            foreach (var c in sim.Craft) { var f = sim.Course.Main.At(c.S + 40); var to = f.Pos - c.Pos; inp[c.Index] = new CraftInput { Accel = 1, Steer = Math.Clamp(Vector3.Dot(Vector3.Normalize(to), c.Right) * 3, -1, 1) }; }
            inp[0].Slam = t == 2; sim.Tick(inp); all.AddRange(sim.Events);
            firstMin = MathF.Min(firstMin, sim.Craft[1].ForwardSpeed); secondMin = MathF.Min(secondMin, sim.Craft[2].ForwardSpeed); secondAir = MathF.Max(secondAir, sim.Craft[2].AirTime);
        }
        return (sim, all);
    }
    [Fact] public void AWallStopsOneRivalThenBecomesARamp()
    {
        var (sim, ev) = WallRun(45, 95, 150, out var first, out var second, out var air);
        var hits = ev.Where(e => e.Kind == Ev.WaterWallHit).ToList();
        Assert.Single(hits); Assert.Equal(0, hits[0].A); Assert.Equal(1, hits[0].B);
        Assert.True(first < 48, $"first slowed to {first}"); Assert.True(second > 66, $"second slowed to {second}");
        Assert.InRange(air, .45f, 1.7f);
        Assert.Contains(ev, e => e.Kind == Ev.Launched && e.A == 2);
    }
    [Fact] public void AWallNeverStopsItsMakerAndAlwaysFades()
    {
        var (sim, ev) = WallRun(45, 95, 60 * 4 + 10, out _, out _, out _);
        Assert.DoesNotContain(ev, e => e.Kind == Ev.WaterWallHit && e.B == 0); Assert.Empty(sim.Water!.Walls);
    }
    [Fact] public void AProtectedRivalRidesOverAndLeavesTheWallStanding()
    {
        var (_, ev) = WallRun(45, 95, 110, out _, out _, out _, true);
        Assert.Equal(2, Assert.Single(ev, e => e.Kind == Ev.WaterWallHit).B);
    }
    [Fact] public void SameInputsGiveTheSameWater()
    {
        var a = RaceTests.Make(9, "sumptest"); var b = RaceTests.Make(9, "sumptest"); RaceTests.Run(a, 3600); RaceTests.Run(b, 3600);
        Assert.True(a.Water!.Total.AsSpan().SequenceEqual(b.Water!.Total)); Assert.Equal(a.Craft[4].Pos, b.Craft[4].Pos);
    }
    [Fact] public void TheWholeCourseLiesInsideTheField()
    {
        foreach (var id in CourseLibrary.Ids)
        {
            var c = CourseLibrary.Get(id); if (c.Water == null) continue;
            foreach (var r in c.Routes) foreach (var s in r.Samples) if (s.Kind == SurfaceKind.Water)
                Assert.True(MathF.Max(MathF.Abs(s.Pos.X - c.Water.Centre.X), MathF.Abs(s.Pos.Z - c.Water.Centre.Y)) + s.Half + 40 < c.Water.Size / 2, id);
        }
    }
}
