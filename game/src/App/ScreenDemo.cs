using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Opens any page with believable contents for --screen. Nothing is made up: a season is played by the computer through the real race code once and kept in user://canned.
/// </summary>
public static class ScreenDemo
{
    public static readonly string[] Names = ["net", "netlobby", "netcalling", "netresults", "netbacking", "netspoils", "boot", "firstrun", "title", "saves", "credits", "licences", "settings", "sound", "controls", "comfort", "driving", "hub", "event", "map", "table", "board", "parts", "shop", "paint", "part", "partdone", "results", "duel", "duelresult", "act1", "act2", "act3", "act4", "feuds", "allies", "balanced", "card", "quick", "duelsetup", "freeresults", "trial", "trialresult", "practice", "party", "join", "names", "typing", "night", "seats", "vote", "partyresults", "backing", "spoils", "spoilsdone", "nightend", "pause", "ask", "cover"];
    static readonly SaveStore Canned = new(new DiskFiles(ProjectSettings.GlobalizePath("user://canned")));

    static RaceSim Run(RaceConfig cfg, Action<RaceSim> each, float skill = -1)
    {
        var sim = new RaceSim(cfg); var field = skill >= 0 ? Rivals.Field(sim, skill, Difficulty.Normal, null, null) : Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[field.Length];
        while (!sim.Over && sim.Clock < 900) { for (int i = 0; i < inp.Length; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp); each(sim); } return sim;
    }
    static RaceOutcome Out(RaceSim s, Ghost? g = null) => new(RaceExit.Finished, s, s.Results(), g, new Dictionary<int, CraftLook>());
    static (RaceReport rep, RaceOutcome o) Next(Campaign c) { var e = c.Event(c.Current); var cfg = c.Build(e, CourseLibrary.Get(e.CourseId), c.NextSeed()); var w = c.Watch(cfg); var s = Run(cfg, w.Consume, e.RivalSkill); return (c.Complete(e, s.Results(), w, cfg), Out(s)); }
    /// <summary>A career that has reached this night.</summary>
    static Campaign Career(int night)
    {
        int slot = night <= 4 ? 1 : night <= 7 ? 2 : 3; if (Canned.LoadProfile(slot).Value is { } p) return new(p); var c = slot == 1 ? new Campaign(new ProfileSave()) : Career(slot == 2 ? 4 : 7); int turn = 0;
        while (c.Current < night) { if (c.Data.Duel is { } d) { var cfg = c.BuildDuel(CourseLibrary.Get(Modes.DuelCourse(d.CourseId)), c.NextSeed()); var w = c.Watch(cfg); var s = Run(cfg, w.Consume); c.CompleteDuel(s.Results(), w); if (c.Data.Part != null) c.Decide((PartChoice)(turn++ % 3)); } else Next(c); foreach (var x in c.Garage.Shop(c.Act).Where(x => x.Price * 2 < c.Garage.Scrap).Take(1).ToList()) { c.Garage.TryBuy(x.Id, c.Act); c.Garage.TryFit(x.Id); } }
        c.CollectPaints(); Canned.SaveProfile(slot, c.Data); return c;
    }
    internal static void WantDuel(Campaign c) { if (c.Data.Duel != null) return; var r = c.Data.Grudges.Rows()[0]; var g = c.Data.Grudges.Get(r.Rival); g.Score = Math.Max(4, g.Score); c.Data.Duel = new() { Rival = r.Rival, CourseId = "stacks2", Event = c.Current, RivalStake = c.Garage.RivalStake(r.Rival, c.Act), SevenStake = c.Garage.SevenStake(r.Rival), Reason = g.Reason }; }
    internal static void WantPart(Campaign c) { c.Data.Duel = null; if (c.Data.Part == null) { var who = Pilots.All.Skip(1).First(p => !c.HoldsPartOf(p.Id) && PartList.Signature(p.Id)!.Slot == PartSlot.Main || p.Id == "nan").Id; c.Data.Part = new() { Rival = who, PartId = PartList.Signature(who)!.Id }; } }

