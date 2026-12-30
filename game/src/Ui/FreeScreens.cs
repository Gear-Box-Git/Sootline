using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Shared by every page that picks a road: the rows on the left, the course on the right, a craft on the street behind them.</summary>
public abstract partial class RoadScreen(Front f) : Screen
{
    protected readonly Front F = f; protected Control? Info; protected string CourseId = SettingsFile.QuickCourse; protected int Cls; protected virtual IReadOnlyList<string> Open => F.Career?.Data.Courses is { } c ? [.. SeasonPlan.CourseIds.Where(c.Contains)] : ["stacks1"];
    protected virtual int TopClass => F.Career?.Data.TopClass ?? 0; protected Course Road => CourseLibrary.Get(CourseId);
    protected static float RowWide => 660 * (1 + (Settings.TextScale - 1) * .6f);
    protected static float InfoWide => 640 * (1 + (Settings.TextScale - 1) * .25f);
    protected ChoiceRow RoadRow(string label = "Course") { var l = Open; if (!l.Contains(CourseId)) CourseId = l[0]; return new(label, [.. l.Select(id => CourseLibrary.Get(id).Name)], l.ToList().IndexOf(CourseId), i => { CourseId = SettingsFile.QuickCourse = l[i]; Picked(); }) { MinWide = RowWide, Help = l.Count < 10 ? $"{l.Count} of 10 roads open. The season opens the rest." : "" }; }
    protected ChoiceRow ClassRow() { Cls = Math.Min(Cls, TopClass); return new("Class", [.. Enum.GetValues<SpeedClass>().Take(TopClass + 1).Select(Words.Class)], Cls, i => { Cls = i; Picked(); }) { MinWide = RowWide, Help = TopClass < 3 ? "Faster classes open as the season goes on." : "" }; }
    /// <summary>Leaves the words about the road out, to make room for a list.</summary>
    protected virtual bool Lean => false;
    protected virtual bool OneLap => false;
    protected virtual void Picked() => ShowRoad();
    protected virtual IEnumerable<Control> Extra() => [];
    protected void ShowRoad()
    {
        Info?.QueueFree(); var c = Road; var v = Col(10, Big.Head(c.Name, 58, Ui.Amber), new CourseMap(c.Id, Big.Loud && Lean ? 130 : Big.Loud || Lean ? 200 : 300), Para($"{Words.Place(c.Place)}. {c.LapLength / 1000:0.0} km" + (c.Main.Closed ? OneLap ? " a lap. A duel is one lap." : $" a lap, usually {c.Laps} laps." : ", one run."), Ui.Small + 2, Ui.Ash), Lean ? null : Para(c.Blurb, Ui.Body - 4), Lean ? null : Para($"{Words.Class((SpeedClass)Cls)} class: {Modes.ClassNote((SpeedClass)Cls)}", Ui.Small + 2)); foreach (var x in Extra()) v.AddChild(x);
        Info = Panel(v, 28, 20); AddChild(At(Info, 1, 0, 1, 0, -Edge - InfoWide, 40, -Edge, 44)); if (Focus != null) FocusMoved();
    }
    Label? _help; protected void Rows(string go, Action start, params Item?[] rows)
    {
        var v = Col(0); foreach (var r in rows) if (r != null) { if (r is PanelRow p) p.MinWide = RowWide; v.AddChild(r); } _help = Para("", Ui.Small + 2, null, RowWide); var b = new PlateButton(go, start, 48) { SizeFlagsHorizontal = SizeFlags.ShrinkBegin, CustomMinimumSize = new(280, 0), Key = "go", First = true };
        AddChild(At(Col(16, Panel(v, 10, 8), b, _help), 0, 0, 0, 0, Edge, 56 + Ui.PxBig(Ui.Title) * 1.12f, Edge + RowWide + 20, 0)); ShowRoad();
    }
    public override void FocusMoved() { if (_help != null && IsInstanceValid(_help)) _help.Text = Focus?.Help ?? ""; }
    protected static RaceConfig With(RaceConfig c, bool weapons) => new() { Course = c.Course, Class = c.Class, Mode = c.Mode, Laps = c.Laps, Entrants = c.Entrants, Seed = c.Seed, Weapons = weapons };
    protected static ulong Seed() => Time.GetTicksUsec() ^ (ulong)(Time.GetUnixTimeFromSystem() * 1000);
    protected void Park(params string[] pilots) => F.Yard.Park(pilots, id => id == MetaRules.Seven && F.Career is { } c ? Outfit.Seven(c) : CraftLook.Default(id));
}

