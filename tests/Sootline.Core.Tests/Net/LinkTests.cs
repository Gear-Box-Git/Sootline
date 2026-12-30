using System.Net;
using Sootline.Net;
using Xunit;
namespace Sootline.Core.Tests;

public class LinkTests
{
    /// <summary>A third of everything is lost, some comes twice and out of order. Letters still arrive once, whole and in order.</summary>
    [Fact]
    public void LettersArriveOnceAndInOrder()
    {
        var net = new FakeNet(5) { Delay = .04, Jitter = .06, Loss = .33, Double = .2 }; var a = net.Open("10.0.0.1", 1); var b = net.Open("10.0.0.2", 1); var la = new Link(a, b.At, 77, 0); var lb = new Link(b, a.At, 77, 0); var r = new Random(1); var sent = new List<byte[]>(); var got = new List<byte[]>(); var buf = new byte[4096]; int back = 0;
        for (int i = 0; i < 60; i++) { var l = new byte[i % 10 == 0 ? 20000 : r.Next(0, 1500)]; r.NextBytes(l); sent.Add(l); la.Post(l); lb.Post([(byte)i]); }
        while (net.Now < 60 && (got.Count < 60 || back < 60))
        {
            net.Run(net.Now + .016); double t = net.Now; for (int n; (n = a.Receive(buf, out var f)) >= 0;) la.Take(buf.AsSpan(0, n), f, t); for (int n; (n = b.Receive(buf, out var f)) >= 0;) lb.Take(buf.AsSpan(0, n), f, t);
            while (lb.Letters.TryDequeue(out var l)) got.Add(l); while (la.Letters.TryDequeue(out var l)) Assert.Equal(back++, l[0]); la.Pump(t); lb.Pump(t);
        }
        Assert.Equal(60, back); Assert.Equal(sent.Count, got.Count); for (int i = 0; i < 60; i++) Assert.Equal(sent[i], got[i]); Assert.InRange(la.Trip, .07, .25);
    }
    [Fact]
    public void WithoutTheSecretNobodySpeaksOnALine()
    {
        var net = new FakeNet(); var a = net.Open("10.0.0.1", 1); var b = net.Open("10.0.0.2", 1); var evil = net.Open("10.0.0.3", 1); var la = new Link(a, b.At, 77, 0); var fake = new Link(evil, a.At, 78, 0); fake.Post([1, 2, 3]); fake.Pump(1); net.Run(1); var buf = new byte[4096];
        int n = a.Receive(buf, out var from); Assert.True(n > 0); la.Take(buf.AsSpan(0, n), from, 1); Assert.Empty(la.Letters); Assert.Equal(b.At, la.To);
    }
}
public class PartyStateTests
{
    [Fact]
    public void ANightGoesOnWithOthersInTheirSeats()
    {
        var p = new PartySession([new("a", "Ann", "seven"), new("b", "Bob", "vex"), new("c", "Cy", "doc")], 5, null, PartySession.OverNetwork); var cfg = p.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); var sim = new RaceSim(cfg); p.FinishRace(sim.Results()); p.SkipDuel(); p.Book.Set("b", "a", 3); int points = p.Table.Entries["b"].Points;
        var same = PartySession.Load(p.Save()); Assert.Equal(p.Table.Table(), same.Table.Table()); Assert.Equal(p.BuildRace(cfg.Course, SpeedClass.Rated).Entrants.Select(e => e.PilotId), same.BuildRace(cfg.Course, SpeedClass.Rated).Entrants.Select(e => e.PilotId));
        var less = PartySession.Load(p.Save(), [new("a", "Ann", "seven"), new("c", "Cy", "doc")]); Assert.Equal(8, less.BuildRace(cfg.Course, SpeedClass.Rated).Entrants.Length); Assert.Equal(3, less.Book.Debts.First(d => d.From == "b" && d.To == "a").Marks);
        var back = PartySession.Load(less.Save(), [new("a", "Ann", "seven"), new("b", "Bob", "nan"), new("c", "Cy", "doc")]); Assert.Equal(points, back.Table.Entries["b"].Points); Assert.Equal("nan", back.PilotOf("b"));
        Assert.Throws<ArgumentException>(() => PartySession.Load(new() { Seats = [new("a", "A", "seven"), new("b", "B", "seven")] })); Assert.Throws<ArgumentException>(() => PartySession.Load(new() { Seats = [new("a", "A", "ghost"), new("b", "B", "vex")] }));
    }
}
