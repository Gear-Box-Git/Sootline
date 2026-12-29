using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
using V2 = System.Numerics.Vector2;
namespace Sootline.Game;

/// <summary>Fills The Stacks: street walls of tower blocks, a deeper city behind, refinery parts between, and steelwork overhead.</summary>
public static class StacksCity
{
    static readonly Color[] Paint = [new(.125f, .100f, .074f), new(.155f, .082f, .048f), new(.20f, .145f, .090f), new(.075f, .088f, .084f), new(.15f, .130f, .104f), new(.165f, .060f, .034f), new(.095f, .096f, .088f), new(.235f, .185f, .128f), new(.085f, .100f, .098f)];
    static readonly Color Steel = Landmarks.Steel, Rust = Landmarks.Rust, Pipe = new(.17f, .062f, .032f);

    public static void Build(WorldContext c)
    {
        // Overhead steel first: it needs the emptiest spots.
        foreach (var r in c.Course.Routes) Overhead(c, r);
        foreach (var r in c.Course.Routes) foreach (float sg in new[] { -1f, 1f }) Street(c, r, sg);
        Fill(c);
    }
    /// <summary>How far along the course a place stands. Only the last race asks, because only there the hour changes on the way.</summary>
    static float Share(WorldContext c, Vector3 p) { if (!Mood.Changes(c.Course)) return 0; var n = c.Roads.Nearest(p.X, p.Z, out _); var r = c.Course.Routes[n.Route]; return r.ToMain(n.Index * r.SampleStep) / c.Course.Main.Length; }
    static int Cell(WorldContext c, Vector3 at) { var l = Mood.Of(c.Course, Share(c, at)).Cells; return l[c.Rng.Int(l.Length)]; }
    static float Wave(float s, float seed) => .5f + .5f * MathF.Sin(s * .0071f + seed) * MathF.Cos(s * .0029f + seed * 2.3f);

