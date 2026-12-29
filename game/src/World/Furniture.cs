using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
namespace Sootline.Game;

/// <summary>Start and finish lines, bend signs, and solid obstacles on dry land.</summary>
public static class Furniture
{
    static readonly Color Steel = new(.13f, .105f, .09f), Black = new(.022f, .020f, .018f), Rust = new(.26f, .10f, .05f);
    public static void Build(WorldContext c)
    {
        var m = c.Course.Main; float start = c.Sim.StartLine;
        FinishGate.Build(c, start, true, m.Closed); if (!m.Closed) FinishGate.Build(c, start + c.Sim.RaceLength, false, true);
        foreach (var r in c.Course.Routes) Bends(c, r);
        foreach (var o in c.Course.Obstacles) Obstacle(c, o);
    }
    public static readonly string StencilFont = "res://assets/fonts/BigShouldersStencil.ttf";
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

    /// <summary>Red chevron boards (yellow means a turn-off) round the outside of sharp bends, and one early warning.</summary>
    static void Bends(WorldContext c, Route r)
    {
        int n = r.Samples.Length; bool In(int i) { i = r.Closed ? ((i % n) + n) % n : Math.Clamp(i, 0, n - 1); return MathF.Abs(r.Samples[i].Curvature) > 1f / 215; }
        for (int i = 0; i < n; i++)
        {
            if (!In(i) || In(i - 1)) continue; int len = 0; while (len < n && In(i + len)) len++; if (len < 6) continue;
            var s = r.Samples[(i + len / 2) % n]; float sg = MathF.Sign(s.Curvature); bool sharp = true;
            for (int k = 0; k < len; k += 5)
            {
                var f = r.Samples[(i + k) % n]; if (f.Kind != SurfaceKind.Road || HidesTurnOff(c, r, ((i + k) % n) * r.SampleStep, -sg)) continue;
                RoadBuilder.Board(c, f, -sg * (f.Half + 2.4f), 2.1f, new(4.4f, 2.2f), 16, .85f, sg < 0, sg * -.22f);
            }
            float warn = i * r.SampleStep - (HidesTurnOff(c, r, i * r.SampleStep - 105, -sg) ? 160 : 105); var w = r.At(r.Closed ? warn : MathF.Max(2, warn)); if (sharp && w.Kind == SurfaceKind.Road && r.IsMain) RoadBuilder.Board(c, w, -sg * (w.Half + 2.4f), 2.8f, new(6.4f, 3.2f), 16, .85f, sg < 0);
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
