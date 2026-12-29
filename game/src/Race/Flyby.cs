using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Three short low flights along the course before the grid. Every pane gets its own places, so four players see twelve.</summary>
public sealed class Flyby
{
    public const float Shot = 2.1f, Length = Shot * 3;
    readonly RaceSim _sim; readonly (float s, float lat, float high, float speed, float yaw)[] _shots = new (float, float, float, float, float)[3]; float _t;
    public Flyby(RaceSim sim, int pane)
    {
        _sim = sim; var c = sim.Course; var marks = c.Landmarks.Where(m => MathF.Abs(m.Lat) < 200 && m.Look is not "smoke").OrderBy(m => m.S).ToArray();
        for (int i = 0; i < 3; i++)
        {
            // Spread over the whole course; each shot ends as a landmark goes by.
            float want = c.LapLength * ((i + .35f + pane * .23f) % 3) / 3, s = want, lat = 0;
            if (marks.Length > 0) { var m = marks.MinBy(m => MathF.Abs(m.S - want)); if (MathF.Abs(m.S - want) < c.LapLength * .16f) { s = m.S - 150; lat = m.Lat; } }
            _shots[i] = (Math.Max(20, s), lat, i % 2 == 0 ? 3.2f : 7.5f, i % 2 == 0 ? 62 : 46, Math.Clamp(lat * .0035f, -.32f, .32f));
        }
    }
    public bool Over => _t >= Length;
    public void Skip() => _t = Length;
    public void Pass(PlayerPane pane, float dt)
    {
        _t += dt; int i = Math.Clamp((int)(_t / Shot), 0, 2); var k = _shots[i]; float t = _t - i * Shot; var main = _sim.Course.Main; float s = k.s + k.speed * t; var f = main.At(s); var to = main.At(s + 60);
        float lat = Math.Clamp(-MathF.Sign(k.lat) * f.Half * .35f, -f.Half + 2, f.Half - 2); var eye = (f.Pos + f.Right * lat + f.Up * k.high).G(); if (f.Kind == SurfaceKind.Water && _sim.Water is { } w) eye.Y = w.Height(eye.X, eye.Z, _sim.Time) + k.high + .8f;
        var dir = ((to.Pos + to.Up * (k.high * .55f + 1.5f)).G() - eye).Normalized().Rotated(Vector3.Up, -k.yaw * Mathf.SmoothStep(0, Shot, t));
        pane.Camera.GlobalTransform = new(Basis.LookingAt(dir, Vector3.Up) * new Basis(Vector3.Back, .05f * (i % 2 == 0 ? 1 : -1)), eye); pane.Camera.Fov = 62;
    }
}
