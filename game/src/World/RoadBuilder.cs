using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
namespace Sootline.Game;

/// <summary>Decks, their thickness and piers, barriers, lamps, ragged ends, branch mouths and shutters.</summary>
public static class RoadBuilder
{
    public const uint RoadLayer = 2; const int Chunk = 16; const float LampStep = 46;
    static readonly Color Red = new(.50f, .058f, .030f), Bone = new(.50f, .415f, .30f), Yellow = new(.62f, .36f, .035f), Dark = new(.050f, .052f, .055f), Steel = new(.11f, .10f, .09f), Rust = new(.22f, .085f, .04f);
    static readonly Color Warm = new(1f, .70f, .34f), Cold = new(.82f, .92f, 1f);
    static Mesh? _jersey;

    public static void Build(WorldContext c)
    {
        _jersey ??= Jersey();
        foreach (var r in c.Course.Routes) PlaceLamps(c, r);
        foreach (var r in c.Course.Routes) { var open = Openings(c, r); Deck(c, r, open); Rails(c, r, open); Piers(c, r); Ends(c, r); if (!r.IsMain) Mouth(c, r); }
    }
    static bool Locked(WorldContext c, Route r) => !r.IsMain && r.MinClass > c.Sim.Config.Class;

    /// <summary>For each side (0 left, 1 right) and sample: true where another drivable road overlaps the edge, so no wall may stand there.</summary>
    static bool[][] Openings(WorldContext c, Route r)
    {
        var o = new[] { new bool[r.Samples.Length], new bool[r.Samples.Length] };
        for (int i = 0; i < r.Samples.Length; i++)
            for (int k = 0; k < 2; k++) { var s = r.Samples[i]; float sg = k == 0 ? -1 : 1; o[k][i] = Corridor.Inside(c.Course, c.Sim.Config.Class, r.Id, s.Pos + s.Right * (sg * s.Half), .1f, out _) || Corridor.Inside(c.Course, c.Sim.Config.Class, r.Id, s.Pos + s.Right * (sg * (s.Half + 1.05f)), .1f, out _); }
        return o;
    }

