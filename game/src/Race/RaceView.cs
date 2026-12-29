using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Runs one RaceSim at 60 Hz and presents it: world, craft, effects, sound and one viewport per player.</summary>
public partial class RaceView : Node
{
    public RaceSim Sim { get; }
    public CraftVisual[] Visuals { get; private set; } = [];
    public PlayerPane[] Panes { get; private set; } = [];
    public Node3D World { get; } = new() { Name = "World" };
    public bool AutoDrive;
    /// <summary>Set to stop the simulation while menus are open.</summary>
    public bool Paused;
    readonly IPilot[] _pilots; readonly CraftInput[] _inputs; double _acc;
    FxDirector _fx = null!; AudioDirector _audio = null!;
    public event Action? RaceOver;

    public RaceView(RaceConfig cfg, bool autoDrive)
    {
        Sim = new RaceSim(cfg); AutoDrive = autoDrive;
        _pilots = [.. Sim.Craft.Select(c => (IPilot)new CruisePilot())]; _inputs = new CraftInput[Sim.Craft.Length];
    }

    public override void _Ready()
    {
        AddChild(World);
        World.AddChild(WorldBuilder.Build(Sim));
        Visuals = [.. Sim.Craft.Select(CraftVisual.Create)];
        foreach (var v in Visuals) { v.Dress(Sim.Course); World.AddChild(v); }
        World.AddChild(_fx = new FxDirector(this));
        AddChild(_audio = new AudioDirector(this));
        var players = Sim.Craft.Where(c => c.Player >= 0).OrderBy(c => c.Player).ToArray();
        if (players.Length == 0) players = [Sim.Craft[0]];
        PlayerInput.EnsureAssigned(players.Max(c => c.Player) + 1);
        Panes = PlayerPane.Layout(this, players);
    }

    void Step()
    {
        foreach (var c in Sim.Craft) _inputs[c.Index] = c.Player < 0 || AutoDrive || c.Finished ? _pilots[c.Index].Think(Sim, c) : PlayerInput.Read(Sim, c);
        foreach (var v in Visuals) v.BeginTick();
        Sim.Tick(_inputs);
        foreach (var e in Sim.Events)
        {
            _fx.On(e); _audio.On(e); foreach (var v in Visuals) v.On(e, Visuals);
            foreach (var p in Panes) p.On(e);
            if (e.Kind == Ev.RaceOver) RaceOver?.Invoke();
        }
    }
    public void FastForward(float seconds) { for (int i = 0; i < seconds * Tuning.TickRate; i++) Step(); }

    public override void _Process(double delta)
    {
        if (!Paused)
        {
            _acc = Math.Min(_acc + delta, .1);
            while (_acc >= Tuning.Dt) { Step(); _acc -= Tuning.Dt; }
        }
        float a = (float)(_acc / Tuning.Dt), dt = (float)delta;
        foreach (var v in Visuals) v.Present(a, dt);
        foreach (var p in Panes) p.Present(a, dt);
        _fx.Present(a, dt); _audio.Present(dt);
    }
}
