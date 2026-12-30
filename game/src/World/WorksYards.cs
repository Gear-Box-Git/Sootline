using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
using V2 = System.Numerics.Vector2;
namespace Sootline.Game;

/// <summary>
/// The working part of The Works: walled yards of heavy electrical plant close behind the barrier, so the road runs through a machine and not over a field.
/// Yards stand between the pylons. Each is a concrete slab level with the road, a wall or fence toward it, plant on top and cold spill lights over it.
/// </summary>
public static class WorksYards
{
    static readonly Color Con = new(.15f, .15f, .13f), ConDark = new(.095f, .098f, .088f), Steel = new(.10f, .107f, .096f), Green = new(.080f, .115f, .088f), Pale = new(.28f, .29f, .24f), Rust = new(.20f, .075f, .035f), Copper = new(.40f, .16f, .055f), Violet = new(.62f, .66f, 1), Black = new(.03f, .03f, .028f), Yellow = new(.50f, .30f, .03f);
    static readonly Color[] Drum = [new(.24f, .16f, .09f), Green, Rust, Pale];

    /// <summary>How closely each course is built up. The Coil is nearly walled in, Long Acre keeps its sky.</summary>
    static float Fill(Course c) => c.Id switch { "works2" => .92f, "works3" => .66f, "works1" => .62f, _ => .6f };

    public static void Build(WorldContext c)
    {
        var r = c.Rng; float fill = Fill(c.Course); float[] odds = c.Course.Id switch { "works2" => [1, 4, 1, 2, 1], "works3" => [2, 1, 3, 1, 2], _ => [3, 1, 1, 3, 1] }; float total = odds.Sum();
        foreach (var route in c.Course.Routes) foreach (float sg in new[] { -1f, 1f })
                for (float s = 26 + (sg > 0 ? 24 : 0); s < route.Length - 20;)
                {
                    float len = r.Range(30, 54), at = s + len / 2; s += len + r.Range(3, 14); var f = route.At(at); if (ZoneOf(f.Zone) != Place.Works || f.Kind != SurfaceKind.Road || c.Kept(route, at)) continue;
                    if (!r.Chance(fill)) { if (r.Chance(.55f)) Fence(c, route, at - len / 2, len, sg); continue; }
                    // The chord of a bend cuts in on one side, so long yards in tight bends stand further off.
                    float deep = r.Range(13, 20), bend = MathF.Abs(f.Curvature) * len * len / 8; bool done = false;
                    for (int t = 0; t < 6 && !done; t++)
                    {
                        float cut = 1 - t % 3 * .27f, L = len * cut, lat = sg * (f.Half + 3.4f + bend * cut * cut + deep / 2 + (t > 2 ? 7 : 0)); var p = f.Pos + f.Right * lat; var u = V2.Normalize(new(f.Fwd.X, f.Fwd.Z)); float g = c.Land.Height(p.X, p.Z), top = f.Pos.Y - .7f + f.Right.Y * lat * .5f; if (top - g > 34 || !c.Land.Dry(p.X, p.Z)) break; float lo = MathF.Min(g, top - 2) - 3;
                        if (!c.Roads.Clear(new(p.X, p.Z), u, L / 2, deep / 2, lo, top + 20, 1.6f) || !c.Roads.Claim(new(p.X, p.Z), u, L / 2, deep / 2)) continue;
                        var b = Upright(f); b = new Basis(b.Z * -sg, Vector3.Up, b.X * -sg); done = true; float pick = r.Next() * total; int k = 0; while (k < odds.Length - 1 && pick > odds[k]) pick -= odds[k++]; Yard(c, k, new(p.X, top, p.Z), b, L, deep, top - lo);
                    }
                }
    }

