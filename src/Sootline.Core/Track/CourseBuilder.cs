using System.Numerics;
namespace Sootline.Core;

/// <summary>Turns hand-placed control points into a Course. Units are metres, +Y up.</summary>
public sealed class CourseBuilder
{
    readonly record struct Node(Vector3 P, float Half, float Bank);
    readonly record struct Range(float A, float B, SurfaceKind Kind);
    readonly record struct ZoneRange(float A, float B, Place Zone);
    sealed record BranchDef(string Name, float EntryS, float EntryLat, float ExitS, float ExitLat, float Half, SpeedClass Min, Vector3[] Mid, Turn[]? Turns, List<Range> Kinds) { public (float t, float off, float y, float r)[]? Chord; }
    /// <summary>A vertex of the plan polygon, or (T >= 0) a height station part-way along the edge between two of them.</summary>
    readonly record struct Station(Turn P, float Half, float Bank, float T);

    readonly string _id, _name, _blurb; readonly Place _place; readonly bool _closed;
    readonly List<Node> _nodes = []; readonly List<Station> _stations = []; readonly List<Range> _kinds = []; readonly List<ZoneRange> _zones = [];
    readonly List<BranchDef> _branches = []; readonly List<Pad> _pads = []; readonly List<Vent> _vents = []; readonly List<BuoyGate> _gates = [];
    readonly List<Func<Route, Obstacle>> _obstacles = []; readonly List<Landmark> _marks = [];
    WaterSpec? _water; int _seed = 7; bool _storm; float _bankGain = 26f; int _laps = 3; float _runoff = 60;

    public CourseBuilder(string id, string name, Place place, string blurb, bool closed = true)
    { _id = id; _name = name; _place = place; _blurb = blurb; _closed = closed; if (!closed) _laps = 1; }

