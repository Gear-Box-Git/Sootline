using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
namespace Sootline.Game;

/// <summary>Start and finish lines, bend signs, and solid obstacles on dry land.</summary>
public static class Furniture
{
    static readonly Color Steel = new(.13f, .105f, .09f), Black = new(.022f, .020f, .018f), Bone = new(.60f, .51f, .38f), Rust = new(.26f, .10f, .05f);
    public static void Build(WorldContext c)
    {
        var m = c.Course.Main; float start = c.Sim.StartLine;
        Line(c, m.At(start)); Gantry(c, m.At(start + .5f), 23, true);
        if (!m.Closed) { float end = start + c.Sim.RaceLength; Line(c, m.At(end)); Gantry(c, m.At(end + .5f), 22, true); }
        foreach (var r in c.Course.Routes) Bends(c, r);
        foreach (var o in c.Course.Obstacles) Obstacle(c, o);
    }
    static void Line(WorldContext c, in TrackFrame f)
    {
        if (f.Kind != SurfaceKind.Road) return; var b = Tilted(f); int n = (int)MathF.Round(f.Half * 2 / 1.7f); float w = f.Half * 2 / n;
        for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) c.Kit.Block(On(f, -f.Half + (i + .5f) * w, .012f) + b.Z * ((k - 1) * w), b, new(w, .03f, w), (i + k) % 2 == 0 ? Bone : Black, .34f, Reach.Mid, false, (i + k) % 2 == 0 ? .14f : 0, .5f);
    }
    public static readonly string StencilFont = "res://assets/fonts/BigShouldersStencil.ttf";
    static void Gantry(WorldContext c, in TrackFrame f, int cell, bool lights)
    {
        var b = Upright(f); float hw = f.Half + 2.6f, h = 13.4f; Vector3 l = On(f, -hw), r = On(f, hw), up = Vector3.Up;
        foreach (var p in new[] { l, r })
        {
            foreach (var (x, z) in new[] { (-.7f, -.7f), (.7f, -.7f), (-.7f, .7f), (.7f, .7f) }) c.Kit.Beam(p + b.X * x + b.Z * z - up * 4, p + b.X * x + b.Z * z + up * (h + 2), .22f, Steel, .6f, Reach.Mid, true);
            for (int i = 0; i < 7; i++) { float y = i * 2.1f, s = i % 2 == 0 ? 1 : -1; c.Kit.Beam(p + b.X * (-.7f * s) + b.Z * .7f + up * y, p + b.X * (.7f * s) + b.Z * .7f + up * (y + 2.1f), .12f, Steel); }
            c.Kit.Lamp(p + up * 2.6f + b.Z * .85f, b, new(.3f, 3.4f, .12f), new(1, .72f, .36f), 3);
        }
        Truss(c, l + up * h, r + up * h, 2.0f, 1.8f, Rust, Reach.Mid);
        int place = c.Course.Place switch { Place.Works => 12, Place.Sump => 28, Place.Haul => 29, _ => 0 };
        c.Kit.SignBoard((l + r) / 2 + up * (h + 1.4f) + b.Z * 1.25f, b, new(12, 5.4f), place, .75f); c.Kit.Block((l + r) / 2 + up * (h + 1.4f) + b.Z * 1.1f, b, new(12.3f, 5.7f, .2f), Steel, .6f, Reach.Mid, true);
        foreach (float x in new[] { -.62f, .62f }) { c.Kit.SignBoard((l + r) / 2 + b.X * (x * hw) + up * (h + .8f) + b.Z * 1.2f, b, new(4.6f, 2.3f), cell, .9f); }
        if (lights) for (int i = 0; i < 5; i++) { var p = (l + r) / 2 + b.X * ((i - 2) * 1.7f) + up * (h - 2.1f) + b.Z * .9f; c.Kit.Block(p - b.Z * .3f, b, new(1.2f, 1.2f, .5f), Black, .1f); c.Kit.Lamp(p, b, new(.75f, .75f, .1f), new(1, .55f, .14f), 3); }
        if (ResourceLoader.Exists(StencilFont))
            c.Root.AddChild(new Label3D { Text = c.Course.Name, Font = GD.Load<Font>(StencilFont), FontSize = 160, PixelSize = .011f, Modulate = new(.86f, .80f, .68f), OutlineSize = 0, VisibilityRangeEnd = 420, Transform = new(b, (l + r) / 2 + up * (h + 5.2f) + b.Z * 1.3f) });
    }
    /// <summary>Box girder with diagonals. a and b are the middle of the bottom chords.</summary>
    public static void Truss(WorldContext c, Vector3 a, Vector3 b, float tall, float wide, Color col, Reach reach, float panel = 3.4f, bool shadow = true)
    {
        var d = (b - a).Normalized(); var side = d.Cross(Vector3.Up).Normalized() * (wide / 2); var up = Vector3.Up * tall; float len = a.DistanceTo(b); int n = Math.Max(2, (int)(len / panel)); float t = MathF.Max(.16f, tall * .085f);
        foreach (var s in new[] { side, -side })
        {
            c.Kit.Beam(a + s, b + s, t * 1.7f, col, .7f, reach, shadow); c.Kit.Beam(a + s + up, b + s + up, t * 1.5f, col, .7f, reach, shadow);
            for (int i = 0; i <= n; i++)
            {
                var p = a + s + d * (len * i / n); c.Kit.Beam(p, p + up, t, col, .7f, reach);
                if (i < n) { var q = a + s + d * (len * (i + 1) / n); if (i % 2 == 0) c.Kit.Beam(p, q + up, t * .8f, col, .7f, reach); else c.Kit.Beam(p + up, q, t * .8f, col, .7f, reach); }
            }
        }
        for (int i = 0; i <= n; i += 2) { var p = a + d * (len * i / n); c.Kit.Beam(p - side, p + side, t, col, .7f, reach); c.Kit.Beam(p - side + up, p + side + up, t, col, .7f, reach); }
    }

    /// <summary>Chevron boards round the outside of sharp bends, and one early warning.</summary>
    static void Bends(WorldContext c, Route r)
    {
        int n = r.Samples.Length; bool In(int i) { i = r.Closed ? ((i % n) + n) % n : Math.Clamp(i, 0, n - 1); return MathF.Abs(r.Samples[i].Curvature) > 1f / 215; }
        for (int i = 0; i < n; i++)
        {
            if (!In(i) || In(i - 1)) continue; int len = 0; while (len < n && In(i + len)) len++; if (len < 6) continue;
            var s = r.Samples[(i + len / 2) % n]; float sg = MathF.Sign(s.Curvature); bool sharp = true; bool works = ZoneOf(s.Zone) != Place.Stacks;
            for (int k = 0; k < len; k += 5)
            {
                var f = r.Samples[(i + k) % n]; if (f.Kind != SurfaceKind.Road || HidesTurnOff(c, r, ((i + k) % n) * r.SampleStep, -sg)) continue;
                RoadBuilder.Board(c, f, -sg * (f.Half + 2.4f), 2.1f, new(4.4f, 2.2f), works ? 17 : 16, .85f, sg < 0, sg * -.22f);
            }
            float warn = i * r.SampleStep - (HidesTurnOff(c, r, i * r.SampleStep - 105, -sg) ? 160 : 105); var w = r.At(r.Closed ? warn : MathF.Max(2, warn)); if (sharp && w.Kind == SurfaceKind.Road && r.IsMain) RoadBuilder.Board(c, w, -sg * (w.Half + 2.4f), 2.8f, new(6.4f, 3.2f), works ? 17 : 16, .85f, sg < 0);
            i += len;
        }
    }
    /// <summary>True if a board here would stand in front of the sign for a turn-off, 90 m before its mouth.</summary>
    static bool HidesTurnOff(WorldContext c, Route r, float s, float side)
    {
        if (!r.IsMain) return false;
        foreach (var b in c.Course.Routes)
        {
            if (b.IsMain) continue; float d = b.MainStart - 90 - s; if (r.Closed) d = MathX.Wrap(d + r.Length / 2, r.Length) - r.Length / 2;
            var m = r.At(b.MainStart + b.JoinIn); if (d > -12 && d < 55 && System.Numerics.Vector3.Dot(b.At(b.JoinIn).Pos - m.Pos, m.Right) * side > 0) return true;
        }
        return false;
    }
    static void Obstacle(WorldContext c, in Obstacle o)
    {
        c.Roads.Nearest(o.Pos.X, o.Pos.Z, out _); var near = c.Roads.Points.MinBy(NearTo(o.Pos)); if (near.Kind == SurfaceKind.Water) return;
        var p = o.Pos.G(); float h = MathF.Max(3, o.Height); c.Kit.Pipe(p - Vector3.Up * 3, p + Vector3.Up * h, o.Radius * .92f, near.Zone == Place.Works ? Steel : Rust, .6f, Reach.Mid, true, .1f, true);
        for (int i = 0; i < 4; i++) c.Kit.Pipe(p + Vector3.Up * (i * .8f), p + Vector3.Up * (i * .8f + .8f), o.Radius, i % 2 == 0 ? new(.62f, .36f, .035f) : Black, .1f, Reach.Mid, false, .1f, true);
        c.Kit.Glow(p + Vector3.Up * MathF.Min(h, 4.2f), 5, new(1, .3f, .08f), 1, 1.3f, 0, .01f, Reach.Far);
    }
    static Func<Corridor.Pt, float> NearTo(System.Numerics.Vector3 p) => q => System.Numerics.Vector3.DistanceSquared(q.P, p);
}