    /// <summary>b.Z faces the road, b.X runs along it. p is the middle of the slab's top.</summary>
    static void Yard(WorldContext c, int kind, Vector3 p, Basis b, float len, float deep, float foot)
    {
        var q = c.Kit; var r = c.Rng; var up = Vector3.Up; float hx = len / 2, hz = deep / 2; q.Block(p - up * foot / 2, b, new(len, foot, deep), Con, .22f, Reach.Far);
        // Buttresses down the slab where it stands high, and a wall with a rail toward the road.
        var face = p + b.Z * (hz - .3f); int n = (int)(len / 5); float wall = kind is 0 or 2 ? 1.1f : r.Chance(.5f) ? 2.6f : 1.1f; q.Block(face + up * wall / 2, b, new(len, wall, .4f), ConDark, .3f, Reach.Mid); q.Block(face + up * (wall + .1f), b, new(len, .22f, .6f), Pale, .35f, Reach.Mid);
        for (int i = 0; i <= n; i++) { var o = face + b.X * ((i / (float)n - .5f) * (len - .8f)); q.Block(o + up * (wall / 2 - .1f) + b.Z * .25f, b, new(.55f, wall + .5f, .35f), Con, .25f, Reach.Mid); if (wall < 2) q.Beam(o + up * wall, o + up * (wall + 1.5f), .09f, Steel, .5f, Reach.Near); }
        if (wall < 2) foreach (float y in new[] { .7f, 1.4f }) q.Beam(face + up * (wall + y) - b.X * hx, face + up * (wall + y) + b.X * hx, .07f, Steel, .5f, Reach.Near);
        if (r.Chance(.45f)) { var o = face + b.Z * .45f + up * (wall > 2 ? 1.5f : .9f) + b.X * r.Range(-hx * .6f, hx * .6f); q.SignBoard(o + b.Z * .04f, b, new(wall > 2 ? 2.8f : 1.5f, wall > 2 ? 1.4f : .75f), 14, .6f); }
        switch (kind)
        {
            case 0: Bank(c, p, b, hx, hz); break;
            case 1: Coils(c, p, b, hx, hz); break;
            case 2: House(c, p, b, hx, hz); break;
            case 3: Bus(c, p, b, hx, hz); break;
            default: Stores(c, p, b, hx, hz); break;
        }
        Mast(c, p - b.Z * (hz - 1.2f) + b.X * (hx - 1.5f) * (r.Chance(.5f) ? 1 : -1), b, r.Range(13, 19));
    }

    /// <summary>Three or four transformers in bays between blast walls, under a gantry that feeds them.</summary>
    static void Bank(WorldContext c, Vector3 p, Basis b, float hx, float hz)
    {
        var q = c.Kit; var up = Vector3.Up; int n = Math.Max(2, (int)(hx * 2 / 11)); float w = hx * 2 / n, h = c.Rng.Range(4.6f, 6.4f), H = h + 8.5f; var back = p - b.Z * (hz * .55f);
        for (int i = 0; i < n; i++)
        {
            var o = p + b.X * ((i + .5f) * w - hx) - b.Z * .4f; float s = MathF.Min(w * .62f, 7); q.Block(o + up * (h / 2 + .4f), b, new(s, h, hz * .85f), Green, .45f, Reach.Mid);
            for (int k = 0; k < 6; k++) q.Block(o + b.X * ((k - 2.5f) * s * .155f) + b.Z * hz * .52f + up * (h * .46f + .4f), b, new(s * .07f, h * .78f, 1.5f), Green * 1.15f, .4f, Reach.Mid);
            q.Pipe(o + up * (h + 1.5f) - b.X * s * .42f - b.Z * 1.4f, o + up * (h + 1.5f) + b.X * s * .42f - b.Z * 1.4f, .8f, Green, .45f, Reach.Mid, false, .15f, true); q.Block(o + up * (h + .55f) - b.Z * 1.4f, b, new(.5f, .8f, .5f), Steel);
            for (int k = -1; k <= 1; k++) { var a = o + b.X * k * s * .3f + b.Z * .8f + up * (h + .4f); WorksField.Insulator(c, a, 2.6f, .42f); q.Block(a + up * 2.75f, b, new(.5f, .3f, .5f), Pale, .1f); q.Wire(a + up * 2.8f, new Vector3(a.X, p.Y + H, a.Z) - b.Z * (hz * .55f + .4f), .35f, .05f, 5); }
            if (i > 0) q.Block(p + b.X * (i * w - hx) + up * (h * .62f), b, new(.55f, h * 1.25f, hz * 1.5f), ConDark, .25f, Reach.Mid);
            if (c.Rng.Chance(.4f)) q.Glow(o + up * (h + 3), 5, Violet, .30f, .9f, c.Rng.Next());
        }
        Furniture.Truss(c, back - b.X * hx + up * H, back + b.X * hx + up * H, 1.3f, 1.2f, Steel, Reach.Mid, 3.2f, false); foreach (float x in new[] { -hx + .6f, 0, hx - .6f }) Landmarks.Legs(q, back + b.X * x, b, .8f, .5f, H, .2f, Steel, 4, Reach.Mid);
    }

