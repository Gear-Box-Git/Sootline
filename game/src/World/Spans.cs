using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
namespace Sootline.Game;

/// <summary>Landmarks that craft pass through or under. They follow the road, so they fit bends, slopes and banking.</summary>
public static class Spans
{
    static readonly Color Con = new(.15f, .13f, .11f), Steel = Landmarks.Steel, Rust = Landmarks.Rust, Violet = new(.62f, .66f, 1);
    /// <summary>Builds the mark if its look is a span. Returns false for things that stand beside the road.</summary>
    public static bool Over(WorldContext c, string k, in TrackFrame f, in Landmark l)
    {
        float wide = l.Size / 2, len = k switch { "pipetunnel" => 45, "coilring" => 30, "lightningarray" => 60, "dam" => l.Size / 2, "bridge" => 60, _ => 22 };
        switch (k)
        {
            case "bridge": if (Broken(c, l)) break; StacksCity.Bridge(c, f, 15.5f, 4.6f, l.YawDeg * MathF.PI / 180, wide); break;
            case "pipebridge": StacksCity.PipeBridge(c, f, 14); break;
            case "arch": StacksCity.Arch(c, f, 13, 0); break;
            case "gantry": WorksField.Portal(c, f); break;
            case "overpass": Overpass(c, f, wide, l.Name); break;
            case "pipetunnel": Tunnel(c, l, wide); break;
            case "coilring": Rings(c, l, wide); break;
            case "lightningarray": Array(c, l, wide); break;
            case "dam": Dam(c, l); break;
            default: return false;
        }
        c.Spanned.Add((l.S - len, l.S + len)); return true;
    }
    static float Ground(WorldContext c, Vector3 p) => c.Land.Height(p.X, p.Z);

    /// <summary>A city street crossing overhead on fat piers.</summary>
    static void Overpass(WorldContext c, in TrackFrame f, float wide, string name)
    {
        var q = c.Kit; var b = Upright(f); var up = Vector3.Up; float h = 13.5f; var o = On(f, 0) + up * h; const float W = 11;
        // Run the deck out only as far as it stays clear of the other roads.
        float L = wide + 5, R = wide + 5; while (L < wide + 60 && StacksCity.SpanFree(c, o - b.X * L, o - b.X * (L + 6), 1)) L += 6; while (R < wide + 60 && StacksCity.SpanFree(c, o + b.X * R, o + b.X * (R + 6), 1)) R += 6;
        var m = o + b.X * (R - L) / 2; q.Block(m + up, b, new(L + R, 1.8f, W), Con, .35f, Reach.Far, true); foreach (float z in new[] { -1f, 1f }) { q.Block(m + up * 2.5f + b.Z * z * (W / 2 - .2f), b, new(L + R, 1.2f, .4f), Con, .4f, Reach.Far); q.Block(m - up * .5f + b.Z * z * 3, b, new(L + R, 1.4f, .9f), Con, .5f, Reach.Far); }
        foreach (float x in new[] { -wide - 1.4f, wide + 1.4f }) { var p = o + b.X * x; float g = Ground(c, p); if (c.Roads.Clear(p.N(), 1.2f, g, p.Y - 2, .4f)) q.Block(new(p.X, (g + p.Y) / 2, p.Z), b, new(2.4f, p.Y - g, W * .7f), Con, .4f, Reach.Far); }
        for (float x = -L + 8; x < R - 4; x += 17) { var p = o + b.X * x + up * 2; q.Beam(p, p + up * 7, .2f, Steel); q.Lamp(p + up * 7, b, new(.5f, .2f, 2), new(1, .7f, .35f), 4); q.Glow(p + up * 6.8f, 6, new(1, .62f, .28f), .4f, 0, 0, .004f, Reach.Far); }
        if (!Landmarks.Paint(c, name, o + up * 1.6f + b.Z * (W / 2 + .3f), b, 9, .1f)) q.SignBoard(o + up * 1.6f + b.Z * (W / 2 + .5f), b, new(9, 4.4f), c.Rng.Int(12), .7f);
    }

