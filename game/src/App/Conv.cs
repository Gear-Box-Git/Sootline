using Godot;
namespace Sootline.Game;
/// <summary>Core and Godot share axes: +Y up, forward is -Z in local space.</summary>
public static class Conv
{
    public static Vector3 G(this System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
    public static System.Numerics.Vector3 N(this Vector3 v) => new(v.X, v.Y, v.Z);
    public static Basis BasisOf(Vector3 fwd, Vector3 up) => Basis.LookingAt(fwd, up);
}