    /// <summary>Test coils: copper stacks on porcelain feet, each under a great pale ring that glows at the rim.</summary>
    static void Coils(WorldContext c, Vector3 p, Basis b, float hx, float hz)
    {
        var q = c.Kit; var r = c.Rng; var up = Vector3.Up; int n = Math.Max(2, (int)(hx * 2 / 12)); float w = hx * 2 / n, h = r.Range(8, 13);
        for (int i = 0; i < n; i++)
        {
            float k = i % 2 == 0 ? 1 : .74f, H = h * k, R = MathF.Min(w * .40f, hz * .72f) * (.8f + .2f * k); var o = p + b.X * ((i + .5f) * w - hx); q.Pipe(o, o + up * .9f, R * .9f, ConDark, .3f, Reach.Mid, false, .1f, true); for (int j = 0; j < 4; j++) { float a = j * MathF.Tau / 4 + .4f; WorksField.Insulator(c, o + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * R * .55f + up * .9f, 2, .38f); }
            q.Pipe(o + up * 2.9f, o + up * (H - .8f), R * .46f, Copper, .06f, Reach.Mid, false, .55f, true); for (float y = 3.4f; y < H - 1; y += 1.15f) q.Pipe(o + up * y, o + up * (y + .28f), R * .52f, Black, .1f, Reach.Mid, false, .4f, true);
            foreach (var (y, s) in new[] { (2.9f, .9f), (H, 1f), (H + .9f, .72f) }) q.Add(WorksField.Ring, q.Grime, new(Basis.Identity.Scaled(new(R * s, R * .55f, R * s)), o + up * y), Pale, new(.12f, 0, .05f, .55f), Reach.Mid);
            q.Glow(o + up * (H + .6f), R * 4.6f, Violet, .62f, .55f, r.Next(), .003f); if (i + 1 < n) q.Wire(o + up * (H + 1), o + b.X * w + up * (h * (i % 2 == 0 ? .74f : 1) + 1), .8f, .06f, 6);
        }
        if (r.Chance(.5f)) c.Anchors.Add(p + b.X * (.5f * w - hx) + up * (h + 2));
    }

