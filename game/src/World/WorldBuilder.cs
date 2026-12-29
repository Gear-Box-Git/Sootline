using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Everything the parts of one build share.</summary>
public sealed class WorldContext(RaceSim sim, Node3D root)
{
    public readonly RaceSim Sim = sim; public readonly Course Course = sim.Course; public readonly Node3D Root = root;
    public readonly Corridor Roads = new(sim.Course); public readonly Kit Kit = new(); public readonly List<Vector3> Anchors = [];
    public readonly List<LampSlot>[] Lamps = [.. sim.Course.Routes.Select(_ => new List<LampSlot>())];
    public Terrain Land = null!; public PadSet Pads = null!;
    public Rng Rng = new((ulong)sim.Course.SceneSeed);
    public int Quality = Settings.Quality;
    /// <summary>Stretches of the main road that a landmark spans. The random fill leaves them alone.</summary>
    public readonly List<(float a, float b)> Spanned = [];
    public bool Kept(Route r, float s) { if (r.IsMain) foreach (var (a, b) in Spanned) if (s > a && s < b) return true; return false; }
}
/// <summary>A street lamp's light. Energy 0 marks an empty slot.</summary>
public readonly record struct LampSlot(Vector3 Pos, float Energy);

/// <summary>
/// Builds the scenery for any course from its data alone. Purely visual: the simulation never depends on it.
/// Order matters: roads claim space first, then landmarks, then the fill of each place.
/// </summary>
public static class WorldBuilder
{
    /// <summary>Pylon tops of the current course, for lightning. Empty outside The Works.</summary>
    public static IReadOnlyList<Vector3> StormAnchors { get; private set; } = [];
    /// <summary>Developer switch: dress every course as one place. Also --theme works.</summary>
    public static Place? ThemeOverride;
    public static Place ZoneOf(Place z) => ThemeOverride ?? (z == Place.Haul ? Place.Stacks : z);

    public static Node3D Build(RaceSim sim)
    {
        var args = new LaunchArgs(OS.GetCmdlineUserArgs());
        if (args.Has("theme")) ThemeOverride = Enum.Parse<Place>(args.Get("theme", "Stacks"), true);
        if (args.Has("quality")) Settings.Quality = (int)args.Num("quality", 2);
        ulong t0 = Time.GetTicksMsec();
        var root = new Node3D { Name = "Course" }; var c = new WorldContext(sim, root);
        c.Kit.RangeScale = c.Quality switch { 0 => .62f, 1 => .82f, _ => 1f };
        c.Land = new Terrain(c);
        RoadBuilder.Build(c); Furniture.Build(c); Landmarks.Build(c);
        if (c.Roads.Points.Any(p => p.Zone == Place.Stacks)) StacksCity.Build(c);
        if (c.Roads.Points.Any(p => p.Zone == Place.Works)) WorksField.Build(c);
        c.Land.Emit(); c.Pads = new PadSet(c); if (args.Has("stats")) WorldCheck.Run(c, c.Kit.All()); c.Kit.Emit(root);
        if (c.Roads.Points.Any(p => p.Kind == SurfaceKind.Water) && SumpWorld.Build(sim) is { } sea) { root.AddChild(sea); if (args.Has("stats")) WorldCheck.Sea(c, sea); }
        StormAnchors = c.Anchors;
        root.AddChild(new WorldEnv(c));
        if (args.Has("stats")) GD.Print($"STATS world: {c.Kit.Parts} parts, {root.GetChildCount()} nodes, {c.Anchors.Count} pylons, built in {Time.GetTicksMsec() - t0} ms");
        return root;
    }

    /// <summary>Upright frame facing along the road: X right, Y world up, Z back toward the approaching craft.</summary>
    public static Basis Upright(in TrackFrame f) { var z = -new Vector3(f.Fwd.X, 0, f.Fwd.Z).Normalized(); return new(Vector3.Up.Cross(z), Vector3.Up, z); }
    public static Basis Tilted(in TrackFrame f) => new(f.Right.G(), f.Up.G(), -f.Fwd.G());
    public static Vector3 On(in TrackFrame f, float lat, float up = 0) => (f.Pos + f.Right * lat + f.Up * up).G();
}
