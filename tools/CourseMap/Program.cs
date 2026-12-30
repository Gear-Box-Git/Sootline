using System.Globalization;
using System.Numerics;
using System.Text;
using Sootline.Core;
// coursemap check  [ids]          geometry rules, branch times
// coursemap drive  [ids]          eight CruisePilots at every class
// coursemap svg    <dir> [ids]    map and profiles as one SVG per course
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string verb = args.FirstOrDefault() ?? "check"; int skip = verb == "svg" ? 2 : 1;
var ids = args.Length > skip ? args[skip..] : [.. CourseLibrary.Ids]; int bad = 0;
foreach (var id in ids)
{
    var c = CourseLibrary.Get(id);
    if (verb == "svg") { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], id + ".svg"), Map.Draw(c)); Console.WriteLine($"{id}.svg"); continue; }
    if (Environment.GetEnvironmentVariable("AT") is { } at)
    {
        foreach (var t in at.Split(',')) { float s = float.Parse(t); foreach (var r in c.Routes) if (r.IsMain || s < r.Length) { var f = r.At(s); Console.WriteLine($"{r.Name} {s}: {f.Pos.X:F0},{f.Pos.Y:F1},{f.Pos.Z:F0} slope {f.Fwd.Y:P0} half {f.Half:F0} {f.Kind}"); } }
    }
    if (verb == "drive")
    {
        foreach (var cls in Enum.GetValues<SpeedClass>())
        {
            var d = CourseCheck.Drive(c, cls);
            Console.WriteLine($"{id,-8} {cls,-10} best lap {d.BestLap,7:F2}  race {d.WinTime,7:F1}-{d.LastTime,-7:F1} walls {d.WallHits,3} (hardest {d.HardestHit:F2}) resets {d.Resets} gates missed {d.GatesMissed} launches {d.Launches}{(d.AllFinished ? "" : "  NOT ALL FINISHED")}");
        }
        continue;
    }
    var m = c.Main; float minR = 1 / m.Samples.Max(s => MathF.Abs(s.Curvature));
    Console.WriteLine($"== {id} {c.Name}: {m.Length:F0} m, tightest {minR:F0} m, height {m.Samples.Min(s => s.Pos.Y):F0}..{m.Samples.Max(s => s.Pos.Y):F0}, steepest {m.Samples.Max(s => MathF.Abs(s.Fwd.Y)):P0}");
    if (Environment.GetEnvironmentVariable("STRAIGHTS") != null)
    {
        // Where a branch may leave or join: stretches with almost no bend.
        var sb = new StringBuilder("   straights:"); float from = -1;
        for (int i = 0; i <= m.Samples.Length; i++) { bool st = i < m.Samples.Length && MathF.Abs(m.Samples[i].Curvature) < .0012f; if (st && from < 0) from = i * m.SampleStep; if (!st && from >= 0) { sb.Append($" {from:F0}-{i * m.SampleStep:F0}"); from = -1; } }
        Console.WriteLine(sb);
    }
    foreach (var b in CourseCheck.Geometry(c)) { Console.WriteLine("   ! " + b); bad++; }
    foreach (var r in c.Routes.Skip(1))
    {
        Console.Write($"   {r.Name} ({r.MinClass}+) {r.MainStart:F0}>{r.MainEnd:F0}, {r.Length:F0} m for {r.MainEnd - r.MainStart:F0}, top {r.Samples.Max(s => s.Pos.Y):F0} m, joins {r.JoinIn:F0}/{r.Length - r.JoinOut:F0}, R {1 / r.Samples.Max(s => MathF.Abs(s.Curvature)):F0}:");
        foreach (var cls in Enum.GetValues<SpeedClass>())
        {
            if (cls < r.MinClass) continue;
            var a = CourseCheck.DriveBranch(c, r.Id, false, cls); var t = CourseCheck.DriveBranch(c, r.Id, true, cls);
            Console.Write(t.Entered && t.Returned ? $" {t.Time - a.Time:+0.00;-0.00}s{(t.Resets + a.Resets > 0 ? " RESET" : "")}{(t.WallHits > 2 ? $" walls {t.WallHits}" : "")}" : t.Entered ? " NO RETURN" : " NO ENTRY");
        }
        Console.WriteLine();
    }
}
return bad > 0 ? 1 : 0;

