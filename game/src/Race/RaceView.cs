using Godot;
using Sootline.Core;
using Sootline.Net;
namespace Sootline.Game;

/// <summary>Who is holding the race still. Any one of them is enough.</summary>
[Flags] public enum PauseWhy : byte { None = 0, Menu = 1, Pad = 2, Resume = 4, Intro = 8, Other = 16 }

/// <summary>Runs one RaceSim at 60 Hz and presents it: world, craft, effects, sound and one viewport per player.</summary>
public partial class RaceView : Node
{
    public RaceSim Sim { get; }
    public CraftVisual[] Visuals { get; private set; } = [];
    public PlayerPane[] Panes { get; private set; } = [];
    /// <summary>The free quarter when three play. Null otherwise.</summary>
    public SparePane? Spare { get; internal set; }
    public Node3D World { get; } = new() { Name = "World" };
    public bool AutoDrive;
    /// <summary>Developer captures step time by hand, so every picture is repeatable.</summary>
    public bool Manual;
    /// <summary>Developer soak runs: ticks to run in every frame, whatever the clock says. 0 is real time.</summary>
    public int Rush;
    /// <summary>Developer clips: a scripted hand for some craft. Null leaves the craft to its driver.</summary>
    public Func<RaceSim, Craft, CraftInput?>? Hand;
    /// <summary>Stages one effect for the --fxdemo switch.</summary>
    public FxDemo? Demo;
    public FxDirector Fx => _fx;
    /// <summary>Paint, parts and scars per craft. Null keeps the pilot's own.</summary>
    public Func<int, CraftLook?>? Look { get; init; }
    /// <summary>What a craft's driver is called on screen, where it is not the pilot's name or the player's number.</summary>
    public Func<int, string?>? NameOf { get; init; }
    /// <summary>Share of the screen height kept free under the panes, for the party duel's spectators.</summary>
    public float Strip { get; init; }

    /// <summary>Set when others race on machines of their own.</summary>
    public NetRace? Net { get; }
    /// <summary>Which of this machine's players drives this craft: the device to read and the pane to use. -1 for the computer and for people elsewhere.</summary>
    public int LocalOf(Craft c) => Net == null ? c.Player : c.Player >= 0 && c.Player == Net.Seat ? 0 : -1;
    /// <summary>Somebody at this screen looks over this craft's shoulder.</summary>
    public bool InPane(Craft c) { foreach (var p in Panes) if (p.Craft == c) return true; return false; }

    readonly IPilot[] _pilots; readonly CraftInput[] _inputs; readonly Func<RaceSim, IPilot[]> _field; double _acc;
    FxDirector _fx = null!; AudioDirector _audio = null!;
    public event Action? RaceOver;
    /// <summary>Raised after every simulation tick, before events are cleared. Grudges and radio listen here.</summary>
    public event Action<RaceSim>? Ticked;
    /// <summary>Raised after everything has been shown, once per frame, with the seconds that passed on screen.</summary>
    public event Action<float>? Presented;

    /// <summary>Race clock of the picture on screen, between the last two ticks. Ghosts move by it.</summary>
    public float ShownClock { get; private set; }
    public PauseWhy Holds { get; private set; }
    public void Hold(PauseWhy why, bool on) { Holds = on ? Holds | why : Holds & ~why; World.ProcessMode = Frozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit; }
    /// <summary>A stopped picture: nothing moves, not even the rain. The fly-by holds the race but not the world.</summary>
    public bool Frozen => (Holds & (PauseWhy.Menu | PauseWhy.Pad | PauseWhy.Resume)) != 0;
    /// <summary>Set to stop the simulation while menus are open.</summary>
    public bool Paused { get => (Holds & ~PauseWhy.Intro) != 0; set => Hold(PauseWhy.Other, value); }

    public RaceView(RaceConfig cfg, bool autoDrive, Difficulty difficulty = Difficulty.Normal, Func<int, RivalMind?>? mind = null) : this(cfg, autoDrive, s => Rivals.Field(s, difficulty, mind)) { }
    /// <summary>field makes the drivers, one per craft. It is asked again after every restart.</summary>
    public RaceView(RaceConfig cfg, bool autoDrive, Func<RaceSim, IPilot[]> field, NetRace? net = null)
    {
        Net = net; Sim = net?.Sim ?? new RaceSim(cfg); AutoDrive = autoDrive; _field = field;
        _pilots = [.. field(Sim)]; _inputs = new CraftInput[Sim.Craft.Length];
    }
    /// <summary>Someone in this race has lost their pad. Read live, so it also holds for a pad that died in a menu or behind the curtain.</summary>
    public bool PadGone { get { foreach (var p in Panes) if (LocalOf(p.Craft) is >= 0 and var i && !p.Craft.Finished && p.Craft.State != CraftState.Eliminated && PlayerInput.IsLost(i)) return true; return false; } }
    public IPilot Pilot(int craft) => _pilots[craft];

