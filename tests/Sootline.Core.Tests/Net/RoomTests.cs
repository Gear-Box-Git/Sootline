using System.Net;
using System.Text;
using Sootline.Net;
using Xunit;
using Xunit.Abstractions;
namespace Sootline.Core.Tests;

/// <summary>Finding, joining and running a room on made-up networks, and once on real sockets.</summary>
public class RoomTests(ITestOutputHelper log)
{
    static readonly IPEndPoint StunA = new(IPAddress.Parse("198.51.100.1"), 3478), StunB = new(IPAddress.Parse("198.51.100.2"), 3478);
    /// <summary>A few machines in one house or in several, moved on together sixty times a second.</summary>
    sealed class Party9
    {
        public readonly FakeNet Net; public HostRoom Host = null!; public readonly List<GuestRoom> Guests = []; public readonly List<LanFinder> Finders = []; readonly List<FakeNet.Sock> _stun = []; IPilot[]? _field; HostRace? _was; readonly Dictionary<GuestRoom, (GuestRace race, IPilot[] hands)> _hands = []; readonly byte[] _buf = new byte[4096];
        public HashSet<GuestRoom> NeverLoads = [], Deaf = [];
        public Party9(double delay = .01, double loss = 0) { Net = new(3) { Delay = delay, Loss = loss, Double = loss }; Host = new(Net.Open("192.168.1.10", 47624), "1.1", new("Ann", "seven", "yard"), 0); }
        public Party9(FakeNet net) { Net = net; }
        public void Stun() { _stun.Add(Net.Open("198.51.100.1", 3478)); _stun.Add(Net.Open("198.51.100.2", 3478)); }
        public GuestRoom Join(string ip, string name, string pilot = "vex", ushort? key = null, string game = "1.1", ulong who = 0, int port = 5000) { var g = new GuestRoom(Net.Open(ip, port), game, new(IPAddress.Parse("192.168.1.10"), 47624), key ?? Host.Key, new(name, pilot, ""), Net.Now, who); Guests.Add(g); return g; }
        public void Run(double seconds) => Until(() => false, seconds, false);
        public void Until(Func<bool> done, double most = 20, bool must = true)
        {
            for (double end = Net.Now + most; Net.Now < end;)
            {
                if (done()) return; Net.Run(Net.Now + 1 / 60.0); double now = Net.Now;
                foreach (var s in _stun) while (s.Receive(_buf, out var from) is >= 20 and var n) { var a = new byte[32]; a[0] = 1; a[1] = 1; a[3] = 12; _buf.AsSpan(4, 16).CopyTo(a.AsSpan(4)); a[21] = 0x20; a[23] = 8; a[25] = 1; int p = from.Port ^ 0x2112; a[26] = (byte)(p >> 8); a[27] = (byte)p; var ip = from.Address.GetAddressBytes(); byte[] c = [0x21, 0x12, 0xA4, 0x42]; for (int i = 0; i < 4; i++) a[28 + i] = (byte)(ip[i] ^ c[i]); s.Send(a, from); }
                foreach (var f in Finders) f.Update(now);
                if (Host != null)
                {
                    Host.Update(now); if (Host.Race is { } r)
                    {
                        if (r != _was) { _was = r; _field = Rivals.Field(r.Sim, Difficulty.Normal); Host.Ask("loaded", Host.RaceId.ToString()); }
                        if (Host.Go) { var inp = new CraftInput[r.Sim.Craft.Length]; foreach (var c in r.Sim.Craft) inp[c.Index] = ((c.Player > 0 && !c.Finished ? r.Remote(c.Player) : null) ?? _field![c.Index].Think(r.Sim, c)).Rounded(); r.Sim.Tick(inp); r.Ticked(inp); }
                        Host.SendRace(now);
                    }
                }
                foreach (var g in Guests)
                {
                    if (Deaf.Contains(g)) continue; g.Update(now); if (g.Race is not { } r) continue; if (!_hands.TryGetValue(g, out var h) || h.race != r) { _hands[g] = h = (r, Rivals.Field(r.Shown, Difficulty.Normal)); if (!NeverLoads.Contains(g)) g.Ask("loaded", g.RaceId.ToString()); } if (NeverLoads.Contains(g)) continue;
                    for (int k = r.Clock(1 / 60.0, g.Trip); k > 0; k--) { r.Rewind(null); var me = g.Seat < 0 ? null : r.Shown.Craft.FirstOrDefault(c => c.Player == g.Seat); if (!r.Step(me == null ? default : h.hands[me.Index].Think(r.Shown, me))) break; } g.SendRace(now);
                }
            }
            if (must) Assert.Fail("It did not happen in time.");
        }
        public void In(int people) => Until(() => Guests.All(g => g.Standing == Standing.In && g.State.People.Count == people) && Host.State.People.Count == people);
        public void Ready(params GuestRoom[] who) { Host.Ask("ready", on: true); foreach (var g in who) g.Ask("ready", on: true); }
    }

