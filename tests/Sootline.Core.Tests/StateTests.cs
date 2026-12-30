using System.Reflection;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

/// <summary>Copying, looking ahead and repairing a running race. Network play stands on these.</summary>
public class StateTests
{
    static RaceSim Sim(string course, RaceMode mode = RaceMode.Race) => new(new RaceConfig { Course = TestCourses.Get(course), Seed = 5, Laps = 3, Mode = mode, Entrants = [.. Pilots.All.Select((p, i) => new Entrant { PilotId = p.Id, Player = i < 3 ? i : -1 })] });
    sealed class Field(RaceSim sim)
    {
        readonly IPilot[] _p = Rivals.Field(sim, Difficulty.Normal);
        public CraftInput[] Next() { var a = new CraftInput[_p.Length]; for (int i = 0; i < a.Length; i++) { a[i] = _p[i].Think(sim, sim.Craft[i]).Rounded(); if (i < 3) { a[i].Fire |= sim.Craft[i].ShotCount > 1; a[i].Slam |= sim.Time % 5 < .1f; } } return a; }
    }

    [Theory, InlineData("t-works", RaceMode.Race), InlineData("t-sump", RaceMode.Race), InlineData("t-haul", RaceMode.Race), InlineData("t-works", RaceMode.Elimination)]
    public void ACopyIsTheSameRaceAndStaysIt(string course, RaceMode mode)
    {
        var sim = Sim(course, mode); var field = new Field(sim); RaceSim? copy = null; int rockets = 0;
        for (int t = 0; t < 60 * 110 && !sim.Over; t++)
        {
            sim.Tick(field.Next()); rockets = Math.Max(rockets, sim.Rockets.Count); if (t % 251 != 0) continue;
            copy ??= sim.Ahead(); copy.CopyFrom(sim); Assert.Null(RestartTests.Differ(sim, copy, "sim", []));
            if (sim.Rockets.Count > 0) Assert.NotSame(sim.Rockets[0], copy.Rockets[0]);
        }
        Assert.True(rockets > 0);
    }

    [Fact] public void LookingAheadIsRightAndTouchesNothing()
    {
        var sim = Sim("t-works"); var field = new Field(sim); var ahead = sim.Ahead(); var next = new Queue<System.Numerics.Vector3>();
        for (int t = 0; t < 60 * 60; t++)
        {
            var i = field.Next();
            if (t % 97 == 0) { ahead.CopyFrom(sim); ahead.Tick(i); next.Enqueue(ahead.Craft[2].Pos); for (int k = 0; k < 10; k++) ahead.Tick(i); }
            sim.Tick(i); if (next.TryDequeue(out var p)) Assert.Equal(sim.Craft[2].Pos, p);
        }
    }

    /// <summary>Every changing field of a craft and a rocket goes through Sync, whatever its value.</summary>
    [Fact] public void NoFieldIsForgotten()
    {
        var sim = Sim("t-works"); var rng = new Random(3);
        void Try(object a, object b, Action<object, StateIo> sync)
        {
            const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; var io = new StateIo();
            foreach (var f in a.GetType().GetFields(All).Where(f => !f.IsInitOnly && !f.Name.Contains("k__BackingField") || f.Name.Contains("ShotCount")))
            {
                object? v = f.FieldType switch { var t when t == typeof(float) => (float)rng.NextDouble() + 1, var t when t == typeof(double) => rng.NextDouble() + 1, var t when t == typeof(int) => rng.Next(1, 3), var t when t == typeof(bool) => !(bool)f.GetValue(a)!, var t when t == typeof(System.Numerics.Vector3) => new System.Numerics.Vector3(rng.NextSingle()), var t when t == typeof(CraftState) => CraftState.Spinning, var t when t == typeof(PadKind) => PadKind.Hound, var t when t == typeof(CraftInput) => new CraftInput { Steer = 1, Fire = true, AirRight = 1 }, _ => throw new Exception($"{f.Name} has a type this test does not know") };
                f.SetValue(a, v); sync(a, io.Write()); sync(b, io.Again()); Assert.True(Equals(v, f.GetValue(b)), $"{a.GetType().Name}.{f.Name} is not in Sync");
            }
        }
        Try(sim.Craft[0], sim.Craft[1], (o, io) => ((Craft)o).Sync(io)); Try(new Rocket(8), new Rocket(8), (o, io) => ((Rocket)o).Sync(io));
    }

