using Xunit;
namespace Sootline.Core.Tests;

/// <summary>The burning vents of the Stacks, and the short pushes that turbo pads, hits and vents give.</summary>
public class VentTests
{
    /// <summary>Runs a craft over the first vent, lat metres beside its middle, so that it arrives while the vent blows (or rests).</summary>
    static (RaceSim sim, Craft c, List<(float t, RaceEvent e)> l) Pass(float beside, bool blowing, bool shield = false, bool weapons = true)
    {
        var course = CourseLibrary.Get("stacks1"); int i = Array.FindIndex(course.Vents, v => v.Lat == 0); var v = course.Vents[i];
        var sim = new RaceSim(new RaceConfig { Course = course, Weapons = weapons, Countdown = 0, Entrants = [new Entrant { PilotId = "seven" }] });
        var c = sim.Put(0, v.S - 60, beside); for (int k = 0; k < 60 * 8 && !(blowing ? sim.VentIn(i, 60 / sim.TopSpeed) is < -.4f and > -.6f : sim.VentIn(i, 60 / sim.TopSpeed) is > 2 and < 2.2f); k++) { sim.Tick([default]); c = sim.Put(0, v.S - 60, beside); }
        c.TurboTank = 0; return (sim, c, sim.Go(1, (_, x) => x with { Shield = shield }, lane: _ => beside));
    }
    static bool Any(List<(float t, RaceEvent e)> l, Ev k) => l.Exists(x => x.e.Kind == k);

    [Fact] public void TheFlameSlowsAndBreaksNothing()
    {
        var (_, c, l) = Pass(0, true); Assert.Single(l, x => x.e.Kind == Ev.VentHit); Assert.Equal(-1, l.First(x => x.e.Kind == Ev.VentHit).e.A);
        Assert.Equal(c.HullCapacity, c.Hull); Assert.Equal(0, c.HitsTaken); Assert.False(Any(l, Ev.Surge));
    }
    [Fact] public void BesideTheFlameThereIsAPush()
    {
        var (sim, _, l) = Pass(7, true); Assert.True(Any(l, Ev.Surge)); Assert.False(Any(l, Ev.VentHit)); Assert.Equal(0, sim.Craft[0].TurboTank);
    }
    [Fact] public void AShieldTakesTheHeat() { var (_, c, l) = Pass(0, true, true); Assert.False(Any(l, Ev.VentHit)); Assert.True(c.ShieldTank < c.ShieldCapacity - Tuning.ShieldSlamCost); }
    [Fact] public void AVentAtRestDoesNothing() { foreach (float side in new[] { 0f, 7 }) { var (_, _, l) = Pass(side, false); Assert.False(Any(l, Ev.VentHit) || Any(l, Ev.Surge)); } }
    [Fact] public void WithoutWeaponsThereAreNoVents() { var (_, _, l) = Pass(0, true, false, false); Assert.False(Any(l, Ev.VentHit) || Any(l, Ev.VentBlow)); }
    [Fact] public void VentsStandOnClearRoadWithAWayRound()
    {
        foreach (var id in CourseLibrary.Ids)
        {
            var c = CourseLibrary.Get(id); Assert.Equal(c.Place == Place.Stacks, c.Vents.Length > 0);
            foreach (var v in c.Vents)
            {
                var f = c.Main.At(v.S); Assert.Equal(SurfaceKind.Road, f.Kind); Assert.True(MathF.Abs(v.Lat) + Tuning.VentRadius < f.Half, $"{id} {v.S}");
                // On one side at least a craft fits between flame and wall.
                Assert.True(f.Half + MathF.Abs(v.Lat) - Tuning.VentRadius > 2 * Tuning.CraftRadius, $"{id} {v.S}");
                Assert.DoesNotContain(c.Pads, p => p.Route == 0 && MathF.Abs(p.S - v.S) < 40);
            }
        }
    }
    [Fact] public void VentsAreSeenInTime()
    {
        // From 120 m back, over a second at full speed, neither a crest nor a bend may hide the glow.
        var bad = new List<string>();
        foreach (var c in CourseLibrary.Ids.Select(CourseLibrary.Get)) foreach (var v in c.Vents)
            {
                var from = c.Main.At(MathX.Wrap(v.S - 120, c.LapLength)); var to = c.Main.At(v.S); var a = from.Pos + from.Up * 4; var b = to.Pos + to.Right * v.Lat + to.Up * 2;
                for (float k = .05f; k < 1; k += .05f)
                {
                    var p = a + (b - a) * k; var f = c.Main.At(c.Main.Project(p, MathX.Wrap(v.S - 120 * (1 - k), c.LapLength))); var d = p - f.Pos;
                    if (System.Numerics.Vector3.Dot(d, f.Up) < .3f || MathF.Abs(System.Numerics.Vector3.Dot(d, f.Right)) > f.Half + 1) { bad.Add($"{c.Id} {v.S}"); break; }
                }
            }
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }
    [Fact] public void ALandedSlamPushesTheOneWhoSlammed()
    {
        var sim = Bench.Sim("stacks1"); var a = sim.Put(0, 3300, -3); sim.Put(1, 3300, 3); a.TurboTank = 0; var l = sim.Go(.5f, (i, x) => x with { Slam = i == 0 }, lane: i => i == 0 ? -3 : 3);
        Assert.Contains(l, x => x.e.Kind == Ev.Surge && x.e.A == 0); Assert.DoesNotContain(l, x => x.e.Kind == Ev.Surge && x.e.A == 1);
    }
}
