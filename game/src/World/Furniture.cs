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
        if (c.Sim.Config.Weapons) foreach (var v in c.Course.Vents) Vent(c, v);
        foreach (var r in c.Course.Routes) Posts(c, r);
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
    /// <summary>A steel grate with a yellow and black frame, flat enough to drive over.</summary>
    static void Vent(WorldContext c, in Vent v)
    {
        var f = c.Course.Main.At(v.S); Vector3 r = f.Right.G(), u = f.Up.G(), a = f.Fwd.G(); var b = new Basis(r, u, -a); const float R = 2.9f; Color yellow = new(.62f, .36f, .035f);
        c.Kit.Block(On(f, v.Lat, .03f), b, new(R * 2, .06f, R * 2), Black, .3f, Reach.Mid);
        for (int i = -3; i <= 3; i++) c.Kit.Block(On(f, v.Lat + i * .8f, .08f), b, new(.22f, .08f, R * 2 - .5f), Steel, .7f, Reach.Mid);
        for (int i = 0; i < 6; i++) foreach (float s in new[] { -1f, 1 })
            { var col = i % 2 == 0 ? yellow : Black; float t = (i - 2.5f) * R / 3; c.Kit.Block(On(f, v.Lat + t, .07f) + a * (s * R), b, new(R / 3, .08f, .45f), col, .2f, Reach.Mid); c.Kit.Block(On(f, v.Lat + s * R, .07f) + a * t, b, new(.45f, .08f, R / 3), col, .2f, Reach.Mid); }
    }
    /// <summary>Slim posts with a reflector on top of the barrier every 15 m. They pass close by at an even beat, which is what tells the eye how fast it goes.</summary>
    static void Posts(WorldContext c, Route r)
    {
        int n = r.Samples.Length, every = Math.Max(1, (int)MathF.Round(15 / r.SampleStep));
        for (int i = 0; i < n; i += every)
        {
            var f = r.Samples[i]; if (f.Kind != SurfaceKind.Road) continue; bool works = f.Zone == Place.Works;
            foreach (float s in new[] { -1f, 1 })
            {
                float lat = s * (f.Half + .55f); if (Corridor.Inside(c.Course, SpeedClass.Unlicensed, r.Id, f.Pos + f.Right * lat, 1f, out _)) continue;
                Vector3 u = f.Up.G(), foot = On(f, lat, 1.3f); c.Kit.Beam(foot, foot + u * 2.8f, .2f, Steel, .5f, Reach.Mid);
                c.Kit.Lamp(foot + u * 2.35f, new Basis(f.Right.G(), u, -f.Fwd.G()), new(.28f, .9f, .28f), works ? new(.8f, .92f, 1) : new(1, .62f, .25f), 2.6f, Reach.Mid);
            }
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