    static void Street(WorldContext c, Route r, float sg)
    {
        var rnd = c.Rng; float seed = c.Course.SceneSeed + sg * 3 + r.Id;
        for (float s = 0; s < r.Length;)
        {
            float w = rnd.Range(17, 40), d = rnd.Range(16, 30), next = s + w + rnd.Range(1.5f, 7); var f = r.At(s + w / 2); s = next;
            if (ZoneOf(f.Zone) != Place.Stacks || f.Kind == SurfaceKind.Water) continue;
            // Outside of bends and now and then elsewhere the street opens, so the city behind can be seen.
            bool outside = f.Curvature * sg < -1f / 420; float open = Wave(s, seed); bool low = outside ? rnd.Chance(.62f) : open > .80f;
            float gap = rnd.Range(4.5f, 9.5f) + (outside ? 5 : 0); float bend = MathF.Abs(f.Curvature) * w * w / 8; float lat = sg * (f.Half + 1.6f + gap + bend + d / 2);
            var p = f.Pos + f.Right * lat; var u = V2.Normalize(new(f.Fwd.X, f.Fwd.Z)); var at = new V2(p.X, p.Z); float g = c.Land.Height(p.X, p.Z);
            float rise = low ? rnd.Range(-5, 6) : rnd.Range(20, 46) * (rnd.Chance(.2f) ? 1.55f : 1); float h = f.Pos.Y + rise - g; if (h < 5) continue;
            if (!c.Roads.Clear(at, u, w / 2, d / 2, g, g + h) || !c.Roads.Claim(at, u, w / 2 + .3f, d / 2 + .3f)) { Clutter(c, f, sg); continue; }
            var b = Upright(f); b = new Basis(b.Z * -sg, Vector3.Up, b.X * -sg); // local Z faces the road
            var foot = new Vector3(p.X, g, p.Z); Tower(c, foot, b, new(w, h, d), f.Pos.Y - g, true);
            // A second, taller row close behind.
            float d2 = rnd.Range(18, 32), w2 = rnd.Range(18, 36), lat2 = lat + sg * (d / 2 + d2 / 2 + rnd.Range(3, 10)); var p2 = f.Pos + f.Right * lat2; float g2 = c.Land.Height(p2.X, p2.Z), h2 = f.Pos.Y - g2 + rnd.Range(16, 40) + (low ? 0 : rise * .7f);
            if (c.Roads.Clear(new(p2.X, p2.Z), u, w2 / 2, d2 / 2, g2, g2 + h2) && c.Roads.Claim(new(p2.X, p2.Z), u, w2 / 2, d2 / 2)) Tower(c, new(p2.X, g2, p2.Z), b, new(w2, h2, d2), f.Pos.Y - g2, false);
        }
        // Pipes, risers and signs between the walls and the road.
        for (float s = 20; s < r.Length; s += rnd.Range(16, 34)) { var f = r.At(s); if (ZoneOf(f.Zone) == Place.Stacks && f.Kind == SurfaceKind.Road && !c.Kept(r, s)) Clutter(c, f, sg); }
        for (float s = rnd.Range(0, 60); s < r.Length - 40; s += rnd.Range(110, 210)) PipeRun(c, r, s, rnd.Range(50, 120), sg);
        // Tall things a little way back, seen over the roofs.
        for (float s = rnd.Range(10, 80); s < r.Length; s += rnd.Range(58, 110))
        {
            var f = r.At(s); if (ZoneOf(f.Zone) != Place.Stacks || f.Kind == SurfaceKind.Water) continue; var p = f.Pos + f.Right * (sg * (f.Half + rnd.Range(24, 74))); float g = c.Land.Height(p.X, p.Z); int k = rnd.Int(10); var marks = Mood.Of(c.Course, r.ToMain(s) / c.Course.Main.Length).Marks; string? own = marks.Length > 0 && rnd.Chance(.62f) ? marks[rnd.Int(marks.Length)] : null; float foot = own is "silo" or "watertower" ? 12 : own != null ? 4 : k < 7 ? 4 : 13;
            if (!c.Roads.Clear(p, foot, g, 1e5f) || !c.Roads.Claim(new(p.X, p.Z), V2.UnitX, foot, foot)) continue; var o = new Vector3(p.X, g, p.Z); var b = Upright(f);
            if (own != null) { if (own == "tower") Tower(c, o, b, new(rnd.Range(9, 13), f.Pos.Y - g + rnd.Range(62, 105), rnd.Range(9, 13)), f.Pos.Y - g, false); else Landmarks.Make(c, own, o, b, own switch { "silo" => rnd.Range(34, 46), "watertower" => 26, _ => f.Pos.Y - g + rnd.Range(46, 84) }, f.Pos.Y); }
            else if (k < 6) Landmarks.Chimney(c, o, f.Pos.Y - g + rnd.Range(44, 92), rnd.Range(1.6f, 3.0f), k < 5); else if (k == 6) Landmarks.Make(c, "crane", o, b, f.Pos.Y - g + rnd.Range(48, 70), f.Pos.Y);
            else Landmarks.Make(c, k == 7 ? "tank" : k == 8 ? "sphere" : "watertower", o, b, 24, f.Pos.Y);
        }
    }

