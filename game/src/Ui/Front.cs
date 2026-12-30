using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// The game outside the race. Owns the stage, the pages, the saves and the way from one race to the next. Rules stay in Core: this class
/// builds a request, runs a RaceHost, hands the result back to Core, saves, and shows what Core says happened.
/// </summary>
public partial class Front : Node
{
    public ScreenHost Host { get; } = new() { Name = "Pages" }; public Stage Stage { get; } = new() { Name = "Stage" }; public Cover Cover { get; } = new() { Name = "Cover" }; public RadioStrip Radio { get; } = new();
    public YardScene Yard { get; private set; } = null!; public SaveStore Store { get; private set; } = null!; public Campaign? Career { get; private set; } public CrewsSave Crews { get; private set; } = new(); bool _crewsOk = true;
    public LinePicker Lines { get; } = new((ulong)Time.GetTicksUsec() | 1); public PartyNight? Night; public int Slot => SettingsFile.Slot;
    /// <summary>The race now running, or null.</summary>
    public RaceHost? Race { get; private set; }
    /// <summary>From the first loading page until the page after the race is in place.</summary>
    public bool Busy { get; private set; }
    /// <summary>Playing with others on their own machines.</summary>
    public NetGame Net { get; private set; } = null!;
    /// <summary>Where saves live. Tests point it elsewhere.</summary>
    public string SaveFolder = "user://saves";
    public event Action<RaceHost>? RaceStarted;
    readonly List<string> _notes = [];
    /// <summary>The menus now open, or null in a race started by a developer switch.</summary>
    public static Front? Current { get; private set; }
    public override void _EnterTree() => Current = this; public override void _ExitTree() { if (Current == this) Current = null; }

    public override void _Ready()
    {
        AddChild(Net = new NetGame(this)); AddChild(Stage); AddChild(Host); AddChild(Cover); var top = new CanvasLayer { Layer = 30 }; AddChild(top); top.AddChild(Radio); Radio.Page = () => Host.Top; Host.Changed += Radio.Turned; top.AddChild(new PadNotice(this)); PlayerInput.AssignDefaults(1); Store = new SaveStore(new DiskFiles(ProjectSettings.GlobalizePath(SaveFolder)));
    }
    public void Note(string? s) { if (!string.IsNullOrEmpty(s)) _notes.Add(s); }
    /// <summary>Loads everything the menus need. Called behind the boot title.</summary>
    public IEnumerable<string> LoadAll()
    {
        yield return "sound"; Sound.Init(); yield return "craft"; CraftVisual.Preload(); yield return "courses"; foreach (var id in CourseLibrary.Ids) CourseLibrary.Get(id); yield return "yard"; Yard = new YardScene { Name = "Yard" }; Stage.Home = Yard; Stage.Show(Yard, true); yield return "saves"; OpenSlot(Slot); LoadCrews();
    }
    public void ShowYard(YardShot shot, bool cut = false) { if (Stage.Scene != Yard) { Stage.Show(Yard); cut = true; } if (shot is not (YardShot.Crew or YardShot.Join)) Yard.ClearGuests(); Yard.Seven.SetDamage(shot == YardShot.Alone ? .8f : 0); Yard.Go(shot, cut); }

    /// <summary>Puts a real course behind the page. Asking for the same one again only moves the camera.</summary>
    public void ShowPlace(string course, PlaceShot shot, (string id, CraftLook look)[] craft, float at = 0) { if (Stage.Scene is PlaceScene p && p.CourseId == course) p.Aim(shot, craft, at); else Stage.Show(new PlaceScene(course, shot, craft, at) { Name = "Place" }); }

