using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
using V2 = System.Numerics.Vector2;
namespace Sootline.Game;

/// <summary>
/// Builds the marks named in Course.Landmarks. Size is roughly the height in metres (or the span where noted). YawDeg turns a mark from square-to-the-road.
/// A mark that would stand in a road slides outward until it fits, so a careless Lat is safe. Matching ignores case and punctuation and
/// accepts longer names that contain a known look ("old-crane"). Anything else becomes a tank in The Stacks, a transformer in The Works.
///
/// The Stacks: flare (chimney, burning), chimney (cold), tank, tankfarm, sphere, crane, tower (tall lit block), silo, furnace, refinery, bridge (truss across the road, Size = height over the deck),
///             pipebridge (pipes across the road), arch (sign gantry across the road), sign, billboard, scrapheap, watertower, gasholder.
/// The Works:  pylon, bigpylon, transformer, substation, coolingtower, powerhouse, insulators, coil, gantry (catenary portal across the road), dish, warehouse, mast.
/// The Sump:   rig, tanker, buoy, wreck, sea, lighthouse belong to SumpWorld and are skipped here.
/// </summary>
public static class Landmarks
{
    public static readonly string[] Looks = ["flare", "chimney", "tankfarm", "tank", "sphere", "crane", "watertower", "coolingtower", "pipebridge", "bridge", "arch", "billboard", "sign", "scrapheap", "gasholder", "silo", "furnace", "refinery",
        "bigpylon", "pylon", "transformer", "substation", "powerhouse", "insulators", "coil", "gantry", "dish", "warehouse", "mast", "tower"];
    static readonly string[] Sea = ["rig", "tanker", "buoy", "wreck", "sea", "lighthouse", "oil", "derrick", "platform"];
    static readonly (string, string)[] Alias = [("stack", "chimney"), ("block", "tower"), ("tenement", "tower"), ("cooling", "coolingtower"), ("cable", "gantry"), ("catenary", "gantry"), ("pipe", "pipebridge"), ("truss", "bridge"), ("holder", "gasholder"), ("scrap", "scrapheap"), ("tesla", "coil"), ("isolator", "insulators"), ("insulator", "insulators"), ("hopper", "silo"), ("mill", "furnace"), ("shed", "warehouse"), ("hall", "powerhouse"), ("station", "substation"), ("smelter", "furnace")];
    public static readonly Color Rust = new(.26f, .088f, .040f), Ochre = new(.30f, .17f, .075f), Steel = new(.13f, .11f, .095f), Grey = new(.17f, .15f, .125f), Teal = new(.085f, .115f, .108f), Red = new(.36f, .055f, .03f), BoneC = new(.42f, .35f, .26f);

    public static void Build(WorldContext c)
    {
        foreach (var l in c.Course.Landmarks)
        {
            var f = c.Course.Main.At(l.S); string look = new([.. l.Look.ToLowerInvariant().Where(char.IsLetter)]);
            if (Sea.Any(look.Contains) && !look.StartsWith("tankf")) continue;
            string? k = Looks.FirstOrDefault(look.Contains) ?? Alias.Where(a => look.Contains(a.Item1)).Select(a => a.Item2).FirstOrDefault();
            if (f.Kind == SurfaceKind.Water && k == null) continue;
            k ??= ZoneOf(f.Zone) == Place.Works ? "transformer" : "tank";
            if (k is "bridge" or "pipebridge" or "arch" or "gantry") { Over(c, k, f, l); continue; }
            Place3(c, k, f, l.Lat, l.Size, l.YawDeg * MathF.PI / 180);
        }
    }
    static void Over(WorldContext c, string k, in TrackFrame f, in Landmark l)
    {
        float h = Math.Clamp(l.Size, 12.5f, 30); switch (k)
        {
            case "bridge": StacksCity.Bridge(c, f, h, 3.4f, l.YawDeg * MathF.PI / 180); break;
            case "pipebridge": StacksCity.PipeBridge(c, f, h); break;
            case "arch": StacksCity.Arch(c, f, h, 0); break;
            default: WorksField.Portal(c, f); break;
        }
    }
    /// <summary>Footprint half-extents as a share of Size.</summary>
    static float Foot(string k) => k switch { "flare" or "chimney" or "mast" => .07f, "pylon" or "bigpylon" => .13f, "crane" => .1f, "tankfarm" or "refinery" or "substation" => .8f, "coolingtower" => .42f, "tower" => .28f, "sign" or "billboard" => .12f, "powerhouse" or "warehouse" or "gasholder" or "sphere" or "tank" or "scrapheap" => .62f, _ => .45f };
    static void Place3(WorldContext c, string k, TrackFrame f, float lat, float size, float yaw)
    {
        size = Math.Clamp(size, 4, 260); float hx = MathF.Max(1.5f, Foot(k) * size), sg = lat < 0 ? -1 : 1; if (MathF.Abs(lat) < f.Half + hx + 3) lat = sg * (f.Half + hx + 3);
        var u = V2.Normalize(new(f.Right.X, f.Right.Z));
        for (int t = 0; t < 14; t++, lat += sg * 9)
        {
            var p = f.Pos + f.Right * lat; float g = c.Land.Height(p.X, p.Z); if (!c.Land.Dry(p.X, p.Z)) continue;
            var at = new V2(p.X, p.Z); if (!c.Roads.Clear(at, u, hx, hx, g, 1e5f) || !c.Roads.Claim(at, u, hx, hx)) continue;
            Make(c, k, new(p.X, g, p.Z), Upright(f) * new Basis(Vector3.Up, yaw + (lat > 0 ? -.0f : MathF.PI)), size, f.Pos.Y); return;
        }
    }

