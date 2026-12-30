using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Tail: the first craft nose on with the rest hanging far back. Convoy: a wedge seen from behind. Beside: the first craft and one next to it, the rest behind, seen from the kerb.</summary>
public enum PlaceShot : byte { Grid, Street, High, Low, Away, Tail, Convoy, Beside }

/// <summary>A real course as a backdrop: the same world the race uses, with a few parked craft and a slow camera. Built when it comes on stage.</summary>
public partial class PlaceScene(string courseId, PlaceShot shot, (string id, CraftLook look)[] craft, float at) : Node3D, IStageScene
{
    /// <summary>A place is a share of the road, or this plus metres past the finish gate.</summary>
    public const float Gate = 1000;
    Camera3D _cam = null!; public Camera3D Camera => _cam; public string CourseId => courseId; RaceSim? _built; RaceSim _sim => _built!; (string id, CraftLook look)[] _who = craft; float _from = at, _t, _s; PlaceShot _shot = shot; readonly List<CraftVisual> _craft = [];
    public override void _Ready()
    {
        AddChild(_cam = new Camera3D { Fov = 50, Near = .15f, Far = 2600 }); _built = new RaceSim(new RaceConfig { Course = CourseLibrary.Get(courseId), Mode = RaceMode.Practice, Weapons = false, Entrants = [new() { PilotId = MetaRules.Seven }] }); _sim.Water?.Calm(); AddChild(WorldBuilder.Build(_sim)); Aim(_shot, _who, _from);
        if (GetViewport() is SubViewport v) WorldEnv.Attach(_cam, v); _Process(0);
    }
    public void Tune() { }
    /// <summary>Another view of the same place, without building it again.</summary>
    public void Aim(PlaceShot shot, (string id, CraftLook look)[] craft, float at)
    {
        _shot = shot; _t = 0; _who = craft; _from = at; if (_built == null) return; // Still waiting for its turn on stage.
        var main = _sim.Course.Main; _s = shot == PlaceShot.Grid ? _sim.StartLine : at > Gate / 2 ? _sim.StartLine + _sim.RaceLength + at - Gate : at * main.Length; foreach (var c in _craft) c.QueueFree(); _craft.Clear();
        for (int i = 0; i < craft.Length; i++)
        {
            // Two abreast behind the line for a duel, a loose file along the road otherwise.
            var v = CraftVisual.CreateDisplay(craft[i].id, craft[i].look); AddChild(v); _craft.Add(v); v.Dress(_sim.Course); bool grid = shot == PlaceShot.Grid; float side = i % 2 == 0 ? -1 : 1; var (back, lat) = shot switch { PlaceShot.Grid => (4.5f, craft.Length == 1 ? 0 : 4.1f * side), PlaceShot.Tail => i == 0 ? (5, 1.6f) : (30 + i * 4f, (i - 2) * 6.2f), PlaceShot.Convoy => i == 0 ? (0f, craft.Length == 1 ? 5.5f : 0) : (2 + (i + 1) / 2 * 5f, side * (i + 1) / 2 * 4.6f), PlaceShot.Beside => i < 2 ? (6 + i * 3.5f, side * 3.2f) : (34f, 4f), _ => (8 + i / 2 * 11, 3.6f * side) }; var f = Frame(_s - back); v.Transform = new(WorldBuilder.Tilted(f), WorldBuilder.On(f, lat, 1.15f)); v.SetWetness(.7f); v.DisplayThrottle = grid ? .55f : .3f;
        }
    }
    TrackFrame Frame(float s) { var m = _sim.Course.Main; return m.At(m.Closed ? ((s % m.Length) + m.Length) % m.Length : Math.Clamp(s, 1, m.Length - 1)); }
    public override void _Process(double delta)
    {
        _t += Math.Min((float)delta, .1f); float k = Settings.ReducedShake ? 0 : _t; Vector3 at, to; float fov = 50;
        switch (_shot)
        {
            case PlaceShot.Grid: { var f = Frame(_s + 7.5f); at = WorldBuilder.On(f, .5f * Mathf.Sin(k * .16f), 1.35f); to = WorldBuilder.On(Frame(_s - 12), 0, 2.6f); fov = 58; break; }
            case PlaceShot.High: { var f = Frame(_s + k * 1.6f); at = WorldBuilder.On(f, 6, 26); to = WorldBuilder.On(Frame(_s + 120 + k * 1.6f), 0, 6); break; }
            case PlaceShot.Low: { var f = Frame(_s + 13); at = WorldBuilder.On(f, -4.5f + k * .08f, 1.1f); to = WorldBuilder.On(Frame(_s - 14), 1, 2.4f); fov = 46; break; }
            case PlaceShot.Away: { var f = Frame(_s - 30 - k * .5f); at = WorldBuilder.On(f, -1, 3.2f + k * .06f); to = WorldBuilder.On(Frame(_s + 60), 0, 5.5f); fov = 44; break; }
            case PlaceShot.Tail: { var f = Frame(_s + 5); at = WorldBuilder.On(f, -2.6f + k * .05f, 1.15f); to = WorldBuilder.On(Frame(_s - 30), .6f, 2.2f); fov = 42; break; }
            case PlaceShot.Convoy: { bool one = _who.Length == 1; var f = Frame(_s - (one ? 27 : 46) - k * .4f); at = WorldBuilder.On(f, 2.5f, (one ? 5.2f : 8.5f) + k * .05f); to = WorldBuilder.On(Frame(_s + 60), 0, 3.5f); fov = 44; break; }
            case PlaceShot.Beside: { var f = Frame(_s + 7); at = WorldBuilder.On(f, 7.5f, 1.7f + k * .03f); to = WorldBuilder.On(Frame(_s - 12), -1.5f, 1.8f); fov = 48; break; }
            default: { var f = Frame(_s + k * 2.2f); at = WorldBuilder.On(f, 3, 4.2f); to = WorldBuilder.On(Frame(_s + 70 + k * 2.2f), -2, 7); break; }
        }
        _cam.LookAtFromPosition(at, to); _cam.Fov = fov;
    }
}