    /// <summary>Ninety metres of hoops and fat pipes wrapped round the road.</summary>
    static void Tunnel(WorldContext c, in Landmark l, float wide)
    {
        var q = c.Kit; var r = c.Course.Main; const int Sides = 9; const float Step = 7.5f; var prev = new Vector3[Sides + 1]; float[] rad = [1.1f, .5f, .8f, .45f, .9f, .6f, .5f, .9f, .45f, 1.1f]; bool have = false;
        for (float s = l.S - 41; s <= l.S + 41; s += Step)
        {
            var f = r.At(s); var t = Tilted(f); var o = On(f, 0); float w = MathF.Max(wide, f.Half + 2.6f) + .8f; var now = new Vector3[Sides + 1];
            for (int i = 0; i <= Sides; i++) { float a = MathF.PI * i / Sides; now[i] = o + t.X * (-MathF.Cos(a) * w) + t.Y * (MathF.Pow(MathF.Max(0, MathF.Sin(a)), .62f) * 13.6f - 1); }
            if (Blocked(c, r.Id, now[0], now[Sides])) { have = false; continue; }
            for (int i = 0; i < Sides; i++) q.Beam(now[i], now[i + 1], .7f, Rust, .8f, Reach.Far, true);
            for (int i = 0; i <= Sides; i++) if (have) { var off = (now[i] - o - t.Y * 5).Normalized() * (rad[i] + .4f); q.Pipe(prev[i] + off, now[i] + off, rad[i], i % 3 == 0 ? new(.17f, .062f, .032f) : i % 3 == 1 ? Landmarks.Grey : Landmarks.Ochre, .6f, Reach.Far, i is 4 or 5, .25f, true); }
            foreach (int i in new[] { 2, 7 }) { var p = now[i] - t.Y * .7f; q.Lamp(p, t, new(.5f, .25f, 2.4f), new(1, .62f, .28f), 5); q.Glow(p, 5, new(1, .6f, .25f), .45f); }
            if (c.Rng.Chance(.35f)) q.Plume(now[c.Rng.Int(3)] + t.Y, 3, 8, 2, c.Rng.Next(), .4f, .5f, Reach.Mid); now.CopyTo(prev, 0); have = true;
        }
    }
    static bool Blocked(WorldContext c, int route, params Vector3[] p) => p.Any(x => Corridor.Inside(c.Course, SpeedClass.Unlicensed, -1, x.N(), -1, out _));

    /// <summary>Three copper hoops the course flies through.</summary>
    static void Rings(WorldContext c, in Landmark l, float wide)
    {
        var q = c.Kit; for (int i = -1; i <= 1; i++)
        {
            var f = c.Course.Main.At(l.S + i * 14); var t = Tilted(f); float rad = MathF.Max(wide, f.Half + 4) + 1.5f; var o = On(f, 0, 5); if (Blocked(c, 0, o - t.X * rad - t.Y * 5, o + t.X * rad - t.Y * 5)) continue; const int N = 28; Vector3 P(int k, float r) { float a = k * MathF.Tau / N; return o + (t.X * MathF.Cos(a) + t.Y * MathF.Sin(a)) * r; }
            for (int k = 0; k < N; k++) { q.Pipe(P(k, rad), P(k + 1, rad), i == 0 ? 1.5f : 1.0f, k % 2 == 0 ? new(.34f, .13f, .045f) : new(.26f, .10f, .04f), .12f, Reach.Far, true, .5f, true); if (k % 2 == 0) { q.Pipe(P(k, rad - 1.4f), P(k, rad + 1.9f), .55f, Steel, .3f, Reach.Mid); q.Lamp(P(k, rad - 1.55f), t, new(.5f, .5f, .5f), Violet, 3); } }
            foreach (float a in new[] { .25f, .5f, .75f }) q.Glow(o + (t.X * MathF.Cos(a * MathF.PI) + t.Y * MathF.Sin(a * MathF.PI)) * rad, 16, Violet, .5f, .8f, a + i * .3f, .01f, Reach.Far);
            foreach (float sg in new[] { -1f, 1f }) { var p = o + t.X * sg * (rad + .5f); float g = Ground(c, p); var foot = new Vector3(p.X, g, p.Z) + t.X * sg * 5; if (!Blocked(c, 0, foot)) { q.Beam(foot, p, 1.1f, Steel, .5f, Reach.Far); q.Beam(foot + t.X * sg * 4, p + t.Y * rad * .5f - t.X * sg * rad * .13f, .8f, Steel, .5f, Reach.Far); } }
            c.Anchors.Add(o + t.Y * (rad + 2));
        }
    }

    /// <summary>A harp of tall masts either side, strung across the road.</summary>
    static void Array(WorldContext c, in Landmark l, float wide)
    {
        var q = c.Kit; var pl = Vector3.Zero; var pr = Vector3.Zero; bool have = false;
        for (int i = -2; i <= 2; i++)
        {
            var f = c.Course.Main.At(l.S + i * 23); var b = Upright(f); float w = MathF.Max(wide, f.Half + 4), h = 46 - MathF.Abs(i) * 5; Vector3 a = On(f, 0) - b.X * w, d = On(f, 0) + b.X * w; bool ok = true;
            foreach (var p in new[] { a, d }) ok &= c.Roads.Clear(p.N(), 1.4f, Ground(c, p), p.Y + h, .8f); if (!ok) { have = false; continue; }
            foreach (var p in new[] { a, d })
            {
                float g = Ground(c, p); var top = p + Vector3.Up * h; Landmarks.Legs(q, new(p.X, g, p.Z), b, 1.5f, .5f, top.Y - g, .3f, Steel, 9); WorksField.Insulator(c, top, 6, 1.0f, Reach.Far); var ring = top + Vector3.Up * 6.4f;
                q.Add(WorksField.Ring, q.Grime, new(Basis.Identity.Scaled(new(2.6f, 2, 2.6f)), ring), Landmarks.Grey, new(.1f, 0, 0, .5f), Reach.Far); q.Glow(ring, 11, Violet, .75f, .7f, c.Rng.Next(), .008f, Reach.Far); c.Anchors.Add(ring + Vector3.Up);
            }
            q.Wire(a + Vector3.Up * h, d + Vector3.Up * h, 5, .1f, 16); q.Wire(a + Vector3.Up * h * .72f, d + Vector3.Up * h * .72f, 3, .07f, 16);
            if (have) { q.Wire(pl, a + Vector3.Up * h, 1, .07f, 8); q.Wire(pr, d + Vector3.Up * h, 1, .07f, 8); } pl = a + Vector3.Up * h; pr = d + Vector3.Up * h; have = true;
        }
    }

