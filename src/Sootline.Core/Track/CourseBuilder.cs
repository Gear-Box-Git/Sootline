using System.Numerics;
namespace Sootline.Core;

/// <summary>Turns hand-placed control points into a Course. Units are metres, +Y up.</summary>
public sealed class CourseBuilder
{
    readonly record struct Node(Vector3 P, float Half, float Bank);
    readonly record struct Range(float A, float B, SurfaceKind Kind);
    readonly record struct ZoneRange(float A, float B, Place Zone);
    sealed record BranchDef(string Name, float EntryS, float EntryLat, float ExitS, float ExitLat, float Half, SpeedClass Min, Vector3[] Mid, (float a, float b)[] Gaps);

    readonly string _id, _name, _blurb; readonly Place _place; readonly bool _closed;
    readonly List<Node> _nodes = []; readonly List<Range> _kinds = []; readonly List<ZoneRange> _zones = [];
    readonly List<BranchDef> _branches = []; readonly List<Pad> _pads = []; readonly List<BuoyGate> _gates = [];
    readonly List<Func<Route, Obstacle>> _obstacles = []; readonly List<Landmark> _marks = [];
    WaterSpec? _water; int _seed = 7; bool _storm; float _bankGain = 26f; int _laps = 3;

    public CourseBuilder(string id, string name, Place place, string blurb, bool closed = true)
    { _id = id; _name = name; _place = place; _blurb = blurb; _closed = closed; if (!closed) _laps = 1; }

    /// <summary>Adds a centre-line control point. bank in degrees adds to automatic banking (positive tips toward the right).</summary>
    public CourseBuilder Node3(float x, float y, float z, float half = 13f, float bank = 0f) { _nodes.Add(new(new(x, y, z), half, bank)); return this; }
    /// <summary>Marks fraction-free main distances [a,b) as another surface.</summary>
    public CourseBuilder Surface(float a, float b, SurfaceKind k) { _kinds.Add(new(a, b, k)); return this; }
    public CourseBuilder Zone(float a, float b, Place z) { _zones.Add(new(a, b, z)); return this; }
    /// <summary>Alternate route leaving the main route at entryS and rejoining at exitS. mid are world points. Diverge sideways before climbing.</summary>
    public CourseBuilder Branch(string name, float entryS, float entryLat, float exitS, float exitLat, float half, SpeedClass min, Vector3[] mid, params (float a, float b)[] gaps)
    { _branches.Add(new(name, entryS, entryLat, exitS, exitLat, half, min, mid, gaps)); return this; }
    public CourseBuilder Pad(PadKind k, float s, float lat, int route = 0) { _pads.Add(new(k, route, s, lat)); return this; }
    /// <summary>A row of pads across the road.</summary>
    public CourseBuilder PadRow(float s, float spacing, params PadKind[] kinds)
    { for (int i = 0; i < kinds.Length; i++) _pads.Add(new(kinds[i], 0, s, (i - (kinds.Length - 1) * .5f) * spacing)); return this; }
    public CourseBuilder Gate(float s, float lat, float halfGap) { _gates.Add(new(s, lat, halfGap)); return this; }
    public CourseBuilder Block(float s, float lat, float radius, float height, string look)
    { _obstacles.Add(m => { var f = m.At(s); return new(f.Pos + f.Right * lat, radius, height, look); }); return this; }
    public CourseBuilder Mark(string look, float s, float lat, float size, float yaw = 0, string name = "") { _marks.Add(new(look, s, lat, size, yaw, name)); return this; }
    public CourseBuilder WithWater(WaterSpec w) { _water = w; return this; }
    public CourseBuilder Storm() { _storm = true; return this; }
    public CourseBuilder Seed(int s) { _seed = s; return this; }
    public CourseBuilder BankGain(float g) { _bankGain = g; return this; }
    public CourseBuilder Laps(int n) { _laps = n; return this; }

    public Course Build()
    {
        var main = Sample(0, _name, _nodes, _closed, 0, 0, SpeedClass.Rated, s =>
        {
            var k = _place == Place.Sump ? SurfaceKind.Water : SurfaceKind.Road;
            foreach (var r in _kinds) if (s >= r.A && s < r.B) k = r.Kind;
            return k;
        }, s =>
        {
            foreach (var z in _zones) if (s >= z.A && s < z.B) return z.Zone;
            return _place;
        });
        var routes = new List<Route> { main };
        foreach (var b in _branches)
        {
            var pts = new List<Node>();
            void Along(float s, float lat) { var f = main.At(s); pts.Add(new(f.Pos + f.Right * lat, b.Half, 0)); }
            Along(b.EntryS, b.EntryLat); Along(b.EntryS + 45, b.EntryLat);
            foreach (var m in b.Mid) pts.Add(new(m, b.Half, 0));
            Along(b.ExitS - 45, b.ExitLat); Along(b.ExitS, b.ExitLat);
            routes.Add(Sample(routes.Count, b.Name, pts, false, b.EntryS, b.ExitS, b.Min, s =>
            {
                foreach (var g in b.Gaps) if (s >= g.a && s < g.b) return SurfaceKind.Gap;
                return main.At(b.EntryS).Kind == SurfaceKind.Water ? SurfaceKind.Water : SurfaceKind.Road;
            }, _ => main.At(b.EntryS).Zone));
        }
        return new Course
        {
            Id = _id, Name = _name, Blurb = _blurb, Place = _place, Routes = [.. routes], Laps = _laps, Pads = [.. _pads],
            Gates = [.. _gates.OrderBy(g => g.S)], Obstacles = [.. _obstacles.Select(o => o(main))], Landmarks = [.. _marks],
            Water = _water, SceneSeed = _seed, HasStorm = _storm
        };
    }