    /// <summary>Adds a centre-line control point. bank in degrees adds to automatic banking (positive tips toward the right).</summary>
    public CourseBuilder Node3(float x, float y, float z, float half = 13f, float bank = 0f) { _nodes.Add(new(new(x, y, z), half, bank)); return this; }
    /// <summary>
    /// Plan-polygon vertex rounded to radius r. Straights between corners are truly straight, bends are true arcs with eased ends,
    /// and y holds at the middle of the bend. Do not mix with Node3. The first station is distance 0, so begin with Via on a closed course.
    /// </summary>
    public CourseBuilder Corner(float x, float z, float r, float y, float half = 13f, float bank = 0f) { _stations.Add(new(new(x, z, y, r), half, bank, -1)); return this; }
    /// <summary>Height and width station at fraction t of the edge between the corners on either side. Use for crests, dips and the start line.</summary>
    public CourseBuilder Via(float t, float y, float half = 13f, float bank = 0f) { _stations.Add(new(new(0, 0, y), half, bank, t)); return this; }
    /// <summary>Marks fraction-free main distances [a,b) as another surface.</summary>
    public CourseBuilder Surface(float a, float b, SurfaceKind k) { _kinds.Add(new(a, b, k)); return this; }
    public CourseBuilder Zone(float a, float b, Place z) { _zones.Add(new(a, b, z)); return this; }
    /// <summary>Alternate route leaving the main route at entryS and rejoining at exitS. mid are world points. Diverge sideways before climbing.</summary>
    public CourseBuilder Branch(string name, float entryS, float entryLat, float exitS, float exitLat, float half, SpeedClass min, Vector3[] mid, params (float a, float b)[] gaps)
    { _branches.Add(new(name, entryS, entryLat, exitS, exitLat, half, min, mid, null, [.. gaps.Select(g => new Range(g.a, g.b, SurfaceKind.Gap))])); return this; }
    /// <summary>Alternate route through rounded corners. It leaves and rejoins parallel to the road, and lies in the road's own surface until the two ribbons part.</summary>
    public CourseBuilder Branch(string name, float entryS, float entryLat, float exitS, float exitLat, float half, SpeedClass min, params Turn[] turns)
    { _branches.Add(new(name, entryS, entryLat, exitS, exitLat, half, min, [], turns, [])); return this; }
    /// <summary>
    /// Alternate route that runs straight across from entryS to exitS, leaving and joining at the given sides (-1 left, 1 right).
    /// Stations sit at fraction t of the chord, off metres to its right, at world height y, with corner radius r where off bends it.
    /// </summary>
    public CourseBuilder Cut(string name, float entryS, float exitS, int sideIn, int sideOut, float half, SpeedClass min, params (float t, float off, float y, float r)[] stations)
    { _branches.Add(new(name, entryS, sideIn, exitS, sideOut, half, min, [], [], []) { Chord = stations }); return this; }
    /// <summary>Gives distances [a,b) of the branch added last another surface, such as a gap to jump or a steel deck over water.</summary>
    public CourseBuilder BranchSurface(float a, float b, SurfaceKind k) { _branches[^1].Kinds.Add(new(a, b, k)); return this; }
    public CourseBuilder Runoff(float metres) { _runoff = metres; return this; }
    public CourseBuilder Pad(PadKind k, float s, float lat, int route = 0) { _pads.Add(new(k, route, s, lat)); return this; }
    /// <summary>A row of pads across the road.</summary>
    public CourseBuilder PadRow(float s, float spacing, params PadKind[] kinds)
    { for (int i = 0; i < kinds.Length; i++) _pads.Add(new(kinds[i], 0, s, (i - (kinds.Length - 1) * .5f) * spacing)); return this; }
    /// <summary>A burning vent in the road.</summary>
    public CourseBuilder Vent(float s, float lat, float phase = 0) { _vents.Add(new(s, lat, phase)); return this; }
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
        var main = Sample(0, _name, _stations.Count > 0 ? FromStations(_stations, _closed) : FromNodes(_nodes, _closed), _closed, 0, 0, SpeedClass.Rated, s =>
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
            List<Node> pts = [], dense;
            void Along(float s, float lat) { var f = main.At(s); pts.Add(new(f.Pos + f.Right * lat, b.Half, 0)); }
            float lead = b.Turns == null ? 45 : 85;
            // A cut hugs the edge of the road it leaves and joins.
            // On open water there is no wall to open, so its mouth straddles the marked edge.
            float Edge(float s, float side) { var f = main.At(s); return side * (f.Half - (f.Kind == SurfaceKind.Water ? 0 : b.Half)); }
            float inLat = b.Chord == null ? b.EntryLat : Edge(b.EntryS, b.EntryLat), outLat = b.Chord == null ? b.ExitLat : Edge(b.ExitS, b.ExitLat);
            Along(b.EntryS, inLat); if (b.Turns != null) Along(b.EntryS + 25, inLat); Along(b.EntryS + lead, inLat);
            foreach (var m in b.Mid) pts.Add(new(m, b.Half, 0));
            int k = pts.Count;
            Along(b.ExitS - lead, outLat); if (b.Turns != null) Along(b.ExitS - 25, outLat); Along(b.ExitS, outLat);
            if (b.Turns == null) dense = FromNodes(pts, false);
            else
            {
                Station St(Node q, float r) => new(new(q.P.X, q.P.Z, q.P.Y, r), b.Half, 0, -1);
                var turns = b.Turns; Vector3 from = pts[2].P, d = pts[k].P - from, side = Vector3.Normalize(new(-d.Z, 0, d.X));
                if (b.Chord != null) turns = [.. b.Chord.Select(c => { var p = from + d * c.t + side * c.off; return new Turn(p.X, p.Z, c.y, c.r); })];
                dense = FromStations([St(pts[0], 0), St(pts[1], 0), St(pts[2], 260), .. turns.Select(t => new Station(t, b.Half, 0, -1)), St(pts[k], 260), St(pts[k + 1], 0), St(pts[k + 2], 0)], false);
            }
            var entry = main.At(b.EntryS);
            routes.Add(Sample(routes.Count, b.Name, dense, false, b.EntryS, b.ExitS, b.Min, s =>
            {
                foreach (var g in b.Kinds) if (s >= g.A && s < g.B) return g.Kind;
                return entry.Kind;
            }, _ => entry.Zone, main));
        }
        return new Course
        {
            Id = _id, Name = _name, Blurb = _blurb, Place = _place, Routes = [.. routes], Laps = _laps, Pads = [.. _pads], Vents = [.. _vents],
            Gates = [.. _gates.OrderBy(g => g.S)], Obstacles = [.. _obstacles.Select(o => o(main))], Landmarks = [.. _marks],
            Water = _water, SceneSeed = _seed, HasStorm = _storm, Runoff = _runoff
        };
    }

    /// <summary>Dense centripetal Catmull-Rom through the nodes.</summary>
    static List<Node> FromNodes(List<Node> nodes, bool closed)
    {
        int n = nodes.Count, segs = closed ? n : n - 1;
        Node N(int i) => closed ? nodes[((i % n) + n) % n] : nodes[Math.Clamp(i, 0, n - 1)];
        const int Sub = 48;
        var o = new List<Node>();
        for (int i = 0; i < segs; i++)
        {
            Node a = N(i - 1), b = N(i), c = N(i + 1), d = N(i + 2);
            if (!closed && i == 0) a = a with { P = b.P * 2 - c.P };
            if (!closed && i == segs - 1) d = d with { P = c.P * 2 - b.P };
            for (int k = 0; k < Sub; k++)
            {
                float t = k / (float)Sub, e = t * t * (3 - 2 * t);
                o.Add(new(Centripetal(a.P, b.P, c.P, d.P, t), MathX.Lerp(b.Half, c.Half, e), MathX.Lerp(b.Bank, c.Bank, e)));
            }
        }
        if (!closed) o.Add(nodes[^1]);
        return o;
    }

    /// <summary>Dense path along a polygon with rounded corners. Plan is eased with a triangular filter, which turns the arc ends into spirals.</summary>
    static List<Node> FromStations(List<Station> st, bool closed)
    {
        var corner = Enumerable.Range(0, st.Count).Where(i => st[i].T < 0).ToArray(); int n = corner.Length;
        Vector2 P(int k) { var p = st[corner[((k % n) + n) % n]].P; return new(p.X, p.Z); }
        var tan = new float[n]; var theta = new float[n];
        for (int k = 0; k < n; k++)
        {
            if (!closed && (k == 0 || k == n - 1)) continue;
            var a = Vector2.Normalize(P(k) - P(k - 1)); var b = Vector2.Normalize(P(k + 1) - P(k));
            theta[k] = MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b));
            tan[k] = st[corner[k]].P.R * MathF.Tan(MathF.Abs(theta[k]) * .5f);
        }
        // Corners that would overlap on a short edge shrink to fit; the course check then reports the radius.
        var fit = new float[n]; Array.Fill(fit, 1f);
        for (int k = 0; k < (closed ? n : n - 1); k++)
        {
            float len = Vector2.Distance(P(k), P(k + 1)), sum = tan[k] + tan[(k + 1) % n];
            if (sum > len * .99f) { float f = len * .99f / sum; fit[k] = MathF.Min(fit[k], f); fit[(k + 1) % n] = MathF.Min(fit[(k + 1) % n], f); }
        }
        // Raw path from the first corner, with the distance of every station.
        var raw = new List<Vector2>(); var at = new List<(float s, Station q)>(); float s0 = 0;
        for (int k = 0; k < n; k++)
        {
            var q = st[corner[k]]; float t = tan[k] * fit[k], r = q.P.R * fit[k]; var p = P(k);
            var a = k > 0 || closed ? Vector2.Normalize(p - P(k - 1)) : default;
            float arc = MathF.Abs(theta[k]) * r;
            if (arc > .5f)
            {
                var side = new Vector2(-a.Y, a.X) * MathF.Sign(theta[k]); var from = p - a * t; int m = Math.Max(2, (int)(arc / 2));
                for (int i = 0; i < m; i++) { float g = MathF.Abs(theta[k]) * i / m; raw.Add(from + a * (r * MathF.Sin(g)) + side * (r * (1 - MathF.Cos(g)))); }
            }
            at.Add((s0 + arc * .5f, q)); s0 += arc;
            if (k == n - 1 && !closed) { raw.Add(p); break; }
            var b = Vector2.Normalize(P(k + 1) - p); float edge = Vector2.Distance(P(k + 1), p), t2 = tan[(k + 1) % n] * fit[(k + 1) % n], run = MathF.Max(0, edge - t - t2);
            int c = Math.Max(1, (int)(run / 2));
            for (int i = 0; i < c; i++) raw.Add(p + b * (t + run * i / c));
            int next = closed && k == n - 1 ? st.Count + corner[0] : corner[k + 1];
            for (int j = corner[k] + 1; j < next; j++) { var v = st[j % st.Count]; at.Add((s0 + Math.Clamp(v.T * edge - t, 0, run), v)); }
            s0 += run;
        }
        float total = s0;
        if (closed)
        {
            // Distance zero is the first station listed.
            float zero = st[0].T < 0 ? at[0].s : at.First(x => x.q == st[0]).s;
            for (int i = 0; i < at.Count; i++) at[i] = (MathX.Wrap(at[i].s - zero, total), at[i].q);
            at.Sort((x, y) => x.s.CompareTo(y.s)); s0 = zero;
        }
        else s0 = 0;
        int count = Math.Max(8, (int)(total / 2)), size = closed ? count : count + 1; float step = total / count;
        var len2 = new float[raw.Count + 1]; int rn = raw.Count;
        for (int i = 0; i < rn; i++) len2[i + 1] = len2[i] + Vector2.Distance(raw[i], raw[(i + 1) % rn]);
        float rawLen = closed ? len2[rn] : len2[rn - 1];
        var xz = new Vector2[size]; var y = new float[size]; var res = new List<Node>(size);
        for (int i = 0; i < size; i++)
        {
            float s = (s0 + i * step) / total; s = (closed ? MathX.Wrap(s, 1) : Math.Min(s, 1)) * rawLen;
            int j = Math.Clamp(Array.BinarySearch(len2, 0, rn, s) is var h && h < 0 ? ~h - 1 : h, 0, rn - (closed ? 1 : 2));
            xz[i] = Vector2.Lerp(raw[j], raw[(j + 1) % rn], MathX.Clamp01((s - len2[j]) / MathF.Max(1e-4f, len2[j + 1] - len2[j])));
        }
        var (hy, hw, hb) = Profiles(at, closed ? total : -1);
        for (int i = 0; i < size; i++) y[i] = hy(i * step);
        for (int pass = 0; pass < 2; pass++) { xz = Ease(xz, 12, (a, b) => a + b, (a, k) => a * k, closed); y = Ease(y, 6, (a, b) => a + b, (a, k) => a * k, closed); }
        for (int i = 0; i < size; i++) res.Add(new(new(xz[i].X, y[i], xz[i].Y), hw(i * step), hb(i * step)));
        return res;

        static T[] Ease<T>(T[] v, int r, Func<T, T, T> add, Func<T, float, T> mul, bool loop)
        {
            int m = v.Length; var o = new T[m];
            // Open ends are mirrored through the end point so they neither shrink nor turn.
            T V(int i) => loop ? v[((i % m) + m) % m] : i < 0 ? add(mul(v[0], 2), mul(v[Math.Min(-i, m - 1)], -1)) : i >= m ? add(mul(v[m - 1], 2), mul(v[Math.Max(0, 2 * m - 2 - i)], -1)) : v[i];
            for (int i = 0; i < m; i++) { T t = V(i - r); for (int k = 1 - r; k <= r; k++) t = add(t, V(i + k)); o[i] = mul(t, 1f / (2 * r + 1)); }
            return o;
        }
    }

    /// <summary>Monotone cubic heights (never overshoot a station) and eased widths and banks.</summary>
    static (Func<float, float> y, Func<float, float> half, Func<float, float> bank) Profiles(List<(float s, Station q)> at, float loop)
    {
        int n = at.Count; bool closed = loop > 0;
        float S(int i) => closed ? at[((i % n) + n) % n].s + MathF.Floor(i / (float)n) * loop : at[i].s;
        Station Q(int i) => at[((i % n) + n) % n].q;
        float D(int i) => (Q(i + 1).P.Y - Q(i).P.Y) / MathF.Max(1, S(i + 1) - S(i));
        var m = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (!closed && (i == 0 || i == n - 1)) { m[i] = 0; continue; }
            float a = D(i - 1), b = D(i); if (a * b <= 0) continue;
            float ha = S(i) - S(i - 1), hb = S(i + 1) - S(i), wa = 2 * hb + ha, wb = hb + 2 * ha;
            m[i] = (wa + wb) / (wa / a + wb / b);
        }
        (int i, float t, float h) Find(float s)
        {
            int i = n - 1; while (i >= 0 && at[i].s > s) i--;
            if (!closed) i = Math.Clamp(i, 0, n - 2);
            float h = MathF.Max(1, S(i + 1) - S(i)); return (i, MathX.Clamp01((s - S(i)) / h), h);
        }
        float Mix(float s, Func<Station, float> g) { var (i, t, _) = Find(s); return MathX.Lerp(g(Q(i)), g(Q(i + 1)), t * t * (3 - 2 * t)); }
        return (s =>
        {
            var (i, t, h) = Find(s); float t2 = t * t, t3 = t2 * t;
            return Q(i).P.Y * (2 * t3 - 3 * t2 + 1) + m[((i % n) + n) % n] * h * (t3 - 2 * t2 + t) + Q(i + 1).P.Y * (3 * t2 - 2 * t3) + m[(((i + 1) % n) + n) % n] * h * (t3 - t2);
        }, s => Mix(s, q => q.Half), s => Mix(s, q => q.Bank));
    }

    Route Sample(int id, string name, List<Node> dense, bool closed, float ms, float me, SpeedClass min, Func<float, SurfaceKind> kind, Func<float, Place> zone, Route? main = null)
    {
        var dp = dense.Select(d => d.P).ToList(); var dh = dense.Select(d => d.Half).ToList(); var db = dense.Select(d => d.Bank).ToList();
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
        var kinds = new SurfaceKind[total]; var solid = new float[total];
        for (int i = 0; i < total; i++) { kinds[i] = kind(len * i / count); solid[i] = kinds[i] == SurfaceKind.Water ? 0 : 1; }
        Join? join = main == null ? null : FitJoins(main, pos, half, kinds, len, ms, me);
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
        // Banking flattens out before a road meets water, so nobody is tipped at the seam.
        solid = Smooth(Smooth(solid, 6), 6);
        var smp = new TrackFrame[total];
        for (int i = 0; i < total; i++)
        {
            float s = len * i / count;
            var k = kinds[i];
            // Roads roll into the turn: right side drops on a right-hander.
            float ang = k == SurfaceKind.Water ? 0 : (auto[i] + bank[i]) * MathX.Clamp01(solid[i] * 2 - 1) * MathF.PI / 180f;
            var up = Vector3.Normalize(MathX.Flatten(Vector3.UnitY, fwd[i]));
            up = MathX.Rotate(up, fwd[i], ang);
            if (join != null && join.Weight[i] > 0) up = Vector3.Normalize(MathX.Flatten(Vector3.Lerp(up, main!.At(join.MainS[i]).Up, join.Weight[i]), fwd[i]));
            smp[i] = new TrackFrame { Pos = pos[i], Fwd = fwd[i], Up = up, Right = Vector3.Cross(fwd[i], up), Half = half[i], Curvature = curv[i], Kind = k, Zone = zone(s) };
        }
        return new Route { Id = id, Name = name, Closed = closed, Samples = smp, Length = len, MainStart = ms, MainEnd = me, MinClass = min, JoinIn = join?.In ?? 0, JoinOut = join?.Out ?? len, MainIn = join?.MainIn ?? ms, MainOut = join?.MainOut ?? me };

        float[] Smooth(float[] v, int r)
        {
            var o = new float[v.Length];
            for (int i = 0; i < v.Length; i++) { float t = 0; for (int k = -r; k <= r; k++) t += v[W(i + k)]; o[i] = t / (2 * r + 1); }
            return o;
        }
    }

    sealed record Join(float[] Weight, float[] MainS, float In, float Out, float MainIn, float MainOut);
    /// <summary>Lays both ends of a branch into the main road's surface until the ribbons part, and records where they do.</summary>
    static Join FitJoins(Route main, Vector3[] pos, float[] half, SurfaceKind[] kinds, float len, float ms, float me)
    {
        const float Fade = 96;
        int n = pos.Length; var w = new float[n]; var ps = new float[n]; float step = len / (n - 1);
        int[] edge = [0, n - 1]; float[] mainAt = [ms, me];
        for (int end = 0; end < 2; end++)
        {
            int dir = end == 0 ? 1 : -1; float hint = end == 0 ? ms : me, since = -1;
            for (int k = 0; k < n * 6 / 10; k++)
            {
                int i = end == 0 ? k : n - 1 - k;
                hint = main.Project(pos[i], hint); var f = main.At(hint); var d = pos[i] - f.Pos;
                float lat = (d.X * f.Right.X + d.Z * f.Right.Z) / MathF.Max(.5f, f.Right.X * f.Right.X + f.Right.Z * f.Right.Z), reach = f.Half + half[i];
                if (since < 0 && MathF.Abs(lat) > reach) { since = 0; edge[end] = i; mainAt[end] = hint < ms - 1 ? hint + main.Length : hint; }
                float x = since < 0 ? 1 : 1 - MathX.SmoothStep(0, Fade, since); if (since >= 0) since += step;
                if (x <= 0) break;
                // Two short joins may meet in the middle; the nearer end wins.
                if (x < w[i]) break;
                w[i] = x; ps[i] = hint;
                // Height of the road surface here, or of its near edge once the branch has left it.
                if (kinds[i] != SurfaceKind.Water) pos[i].Y = MathX.Lerp(pos[i].Y, f.Pos.Y + f.Right.Y * Math.Clamp(lat, -reach, reach), x);
                hint += dir * step;
            }
        }
        // The seams where the fade starts and stops are eased, but only clear of the shared surface.
        for (int pass = 0; pass < 2; pass++)
        {
            var y = new float[n]; for (int i = 0; i < n; i++) y[i] = pos[i].Y;
            for (int i = edge[0] + 2; i < edge[1] - 1; i++) if (kinds[i] != SurfaceKind.Water) pos[i].Y = (y[i - 2] + y[i - 1] + y[i] + y[i + 1] + y[i + 2]) * .2f;
        }
        return new(w, ps, edge[0] * step, edge[1] * step, mainAt[0], mainAt[1]);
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