    [Fact]
    public void AGameOnTheSameNetworkIsFoundWithoutAnAddress()
    {
        var p = new Party9(); var find = new LanFinder(p.Net.Open("192.168.1.20", 6000), "1.1", () => [IPAddress.Broadcast]); var old = new LanFinder(p.Net.Open("192.168.1.21", 6000), "1.0", () => [IPAddress.Broadcast]); p.Finders.AddRange([find, old]); p.Run(.5);
        var g = Assert.Single(find.Games); Assert.Equal(("Ann", 1, 8, false, true), (g.Host, g.Players, g.Most, g.Racing, g.Same)); Assert.Equal(p.Host.Key, g.Key); Assert.False(Assert.Single(old.Games).Same);
        p.Guests.Add(new GuestRoom(p.Net.Open("192.168.1.20", 6001), "1.1", g.At, g.Key, new("Bob", "vex", ""), p.Net.Now)); p.In(2); p.Run(1.5); Assert.Equal(2, find.Games[0].Players);
        p.Host.Dispose(); p.Host = null!; p.Until(() => p.Guests[0].Standing == Standing.Out); Assert.Equal(Refusal.Closed, p.Guests[0].Why); p.Until(() => find.Games.Count == 0, 6);
    }
    [Fact]
    public void AStrangerGetsNoAnswerToTheSearch()
    {
        var p = new Party9(); var far = p.Net.Open("203.0.113.5", 6000); var io = Wire.Start(new(), Packet.Find); io.Put(new byte[LanFinder.AskSize]); far.Send(io.Bytes, new(IPAddress.Parse("192.168.1.10"), 47624)); var near = p.Net.Open("192.168.1.44", 6000); io = Wire.Start(new(), Packet.Find); near.Send(io.Bytes, new(IPAddress.Parse("192.168.1.10"), 47624)); p.Run(.5); Assert.Empty(far.In); Assert.Empty(near.In);
    }

