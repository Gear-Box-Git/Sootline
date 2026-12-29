using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
using V2 = System.Numerics.Vector2;
namespace Sootline.Game;

/// <summary>Fills The Works: lines of giant pylons, catenary over the road, substations and cooling towers on bare moor.</summary>
public static class WorksField
{
    static readonly Color Steel = new(.085f, .092f, .082f), Dark = new(.045f, .050f, .046f), Porcelain = new(.20f, .075f, .040f), Pale = new(.28f, .29f, .24f), Green = new(.075f, .105f, .080f);
    public static readonly Mesh Ring = new TorusMesh { InnerRadius = .72f, OuterRadius = 1f, Rings = 20, RingSegments = 8 };
    static Mesh? _ins;
    /// <summary>Stack of porcelain sheds, unit height and radius.</summary>
    static Mesh Ins { get { if (_ins != null) return _ins; var p = new List<(float, float)>(); for (int i = 0; i < 7; i++) { p.Add((i / 7f, .42f)); p.Add((i / 7f + .03f, 1)); p.Add((i / 7f + .075f, .96f)); p.Add((i / 7f + .11f, .42f)); } p.Add((1, .42f)); return _ins = Kit.Lathe(10, [.. p]); } }

    public static void Build(WorldContext c)
    {
        var r = c.Rng;
        foreach (var route in c.Course.Routes) foreach (float sg in new[] { -1f, 1f }) Line(c, route, sg);
        foreach (var route in c.Course.Routes) Over(c, route);
        WorksYards.Build(c); Mounds(c);
        for (float s = 60; s < c.Course.Main.Length; s += r.Range(70, 150))
        {
            var f = c.Course.Main.At(s); if (ZoneOf(f.Zone) != Place.Works || f.Kind == SurfaceKind.Water) continue; float sg = r.Chance(.5f) ? 1 : -1; int k = r.Int(9); bool big = k >= 6; float size = big ? r.Range(80, 125) : r.Range(18, 30), lat = sg * (big ? r.Range(190, 420) : f.Half + r.Range(16, 60)), foot = big ? size * .42f : size * .55f;
            var p = f.Pos + f.Right * lat; float g = c.Land.Height(p.X, p.Z); if (!c.Land.Dry(p.X, p.Z) || !c.Roads.Clear(p, foot, g, 1e5f, 5) || !c.Roads.Claim(new(p.X, p.Z), V2.UnitX, foot, foot)) continue; var o = new Vector3(p.X, g, p.Z); var b = Upright(f);
            if (k == 8) Landmarks.Make(c, "powerhouse", o, b, size * .5f, f.Pos.Y); else if (big) { Landmarks.Make(c, "coolingtower", o, b, size, f.Pos.Y); var o2 = o + b.Z * size * 1.05f; float g2 = c.Land.Height(o2.X, o2.Z); if (c.Roads.Clear(o2.N(), foot, g2, 1e5f, 5) && c.Roads.Claim(new(o2.X, o2.Z), V2.UnitX, foot, foot)) Landmarks.Make(c, "coolingtower", new(o2.X, g2, o2.Z), b, size, f.Pos.Y); }
            else if (k < 2) Substation(c, o, b, size); else if (k < 5) Transformer(c, o, b, size * .4f); else Landmarks.Make(c, "coil", o, b, size, f.Pos.Y);
        }
    }

    /// <summary>Heaped spoil and heather: soft overlapping domes that give the moor its lumpy skyline.</summary>
    static void Mounds(WorldContext c)
    {
        var r = c.Rng; float step = c.Quality == 0 ? 26 : 15;
        for (float s = 0; s < c.Course.Main.Length; s += step)
        {
            var f = c.Course.Main.At(s); if (ZoneOf(f.Zone) != Place.Works || f.Kind == SurfaceKind.Water) continue;
            foreach (float sg in new[] { -1f, 1f })
            {
                float t = r.Next(), d = 30 + 330 * t * t, w = r.Range(7, 15) + d * .15f, h = w * r.Range(.30f, .52f); var p = f.Pos + f.Right * (sg * (f.Half + d + w * .5f)); float g = c.Land.Height(p.X, p.Z);
                if (!c.Land.Dry(p.X, p.Z) || !c.Roads.Clear(p, w * .5f, g - h, g + h, 9)) continue; float v = r.Range(.75f, 1.25f), a = r.Range(0, 6.28f);
                c.Kit.Add(Kit.Ball, c.Kit.Grime, new(new Basis(Vector3.Up, a).Scaled(Vector3.One) * Basis.Identity.Scaled(new(w, h * 2, w * r.Range(.7f, 1.2f))), new(p.X, g - h * .38f, p.Z)), new(.046f * v, .050f * v, .031f * v), new(0, 0, 0, -1), d > 120 ? Reach.Far : Reach.Mid);
            }
        }
    }

