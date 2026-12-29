using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>One player's share of the screen: viewport, chase camera and HUD.</summary>
public partial class PlayerPane : SubViewportContainer
{
    public Craft Craft { get; private set; } = null!;
    public SubViewport View { get; } = new();
    public ChaseCamera Camera { get; } = new();
    public Hud Hud { get; private set; } = null!;
    int _count;
    /// <summary>Last word on the camera each frame, after the chase view is set. For the fly-by and glances.</summary>
    public Action<PlayerPane, float>? CameraPass;

    /// <summary>strip leaves that share of the height free at the bottom.</summary>
    public static PlayerPane[] Layout(RaceView race, Craft[] who, float strip = 0)
    {
        // 1: full. 2: side by side. 3-4: quarters.
        var root = new Control { Name = "Panes", MouseFilter = MouseFilterEnum.Ignore }; root.SetAnchorsPreset(LayoutPreset.FullRect); root.AnchorBottom = 1 - strip; race.AddChild(root);
        int cols = who.Length == 1 ? 1 : 2, rows = who.Length > 2 ? 2 : 1;
        if (who.Length == 3) { race.Spare = new SparePane(race) { AnchorLeft = .5f, AnchorTop = .5f, AnchorRight = 1, AnchorBottom = 1, OffsetLeft = 3, OffsetTop = 3 }; root.AddChild(race.Spare); }
        return [.. who.Select((c, i) =>
        {
            var p = new PlayerPane { Craft = c, Stretch = true, MouseFilter = MouseFilterEnum.Ignore, _count = who.Length };
            float g = who.Length > 1 ? 3 : 0;
            p.AnchorLeft = i % cols / (float)cols; p.AnchorRight = p.AnchorLeft + 1f / cols; p.AnchorTop = i / cols / (float)rows; p.AnchorBottom = p.AnchorTop + 1f / rows;
            p.OffsetLeft = i % cols > 0 ? g : 0; p.OffsetTop = i / cols > 0 ? g : 0; p.OffsetRight = i % cols < cols - 1 ? -g : 0; p.OffsetBottom = i / cols < rows - 1 || strip > 0 ? -3 : 0;
            root.AddChild(p); p.AddChild(p.View);
            p.View.World3D = race.World.GetWorld3D(); p.View.AudioListenerEnable3D = i == 0;
            p.View.AddChild(p.Camera); p.Camera.Setup(race.Visuals[c.Index], race.Sim); p.Camera.Current = true;
            WorldEnv.Attach(p.Camera, p.View, p, c);
            p.Hud = new Hud(race, c, who.Length); p.AddChild(p.Hud);
            return p;
        })];
    }
    /// <summary>A clean HUD and a camera that jumps to the grid.</summary>
    public void Restart(RaceView race)
    {
        RemoveChild(Hud); Hud.Free(); AddChild(Hud = new Hud(race, Craft, _count)); CameraPass = null;
        Camera.On(new RaceEvent(Ev.Reset, Craft.Index, -1, 0, default));
    }
    public void On(in RaceEvent e) { Camera.On(e); Hud.On(e); }
    static bool _warned;
    /// <summary>
    /// Vector3.Slerp throws when two directions are almost the same, and the chase camera uses it on the craft's up vector. The camera then
    /// keeps its last view for that frame, instead of the whole picture stopping. The cause is in ChaseCamera; once it is fixed there this can go.
    /// </summary>
    void Chase(float dt)
    {
        try { Camera.Present(dt); }
        catch (ArgumentException e) { if (!_warned) { _warned = true; GD.PushWarning("Chase camera skipped a frame: " + e.Message); } }
    }
    public void Present(float alpha, float dt) { Chase(dt); CameraPass?.Invoke(this, dt); long t = System.Diagnostics.Stopwatch.GetTimestamp(), b = GC.GetAllocatedBytesForCurrentThread(); Hud.Present(dt); HudTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t; HudBytes += GC.GetAllocatedBytesForCurrentThread() - b; }
    /// <summary>What the HUD logic cost so far, for the soak report. Drawing comes on top.</summary>
    public static long HudTicks, HudBytes;
}