/// <summary>Quick race and duel. Everyone drives a house craft, so only the driving counts.</summary>
public partial class QuickScreen(Front f, bool duel) : RoadScreen(f)
{
    static string _pilot = MetaRules.Seven, _other = "vex"; static int _mode, _laps, _people = 1, _class; static bool _weapons = true; static readonly RaceMode[] Kinds = [RaceMode.Race, RaceMode.Elimination, RaceMode.Teams];
    static readonly string[] Ids = [.. Pilots.All.Select(p => p.Id)];
    protected override IReadOnlyList<string> Open => duel ? [.. base.Open.Where(c => c != "haul")] : base.Open;
    protected override void Build()
    {
        Cls = _class; Title(duel ? "Duel" : "Quick race"); string[] names = [.. Pilots.All.Select(p => p.Name)]; bool many = _people > 1; int maxPeople = duel ? 2 : 4; _people = Math.Min(_people, maxPeople); bool run = !Road.Main.Closed;
        ChoiceRow PilotRow(string l, string now, Action<string> set, string help) => new(l, names, Array.IndexOf(Ids, now), i => { set(Ids[i]); Seat(); }) { Help = help };
        Rows("Start", Start, RoadRow(), ClassRow(),
            duel ? null : new ChoiceRow("Rules", [.. Kinds.Select(Words.Mode)], _mode, i => { _mode = i; Rebuild(); }) { Help = Words.ModeNote(Kinds[_mode], duel ? 2 : _people) },
            duel || run ? null : new ChoiceRow("Laps", ["Usual", "1", "2", "3", "4", "5", "6"], _laps, i => _laps = i) { Help = Kinds[_mode] == RaceMode.Elimination ? _people > 1 ? "It ends when one is left, or at the last line." : "Elimination usually runs five laps." : "Every road has its own usual number of laps." },
            new ChoiceRow("People", duel ? ["One", "Two"] : ["One", "Two", "Three", "Four"], _people - 1, i => { _people = i + 1; Rebuild(); }) { Help = "More than one share the screen. Everyone picks a craft next." },
            many ? null : PilotRow("You drive as", _pilot, v => { if (v == _other) _other = _pilot; _pilot = v; }, Pilots.Get(_pilot).Temper), duel && !many ? PilotRow("Against", _other, v => { if (v == _pilot) _pilot = _other; _other = v; }, Pilots.Get(_other).Temper) : null,
            SettingRows.Level(), ChoiceRow.Toggle("Weapons", _weapons, v => _weapons = v).Say("Pads, rockets and storm charges. The shield and the slam always work.")); Seat();
    }
    protected override bool OneLap => duel;
    void Seat() { if (_people == 1) { if (duel) Park(_pilot, _other); else Park(_pilot); } else F.Yard.ClearGuests(); }
    public override void Shown(bool again) { F.ShowYard(YardShot.Crew); if (again) PlayerInput.AssignDefaults(1); Seat(); }
    protected override void Picked() { _class = Cls; ShowRoad(); }
    void Start() { SettingsFile.Save(); if (_people == 1) { Launch([new(_pilot, "yard", false)]); return; } int n = _people; H.Go(new JoinScreen(F, n, n, null, seats => Launch(seats))); }
    void Launch(IReadOnlyList<JoinSeat> seats)
    {
        var course = Road; var cls = (SpeedClass)Cls; string[] who = [.. seats.Select(s => s.Pilot)]; var mode = duel ? RaceMode.Duel : Kinds[_mode]; string sub = duel ? $"{Words.Class(cls)} class, one lap. {Speech.Short(who[0])} against {Speech.Short(who.Length > 1 ? who[1] : _other)}" : Front.Describe(mode, cls, course, _laps > 0 ? _laps : mode == RaceMode.Elimination ? 5 : 0);
        F.Run(course.Name, sub, course, course.Blurb, () =>
        {
            var cfg = duel ? Modes.Duel(course, cls, who[0], who.Length > 1 ? who[1] : _other, who.Length > 1, Seed()) : Modes.Quick(course, cls, mode, who, Seed(), 8, course.Main.Closed ? _laps : 0);
            return new RaceRequest { Config = With(cfg, _weapons), Difficulty = Front.Level, Look = i => cfg.Entrants[i] is { Player: >= 0 } e && e.Player < seats.Count ? seats[e.Player].Look() : null };
        }, (req, o) => { Sound.PlayMusic("results"); var s = new FreeResultsScreen(F, duel ? "Duel" : "Quick race", o, () => Launch(seats)); if (H.Top is FreeResultsScreen) H.Swap(s); else H.Go(s); }, () => { if (H.Top is JoinScreen j) j.Shown(true); });
    }
}
static class ItemExtra { public static T Say<T>(this T i, string help) where T : Item { i.Help = help; return i; } }