    /// <summary>A row of pylons beside the road, wired top to top, with a second, wilder line far off.</summary>
    static void Line(WorldContext c, Route route, float sg)
    {
        var r = c.Rng; Vector3? prev = null; float ph = 0; Basis pb = default;
        for (float s = sg > 0 ? 30 : 85; s < route.Length; s += r.Range(92, 125))
        {
            var f = route.At(s); if (ZoneOf(f.Zone) != Place.Works || f.Kind == SurfaceKind.Water) { prev = null; continue; } float h = r.Chance(.3f) ? r.Range(72, 88) : r.Range(44, 60), foot = h * .15f; bool done = false; var b = Upright(f) * new Basis(Vector3.Up, r.Range(-.12f, .12f));
            for (float off = r.Range(8, 14); off < 60 && !done; off += 9)
            {
                var p = f.Pos + f.Right * (sg * (f.Half + off + foot)); float g = c.Land.Height(p.X, p.Z), hh = h + MathF.Max(0, f.Pos.Y - g), wide = MathF.Max(foot, hh * .165f); if (!c.Land.Dry(p.X, p.Z) || !c.Roads.Clear(p, wide, g, 1e5f) || !c.Roads.Claim(new(p.X, p.Z), V2.UnitX, wide, wide)) continue;
                var o = new Vector3(p.X, g, p.Z); Pylon(c, o, b, hh); done = true; Wires(c, prev, ph, pb, o, hh, b); prev = o; ph = hh; pb = b;
            }
            if (!done) prev = null;
        }
        if (!route.IsMain) return; prev = null;
        for (float s = 0; s < route.Length; s += r.Range(170, 230))
        {
            var f = route.At(s); if (ZoneOf(f.Zone) != Place.Works || f.Kind == SurfaceKind.Water) { prev = null; continue; } var p = f.Pos + f.Right * (sg * r.Range(170, 260)); float g = c.Land.Height(p.X, p.Z), h = r.Range(62, 84); var b = Upright(f);
            if (!c.Land.Dry(p.X, p.Z) || !c.Roads.Clear(p, h * .15f, g, 1e5f) || !c.Roads.Claim(new(p.X, p.Z), V2.UnitX, h * .15f, h * .15f)) { prev = null; continue; } var o = new Vector3(p.X, g, p.Z); Pylon(c, o, b, h, 1, Reach.Far, true); Wires(c, prev, ph, pb, o, h, b); prev = o; ph = h; pb = b;
        }
    }
    static void Wires(WorldContext c, Vector3? a, float ha, Basis ba, Vector3 o, float h, Basis b)
    {
        if (a is not { } p || p.DistanceTo(o) > 330) return; float sag = p.DistanceTo(o) * .065f;
        foreach (var (x, y) in new[] { (-1f, .70f), (1f, .70f), (-.78f, .86f), (.78f, .86f), (0f, 1f) }) { Vector3 q0 = p + ba.X * (x * ha * .19f) + Vector3.Up * (ha * y - (x == 0 ? 0 : 3.4f)), q1 = o + b.X * (x * h * .19f) + Vector3.Up * (h * y - (x == 0 ? 0 : 3.4f)); if (StacksCity.SpanFree(c, q0, q1, sag)) c.Kit.Wire(q0, q1, sag, .07f, 14); }
    }