    static void Deck(WorldContext c, Route r, bool[][] open)
    {
        var mat = Kit.Mat("road"); var L = c.Lamps[r.Id];
        var img = Image.CreateEmpty(Math.Max(1, L.Count), 1, false, Image.Format.Rgbaf);
        for (int i = 0; i < L.Count; i++) img.SetPixel(i, 0, new(L[i].Pos.X, L[i].Pos.Y, L[i].Pos.Z, L[i].Energy));
        mat.SetShaderParameter("lamps", ImageTexture.CreateFromImage(img)); mat.SetShaderParameter("lamp_count", (float)L.Count); mat.SetShaderParameter("lamp_loop", r.Closed); mat.SetShaderParameter("lamp_taps", c.Quality == 0 ? 3 : c.Quality == 1 ? 5 : 7);
        int n = r.Samples.Length, segs = r.Closed ? n : n - 1; float step = r.SampleStep, slot = r.Length / Math.Max(1, r.Closed ? L.Count : L.Count - 1);
        for (int c0 = 0; c0 < segs; c0 += Chunk)
        {
            var top = new Buf(); var side = new Buf(); int c1 = Math.Min(segs, c0 + Chunk);
            for (int i = c0; i < c1; i++)
            {
                var a = r.Samples[i]; var b = r.Samples[(i + 1) % n]; if (a.Kind != SurfaceKind.Road) continue;
                bool hz = Near(r, i, 3); int ia = i, ib = (i + 1) % n; bool drop = !r.IsMain;
                Vector3[] pa = Row(c, r, a, open, ia, out var inA), pb = Row(c, r, b, open, ib, out var inB);
                // Branch deck fully inside the main road would only fight with it.
                if (drop && inA && inB) continue;
                float[] la = Lats(a.Half), lb = Lats(b.Half);
                Color ca = new(open[0][ia] ? 0 : 1, open[1][ia] ? 0 : 1, hz ? 1 : 0, 1), cb = new(open[0][ib] ? 0 : 1, open[1][ib] ? 0 : 1, hz ? 1 : 0, 1);
                float sa = i * step, sb = (i + 1) * step; Vector3 ua = a.Up.G(), ub = b.Up.G(), fa = a.Fwd.G(), fb = b.Fwd.G();
                for (int k = 0; k + 1 < la.Length; k++)
                    top.Quad(new(pa[k], ua, fa, new(la[k], sa), new(a.Half, sa / slot), ca), new(pb[k], ub, fb, new(lb[k], sb), new(b.Half, sb / slot), cb),
                        new(pb[k + 1], ub, fb, new(lb[k + 1], sb), new(b.Half, sb / slot), cb), new(pa[k + 1], ua, fa, new(la[k + 1], sa), new(a.Half, sa / slot), ca));
                // Edge beam and belly.
                Vector3 da = -ua, db = -ub, ra = a.Right.G(), rb = b.Right.G(); var con = new Color(.085f, .072f, .060f, 1); int z = la.Length - 1;
                Vector3 l0 = pa[0], l1 = pb[0], r0 = pa[z], r1 = pb[z];
                side.Flat(l1, l0, l0 + da * 1.5f, l1 + db * 1.5f, -ra, con); side.Flat(r0, r1, r1 + db * 1.5f, r0 + da * 1.5f, ra, con);
                side.Flat(l1 + db * 1.5f, l0 + da * 1.5f, l0 + da * 2.6f + ra * 4, l1 + db * 2.6f + rb * 4, -ra - ua, con); side.Flat(r0 + da * 1.5f, r1 + db * 1.5f, r1 + db * 2.6f - rb * 4, r0 + da * 2.6f - ra * 4, ra - ua, con);
                side.Flat(l1 + db * 2.6f + rb * 4, l0 + da * 2.6f + ra * 4, r0 + da * 2.6f - ra * 4, r1 + db * 2.6f - rb * 4, -ua, con);
            }
            if (top.Count == 0) continue;
            var m = new ArrayMesh(); top.Commit(m); side.Commit(m); m.SurfaceSetMaterial(0, mat); m.SurfaceSetMaterial(1, c.Kit.Grime);
            c.Root.AddChild(new MeshInstance3D { Mesh = m, Layers = RoadLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 2600 * c.Kit.RangeScale });
        }
    }
    static bool Near(Route r, int i, int k)
    {
        int n = r.Samples.Length;
        for (int d = -2; d <= k; d++) { int j = r.Closed ? ((i + d) % n + n) % n : Math.Clamp(i + d, 0, n - 1); if (r.Samples[j].Kind != SurfaceKind.Road) return true; }
        return false;
    }
    static float[] Lats(float h) => [-h - 1.1f, -h, -h / 3, h / 3, h, h + 1.1f];
    static Vector3[] Row(WorldContext c, Route r, in TrackFrame f, bool[][] open, int i, out bool inside)
    {
        var l = Lats(f.Half); var p = new Vector3[l.Length]; inside = !r.IsMain;
        for (int k = 0; k < l.Length; k++)
        {
            var q = f.Pos + f.Right * l[k]; float down = 0; bool rim = k == 0 || k == l.Length - 1;
            if (!r.IsMain)
            {
                // Settle onto the main road where the two overlap, a finger lower so only one surface shows.
                if (Corridor.Lateral(c.Course.Main, q, out float lat, out float h, out float half, out _) && MathF.Abs(lat) < half + .4f && MathF.Abs(h) < 1.6f) down = h + .06f;
                else inside = false;
            }
            else if (rim && open[k == 0 ? 0 : 1][i]) down = .12f;
            p[k] = (q - f.Up * down).G();
        }
        return p;
    }