/// <summary>Results of a race nobody writes down.</summary>
public partial class FreeResultsScreen(Front f, string kind, RaceOutcome o, Action again) : Screen
{
    public override Shade Shade => Shade.Full; public override string? BackText => "Change the race"; bool _built;
    protected override void Build()
    {
        var cfg = o.Sim.Config; var rows = o.Rows!; var people = rows.Where(r => r.Player >= 0).OrderBy(r => r.Place).ToList(); bool many = people.Count > 1; Title(many ? $"{Ui.PlayerName(people[0].Player)} came {Ui.Ordinal(people[0].Place)}" : people[0].Place == 1 ? "You won" : $"You came {Ui.Ordinal(people[0].Place)}", $"{kind}. {cfg.Course.Name}, {Front.Describe(cfg.Mode, cfg.Class, cfg.Course, cfg.Laps)}"); var v = Col(0);
        for (int i = 0; i < rows.Length; i++) { var x = rows[i]; bool me = x.Player >= 0; v.AddChild(new TableLine(x.Place, x.PilotId, many && me ? $"{Speech.Short(x.PilotId)}, {Ui.PlayerName(x.Player).ToLowerInvariant()}" : me ? $"{Speech.Short(x.PilotId)}, you" : Speech.Short(x.PilotId), float.IsFinite(x.BestLap) && x.BestLap > 0 && cfg.Mode != RaceMode.Duel ? $"Best lap {Ui.Clock(x.BestLap)}" : "", Words.Fate(x, cfg.Mode), me, many && me ? Ui.PlayerColour(x.Player) : null, _built ? -1 : (rows.Length - 1 - i) * .1f + .1f)); }
        _built = true; AddChild(At(v, 0, 0, 0, 0, Edge, Top + 20, Edge + 1080, 0)); var bar = Row(14, new PlateButton("Race again", again) { First = true }, new PlateButton("Change the race", () => H.Back())); bar.GrowVertical = GrowDirection.Begin; AddChild(At(bar, 0, 1, 1, 1, Edge, -Foot, -Edge, -Foot));
    }
    public override void Shown(bool again) => f.ShowYard(YardShot.Door);
}