static class Map
{
    // Validated categorical slots for the alternate routes; the main road stays neutral.
    static readonly string[] Ink = ["#4b4944", "#257de0", "#f47230", "#00b894", "#6a4ce2", "#ee7fac", "#008a17"];
    const string Text = "#1c1a18", Soft = "#6d6a63", Paper = "#fbfaf7";
    public static string Draw(Course c)
    {
        var o = new StringBuilder(); var m = c.Main; bool haul = !m.Closed; const float W = 900, Pad = 46;
        var all = c.Routes.SelectMany(r => r.Samples).ToArray();
        float x0 = all.Min(s => s.Pos.X - s.Half), x1 = all.Max(s => s.Pos.X + s.Half), z0 = all.Min(s => s.Pos.Z - s.Half), z1 = all.Max(s => s.Pos.Z + s.Half);
        float k = MathF.Min((W - 2 * Pad) / (x1 - x0), (haul ? 1100 : 640) / (z1 - z0)); float mapH = (z1 - z0) * k + 2 * Pad;
        float ox = (W - (x1 - x0) * k) / 2 - x0 * k, oz = Pad + 34 - z0 * k; float H = mapH + 34 + 4 * 84 + 30;
        string X(float v) => (ox + v * k).ToString("0.#"); string Z(float v) => (oz + v * k).ToString("0.#");
        o.Append($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {W:0} {H:0}' width='{W:0}' height='{H:0}' font-family='Barlow Condensed,Arial Narrow,sans-serif' font-size='13' fill='{Text}'><rect width='100%' height='100%' fill='{Paper}'/>");
        o.Append($"<text x='16' y='28' font-size='21' font-weight='600'>{c.Name}</text><text x='{W - 16:0}' y='28' text-anchor='end' fill='{Soft}'>{c.Id}, {m.Length / 1000:0.0} km, {c.Laps} lap{(c.Laps > 1 ? "s" : "")}</text>");
        if (c.Water is not null) o.Append($"<!-- wave field is larger than the picture -->");
        // Ribbons from the lowest to the highest, each with a paper casing, so bridges read as bridges.
        int chunk = haul ? 30 : 12; var bits = new List<(float y, string svg)>();
        foreach (var r in c.Routes)
        {
            int n = r.Samples.Length, end = r.Closed ? n : n - 1;
            for (int i = 0; i < end; i += chunk)
            {
                var pts = new StringBuilder(); float h = 0; int cnt = 0;
                for (int j = i; j <= Math.Min(i + chunk, end); j += 2) { var p = r.Samples[j % n].Pos; pts.Append(X(p.X)).Append(',').Append(Z(p.Z)).Append(' '); h += p.Y; cnt++; }
                var f = r.Samples[i]; float wide = MathF.Max(haul ? 2.5f : 2, f.Half * 2 * k); bool gap = f.Kind == SurfaceKind.Gap;
                string col = r.IsMain ? f.Zone switch { Place.Works when haul => "#6a705f", _ when f.Kind == SurfaceKind.Water => "#8fb3ad", _ => "#a39e93" } : Ink[1 + (r.Id - 1) % 6];
                bits.Add((h / cnt + (r.IsMain ? 0 : .1f), $"<polyline points='{pts}' fill='none' stroke='{Paper}' stroke-width='{wide + 3:0.#}'/><polyline points='{pts}' fill='none' stroke='{col}' stroke-width='{wide:0.#}' stroke-linecap='round'{(gap ? " stroke-dasharray='1 5'" : "")}/>"));
            }
        }
        foreach (var b in bits.OrderBy(b => b.y)) o.Append(b.svg);
        // Distance ticks, start arrow.
        float every = haul ? 1000 : 250;
        for (float s = 0; s < m.Length - every * .4f; s += every)
        {
            var f = m.At(s); var q = f.Pos - f.Right * (f.Half + 15 / k); var e = f.Pos - f.Right * f.Half;
            o.Append($"<line x1='{X(e.X)}' y1='{Z(e.Z)}' x2='{X(f.Pos.X)}' y2='{Z(f.Pos.Z)}' stroke='{Paper}'/><text x='{X(q.X)}' y='{Z(q.Z)}' font-size='10' fill='{Soft}' text-anchor='middle' dy='3'>{(haul ? s / 1000 : s):0}</text>");
        }
        { var f = m.At(haul ? 90 : 0); var a = f.Pos + f.Fwd * (22 / k); var l = f.Pos - f.Right * (8 / k); var rr = f.Pos + f.Right * (8 / k); o.Append($"<path d='M{X(a.X)} {Z(a.Z)}L{X(l.X)} {Z(l.Z)}L{X(rr.X)} {Z(rr.Z)}Z' fill='{Text}'/>"); }
        foreach (var b in c.Obstacles) o.Append($"<circle cx='{X(b.Pos.X)}' cy='{Z(b.Pos.Z)}' r='{MathF.Max(1.5f, b.Radius * k):0.#}' fill='{Text}'/>");
        foreach (var g in c.Gates) { var f = m.At(g.S); var a = f.Pos + f.Right * (g.Lat - g.HalfGap); var b = f.Pos + f.Right * (g.Lat + g.HalfGap); o.Append($"<path d='M{X(a.X)} {Z(a.Z)}L{X(b.X)} {Z(b.Z)}' stroke='#d13f24' stroke-width='1.5'/>"); }
        if (!haul) foreach (var p in c.Pads)
            { var f = c.Routes[p.Route].At(p.S); var q = f.Pos + f.Right * p.Lat; string a = p.Kind == PadKind.Turbo ? $"<path d='M{X(q.X)} {(oz + q.Z * k - 3.4f):0.#}l3.4 6h-6.8z' fill='#d13f24'/>" : p.Kind == PadKind.Hound ? $"<rect x='{ox + q.X * k - 2.3f:0.#}' y='{oz + q.Z * k - 2.3f:0.#}' width='4.6' height='4.6' fill='{Text}'/>" : $"<circle cx='{X(q.X)}' cy='{Z(q.Z)}' r='2.3' fill='{Paper}' stroke='{Text}'/>"; o.Append(a); }
        var names = new List<string>();
        foreach (var l in c.Landmarks)
        {
            var f = m.At(l.S); var q = f.Pos + f.Right * l.Lat; float cx = ox + q.X * k, r = l.Look == "dam" ? 4 : MathF.Max(2.5f, l.Size * .5f * k); bool left = cx > W * .82f;
            o.Append($"<circle cx='{X(q.X)}' cy='{Z(q.Z)}' r='{r:0.#}' fill='none' stroke='{Soft}'/>");
            if (l.Name != "") names.Add($"x='{cx + (left ? -r - 4 : r + 4):0}' y='{oz + q.Z * k + 4:0}' text-anchor='{(left ? "end" : "start")}' font-size='11'§{l.Name}");
        }
        // Halo first, then ink: not every viewer honours paint-order.
        foreach (var t in names) { var p = t.Split('§'); o.Append($"<text {p[0]} fill='none' stroke='{Paper}' stroke-width='3' stroke-linejoin='round'>{p[1]}</text>"); }
        foreach (var t in names) { var p = t.Split('§'); o.Append($"<text {p[0]}>{p[1]}</text>"); }
        // Legend
        float lx = 16, ly = mapH + 24; float bar = haul ? 2000 : 500;
        o.Append($"<path d='M{W - 16 - bar * k:0.#} {ly}H{W - 16}' stroke='{Text}' stroke-width='2'/><text x='{W - 16:0}' y='{ly - 6}' text-anchor='end' font-size='11'>{bar:0} m</text>");
        foreach (var r in c.Routes) { string t = r.IsMain ? "Main road" : r.Name + (r.MinClass > 0 ? $" ({r.MinClass} up)" : ""); if (lx + 25 + t.Length * 6 > (ly > mapH + 30 ? W : W - 40 - bar * k)) { lx = 16; ly += 14; } o.Append($"<rect x='{lx}' y='{ly - 9}' width='16' height='8' fill='{(r.IsMain ? "#a39e93" : Ink[1 + (r.Id - 1) % 6])}'/><text x='{lx + 21}' y='{ly}' font-size='12'>{t}</text>"); lx += 40 + t.Length * 5.9f; }
        if (!haul) o.Append($"<text x='16' y='{mapH + 38}' font-size='11' fill='{Soft}'>Pads: red triangle turbo, black square hound, ring slug.{(c.Gates.Length > 0 ? " Red bars are buoy gates." : "")}</text>");

        // Profiles share the distance axis. One measure each, so each has its own scale.
        float top = mapH + 34 + 26; var speed = Speeds(c);
        var hs = m.Samples.Select(s => s.Pos.Y).ToArray();
        Panel("Height, m", hs, false, c.Routes.Skip(1).Select(r => (r.Id, Enumerable.Range(0, r.Samples.Length).Select(i => (r.ToMain(i * r.SampleStep), r.Samples[i].Pos.Y)).ToArray())));
        Panel("Half width, m", [.. m.Samples.Select(s => s.Half)], true);
        Panel("Bend, 1/km (right up)", [.. m.Samples.Select(s => s.Curvature * 1000)], true);
        Panel("Speed at Rated, m/s, one craft", speed, true);
        return o.Append("</svg>").ToString();

        void Panel(string title, float[] v, bool zero, IEnumerable<(int id, (float s, float y)[] pts)>? extra = null)
        {
            var ex = extra?.ToArray() ?? []; float lo = MathF.Min(v.Min(), ex.SelectMany(e => e.pts).Select(p => p.y).DefaultIfEmpty(v[0]).Min()), hi = MathF.Max(v.Max(), ex.SelectMany(e => e.pts).Select(p => p.y).DefaultIfEmpty(v[0]).Max());
            if (zero) { lo = MathF.Min(0, lo); hi = MathF.Max(0, hi); }
            if (hi - lo < 1) hi = lo + 1; const float L = 52, R = 16, h = 56;
            float PX(float s) => L + s / m.Length * (W - L - R); float PY(float y) => top + 14 + h - (y - lo) / (hi - lo) * h;
            o.Append($"<text x='{L}' y='{top + 8:0}' font-size='12' fill='{Soft}'>{title}</text><text x='{L - 6}' y='{top + 18:0}' text-anchor='end' font-size='10' fill='{Soft}'>{hi:0}</text><text x='{L - 6}' y='{top + 14 + h:0}' text-anchor='end' font-size='10' fill='{Soft}'>{lo:0}</text>");
            for (float s = 0; s < m.Length; s += haul ? 4000 : 1000) o.Append($"<path d='M{PX(s):0.#} {top + 14:0}v{h}' stroke='#dedbd3' stroke-width='1'/>{(title[0] == 'S' ? $"<text x='{PX(s):0}' y='{top + 28 + h:0}' font-size='10' fill='{Soft}' text-anchor='middle'>{s:0}</text>" : "")}");
            if (lo < 0) o.Append($"<path d='M{L} {PY(0):0.#}H{W - R}' stroke='#c9c5bb'/>");
            int st = Math.Max(1, v.Length / 420);
            o.Append($"<polyline fill='none' stroke='{Ink[0]}' stroke-width='2' points='{string.Join(' ', Enumerable.Range(0, v.Length).Where(i => i % st == 0).Select(i => $"{PX(i * m.Length / v.Length):0.#},{PY(v[i]):0.#}"))}'/>");
            foreach (var (id, pts) in ex) o.Append($"<polyline fill='none' stroke='{Ink[1 + (id - 1) % 6]}' stroke-width='2' points='{string.Join(' ', pts.Where((p, i) => i % 5 == 0 && p.s <= m.Length).Select(p => $"{PX(p.s):0.#},{PY(p.y):0.#}"))}'/>");
            top += 84;
        }
    }
    /// <summary>Speed at each main sample from one driven lap (the second, on loops).</summary>
    static float[] Speeds(Course c)
    {
        var sim = new RaceSim(new RaceConfig { Course = c, Laps = 2, Weapons = false, Entrants = [new Entrant { PilotId = "p" }] }); var p = new RoutePilot(0); var inp = new CraftInput[1];
        var v = new float[c.Main.Samples.Length]; var me = sim.Craft[0];
        for (int t = 0; t < 60 * 900 && !sim.Over; t++) { inp[0] = p.Think(sim, me); sim.Tick(inp); if (!me.Finished && (me.Lap > 1 || !c.Main.Closed)) v[Math.Clamp((int)(me.S / c.Main.SampleStep), 0, v.Length - 1)] = me.Speed; }
        for (int i = 1; i < v.Length; i++) if (v[i] == 0) v[i] = v[i - 1];
        return v;
    }
}
