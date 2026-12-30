using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>What the front end asks for. Exactly one of the optional parts is set for season, party or trial play.</summary>
public sealed class RaceRequest
{
    public required RaceConfig Config { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Normal;
    /// <summary>Season race or season duel: the live watch and its campaign.</summary>
    public Campaign? Campaign { get; init; }
    public RaceWatch? Watch { get; init; }
    public SeasonEvent? Event { get; init; }
    /// <summary>Party race or party duel.</summary>
    public PartySession? Party { get; init; }
    public bool PartyDuel { get; init; }
    /// <summary>Time trial: ghosts to show and whether to record one. The gap on screen is to the first ghost.</summary>
    public Ghost[] Ghosts { get; init; } = [];
    public bool Record { get; init; }
    /// <summary>Paint id written into the recorded ghost.</summary>
    public string PaintId { get; init; } = "yard";
    /// <summary>Looks per craft index (paint, parts, scars). Null uses the season's paint and scars, or the pilot's own.</summary>
    public Func<int, CraftLook?>? Look { get; init; }
    /// <summary>Course fly-by before the countdown. Skippable.</summary>
    public bool Intro { get; init; } = true;
    /// <summary>Set when others drive on machines of their own. Config must be the room's.</summary>
    public NetRace? Net { get; init; }
}

/// <summary>Failed: the race could not be built. Nothing was driven, and the outcome has no simulation.</summary>
public enum RaceExit { Finished, Restart, Quit, Failed }
/// <summary>What the front end gets back. Rows is null unless the race was run to its end. Sim is null only when Exit is Failed. Exit is never Restart: the host does that itself.</summary>
public sealed record RaceOutcome(RaceExit Exit, RaceSim Sim, ResultRow[]? Rows, Ghost? Ghost, IReadOnlyDictionary<int, CraftLook> Looks);

/// <summary>
/// Runs one race from fade-in to chequered flag: wires RaceView to grudges, radio, prompts, pause, ghosts and duels.
/// The front end adds it to the tree, waits for Done, then frees it. The world is built two frames after entering the tree,
/// behind a curtain with the course's name on it; View is null until then.
/// It feeds Request.Watch and Party.Live every tick, so nobody else may. It never calls Complete or FinishRace: those are the caller's.
/// </summary>
public partial class RaceHost(RaceRequest request) : Node
{
    static readonly Action<Node, Action<RaceExit?>> OpenPause = (at, done) => PauseMenu.Open(at, done);

    enum Phase : byte { Curtain, Warm, Wait, Intro, Race, Over, Done }
    const float StripShare = .172f, FinishHold = 3.2f;
    /// <summary>Kept for the whole session, so no line repeats until all have been heard.</summary>
    public static readonly LinePicker Lines = new((ulong)DateTime.Now.Ticks);

    public RaceRequest Request { get; } = request;
    public RaceView View { get; private set; } = null!;
    public event Action<RaceOutcome>? Done;
    /// <summary>The world stands and View can be used.</summary>
    public event Action? Built;

    // Developer switches, set before the host enters the tree.
    /// <summary>The computer drives player craft too.</summary>
    public bool Auto { get; init; }
    /// <summary>Time is stepped by hand: no curtain, no fly-by.</summary>
    public bool Manual { get; init; }
    public int Rush { get; init; }
    /// <summary>How the computer drives Seven when it does: the walk plays seasons rough, clean or badly with it. Null is an average driver.</summary>
    public RivalProfile? Hands { get; set; }
    /// <summary>Puts a hand-stepped host at the start of the fly-by.</summary>
    internal void StageIntro() { View.Hold(PauseWhy.Intro, true); StartIntro(); }
    internal bool Racing => _phase == Phase.Race;

    Phase _phase; int _frames; float _over, _resume; bool _menu; ulong _menuAt; double _limitShown = -1; ResultRow[]? _rows;
    readonly RaceOverlay _top = new(StripOf(request)); readonly List<IRaceDesk> _desks = []; readonly List<GhostCraft> _ghosts = []; GhostRecorder? _rec; Flyby[] _fly = []; Task? _jit;
    RaceConfig Config => Request.Config; NetRace? Net => Request.Net;
    static float StripOf(RaceRequest r) => r is { Net: null, PartyDuel: true, Party: { } p } && DuelStrip.Needed(p) ? StripShare : 0;