    static RaceMode _mode;
    static readonly JoinSeat[] Four = [new("vex", "yard", false, "", "Player 1"), new("hob", "yard", false, "", "Player 2"), new("seven", "yard", false, "", "Player 3"), new("nan", "yard", false, "", "Player 4")];
    static (RaceOutcome o, PartyGrudges live) Night(Front f, int people, bool duel)
    {
        var seats = Four.Take(people).ToArray(); var s = PartySession.Guests([.. seats.Select(x => x.Pilot)], 5); f.Night = new PartyNight(s, null, seats) { Course = "stacks2" }; PlayerInput.AssignDefaults(people); RaceOutcome o = null!; PartyGrudges g = null!;
        for (int i = 0; i < (duel ? 9 : 2); i++) { if (s.Duel != null) s.SkipDuel(); var cfg = s.BuildRace(CourseLibrary.Get("stacks2"), SpeedClass.Overdue, _mode, _mode == RaceMode.Elimination ? 0 : 1); g = s.Live!; o = Out(Run(cfg, g.Consume)); s.FinishRace(o.Rows!); f.Night.Races++; if (duel && s.Duel is { } d && f.Night.Seat(d.Owed) >= 0 && f.Night.Seat(d.Debtor) >= 0) break; } Party.DuelRoad = "stacks2"; return (o, g);
    }

