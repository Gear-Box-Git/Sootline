using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Presents one craft. BeginTick stores the last pose; Present blends toward the current one.</summary>
public partial class CraftVisual : Node3D
{
    public Craft Craft { get; private set; } = null!;
    /// <summary>Interpolated pose used by cameras and effects.</summary>
    public Transform3D Shown { get; private set; }
    Transform3D _prev; float _roll;
    public static CraftVisual Create(Craft c)
    {
        var v = new CraftVisual { Craft = c, Name = "Craft_" + c.PilotId };
        v.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(3.4f, 1.1f, 6) } });
        v._prev = v.Pose(); return v;
    }
    Transform3D Pose() => new(Conv.BasisOf(Craft.Fwd.G(), Craft.Up.G()), Craft.Pos.G());
    public void BeginTick() => _prev = Pose();
    public void Present(float alpha, float dt)
    {
        var now = Pose();
        Shown = _prev.Origin.DistanceSquaredTo(now.Origin) > 400 ? now : _prev.InterpolateWith(now, alpha);
        _roll = Mathf.Lerp(_roll, -Craft.Steer * .5f, 1 - Mathf.Exp(-9 * dt));
        Transform = Shown * new Transform3D(new Basis(Vector3.Up, Craft.SpinAngle) * new Basis(Vector3.Back, _roll), Vector3.Zero);
        Visible = Craft.State != CraftState.Eliminated;
    }
}
