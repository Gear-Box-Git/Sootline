using System.Numerics;
using System.Runtime.CompilerServices;
namespace Sootline.Core;

/// <summary>One point of a precomputed racing line. Same spacing as Route.Samples.</summary>
public struct LinePoint
{
    /// <summary>Ideal lateral position, its slope per metre, and the curvature of the driven path.</summary>
    public float Y, DY, K;
    /// <summary>Highest sensible speed here, braking distances included.</summary>
    public float V;
    /// <summary>Safe lateral corridor: walls, obstacles and gates already taken off.</summary>
    public float Lo, Hi;
    /// <summary>Heading of the centre line since the start. A lane d metres to the right saves d * (difference in Turn).</summary>
    public float Turn;
    /// <summary>Mean bend over the next 160 m. Low means turbo pays here.</summary>
    public float Bend;
    /// <summary>1-based corner number, or 0 on a straight.</summary>
    public short Corner;
}

/// <summary>A jump: no road between S0 and S1. MinV is the slowest take-off that lands.</summary>
public readonly record struct GapInfo(float S0, float S1, float MinV);

/// <summary>A solid thing on the course: where, and the clearance its middle asks for.</summary>
public readonly record struct Blockage(float S, float Lat, float Need);

/// <summary>Racing line and speed profile of one route in one speed class.</summary>
public sealed class RouteLine
{
    public required Route Route { get; init; }
    public required LinePoint[] Points { get; init; }
    public required GapInfo[] Gaps { get; init; }
    /// <summary>Solid things standing in the course, in order. Need is how far off its middle a craft must stay.</summary>
    public required Blockage[] Blocks { get; init; }
    /// <summary>Seconds to drive it at class speed.</summary>
    public float Time { get; internal set; }
    /// <summary>Fastest take-off any jump on it demands.</summary>
    public float MinSpeed { get; internal set; }
    float _inv;
    internal void Seal() => _inv = 1f / Route.SampleStep;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Index(float s, out float f)
    {
        int n = Points.Length;
        if (Route.Closed)
        {
            f = MathX.Wrap(s, Route.Length) * _inv; int i = (int)f; f -= i;
            return i >= n ? i - n : i;
        }
        f = Math.Clamp(s, 0, Route.Length) * _inv; int k = Math.Min((int)f, n - 2); f -= k; return k;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Next(int i) => i + 1 < Points.Length ? i + 1 : Route.Closed ? 0 : i;
    public ref readonly LinePoint Near(float s) => ref Points[Index(s, out _)];
    /// <summary>Interpolated ideal lateral, slope and curvature.</summary>
    public void Path(float s, out float y, out float dy, out float k)
    {
        int i = Index(s, out float f); ref var a = ref Points[i]; ref var b = ref Points[Next(i)];
        y = MathX.Lerp(a.Y, b.Y, f); dy = MathX.Lerp(a.DY, b.DY, f); k = MathX.Lerp(a.K, b.K, f);
    }
    /// <summary>How far the centre line turns (radians, right positive) over the next d metres.</summary>
    public float TurnAhead(float s, float d)
    {
        float a = Near(s).Turn, b = Near(s + d).Turn;
        if (Route.Closed && MathX.Wrap(s, Route.Length) + d >= Route.Length) b += Points[^1].Turn;
        return b - a;
    }
}

/// <summary>
/// Everything a rival has learned about a course by driving it before: lines, speeds, corners, jumps and what each
/// alternate route is worth. Built once per course and class, then shared and read-only.
/// </summary>
public sealed class LineBook
{
    public required RouteLine[] Lines { get; init; }
    public RouteLine Main => Lines[0];
    /// <summary>Seconds the main route takes between a branch's two ends, by route id.</summary>
    public required float[] MainTime { get; init; }

    static readonly ConditionalWeakTable<Course, LineBook?[]> Cache = [];
    public static LineBook For(Course course, SpeedClass cls)
    {
        var set = Cache.GetValue(course, _ => new LineBook?[4]);
        lock (set) return set[(int)cls] ??= Build(course, cls);
    }

    const float WallMargin = 1.6f;