    /// <summary>One block with the clutter that breaks its outline. b.Z faces the street.</summary>
    static void Tower(WorldContext c, Vector3 foot, Basis b, Vector3 size, float deck, bool front)
    {
        var q = c.Kit; var r = c.Rng; var up = Vector3.Up; var col = Paint[r.Int(Paint.Length)]; float v = r.Range(.8f, 1.2f); var wall = Mood.Of(c.Course, Share(c, foot)).Wall; col = new(col.R * v * wall.X, col.G * v * wall.Y, col.B * v * wall.Z); float style = r.Next() < .56f ? 0 : r.Next() < .72f ? 1 : 2, h = size.Y;
        q.Tower(foot, b, size, col, r.Next(), r.Range(.14f, .34f), style, deck);
        // A block tucked under a deck gets nothing on its roof.
        if (!c.Roads.Clear(new(foot.X, foot.Z), new(b.X.X, b.X.Z), size.X / 2, size.Z / 2, foot.Y, foot.Y + h + 18)) return;
        var roof = foot + up * h; float hx = size.X / 2, hz = size.Z / 2;
        if (r.Chance(.45f)) { float k = r.Range(.45f, .75f); q.Tower(roof, b, new(size.X * k, r.Range(6, 16), size.Z * k), col * .9f, r.Next(), .2f, style, -40); }
        else for (int i = 0; i < 3; i++) q.Block(roof + b.X * r.Range(-hx, hx) * .7f + b.Z * r.Range(-hz, hz) * .7f + up * 1.2f, b, new(r.Range(2, 6), r.Range(2, 5), r.Range(2, 5)), r.Chance(.5f) ? Steel : Rust, .7f, Reach.Mid);
        q.Block(roof + b.Z * hz + up * .35f, b, new(size.X + .8f, .9f, .8f), col * .7f, .5f, Reach.Mid);
        if (r.Chance(.5f)) { var a = roof + b.X * r.Range(-hx, hx) * .8f + b.Z * r.Range(-hz, hz) * .6f; float m = r.Range(6, 15); q.Beam(a, a + up * m, .22f, Steel, .5f, Reach.Mid); q.Beam(a + up * m * .8f - b.X, a + up * m * .8f + b.X, .12f, Steel); }
        if (!front) return;
        // Street face: ledges, balconies, risers, vents, fire stairs.
        float from = MathF.Max(1, deck - 3); var face = foot + b.Z * hz;
        for (float y = from + r.Range(1, 5); y < h - 2; y += r.Range(7, 13)) { float dep = r.Range(.5f, 1.3f); q.Block(face + up * y + b.Z * dep / 2, b, new(size.X * r.Range(.6f, 1.0f), .55f, dep), new(col.R * 1.35f, col.G * 1.3f, col.B * 1.2f), .45f, Reach.Mid); }
        int n = r.Int(3) + 1; for (int i = 0; i < n; i++) { float x = r.Range(-hx + .8f, hx - .8f), pr = r.Range(.2f, .5f); q.Pipe(face + b.X * x + b.Z * .55f + up * MathF.Max(0, from - 6), face + b.X * x + b.Z * .55f + up * (h + 1.5f), pr, r.Chance(.6f) ? Pipe : Steel, .55f, Reach.Mid); }
        for (int i = 0; i < 5; i++) { var a = face + b.X * r.Range(-hx + 1.5f, hx - 1.5f) + up * r.Range(from, h - 2) + b.Z * .5f; q.Block(a, b, new(r.Range(1.1f, 2.4f), r.Range(.9f, 1.8f), 1.0f), r.Chance(.5f) ? Landmarks.Grey : Rust, .7f, Reach.Near); }
        if (r.Chance(.35f))
        {
            float x = r.Range(-hx + 3, hx - 3); for (float y = from; y < MathF.Min(h - 4, from + 30); y += 3.6f)
            { var a = face + b.X * x + b.Z * .9f + up * y; q.Block(a, b, new(4.4f, .14f, 1.6f), Steel, .8f, Reach.Near); float s = (int)(y / 3.6f) % 2 == 0 ? 1 : -1; q.Beam(a - b.X * 1.7f * s, a + b.X * 1.7f * s + up * 3.6f, .22f, Steel, .8f, Reach.Near, false, .5f); q.Beam(a - b.X * 2.2f + b.Z * .8f + up, a + b.X * 2.2f + b.Z * .8f + up, .08f, Steel, .8f, Reach.Near); }
        }
        if (r.Chance(.30f))
        {
            // Sign flat on the wall, or a blade sign sticking out over the kerb.
            int cell = Cell(c, foot); float y = MathF.Min(h - 3, deck + r.Range(6, 15));
            if (r.Chance(.5f)) { float w = MathF.Min(size.X * .7f, r.Range(6, 11)); q.SignBoard(face + up * y + b.Z * 1.45f, b, new(w, w / 2), cell, .55f); q.Block(face + up * y + b.Z * .9f, b, new(w + .3f, w / 2 + .3f, .9f), Steel, .6f); }
            else if (y > deck + 4) { var a = face + up * y + b.Z * 2.4f + b.X * r.Range(-hx, hx) * .7f; var bb = new Basis(-b.Z, up, b.X); q.Block(a, bb, new(3.9f, 2.1f, .28f), Steel, .6f); q.SignBoard(a + bb.Z * .16f, bb, new(3.7f, 1.9f), cell, .6f); q.SignBoard(a - bb.Z * .16f, new(-bb.X, up, -bb.Z), new(3.7f, 1.9f), cell, .6f); }
        }
    }

