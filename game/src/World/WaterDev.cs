using System.Globalization;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer switches for judging the sea. Never active in play.
/// --wall "ahead,age[,spent]" raises a wall in front of the first craft. --eye "x,y,z,tx,ty,tz" puts the camera at an
/// offset from that craft (right, up, forward) and looks at another. --spy "s,lat,y,s,lat,y[,route]" does the same in
/// course distances, on the main route unless a route index follows. --watercheck compares drawn height with physics. --waterstats prints upload cost.
/// </summary>
public partial class WaterDev(RaceSim sim, WaterView view, ShaderMaterial mat) : Node
{
    readonly LaunchArgs _a = new(OS.GetCmdlineUserArgs()); int _frame, _sent; double _ms, _worst, _best = 99; SubViewport? _probe;
    public static bool Wanted => new LaunchArgs(OS.GetCmdlineUserArgs()) is var a && (a.Has("wall") || a.Has("eye") || a.Has("spy") || a.Has("watercheck") || a.Has("waterstats"));
    float[] Nums(string k) => [.. _a.Get(k, "").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture))];
    public override void _Ready() { ProcessPriority = 100; if (_a.Has("waterstats")) { var (p, u) = view.TimeTile(); GD.Print($"waterstats: one tile packs in {p * 1000:F1} us and uploads in {u * 1000:F1} us at best"); } if (_a.Has("watercheck")) { view.GetNode<Node3D>("WallSpray").Visible = false; foreach (var n in view.GetParent().GetChildren()) if (n is GeometryInstance3D or GateBuoys) ((Node3D)n).Visible = false; Probe(); } }
    public override void _Process(double delta)
    {
        var c = sim.Craft[0]; _frame++;
        if (_a.Has("waterstats")) { if (_frame > 5) { _sent += view.Sent; _ms += view.SendMs; _worst = Math.Max(_worst, view.SendMs); _best = Math.Min(_best, view.Sent > 0 ? view.SendMs / view.Sent : 99); } if (_frame % 20 == 0) GD.Print($"waterstats: frame {_frame}, tiles {_sent / (_frame - 5f):F1}, upload {_ms / (_frame - 5):F3} ms, worst {_worst:F3} ms, best per tile {_best:F3} ms, race time {sim.Clock:F1}"); return; }
        Node n = this; while (n is not RaceView) n = n.GetParent();
        if (_a.Has("watercheck") && _frame == 1) { ((RaceView)n).FastForward(_a.Num("skip", 60)); ((RaceView)n).Paused = true; return; }
        ((RaceView)n).Paused = true;
        if (_frame == (_a.Has("watercheck") ? 2 : 1) && _a.Has("wall"))
        {
            var w = Nums("wall"); var d = System.Numerics.Vector2.Normalize(new(c.Fwd.X, c.Fwd.Z));
            var wall = new WaterField.Wall { Pos = new System.Numerics.Vector2(c.Pos.X, c.Pos.Z) + d * w[0], Dir = d, Owner = 7, Age = w[1] };
            if (w.Length > 2) { wall.Spent = true; wall.SpentAge = w[2]; }
            view.Field.Walls.Add(wall);
        }
        if (_a.Has("eye"))
        {
            var e = Nums("eye"); var b = Conv.BasisOf(new Vector3(c.Fwd.X, 0, c.Fwd.Z).Normalized(), Vector3.Up); var o = c.Pos.G();
            foreach (var k in GetTree().Root.FindChildren("*", "Camera3D", true, false))
                if (k is ChaseCamera cam) cam.LookAtFromPosition(o + b * new Vector3(e[0], e[1], -e[2]), o + b * new Vector3(e[3], e[4], -e[5]));
        }
        if (_a.Has("spy"))
        {
            var e = Nums("spy"); var route = sim.Course.Routes[e.Length > 6 ? (int)e[6] : 0]; Vector3 P(int i) { var f = route.At(e[i]); var p = (f.Pos + f.Right * e[i + 1]).G(); p.Y = view.Field.BaseY + e[i + 2]; return p; }
            foreach (var k in GetTree().Root.FindChildren("*", "Camera3D", true, false)) if (k is ChaseCamera cam) cam.LookAtFromPosition(P(0), P(3));
        }
        if (_probe != null) { var p = c.Pos; _at = new(p.X, p.Z); _cam.LookAtFromPosition(new(p.X, 120, p.Z), new(p.X, 0, p.Z), Vector3.Forward); }
        if (_probe != null && _frame == 16) Compare();
    }

    /// <summary>Only the sea is put on this layer, so nothing else in the race can colour the measurement.</summary>
    const uint ProbeLayer = 1u << 14;
    const int Px = 512; const float Span = 96; Vector2 _at; Camera3D _cam = null!;
    /// <summary>Looks straight down on the real mesh with height painted as colour.</summary>
    void Probe()
    {
        mat.SetShaderParameter("u_probe", true); foreach (var n in view.GetChildren()) if (n is MeshInstance3D m) m.Layers |= ProbeLayer;
        _probe = new SubViewport { Size = new(Px, Px), UseHdr2D = true, World3D = view.GetWorld3D(), RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(_probe);
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = Span, CullMask = ProbeLayer, Near = 1, Far = 400, Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, TonemapMode = Godot.Environment.ToneMapper.Linear, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.Black } };
        _probe.AddChild(cam); cam.Current = true; _cam = cam;
    }
    void Compare()
    {
        var img = _probe!.GetTexture().GetImage(); var f = view.Field; float t = view.ShownTime; double sum = 0; float worst = 0; int n = 0; var over = 0; var where = "";
        for (int y = 2; y < Px; y += 5) for (int x = 2; x < Px; x += 5)
            {
                float wx = _at.X + ((x + .5f) / Px - .5f) * Span, wz = _at.Y + ((y + .5f) / Px - .5f) * Span;
                float drawn = img.GetPixel(x, y).R * 32 - 16, real = f.Height(wx, wz, t), d = MathF.Abs(drawn - real);
                if (sim.Craft.Any(c => new Vector2(c.Pos.X - wx, c.Pos.Z - wz).Length() < 7)) continue;
                sum += d * d; n++; if (d > .05f) over++; if (d > worst) { worst = d; where = $"({wx - _at.X:F0},{wz - _at.Y:F0}) drawn {drawn:F2} real {real:F2}"; }
            }
        GD.Print($"watercheck: {n} points over {Span} m, rms {Math.Sqrt(sum / n) * 100:F2} cm, worst {worst * 100:F1} cm at {where}, over 5 cm {100f * over / n:F2}%, format {img.GetFormat()}, tiles sent {view.Sent} in {view.SendMs:F2} ms");
        GetTree().Quit();
    }
}