    /// <summary>What went wrong while the world was built, or null. The engine would only write it down and carry on with half a race, so RaceHost asks.</summary>
    public Exception? Fault { get; private set; }
    /// <summary>Tests set this to see how a race that cannot be built ends.</summary>
    internal static bool FailNext;
    public override void _Ready()
    {
        try { Raise(); if (Panes.Length == 0) throw new InvalidOperationException("The race has no view."); }
        catch (Exception e) { Fault = e; SetProcess(false); ProcessMode = ProcessModeEnum.Disabled; }
    }
    void Raise()
    {
        AddChild(World); if (FailNext) { FailNext = false; throw new InvalidOperationException("A test asked for a race that cannot be built."); }
        World.AddChild(WorldBuilder.Build(Sim));
        Visuals = [.. Sim.Craft.Select(c => CraftVisual.Create(c, LocalOf(c) >= 0))];
        foreach (var v in Visuals) { World.AddChild(v); Dress(v); }
        MakeEffects();
        var players = Sim.Craft.Where(c => LocalOf(c) >= 0).OrderBy(c => c.Player).ToArray();
        // Whoever only watches sees both sides of a duel, or a race over the shoulder of the first person on the grid.
        if (players.Length == 0 && Net != null) players = [.. Sim.Craft.Where(c => c.Player >= 0 || Sim.Config.Mode == RaceMode.Duel).Take(Sim.Config.Mode == RaceMode.Duel ? 2 : 1)];
        if (players.Length == 0) players = [Sim.Craft[0]];
        PlayerInput.EnsureAssigned(Math.Max(0, players.Max(LocalOf)) + 1);
        Panes = PlayerPane.Layout(this, players, Strip);
    }
    void Dress(CraftVisual v)
    {
        if (Look?.Invoke(v.Craft.Index) is { } look) v.ApplyLook(look with { HasMast = v.Craft.HasMast }); else if (v.Look != v.Fresh) v.ApplyLook(v.Fresh);
        v.Dress(Sim.Course);
    }
    void MakeEffects()
    {
        World.AddChild(_fx = new FxDirector(this)); FxDirector.SkyFlash = WorldEnv.Flash; AddChild(_audio = new AudioDirector(this));
        _fx.NearMiss = (i, off) => { foreach (var p in Panes) if (p.Craft.Index == i) { p.Camera.Buffet(off.Normalized()); _audio.NearMiss(i, off); } };
    }

    /// <summary>
    /// Same race from the grid. The world, craft and viewports stay; only the simulation, drivers, effects, sound and HUDs start fresh.
    /// </summary>
    public void Restart()
    {
        Sim.Restart(); _field(Sim).CopyTo(_pilots, 0); Array.Clear(_inputs); _acc = 0;
        World.RemoveChild(_fx); _fx.Free(); RemoveChild(_audio); _audio.Free(); MakeEffects();
        foreach (var v in Visuals) { Dress(v); v.BeginTick(); }
        foreach (var p in Panes) p.Restart(this);
        foreach (var w in new[] { PauseWhy.Menu, PauseWhy.Pad, PauseWhy.Resume, PauseWhy.Other }) Hold(w, false);
    }
    public override void _ExitTree() { if (FxDirector.SkyFlash == WorldEnv.Flash) FxDirector.SkyFlash = null; }

    void Step()
    {
        foreach (var c in Sim.Craft) _inputs[c.Index] = Net?.Host is { } h ? Shared(h, c) : Hand?.Invoke(Sim, c) ?? (c.Player < 0 || AutoDrive || c.Finished ? _pilots[c.Index].Think(Sim, c) : PlayerInput.Read(Sim, c));
        foreach (var v in Visuals) v.BeginTick();
        Demo?.Drive(Sim, _inputs);
        Sim.Tick(_inputs); Net?.Host?.Ticked(_inputs); bool over = false;
        foreach (var e in Sim.Events) over |= Show(e);
        Ticked?.Invoke(Sim); _fx.Tick();
        if (over) RaceOver?.Invoke();
    }
    bool Show(in RaceEvent e)
    {
        _fx.On(e); _audio.On(e); foreach (var v in Visuals) v.On(e, Visuals);
        foreach (var p in Panes) p.On(e);
        return e.Kind == Ev.RaceOver;
    }