    /// <summary>Builds one mark on the ground. b: X points away from the road when placed by Place3. deck is the road's height.</summary>
    public static void Make(WorldContext c, string k, Vector3 p, Basis b, float size, float deck)
    {
        var q = c.Kit; var up = Vector3.Up; var rnd = c.Rng; float top = MathF.Max(size, deck - p.Y + size * .6f);
        switch (k)
        {
            case "flare": case "chimney": Chimney(c, p, top, MathF.Max(1.6f, top * .030f), k == "flare"); break;
            case "tank": Tank(c, p, size * .55f, MathF.Max(size * .8f, deck - p.Y + size * .3f)); break;
            case "gasholder": Tank(c, p, size * .55f, deck - p.Y + size * .5f); for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * size * .6f; q.Beam(p + o, p + o + up * (deck - p.Y + size), .6f, Rust, .7f, Reach.Far); var o2 = new Vector3(MathF.Cos(a + MathF.Tau / 12), 0, MathF.Sin(a + MathF.Tau / 12)) * size * .6f; foreach (float y in new[] { .6f, 1f }) q.Beam(p + o + up * (deck - p.Y + size * y), p + o2 + up * (deck - p.Y + size * y), .45f, Rust, .7f, Reach.Far); } break;
            case "tankfarm": for (int i = 0; i < 6; i++) Tank(c, p + b.X * ((i % 3 - 1) * size * .5f) + b.Z * ((i / 3 - .5f) * size * .6f), size * .21f, (deck - p.Y) + size * rnd.Range(.12f, .35f)); break;
            case "sphere": { float r = size * .42f, y = deck - p.Y + r * 1.1f; q.Add(Kit.Ball, q.Grime, new(Basis.Identity.Scaled(Vector3.One * r * 2), p + up * y), BoneC, new(.45f, 0, .02f, .3f), Reach.Far); for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8; var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r * .92f; q.Pipe(p + o, p + o + up * y, .35f, Rust); } break; }
            case "crane": Crane(c, p, b, MathF.Max(size, deck - p.Y + 26)); break;
            case "watertower": { float h = MathF.Max(size, deck - p.Y + 14); Legs(q, p, b, size * .22f, size * .16f, h * .72f, .4f, Rust, 4); q.Pipe(p + up * h * .7f, p + up * h, size * .24f, Ochre, .6f, Reach.Far, false, .1f, true); q.Add(Mesh("cone", () => Kit.Lathe(14, (0, 1), (1, 0))), q.Grime, new(Basis.Identity.Scaled(new(size * .27f, size * .12f, size * .27f)), p + up * h), Rust, new(.6f, 0, 0, 0), Reach.Far); break; }
            case "silo": for (int i = 0; i < 3; i++) { var o = p + b.Z * ((i - 1) * size * .3f); q.Pipe(o, o + up * top, size * .14f, i == 1 ? BoneC : Grey, .5f, Reach.Far, false, .1f, true); } q.Block(p + up * (top + 1.5f), b, new(size * .2f, 3, size * .9f), Rust, .6f, Reach.Far); break;
            case "furnace":
                q.Pipe(p, p + up * top * .7f, size * .2f, Rust, .7f, Reach.Far, false, .1f, true); q.Pipe(p + up * top * .7f, p + up * top, size * .1f, Steel, .7f, Reach.Far); q.Plume(p + up * top, size * .2f, size * .5f, 0, rnd.Next()); q.Block(p + up * top * .25f, b, new(size * .6f, top * .5f, size * .6f), Ochre, .7f, Reach.Far);
                for (int i = 0; i < 4; i++) q.Lamp(p - b.X * size * .305f + b.Z * ((i - 1.5f) * size * .13f) + up * (deck - p.Y + 5), b, new(.3f, 5, size * .07f), new(1, .34f, .06f), 4, Reach.Far); q.Beam(p + b.X * size * .3f, p + up * top * .8f, 1.6f, Steel, .7f, Reach.Far); break;
            case "refinery": Refinery(c, p, b, size, deck); break;
            case "scrapheap": for (int i = 0; i < 46; i++) { float r = size * .55f * MathF.Sqrt(rnd.Next()), a = rnd.Range(0, 6.28f), y = (deck - p.Y + size * .35f) * (1 - r / (size * .6f)); q.Block(p + new Vector3(MathF.Cos(a) * r, y * .5f, MathF.Sin(a) * r), new Basis(Vector3.Up, a * 5) * new Basis(Vector3.Right, rnd.Range(-.4f, .4f)), new(rnd.Range(2, 6), y + 2, rnd.Range(2, 5)), rnd.Int(4) switch { 0 => Red, 1 => Teal, 2 => Ochre, _ => Rust }, .8f); } break;
            case "sign": case "billboard": { float w = size, h = deck - p.Y + 5 + size * .3f; int cell = rnd.Int(12); var fb = b.X.Dot(Vector3.One) == 0 ? b : b; fb = Basis.LookingAt(-(fb.Z), up); q.Block(p + up * h, fb, new(w, w * .5f, .5f), Steel, .7f, Reach.Far); q.SignBoard(p + up * h + fb.Z * .3f, fb, new(w * .97f, w * .48f), cell, .8f, false, Reach.Far); q.SignBoard(p + up * h - fb.Z * .3f, new(-fb.X, fb.Y, -fb.Z), new(w * .97f, w * .48f), cell, .8f, false, Reach.Far); foreach (float x in new[] { -.35f, .35f }) q.Beam(p + fb.X * x * w, p + fb.X * x * w + up * h, .6f, Steel); break; }
            case "tower": q.Tower(p, b, new(size * .32f, top, size * .26f), Rust, rnd.Next(), .22f, 0, deck - p.Y); break;
            case "bigpylon": case "pylon": WorksField.Pylon(c, p, b, MathF.Max(size, k == "pylon" ? 34 : 70)); break;
            case "transformer": WorksField.Transformer(c, new(p.X, MathF.Max(p.Y, deck - 5), p.Z), b, size * .5f); break;
            case "substation": WorksField.Substation(c, p, b, size); break;
            case "coolingtower": Cooling(c, p, size); break;
            case "powerhouse": { float h = deck - p.Y + size * .5f; q.Tower(p, b, new(size * 1.1f, h, size * .8f), Teal, rnd.Next(), .3f, 1, deck - p.Y); for (int i = 0; i < 3; i++) Chimney(c, p + b.Z * ((i - 1) * size * .25f), h + size * .6f, size * .035f, false); break; }
            case "warehouse": q.Tower(p, b, new(size * 1.1f, deck - p.Y + size * .25f, size), Ochre, rnd.Next(), .3f, 2, deck - p.Y); break;
            case "insulators": for (int i = 0; i < 5; i++) WorksField.Insulator(c, p + b.Z * ((i - 2) * size * .18f) + up * (deck - p.Y - 1), size * .5f, size * .06f); break;
            case "coil": { float h = deck - p.Y + size * .6f; Legs(q, p, b, size * .16f, size * .1f, h * .6f, .5f, Steel, 4); q.Pipe(p + up * h * .5f, p + up * h, size * .07f, new(.42f, .16f, .05f), .1f, Reach.Far, false, .5f, true); q.Add(WorksField.Ring, q.Grime, new(Basis.Identity.Scaled(Vector3.One * size * .24f), p + up * h), Grey, new(.1f, 0, 0, .5f), Reach.Far); q.Glow(p + up * h, size * .7f, new(.62f, .66f, 1), .9f, .7f, 0, 0, Reach.Far); c.Anchors.Add(p + up * h); break; }
            case "dish": { float h = deck - p.Y + size * .5f; Legs(q, p, b, size * .16f, size * .06f, h * .7f, .5f, Steel, 4); q.Add(Mesh("dish", () => Kit.Lathe(18, (.3f, 1), (.08f, .6f), (0, 0), (.05f, .6f), (.3f, 1.02f))), q.Grime, new(new Basis(b.X, .9f).Scaled(Vector3.One * size * .42f), p + up * h * .75f), BoneC, new(.4f, 0, 0, .2f), Reach.Far); break; }
            case "mast": WorksField.Pylon(c, p, b, MathF.Max(size, 30), .55f); q.Glow(p + up * MathF.Max(size, 30), 9, new(1, .12f, .05f), 1.2f, .6f, 0, .008f, Reach.Far); break;
        }
    }
    static readonly Dictionary<string, Mesh> _m = [];
    public static Mesh Mesh(string id, Func<Mesh> f) { if (!_m.TryGetValue(id, out var m)) _m[id] = m = f(); return m; }

    public static void Chimney(WorldContext c, Vector3 p, float h, float r, bool fire)
    {
        var q = c.Kit; var up = Vector3.Up; float s = c.Rng.Next(); var col = s < .4f ? new Color(.12f, .095f, .08f) : s < .7f ? Rust : Grey;
        q.Pipe(p, p + up * h * .45f, r * 1.18f, col, .5f, Reach.Far, false, .05f, true); q.Pipe(p + up * h * .45f, p + up * h, r, col, .5f, Reach.Far, false, .05f, true);
        for (int i = 0; i < 3; i++) q.Pipe(p + up * h * (.62f + i * .13f), p + up * (h * (.62f + i * .13f) + 1.1f), r * 1.25f, i == 2 ? Red : Steel, .6f, Reach.Far, false, .05f, true);
        q.Pipe(p + up * (h - 1), p + up * (h + 2.4f), r * .7f, Steel, .9f, Reach.Far);
        if (fire) { q.Plume(p + up * (h + 1.4f), r * 5.4f, r * 9f + 5, 0, s, .10f); q.Glow(p + up * (h + r * 3 + 3), r * 26 + 16, new(1, .50f, .16f), .62f, reach: Reach.Far); q.Plume(p + up * (h + r * 6), r * 13, r * 34, 1, s, .7f, .5f); }
        else q.Plume(p + up * (h + 1), r * 12, r * 36, s < .5f ? 1 : 2, s, .75f, .62f);
    }
    static void Tank(WorldContext c, Vector3 p, float r, float h)
    {
        var q = c.Kit; var up = Vector3.Up; float s = c.Rng.Next(); var col = s < .3f ? Red : s < .55f ? Ochre : s < .8f ? Grey : Teal; q.Pipe(p, p + up * h, r, col, .55f, Reach.Far, false, .15f, true);
        foreach (float y in new[] { .5f, .72f, .94f }) q.Pipe(p + up * h * y, p + up * (h * y + .5f), r * 1.03f, Steel, .7f, Reach.Far, false, .1f, true);
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12, b = a + MathF.Tau / 12; Vector3 o = p + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r + up * h, e = p + new Vector3(MathF.Cos(b), 0, MathF.Sin(b)) * r + up * h; q.Beam(o, o + up * 1.4f, .12f, Steel, .5f, Reach.Near); q.Beam(o + up * 1.4f, e + up * 1.4f, .1f, Steel, .5f, Reach.Near); }
        for (int i = 0; i < 2; i++) { float a = s * 6 + i; var o = p + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (r + .5f); q.Pipe(o, o + up * (h + 1), .3f, Rust, .8f); }
    }
    /// <summary>Tapering lattice legs with crossed braces.</summary>
    public static void Legs(Kit q, Vector3 p, Basis b, float w0, float w1, float h, float t, Color col, int bays, Reach reach = Reach.Far)
    {
        Vector3 C(int k, float y) { float w = Mathf.Lerp(w0, w1, y); return p + Vector3.Up * h * y + b.X * (k is 0 or 3 ? -w : w) + b.Z * (k < 2 ? -w : w); }
        for (int k = 0; k < 4; k++)
        {
            q.Beam(C(k, 0), C(k, 1), t, col, .6f, reach); int m = (k + 1) % 4;
            for (int i = 0; i < bays; i++) { float a = 1 - MathF.Pow(1 - i / (float)bays, 1.25f), z = 1 - MathF.Pow(1 - (i + 1) / (float)bays, 1.25f); q.Beam(C(k, a), C(m, z), t * .5f, col, .6f, reach); q.Beam(C(m, a), C(k, z), t * .5f, col, .6f, reach); q.Beam(C(k, z), C(m, z), t * .55f, col, .6f, reach); }
        }
    }
    static void Crane(WorldContext c, Vector3 p, Basis b, float h)
    {
        var q = c.Kit; var up = Vector3.Up; Legs(q, p, b, 1.5f, 1.5f, h, .38f, Ochre, (int)(h / 6)); float a = c.Rng.Range(0, 6.28f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); float jib = h * .75f; var t = p + up * h;
        Furniture.Truss(c, t, t + d * jib, 2.2f, 1.6f, Ochre, Reach.Far, 5, false); Furniture.Truss(c, t, t - d * jib * .32f, 2.2f, 1.6f, Ochre, Reach.Far, 5, false); q.Block(t - d * jib * .3f - up * 1.5f, b, new(4, 4.5f, 4), Grey, .4f, Reach.Far);
        q.Beam(t, t + up * 9, .5f, Ochre, .5f, Reach.Far); q.Wire(t + up * 9, t + d * jib * .8f + up * 2, .3f, .07f, 4); q.Wire(t + up * 9, t - d * jib * .3f + up * 2, .3f, .07f, 4); q.Wire(t + d * jib * .7f, t + d * jib * .7f - up * h * .25f, 0, .06f, 2); q.Block(t + d * jib * .7f - up * h * .27f, b, new(2.5f, 2, 2.5f), Red, .5f, Reach.Far);
        q.Glow(t + d * jib + up * 2.6f, 7, new(1, .1f, .04f), 1.3f, .5f, a, .007f, Reach.Far); q.Glow(t + up * 9.3f, 7, new(1, .1f, .04f), 1.3f, .5f, a + .4f, .007f, Reach.Far); c.Anchors.Add(t + up * 9);
    }
    static void Refinery(WorldContext c, Vector3 p, Basis b, float s, float deck)
    {
        var q = c.Kit; var up = Vector3.Up; var r = c.Rng; float lift = deck - p.Y;
        for (int i = 0; i < 9; i++)
        {
            var o = p + b.X * r.Range(-.7f, .7f) * s + b.Z * r.Range(-.7f, .7f) * s; float h = lift + s * r.Range(.3f, 1.1f), w = s * r.Range(.04f, .10f); q.Pipe(o, o + up * h, w, r.Chance(.5f) ? Rust : Grey, .6f, Reach.Far, false, .2f, true);
            for (int k = 1; k < 5; k++) { q.Pipe(o + up * h * k * .2f, o + up * (h * k * .2f + .6f), w * 1.5f, Steel, .7f, Reach.Far); q.Glow(o + up * (h * k * .2f + 1.6f) + b.X * w * 1.5f, 3.5f, new(1, .72f, .4f), .8f, 0, 0, .004f); }
            var e = p + b.X * r.Range(-.7f, .7f) * s + b.Z * r.Range(-.7f, .7f) * s; float y = lift + s * r.Range(.1f, .5f); q.Pipe(o + up * y, e + up * y, .7f, Rust, .6f, Reach.Far);
        }
        Chimney(c, p + b.X * s * .5f, lift + s * 1.2f, s * .035f, true); Chimney(c, p - b.Z * s * .5f, lift + s, s * .03f, true);
    }
    static void Cooling(WorldContext c, Vector3 p, float s)
    {
        var m = Mesh("cooling", () => Kit.Lathe(28, (0, .40f), (.12f, .355f), (.3f, .295f), (.5f, .245f), (.7f, .225f), (.85f, .235f), (1, .26f), (1, .245f), (.8f, .215f)));
        c.Kit.Add(m, c.Kit.Grime, new(Basis.Identity.Scaled(Vector3.One * s), p + Vector3.Up * 2), new(.19f, .185f, .15f), new(.16f, 0, 0, 0), Reach.Far); c.Kit.Plume(p + Vector3.Up * s * .97f, s * .62f, s * 1.5f, 2, c.Rng.Next(), .5f, .95f);
        for (int i = 0; i < 4; i++) { float a = i * MathF.Tau / 4 + .4f; c.Kit.Glow(p + new Vector3(MathF.Cos(a) * .265f, 1, MathF.Sin(a) * .265f) * s + Vector3.Up * 3, 8, new(1, .1f, .04f), 1.1f, .5f, .25f * i, .006f, Reach.Far); }
    }
}