    /// <summary>Concrete wall under the road for the length of the crest: water high on the left, ribs and a long drop on the right.</summary>
    static void Dam(WorldContext c, in Landmark l)
    {
        var q = c.Kit; var r = c.Course.Main; int n = 0; var up = Vector3.Up;
        for (float s = l.S - l.Size / 2; s < l.S + l.Size / 2; s += 8, n++)
        {
            var f = r.At(s); if (f.Kind == SurfaceKind.Water) continue; var b = Upright(f); float w = f.Half * 2 + 2.4f; var o = On(f, 0, -2.8f) - up * (MathF.Abs(f.Right.Y) * w * .5f); var side = o + b.X * (f.Half + 14); float drop = Math.Clamp(o.Y - Ground(c, side) + 4, 6, 60);
            bool under = !c.Roads.Clear(new System.Numerics.Vector2(o.X, o.Z), new(b.X.X, b.X.Z), f.Half, 4, o.Y - drop, o.Y - 4, 0); if (under) continue;
            q.Block(o - up * drop / 2, b, new(w, drop, 8.6f), Con, .12f, Reach.Far); if (n % 2 == 0) { var lean = b * new Basis(Vector3.Back, .16f); q.Block(o - up * drop * .52f + b.X * (f.Half + 1.2f + drop * .05f), lean, new(4, drop, 2.2f), Con * 1.1f, .15f, Reach.Far); }
            if (n % 4 == 1) { var p = o + b.X * (f.Half + 2.4f) - up * 3; q.Lamp(p, b, new(.5f, .5f, 1.6f), new(.85f, .95f, 1), 4, Reach.Far); q.Glow(p, 8, new(.7f, .85f, 1), .5f, 0, 0, .004f, Reach.Far); }
            if (n % 7 == 3 && drop > 25) { var p = o + b.X * (f.Half + 3.5f) - up * drop * .55f; q.Pipe(p - b.X * 3, p + b.X * 2, 1.7f, Steel, .6f, Reach.Far, false, .2f, true); q.Plume(p + b.X * 7 - up * drop * .45f, 12, drop * .5f, 2, c.Rng.Next(), .1f, .8f); }
        }
    }

    /// <summary>A truss bridge that carries the road itself, broken where the road is. Only for marks beside a gap.</summary>
    static bool Broken(WorldContext c, in Landmark l)
    {
        var r = c.Course.Main; float mark = l.S; bool gap = false; for (float s = mark - 60; s <= mark + 60; s += 4) gap |= r.At(s).Kind == SurfaceKind.Gap; if (!gap) return false;
        foreach (float sg in new[] { -1f, 1f }) for (float s = mark - 120; s < mark + 120; s += 8)
        {
            var f = r.At(s); var g = r.At(s + 8); if (f.Kind != SurfaceKind.Road || g.Kind != SurfaceKind.Road) { if (f.Kind == SurfaceKind.Road) { var e = On(f, sg * (f.Half + 1.9f), 8); c.Kit.Beam(e, e + f.Fwd.G() * 6 - Vector3.Up * 3, .5f, Rust, 1, Reach.Far); } continue; }
            Vector3 a = On(f, sg * (f.Half + 1.9f), -1), b = On(g, sg * (g.Half + 1.9f), -1), u = f.Up.G(), v = g.Up.G(); if (Blocked(c, 0, a + u, b + v)) continue; const float H = 9;
            c.Kit.Beam(a, b, .8f, Rust, .8f, Reach.Far); c.Kit.Beam(a + u * H, b + v * H, .7f, Rust, .8f, Reach.Far, true); c.Kit.Beam(a, a + u * H, .45f, Rust, .8f, Reach.Far); c.Kit.Beam(a, b + v * H, .35f, Rust, .8f, Reach.Far); c.Kit.Beam(a + u * H, b, .35f, Rust, .8f, Reach.Far);
        }
        return true;
    }
}