    /// <summary>Lattice tower: four tapering legs, two cross-arms with hanging insulators, a porcelain neck and the great ring. Its top is a storm anchor.</summary>
    public static void Pylon(WorldContext c, Vector3 p, Basis b, float h, float slim = 1, Reach reach = Reach.Far, bool plain = false)
    {
        var q = c.Kit; var up = Vector3.Up; float w0 = h * .115f * slim, w1 = h * .035f * slim, body = h * .82f, t = h * .0105f; Landmarks.Legs(q, p, b, w0, w1, body, t, Steel, plain ? 5 : 7, reach);
        foreach (var (y, half) in new[] { (.70f, .19f), (.86f, .15f) })
        {
            if (y > .82f) continue; var o = p + up * h * y; foreach (float sg in new[] { -1f, 1f })
            {
                var e = o + b.X * (sg * h * half); foreach (float z in new[] { -1f, 1f }) { q.Beam(o + b.Z * z * w1 * 1.3f, e, t * .8f, Steel, .6f, reach); q.Beam(o + b.Z * z * w1 * 1.3f + up * h * .05f, e, t * .7f, Steel, .6f, reach); }
                if (!plain) Insulator(c, e - up * 3.3f, 3.2f, .42f, Reach.Mid);
            }
        }
        var top = p + up * body; q.Block(top + up * .4f, b, new(w1 * 3.2f, .8f, w1 * 3.2f), Steel, .5f, reach); float neck = h * .13f; q.Add(Ins, q.Grime, new(Basis.Identity.Scaled(new(w1 * 1.0f, neck, w1 * 1.0f)), top + up * .6f), Porcelain, new(.05f, 0, 0, .55f), reach);
        foreach (float sg in new[] { -1f, 1f }) { var e = top + b.X * sg * h * .15f * slim + up * h * .04f; q.Beam(top + b.X * sg * w1, e, t * .8f, Steel, .6f, reach); }
        var ring = top + up * (neck + 1); q.Add(Ring, q.Grime, new(Basis.Identity.Scaled(new(h * .062f, h * .05f, h * .062f)), ring), Pale, new(.12f, 0, .02f, .55f), reach);
        q.Beam(ring - b.X * h * .055f, ring + b.X * h * .055f, t * .7f, Steel, .4f, reach); q.Beam(ring - b.Z * h * .055f, ring + b.Z * h * .055f, t * .7f, Steel, .4f, reach); c.Anchors.Add(p + up * (h + 1)); if (!plain) q.Glow(ring + up * 1.5f, 5, new(1, .12f, .05f), .8f, .4f, c.Rng.Next(), .005f, Reach.Far);
    }
    public static void Insulator(WorldContext c, Vector3 at, float h, float r, Reach reach = Reach.Mid) => c.Kit.Add(Ins, c.Kit.Grime, new(Basis.Identity.Scaled(new(r, h, r)), at), Porcelain, new(.05f, 0, 0, .6f), reach);