    [Theory, InlineData("t-works"), InlineData("t-sump")] public void PartsRepairARaceThatDrifted(string course)
    {
        var sim = Sim(course); var field = new Field(sim); var other = new RaceSim(sim.Config); var io = new StateIo(); int part = 0, changed = 0;
        for (int t = 0; t < 60 * 80; t++)
        {
            var i = field.Next(); sim.Tick(i); other.Tick(i);
            if (t % 60 == 30) other.Craft[t / 60 % 8].Vel += new System.Numerics.Vector3(.4f, 0, .3f); // a nudge the host knows nothing of
            sim.SyncPart(io.Write(), part); if (other.ReadPart(io.Bytes.ToArray(), part)) changed++; part = (part + 1) % sim.Parts;
        }
        Assert.True(changed > 20); foreach (var c in sim.Craft) Assert.True(System.Numerics.Vector3.Distance(c.Pos, other.Craft[c.Index].Pos) < 1.5f, $"{c.PilotId} is {System.Numerics.Vector3.Distance(c.Pos, other.Craft[c.Index].Pos)} m off");
    }

    [Fact] public void EqualRacesNeedNoRepair()
    {
        var sim = Sim("t-sump"); var field = new Field(sim); var other = new RaceSim(sim.Config); var io = new StateIo(); int changed = 0;
        for (int t = 0; t < 60 * 60; t++) { var i = field.Next(); sim.Tick(i); other.Tick(i); for (int p = 0; p < sim.Parts; p++) { sim.SyncPart(io.Write(), p); if (other.ReadPart(io.Bytes.ToArray(), p)) changed++; } }
        Assert.Equal(0, changed);
    }

    [Fact] public void NonsenseChangesNothing()
    {
        var sim = Sim("t-sump"); var field = new Field(sim); for (int t = 0; t < 2000; t++) sim.Tick(field.Next()); var twin = sim.Ahead(); var rng = new Random(8); var io = new StateIo(); int refused = 0;
        for (int k = 0; k < 4000; k++)
        {
            int p = rng.Next(sim.Parts); sim.SyncPart(io.Write(), p); var d = io.Bytes.ToArray();
            if (k % 3 == 0) d = d[..rng.Next(d.Length)]; else if (k % 3 == 1) rng.NextBytes(d); else for (int j = 0; j < 4; j++) d[rng.Next(d.Length)] ^= (byte)(1 << rng.Next(8));
            if (!sim.ReadPart(d, p)) { refused++; if (k % 50 == 0) Assert.Null(RestartTests.Differ(sim, twin, "sim", [])); } else sim.CopyFrom(twin);
            sim.Tick(field.Next()); sim.CopyFrom(twin);
        }
        Assert.True(refused > 1000);
    }
    [Fact] public void SixBytesHoldAnInput()
    {
        var io = new StateIo(); var rng = new Random(1);
        for (int k = 0; k < 5000; k++)
        {
            var i = new CraftInput { Steer = rng.NextSingle() * 2.2f - 1.1f, Accel = rng.NextSingle(), Brake = rng.NextSingle(), AirLeft = rng.NextSingle(), AirRight = rng.NextSingle(), Fire = k % 2 == 0, Slam = k % 3 == 0, Shield = k % 5 == 0, Turbo = k % 7 == 0, LookBack = k % 4 == 0 }.Rounded();
            i.Sync(io.Write()); Assert.Equal(6, io.Length); var o = new CraftInput(); o.Sync(io.Again()); Assert.Equal(i, o); Assert.Equal(i, o.Rounded());
        }
        Assert.Equal(0, new CraftInput().Rounded().Steer); Assert.Equal(0, new CraftInput { Steer = float.NaN, Accel = float.NaN }.Rounded().Steer);
    }
}
