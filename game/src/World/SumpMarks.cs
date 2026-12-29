using Godot;
using Sootline.Core;
using K = Sootline.Game.SumpKit;
namespace Sootline.Game;

/// <summary>Larger set pieces of The Sump: long wrecks on the course, ship decks to jump from, burners, wreck piles and lighthouses.</summary>
public static class SumpMarks
{
    static Color Dim(Color c, float f) => new(c.R * f, c.G * f, c.B * f, 0);

    /// <summary>One broken hull drawn through a row of solid sections. p are the section centres; the drawn side never leaves their circles by more than a hand.</summary>
    public static ArrayMesh HullRow(Vector3[] p, float r, float h, int seed)
    {
        var k = new K(); int last = p.Length - 1; var len = 0f; for (int i = 0; i < last; i++) len += p[i].DistanceTo(p[i + 1]);
        (Vector3 at, Vector3 side) On(float d)
        {
            if (last == 0) return (p[0] + Vector3.Forward * d, Vector3.Right); int i = 0; float q = d; while (i < last - 1 && q > p[i].DistanceTo(p[i + 1])) { q -= p[i].DistanceTo(p[i + 1]); i++; }
            var f = (p[i + 1] - p[i]).Normalized(); return (p[i] + f * q, f.Cross(Vector3.Up));
        }
        int n = Math.Max(8, (int)((len + 2 * r) / 3.5f)); float brk = .30f + .4f * (seed * .37f % 1);
        // Half beam, rail height and list for each station. The back is broken open in one place.
        (Vector3 c, Vector3 s, float w, float top)[] st = [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            float t = i / (float)n, d = -r + t * (len + 2 * r), cap = d < 0 ? -d : d > len ? d - len : 0; var (at, side) = On(d); float w = Mathf.Sqrt(Mathf.Max(.02f, 1 - cap * cap / (r * r))) * r * 1.01f;
            float gap = Mathf.Exp(-Mathf.Pow((t - brk) * (len + 2 * r) / 6f, 2)), jag = (i * 7 + seed) % 3 * .5f; return (at, side, w, h * (.80f + .18f * Mathf.Pow(Mathf.Abs(t - .45f) * 2, 2)) * (1 - .45f * gap) + jag * gap * 2);
        })];
        Vector3 P(int i, float s, float y, float f = 1) => st[i].c + st[i].s * (s * st[i].w * f) + Vector3.Up * y;
        for (int i = 0; i < n; i++) for (int s = -1; s <= 1; s += 2)
            {
                void Side(float y0a, float y0b, float y1, float f, Color c) { Vector3 a = P(i, s, y0a, f), b = P(i + 1, s, y0b, f), e = P(i + 1, s, y1, f), g = P(i, s, y1, f); if (s > 0) k.QuadR(a, b, e, g, c); else k.QuadR(b, a, g, e, c); }
                Side(4.2f, 4.2f, -8, 1, K.HullRed); Side(6f, 6f, 4.2f, 1.004f, i % 2 == 0 ? K.Yellow : K.Black); Side(MathF.Max(6, st[i].top), MathF.Max(6, st[i + 1].top), 6, 1, (i + seed) % 6 == 0 ? K.Rust : (i + seed) % 4 == 0 ? Dim(K.HullRed, .8f) : K.Iron);
                { Vector3 a = P(i, s, st[i].top, .93f), b = P(i + 1, s, st[i + 1].top, .93f), e = P(i + 1, s, -2, .93f), g = P(i, s, -2, .93f); if (s > 0) k.QuadR(b, a, g, e, K.Rust); else k.QuadR(a, b, e, g, K.Rust); }
                k.Beam(P(i, s, st[i].top + .1f), P(i + 1, s, st[i + 1].top + .1f), .6f, K.Rust, .7f); if (i % 2 == 0) k.Beam(P(i, s, -2, 1.01f), P(i, s, st[i].top + (Mathf.Abs(st[i].top - h * .9f) > 3 ? 2.6f : 0), 1.01f), .4f, K.Rust);
            }
        for (int i = 0; i < n; i++) if (st[i].top > h * .72f && st[i + 1].top > h * .72f) k.QuadR(P(i, -1, st[i].top - 1.2f), P(i + 1, -1, st[i + 1].top - 1.2f), P(i + 1, 1, st[i + 1].top - 1.2f), P(i, 1, st[i].top - 1.2f), Dim(K.HullRed, .7f)); else k.Beam(P(i, -1, st[i].top * .7f), P(i, 1, st[i].top * .7f), .5f, K.Rust);
        foreach (int i in new[] { 0, n }) { Vector3 a = P(i, -1, st[i].top), b = P(i, 1, st[i].top), e = b with { Y = -8 }, g = a with { Y = -8 }; k.Quad(a, b, e, g, K.Rust); k.QuadR(a, b, e, g, K.Rust); }
        // Wheelhouse on the far end, masts and red marks along the back so the length reads from any side.
        var (q, qs) = On(len * .94f); var b0 = new Transform3D(new Basis(qs, Vector3.Up, qs.Cross(Vector3.Up)), q + Vector3.Up * h * .9f); k.At = b0; k.Box(new(0, 3, 0), new(r * 1.35f, 6, r * .8f), K.Bone); k.Box(new(0, 7, 0), new(r * 1.7f, 2.2f, r * .6f), K.Bone); k.Tube(new(0, 5, r * .5f), new(0, 13, r * .6f), 1.6f, 1.4f, 10, K.HullRed);
        foreach (float z in new[] { -1f, 1f }) k.Lights(new(0, 7.1f, z * (r * .3f + .06f)), z < 0 ? Vector3.Left : Vector3.Right, Vector3.Up, 6, 1, r * .25f, 1, new(r * .17f, 1.1f), K.Lamp, seed, .5f);
        k.At = Transform3D.Identity;
        for (int i = 0; i <= last; i++) if (i % 2 == 0 || i == last) { var a = p[i] + Vector3.Up * h * .6f; k.Beam(a, a + Vector3.Up * (h * .75f), .45f, K.Iron); k.Box(a + Vector3.Up * (h * .75f + .6f), new(1.3f, 1.3f, 1.3f), K.RedLamp); }
        return k.Build();
    }

    /// <summary>The ship under a stretch of dry deck: plated sides down into the sea, a solid ramp where it starts, an open end where craft leave it.</summary>
    public static ArrayMesh DeckHull(Route r, int i0, int i1, float baseY)
    {
        var k = new K(); int step = Math.Max(1, (int)(5 / r.SampleStep)); var at = new List<int>(); for (int i = i0; i < i1; i += step) at.Add(i); at.Add(i1);
        Vector3 P(int i, float s, float y) { var f = r.Samples[i]; var p = (f.Pos + f.Right * (s * (f.Half + 2.1f))).G(); p.Y = float.IsNaN(y) ? p.Y - .5f : y; return p; }
        for (int n = 0; n + 1 < at.Count; n++) for (int s = -1; s <= 1; s += 2)
            {
                int i = at[n], j = at[n + 1]; Vector3 a = P(i, s, float.NaN), b = P(j, s, float.NaN); float wl = baseY + 2.2f; Vector3 a1 = a with { Y = MathF.Min(a.Y, wl) }, b1 = b with { Y = MathF.Min(b.Y, wl) }, a2 = a with { Y = baseY - 9 }, b2 = b with { Y = baseY - 9 };
                if (s > 0) { k.QuadR(a, b, b1, a1, n % 5 == 3 ? K.Rust : K.Iron); k.QuadR(a1, b1, b2, a2, K.HullRed); } else { k.QuadR(b, a, a1, b1, n % 5 == 1 ? K.Rust : K.Iron); k.QuadR(b1, a1, a2, b2, K.HullRed); }
                k.Beam(a, a2, .45f, K.Rust); k.Beam(a, b, .7f, K.Rust, 1.1f); if (n % 3 == 0) k.Beam(a1 + Vector3.Up * .2f, b1 + Vector3.Up * .2f, .3f, K.Bone);
                if (n % 4 == 2 && a.Y > baseY + 5) { var o = (P(i, s, float.NaN) - r.Samples[i].Pos.G()) * new Vector3(.012f, 0, .012f); k.Box(a with { Y = a.Y - 2.2f } + o, new(1.1f, 1.1f, 1.1f), K.Lamp); }
            }
        foreach (int i in new[] { i0, i1 }) { Vector3 a = P(i, -1, float.NaN), b = P(i, 1, float.NaN); k.QuadR(a, b, b with { Y = baseY - 9 }, a with { Y = baseY - 9 }, K.Rust); k.QuadR(b, a, a with { Y = baseY - 9 }, b with { Y = baseY - 9 }, K.Rust); }
        return k.Build();
    }

    /// <summary>A burner on its own jacket: braced legs, a lattice boom and a flame. size is the footprint.</summary>
    public static ArrayMesh FlareBoom(float size, int seed, out Vector3[] flares)
    {
        var k = new K(); float h = size * .55f, w = size * .26f; Vector3 C(int i, float t) { float a = i * Mathf.Tau / 4 + .785f, q = Mathf.Lerp(1.35f, .8f, t) * w; return new(Mathf.Cos(a) * q, Mathf.Lerp(-12, h, t), Mathf.Sin(a) * q); }
        for (int i = 0; i < 4; i++) { k.Tube(C(i, 0), C(i, 1), 1.2f, 1f, 8, K.Rust); foreach (float t in new[] { .42f, .7f }) { k.Tube(C(i, t), C((i + 1) % 4, t + .27f), .45f, .45f, 6, K.Rust); k.Tube(C((i + 1) % 4, t), C(i, t + .27f), .45f, .45f, 6, K.Rust); k.Tube(C(i, t), C((i + 1) % 4, t), .4f, .4f, 6, K.Iron); } }
        k.Box(new(0, h, 0), new(w * 2, 1.4f, w * 2), K.Concrete); for (int s = -1; s <= 1; s += 2) { k.Rail(new(-w, h + .7f, s * w), new(w, h + .7f, s * w), 1.3f, K.Yellow); k.Rail(new(s * w, h + .7f, -w), new(s * w, h + .7f, w), 1.3f, K.Yellow); }
        k.Box(new(w * .4f, h + 3, w * .3f), new(w * .9f, 4.6f, w * .8f), K.Teal); k.Lights(new(w * .4f, h + 3.4f, w * .7f + .06f), Vector3.Right, Vector3.Up, 3, 1, 2, 1, new(1.2f, .9f), K.Lamp, seed, .8f); k.Tube(new(-w * .5f, h, w * .4f), new(-w * .5f, h + 7, w * .4f), 1.6f, 1.6f, 10, K.HullRed);
        var a0 = new Vector3(0, h, -w * .3f); var top = a0 + new Vector3((seed % 2 - .5f) * size * .3f, size * 1.05f, -size * .22f); k.Lattice(a0, top, size * .11f, size * .035f, 11, size * .008f, K.Rust); k.Tube(a0, top, .5f, .5f, 6, K.Iron); k.Tube(top, top + Vector3.Up * 3, .9f, 1.3f, 8, K.Black);
        k.Box(top - new Vector3(0, 3, 0), new(1.2f, 1.2f, 1.2f), K.RedLamp); k.Beam(a0 + new Vector3(0, 0, w), a0.Lerp(top, .6f), .18f, K.Black); flares = [top + Vector3.Up * 3]; return k.Build();
    }

    /// <summary>Stone lighthouse on a caisson. size is the footprint; the lamp room stands at the returned height.</summary>
    public static ArrayMesh Lighthouse(float size, int seed, out float lamp)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(seed % 3 - 1)), Vector3.Zero) }; float r = size * .20f, h = size * 1.9f; k.Tube(new(0, -12, 0), new(0, 3.5f, 0), size * .46f, size * .40f, 18, K.Concrete); k.Tube(new(0, 3.5f, 0), new(0, 5.5f, 0), size * .34f, size * .32f, 18, K.Concrete);
        for (int i = 0; i < 7; i++) { float a = i / 7f, b = (i + 1) / 7f; float R(float t) => r * (1 - .42f * Mathf.Pow(t, .7f)); k.Tube(new(0, 5 + a * h, 0), new(0, 5 + b * h, 0), R(a), R(b), 18, i % 2 == 0 ? K.Bone : K.HullRed); }
        float y = 5 + h, g = r * .95f; k.Tube(new(0, y - 1.5f, 0), new(0, y, 0), g * .62f, g, 18, K.Concrete); k.Tube(new(0, y, 0), new(0, y + size * .13f, 0), g * .5f, g * .5f, 12, new(1, .82f, .50f, 1)); k.Tube(new(0, y + size * .13f, 0), new(0, y + size * .24f, 0), g * .68f, .1f, 12, K.HullRed);
        for (int i = 0; i < 8; i++) { float a = i * Mathf.Tau / 8, b = a + Mathf.Tau / 8; Vector3 P(float q, float e, float f) => new(Mathf.Cos(q) * g * f, y + e, Mathf.Sin(q) * g * f); k.Beam(P(a, 0, .97f), P(a, 1.5f, .97f), .14f, K.Iron); k.Beam(P(a, 1.5f, .97f), P(b, 1.5f, .97f), .14f, K.Iron); k.Beam(P(a, 0, .53f), P(a, size * .13f, .53f), .25f, K.Iron); }
        for (int i = 0; i < 3; i++) k.Box(new(0, 5 + h * (.18f + .26f * i), r * (.93f - .1f * i)), new(1.1f, 2, .7f), i == seed % 3 ? K.Lamp : K.Black);
        k.Box(new(size * .22f, 7.5f, 0), new(size * .2f, 5, size * .24f), K.Rust); lamp = y + size * .065f; return k.Build();
    }
}