    // ---------------------------------------------------------------- opening
    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 5, Name = "Overlay" }; AddChild(layer); layer.AddChild(_top); PlayerInput.PadRestored += OnPadBack;
        if (Manual) { if (!TryBuild()) return; _phase = Phase.Race; View.Hold(PauseWhy.Intro, false); _top.Curtain = 0; Opening(); Built?.Invoke(); return; }
        string name = Config.Course.Name; _top.Title(name, Where(), Goals(), "", 99);
        // The rules get their first run on another thread: it compiles them and works out the racing lines while the world is built.
        var cfg = Config; _jit = Task.Run(() => { var s = new RaceSim(cfg); var p = Rivals.Field(s, Difficulty.Normal); var inp = new CraftInput[p.Length]; for (int t = 0; t < 1500; t++) { for (int i = 0; i < p.Length; i++) inp[i] = p[i].Think(s, s.Craft[i]); s.Tick(inp); } });
    }
    public override void _ExitTree() { PlayerInput.PadRestored -= OnPadBack; try { _jit?.Wait(3000); } catch (AggregateException e) { GD.PushWarning($"The rehearsal failed: {e.InnerException?.Message}"); } }

    /// <summary>Builds the race, or ends it at once with Failed. Logged once, and nobody is left waiting behind the curtain.</summary>
    bool TryBuild()
    {
        try { Build(); return true; }
        catch (Exception e)
        {
            GD.PushError($"The race on {Config.Course.Id} could not be built: {e}"); _phase = Phase.Done; if (IsInstanceValid(View)) { View.Ticked -= OnTick; View.Presented -= Frame; View.RaceOver -= OnOver; View.ProcessMode = ProcessModeEnum.Disabled; }
            Done?.Invoke(new(RaceExit.Failed, null!, null, null, new Dictionary<int, CraftLook>())); return false;
        }
    }
    void Build()
    {
        Sound.Init();
        View = new RaceView(Config, Auto, Field, Net) { Look = Request.Look ?? (Request.Campaign is { } c ? RaceLooks.For(c, Config) : null), NameOf = Request.Party is { } p ? PartyName : null, Strip = StripOf(Request), Manual = Manual, Rush = Rush };
        View.Hold(PauseWhy.Intro, true); AddChild(View); MoveChild(View, 0); View.Ticked += OnTick; View.Presented += Frame; View.RaceOver += OnOver; if (View.Fault is { } f) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(f); if (!Manual && WorldEnv.MayAdapt) WorldEnv.Current?.GoLive();
        if (StripOf(Request) > 0) { var strip = new CanvasLayer { Layer = 1, Name = "Strip" }; AddChild(strip); strip.AddChild(new DuelStrip(Request.Party!, StripShare)); }
        for (int i = 0; i < Request.Ghosts.Length; i++) { var g = new GhostCraft(View, Request.Ghosts[i], i); View.World.AddChild(g); _ghosts.Add(g); }
        if (View.Spare is { } sp && Request.Party is { } night) sp.Debts = () => Owed(night);
        _top.Below = View.Panes.Length == 2; Staff();
    }
    int _owedKey = -1; string? _owed;
    /// <summary>The largest debt between two people on this sofa, in words. Rebuilt only when it changes.</summary>
    string? Owed(PartySession n)
    {
        if (n.Live is not { } g) return null; var craft = View.Sim.Craft; int most = 0, key = 0;
        for (int a = 0; a < craft.Length; a++) for (int b = 0; b < craft.Length; b++) if (a != b && craft[a].Player >= 0 && craft[b].Player >= 0 && g.Owes(a, b) is var m && m > most) { most = m; key = m * 10000 + a * 100 + b; }
        if (key == _owedKey) return _owed; _owedKey = key; int from = key / 100 % 100, to = key % 100; return _owed = most == 0 ? "Nobody owes anybody. Yet" : $"{PartyName(from)} owes {PartyName(to)} {most}";
    }
    string? PartyName(int craft)
    {
        var n = Request.Party!; if (!Request.PartyDuel) return n.NameOf(n.IdOf(craft));
        return n.Duel is { } d ? n.NameOf(craft == 0 ? d.Owed : d.Debtor) : null;
    }
    /// <summary>The drivers. A season sets their skill from the event and their mood from the grudge book.</summary>
    IPilot[] Field(RaceSim sim)
    {
        int me = Array.FindIndex(sim.Craft, c => c.Player == 0); RivalProfile? Own(int i) => i == me ? Hands : null;
        if (Request.Campaign is not { } c) return Rivals.Field(sim, Request.Difficulty, null, Own);
        var ev = Request.Event ?? (c.Data.Duel is { } d ? c.Event(d.Event) : c.Event(c.Current));
        int Score(int i) => Config.Wait is { } w && w.Craft == i ? w.Grudge : c.Data.Grudges.Score(Config.Entrants[i].PilotId);
        var field = Rivals.Field(sim, c.RivalSkill(ev), Request.Difficulty, Score, Own);
        // A computer in Seven's seat leaves friends alone, as a person would.
        if (Hands != null && me >= 0) for (int i = 0; i < field.Length; i++) if (i != me) field[me].Mind.Grudge[i] = MathF.Min(0, Score(i));
        return field;
    }
    void Staff()
    {
        _desks.Clear(); _rec = Request.Record ? new(View.Panes[0].Craft.Index) : null;
        if (Request.Campaign != null && Request.Watch != null) _desks.Add(new SeasonDesk(View, Request, Lines));
        else if (Request.Party is { } night && !Request.PartyDuel) _desks.Add(new PartyDesk(View, night));
        if (Request.Ghosts.Length > 0 || Config.Mode is RaceMode.Elimination or RaceMode.Teams) _desks.Add(new ModeDesk(View, Request.Ghosts.FirstOrDefault()));
    }

    string Where()
    {
        var c = Config.Course; string place = c.Place switch { Place.Works => "The Works", Place.Sump => "The Sump", Place.Haul => "Stacks to sea", _ => "The Stacks" }; int laps = c.Main.Closed ? Config.Laps > 0 ? Config.Laps : c.Laps : 0;
        string mode = Config.Mode switch { RaceMode.Elimination => "Elimination", RaceMode.Teams => "Pairs", RaceMode.TimeAttack => "Against the clock", RaceMode.Practice => "Practice", RaceMode.Duel => "Duel", _ => "" };
        return string.Join(". ", ((string[])[Request.Event?.Name is { } n && n != c.Name && Config.Mode != RaceMode.Duel ? n : "", place, Config.Mode == RaceMode.Practice || laps == 0 ? "" : laps == 1 ? "One lap" : $"{laps} laps", $"{Config.Class} class", mode]).Where(s => s != ""));
    }
    /// <summary>False on one run or a single lap, where a knockout goes by the distance.</summary>
    bool Laps => Config.Course.Main.Closed && (Config.Laps > 0 ? Config.Laps : Config.Course.Laps) > 1;
    string[] Goals()
    {
        if (Config.Mode == RaceMode.Duel) return [Request.PartyDuel ? "Winner borrows a part" : Request.Campaign != null ? "The loser hands over a part" : "First over the line"];
        if (Request.Campaign is { } c && Request.Event is { } e) return ["Goal: " + c.TargetText(e, Config.Course), "Bonus: " + e.Bonus.Text];
        return Config.Mode switch { RaceMode.Elimination => Config.Entrants.Count(e => e.Player >= 0) > 1 ? [Laps ? "After lap one, last place goes out three times a lap" : "Last place goes out, again and again", "Out? Come back as salvage and settle scores"] : [Laps ? "Each time the leader starts a lap, last place goes out" : "Last place goes out at half way, and again at three quarters"], RaceMode.Teams => ["Your points and your partner’s count together"], _ => [] };
    }
    void StartIntro()
    {
        _phase = Phase.Intro; WorldEnv.FreeLook = true; _fly = [.. View.Panes.Select((_, i) => new Flyby(View.Sim, i))];
        for (int i = 0; i < _fly.Length; i++) { View.Panes[i].CameraPass = _fly[i].Pass; View.Panes[i].Hud.Visible = false; }
        _top.Title(Config.Course.Name, Where(), Goals(), $"{PlayerInput.Glyph(0, Act.Accept)}: skip", Flyby.Length);
    }
    void ToGrid()
    {
        foreach (var p in View.Panes) { p.CameraPass = null; p.Hud.Visible = true; p.Camera.On(new RaceEvent(Ev.Reset, p.Craft.Index, -1, 0, default)); }
        WorldEnv.FreeLook = false; _fly = []; _top.EndTitle(); _top.Curtain = MathF.Max(_top.Curtain, .9f); _phase = Phase.Race; View.Hold(PauseWhy.Intro, false); Opening(); if (_away) Pause();
    }
    /// <summary>One line over the race: somebody came or left.</summary>
    public void Say(string s) { if (_phase is Phase.Race or Phase.Over) _top.Banner(s, "", 3); }
    bool _away; string _missing = ""; ScreenHost? _pages;
    bool _opening;
    /// <summary>First words on the grid, also after a restart.</summary>
    void Opening()
    {
        if (Config.Mode != RaceMode.Duel) return;
        string rival = Request.Campaign?.Data.Duel?.Rival is { } r ? Pilots.Get(r).Short : ""; _top.Banner("Settle it", Request.PartyDuel ? "Winner borrows a part" : rival != "" ? "One lap. Loser hands over a part" : "One lap", Config.Countdown - .35f); _opening = true; Sound.Sting("duel_sting");
    }

    // ---------------------------------------------------------------- running
    public override void _Process(double delta)
    {
        if (_phase == Phase.Curtain) { _top.Frame((float)delta); if (++_frames == 3) { if (!TryBuild()) return; _phase = Phase.Warm; _frames = 0; _top.Warming = View.Panes[0].Hud.M; Built?.Invoke(); } return; }
        if (_phase == Phase.Done || Manual) return; if (Net is { Ended: true }) { Finish(RaceExit.Quit); return; }
        if (_phase == Phase.Intro && Skip()) { foreach (var f in _fly) f.Skip(); Sound.Ui("confirm"); }
        else if (_phase == Phase.Race && !_menu && Engine.GetProcessFrames() - _menuAt > 3 && PlayerInput.Pressed(Act.Pause)) Pause();
        else if (_phase == Phase.Over && _over > .7f && Skip()) _over = FinishHold;
    }
    static bool Skip() => PlayerInput.Pressed(Act.Accept) || PlayerInput.Pressed(Act.Pause);

    void OnTick(RaceSim sim)
    {
        if (_phase >= Phase.Over) return;
        foreach (var d in _desks) d.Tick(sim); _rec?.Tick(sim);
        foreach (var e in sim.Events) if (e.Kind == Ev.Finished && (Net == null ? sim.Craft[e.A].Player >= 0 : View.InPane(View.Sim.Craft[e.A]))) _top.Flag();
        // The minute is up: stop the race where it stands, so the order cannot change while the flag is out.
        if (Request.PartyDuel && !sim.Over && PartySession.DuelOver(sim)) { View.Hold(PauseWhy.Other, true); _top.Flag(); _top.Banner("Time", "Whoever is ahead wins", FinishHold); OnOver(); }
    }
    void OnOver() { if (_phase >= Phase.Over) return; _rows = View.Sim.Results(); _phase = Phase.Over; _over = 0; _top.Count(""); }

    /// <summary>Once per frame, after the race has been drawn.</summary>
    void Frame(float dt)
    {
        if (_opening && View.Sim.Clock > 0) { _opening = false; _top.EndBanner(); }
        foreach (var g in _ghosts) g.Frame();
        switch (_phase)
        {
            case Phase.Warm:
                // Six frames behind the curtain with one of everything in view.
                foreach (var p in View.Panes) View.Fx.Warm(p.Camera);
                if (++_frames >= 6 && (_jit?.IsCompleted ?? true) && WorldEnv.Current is not { Probing: true }) { _top.Warming = null; if (Net != null) { Net.Loaded(); _phase = Phase.Wait; } else if (Request.Intro && Rush == 0) StartIntro(); else ToGrid(); }
                break;
            // Everyone starts together, so the curtain stays down until the last machine has built the course.
            case Phase.Wait: if (Net!.Go) ToGrid(); else if (Net.Missing() is var m && m != _missing) { _missing = m; _top.Title(Config.Course.Name, Where(), Goals(), m, 99); } break;
            case Phase.Intro: if (_fly[0].Over || View.PadGone) ToGrid(); break; // The message about a lost pad hangs on the race picture, which the fly-by hides.
            case Phase.Race: Clock(); break;
            // Only the host counts the points. The others stay on the road until the table arrives.
            case Phase.Over: _over += dt; if (_over >= FinishHold && Net is not { Guest: not null }) { Finish(RaceExit.Finished); return; } break;
        }
        if (!View.Frozen) foreach (var d in _desks) d.Frame(dt);
        if (_resume > 0) { _resume -= dt; _top.Count(_resume <= 0 ? "" : Digits[Math.Clamp((int)MathF.Ceiling(_resume / ResumeStep), 0, 3)]); if (_resume <= 0) View.Hold(PauseWhy.Resume, false); }
        if (_phase > Phase.Wait) _top.Curtain = Mathf.MoveToward(_top.Curtain, 0, dt * 2.6f);
        _top.Frame(dt);
    }
    static readonly string[] Digits = ["", "1", "2", "3"];
    static readonly string[] Seconds = [.. Enumerable.Range(0, 16).Select(i => i.ToString())];
    /// <summary>The last fifteen seconds of a party duel are counted down between the panes.</summary>
    void Clock()
    {
        if (!Request.PartyDuel || _resume > 0) return; double left = Math.Ceiling(MetaRules.PartyDuelLimit - View.Sim.Clock); if (left == _limitShown) return;
        _limitShown = left; _top.Count(left is > 0 and <= 15 ? Seconds[(int)left] : "");
    }

    // ---------------------------------------------------------------- pausing
    const float ResumeStep = .4f;
    /// <summary>Stops the race for everybody and opens the menu.</summary>
    public void Pause()
    {
        if (_menu || _phase != Phase.Race) return; _menu = true; if (Net != null) { Net.Menu = true; Sound.Ui("pause"); _pages = PauseMenu.OpenShared(this, Net, Answer); return; } _resume = 0; _top.Count(""); View.Hold(PauseWhy.Resume, false); View.Hold(PauseWhy.Menu, true); Sound.RadioStop(); Sound.Ui("pause"); OpenPause(this, Answer);
    }
    void Answer(RaceExit? what)
    {
        if (!_menu) return; _menu = false; _menuAt = Engine.GetProcessFrames(); if (Net != null) { Net.Menu = false; if (what == RaceExit.Quit) Finish(RaceExit.Quit); return; }
        if (what == RaceExit.Restart) { Restart(); return; }
        if (what == RaceExit.Quit) { Finish(RaceExit.Quit); return; }
        View.Hold(PauseWhy.Menu, false); Ease();
    }
    /// <summary>Hands on the controls again before anything moves.</summary>
    void Ease() { if (View.PadGone || _menu || View.Sim.Clock < 0) return; View.Hold(PauseWhy.Resume, true); _resume = ResumeStep * 3; }
    void OnPadBack(int player) { if (_phase == Phase.Race && (View.Holds & PauseWhy.Pad) != 0) Ease(); }
    public override void _Notification(int what)
    {
        // Away before the start: the grid waits in the pause menu instead of leaving without its driver.
        if (what == NotificationApplicationFocusIn) { _away = false; if (Net != null) Net.Away = false; } if (what != NotificationApplicationFocusOut || Auto || Manual) return; if (Net != null) { Net.Away = true; return; } _away = true; if (_phase == Phase.Race) Pause();
    }

    /// <summary>Straight back to the grid in the world that is already built. Nothing of the run is kept.</summary>
    public void Restart()
    {
        if (_phase is not (Phase.Race or Phase.Over)) return;
        Request.Watch?.Restart(); if (!Request.PartyDuel) Request.Party?.RestartRace();
        Sound.RadioStop(); View.Restart(); Staff(); _top.Clear(); _top.Curtain = .9f; _rows = null; _resume = 0; _limitShown = -1; _over = 0; _phase = Phase.Race; Opening();
    }
    void Finish(RaceExit exit)
    {
        if (_phase == Phase.Done) return; _phase = Phase.Done; if (IsInstanceValid(_pages)) _pages!.QueueFree(); Sound.RadioStop(); View.SetProcess(false);
        var looks = View.Visuals.ToDictionary(v => v.Craft.Index, v => v.Look);
        Done?.Invoke(new(exit, View.Sim, exit == RaceExit.Finished ? _rows : null, exit == RaceExit.Finished ? _rec?.Finish(View.Sim, Request.PaintId) : null, looks));
    }
}