    static LineBook Build(Course course, SpeedClass cls)
    {
        float top = Tuning.ClassSpeed[(int)cls];
        var lines = new RouteLine[course.Routes.Length];
        for (int i = 0; i < lines.Length; i++) lines[i] = Solve(course, course.Routes[i], top);
        var main = new float[lines.Length];
        for (int i = 1; i < lines.Length; i++)
        {
            var r = course.Routes[i]; float step = course.Main.SampleStep;
            for (float s = r.MainStart; s < r.MainEnd; s += step) main[i] += PointTime(lines[0], lines[0].Index(s, out _), top);
            main[i] -= ExitToll(course, r);
        }
        return new LineBook { Lines = lines, MainTime = main };
    }

    /// <summary>Seconds lost to a buoy gate so close after a branch rejoins that it cannot be reached from there.</summary>
    static float ExitToll(Course course, Route r)
    {
        var m = course.Main; var f = m.At(r.MainEnd); float lat = Vector3.Dot(r.Samples[^1].Pos - f.Pos, f.Right), toll = 0;
        for (int e = 0; e < course.Gates.Length;)
        {
            float at = course.Gates[e].S, d = m.Closed ? MathX.Wrap(at - r.MainEnd, m.Length) : at - r.MainEnd, miss = float.MaxValue;
            for (; e < course.Gates.Length && course.Gates[e].S - at < 1; e++) miss = MathF.Min(miss, MathF.Abs(lat - course.Gates[e].Lat) - course.Gates[e].HalfGap);
            // Slowed to the cap for a while, then the long climb back to speed.
            if (d is > 0 and < 200 && miss > .16f * d) toll += (1 - Tuning.MissedGateCap) * (Tuning.MissedGateSlow + .8f);
        }
        return toll;
    }

    static float PointTime(RouteLine l, int i, float top)
    {
        var p = l.Points[i]; float h = l.Route.SampleStep, k0 = l.Route.Samples[i].Curvature;
        float len = h * MathF.Sqrt((1 - k0 * p.Y) * (1 - k0 * p.Y) + p.DY * p.DY);
        return len / MathF.Min(top * (1 - top * top * top * p.K * p.K * 5e-4f), p.V);
    }

    static RouteLine Solve(Course course, Route r, float top)
    {
        int n = r.Samples.Length; float h = r.SampleStep;
        var lo = new float[n]; var hi = new float[n]; var w = new float[n];
        // Bending costs little speed, so the fast line is close to the shortest one that the craft can still follow.
        float baseW = MathF.Max(1500, 5e-4f * top * top * top * 3f);
        for (int i = 0; i < n; i++)
        {
            float lim = MathF.Max(.3f, r.Samples[i].Half - Tuning.CraftRadius - (r.Samples[i].Kind == SurfaceKind.Water ? 2f : WallMargin) - Math.Clamp(MathF.Abs(r.Samples[i].Curvature) - .003f, 0, .012f) * 130);
            lo[i] = -lim; hi[i] = lim; w[i] = baseW;
        }
        // Take off straight and stay straight in the air.
        var gaps = FindGaps(r, top);
        foreach (var g in gaps)
            for (float s = g.S0 - 60; s < g.S1 + 15; s += h) { int i = Idx(r, s); if (i >= 0) w[i] = baseW * 25; }
        var y = Relax(r, lo, hi, w);
        Obstruct(course, r, y, lo, hi);
        y = Relax(r, lo, hi, w);
        var k = PathCurvature(r, y);
        // Where a bend really limits speed, straighten it more and solve again.
        // The stretch around it counts too, or the solver empties all the bending into the gap between two bends.
        var firm = new bool[n]; int spread = (int)(90 / h);
        for (int pass = 0; pass < 4; pass++)
        {
            bool more = false;
            for (int i = 0; i < n; i++) if (!firm[i] && Limit(k[i], r.Samples[i]) < top * 1.08f) { firm[i] = more = true; for (int j = -spread; j <= spread; j++) if (r.Closed || i + j >= 0 && i + j < n) { int c = W(r, i + j); w[c] = MathF.Max(w[c], baseW * 6); } }
            if (!more) break;
            var soft = (float[])w.Clone(); Blur(r, soft, 8); y = Relax(r, lo, hi, soft); k = PathCurvature(r, y);
        }

        var p = new LinePoint[n]; float turn = 0;
        for (int i = 0; i < n; i++)
        {
            int a = W(r, i - 1), b = W(r, i + 1);
            p[i] = new LinePoint
            {
                Y = y[i], DY = (y[b] - y[a]) / (2 * h), K = k[i], Lo = lo[i], Hi = hi[i], Turn = turn,
                V = MathF.Min(Limit(k[i], r.Samples[i]), top * 1.5f)
            };
            turn += r.Samples[i].Curvature * h;
        }
        // Brake in time: two passes so a loop's end sees its start.
        for (int pass = 0; pass < 2; pass++)
            for (int i = n - 1; i >= 0; i--)
            {
                if (!r.Closed && i == n - 1) continue;
                float nv = p[W(r, i + 1)].V; p[i].V = MathF.Min(p[i].V, MathF.Sqrt(nv * nv + 2 * 36f * h));
            }
        int ahead = (int)(160 / h);
        for (int i = 0; i < n; i++)
        {
            float t = 0; for (int j = 0; j < ahead; j += 2) t += MathF.Abs(k[W(r, i + j)]);
            p[i].Bend = t / (ahead / 2);
        }
        // Number the corners.
        short id = 0; int quiet = 99;
        for (int i = 0; i < n; i++)
        {
            bool bend = MathF.Abs(r.Samples[i].Curvature) > .0022f;
            if (bend) { if (quiet > 6) id++; quiet = 0; } else quiet++;
            p[i].Corner = bend ? id : (short)0;
        }
        var line = new RouteLine { Route = r, Points = p, Gaps = gaps, Blocks = Blocked(course, r) };
        line.Seal();
        for (int i = 0; i < n; i++) line.Time += PointTime(line, i, top);
        foreach (var g in gaps) line.MinSpeed = MathF.Max(line.MinSpeed, g.MinV);
        return line;
    }