    // ---------------------------------------------------------------- with others on machines of their own
    /// <summary>Input for one craft on the host: our own hands, a guest's, or the computer's. Rounded, so that every machine uses the same numbers.</summary>
    CraftInput Shared(HostRace h, Craft c)
    {
        CraftInput? i = c.Finished || c.Player < 0 ? null : c.Player == Net!.Seat ? Mine(c) : h.Remote(c.Player); return (i ?? _pilots[c.Index].Think(Sim, c)).Rounded();
    }
    CraftInput Mine(Craft c) => AutoDrive || Net!.HandsOff || PadGone ? _pilots[c.Index].Think(Sim, c) : PlayerInput.Read(Sim, c, 0);
    Action<RaceSim>? _onTruth;
    /// <summary>One frame on a guest's machine. The race on screen starts again from the newest news, then runs ahead with our own input.</summary>
    void Follow(GuestRace g, double delta)
    {
        _onTruth ??= s => Ticked?.Invoke(s); var me = Array.Find(Sim.Craft, c => LocalOf(c) >= 0);
        for (int n = g.Clock(delta, Net!.Trip); n > 0 && Holds == 0; n--)
        {
            int known = g.Known; g.Rewind(_onTruth); for (int i = 0; i < Visuals.Length; i++) { Visuals[i].Nudge(g.Jump[i].G()); Visuals[i].BeginTick(); }
            // Whoever comes late gets a whole race at once. Only what it has come to counts, not a minute of bangs in one frame.
            bool on = g.Step(me == null || me.Finished ? default : Mine(me)), over = false, late = g.Known - known > 60; foreach (var e in g.Events) if (!late) over |= Show(e); else over |= e.Kind == Ev.RaceOver;
            _fx.Tick(); if (over) RaceOver?.Invoke(); if (!on) break;
        }
        Show(g.Between, (float)Math.Min(delta, .1));
    }
    public void FastForward(float seconds) { for (int i = 0; i < seconds * Tuning.TickRate; i++) Step(); }

    /// <summary>Runs and presents tick by tick without waiting for the screen, so cameras and trails settle as they would live.</summary>
    public void Advance(float seconds)
    { for (int i = 0, n = Mathf.RoundToInt(seconds * Tuning.TickRate); i < n; i++) { if (Holds == 0) Step(); Show(1, Tuning.Dt); } }

    public override void _Process(double delta)
    {
        if (Manual) return;
        bool gone = Net == null && !Sim.Over && PadGone; if (gone != ((Holds & PauseWhy.Pad) != 0)) Hold(PauseWhy.Pad, gone);
        if (Rush > 0) { for (int i = 0; i < Rush && Holds == 0; i++) Step(); Show(1, Mathf.Min(Rush * Tuning.Dt, .033f)); return; }
        Run(delta);
    }
    /// <summary>One frame of play: as many ticks as fit in delta, then the picture between the last two. Clips call it with a made-up frame rate.</summary>
    public void Run(double delta)
    {
        if (Net?.Guest is { } g) { Follow(g, delta); Net.Send(NetGame.Now); return; }
        if (Holds == 0)
        {
            _acc = Math.Min(_acc + delta, .1);
            while (_acc >= Tuning.Dt && Holds == 0) { Step(); _acc -= Tuning.Dt; }
        }
        // After a hitch the picture moves on by as much as the race did. The camera's springs cannot take longer steps.
        Show((float)Math.Min(1, _acc / Tuning.Dt), (float)Math.Min(delta, .1)); Net?.Send(NetGame.Now);
    }
    /// <summary>Draws the current state again without moving time. For warming up.</summary>
    public void Refresh() => Show(1, Tuning.Dt);
    void Show(float a, float dt)
    {
        float shown = Frozen ? 0 : dt; ShownClock = Sim.Clock - Tuning.Dt * (1 - a);
        foreach (var v in Visuals) v.Present(a, shown);
        foreach (var p in Panes) p.Present(a, shown);
        Spare?.Present(shown); _fx.Present(a, shown); _audio.Present(dt); Presented?.Invoke(dt);
    }
}
