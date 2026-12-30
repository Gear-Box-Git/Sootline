using System.Net;
using System.Numerics;
using Sootline.Net;
using Xunit;
using Xunit.Abstractions;
namespace Sootline.Core.Tests;

/// <summary>Whole races on several made-up machines, with the delay and loss of real lines.</summary>
public class RaceSyncTests(ITestOutputHelper log)
{
    sealed class Machine
    {
        public required Link Up, Down; public required FakeNet.Sock Far, Near; public required GuestRace Race; public required IPilot[] Hands; public required int Seat; public double Fps = 60, Next; public Action<RaceSim>? Drift; public readonly List<float> Own = [], Others = []; public int Stalls, Frames; public readonly List<RaceEvent> Told = []; public readonly List<RaceEvent> Real = [];
    }
    sealed class World
    {
        public readonly FakeNet Net; public readonly RaceSim Sim; public readonly HostRace Host; public readonly List<Machine> Guests = []; readonly IPilot[] _field; readonly FakeNet.Sock _host; public readonly List<Vector3[]> Trail = [[]]; public readonly List<RaceEvent> Real = []; readonly byte[] _buf = new byte[4096]; public int Drove;
        public World(string course, int guests, double delay, double jitter, double loss, int watchers = 0, RaceMode mode = RaceMode.Race, int seed = 4)
        {
            Net = new(seed) { Delay = delay, Jitter = jitter, Loss = loss, Double = loss / 2 }; int n = 8; var cfg = new RaceConfig { Course = TestCourses.Get(course), Seed = 21, Laps = 2, Mode = mode, Entrants = [.. Pilots.All.Take(n).Select((p, i) => new Entrant { PilotId = p.Id, Player = i <= guests ? i : -1 })] };
            Sim = new(cfg); Host = new(Sim, 7); _field = Rivals.Field(Sim, Difficulty.Normal); _host = Net.Open("10.0.0.1", 47624);
            for (int g = 1; g <= guests + watchers; g++)
            {
                var far = Net.Open($"10.0.0.{g + 1}", 5000); int seat = g <= guests ? g : -1; var race = new GuestRace(cfg, 7, seat); ulong t = (ulong)g * 977;
                var m = new Machine { Far = far, Near = _host, Up = new(far, _host.At, t, 0), Down = new(_host, far.At, t, 0), Race = race, Hands = Rivals.Field(race.Shown, Difficulty.Hard), Seat = seat, Fps = g == 2 ? 31 : g == 3 ? 144 : 60 }; Guests.Add(m); Host.Seat(m, seat);
            }
        }
        double _next; public Func<Machine, int, CraftInput, CraftInput>? Edit; public Func<Machine, bool> Silent = _ => false;
        public void Run(double seconds)
        {
            var inp = new CraftInput[Sim.Craft.Length];
            for (double end = Net.Now + seconds; Net.Now < end;)
            {
                Net.Run(Net.Now + .001); double now = Net.Now;
                if (now >= _next)
                {
                    _next += 1 / 60.0; for (int n; (n = _host.Receive(_buf, out var from)) >= 0;) Guests.First(g => g.Far.At.Equals(from)).Down.Take(_buf.AsSpan(0, n), from, now);
                    foreach (var g in Guests) while (g.Down.Flashes.TryDequeue(out var f)) Host.Take(g, f);
                    foreach (var c in Sim.Craft) { var i = c.Player > 0 ? Host.Remote(c.Player) : null; if (c.Player > 0 && i == null && Sim.Started) Drove++; inp[c.Index] = (i is { } r && !c.Finished ? r : _field[c.Index].Think(Sim, c)).Rounded(); }
                    Sim.Tick(inp); Host.Ticked(inp); Real.AddRange(Sim.Events); Trail.Add([.. Sim.Craft.Select(c => c.Pos)]); foreach (var g in Guests) { g.Down.Flash(Host.For(g), now); g.Down.Pump(now); } Host.Served();
                }
                foreach (var g in Guests)
                {
                    if (now < g.Next) continue; g.Next += 1 / g.Fps; g.Frames++; for (int n; (n = g.Far.Receive(_buf, out var from)) >= 0;) g.Up.Take(_buf.AsSpan(0, n), from, now); while (g.Up.Flashes.TryDequeue(out var f)) g.Race.Take(f); var r = g.Race;
                    for (int k = r.Clock(1 / g.Fps, g.Up.Trip); k > 0; k--)
                    {
                        r.Rewind(s => { g.Real.AddRange(s.Events); g.Drift?.Invoke(s); }); for (int c = 0; c < r.Jump.Length; c++) if (r.Now > 120 && r.Shown.Clock > 1) { var j = r.Jump[c].Length(); if (c == g.Seat) g.Own.Add(j); else g.Others.Add(j); }
                        var me = g.Seat >= 0 ? r.Shown.Craft[g.Seat] : null; var i = me == null ? default : g.Hands[g.Seat].Think(r.Shown, me); if (Edit != null) i = Edit(g, r.Now, i); if (!r.Step(i)) { g.Stalls++; break; } g.Told.AddRange(r.Events);
                    }
                    if (!Silent(g)) { g.Up.Flash(r.ForHost(), now); g.Up.Pump(now); }
                }
            }
        }
        public float Off(Machine g) => g.Race.Truth.Craft.Max(c => Vector3.Distance(c.Pos, Trail[g.Race.Known][c.Index]));
    }
    static float Share(List<float> l, float q) { l.Sort(); return l.Count == 0 ? 0 : l[(int)((l.Count - 1) * q)]; }
    void Report(World w, string name) { foreach (var g in w.Guests) log.WriteLine($"{name} seat {g.Seat}: known {g.Race.Known} now {g.Race.Now} host {w.Host.Tick}, trip {g.Up.Trip * 1000:0} ms, margin {w.Host.About(g).margin}, repairs {g.Race.Repairs}, own jump 99% {Share(g.Own, .99f):0.000} max {Share(g.Own, 1):0.0}, others 90% {Share(g.Others, .9f):0.00} 99% {Share(g.Others, .99f):0.00}, stalls {g.Stalls}/{g.Frames}, up {w.Net.BytesFrom[g.Far.At.Address.ToString()] / w.Net.Now / 1000:0.0} kB/s"); log.WriteLine($"host up {w.Net.BytesFrom["10.0.0.1"] / w.Net.Now / 1000:0.0} kB/s, computer drove {w.Drove}"); }