    /// <summary>Risers, junction boxes and small posts right behind the barrier.</summary>
    static void Clutter(WorldContext c, in TrackFrame f, float sg)
    {
        var q = c.Kit; var r = c.Rng; var b = Upright(f); var p = On(f, sg * (f.Half + r.Range(3.1f, 4.4f))); float g = c.Land.Height(p.X, p.Z); var up = Vector3.Up; if (!c.Roads.Clear(p.N(), .8f, g, p.Y + 11, .9f)) return;
        switch (r.Int(5))
        {
            case 0: case 1: { int n = 1 + r.Int(3); float h = r.Range(7, 20); for (int i = 0; i < n; i++) q.Pipe(new Vector3(p.X, g, p.Z) + b.Z * i * 1.5f, p + b.Z * i * 1.5f + up * h, .42f, Pipe, .5f, Reach.Mid, false, .25f); q.Block(p + up * r.Range(3, 6) + b.Z * .8f, b, new(1.9f, 2.6f, 2.4f), Rust, .75f); break; }
            case 2: q.Beam(p - up * 8, p + up * r.Range(9, 14), .3f, Steel, .5f); q.Block(p + up * 6, b, new(1.3f, 1.8f, .8f), Landmarks.Grey, .6f); break;
            case 3: q.Block(p + up * .6f, b, new(2.0f, 2.6f, 4.2f), r.Chance(.5f) ? Landmarks.Teal : Rust, .7f); q.Block(p + up * 2.1f, b, new(1.4f, .5f, 1.4f), Steel, .7f, Reach.Near); if (r.Chance(.5f)) q.Plume(p + up * 2, 3, 8, 2, r.Next(), .5f, .4f, Reach.Near); break;
            default: q.Pipe(p + up * 2.6f - b.Z * 7, p + up * 2.6f + b.Z * 7, .35f, Pipe, .5f); foreach (float z in new[] { -5f, 5f }) q.Beam(p + b.Z * z - up * 6, p + b.Z * z + up * 2.6f, .25f, Steel); break;
        }
    }

    /// <summary>A rack of parallel pipes that follows the road at first-floor height.</summary>
    static void PipeRun(WorldContext c, Route r, float s0, float len, float sg)
    {
        float y = c.Rng.Range(6.5f, 11); const float St = 11; int n = (int)(len / St); Vector3? prev = null;
        for (int i = 0; i <= n; i++)
        {
            float s = s0 + i * St; if (!r.Closed && s > r.Length) break; var f = r.At(s); var p = On(f, sg * (f.Half + 4.1f)); float g = c.Land.Height(p.X, p.Z);
            if (c.Kept(r, s) || ZoneOf(f.Zone) != Place.Stacks || f.Kind != SurfaceKind.Road || !c.Roads.Clear(p.N(), 1.6f, g, p.Y + y + 3, .7f)) { prev = null; continue; }
            var up = Vector3.Up; var t = p + up * y; var b = Upright(f); c.Kit.Beam(new(p.X, g, p.Z), t + up * 1.2f, .34f, Steel, .6f); c.Kit.Beam(t - b.X * 1.6f, t + b.X * 1.6f, .3f, Steel, .6f);
            if (prev is { } o) { var side = b.X; float[] rad = [.52f, .3f, .4f]; for (int k = 0; k < 3; k++) c.Kit.Pipe(o + side * ((k - 1) * 1.1f) + up * rad[k], t + side * ((k - 1) * 1.1f) + up * rad[k], rad[k], k == 1 ? Landmarks.Grey : Pipe, .55f, Reach.Mid, false, .25f); }
            prev = t;
        }
    }