    // ---------------------------------------------------------------- saves
    /// <summary>Opens a solo save. Returns false if it must not be touched.</summary>
    public bool OpenSlot(int slot)
    {
        var r = Store.LoadProfile(slot); Career = null; _unsaved = false; _from = 0; if (r.Status is LoadStatus.Restored or LoadStatus.Lost or LoadStatus.TooNew or LoadStatus.Busy) Note(r.Message); SettingsFile.Slot = slot; if (r.Status is LoadStatus.TooNew or LoadStatus.Lost or LoadStatus.Busy || r.Value == null) return r.Status == LoadStatus.Missing; Career = new Campaign(r.Value); Dress(); return true;
    }
    public void NewSeason(int slot) { _from = 0; SettingsFile.Slot = slot; SettingsFile.Save(); Career = new Campaign(new ProfileSave { Name = "Seven" }); Save(); Dress(); }
    /// <summary>Opens the save in this slot, or makes one if the slot is empty. A save that could not be read a moment ago gets another try, and is never written over. False if the slot must not be touched.</summary>
    public bool EnsureSave() { if (Career != null) return true; int told = _notes.Count; if (!OpenSlot(Slot)) { _notes.RemoveRange(told, _notes.Count - told); return false; } if (Career == null) NewSeason(Slot); return true; }
    public void Use(Campaign c) { Career = c; Dress(); }
    /// <summary>Writes the solo save. Called after every result, purchase and choice. On false the player has been told why, so nothing else may be shown over it.</summary>
    public bool Save() { if (Career == null) return true; var r = Store.SaveProfile(Slot, Career.Data); _unsaved = !r.Ok; if (!r.Ok) Host.Toast(r.Message, true); return r.Ok; }
    /// <summary>True if the disk has everything. If the last save failed, this tries once more.</summary>
    public bool AllSaved => (!_unsaved || Save()) & (!_crewsUnsaved || SaveCrews()); bool _unsaved, _crewsUnsaved;
    void LoadCrews() { var (c, status, msg) = Store.LoadCrews(); Crews = c; _crewsOk = status is not (LoadStatus.TooNew or LoadStatus.Busy); // A lost file is put aside as .damaged by the next save.
        if (msg != "") Note(msg); }
    public bool SaveCrews() { _crewsUnsaved = true; if (!_crewsOk) { Host.Toast("Crews could not be read, so they are not being saved over.", true); return false; } var r = Store.SaveCrews(Crews); _crewsUnsaved = !r.Ok; if (!r.Ok) Host.Toast(r.Message, true); return r.Ok; }
    /// <summary>Shows waiting messages, one page at a time, then goes on.</summary>
    public void TellNotes(Action then) { if (_notes.Count == 0) { then(); return; } string s = _notes[0]; _notes.RemoveAt(0); Host.Go(new AskScreen("Before you go on", s, [("Continue", () => TellNotes(then))])); }
    public void Dress(Part? tryOn = null, string? paint = null) { if (Career != null && Yard?.Seven != null) Yard.Seven.ApplyLook(Outfit.Seven(Career, tryOn, paint)); }
    public static Difficulty Level => (Difficulty)Settings.Difficulty;

    // ---------------------------------------------------------------- the way round
    public void Title() { Night = null; PlayerInput.AssignDefaults(1); Radio.Hush(); ShowYard(YardShot.Title); Mood("menu"); Host.Reset(new TitleScreen(this)); }
    public void Mood(string track) { Sound.PlayMusic(track); Sound.Ambience(track is "duel" ? Sfx.AmbCity : Sfx.AmbYard, track is "menu" ? .5f : .18f); }
    public void Hub(bool back = false)
    {
        if (!EnsureSave()) { Host.Reset(new TitleScreen(this), new SavesScreen(this)); return; } Mood("yard"); if (Career!.Data.Part != null) { Host.Reset(new TitleScreen(this), new PartScreen(this)); return; }
        if (Career.Data.Duel == null && _from > 0) { int act = _from; _from = 0; if (Career.Act > act) { Host.Reset(new ActScreen(this, Career.Act)); return; } } Host.Reset(new TitleScreen(this), new HubScreen(this));
    }
    public void Season() { if (EnsureSave()) TellNotes(() => Hub()); else Host.Go(new SavesScreen(this)); }