/// <summary>You against your own best run. Everyone drives the same craft, so times mean the same in every save.</summary>
public partial class TrialScreen(Front f) : RoadScreen(f)
{
    static int _class; static bool _ghost = true; Ghost? _best;
    protected override IEnumerable<Control> Extra()
    {
        _best = F.Career == null ? null : F.Store.LoadGhost(F.Slot, Road, (SpeedClass)Cls, Road.Main.Closed ? Road.Laps : 1); float t = 0; F.Career?.Data.BestTimes.TryGetValue($"{CourseId}/{(SpeedClass)Cls}", out t); yield return Gap(2);
        yield return Row(30, Col(0, Ui.Label("Your best", Ui.Small, Ui.Ash), Big.Head(t > 0 ? Ui.Clock(t) : "Not driven yet", t > 0 ? 64 : 44)), Col(0, Ui.Label("Best lap", Ui.Small, Ui.Ash), Big.Head(_best != null ? Ui.Clock(_best.BestLap) : "None", _best != null ? 64 : 44)));
    }
    protected override void Build() { Cls = _class; Title("Time trial"); Rows("Start", Start, RoadRow(), ClassRow(), ChoiceRow.Toggle("Ghost", _ghost, v => _ghost = v).Say("Your best run drives beside you. It cannot be touched.")); var all = Best(); AddChild(At(all, 0, 1, 0, 1, Edge, -Foot - 10, Edge + RowWide + 20, -Foot - 10)); all.GrowVertical = GrowDirection.Begin; }
    Control Best()
    {
        var v = Col(2, Ui.Label($"Best times, {Words.Class((SpeedClass)Cls)} class", Ui.Small, Ui.Ash)); var l = Open.Select(id => (id, t: F.Career?.Data.BestTimes.GetValueOrDefault($"{id}/{(SpeedClass)Cls}") ?? 0)).Where(x => x.t > 0).Take(Settings.TextScale > 1.2f ? 3 : 6).ToList(); if (l.Count == 0) v.AddChild(Ui.Label("None yet in this class.", Ui.Small + 4)); foreach (var (id, t) in l) v.AddChild(Row(20, Grow(Ui.Label(CourseLibrary.Get(id).Name, Ui.Small + 4)), Ui.Label(Ui.Clock(t), Ui.Small + 4))); return Panel(v, 24, 14);
    }
    protected override void Picked() { bool c = _class != Cls; _class = Cls; if (c) Rebuild(); else ShowRoad(); }
    public override void Shown(bool again) { F.ShowYard(YardShot.Crew); Park(MetaRules.Seven); if (again) Rebuild(); }
    void Start()
    {
        SettingsFile.Save(); var course = Road; var cls = (SpeedClass)Cls; F.Run(course.Name, $"Time trial, {Words.Class(cls)} class, " + (course.Main.Closed ? $"{course.Laps} laps" : "one run"), course, course.Blurb, () => { var g = F.Career == null ? null : F.Store.LoadGhost(F.Slot, course, cls, course.Main.Closed ? course.Laps : 1); return new RaceRequest { Config = Modes.TimeTrial(course, cls), Record = true, Ghosts = _ghost && g != null ? [g] : [] }; },
            (req, o) => { float old = F.Career?.Data.BestTimes.GetValueOrDefault($"{course.Id}/{cls}") ?? 0; bool best = false; if (o.Ghost != null) if (!F.EnsureSave()) H.Toast("Your save cannot be read right now, so this time was not kept.", true); else { best = F.Store.OfferGhost(F.Slot, o.Ghost, course, F.Career!.Data); if (F.Save() && best && !F.Store.GhostKept) H.Toast("The time is saved, but its ghost could not be written.", true); } Sound.PlayMusic(best ? "victory" : "results"); var s = new TrialResultScreen(F, o, old, best, Start); if (H.Top is TrialResultScreen) H.Swap(s); else H.Go(s); }, () => { });
    }
}
public partial class TrialResultScreen(Front f, RaceOutcome o, float old, bool best, Action again) : Screen
{
    public override string? BackText => "Change the road";
    protected override void Build()
    {
        var me = o.Rows!.First(r => r.Player == 0); var c = o.Sim.Course; Title(best ? "New best" : me.Finished ? "Run over" : "Not home", $"Time trial. {c.Name}, {Words.Class(o.Sim.Config.Class)} class"); float d = me.Time - old; var v = Col(6, Ui.Label("Time", Ui.Body, Ui.Ash), Big.Head(me.Finished ? Ui.Clock(me.Time) : "No time", 170, best ? Ui.Lamp : Ui.Bone));
        if (me.Finished && old > 0) v.AddChild(Ui.Label($"{Math.Abs(d):0.000} s {(d < 0 ? "faster" : "slower")} than your best before", Ui.Body, d < 0 ? Ui.Ally : Ui.RedText)); else if (me.Finished) v.AddChild(Ui.Label("Your first time here. The ghost will wait for you.", Ui.Body)); if (float.IsFinite(me.BestLap) && me.BestLap > 0) v.AddChild(Ui.Label($"Best lap {Ui.Clock(me.BestLap)}", Ui.Body)); v.AddChild(Gap(16)); v.AddChild(Row(14, new PlateButton("Go again", again, 46) { First = true }, new PlateButton("Change the road", () => H.Back(), 46))); AddChild(At(v, 0, 0, 0, 0, Edge, Top + 60, Edge + 900, 0));
    }
    public override void Shown(bool again) => f.ShowYard(YardShot.Door);
}