    /// <summary>Portal across the road that carries the trolley wires. Used in runs, so wires link one to the next.</summary>
    static bool PortalAt(WorldContext c, in TrackFrame f, out Vector3 l, out Vector3 r)
    {
        const float H = 13.6f; var b = Upright(f); float w = f.Half + 3.2f; l = On(f, 0) - b.X * w + Vector3.Up * H; r = On(f, 0) + b.X * w + Vector3.Up * H;
        foreach (var p in new[] { l, r }) if (!c.Roads.Clear(p.N(), .8f, p.Y - H - 5, p.Y + 3, 1.2f)) return false; if (!StacksCity.SpanFree(c, l, r, 1.2f)) return false;
        foreach (var p in new[] { l, r }) { Landmarks.Legs(c.Kit, new(p.X, c.Land.Height(p.X, p.Z), p.Z), b, .9f, .5f, p.Y - c.Land.Height(p.X, p.Z), .22f, Steel, 5, Reach.Mid); Insulator(c, p + Vector3.Up * 1.5f, 2.4f, .5f); }
        Furniture.Truss(c, l, r, 1.3f, 1.1f, Steel, Reach.Mid, 2.8f); foreach (float x in new[] { -.5f, .5f }) Insulator(c, l.Lerp(r, .5f + x * .5f) - Vector3.Up * 2.1f, 2.1f, .34f); return true;
    }
    public static void Portal(WorldContext c, in TrackFrame f) => PortalAt(c, f, out _, out _);
    static void Over(WorldContext c, Route route)
    {
        var rnd = c.Rng; float s = 40; Vector3 pl = default, pr = default; bool have = false; int run = 0;
        while (s < route.Length - 30)
        {
            var f = route.At(s); if (c.Kept(route, s)) { s += 40; have = false; continue; } if (run == 0) { run = 3 + rnd.Int(5); s += rnd.Range(150, 330); have = false; continue; } run--; s += 58; if (ZoneOf(f.Zone) != Place.Works || f.Kind != SurfaceKind.Road || !PortalAt(c, f, out var l, out var r)) { have = false; continue; }
            if (have) foreach (float x in new[] { 0f, .25f, .75f, 1f }) { float dy = x is 0 or 1 ? 4 : -2.1f; Vector3 a = pl.Lerp(pr, x) + Vector3.Up * dy, b = l.Lerp(r, x) + Vector3.Up * dy; if (StacksCity.SpanFree(c, a, b, .2f) || x is 0 or 1) c.Kit.Wire(a, b, x is 0 or 1 ? 1.8f : .25f, .05f, 8); }
            pl = l; pr = r; have = true;
        }
    }
    public static void Transformer(WorldContext c, Vector3 p, Basis b, float s)
    {
        var q = c.Kit; var up = Vector3.Up; float h = s * .75f; q.Block(p + up * (h / 2 + 1), b, new(s * 1.3f, h, s * .8f), Green, .55f); q.Block(p, b, new(s * 1.9f, 2, s * 1.4f), new(.11f, .11f, .095f), .2f);
        for (int i = 0; i < 9; i++) foreach (float z in new[] { -1f, 1f }) q.Block(p + b.X * ((i - 4) * s * .135f) + b.Z * z * s * .5f + up * (h * .5f + 1), b, new(s * .05f, h * .82f, s * .2f), Green, .5f);
        for (int i = 0; i < 3; i++) { var o = p + b.X * ((i - 1) * s * .4f) + up * (h + 1); Insulator(c, o, s * .5f, s * .085f); q.Add(Ring, q.Grime, new(Basis.Identity.Scaled(Vector3.One * s * .1f), o + up * s * .52f), Pale, new(.1f, 0, 0, .5f), Reach.Mid); }
        q.Pipe(p + b.X * s * .75f + up * (h + 2) - b.Z * s * .3f, p + b.X * s * .75f + up * (h + 2) + b.Z * s * .3f, s * .13f, Green, .5f, Reach.Mid, false, .1f, true); q.SignBoard(p + up * (h * .55f + 1) - b.X * (s * .66f), new(b.Z, up, -b.X), new(s * .5f, s * .25f), 14, .7f);
        q.Glow(p + up * (h + s * .62f), s * .7f, new(.6f, .66f, 1), .42f, .9f, c.Rng.Next());
    }
    public static void Substation(WorldContext c, Vector3 p, Basis b, float s)
    {
        var q = c.Kit; var up = Vector3.Up; for (int i = 0; i < 3; i++) Transformer(c, p + b.Z * ((i - 1) * s * .55f) + b.X * s * .2f, b, s * .28f);
        for (int i = 0; i < 4; i++)
        {
            var o = p - b.X * s * .35f + b.Z * ((i - 1.5f) * s * .42f); float h = s * .5f; q.Beam(o, o + up * h, .35f, Steel); if (i < 3) { var e = o + b.Z * s * .42f; Furniture.Truss(c, o + up * h, e + up * h, .9f, .8f, Steel, Reach.Mid, 2.4f, false); for (int k = 1; k < 4; k++) Insulator(c, o.Lerp(e, k * .25f) + up * (h - 1.8f), 1.8f, .28f); q.Wire(o.Lerp(e, .5f) + up * (h - 1.8f), p + b.Z * ((i - 1) * s * .55f) + b.X * s * .2f + up * s * .38f, 1, .05f, 6); }
        }
    }
}