    /// <summary>Shares of full stick and full air brake that lines are planned with. The rest is kept for corrections.</summary>
    public const float Stick = .93f, Bite = .85f;
    /// <summary>Share of the planned corner speeds open to someone who uses only part of the air brake.</summary>
    public static float Trust(float airBrake) => (Stick * Tuning.YawLow + Bite * airBrake * Tuning.AirBrakeYaw) / (Stick * Tuning.YawLow + Bite * Tuning.AirBrakeYaw);
    /// <summary>Speed at which steering plus a touch of air brake still holds this bend.</summary>
    static float Limit(float k, in TrackFrame f)
    {
        // In a wide bend the air brake finds its own speed, so plan to the full craft. In a tight one a wrong guess means the wall: keep some back and lift, most of all on a narrow side road.
        bool narrow = f.Half < 10; float tight = narrow ? MathX.SmoothStep(1 / 170f, 1 / 122f, MathF.Abs(k)) : MathX.SmoothStep(1 / 140f, 1 / 100f, MathF.Abs(k)), v = Handling.CornerSpeed(k, MathX.Lerp(1, narrow ? .87f : Stick, tight), MathX.Lerp(1.2f, narrow ? .55f : Bite, tight));
        return f.Kind == SurfaceKind.Water ? v * .93f : v;
    }

    static int W(Route r, int i) { int n = r.Samples.Length; return r.Closed ? ((i % n) + n) % n : Math.Clamp(i, 0, n - 1); }
    static int Idx(Route r, float s) => r.Closed || (s >= 0 && s <= r.Length) ? W(r, (int)(s / r.SampleStep)) : -1;

    static float[] PathCurvature(Route r, float[] y)
    {
        int n = y.Length; float h = r.SampleStep; var k = new float[n];
        for (int i = 0; i < n; i++)
        {
            float c = r.Samples[i].Curvature;
            k[i] = c / (1 - c * y[i]) + (y[W(r, i + 1)] - 2 * y[i] + y[W(r, i - 1)]) / (h * h);
        }
        Blur(r, k, 2); Blur(r, k, 2);
        return k;
    }
    static void Blur(Route r, float[] v, int rad)
    {
        var o = new float[v.Length];
        for (int i = 0; i < v.Length; i++) { float t = 0; for (int j = -rad; j <= rad; j++) t += v[W(r, i + j)]; o[i] = t / (2 * rad + 1); }
        o.CopyTo(v, 0);
    }