    /// <summary>Two races and a duel with nine hundred lost letters in between: everyone always reads the same table and the same debts.</summary>
    [Theory, InlineData(.01, 0), InlineData(.06, .08)]
    public void AWholeNightStaysInStep(double delay, double loss)
    {
        var p = new Party9(delay, loss); var bob = p.Join("192.168.1.11", "Bob", "seven"); var ann = p.Join("192.168.1.12", "ann", "seven"); p.In(3); Assert.Equal(["Ann", "Bob", "ann 2"], p.Host.State.People.Select(m => m.Name).OrderBy(n => n)); Assert.Equal(3, p.Host.State.People.Select(m => m.Pilot).Distinct().Count());
        bob.Ask("pilot", "seven"); p.Run(.5); Assert.NotEqual("seven", bob.Mine!.Pilot); bob.Ask("pilot", "quill"); p.Until(() => ann.State.People.Any(m => m.Pilot == "quill")); p.Host.Rule(r => { r.Course = "stacks1"; r.Laps = 1; });
        for (int race = 1; race <= 2; race++)
        {
            Assert.True(p.Host.Start()); p.Until(() => p.Host.Race?.Tick > 700, 40); foreach (var g in p.Guests) { Assert.Equal(8, g.Config!.Entrants.Length); Assert.True(g.Race!.Known > 600); Assert.Equal(0, g.Race.Repairs); Assert.True(g.Seat >= 0); Assert.NotNull(g.Night!.Live); }
            p.Host.Finish(p.Host.Race!.Sim.Results()); p.Until(() => p.Guests.All(g => g.State.Phase == RoomPhase.Results && g.State.Races == race));
            foreach (var g in p.Guests) { Assert.Null(g.Race); Assert.Equal(p.Host.State.Last!.Rows, g.State.Last!.Rows); Assert.Equal(p.Host.Night!.Table.Table(), g.Night!.Table.Table()); Assert.Equal(p.Host.Night.Book.Debts.Select(d => (d.From, d.To, d.Marks)), g.Night.Book.Debts.Select(d => (d.From, d.To, d.Marks))); }
            p.Ready([.. p.Guests]); if (race == 1) { p.Until(() => p.Guests.All(g => g.State.Phase == RoomPhase.Lobby)); p.Host.Night.Book.Set("net.bob", "net.ann 2", 4); continue; }
            p.Until(() => p.Guests.All(g => g.State.Phase == RoomPhase.Backing)); Assert.Equal(("net.ann 2", "net.bob"), (bob.Night!.Duel!.Owed, bob.Night.Duel.Debtor)); p.Host.Ask("bet", "net.bob"); bob.Ask("ready", on: true); ann.Ask("ready", on: true);
            p.Until(() => p.Host.Race?.Tick > 400, 40); Assert.Equal(-1, p.Host.Race!.Sim.Craft.Max(c => c.Player == p.Host.Seat ? c.Index : -1)); Assert.All(p.Guests, g => Assert.True(g.Race!.Known > 300)); p.Host.FinishDuel(1); p.Until(() => bob.State.Phase == RoomPhase.Spoils);
            Assert.False(bob.State.Duel!.Settled); string want = bob.Night!.Spoils("net.ann 2")[0].Id; ann.Ask("part", want); p.Run(.5); Assert.False(p.Host.State.Duel!.Settled); bob.Ask("part", want); p.Until(() => ann.State.Duel is { Settled: true }); Assert.Equal(want, ann.State.Duel!.Part); Assert.Equal(["Ann"], ann.State.Duel.Right); Assert.Contains(ann.Night!.Loadout("net.bob"), x => x.Id == want);
            p.Ready([.. p.Guests]); p.Until(() => p.Guests.All(g => g.State.Phase == RoomPhase.Lobby));
        }
    }
    [Fact]
    public void ALatecomerWatchesAndALeaverComesBackToTheirCraft()
    {
        var p = new Party9(); var bob = p.Join("192.168.1.11", "Bob", who: 77); p.In(2); p.Host.Start(); p.Until(() => p.Host.Race?.Tick > 300, 40); int seat = bob.Seat;
        var cy = p.Join("192.168.1.12", "Cy"); p.Until(() => cy.Race?.Known > 300); Assert.Equal(-1, cy.Seat); Assert.Equal(cy.Race!.Truth.Craft[0].Pos, cy.Race.Truth.Craft[0].Pos);
        p.Guests.Remove(bob); p.Run(16); Assert.Equal(2, p.Host.State.People.Count); Assert.Null(p.Host.Race!.Remote(seat)); Assert.Null(p.Host.State.People.Find(m => m.Name == "Bob"));
        var back = p.Join("192.168.1.11", "Bob", who: 77, port: 5001); p.Until(() => back.Race != null && p.Host.Race.Tick - back.Race.Known < 20, 20); Assert.Equal(seat, back.Seat); p.Run(1); Assert.NotNull(p.Host.Race.Remote(seat));
        // Cut off and back at once, before the host noticed: the new line takes over the place.
        var again = p.Join("192.168.1.11", "Bob", who: 77, port: 5002); p.Guests.Remove(back); p.Until(() => again.Standing == Standing.In); Assert.Equal(3, p.Host.State.People.Count); Assert.Equal(seat, again.Seat);
        p.Host.GiveUp(); p.Until(() => cy.State.Phase == RoomPhase.Lobby && cy.Race == null); Assert.True(p.Host.Start()); p.Until(() => cy.Race != null); Assert.True(cy.Seat >= 0);
    }
    [Fact]
    public void ASlowMachineIsWaitedForButNotForever()
    {
        var p = new Party9(); var bob = p.Join("192.168.1.11", "Bob"); var cy = p.Join("192.168.1.12", "Cy"); p.In(3); p.NeverLoads.Add(cy); p.Host.Start(); p.Run(20); Assert.False(p.Host.Go); p.Until(() => p.Host.Go, 30); p.Until(() => bob.Race?.Known > 100);
        p.Deaf.Add(cy); p.Until(() => bob.State.People.Count == 2, 95); bob.Leave(); p.Until(() => p.Host.State.People.Count == 1, 1); Assert.False(p.Host.CanStart);
    }
    [Fact]
    public void TheDoorIsKept()
    {
        var p = new Party9(); var bad = p.Join("203.0.113.9", "Eve", key: (ushort)(p.Host.Key ^ 1)); p.Until(() => bad.Standing == Standing.Out); Assert.Equal(Refusal.Key, bad.Why); var none = p.Join("203.0.113.9", "Eve", key: 0, port: 5001); p.Until(() => none.Standing == Standing.Out); Assert.Equal(Refusal.Key, none.Why);
        for (int i = 0; i < 9; i++) p.Join("203.0.113.9", "Eve", key: (ushort)(p.Host.Key ^ 2), port: 5100 + i); p.Run(1); var right = p.Join("203.0.113.9", "Eve", port: 5200); p.Run(3); Assert.Equal(Standing.Calling, right.Standing); p.Guests.Clear();
        var old = p.Join("192.168.1.30", "Old", game: "1.0"); p.Until(() => old.Standing == Standing.Out); Assert.Equal((Refusal.Version, "1.1"), (old.Why, old.HostVersion)); p.Guests.Clear();
        var typed = p.Join("192.168.1.31", "Typed", key: 0, who: 5); p.In(2); p.Host.Remove(typed.Me); p.Until(() => typed.Standing == Standing.Out); Assert.Equal(Refusal.Removed, typed.Why); var back = p.Join("192.168.1.31", "Typed", who: 5, port: 5009); p.Until(() => back.Standing == Standing.Out); Assert.Equal(Refusal.Removed, back.Why); p.Guests.Clear();
        for (int i = 0; i < 7; i++) p.Join($"192.168.1.{40 + i}", "Lou"); p.In(8); var ninth = p.Join("192.168.1.60", "Lou"); p.Until(() => ninth.Standing == Standing.Out); Assert.Equal(Refusal.Full, ninth.Why); Assert.Equal(8, p.Host.State.People.Select(m => m.Name).Distinct().Count());
    }
    [Fact]
    public void NonsenseDoesNoHarm()
    {
        var p = new Party9(); var bob = p.Join("192.168.1.11", "Bob"); p.In(2); var evil = p.Net.Open("192.168.1.66", 99); var r = new Random(5); var hostAt = new IPEndPoint(IPAddress.Parse("192.168.1.10"), 47624);
        for (int i = 0; i < 4000; i++) { var b = new byte[r.Next(0, 700)]; r.NextBytes(b); if (b.Length > 3) { b[0] = 7; b[1] = 0x5C; b[2] = (byte)r.Next(0, 10); } evil.Send(b, i % 2 == 0 ? hostAt : new(IPAddress.Parse("192.168.1.11"), 5000)); if (i % 200 == 0) p.Run(.02); } p.Run(1); Assert.Equal(Standing.In, bob.Standing); Assert.Equal(2, p.Host.State.People.Count);
        foreach (var (w, t) in new[] { ("pilot", "nobody"), ("paint", new string('x', 900)), ("bet", "?"), ("part", "?"), ("loaded", "x"), ("", ""), ("ready", "") }) bob.Ask(w, t); p.Run(1); Assert.Equal(Standing.In, bob.Standing);
        p.Host.Start(); p.Until(() => bob.Race != null); p.Host.State.Night = p.Host.Night!.Save(); var good = p.Host.State.Pack(); Assert.NotNull(RoomState.Unpack(good, out _, out _)); int survived = 0;
        for (int i = 0; i < 3000; i++) { var b = (byte[])good.Clone(); for (int k = r.Next(1, 4); k > 0; k--) b[r.Next(b.Length)] = (byte)"0123456789-\"{}[],:.enultrfs "[r.Next(28)]; if (RoomState.Unpack(b, out _, out var race) != null) { survived++; if (race != null) _ = new RaceSim(race); } } log.WriteLine($"{survived} of 3000 damaged letters still made sense, {good.Length} bytes each");
        Assert.Null(RoomState.Unpack("null"u8, out _, out _)); Assert.Null(RoomState.Unpack("{}"u8, out _, out _)); Assert.Null(RoomState.Unpack(Encoding.UTF8.GetBytes("{\"People\":null}"), out _, out _));
    }

