using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>A recorded run shown as a see-through craft. Fades when the player is right behind or inside it, so it never hides the road.</summary>
public partial class GhostCraft : Node3D
{
    static readonly StringName PStrength = "strength"; static Shader? _shader;
    readonly Ghost _g; readonly RaceView _v; readonly ShaderMaterial _mat; readonly CraftVisual _body;
    public GhostCraft(RaceView view, Ghost ghost, int n)
    {
        _g = ghost; _v = view; Name = "Ghost" + n; _mat = new ShaderMaterial { Shader = _shader ??= GD.Load<Shader>("res://shaders/race_ghost.gdshader") };
        if (n > 0) _mat.SetShaderParameter("tint", new Color("d8b98a"));
        _body = CraftVisual.CreateDisplay(ghost.PilotId, CraftLook.Default(ghost.PilotId) with { HasSkids = view.Sim.Course.Water != null }); _body.DisplayThrottle = .55f; AddChild(_body); Shell(_body); Visible = false;
    }
    void Shell(Node n)
    {
        if (n is MeshInstance3D m) { if (n.Name == "Flames") m.Visible = false; else { m.MaterialOverride = _mat; m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } }
        foreach (var c in n.GetChildren()) Shell(c);
    }
    public void Frame()
    {
        // On the grid it waits with everyone else.
        bool on = _g.Sample(Math.Max(0, _v.ShownClock), out var p); Visible = on; if (!on) return;
        Transform = new(Conv.BasisOf(p.Fwd.G(), p.Up.G()), p.Pos.G()); var pane = _v.Panes[0]; float d = Math.Min(p.Pos.G().DistanceTo(_v.Visuals[pane.Craft.Index].Shown.Origin), p.Pos.G().DistanceTo(pane.Camera.GlobalPosition));
        _mat.SetShaderParameter(PStrength, Mathf.SmoothStep(3.5f, 14, d));
    }
}