    /// <summary>Narrows the corridor for gates and solid things, choosing the side the free line already prefers.</summary>
    static void Obstruct(Course course, Route r, float[] free, float[] lo, float[] hi)
    {
        int n = lo.Length; float h = r.SampleStep;
        if (course.Obstacles.Length > 0 || course.Gates.Length > 0) free = Thread(course, r, free, lo, hi);
        foreach (var o in course.Obstacles)
        {
            if (!OnRoute(r, o, out float s, out float lat)) continue;
            float need = o.Radius + Tuning.CraftRadius + 1.6f;
            int c = W(r, (int)(s / h));
            if (lat - need > hi[c] || lat + need < lo[c]) continue;
            float left = lat - need - lo[c], right = hi[c] - lat - need;
            bool goLeft = left > .5f && right > .5f ? free[c] < lat : left > right;
            int reach = (int)MathF.Ceiling((need + 5) / h);
            for (int j = -reach; j <= reach; j++)
            {
                if (!r.Closed && (c + j < 0 || c + j >= n)) continue;
                int i = W(r, c + j);
                if (goLeft) hi[i] = MathF.Max(lo[i] + .2f, MathF.Min(hi[i], lat - need)); else lo[i] = MathF.Min(hi[i] - .2f, MathF.Max(lo[i], lat + need));
            }
        }
        if (r.IsMain)
            for (int e = 0; e < course.Gates.Length;)
            {
                // Openings level with each other are alternatives: take the one the thread went through.
                var g = course.Gates[e]; int c = W(r, (int)(g.S / h)); float best = float.MaxValue;
                for (float at = g.S; e < course.Gates.Length && course.Gates[e].S - at < 1; e++)
                {
                    var o = course.Gates[e]; float far = MathF.Max(0, MathF.Abs(free[c] - o.Lat) - o.HalfGap + 2);
                    if (far < best) { best = far; g = o; }
                }
                float room = MathF.Max(.4f, g.HalfGap - 2.8f);
                for (int j = -2; j <= 5; j++) // held a little past the buoys, because the pilot looks ahead
                {
                    int i = W(r, c + j);
                    float a = MathF.Max(lo[i], g.Lat - room), b = MathF.Min(hi[i], g.Lat + room);
                    if (a < b) { lo[i] = a; hi[i] = b; } else lo[i] = (hi[i] = g.Lat + .2f) - .4f;
                }
            }
        // Funnel in and out so nobody has to jink.
        float slope = .16f * h;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < n; i++) { int a = W(r, i - 1); hi[i] = MathF.Min(hi[i], hi[a] + slope); lo[i] = MathF.Max(lo[i], lo[a] - slope); }
            for (int i = n - 1; i >= 0; i--) { int a = W(r, i + 1); hi[i] = MathF.Min(hi[i], hi[a] + slope); lo[i] = MathF.Max(lo[i], lo[a] - slope); }
        }
        for (int i = 0; i < n; i++) if (hi[i] - lo[i] < .2f) { float m = (hi[i] + lo[i]) * .5f; lo[i] = m - .1f; hi[i] = m + .1f; }
    }

    static Blockage[] Blocked(Course course, Route r)
    {
        var l = new List<Blockage>();
        foreach (var o in course.Obstacles) if (OnRoute(r, o, out float s, out float lat) && MathF.Abs(lat) < r.At(s).Half + o.Radius) l.Add(new(s, lat, o.Radius + Tuning.CraftRadius + 1));
        l.Sort((a, b) => a.S.CompareTo(b.S)); return [.. l];
    }

    static bool OnRoute(Route r, in Obstacle o, out float s, out float lat)
    {
        s = r.ProjectGlobal(o.Pos); var f = r.At(s); var d = o.Pos - f.Pos;
        lat = Vector3.Dot(d, f.Right); float up = Vector3.Dot(d, f.Up);
        return MathF.Abs(Vector3.Dot(d, f.Fwd)) < 12 && up < 8 && up + o.Height > -3;
    }

    /// <summary>
    /// Finds which side of every obstacle and which opening of every gate to take, all together, by dynamic programming
    /// over a fine grid. Only the topology matters; Relax then finds the real line.
    /// </summary>
    static float[] Thread(Course course, Route r, float[] free, float[] lo, float[] hi)
    {
        int n = lo.Length; float h = r.SampleStep, min = lo.Min(), cell = MathF.Min(1, .14f * h); // one cell a step: never steeper than the funnel below allows
        int m = (int)MathF.Ceiling((hi.Max() - min) / cell) + 1;
        var pen = new float[n * m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { float y = min + j * cell; pen[i * m + j] = y < lo[i] - .5f || y > hi[i] + .5f ? 500 : .0015f * (y - free[i]) * (y - free[i]); }
        foreach (var o in course.Obstacles)
        {
            if (!OnRoute(r, o, out float s, out float lat)) continue;
            float need = o.Radius + Tuning.CraftRadius + 2.2f; int c = (int)(s / h), reach = (int)MathF.Ceiling(need / h) + 1;
            for (int k = -reach; k <= reach; k++)
            {
                if (!r.Closed && (c + k < 0 || c + k >= n)) continue;
                for (int j = 0; j < m; j++) if (MathF.Abs(min + j * cell - lat) < need) pen[W(r, c + k) * m + j] += 200;
            }
        }
        if (r.IsMain)
            for (int e = 0; e < course.Gates.Length;)
            {
                float at = course.Gates[e].S; int i = W(r, (int)(at / h)), first = e;
                while (e < course.Gates.Length && course.Gates[e].S - at < 1) e++;
                for (int j = 0; j < m; j++)
                {
                    float best = 120, y = min + j * cell;
                    // A tight opening has to be worth the risk.
                    for (int g = first; g < e; g++) if (MathF.Abs(y - course.Gates[g].Lat) < course.Gates[g].HalfGap - 2) best = MathF.Min(best, course.Gates[g].HalfGap < 12 ? 9 : 0);
                    pen[i * m + j] += best;
                }
            }
        int laps = r.Closed ? 2 : 1, total = n * laps; var cost = new float[m]; var next = new float[m]; var from = new sbyte[total * m];
        for (int t = 0; t < total; t++)
        {
            int i = t % n; float k = r.Samples[i].Curvature;
            for (int j = 0; j < m; j++)
            {
                float best = float.MaxValue; sbyte arg = 0;
                for (int d = -1; d <= 1; d++)
                {
                    int q = j + d; if (q < 0 || q >= m) continue;
                    float v = cost[q] + (d == 0 ? 0 : .35f * cell * cell / h); if (v < best) { best = v; arg = (sbyte)d; }
                }
                next[j] = best + pen[i * m + j] - k * (min + j * cell) * h; from[t * m + j] = arg;
            }
            (cost, next) = (next, cost);
        }
        int at2 = 0; for (int j = 1; j < m; j++) if (cost[j] < cost[at2]) at2 = j;
        var y2 = new float[n];
        for (int t = total - 1; t >= 0; t--)
        {
            // On a loop the first lap only settles the start; keep the middle of the run.
            if (laps == 1 || (t >= n / 2 && t < n / 2 + n)) y2[t % n] = min + at2 * cell;
            at2 += from[t * m + at2];
        }
        return y2;
    }

    /// <summary>
    /// Finds the lateral offset that minimises length plus weighted bending inside the corridor.
    /// It is a box-constrained quadratic, solved by ADMM with one banded factorisation.
    /// </summary>
    static float[] Relax(Route r, float[] lo, float[] hi, float[] w)
    {
        int n = r.Samples.Length, pad = r.Closed ? Math.Min(n - 1, 320) : 0, m = n + 2 * pad;
        double h = r.SampleStep, h2 = h * h; const double rho = .012;
        var d0 = new double[m]; var d1 = new double[m]; var d2 = new double[m]; var q = new double[m];
        for (int i = 0; i < m; i++)
        {
            int c = W(r, i - pad); double kc = r.Samples[c].Curvature;
            q[i] -= kc * h; d0[i] += rho + 1e-6;
            if (i + 1 < m) { double a = 1 / h; d0[i] += a; d0[i + 1] += a; d1[i] -= a; }
            if (i > 0 && i + 1 < m)
            {
                // 2C h/2 (k + y'')^2
                double b = 2 * w[c] * h / (h2 * h2), g = 2 * w[c] * h * kc / h2;
                d0[i - 1] += b; d0[i] += 4 * b; d0[i + 1] += b; d1[i - 1] -= 2 * b; d1[i] -= 2 * b; d2[i - 1] += b;
                q[i - 1] += g; q[i] -= 2 * g; q[i + 1] += g;
            }
            if (!r.Closed && (i < 3 || i >= m - 3)) d0[i] += 1; // branches start and end on their own centre
        }
        // LDL^T of a pentadiagonal matrix
        var D = new double[m]; var L1 = new double[m]; var L2 = new double[m];
        for (int i = 0; i < m; i++)
        {
            double a = d0[i];
            if (i > 0) a -= L1[i - 1] * L1[i - 1] * D[i - 1];
            if (i > 1) a -= L2[i - 2] * L2[i - 2] * D[i - 2];
            D[i] = a;
            double e = d1[i]; if (i > 0) e -= L2[i - 1] * L1[i - 1] * D[i - 1];
            L1[i] = e / a; L2[i] = d2[i] / a;
        }
        var z = new double[m]; var u = new double[m]; var x = new double[m];
        for (int it = 0; it < 500; it++)
        {
            for (int i = 0; i < m; i++)
            {
                double b = rho * (z[i] - u[i]) - q[i];
                if (i > 0) b -= L1[i - 1] * x[i - 1];
                if (i > 1) b -= L2[i - 2] * x[i - 2];
                x[i] = b;
            }
            for (int i = 0; i < m; i++) x[i] /= D[i];
            for (int i = m - 1; i >= 0; i--) { if (i + 1 < m) x[i] -= L1[i] * x[i + 1]; if (i + 2 < m) x[i] -= L2[i] * x[i + 2]; }
            for (int i = 0; i < m; i++)
            {
                int c = W(r, i - pad); double v = 1.6 * x[i] - .6 * z[i] + u[i], t = Math.Clamp(v, lo[c], hi[c]);
                z[i] = t; u[i] = v - t;
            }
        }
        var y = new float[n];
        for (int i = 0; i < n; i++)
        {
            double v = x[i + pad];
            if (i < pad && pad >= 60 && i < 60) v = x[i + pad + n] + (v - x[i + pad + n]) * i / 60.0; // heal the seam
            y[i] = Math.Clamp((float)v, lo[i], hi[i]);
        }
        return y;
    }

    static GapInfo[] FindGaps(Route r, float top)
    {
        var list = new List<GapInfo>(); int n = r.Samples.Length; float h = r.SampleStep;
        for (int i = 0; i < n; i++)
        {
            if (r.Samples[i].Kind != SurfaceKind.Gap || (i > 0 && r.Samples[i - 1].Kind == SurfaceKind.Gap)) continue;
            int e = i; while (e < n && r.Samples[e].Kind == SurfaceKind.Gap) e++;
            float s0 = i * h, s1 = e * h, min = 999;
            for (float v = 30; v < 190; v += 2) if (Clears(r, s0, s1, v)) { min = v; break; }
            list.Add(new(s0, s1, min));
        }
        return [.. list];
    }
    /// <summary>Flies a craft off the lip and checks that it meets road, not the edge, on the far side.</summary>
    static bool Clears(Route r, float s0, float s1, float v)
    {
        var f = r.At(MathF.Max(0, s0 - 2)); var p = f.Pos + f.Up * Tuning.HoverHeight; var vel = f.Fwd * v; float s = s0 - 2;
        for (int t = 0; t < 600; t++)
        {
            vel.Y -= Tuning.Gravity * Tuning.Dt; p += vel * Tuning.Dt; s = r.Project(p, s);
            var g = r.At(s); float y = Vector3.Dot(p - g.Pos, g.Up);
            if (y < -11) return false;
            if (s >= s1 + 2) return y > -1.5f;
        }
        return false;
    }
}