    public static void Open(Front f, string name, LaunchArgs a)
    {
        var h = f.Host; int night = (int)a.Num("night", name is "part" or "partdone" or "results" or "card" ? 7 : 4); if (name is not ("title0" or "firstrun")) f.Use(Career(name is "feuds" or "allies" or "balanced" || name.StartsWith("end-") ? 7 : night)); var c = f.Career; void Page(Screen s) { f.Mood("yard"); h.Reset(new TitleScreen(f), s); }
        switch (name)
        {
            case "net": f.Host.Reset(new TitleScreen(f), new NetScreen(f)); break;
            case "netlobby": case "netcalling": case "netresults": case "netbacking": case "netspoils": f.AddChild(new NetCrowd(f, name, (int)a.Num("people", 8))); break;
            case "firstrun": f.ShowYard(YardShot.Title); h.Reset(new FirstRunScreen(f.Title)); break; case "title": f.Title(); break; case "saves": Page(new SavesScreen(f)); break; case "credits": Page(new CreditsScreen()); break; case "licences": Page(new CreditsScreen((int)a.Num("tab", 2))); break;
            case "settings": Page(new SettingsScreen(0)); break; case "sound": Page(new SettingsScreen(1)); break; case "controls": Page(new SettingsScreen(2)); break; case "comfort": Page(new SettingsScreen(3)); break; case "driving": Page(new SettingsScreen(4)); break;
            case "hub": c!.Data.Duel = null; c.Data.Part = null; f.Hub(); break; case "event": c!.Data.Duel = null; c.Data.Part = null; { var ev = c.Event(a.Has("night") ? night : c.Current); if (a.Has("misses")) c.Data.Events[ev.Number.ToString()] = new() { Misses = (int)a.Num("misses", 1) }; Page(new EventScreen(f, ev)); } break;
            case "map": Page(new SeasonScreen(f)); break; case "table": Page(new SeasonScreen(f)); h.Top!.Pressed(Act.PageRight); break; case "board": Page(new BoardScreen(f)); break; case "parts": Page(new PartsScreen(f)); break; case "shop": f.ShowYard(YardShot.Shop); Page(new PartsScreen(f)); h.Top!.Pressed(Act.PageRight); break; case "paint": Page(new PaintScreen(f)); break;
            case "part": case "partdone": WantPart(c!); Page(new PartScreen(f)); if (name == "partdone") h.Top!.Items()[0].Click(); break;
            case "results": { int act = c!.Act; c.Data.Duel = null; c.Data.Part = null; var (r, o) = Next(c); f.ShowYard(YardShot.Door, true); Page(new ResultsScreen(f, r, o, act)); break; }
            case "duel": WantDuel(c!); Page(new DuelScreen(f)); break;
            case "duelresult": { WantDuel(c!); var cfg = c!.BuildDuel(CourseLibrary.Get("stacks2"), 3); var w = c.Watch(cfg); var s = Run(cfg, w.Consume); f.ShowYard(YardShot.Door, true); Page(new DuelResultScreen(f, c.CompleteDuel(s.Results(), w))); break; }
            case "act1": case "act2": case "act3": case "act4": Page(new ActScreen(f, name[3] - '0')); break; case "feuds": h.Reset(new EndingScreen(f, Ending.Feuds)); break; case "allies": h.Reset(new EndingScreen(f, Ending.Allies)); break; case "balanced": h.Reset(new EndingScreen(f, Ending.Balanced)); break;
            case "card": { var s = new EndingScreen(f, Enum.Parse<Ending>(a.Get("ending", "Allies"), true)); h.Reset(s); s.Last((int)a.Num("page", 99)); break; }
            case "quick": Page(new QuickScreen(f, false)); break; case "duelsetup": Page(new QuickScreen(f, true)); break; case "trial": Page(new TrialScreen(f)); break; case "practice": Page(new PracticeScreen(f)); break;
            case "freeresults": { var cfg = Modes.Quick(CourseLibrary.Get("stacks1"), SpeedClass.Rated, a.Has("knockout") ? RaceMode.Elimination : RaceMode.Race, a.Has("knockout") ? ["seven", "vex"] : ["seven"], 4); Page(new FreeResultsScreen(f, "Quick race", Out(Run(cfg, _ => { })), () => { })); break; }
            case "trialresult": { var course = CourseLibrary.Get("stacks1"); var rec = new GhostRecorder(0); var s = Run(Modes.TimeTrial(course, SpeedClass.Rated), rec.Tick); var o = Out(s, rec.Finish(s)); Page(new TrialResultScreen(f, o, o.Rows![0].Time + 1.274f, true, () => { })); break; }
            case "party": { var cr = f.Crews.Add("The kettle club", Four.Select(x => (x.Name, x.Pilot))); var (o, _) = Night(f, 4, false); foreach (var d in f.Night!.S.Book.Debts) cr.Book.Set(Id(d.From), Id(d.To), d.Marks, d.Reason); cr.Nights = 2; string Id(string s) => s.StartsWith('p') && s.Length == 2 ? $"{cr.Id}.{s[1]}" : s; _ = o; Page(new PartyScreen(f)); break; }
            case "join": { Page(new JoinScreen(f, 2, 4, null, _ => { })); PlayerInput.OnFreePress(InputDevice.KeyLeft); PlayerInput.OnFreePress(InputDevice.KeyRight); break; } case "names": Page(new CrewNamesScreen(f, Four)); f.ShowYard(YardShot.Crew); break; case "typing": Page(new CrewNamesScreen(f, Four)); f.ShowYard(YardShot.Crew); h.Go(new NameScreen("Name the crew", "Second shift", 18, _ => { })); break;
            case "night": Night(f, 4, false); if (f.Night!.S.Duel != null) f.Night.S.SkipDuel(); Page(new NightScreen(f)); break; case "seats": Night(f, 4, false); if (f.Night!.S.Duel != null) f.Night.S.SkipDuel(); PlayerInput.Assign(0, InputDevice.KeyLeft); PlayerInput.Assign(1, InputDevice.KeyRight); Page(new SeatsScreen()); break; case "vote": Night(f, 4, false); Page(new VoteScreen(f)); break; case "partyresults": { _mode = a.Has("knockout") ? RaceMode.Elimination : RaceMode.Race; var (o, g) = Night(f, (int)a.Num("people", 4), true); f.ShowYard(YardShot.Crew); Page(new PartyResultsScreen(f, o, g.AllBonusPoints(), [.. g.Changes])); break; }
            case "backing": Night(f, 4, true); if (f.Night!.S.Duel != null) Page(new BackingScreen(f)); break; case "spoils": case "spoilsdone": { Night(f, 4, true); if (f.Night!.S.Duel is not { } d) break; foreach (var s in f.Night.S.Seats) f.Night.S.Bet(s.Id, d.Owed); f.ShowYard(YardShot.Crew); Page(new SpoilsScreen(f, d.Owed, d)); if (name == "spoilsdone") h.Top!.Items()[0].Click(); break; }
            case "nightend": Night(f, 4, false); f.ShowYard(YardShot.Crew); Page(new NightEndScreen(f)); break;
            case "pause": f.ShowPlace("stacks1", PlaceShot.Street, [], .1f); h.Hide(true); PauseMenu.Open(f, _ => { }); break; case "ask": f.Title(); ((TitleScreen)h.Top!).Back(); break; case "cover": { var e = c!.Event(c.Current); var k = CourseLibrary.Get(e.CourseId); f.Cover.Show(k, e.Name, k.Name + ". " + Front.Describe(e.Mode, e.Class, k, e.Laps), $"“{Lines.For(Speech.Marl, Moment.Before, e.Number)[0].Text}”  Marl"); break; }
            // end-allies-2 is page 2 of that ending; page 9 is the last word.
            case var x when x.StartsWith("end-"): { var s = new EndingScreen(f, Enum.Parse<Ending>(x.Split('-')[1], true)); h.Reset(s); s.Last(x[^1] - '0'); break; }
            default: GD.PrintErr($"ERROR no screen called {name}. Known: {string.Join(", ", Names)}"); break;
        }
    }
}