    // ---------------------------------------------------------------- over the internet
    static (Party9 p, FakeNet.Router home, FakeNet.Router away) Houses(bool hostShifts = false, bool guestShifts = false)
    {
        var net = new FakeNet(8) { Delay = .03 }; var home = new FakeNet.Router(IPAddress.Parse("203.0.113.10"), hostShifts); var away = new FakeNet.Router(IPAddress.Parse("203.0.113.20"), guestShifts); net.Put(IPAddress.Parse("192.168.1.10"), home); net.Put(IPAddress.Parse("192.168.7.7"), away); var p = new Party9(net); p.Stun(); p.Host = new(net.Open("192.168.1.10", 47624), "1.1", new("Ann", "seven", ""), 0); return (p, home, away);
    }
    static GuestRoom Dial(Party9 p, JoinCode c) { var g = new GuestRoom(p.Net.Open("192.168.7.7", 5000), "1.1", c.EndPoint, c.Key, new("Bob", "vex", ""), p.Net.Now, 0, [StunA, StunB]); p.Guests.Add(g); return g; }
    [Fact]
    public void WithAnOpenedPortTheCodeIsEnough()
    {
        var (p, home, _) = Houses(true, true); home.Fixed[47624] = new(IPAddress.Parse("192.168.1.10"), 47624); p.Host.OpenDoor(Task.FromResult<IPEndPoint?>(new(home.Outside, 47624)), [StunA, StunB]); p.Until(() => p.Host.Doorway.Door == Door.Open, 5); Assert.True(JoinCode.TryParse(p.Host.Doorway.Code!.Value.ToString().ToLowerInvariant().Replace("-", " "), out var c)); Assert.Equal(p.Host.Key, c.Key); Dial(p, c); p.In(2);
    }
    [Fact]
    public void AClosedRouterLetsAFriendInOnceTheHostWritesFirst()
    {
        var (p, _, _) = Houses(); p.Host.OpenDoor(Task.FromResult<IPEndPoint?>(null), [StunA, StunB]); p.Until(() => p.Host.Doorway.Door == Door.Ajar, 5); var g = Dial(p, p.Host.Doorway.Code!.Value); p.Run(3); Assert.Null(g.MyCode); p.Run(2); Assert.Equal(Standing.Calling, g.Standing); Assert.NotNull(g.MyCode); Assert.False(g.Hopeless);
        Assert.False(p.Host.LetIn("nonsense")); Assert.False(p.Host.LetIn(p.Host.Doorway.Code!.Value.ToString())); Assert.True(p.Host.LetIn(g.MyCode!)); p.In(2); p.Host.Start(); p.Until(() => g.Race?.Known > 200, 40);
    }
    [Fact]
    public void ARouterThatShiftsIsNamedAsTheReason()
    {
        var (p, _, _) = Houses(true); p.Host.OpenDoor(Task.FromResult<IPEndPoint?>(null), [StunA, StunB]); p.Until(() => p.Host.Doorway.Door == Door.Failed, 8); Assert.True(p.Host.Doorway.Shifting);
        var (q, _, _) = Houses(false, true); q.Host.OpenDoor(Task.FromResult<IPEndPoint?>(null), [StunA, StunB]); q.Until(() => q.Host.Doorway.Door == Door.Ajar, 5); var g = Dial(q, q.Host.Doorway.Code!.Value); q.Run(20); Assert.True(g.Hopeless); Assert.Null(g.MyCode);
        // A second router in front: the first one opened its port to nowhere.
        var (r, _, _) = Houses(); r.Host.OpenDoor(Task.FromResult<IPEndPoint?>(new(IPAddress.Parse("100.70.1.2"), 47624)), [StunA, StunB]); r.Until(() => r.Host.Doorway.Door == Door.Ajar, 5);
    }
    [Fact]
    public void CodesSurviveThePhoneAndCatchMistakes()
    {
        var r = new Random(2); int caught = 0, tried = 0; for (int i = 0; i < 500; i++)
        {
            var c = new JoinCode(new IPAddress(r.Next()), r.Next(1, 65536), (ushort)r.Next(65536)); string s = c.ToString(); Assert.Equal(16, s.Length); Assert.True(JoinCode.TryParse(" " + s.ToLowerInvariant().Replace('0', 'o').Replace('1', 'l') + " ", out var d)); Assert.Equal(c, d);
            var b = s.ToCharArray(); int k = r.Next(b.Length); if (b[k] == '-') continue; b[k] = b[k] == 'Z' ? '7' : 'Z'; tried++; if (!JoinCode.TryParse(new(b), out _)) caught++;
        }
        Assert.True(caught > tried * .94, $"{caught} of {tried}"); foreach (var bad in new[] { null, "", "ABC", "UUUU-UUUU-UUUUU", new string('0', 15) }) Assert.False(JoinCode.TryParse(bad, out _));
        Assert.True(JoinCode.TryAddress("192.168.1.20", out var at) && at.Port == 47624); Assert.True(JoinCode.TryAddress(" 10.0.0.2:5000", out at) && at.Port == 5000); foreach (var bad in new[] { "1", "1.2.3", "a.b.c.d", "1.2.3.4:0", "1.2.3.4:x", null }) Assert.False(JoinCode.TryAddress(bad, out _));
    }
    /// <summary>The same with real sockets on this machine: search, join, race.</summary>
    [Fact]
    public void RealSocketsFindEachOther()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); double Now() => w.Elapsed.TotalSeconds; using var host = new HostRoom(UdpDatagrams.ForHost(), "test", new("Ann", "seven", ""), Now()); using var find = new LanFinder(new UdpDatagrams(), "test", () => [IPAddress.Loopback]); GuestRoom? g = null; int ticks = 0;
        while (Now() < 15 && !(g?.Race?.Known > 60))
        {
            host.Update(Now()); find.Update(Now()); g?.Update(Now()); if (g == null && find.Games.FirstOrDefault(x => x.Key == host.Key) is { } f) g = new(new UdpDatagrams(), "test", f.At, f.Key, new("Bob", "vex", ""), Now()); if (host.CanStart) host.Start();
            if (host.Race is { } r) { host.Ask("loaded", host.RaceId.ToString()); if (g?.Race != null && ticks == 0) g.Ask("loaded", g.RaceId.ToString()); if (host.Go) { ticks++; var inp = new CraftInput[8]; r.Sim.Tick(inp); r.Ticked(inp); } host.SendRace(Now()); if (g?.Race is { } q) { for (int k = q.Clock(.016, g.Trip); k > 0; k--) { q.Rewind(null); if (!q.Step(default)) break; } g.SendRace(Now()); } }
            Thread.Sleep(8);
        }
        g?.Dispose(); Assert.True(g?.Race?.Known > 60);
    }
}