/// <summary>An open road to learn on, and a list of what there is to learn.</summary>
public partial class PracticeScreen(Front f) : RoadScreen(f)
{
    static int _class, _company; static readonly int[] Others = [0, 3, 7]; static readonly string[] Words2 = ["Nobody", "Three rivals", "Seven rivals"];
    protected override IReadOnlyList<string> Open => SeasonPlan.CourseIds;
    protected override int TopClass => 3; protected override bool Lean => true;
    static readonly Skill[] Basic = [Skill.Throttle, Skill.Steer, Skill.AirBrake, Skill.Turbo, Skill.Rockets, Skill.Shield, Skill.Reflect, Skill.Slam], Works = [Skill.PassCharge, Skill.GroundCharge, Skill.Cover], Sump = [Skill.Swell, Skill.Gates, Skill.WaterWall];
    protected override IEnumerable<Control> Extra()
    {
        var l = SeasonPlan.Events.SelectMany(e => e.Lessons).ToDictionary(x => x.Skill); var place = Road.Place; var want = Basic.Concat(place is Place.Works ? Works : place is Place.Sump ? Sump : []); yield return Ui.Label("What to try", Ui.Small, Ui.Ash); if (Settings.TextScale > 1.2f) want = want.Where(s => s != Skill.Throttle && s != Skill.Steer); foreach (var s in want.Take(Settings.TextScale > 1.2f ? 7 : 11)) yield return Para(Words.Buttons(l[s].Prompt) + ".", Ui.Small - 1);
    }
    protected override void Build() { Cls = _class; Title("Practice"); Rows("Start", Start, RoadRow().Say("Every road is open here, also those your season has not reached."), ClassRow(), new ChoiceRow("Company", Words2, _company, i => _company = i) { Help = "Rivals shoot at you, which is the only way to learn the shield." }, SettingRows.Level()); }
    protected override void Picked() { _class = Cls; ShowRoad(); }
    public override void Shown(bool again) { F.ShowYard(YardShot.Crew); Park(MetaRules.Seven); }
    void Start()
    {
        SettingsFile.Save(); var course = Road; var cls = (SpeedClass)Cls; F.Run(course.Name, $"Practice, {Words.Class(cls)} class. Leave through the pause menu", course, course.Blurb, () =>
        {
            var e = new List<Entrant> { new() { PilotId = MetaRules.Seven, Player = 0, Stats = F.Career?.Garage.Stats() ?? new() } }; foreach (var p in Pilots.All.Skip(1).Take(Others[_company])) e.Add(new() { PilotId = p.Id, Stats = PartList.Stats([Modes.HousePart(p.Id)]) });
            return new RaceRequest { Config = new() { Course = course, Class = cls, Mode = RaceMode.Practice, Entrants = [.. e], Seed = Seed() }, Difficulty = Front.Level, Look = i => i == 0 && F.Career is { } c ? Outfit.Seven(c) : null };
        }, (_, _) => { }, () => { });
    }
}