    [Theory, InlineData("t-works", 3, .002, .002, 0), InlineData("t-works", 3, .04, .015, .03), InlineData("t-sump", 7, .03, .01, .02), InlineData("t-sump", 2, .11, .04, .05)]
    public void EveryMachineSeesTheSameRace(string course, int guests, double delay, double jitter, double loss)
    {
        var w = new World(course, guests, delay, jitter, loss); w.Run(70); Report(w, course);
        foreach (var g in w.Guests)
        {
            Assert.True(g.Race.Known > w.Host.Tick - 60, "a guest fell behind"); Assert.Equal(0, w.Off(g)); Assert.Equal(0, g.Race.Repairs); Assert.True(g.Stalls < g.Frames / 50);
            Assert.InRange(w.Host.About(g).margin, -8, 12);
            // Their own craft answers at once and is hardly ever moved by news. Contact with others is the exception.
            Assert.True(Share(g.Own, .95f) < .35f, $"own craft jumps {Share(g.Own, .95f)} m");
        }
        Assert.True(w.Drove < 400);
    }
    [Fact] public void EveryDeedIsShownOnce()
    {
        var w = new World("t-works", 2, .04, .01, .02) { Edit = (g, t, i) => i with { Fire = t % 40 < 3, Slam = t % 300 < 4 } }; w.Run(70);
        foreach (var g in w.Guests) foreach (var k in new[] { Ev.Go, Ev.LapDone, Ev.RocketHit, Ev.SlamHit, Ev.Wrecked, Ev.Strike, Ev.Finished, Ev.Fired, Ev.Slammed, Ev.TurboOn, Ev.CountdownBeep })
            {
                int real = g.Real.Count(e => e.Kind == k), told = g.Told.Count(e => e.Kind == k); log.WriteLine($"{g.Seat} {k} {real} {told}"); int slack = k is Ev.Fired or Ev.Slammed or Ev.TurboOn ? 2 : 0; Assert.InRange(told, real - slack, real + slack);
            }
    }
    /// <summary>A processor that rounds differently: a hair every tick. The host's state keeps it in line.</summary>
    [Theory, InlineData("t-works"), InlineData("t-sump")] public void OtherRoundingIsRepaired(string course)
    {
        var w = new World(course, 2, .03, .01, .02); var r = new Random(4); foreach (var g in w.Guests) g.Drift = s => { foreach (var c in s.Craft) { c.Vel *= 1 + (r.NextSingle() - .5f) * 2e-5f; c.Pos.X += (r.NextSingle() - .5f) * 2e-4f; } };
        float worst = 0; for (int k = 0; k < 60; k++) { w.Run(1); foreach (var g in w.Guests) worst = Math.Max(worst, w.Off(g)); } Report(w, course); log.WriteLine($"worst {worst}"); Assert.True(w.Guests[0].Race.Repairs > 500); Assert.True(worst < .6f, $"{worst} m apart");
        foreach (var g in w.Guests) Assert.Equal(w.Real.Count(e => e.Kind is Ev.RocketHit or Ev.Wrecked or Ev.LapDone), g.Real.Count(e => e.Kind is Ev.RocketHit or Ev.Wrecked or Ev.LapDone));
    }
    [Fact] public void ASilentGuestIsDrivenByTheComputerAndComesBack()
    {
        var w = new World("t-works", 1, .03, .005, 0); w.Run(15); bool quiet = true; w.Silent = _ => quiet; w.Drove = 0; double at = w.Sim.Craft[1].Progress; w.Run(8); Assert.InRange(w.Drove, 380, 480); Assert.True(w.Sim.Craft[1].Progress - at > 300);
        quiet = false; w.Run(2); w.Drove = 0; w.Run(5); Assert.True(w.Drove < 5, $"{w.Drove}"); Assert.Equal(0, w.Off(w.Guests[0]));
    }
    [Fact] public void ALateGuestCatchesUp()
    {
        var w = new World("t-works", 2, .03, .005, .01); w.Guests[1].Next = 20; w.Run(24); var g = w.Guests[1]; Assert.True(g.Race.Known > w.Host.Tick - 20, $"{g.Race.Known} of {w.Host.Tick}"); Assert.Equal(0, w.Off(g));
    }
    [Fact] public void SomeoneWatchingSeesItSmoothly()
    {
        var w = new World("t-works", 1, .05, .02, .02, watchers: 1); w.Run(40); Report(w, "watch"); var g = w.Guests[1]; Assert.Equal(0, w.Off(g)); Assert.True(Share(g.Others, .9f) < .2f); Assert.True(g.Race.Now >= w.Host.Tick - 20);
    }
    [Fact] public void NonsenseFromTheNetIsIgnored()
    {
        var w = new World("t-sump", 1, .02, .005, 0); w.Run(8); var r = new Random(2); var g = w.Guests[0]; var good = w.Host.For(g).ToArray(); var mine = g.Race.ForHost().ToArray();
        for (int k = 0; k < 20000; k++) { var a = (byte[])good.Clone(); var b = (byte[])mine.Clone(); for (int j = 0; j < 5; j++) { b[r.Next(1, b.Length)] = (byte)r.Next(256); } w.Host.Take(g, b.AsSpan(0, r.Next(b.Length + 1))); if (k % 2 == 0) r.NextBytes(a); g.Race.Take(a.AsSpan(0, r.Next(a.Length + 1))); }
    }
}