    // ------------------------------------------------------------------ over the road
    static void Overhead(WorldContext c, Route r)
    {
        var rnd = c.Rng; float s = rnd.Range(70, 120);
        while (s < r.Length - 60)
        {
            var f = r.At(s); float at = s; s += rnd.Range(62, 118); if (c.Kept(r, at) || ZoneOf(f.Zone) != Place.Stacks || f.Kind != SurfaceKind.Road) continue;
            switch (rnd.Int(9)) { case 0: case 1: case 2: case 3: Bridge(c, f, rnd.Range(14, 23), rnd.Range(2.6f, 4.2f), rnd.Range(-.4f, .4f)); break; case 4: PipeBridge(c, f, rnd.Range(13, 18)); break; case 5: Arch(c, f, rnd.Range(12.5f, 14), rnd.Range(-.05f, .05f)); break; default: break; }
        }
        for (s = 30; s < r.Length - 20; s += rnd.Range(26, 52))
        {
            var f = r.At(s); if (c.Kept(r, s) || ZoneOf(f.Zone) != Place.Stacks || f.Kind == SurfaceKind.Water) continue; int n = 1 + rnd.Int(3); float skew = rnd.Range(-16, 16), h = rnd.Range(16, 26), sag = rnd.Range(1.5f, 4.5f), w = f.Half + rnd.Range(9, 20); var fw = f.Fwd.G();
            Vector3 a = On(f, -w) + fw * skew + Vector3.Up * h, b = On(f, w) - fw * skew + Vector3.Up * (h + rnd.Range(-3, 3)); if (!SpanFree(c, a, b, sag)) continue;
            for (int i = 0; i < n; i++) c.Kit.Wire(a + fw * i * .7f, b + fw * i * .9f, sag + i * .5f, i == 0 ? .09f : .05f);
        }
    }
    /// <summary>Checks that a span clears every road under it, with room for sag.</summary>
    public static bool SpanFree(WorldContext c, Vector3 a, Vector3 b, float sag)
    {
        int n = (int)(a.DistanceTo(b) / 5) + 1;
        for (int i = 0; i <= n; i++) { var p = a.Lerp(b, i / (float)n); if (!c.Roads.Clear(p.N(), 1.5f, p.Y - sag, p.Y + 4, .5f)) return false; }
        return true;
    }
    static bool Ends(WorldContext c, in TrackFrame f, float h, float yaw, out Vector3 a, out Vector3 b, float wide = 0)
    {
        a = b = default; var d = (Upright(f) * new Basis(Vector3.Up, yaw)).X; var o = On(f, 0, 0) + Vector3.Up * h;
        for (float w = MathF.Max(f.Half + 5, wide); w < f.Half + 34; w += 4)
        {
            a = o - d * w; b = o + d * w; bool ok = true; foreach (var p in new[] { a, b }) ok &= c.Roads.Clear(p.N(), 1.8f, c.Land.Height(p.X, p.Z), p.Y + 4, 1.2f) && c.Land.Dry(p.X, p.Z);
            if (ok && SpanFree(c, a, b, .8f) && c.Roads.Claim(new(a.X, a.Z), V2.UnitX, 2, 2) && c.Roads.Claim(new(b.X, b.Z), V2.UnitX, 2, 2)) return true;
        }
        return false;
    }
    static void Feet(WorldContext c, Vector3 a, float t, Color col, Basis b)
    {
        float g = c.Land.Height(a.X, a.Z); foreach (float z in new[] { -1.2f, 1.2f }) c.Kit.Beam(new Vector3(a.X, g, a.Z) + b.Z * z, a + b.Z * z, t, col, .7f, Reach.Mid, true);
        for (float y = MathF.Max(g, a.Y - 26); y < a.Y - 3; y += 4) c.Kit.Beam(new Vector3(a.X, y, a.Z) - b.Z * 1.2f, new Vector3(a.X, y + 4, a.Z) + b.Z * 1.2f, t * .5f, col, .7f);
    }
    public static void Bridge(WorldContext c, in TrackFrame f, float h, float tall, float yaw, float wide = 0)
    {
        if (!Ends(c, f, h, yaw, out var a, out var b, wide)) return; var d = (b - a).Normalized(); var bs = new Basis(d, Vector3.Up, d.Cross(Vector3.Up)); var col = c.Rng.Chance(.5f) ? new Color(.20f, .085f, .045f) : Steel;
        // The girder runs on into the buildings either side. Its solid deck throws a shadow across the road.
        Furniture.Truss(c, a - d * 7, b + d * 7, tall, 3.0f, col, Reach.Far); c.Kit.Block((a + b) / 2 - Vector3.Up * .3f, bs, new(a.DistanceTo(b) + 14, .5f, 3.4f), col, .7f, Reach.Far, true);
        Feet(c, a, .55f, Steel, bs); Feet(c, b, .55f, Steel, bs); if (c.Rng.Chance(.6f)) for (int i = 0; i < 2; i++) c.Kit.Pipe(a - d * 7 + Vector3.Up * (.4f + i * .9f), b + d * 7 + Vector3.Up * (.4f + i * .9f), .35f, Pipe, .5f, Reach.Mid);
        if (c.Rng.Chance(.55f)) { var m = (a + b) / 2 + d * c.Rng.Range(-5, 5) + Vector3.Up * tall * .5f; bool fwd = bs.Z.Dot(f.Fwd.G()) < 0; var sb = fwd ? bs : new Basis(-bs.X, bs.Y, -bs.Z); c.Kit.SignBoard(m + sb.Z * 1.8f, sb, new(tall * 2.4f, tall * 1.2f), Cell(c, m), .6f, false, Reach.Mid); c.Kit.Block(m + sb.Z * 1.65f, sb, new(tall * 2.5f, tall * 1.28f, .2f), Steel, .6f); }
        for (int i = -1; i <= 1; i += 2) c.Kit.Glow((a + b) / 2 + d * (i * f.Half * .8f) - Vector3.Up * .9f + bs.Z * 1.8f, 3.5f, new(1, .3f, .1f), .9f, 0, 0, .004f);
    }
    public static void PipeBridge(WorldContext c, in TrackFrame f, float h)
    {
        if (!Ends(c, f, h, 0, out var a, out var b)) return; var d = (b - a).Normalized(); var bs = new Basis(d, Vector3.Up, d.Cross(Vector3.Up)); float[] rad = [.9f, .5f, .7f]; var up = Vector3.Up;
        for (int k = 0; k < 3; k++) { var o = bs.Z * ((k - 1) * 1.7f); c.Kit.Pipe(a + o - d * 5, b + o + d * 5, rad[k], k == 1 ? Landmarks.Grey : Pipe, .55f, Reach.Far, true, .25f, true); for (int i = 1; i < 5; i++) { var p = a.Lerp(b, i / 5f) + o; c.Kit.Pipe(p - d * .25f, p + d * .25f, rad[k] * 1.25f, Steel, .6f, Reach.Mid); } }
        Furniture.Truss(c, a - up * 2, b - up * 2, 1.4f, 3.6f, Steel, Reach.Mid); Feet(c, a, .5f, Steel, bs); Feet(c, b, .5f, Steel, bs); if (c.Rng.Chance(.6f)) c.Kit.Plume(a.Lerp(b, .3f) + up, 4, 11, 2, c.Rng.Next(), .5f, .55f, Reach.Mid);
    }
    /// <summary>Rusty gantry with a big painted sign, as over the entry to the district.</summary>
    public static void Arch(WorldContext c, in TrackFrame f, float h, float tilt)
    {
        if (!Ends(c, f, h, tilt, out var a, out var b)) return; var d = (b - a).Normalized(); var bs = Upright(f); Furniture.Truss(c, a, b, 1.8f, 1.6f, Rust, Reach.Mid); var x = d.Cross(Vector3.Up); var fb = new Basis(d, Vector3.Up, x); Feet(c, a, .5f, Rust, fb); Feet(c, b, .5f, Rust, fb);
        var m = (a + b) / 2 + Vector3.Up * .6f; int cell = Cell(c, m); var roll = bs * new Basis(Vector3.Back, c.Rng.Range(-.05f, .05f)); c.Kit.Block(m + bs.Z * 1.1f, roll, new(11.6f, 5.6f, .25f), Steel, .7f, Reach.Mid, true); c.Kit.SignBoard(m + bs.Z * 1.26f, roll, new(11, 5.2f), cell, .7f);
        for (int i = -1; i <= 1; i += 2) c.Kit.Lamp(m + bs.Z * 2.2f + bs.X * i * 3.4f + Vector3.Up * 3.3f, bs, new(1.6f, .25f, .5f), new(1, .75f, .4f), 4);
    }

