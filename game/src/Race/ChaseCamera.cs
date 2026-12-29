using Godot;
using Sootline.Core;
namespace Sootline.Game;

public partial class ChaseCamera : Camera3D
{
    CraftVisual _v = null!; Vector3 _fwd, _up = Vector3.Up; float _shake, _fov = 72; bool _first = true;
    public void Setup(CraftVisual v) { _v = v; Far = 4000; Near = .2f; }
    public void On(in RaceEvent e)
    {
        int me = _v.Craft.Index;
        if (e.B == me && e.Kind is Ev.RocketHit or Ev.SlamHit or Ev.WaterWallHit or Ev.ChargeBurst) _shake = 1;
        else if (e.A == me && e.Kind == Ev.WallHit) _shake = Mathf.Max(_shake, e.Value * .6f);
    }
    public void Present(float dt)
    {
        var c = _v.Craft; var f = c.Input.LookBack ? -c.Fwd.G() : c.Fwd.G(); var u = c.Up.G();
        if (_first || c.Input.LookBack) { _fwd = f; _up = u; _first = false; }
        _fwd = _fwd.Lerp(f, 1 - Mathf.Exp(-7f * dt)).Normalized(); _up = _up.Lerp(u, 1 - Mathf.Exp(-5f * dt)).Normalized();
        float sp = c.Speed / Tuning.ClassSpeed[3];
        _fov = Mathf.Lerp(_fov, 66 + 18 * sp + (c.TurboOn ? 8 : 0), 1 - Mathf.Exp(-4f * dt)); Fov = _fov;
        _shake = Mathf.MoveToward(_shake, 0, dt * 2.2f);
        var p = _v.Shown.Origin;
        GlobalTransform = new Transform3D(Basis.LookingAt((_fwd * 10 - _up * .9f).Normalized(), _up), p - _fwd * (9.2f - sp) + _up * 3.3f);
        if (_shake > 0) { float t = Time.GetTicksMsec() * .05f; HOffset = Mathf.Sin(t * 1.7f) * _shake * .25f; VOffset = Mathf.Sin(t * 2.3f) * _shake * .25f; } else { HOffset = VOffset = 0; }
    }
}
