using Sootline.Core;
using V3 = System.Numerics.Vector3;
using V2 = System.Numerics.Vector2;
namespace Sootline.Game;

/// <summary>
/// Knows where craft can be. Every solid piece of scenery asks here first, so nothing ever stands in a road, whatever the course.
/// Also places footprints so blocks do not overlap each other.
/// </summary>
public sealed class Corridor
{
    /// <summary>Clear air kept over the road, and more of it near jumps.</summary>
    public const float Headroom = 11.5f, JumpHeadroom = 26f;
    public readonly record struct Pt(V3 P, float Half, Place Zone, SurfaceKind Kind, int Route, int Index, bool Jump);
    const float Cell = 48;
    readonly Dictionary<(int, int), List<Pt>> _grid = []; readonly Dictionary<(int, int), List<Foot>> _feet = [];
    readonly record struct Foot(V2 C, V2 U, float Hx, float Hz);
    public readonly List<Pt> Points = []; readonly List<Pt> _coarse = [];
    public V2 Min = new(1e9f), Max = new(-1e9f);

    public Corridor(Course c)
    {
        foreach (var r in c.Routes)
        {
            int n = r.Samples.Length;
            for (int i = 0; i < n; i++)
            {
                var s = r.Samples[i]; bool jump = false;
                for (int k = -30; k <= 45 && !jump; k += 3) { int j = r.Closed ? ((i - k) % n + n) % n : Math.Clamp(i - k, 0, n - 1); jump = r.Samples[j].Kind == SurfaceKind.Gap; }
                var p = new Pt(s.Pos, s.Half, WorldBuilder.ZoneOf(s.Zone), s.Kind, r.Id, i, jump);
                Points.Add(p); if (i % 5 == 0) _coarse.Add(p);
                Get(_grid, Key(s.Pos.X, s.Pos.Z)).Add(p);
                Min = V2.Min(Min, new(s.Pos.X, s.Pos.Z)); Max = V2.Max(Max, new(s.Pos.X, s.Pos.Z));
            }
        }
    }
    static (int, int) Key(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell));
    static List<T> Get<T>(Dictionary<(int, int), List<T>> d, (int, int) k) { if (!d.TryGetValue(k, out var l)) d[k] = l = []; return l; }

    /// <summary>True when an upright box between y0 and y1 stays out of every road. Yaw turns local X toward (cos, sin) in XZ.</summary>
    public bool Clear(V2 c, V2 u, float hx, float hz, float y0, float y1, float margin = 2.5f)
    {
        float reach = MathF.Sqrt(hx * hx + hz * hz) + 26 + margin; var w = new V2(-u.Y, u.X);
        var (ax, az) = Key(c.X - reach, c.Y - reach); var (bx, bz) = Key(c.X + reach, c.Y + reach);
        for (int x = ax; x <= bx; x++)
            for (int z = az; z <= bz; z++)
            {
                if (!_grid.TryGetValue((x, z), out var l)) continue;
                foreach (var p in l)
                {
                    if (y1 < p.P.Y - 5f || y0 > p.P.Y + (p.Jump ? JumpHeadroom : Headroom)) continue;
                    var d = new V2(p.P.X, p.P.Z) - c; float dx = MathF.Max(0, MathF.Abs(V2.Dot(d, u)) - hx), dz = MathF.Max(0, MathF.Abs(V2.Dot(d, w)) - hz), lim = p.Half + margin;
                    if (dx * dx + dz * dz < lim * lim) return false;
                }
            }
        return true;
    }
    public bool Clear(V3 at, float r, float y0, float y1, float margin = 2.5f) => Clear(new(at.X, at.Z), V2.UnitX, r, r, y0, y1, margin);

    /// <summary>Reserves a footprint, or says no if something already stands there.</summary>
    public bool Claim(V2 c, V2 u, float hx, float hz)
    {
        float reach = MathF.Sqrt(hx * hx + hz * hz); var f = new Foot(c, u, hx, hz); var (ax, az) = Key(c.X - reach, c.Y - reach); var (bx, bz) = Key(c.X + reach, c.Y + reach);
        for (int x = ax; x <= bx; x++) for (int z = az; z <= bz; z++) if (_feet.TryGetValue((x, z), out var l)) foreach (var o in l) if (Hit(f, o)) return false;
        for (int x = ax; x <= bx; x++) for (int z = az; z <= bz; z++) Get(_feet, (x, z)).Add(f);
        return true;
    }
    static bool Hit(in Foot a, in Foot b)
    {
        var d = b.C - a.C;
        foreach (var ax in (ReadOnlySpan<V2>)[a.U, new(-a.U.Y, a.U.X), b.U, new(-b.U.Y, b.U.X)])
            if (MathF.Abs(V2.Dot(d, ax)) > Ext(a, ax) + Ext(b, ax)) return false;
        return true;
        static float Ext(in Foot f, V2 ax) => f.Hx * MathF.Abs(V2.Dot(f.U, ax)) + f.Hz * MathF.Abs(V2.Dot(new(-f.U.Y, f.U.X), ax));
    }

    /// <summary>Nearest road point, by a coarse search. Good to about 10 m.</summary>
    public Pt Nearest(float x, float z, out float dist)
    {
        Pt best = _coarse[0]; float bd = 1e18f;
        foreach (var p in _coarse) { float dx = p.P.X - x, dz = p.P.Z - z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = p; } }
        dist = MathF.Sqrt(bd); return best;
    }
    /// <summary>True if p lies on the driving surface of a route other than the given one. Locked routes do not count.</summary>
    public static bool Inside(Course c, SpeedClass cls, int route, V3 p, float shrink, out int other)
    {
        foreach (var r in c.Routes)
        {
            if (r.Id == route || (r.MinClass > cls && !r.IsMain)) continue;
            if (Lateral(r, p, out float lat, out float h, out float half, out _) && MathF.Abs(lat) < half - shrink && MathF.Abs(h) < 3.5f) { other = r.Id; return true; }
        }
        other = -1; return false;
    }
    /// <summary>Position of p in the frame of the nearest sample of r. False when p is beyond an open end or far away.</summary>
    public static bool Lateral(Route r, V3 p, out float lat, out float h, out float half, out int idx)
    {
        idx = -1; float bd = 40 * 40; lat = h = half = 0;
        for (int i = 0; i < r.Samples.Length; i++)
        {
            // Skip ahead while far away: samples are 4 m apart.
            float d = V3.DistanceSquared(r.Samples[i].Pos, p); if (d > 6400) { i += (int)((MathF.Sqrt(d) - 60) / 4.6f); continue; }
            if (d < bd) { bd = d; idx = i; }
        }
        if (idx < 0) return false;
        ref readonly var s = ref r.Samples[idx]; if (s.Kind == SurfaceKind.Gap) return false;
        var q = p - s.Pos; float a = V3.Dot(q, s.Fwd); if (MathF.Abs(a) > 4.5f) return false;
        lat = V3.Dot(q, s.Right); h = V3.Dot(q, s.Up); half = s.Half; return true;
    }
}