    // ------------------------------------------------------------------ behind the streets
    static void Fill(WorldContext c)
    {
        var r = c.Rng; float step = c.Quality == 0 ? 58 : 46; var lo = c.Roads.Min - new V2(420); var hi = c.Roads.Max + new V2(420);
        for (float z = lo.Y; z < hi.Y; z += step)
            for (float x = lo.X; x < hi.X; x += step)
            {
                float px = x + r.Range(-12, 12), pz = z + r.Range(-12, 12); var n = c.Roads.Nearest(px, pz, out float d); if (n.Zone != Place.Stacks || d > 440 || n.Kind == SurfaceKind.Water || !c.Land.Dry(px, pz)) continue;
                float g = c.Land.Height(px, pz); float a = r.Range(-.25f, .25f); var u = new V2(MathF.Cos(a), MathF.Sin(a)); float w = r.Range(20, 40), dp = r.Range(18, 34), far = MathX.Clamp01((d - 40) / 260);
                float h = n.P.Y - g + r.Range(4, 30) + far * r.Range(10, 62) + (r.Chance(.07f) ? 45 : 0);
                if (d < 62) h = MathF.Min(h, n.P.Y - g + 12);
                if (!c.Roads.Clear(new(px, pz), u, w / 2, dp / 2, g, g + h, 5)) { h = n.P.Y - g - 7.5f; if (h < 4 || !c.Roads.Clear(new(px, pz), u, w / 2, dp / 2, g, g + h, 5)) continue; }
                if (!c.Roads.Claim(new(px, pz), u, w / 2, dp / 2)) continue; var b = new Basis(new Vector3(u.X, 0, u.Y), Vector3.Up, new Vector3(-u.Y, 0, u.X)); var foot = new Vector3(px, g, pz);
                if (r.Chance(.06f) && d > 60) Landmarks.Chimney(c, foot, n.P.Y - g + r.Range(60, 120), r.Range(2, 3.6f), r.Chance(.5f)); else if (r.Chance(.05f) && d > 50) Landmarks.Make(c, "tank", foot, b, 26, n.P.Y); else Tower(c, foot, b, new(w, h, dp), n.P.Y - g, false);
            }
    }
}
