using Godot;
using Sootline.Core;
namespace Sootline.Game;

public enum PlaceShot : byte { Grid, Street, High, Low, Away }

/// <summary>A real course as a backdrop: the same world the race uses, with a few parked craft and a slow camera. Built when it comes on stage.</summary>
public partial class PlaceScene(string courseId, PlaceShot shot, (string id, CraftLook look)[] craft, float at) : Node3D, IStageScene
{
    Camera3D _cam = null!; public Camera3D Camera => _cam; public string CourseId => courseId; RaceSim? _built; RaceSim _sim => _built!; (string id, CraftLook look)[] _who = craft; float _from = at, _t, _s; PlaceShot _shot = shot; readonly List<CraftVisual> _craft = [];
    public override void _Ready()
    {
        AddChild(_cam = new Camera3D { Fov = 50, Near = .15f, Far = 2600 }); _built = new RaceSim(new RaceConfig { Course = CourseLibrary.Get(courseId), Mode = RaceMode.Practice, Weapons = false, Entrants = [new() { PilotId = MetaRules.Seven }] }); AddChild(WorldBuilder.Build(_sim)); Aim(_shot, _who, _from);
        if (GetViewport() is SubViewport v) WorldEnv.Attach(_cam, v); _Process(0);
    }
    public void Tune() { }
    /// <summary>Another view of the same place, without building it again.</summary>
    public void Aim(PlaceShot shot, (string id, CraftLook look)[] craft, float at)
    {
        _shot = shot; _t = 0; _who = craft; _from = at; if (_built == null) return; // Still waiting for its turn on stage.
        var main = _sim.Course.Main; _s = shot == PlaceShot.Grid ? _sim.StartLine : at * main.Length; foreach (var c in _craft) c.QueueFree(); _craft.Clear();
        for (int i = 0; i < craft.Length; i++)
        {
            // Two abreast behind the line for a duel, a loose file along the road otherwise.
            var v = CraftVisual.CreateDisplay(craft[i].id, craft[i].look); AddChild(v); _craft.Add(v); v.Dress(_sim.Course); bool grid = shot == PlaceShot.Grid; float back = grid ? 4.5f : 8 + i / 2 * 11, lat = grid ? craft.Length == 1 ? 0 : i == 0 ? -4.1f : 4.1f : i % 2 == 0 ? -3.6f : 3.6f; var f = Frame(_s - back); v.Transform = new(WorldBuilder.Tilted(f), WorldBuilder.On(f, lat, 1.15f)); v.SetWetness(.7f); v.DisplayThrottle = grid ? .55f : .3f;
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
            default: { var f = Frame(_s + k * 2.2f); at = WorldBuilder.On(f, 3, 4.2f); to = WorldBuilder.On(Frame(_s + 70 + k * 2.2f), -2, 7); break; }
        }
        _cam.LookAtFromPosition(at, to); _cam.Fov = fov;
    }
}