    /// <summary>Low control house: a lit strip of window toward the road, a stair, cooling units and a radio mast.</summary>
    static void House(WorldContext c, Vector3 p, Basis b, float hx, float hz)
    {
        var q = c.Kit; var r = c.Rng; var up = Vector3.Up; float w = hx * r.Range(1.1f, 1.5f), h = r.Range(5.2f, 7.5f), d = hz * 1.15f, side = r.Chance(.5f) ? 1 : -1; var o = p + b.X * side * (hx - w / 2 - 1) - b.Z * hz * .25f; var warm = new Color(1, .74f, .40f);
        q.Block(o + up * h / 2, b, new(w, h, d), Con * 1.12f, .3f, Reach.Far); q.Block(o + up * (h + .25f), b, new(w + 1.4f, .5f, d + 1.4f), ConDark, .4f, Reach.Far); q.Block(o + up * (h * .30f) + b.Z * (d / 2 + .05f), b, new(w, .5f, .2f), Yellow, .3f);
        int n = Math.Max(3, (int)(w / 2.4f)); for (int i = 0; i < n; i++) { var a = o + b.X * ((i + .5f) / n - .5f) * (w - .8f) + b.Z * (d / 2 + .04f) + up * h * .66f; bool on = r.Chance(.8f); if (on) q.Lamp(a, b, new((w - .8f) / n - .35f, h * .26f, .08f), warm, r.Range(1.1f, 2.4f)); else q.Block(a, b, new((w - .8f) / n - .35f, h * .26f, .08f), Black, 0, Reach.Mid, false, 0, .8f); }
        q.Block(o + up * h * .82f + b.Z * (d / 2 + .5f), b, new(w, .16f, 1), ConDark, .4f); q.Glow(o + up * h * .66f + b.Z * (d / 2 + 1), w * .9f, warm, .16f);
        for (int i = 0; i < 3; i++) q.Block(o + up * (h + 1.2f) + b.X * r.Range(-.4f, .4f) * w + b.Z * r.Range(-.3f, .3f) * d, b, new(r.Range(1.4f, 3), 1.6f, r.Range(1.4f, 2.4f)), Steel, .5f); q.Beam(o + up * h, o + up * (h + 11), .18f, Steel); q.Glow(o + up * (h + 11.3f), 4, new(1, .12f, .05f), 1, .5f, r.Next(), .005f, Reach.Far);
        var y = p - b.X * side * (hx * .55f); q.Pipe(y - b.Z * hz * .4f, y - b.Z * hz * .4f + up * (h + 2), 1.7f, Pale, .45f, Reach.Mid, false, .1f, true); q.Pipe(y + b.X * 4.2f * side - b.Z * hz * .3f, y + b.X * 4.2f * side - b.Z * hz * .3f + up * (h - 1), 1.3f, Rust, .5f, Reach.Mid, false, .1f, true); q.Pipe(y + up * (h + .6f) - b.Z * hz * .4f, o + up * (h - 1), .28f, Rust); if (r.Chance(.5f)) q.Plume(y - b.Z * hz * .4f + up * (h + 2), 4, 12, 2, r.Next(), .5f, .55f, Reach.Mid);
    }

    /// <summary>Switchgear: rows of tall porcelain columns that carry long bright bars.</summary>
    static void Bus(WorldContext c, Vector3 p, Basis b, float hx, float hz)
    {
        var q = c.Kit; var up = Vector3.Up; int n = Math.Max(3, (int)(hx * 2 / 7)); float w = hx * 2 / n;
        for (int k = 0; k < 3; k++)
        {
            float z = (k - 1) * hz * .58f, h = 6.4f + (1 - k) * 1.7f; for (int i = 0; i < n; i++) { var o = p + b.X * ((i + .5f) * w - hx) + b.Z * z; q.Beam(o, o + up * (h - 3), .42f, Steel, .5f, Reach.Mid); q.Block(o + up * .3f, b, new(1.1f, .6f, 1.1f), ConDark); WorksField.Insulator(c, o + up * (h - 3), 2.8f, .46f); if (k == 1 && i % 2 == 0) { q.Block(o + up * 1.7f + b.Z * .7f, b, new(1.3f, 2.4f, .9f), Green, .4f); q.Lamp(o + up * 2.3f + b.Z * 1.17f, b, new(.22f, .22f, .06f), i % 4 == 0 ? new(1, .15f, .05f) : new(.3f, 1, .45f), 4); } }
            q.Pipe(p + b.Z * z + up * (h + .05f) - b.X * hx, p + b.Z * z + up * (h + .05f) + b.X * hx, .17f, Pale, .08f, Reach.Mid, false, .7f);
        }
        for (int i = 0; i < n; i += 2) { var o = p + b.X * ((i + .5f) * w - hx); q.Pipe(o - b.Z * hz * .58f + up * 8.1f, o + b.Z * hz * .58f + up * 4.8f, .11f, Pale, .08f, Reach.Mid, false, .7f); }
        q.Glow(p + up * 7.5f, 7, Violet, .22f, 1.1f, c.Rng.Next());
    }

