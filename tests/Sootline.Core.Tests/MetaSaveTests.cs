using System.Text;
using System.Text.Json.Nodes;
using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class MetaSaveTests
{
    /// <summary>Files in memory. FailAt cuts the power at that many writes, renames or deletes from now, tearing a write in half.</summary>
    sealed class Disk : ISaveFiles
    {
        public Dictionary<string, byte[]> F = []; public int FailAt = -1; public int Ops; public string Locked = "";
        bool Cut() { Ops++; return FailAt >= 0 && FailAt-- == 0; }
        public byte[]? Read(string n) => n == Locked ? throw new IOException("in use") : F.TryGetValue(n, out var b) ? (byte[])b.Clone() : null;
        public void WriteFlushed(string n, byte[] d) { if (Cut()) { F[n] = d[..(d.Length / 2)]; throw new IOException("power cut"); } F[n] = d; }
        public void Rename(string a, string b) { if (Cut()) throw new IOException("power cut"); F[b] = F[a]; F.Remove(a); }
        public void Delete(string n) { if (Cut()) throw new IOException("power cut"); F.Remove(n); }
        public IEnumerable<string> List(string p) => F.Keys.Where(k => k.StartsWith(p)).Order().ToList();
        public void Break(string n) => F[n][F[n].Length / 2] ^= 0x15;
    }
    static ProfileSave P(int scrap) => new() { Name = "Zoë \"07\"", Garage = new() { Scrap = scrap } };
    static (Disk d, SaveStore s) New(int saves) { var d = new Disk(); var s = new SaveStore(d); for (int i = 1; i <= saves; i++) Assert.True(s.SaveProfile(1, P(i)).Ok); return (d, s); }

    [Fact] public void EverythingComesBack()
    {
        var p = P(77); p.Grudges.Set("vex", 4, MarkKind.Hound, "You hit her."); p.Grudges.AddScar("seven", "vex", MarkKind.Slam, .5f); p.Garage.Owned.Add("main.vex"); p.Garage.TryFit("main.vex"); p.Duel = new() { Rival = "vex", CourseId = "stacks1", Event = 1, SevenStake = "main.vex" }; p.Part = new() { Rival = "doc", PartId = "coil.doc" }; p.Events["3"] = new() { Misses = 2, Rows = [new() { Id = "seven", Craft = 5, Place = 2, Points = 24 }] }; p.BestTimes["stacks1/Rated"] = 171.25f; p.Totals["Wins"] = 3;
        var s = new SaveStore(new Disk()); s.SaveProfile(2, p); var r = s.LoadProfile(2); Assert.Equal(LoadStatus.Ok, r.Status); var q = r.Value!;
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(p, SaveJson.Default.ProfileSave), System.Text.Json.JsonSerializer.Serialize(q, SaveJson.Default.ProfileSave)); Assert.Equal("main.vex", q.Garage.Fit(PartSlot.Main).Id); Assert.Equal(LoadStatus.Missing, s.LoadProfile(1).Status);
    }
    [Fact] public void DamagedSaveFallsBackToTheNewestGoodBackup()
    {
        var (d, s) = New(5); d.Break("profile1.json"); var r = s.LoadProfile(1); Assert.Equal((LoadStatus.Restored, 4), (r.Status, r.Value!.Garage.Scrap)); Assert.Contains("restored", r.Message);
        d.Break("profile1.bak1"); Assert.Equal(3, s.LoadProfile(1).Value!.Garage.Scrap); d.F["profile1.bak2"] = []; Assert.Equal(2, s.LoadProfile(1).Value!.Garage.Scrap); d.F["profile1.bak3"] = Encoding.UTF8.GetBytes("{}"); r = s.LoadProfile(1); Assert.Equal(LoadStatus.Lost, r.Status); Assert.Null(r.Value);
    }
    [Fact] public void ALockedSaveIsNotADamagedOne()
    {
        var (d, s) = New(5); var before = d.F.ToDictionary(); d.Locked = "profile1.json"; Assert.Equal(LoadStatus.Busy, s.LoadProfile(1).Status); Assert.False(s.SaveProfile(1, P(9)).Ok); Assert.Equal(before, d.F);
        d.Locked = "profile1.bak2"; Assert.Equal((LoadStatus.Ok, 5), (s.LoadProfile(1).Status, s.LoadProfile(1).Value!.Garage.Scrap)); d.Locked = ""; Assert.Equal(5, s.LoadProfile(1).Value!.Garage.Scrap);
    }
    [Fact] public void DeletingSaysWhenItCould() { var (d, s) = New(2); d.FailAt = 0; Assert.False(s.DeleteProfile(1).Ok); Assert.True(s.DeleteProfile(1).Ok); Assert.Empty(d.F); }
    [Fact] public void EveryFlippedByteIsNoticed()
    {
        var (d, s) = New(2); var good = d.F["profile1.json"]; for (int i = 0; i < good.Length; i++) { var b = (byte[])good.Clone(); b[i] ^= 1; d.F["profile1.json"] = b; var r = s.LoadProfile(1); Assert.NotNull(r.Value); Assert.True(r.Value!.Garage.Scrap == 1 && r.Status == LoadStatus.Restored || r.Value.Garage.Scrap == 2, $"byte {i}"); }
    }
    [Fact] public void DamagedFilesNeverPushGoodBackupsOut()
    {
        var (d, s) = New(4); d.Break("profile1.json"); s.SaveProfile(1, P(9)); Assert.Equal(9, s.LoadProfile(1).Value!.Garage.Scrap); Assert.True(d.F.ContainsKey("profile1.damaged")); d.Break("profile1.json"); Assert.Equal(3, s.LoadProfile(1).Value!.Garage.Scrap);
    }
    [Theory] [InlineData(1)] [InlineData(3)] [InlineData(6)]
    public void PowerCutsAtAnyMomentKeepTheOldOrTheNewSave(int before)
    {
        for (int cut = 0; ; cut++)
        {
            var (d, s) = New(before); d.FailAt = cut; int ops = d.Ops; bool ok = s.SaveProfile(1, P(before + 1)).Ok; d.FailAt = -1; if (ok) { Assert.True(d.Ops - ops >= 3); break; }
            var r = s.LoadProfile(1); Assert.NotNull(r.Value); Assert.InRange(r.Value!.Garage.Scrap, before, before + 1);
            // The next save after the crash works and wins.
            Assert.True(s.SaveProfile(1, P(100)).Ok); Assert.Equal((LoadStatus.Ok, 100), (s.LoadProfile(1).Status, s.LoadProfile(1).Value!.Garage.Scrap)); d.Break("profile1.json"); Assert.InRange(s.LoadProfile(1).Value!.Garage.Scrap, before, before + 1);
        }
    }
    [Fact] public void OldVersionsAreMigratedAndNewerOnesLeftAlone()
    {
        var d = new Disk(); var s = new SaveStore(d); s.SaveProfile(1, P(50)); // v1 on disk
        SaveKind<ProfileSave> V(int v, params (int, Func<JsonObject, JsonObject>)[] m) => SaveStore.ProfileKind with { Version = v, Migrations = m.ToDictionary(x => x.Item1, x => x.Item2) };
        var v3 = V(3, (1, o => { o["garage"]!["scrap"] = (int)o["garage"]!["scrap"]! * 2; return o; }), (2, o => { o["name"] = "Moved"; return o; })); var r = s.Load(v3, "profile1"); Assert.Equal((LoadStatus.Ok, 100, "Moved"), (r.Status, r.Value!.Garage.Scrap, r.Value.Name));
        Assert.Equal(LoadStatus.Lost, s.Load(V(3, (2, o => o)), "profile1").Status); // a gap in the chain is an error, not a guess
        s.Save(v3, "profile1", r.Value); Assert.Equal(LoadStatus.TooNew, s.LoadProfile(1).Status); var bytes = d.F["profile1.json"]; Assert.False(s.SaveProfile(1, P(1)).Ok); Assert.Equal(bytes, d.F["profile1.json"]);
    }
    [Fact] public void NonsenseIsBroughtBackInsideTheRules()
    {
        var p = P(-5); p.Grudges.Rivals["vex"].Score = 99; p.Grudges.Rivals["ghost"] = new(); p.Grudges.Rivals.Remove("nan"); p.Garage.Owned.AddRange(["main.vex", "main.vex", "gone.part", "main.yard"]); p.Garage.Fitted["Main"] = "wing.broad"; p.Garage.Paint = "invisible"; p.Events["99"] = new(); p.Duel = new() { Rival = "nobody" }; p.Part = new() { PartId = "gone" }; p.Garage.Paints.Clear(); p.Courses = null!;
        var s = new SaveStore(new Disk()); s.SaveProfile(1, p); var q = s.LoadProfile(1).Value!; Assert.Equal(5, q.Grudges.Score("vex")); Assert.Equal(7, q.Grudges.Rivals.Count); Assert.Equal(["main.vex"], q.Garage.Owned); Assert.Equal("main.yard", q.Garage.Fit(PartSlot.Main).Id); Assert.Equal((0, "yard"), (q.Garage.Scrap, q.Garage.Paint)); Assert.Empty(q.Events); Assert.Null(q.Duel); Assert.Null(q.Part); Assert.Contains("stacks1", q.Courses);
    }
    [Fact] public void ABrokenDuelOrTableInASaveCannotStopTheSeason()
    {
        var p = P(50); p.Duel = new() { Rival = "vex", CourseId = "gone", Event = 3, RivalStake = "gone.part", SevenStake = "gone.too", Reason = null! };
        p.Events["1"] = new() { Done = true, Misses = -4, Rows = [null!, new() { Id = null!, Place = 1 }, new() { Id = "seven", Craft = 5, Place = 2, Points = 12 }] }; p.Totals["Wins"] = -3; p.DuelRest = -2;
        var s = new SaveStore(new Disk()); s.SaveProfile(1, p); var q = s.LoadProfile(1).Value!; var c = new Campaign(q);
        Assert.Single(c.Table()); Assert.Equal(0, q.Events["1"].Misses); Assert.Equal((SeasonPlan.Get(3).CourseId, 0, 0), (q.Duel!.CourseId, q.DuelRest, q.Totals["Wins"]));
        c.BuildDuel(CourseLibrary.Get(q.Duel.CourseId), 1); ResultRow R(int i, string id, int place) => new(i, id, -1, place, 60 + place, 60, 1, false, true, 0, 0);
        var rep = c.CompleteDuel([R(0, "vex", 2), R(1, "seven", 1)]); Assert.Equal("main.vex", rep.PartWon); c.Decide(PartChoice.Fit); Assert.Equal("main.vex", c.Garage.Fit(PartSlot.Main).Id);
    }
    [Fact] public void ABrokenCrewCanStillPlay()
    {
        var c = new CrewsSave(); var a = c.Add("Friday", [("Ada", "vex"), ("Bo", "vex"), ("Cy", "nobody")]); a.Members[1].Name = null!; a.Members[2].Id = a.Members[0].Id;
        a.Book.Debts.AddRange([new() { From = "doc", To = "hob", Marks = 2, Stamp = 1 }, new() { From = "hob", To = "doc", Marks = 1, Stamp = 2 }, new() { From = "nan", To = "doc", Marks = 1, Stamp = 3 }, new() { From = "nan", To = "doc", Marks = 9, Stamp = 4 }]);
        var gap = c.Add("Holes", [("Di", "doc"), ("Ed", "hob"), ("Fay", "nan")]); gap.Members[0] = null!; var few = c.Add("Alone", [("Gus", "doc"), ("Hal", "hob")]); few.Members[1] = null!; c.NextId = 1;
        var s = new SaveStore(new Disk()); s.SaveCrews(c); var (q, st, _) = s.LoadCrews(); Assert.Equal((LoadStatus.Ok, 2), (st, q.Crews.Count));
        foreach (var crew in q.Crews) { var night = PartySession.ForCrew(crew, 3); Assert.Equal(8, night.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated).Entrants.Select(e => e.PilotId).Distinct().Count()); }
        var b = q.Crews[0].Book; Assert.Equal((0, 1, 3), (b.Owes("doc", "hob"), b.Owes("hob", "doc"), b.Owes("nan", "doc"))); Assert.Equal(2, b.Debts.Count);
        Assert.Equal(3, q.Add("New", [("Ida", "doc"), ("Jo", "hob")]) is { } n && q.Crews.Select(x => x.Id).Distinct().Count() == 3 ? 3 : 0);
    }
    [Fact] public void CrewsLiveApartFromSoloSaves()
    {
        var (d, s) = New(1); var solo = d.F["profile1.json"]; var c = new CrewsSave(); var crew = c.Add("Friday", [("Ada", "seven"), ("Bo", "vex")]); crew.Book.Set("crew1.2", "crew1.1", 2, "Bo hit Ada."); Assert.True(s.SaveCrews(c).Ok); Assert.Equal(solo, d.F["profile1.json"]);
        var (l, st, _) = s.LoadCrews(); Assert.Equal((LoadStatus.Ok, 2), (st, l.Crews[0].Book.Owes("crew1.2", "crew1.1"))); s.DeleteProfile(1); Assert.Equal(LoadStatus.Missing, s.LoadProfile(1).Status); Assert.Equal(LoadStatus.Ok, s.LoadCrews().status); d.Break("crews.json"); (l, st, _) = s.LoadCrews(); Assert.Equal(LoadStatus.Lost, st); Assert.Empty(l.Crews);
    }
    [Fact] public void RealFilesWork()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sootline-" + Guid.NewGuid().ToString("N"));
        try { var s = new SaveStore(new DiskFiles(dir)); for (int i = 1; i <= 6; i++) Assert.True(s.SaveProfile(1, P(i)).Ok); Assert.Equal(6, s.LoadProfile(1).Value!.Garage.Scrap); Assert.Equal(4, Directory.GetFiles(dir).Length); File.WriteAllText(Path.Combine(dir, "profile1.json"), "oops"); Assert.Equal((LoadStatus.Restored, 5), (s.LoadProfile(1).Status, s.LoadProfile(1).Value!.Garage.Scrap)); s.DeleteProfile(1); Assert.Empty(Directory.GetFiles(dir)); }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    static (Ghost g, RaceSim sim, List<(float t, System.Numerics.Vector3 p, System.Numerics.Vector3 f)> truth) Record()
    {
        var sim = new RaceSim(Modes.TimeTrial(CourseLibrary.Get("stacks1"), SpeedClass.Rated)); var rec = new GhostRecorder(0); var p = new CruisePilot(); var inp = new CraftInput[1]; var truth = new List<(float, System.Numerics.Vector3, System.Numerics.Vector3)>();
        while (!sim.Craft[0].Finished) { inp[0] = p.Think(sim, sim.Craft[0]); sim.Tick(inp); rec.Tick(sim); if (sim.Started) truth.Add((sim.Clock, sim.Craft[0].Pos, sim.Craft[0].Fwd)); Assert.True(sim.Clock < 400); } for (int i = 0; i < 6; i++) { sim.Tick(inp); rec.Tick(sim); }
        return (rec.Finish(sim)!, sim, truth);
    }
    [Fact] public void GhostsAreSmallAndFollowTheRun()
    {
        var (g, sim, truth) = Record(); var bytes = g.ToBytes(); Assert.True(bytes.Length < 60_000, $"{bytes.Length} bytes for {g.Time:0} s"); var h = Ghost.FromBytes(bytes)!; Assert.Equal((g.Count, g.Time, "stacks1"), (h.Count, h.Time, h.CourseId)); Assert.InRange(h.Count / h.Time, 19.5f, 20.5f);
        float worst = 0; foreach (var (t, pos, f) in truth) { if (!h.Sample(t, out var s)) continue; worst = MathF.Max(worst, System.Numerics.Vector3.Distance(s.Pos, pos)); Assert.True(System.Numerics.Vector3.Dot(s.Fwd, f) > .995f); } Assert.True(worst < .35f, $"{worst} m off");
        Assert.False(h.Sample(-1, out _)); Assert.False(h.Sample(9999, out _)); Assert.False(h.Sample(float.NaN, out _));
        for (int i = 0; i < bytes.Length; i += 997) { var b = (byte[])bytes.Clone(); b[i] ^= 0x40; Ghost.FromBytes(b); Ghost.FromBytes(bytes[..i]); } Assert.Null(Ghost.FromBytes([])); Assert.Null(Ghost.FromBytes([1, 2, 3]));
    }
    [Fact] public void OnlyABetterRunReplacesTheGhost()
    {
        var (g, _, _) = Record(); var d = new Disk(); var s = new SaveStore(d); var p = P(0); var c = CourseLibrary.Get("stacks1"); Ghost At(float t) => new() { CourseId = g.CourseId, Class = g.Class, LapLength = g.LapLength, Laps = g.Laps, Time = t, Samples = g.Samples };
        Assert.True(s.OfferGhost(1, At(100), c, p)); Assert.False(s.OfferGhost(1, At(100), c, p)); Assert.True(s.OfferGhost(1, At(99), c, p)); Assert.Equal(99, s.LoadGhost(1, c, SpeedClass.Rated, g.Laps)!.Time); Assert.Equal(99, p.BestTimes["stacks1/Rated"]);
        Assert.Null(s.LoadGhost(1, c, SpeedClass.Unsafe, g.Laps)); Assert.Null(s.LoadGhost(1, c, SpeedClass.Rated, g.Laps + 1)); d.Break(d.F.Keys.Single()); Assert.Null(s.LoadGhost(1, c, SpeedClass.Rated, g.Laps)); Assert.False(s.OfferGhost(1, At(120), c, p)); Assert.Equal(99, p.BestTimes["stacks1/Rated"]);
    }
}