/// <summary>Fills a room with made-up guests on this machine, over real sockets, so that the network pages can be looked at.</summary>
public partial class NetCrowd(Front f, string page, int people) : Node
{
    readonly List<Net.GuestRoom> _g = []; bool _done, _late; static readonly string[] Who = ["Bob", "Cy", "Dee", "Maximilian W", "Fay", "Gus", "Hal"];
    public override void _Ready()
    {
        SettingsFile.NetName = "Ann"; if (page == "netcalling") { f.Host.Reset(new TitleScreen(f), new NetScreen(f)); f.Net.Join(new Net.JoinCode(new([192, 0, 2, 7]), 47624, 9).ToString()); return; }
        f.Net.Open(); var h = f.Net.Host!; for (int i = 0; i < people - 1; i++) _g.Add(new(new Net.UdpDatagrams(), NetGame.Game, new(System.Net.IPAddress.Loopback, h.Port), h.Key, new(Who[i], "seven", i % 2 == 0 ? "lamp" : ""), NetGame.Now));
        if (page == "netlobby") h.OpenDoor(Task.FromResult<System.Net.IPEndPoint?>(new(System.Net.IPAddress.Parse("203.0.113.10"), h.Port)), []);
    }
    public override void _Process(double d)
    {
        foreach (var g in _g) g.Update(NetGame.Now); if (page == "netspoils" && f.Net.Host is { State.Phase: Net.RoomPhase.Backing or Net.RoomPhase.Duel } dh) { if (dh.State.Phase == Net.RoomPhase.Duel) dh.FinishDuel(0); else { dh.Ask("ready", on: true); foreach (var g in _g) g.Ask("ready", on: true); } } if (_late && _g.All(g => g.State.Phase == Net.RoomPhase.Results)) { _late = false; f.Net.Host!.Ask("ready", on: true); foreach (var g in _g) g.Ask("ready", on: true); } if (_done || f.Net.Host is not { } h || h.State.People.Count < people) return; _done = true; for (int i = 0; i < _g.Count; i += 2) _g[i].Ask("ready", on: true); if (page is not ("netresults" or "netbacking" or "netspoils")) return;
        h.Start(); var sim = h.Race!.Sim; var field = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[8]; while (!sim.Over) { for (int i = 0; i < 8; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp); h.Night!.Live!.Consume(sim); } if (page == "netspoils") h.Night!.Book.Set(h.Night.Seats[1].Id, h.Night.Seats[0].Id, 9); h.Finish(sim.Results()); _late = page is "netbacking" or "netspoils";
    }
}
