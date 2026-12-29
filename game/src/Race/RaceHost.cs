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
    /// <summary>Time trial: ghosts to show and whether to record one.</summary>
    public Ghost[] Ghosts { get; init; } = [];
    public bool Record { get; init; }
    /// <summary>Looks per craft index (paint, parts, scars). Null uses the pilot default.</summary>
    public Func<int, CraftLook?>? Look { get; init; }
    /// <summary>Seconds of course fly-by before the countdown. Skippable.</summary>
    public bool Intro { get; init; } = true;
}

public enum RaceExit { Finished, Restart, Quit }
/// <summary>What the front end gets back. Rows is null unless the race was run to its end.</summary>
public sealed record RaceOutcome(RaceExit Exit, RaceSim Sim, ResultRow[]? Rows, Ghost? Ghost, IReadOnlyDictionary<int, CraftLook> Looks);

/// <summary>
/// Runs one race from fade-in to chequered flag: wires RaceView to grudges, radio, prompts, pause, ghosts and duels.
/// The front end adds it to the tree, waits for Done, then frees it.
/// </summary>
public partial class RaceHost(RaceRequest request) : Node
{
    public RaceRequest Request { get; } = request;
    public RaceView View { get; private set; } = null!;
    public event Action<RaceOutcome>? Done;

    public override void _Ready()
    {
        View = new RaceView(Request.Config, false, Request.Difficulty);
        View.RaceOver += () => Done?.Invoke(new(RaceExit.Finished, View.Sim, View.Sim.Results(), null, new Dictionary<int, CraftLook>()));
        AddChild(View);
    }
}