    // ------------------------------------------------------------------ barriers
    static void Rails(WorldContext c, Route r, bool[][] open)
    {
        int n = r.Samples.Length, segs = r.Closed ? n : n - 1;
        for (int k = 0; k < 2; k++)
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n; var a = r.Samples[i]; var b = r.Samples[j]; if (a.Kind != SurfaceKind.Road || open[k][i] || open[k][j]) continue;
                float sg = k == 0 ? -1 : 1; Vector3 p = On(a, sg * a.Half), q = On(b, sg * b.Half), z = (q - p) * -sg, up = (a.Up + b.Up).G().Normalized(); float len = z.Length(); z /= len;
                var x = up.Cross(z).Normalized(); var bs = new Basis(x, up, z * (len - .07f)); var mid = (p + q) * .5f;
                if (Corridor.Inside(c.Course, c.Sim.Config.Class, r.Id, (mid + x * .2f).N(), .1f, out _) || Corridor.Inside(c.Course, c.Sim.Config.Class, r.Id, (mid + x * .9f).N(), .1f, out _)) continue;
                bool works = ZoneOf(a.Zone) != Place.Stacks; int g = i % 6; Color col = works ? (g < 3 ? Yellow : Dark) : (g < 2 ? Red : Bone);
                float v = .86f + .28f * c.Rng.Next();
                c.Kit.Add(_jersey!, c.Kit.Grime, new(bs, mid), new(col.R * v, col.G * v, col.B * v, 1), new(works ? .16f : .24f, 0, .16f, .25f), Reach.Mid);
                if (i % 3 == 1) c.Kit.Lamp(mid + up * 1.47f + x * .42f, new(x, up, z), new(.16f, .10f, len * .92f), works ? Cold : new(1f, .88f, .66f), 2.6f);
            }
    }
    /// <summary>One barrier block, 1 long, road face at x = 0, body toward +x.</summary>
    static ArrayMesh Jersey()
    {
        Vector2[] p = [new(0, -.1f), new(0, .16f), new(.24f, .46f), new(.33f, 1.32f), new(.41f, 1.42f), new(.70f, 1.42f), new(.78f, 1.32f), new(.86f, .46f), new(1.05f, .16f), new(1.05f, -.1f)];
        List<Vector3> v = [], nn = []; const float E = .5f;
        for (int i = 0; i + 1 < p.Length; i++)
        {
            Vector2 a = p[i], b = p[i + 1]; var n = new Vector3(-(b.Y - a.Y), b.X - a.X, 0).Normalized(); Vector3 A = new(a.X, a.Y, -E), B = new(b.X, b.Y, -E), C = new(b.X, b.Y, E), D = new(a.X, a.Y, E);
            v.AddRange([A, B, C, A, C, D]); for (int k = 0; k < 6; k++) nn.Add(n);
        }
        for (int i = 1; i + 1 < p.Length; i++)
        {
            v.AddRange([new(p[0].X, p[0].Y, E), new(p[i].X, p[i].Y, E), new(p[i + 1].X, p[i + 1].Y, E)]); nn.AddRange([Vector3.Back, Vector3.Back, Vector3.Back]);
            v.AddRange([new(p[0].X, p[0].Y, -E), new(p[i + 1].X, p[i + 1].Y, -E), new(p[i].X, p[i].Y, -E)]); nn.AddRange([Vector3.Forward, Vector3.Forward, Vector3.Forward]);
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = nn.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }

    // ------------------------------------------------------------------ lamps
    static void PlaceLamps(WorldContext c, Route r)
    {
        int count = Math.Max(2, (int)MathF.Round(r.Length / LampStep)); float step = r.Length / (r.Closed ? count : count - 1);
        for (int i = 0; i < count; i++)
        {
            var f = r.At(i * step); bool works = ZoneOf(f.Zone) != Place.Stacks; float sg = i % 2 == 0 ? 1 : -1; var no = new LampSlot(default, 0);
            var foot = f.Pos + f.Right * (sg * (f.Half + 1.5f)); var up = (f.Up.G() + Vector3.Up * .5f).Normalized(); var bs = Tilted(f);
            if (f.Kind != SurfaceKind.Road || (works && i % 3 != 0) || Corridor.Inside(c.Course, SpeedClass.Unlicensed, r.Id, foot, -1.4f, out _) || !c.Roads.Clear(new System.Numerics.Vector2(foot.X, foot.Z), System.Numerics.Vector2.UnitX, .2f, .2f, foot.Y + 5.2f, foot.Y + 11, .4f)) { c.Lamps[r.Id].Add(no); continue; }
            var p = foot.G(); float hgt = 9.6f; var arm = -bs.X * sg; var head = p + up * hgt + arm * 4.4f; var lit = Mood.Tint(works ? Cold : Warm, Mood.Of(c.Course, i * step / r.Length).Lamp);
            c.Kit.Beam(p - up * 2, p + up * hgt, .26f, Steel, .5f, Reach.Mid, true); c.Kit.Beam(p + up * hgt, head + up * .15f, .16f, Steel, .5f, Reach.Mid, true); c.Kit.Beam(p + up * (hgt - 1.6f), p + up * hgt + arm * 1.6f, .10f, Steel);
            c.Kit.Block(head + up * .14f, bs, new(2.7f, .22f, 1.0f), Steel, .5f, Reach.Mid, true); c.Kit.Lamp(head - up * .02f, bs, new(2.5f, .12f, .84f), lit, works ? 2.6f : 5f);
            c.Kit.Glow(head - up * .3f, works ? 5 : 8.5f, new(lit.R, lit.G * .9f, lit.B * .8f), works ? .26f : .40f, minShare: .0045f, reach: Reach.Far);
            c.Lamps[r.Id].Add(new(head, works ? .55f : 1f));
        }
    }

    static void Piers(WorldContext c, Route r)
    {
        for (float s = 10; s < r.Length - 8; s += 42)
        {
            var f = r.At(s); if (f.Kind != SurfaceKind.Road) continue; var p = On(f, 0, -2.6f); float g = c.Land.Height(p.X, p.Z); if (p.Y - g < 1.5f) continue;
            if (!r.IsMain && Corridor.Inside(c.Course, SpeedClass.Unlicensed, r.Id, f.Pos, 0, out _)) continue;
            var b = Upright(f); float w = f.Half * 1.25f; var con = new Color(.12f, .10f, .085f);
            foreach (float x in p.Y - g > 22 ? new[] { -.36f, .36f } : [0f])
            {
                var q = p + b.X * (x * w); if (!c.Roads.Clear(new System.Numerics.Vector2(q.X, q.Z), System.Numerics.Vector2.UnitX, 1.6f, 1.6f, g, p.Y - 4, .8f)) continue;
                c.Kit.Block(new(q.X, (q.Y + g) / 2 - 1, q.Z), b, new(3, q.Y - g + 2, 2.4f), con, .35f, Reach.Mid);
            }
            c.Kit.Block(p - f.Up.G() * .75f, Tilted(f), new(w * 1.2f, 1.5f, 2.6f), con, .35f);
        }
    }

    // ------------------------------------------------------------------ ragged ends
    static void Ends(WorldContext c, Route r)
    {
        int n = r.Samples.Length;
        for (int i = 0; i < n; i++)
        {
            if (!r.Closed && i == n - 1) break; int j = (i + 1) % n; var a = r.Samples[i]; var b = r.Samples[j]; if ((a.Kind == SurfaceKind.Road) == (b.Kind == SurfaceKind.Road)) continue;
            // Frame j is the first of the next surface, so the road stops or starts exactly there.
            bool leaving = a.Kind == SurfaceKind.Road, gap = (leaving ? b : a).Kind == SurfaceKind.Gap; var f = b; var o = (leaving ? f.Fwd : -f.Fwd).G(); var t = Tilted(f); var con = new Color(.10f, .088f, .074f);
            for (float x = -f.Half - .6f; x < f.Half + .6f;)
            {
                float w = c.Rng.Range(1.1f, 2.6f), len = gap ? c.Rng.Range(.2f, 2.1f) : .5f, th = c.Rng.Range(.5f, 1.5f); var p = On(f, x + w / 2, -th / 2 - .05f);
                var tip = t * new Basis(Vector3.Right, c.Rng.Range(-.10f, .10f)); c.Kit.Block(p + o * (len / 2 - .2f), tip, new(w, th, len + .4f), con, .3f);
                if (gap) for (int k = 0; k < 2; k++) { var q = p + o * len + f.Right.G() * c.Rng.Range(-w / 2, w / 2); c.Kit.Beam(q - o, q + o * c.Rng.Range(.5f, 1.7f) + Vector3.Up * c.Rng.Range(-.9f, .3f), .07f, Rust, 1, Reach.Near); }
                x += w;
            }
            foreach (float sg in new[] { -1f, 1f })
            {
                var p = On(f, sg * (f.Half + .5f)) - o * .6f; var up = f.Up.G(); c.Kit.Block(p + up * 1.2f, t, new(.9f, 2.6f, .9f), Yellow, .3f, Reach.Mid, false, .25f);
                c.Kit.Lamp(p + up * 2.75f, t, new(.6f, .5f, .6f), new(1, .22f, .04f), 5); c.Kit.Glow(p + up * 2.75f, 6, new(1, .25f, .06f), 1.3f, 1.6f, sg > 0 ? .5f : 0, .012f, Reach.Far);
            }
            if (leaving && gap)
            {
                var w = r.At(j * r.SampleStep - 130); if (w.Kind == SurfaceKind.Road) foreach (float sg in new[] { -1f, 1f }) Board(c, w, sg * (w.Half + 2.3f), 2.6f, new(6, 3), 21, .7f);
            }
        }
    }
    /// <summary>Sign on two legs behind the barrier, square to the road.</summary>
    public static void Board(WorldContext c, in TrackFrame f, float lat, float foot, Vector2 size, int cell, float light, bool flip = false, float yaw = 0)
    {
        if (MathF.Abs(lat) < f.Half + size.X / 2 + .7f) lat = MathF.Sign(lat) * (f.Half + size.X / 2 + .7f);
        foreach (float x in new[] { -.5f, .5f }) if (Corridor.Inside(c.Course, SpeedClass.Unlicensed, -1, f.Pos + f.Right * (lat + x * size.X), -.3f, out _)) return;
        var p = On(f, lat); if (Corridor.Inside(c.Course, SpeedClass.Unlicensed, -1, p.N(), -.3f, out _)) return;
        var b = Upright(f) * new Basis(Vector3.Up, yaw); var m = p + Vector3.Up * (foot + size.Y / 2); c.Kit.SignBoard(m, b, size, cell, light, flip);
        c.Kit.Block(m - b.Z * .14f, b, new(size.X + .2f, size.Y + .2f, .16f), Steel, .6f);
        foreach (float x in new[] { -.32f, .32f }) c.Kit.Beam(p + b.X * (x * size.X) - Vector3.Up * 3 - b.Z * .3f, m + b.X * (x * size.X) + Vector3.Up * size.Y * .4f - b.Z * .3f, .18f, Steel);
    }

    // ------------------------------------------------------------------ branch mouths
    static void Mouth(WorldContext c, Route r)
    {
        var main = c.Course.Main; bool locked = Locked(c, r); int n = r.Samples.Length, split = -1;
        // First place where the branch has fully left the main deck.
        for (int i = 0; i < n / 2; i++)
        {
            var s = r.Samples[i]; if (!Corridor.Lateral(main, s.Pos, out float lat, out float h, out float half, out _) || MathF.Abs(lat) > half + s.Half + 2.6f || MathF.Abs(h) > 5) { split = i; break; }
        }
        if (split < 0) return; var e = r.Samples[split]; var m = main.At(r.MainStart + split * r.SampleStep); float sg = MathF.Sign(System.Numerics.Vector3.Dot(e.Pos - m.Pos, m.Right));
        var amber = new Color(1f, .62f, .16f);
        // Nose between the two roads: striped drum wall with a lit arrow each way.
        var nose = (e.Pos - e.Right * (sg * (e.Half + 1.3f))); var nb = Tilted(e); var np = nose.G();
        for (int k = 0; k < 3; k++) c.Kit.Block(np + nb.Z * (k * 1.3f) + nb.Y * .8f, nb, new(1.9f - k * .35f, 1.6f, 1.2f), k % 2 == 0 ? Yellow : Dark, .2f, Reach.Mid, true, .3f);
        c.Kit.SignBoard(np + nb.Y * 3.1f + nb.Z * .4f, nb, new(3.6f, 1.8f), 17, .9f, sg < 0); c.Kit.Beam(np, np + nb.Y * 3.8f, .3f, Steel); c.Kit.Glow(np + nb.Y * 4.4f + nb.Z * .5f, 6, amber, 1.1f, 1.1f, 0, .012f, Reach.Far);
        c.Kit.Lamp(np + nb.Y * 4.3f + nb.Z * .5f, nb, new(.7f, .35f, .35f), amber, 5);
        // Portal over the mouth.
        // It stands at the first place where both posts clear the main road.
        var shut = new Color(1, .10f, .03f); var g = r.Samples[Math.Min(n - 1, split + 2)]; float hw = g.Half + 1.9f, ht = 9.5f; bool clear = false;
        for (int i = split + 1; i < Math.Min(n - 1, split + 22) && !clear; i++)
        {
            var t = r.Samples[i]; float w2 = t.Half + 1.9f; if (t.Kind != SurfaceKind.Road) continue; clear = true;
            foreach (float x in new[] { -w2, w2 }) clear &= !Corridor.Inside(c.Course, SpeedClass.Unlicensed, r.Id, t.Pos + t.Right * x, -.8f, out _);
            if (clear) { g = t; hw = w2; }
        }
        var gb = Tilted(g);
        if (clear)
        {
            Vector3 l = On(g, -hw), q = On(g, hw), up = gb.Y * ht;
            foreach (var p in new[] { l, q }) { c.Kit.Beam(p - gb.Y * 3, p + up, .8f, locked ? Dark : Yellow, .35f, Reach.Mid, true); c.Kit.Lamp(p + gb.Z * .45f + up * .5f, gb, new(.22f, ht * .8f, .1f), locked ? shut : amber, 3.2f); }
            c.Kit.Beam(l + up, q + up, 1.0f, Steel, .5f, Reach.Mid, true); c.Kit.SignBoard((l + q) / 2 + up + gb.Z * .7f, gb, new(MathF.Min(8.4f, hw * 1.5f), 3.4f), locked ? 19 : r.MinClass >= SpeedClass.Unsafe ? 20 : 17, .9f, !locked && r.MinClass < SpeedClass.Unsafe && sg < 0);
        }
        if (locked)
        {
            // Rolled steel shutter, ribbed, shut to the deck. It stands where the branch meets the main barrier.
            float h = 5.6f; for (int k = 0; k < 11; k++) c.Kit.Block(On(g, 0, .3f + k * h / 11), gb, new(g.Half * 2 + 2.6f, h / 11 * .84f, .5f + .14f * (k % 2)), k % 4 < 2 ? Red : Bone, .5f, Reach.Mid, false, .12f);
        }
        else
        {
            // Lit arrows on the deck of the main road, leading in.
            for (int k = 1; k <= 7; k++) { var a = main.At(r.MainStart + split * r.SampleStep - k * 11 + 6); if (a.Kind == SurfaceKind.Road) Chevron(c, a, sg * (a.Half - 2.8f), sg, amber, k); }
        }
        var w = main.At(r.MainStart - 90); if (w.Kind == SurfaceKind.Road && !locked) Board(c, w, sg * (w.Half + 2.4f), 2.6f, new(6, 3), r.MinClass >= SpeedClass.Unsafe ? 20 : 17, .8f, r.MinClass < SpeedClass.Unsafe && sg < 0);
    }
    static void Chevron(WorldContext c, in TrackFrame f, float lat, float sg, Color col, int k)
    {
        var b = Tilted(f);
        foreach (float d in new[] { -1f, 1f })
        {
            var turn = b * new Basis(Vector3.Up, -sg * d * .82f); var p = On(f, lat, .05f) + f.Fwd.G() * (d * .95f);
            c.Kit.Lamp(p, turn, new(2.9f, .05f, .55f), col, 1.5f);
        }
    }

    readonly record struct Vx(Vector3 P, Vector3 N, Vector3 F, Vector2 Uv, Vector2 Uv2, Color C);
    sealed class Buf
    {
        readonly List<Vector3> _p = [], _n = []; readonly List<float> _t = []; readonly List<Vector2> _u = [], _u2 = []; readonly List<Color> _c = [];
        public int Count => _p.Count;
        void V(in Vx v) { _p.Add(v.P); _n.Add(v.N); _t.AddRange([v.F.X, v.F.Y, v.F.Z, 1]); _u.Add(v.Uv); _u2.Add(v.Uv2); _c.Add(v.C); }
        /// <summary>Corners in clockwise order seen from the front.</summary>
        public void Quad(in Vx a, in Vx b, in Vx c, in Vx d) { V(a); V(b); V(c); V(a); V(c); V(d); }
        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col) { n = n.Normalized(); var f = (b - a).Normalized(); Vx X(Vector3 p) => new(p, n, f, default, default, col); Quad(X(a), X(b), X(c), X(d)); }
        public void Commit(ArrayMesh m)
        {
            var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = _p.ToArray(); a[(int)Mesh.ArrayType.Normal] = _n.ToArray(); a[(int)Mesh.ArrayType.Tangent] = _t.ToArray();
            a[(int)Mesh.ArrayType.TexUV] = _u.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = _u2.ToArray(); a[(int)Mesh.ArrayType.Color] = _c.ToArray(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }
    }
}