    Route Sample(int id, string name, List<Node> nodes, bool closed, float ms, float me, SpeedClass min, Func<float, SurfaceKind> kind, Func<float, Place> zone)
    {
        int n = nodes.Count, segs = closed ? n : n - 1;
        Node N(int i) => closed ? nodes[((i % n) + n) % n] : nodes[Math.Clamp(i, 0, n - 1)];
        // Dense centripetal Catmull-Rom, then resample by arc length.
        const int Sub = 48;
        var dp = new List<Vector3>(); var dh = new List<float>(); var db = new List<float>();
        for (int i = 0; i < segs; i++)
        {
            Node a = N(i - 1), b = N(i), c = N(i + 1), d = N(i + 2);
            if (!closed && i == 0) a = a with { P = b.P * 2 - c.P };
            if (!closed && i == segs - 1) d = d with { P = c.P * 2 - b.P };
            for (int k = 0; k < Sub; k++)
            {
                float t = k / (float)Sub, e = t * t * (3 - 2 * t);
                dp.Add(Centripetal(a.P, b.P, c.P, d.P, t)); dh.Add(MathX.Lerp(b.Half, c.Half, e)); db.Add(MathX.Lerp(b.Bank, c.Bank, e));
            }
        }
        if (!closed) { dp.Add(nodes[^1].P); dh.Add(nodes[^1].Half); db.Add(nodes[^1].Bank); }
        int dn = dp.Count, ds = closed ? dn : dn - 1;
        var acc = new float[ds + 1];
        for (int i = 0; i < ds; i++) acc[i + 1] = acc[i] + Vector3.Distance(dp[i], dp[(i + 1) % dn]);
        float len = acc[ds];
        int count = Math.Max(8, (int)MathF.Round(len / Route.Step));
        int total = closed ? count : count + 1;
        var pos = new Vector3[total]; var half = new float[total]; var bank = new float[total];
        for (int i = 0, j = 0; i < total; i++)
        {
            float s = len * i / count;
            while (j < ds - 1 && acc[j + 1] < s) j++;
            float t = MathX.Clamp01((s - acc[j]) / MathF.Max(1e-5f, acc[j + 1] - acc[j]));
            int k = (j + 1) % dn;
            pos[i] = Vector3.Lerp(dp[j], dp[k], t); half[i] = MathX.Lerp(dh[j], dh[k], t); bank[i] = MathX.Lerp(db[j], db[k], t);
        }
        int W(int i) => closed ? ((i % total) + total) % total : Math.Clamp(i, 0, total - 1);
        var fwd = new Vector3[total]; var curv = new float[total];
        for (int i = 0; i < total; i++) fwd[i] = Vector3.Normalize(pos[W(i + 1)] - pos[W(i - 1)]);
        float step = len / count;
        for (int i = 0; i < total; i++)
        {
            Vector3 a = fwd[W(i - 1)], b = fwd[W(i + 1)];
            var right = Vector3.Normalize(Vector3.Cross(fwd[i], Vector3.UnitY));
            float span = (W(i + 1) == i || W(i - 1) == i) ? step : 2 * step;
            curv[i] = Vector3.Dot(b - a, right) / span;
        }
        curv = Smooth(curv, 4); 
        var auto = new float[total];
        for (int i = 0; i < total; i++) auto[i] = Math.Clamp(curv[i] * 100f * _bankGain, -24f, 24f);
        auto = Smooth(Smooth(auto, 9), 9);
        var smp = new TrackFrame[total];
        for (int i = 0; i < total; i++)
        {
            float s = len * i / count;
            var k = kind(s);
            // Roads roll into the turn: right side drops on a right-hander.
            float ang = k == SurfaceKind.Water ? 0 : (auto[i] + bank[i]) * MathF.PI / 180f;
            var up = Vector3.Normalize(MathX.Flatten(Vector3.UnitY, fwd[i]));
            up = MathX.Rotate(up, fwd[i], ang);
            smp[i] = new TrackFrame { Pos = pos[i], Fwd = fwd[i], Up = up, Right = Vector3.Cross(fwd[i], up), Half = half[i], Curvature = curv[i], Kind = k, Zone = zone(s) };
        }
        return new Route { Id = id, Name = name, Closed = closed, Samples = smp, Length = len, MainStart = ms, MainEnd = me, MinClass = min };

        float[] Smooth(float[] v, int r)
        {
            var o = new float[v.Length];
            for (int i = 0; i < v.Length; i++) { float t = 0; for (int k = -r; k <= r; k++) t += v[W(i + k)]; o[i] = t / (2 * r + 1); }
            return o;
        }
    }

    static Vector3 Centripetal(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
    {
        static float K(Vector3 p, Vector3 q) => MathF.Max(.01f, MathF.Sqrt(Vector3.Distance(p, q)));
        float t0 = 0, t1 = t0 + K(a, b), t2 = t1 + K(b, c), t3 = t2 + K(c, d), t = MathX.Lerp(t1, t2, u);
        var a1 = a * ((t1 - t) / (t1 - t0)) + b * ((t - t0) / (t1 - t0));
        var a2 = b * ((t2 - t) / (t2 - t1)) + c * ((t - t1) / (t2 - t1));
        var a3 = c * ((t3 - t) / (t3 - t2)) + d * ((t - t2) / (t3 - t2));
        var b1 = a1 * ((t2 - t) / (t2 - t0)) + a2 * ((t - t0) / (t2 - t0));
        var b2 = a2 * ((t3 - t) / (t3 - t1)) + a3 * ((t - t1) / (t3 - t1));
        return b1 * ((t2 - t) / (t2 - t1)) + b2 * ((t - t1) / (t2 - t1));
    }
}