    /// <summary>
    /// Runs one race behind a loading cover. make is called again for every restart, so nothing of the old race is left. done gets a race run to its end;
    /// quit runs when the player leaves early. Both are called while the cover is closed.
    /// </summary>
    public async void Run(string title, string sub, Course course, string tip, Func<RaceRequest> make, Action<RaceRequest, RaceOutcome> done, Action quit)
    {
        if (Race != null || Host.Frozen) return; Host.Frozen = Busy = true; Radio.Hush(); Sound.StopMusic(.6f);
        while (true)
        {
            Cover.Show(course, title, sub, tip); ulong t0 = Time.GetTicksMsec(); while (!Cover.Closed) await Frame(); Stage.Run(false); Host.Hide(true); Sound.Ambience(null); await Frame(2);
            RaceOutcome? o = null; RaceRequest? req = null; RaceHost? h = null; try { req = make(); h = new RaceHost(req) { Name = "Race" }; } catch (Exception e) { GD.PushError($"{title} could not be set up: {e}"); }
            if (h == null || req == null) { Back(quit, true); await Frame(2); Cover.Lift(); Busy = false; return; }
            Race = h; h.Done += x => o ??= x; h.ProcessMode = ProcessModeEnum.Disabled; AddChild(h); MoveChild(h, 0);
            // A few frames in place first: shaders compile while the cover is still down.
            await Frame(8); while (Time.GetTicksMsec() - t0 < 900 && !Quick) await Frame(); Input.MouseMode = Input.MouseModeEnum.Hidden; h.ProcessMode = ProcessModeEnum.Inherit; Cover.Lift(); RaceStarted?.Invoke(h);
            while (o == null) await Frame(); Cover.Black(); while (!Cover.Closed) await Frame(); Race = null; h.QueueFree(); GetTree().Paused = false; await Frame(2); if (o.Exit == RaceExit.Restart) continue;
            if (o.Exit == RaceExit.Finished && o.Rows != null) { Menus(); done(req, o); } else Back(quit, o.Exit == RaceExit.Failed); await Frame(2); Cover.Lift(); Busy = false; return;
        }
    }
    void Menus() { Input.MouseMode = Input.MouseModeEnum.Visible; Stage.Run(true); Host.Hide(false); Host.Frozen = false; }
    /// <summary>To the page the race was started from. If the race could not be built, that page says so.</summary>
    void Back(Action quit, bool failed)
    {
        Menus(); Mood(Host.Top is DuelScreen ? "duel" : Night != null || Host.Top is HubScreen or EventScreen or SeasonScreen ? "yard" : "menu"); quit();
        if (failed && Host.Top is JoinScreen) PlayerInput.AssignDefaults(1); // Somebody must be able to answer. The join page starts afresh once it is on top again.
        if (failed) Host.Ask("The race could not start", $"Something in the game went wrong while the course was being built. Your save is as it was. Try again, or pick another course. If it keeps happening, send us the newest file from this folder:\n{CrashLog.Folder}", ("Continue", null));
    }
    /// <summary>Tests skip the short minimum time on the loading page.</summary>
    public bool Quick;
    /// <summary>Once the game is closing there is no next frame, so whoever waits here simply stops.</summary>
    async Task Frame(int n = 1) { for (int i = 0; i < n; i++) if (!IsInsideTree()) await new TaskCompletionSource().Task; else await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    static string Laps(RaceConfig c) { int n = c.Laps > 0 ? c.Laps : c.Course.Laps; return !c.Course.Main.Closed ? "One run" : n == 1 ? "1 lap" : $"{n} laps"; }
    public static string Describe(RaceMode m, SpeedClass c, Course k, int laps) => $"{Words.Mode(m)}, {Words.Class(c)} class, {(k.Main.Closed ? laps > 0 ? laps : k.Laps : 1) switch { 1 => k.Main.Closed ? "1 lap" : "one run", var n => $"{n} laps" }}";

    // ---------------------------------------------------------------- season
    public void RunEvent(SeasonEvent e)
    {
        var c = Career!; var course = CourseLibrary.Get(e.CourseId); if (!c.CanEnter(e.Number)) { Hub(); return; }
        Run(e.Name, course.Name + ". " + Describe(e.Mode, e.Class, course, e.Laps), course, Core.Lines.For(Speech.Marl, Moment.Before, e.Number) is { Length: > 0 } l ? $"“{l[0].Text}”  Marl" : course.Blurb,
            () => { var cfg = c.Build(e, course, c.NextSeed()); return new RaceRequest { Config = cfg, Difficulty = Level, Campaign = c, Watch = c.Watch(cfg), Event = e, Look = RaceLooks.For(c, cfg) }; },
            (req, o) => { int act = _from = _from == 0 ? c.Act : Math.Min(_from, c.Act); var rep = c.Complete(e, o.Rows!, req.Watch!, req.Config); Save(); Dress(); ShowYard(YardShot.Door, true); Sound.PlayMusic(rep.Met ? "victory" : "defeat"); Host.Reset(new TitleScreen(this), new ResultsScreen(this, rep, o, act)); }, () => { });
    }
    /// <summary>After the result page: whoever wants a word gets it first, then the story, then the yard.</summary>
    public void AfterEvent(RaceReport rep, int actBefore)
    {
        if (rep.Ending != Ending.None) { _from = 0; Host.Reset(new EndingScreen(this, rep.Ending)); return; } if (Career!.Data.Duel != null) { Host.Reset(new TitleScreen(this), new DuelScreen(this)); return; } Hub();
    }
    /// <summary>The act in which this run of races began, until its closing page has been shown. A second race or a duel may come between.</summary>
    int _from;
    public void RunDuel()
    {
        var c = Career!; var d = c.Data.Duel!; var course = CourseLibrary.Get(Modes.DuelCourse(d.CourseId)); int act = c.Act;
        Run("Settle it", $"One lap of {course.Name} against {Speech.Short(d.Rival)}", course, "One lap. The loser hands over a part. Starter parts are never at stake.",
            () => { var cfg = c.BuildDuel(course, c.NextSeed()); return new RaceRequest { Config = cfg, Difficulty = Level, Campaign = c, Watch = c.Watch(cfg), Look = RaceLooks.For(c, cfg) }; },
            (req, o) => FinishDuel(c.CompleteDuel(o.Rows, req.Watch)), () => { });
    }
    public void ForfeitDuel() => FinishDuel(Career!.CompleteDuel(null));
    void FinishDuel(DuelReport r) { Save(); Dress(); ShowYard(YardShot.Door, true); Sound.PlayMusic(r.Outcome == DuelOutcome.Lost ? "defeat" : r.Outcome == DuelOutcome.Won ? "victory" : "results"); Host.Reset(new TitleScreen(this), new DuelResultScreen(this, r)); }
}

/// <summary>Says whose controller went away while a menu is open. A race stops and says so itself.</summary>
public partial class PadNotice : Control
{
    readonly Front _f = null!; string _s = ""; int _ver = -1; bool _on;
    public PadNotice() { } public PadNotice(Front f) { _f = f; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d)
    {
        bool on = PlayerInput.AnyLost && _f.Race == null && PlayerInput.Device(0).Kind != DeviceKind.Any; if (on == _on && (!on || _ver == PlayerInput.Version)) return; _on = on; _ver = PlayerInput.Version;
        if (on) { int i = 0; while (i < 3 && !PlayerInput.IsLost(i)) i++; _s = $"{Ui.PlayerName(i)}’s controller is gone. Plug it in, or press a button on another"; } QueueRedraw();
    }
    public override void _Draw()
    {
        if (!_on) return; int px = Ui.Px(Ui.Body - 2); while (px > 18 && Ui.Width(Ui.Text, _s, px) > Size.X - 120) px--; float w = Ui.Width(Ui.Text, _s, px) + px * 2.4f, h = px * 1.8f; var r = new Rect2((Size.X - w) * .5f, 16, w, h);
        Ui.Plate(this, r, Ui.Red); Ui.Icon(this, UiIcon.Alert, new(r.Position.X + px, r.GetCenter().Y), px * .85f, Ui.White); Ui.Write(this, Ui.Text, _s, new(r.Position.X + px * 1.9f, r.GetCenter().Y + px * .35f), px, Ui.White, 0);
    }
}

/// <summary>Plain names for things Core keeps as enums.</summary>
public static class Words
{
    public static string Mode(RaceMode m) => m switch { RaceMode.TimeAttack => "Time attack", RaceMode.Elimination => "Elimination", RaceMode.Teams => "Pairs", RaceMode.Duel => "Duel", RaceMode.Practice => "Practice", _ => "Race" };
    /// <summary>How a race ended for one craft. In a knockout most never reach a line, so say whether they were still in it.</summary>
    public static string Fate(ResultRow x, RaceMode m) => x.Finished ? Ui.Clock(x.Time) : !float.IsFinite(x.Time) ? "Out" : m == RaceMode.Elimination ? "Still in" : "Still driving";
    public static string ModeNote(RaceMode m, int people = 1) => m switch { RaceMode.TimeAttack => "Alone against the clock.", RaceMode.Elimination when people > 1 => "Last place goes out again and again. Whoever is out drives on as salvage and can still collect.", RaceMode.Elimination => "Last place goes out, again and again.", RaceMode.Teams => "Two to a pair. Points count together.", RaceMode.Duel => "Two craft, one lap.", _ => "First over the line." };
    public static string Class(SpeedClass c) => c.ToString(); public static string Place(Place p) => p switch { Core.Place.Works => "The Works", Core.Place.Sump => "The Sump", Core.Place.Haul => "City to sea", _ => "The Stacks" };
    public static string Level(Difficulty d) => d switch { Difficulty.Easy => "Easy", Difficulty.Hard => "Hard", _ => "Normal" };
    public static string LevelNote(Difficulty d) => d switch { Difficulty.Easy => "Rivals miss lines and shots.", Difficulty.Hard => "Rivals make few mistakes. They never get extra speed.", _ => "Rivals drive well and make mistakes." };
    public static string Slot(PartSlot s) => s switch { PartSlot.Main => "Main engine", PartSlot.Second => "Second engine", PartSlot.Coil => "Shield coil", PartSlot.Rack => "Rocket rack", _ => s.ToString() };
    static string Pair(string a, string b) => a.StartsWith("Left stick") ? "the left stick" : $"{a} and {b}";
    /// <summary>Puts the player's own buttons into a lesson.</summary>
    public static string Buttons(string prompt, int player = 0) => System.Text.RegularExpressions.Regex.Replace(prompt, @"\{(\w+)\}", m => m.Groups[1].Value == "steer" ? Pair(PlayerInput.Glyph(player, Act.SteerLeft), PlayerInput.Glyph(player, Act.SteerRight)) : Enum.TryParse<Act>(m.Groups[1].Value, true, out var a) ? PlayerInput.Glyph(player, a) : m.Groups[1].Value);
}