    /// <summary>Cable drums, crates and spare rings.</summary>
    static void Stores(WorldContext c, Vector3 p, Basis b, float hx, float hz)
    {
        var q = c.Kit; var r = c.Rng; var up = Vector3.Up;
        for (float x = -hx + 3; x < hx - 2; x += r.Range(4.6f, 6.6f))
        {
            var o = p + b.X * x - b.Z * r.Range(-.2f, .5f) * hz;
            switch (r.Int(4))
            {
                case 0: case 1: { float R = r.Range(1.5f, 2.5f); var col = Drum[r.Int(Drum.Length)]; var a = o + up * R; q.Pipe(a - b.Z * 1.1f, a + b.Z * 1.1f, R * .68f, Black, .1f, Reach.Mid, false, .3f, true); foreach (float z in new[] { -1.25f, 1.1f }) q.Pipe(a + b.Z * z, a + b.Z * (z + .16f), R, col, .5f, Reach.Mid, false, .1f, true); break; }
                case 2: for (int i = 0; i < 3; i++) q.Block(o + up * (1.3f + (i == 2 ? 2.6f : 0)) + b.Z * (i == 1 ? -3 : 0), b, new(4.2f, 2.5f, 2.6f), Drum[r.Int(Drum.Length)], .55f); break;
                default: for (int i = 0; i < 4; i++) q.Add(WorksField.Ring, q.Grime, new(Basis.Identity.Scaled(new(2.1f, 1.5f, 2.1f)), o + up * (.35f + i * .7f)), Pale, new(.3f, 0, 0, .4f), Reach.Mid); break;
            }
        }
    }

    /// <summary>Spill light: a bank of cold lamps on a pole, tipped down at the yard and the road.</summary>
    static void Mast(WorldContext c, Vector3 p, Basis b, float h)
    {
        var q = c.Kit; var up = Vector3.Up; var tint = Mood.Tint(new(.84f, .93f, 1), Mood.Of(c.Course).Lamp); q.Beam(p, p + up * h, .3f, Steel, .4f, Reach.Mid); q.Beam(p + up * h - b.X * 1.9f, p + up * h + b.X * 1.9f, .2f, Steel, .4f, Reach.Mid); var tip = b * new Basis(Vector3.Right, .5f);
        for (int i = 0; i < 4; i++) { var a = p + up * (h + .1f) + b.X * ((i - 1.5f) * 1.05f) + b.Z * .3f; q.Block(a - tip.Z * .16f, tip, new(.9f, .8f, .28f), Black, .1f); q.Lamp(a, tip, new(.74f, .64f, .08f), tint, 5); }
        q.Glow(p + up * h + b.Z * .8f, 11, tint, .42f, 0, 0, .0045f, Reach.Far);
    }

    /// <summary>Wall panels or mesh that follow the road where no yard stands.</summary>
    static void Fence(WorldContext c, Route route, float s0, float len, float sg)
    {
        var q = c.Kit; var up = Vector3.Up; bool solid = c.Rng.Chance(.4f); Vector3? prev = null;
        for (float s = s0; s <= s0 + len; s += 6)
        {
            if (!route.Closed && (s < 0 || s > route.Length)) break; var f = route.At(s); var o = On(f, sg * (f.Half + 3.6f), -.4f); float g = MathF.Min(c.Land.Height(o.X, o.Z), o.Y); if (f.Kind != SurfaceKind.Road || c.Kept(route, s) || !c.Roads.Clear(o.N(), .5f, g, o.Y + 4, 1.4f) || !c.Roads.Clear(o.N(), .5f, o.Y, o.Y + 1, .8f)) { prev = null; continue; }
            q.Beam(new(o.X, g - 1, o.Z), o + up * 3.2f, .24f, Steel, .5f); if (prev is { } a) { if (solid) q.Beam(a + up * 1.5f, o + up * 1.5f, .2f, ConDark, .3f, Reach.Mid, false, 2.8f); else foreach (float y in new[] { .5f, 1.4f, 2.3f, 3.1f }) q.Beam(a + up * y, o + up * y, .07f, Steel, .5f, Reach.Near); }
            prev = o;
        }
    }
}
