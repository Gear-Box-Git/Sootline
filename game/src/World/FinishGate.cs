using Godot;
using Sootline.Core;
using static Sootline.Game.WorldBuilder;
namespace Sootline.Game;

/// <summary>
/// The line that every race is about: two braced towers with hanging chequered cloth, a double girder with the course name in lights, a chequered band
/// that reads from half a kilometre away, and a run-in of lamps and pennants on both sides. The crown on the towers belongs to the place.
/// </summary>
public static class FinishGate
{
    static readonly Color Steel = new(.13f, .105f, .09f), Black = new(.022f, .020f, .018f), Bone = new(.66f, .57f, .43f), Rust = new(.26f, .10f, .05f), Red = new(.50f, .058f, .030f), Bulb = new(1, .74f, .38f);
    /// <summary>from is the course distance of the line. last is the one that ends an open course.</summary>
    public static void Build(WorldContext c, float at, bool first, bool last)
    {
        var m = c.Course.Main; var f = m.At(at + .5f); var q = c.Kit; var up = Vector3.Up; var b = Upright(f); bool wet = f.Kind == SurfaceKind.Water; float y0 = wet ? c.Sim.Water!.BaseY - f.Pos.Y : 0;
        float hw = f.Half + (wet ? 4.5f : 2.9f), h = MathF.Max(14, hw * .42f), tall = MathF.Max(2.4f, hw * .075f), t = MathF.Max(1, hw / 26); Vector3 l = On(f, -hw) + up * y0, r = On(f, hw) + up * y0, mid = (l + r) / 2; float foot = wet ? 14 : 4;
        foreach (var (p, s) in new[] { (l, -1f), (r, 1f) })
        {
            float w = 1.05f * t; foreach (var (x, z) in new[] { (-w, -w), (w, -w), (-w, w), (w, w) }) q.Beam(p + b.X * x + b.Z * z - up * foot, p + b.X * x + b.Z * z + up * (h + tall + 3.5f * t), .30f * t, Rust, .55f, Reach.Far, true);
            for (float y = 0; y < h + tall; y += 2.4f * t) foreach (float z in new[] { -w, w }) { q.Beam(p - b.X * w + b.Z * z + up * y, p + b.X * w + b.Z * z + up * (y + 2.4f * t), .13f * t, Steel); q.Beam(p + b.X * w + b.Z * z + up * y, p - b.X * w + b.Z * z + up * (y + 2.4f * t), .13f * t, Steel); }
            if (wet) q.Pipe(p - up * foot, p + up * 2.4f, 2.6f * t, Red, .5f, Reach.Far, true, .2f, true);
            // Cloth: a long chequered banner on the face of each tower, bright enough to read in any light.
            float cw = .62f * t; for (int j = 0; j < 9; j++) for (int i = 0; i < 3; i++) { bool on = (i + j) % 2 == 0; q.Block(p + b.X * ((i - 1) * cw) + b.Z * (w + .25f) + up * (h - .4f - (j + .5f) * cw), b, new(cw, cw, .06f), on ? Bone : Black, .16f, Reach.Far, false, on ? .55f : 0); }
            q.Lamp(p + b.X * (-s * (w + .1f)) + b.Z * (w + .1f) + up * h * .42f, b, new(.16f, h * .6f, .12f), Bulb, 2.6f, Reach.Far); Crown(c, p + up * (h + tall + 3.5f * t), t, s);
        }
        // Two girders deep, with the chequered band between them on the side the race comes from.
        Furniture.Truss(c, l + up * h, r + up * h, tall, 2.2f * t, Rust, Reach.Far, 3.6f * t); float cell = tall * .5f; int n = (int)(hw * 2 / cell); float face = 1.1f * t + .25f;
        for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) { bool on = (i + j) % 2 == 0; q.Block(mid + b.X * ((i + .5f - n * .5f) * cell) + up * (h + (j + .5f) * cell) + b.Z * face, b, new(cell, cell, .08f), on ? Bone : Black, .22f, Reach.Far, false, on ? .42f : 0); }
        int place = c.Course.Place switch { Place.Works => 12, Place.Sump => 28, Place.Haul => 29, _ => 0 }; float board = 9.6f * t, bh = board * .45f; var o = mid + up * (h + tall + bh * .5f + .3f);
        q.Block(o + b.Z * .2f, b, new(board + .5f, bh + .5f, .35f), Steel, .5f, Reach.Far, true); q.SignBoard(o + b.Z * .42f, b, new(board, bh), place, .85f, false, Reach.Far); q.SignBoard(o - b.Z * .02f, new(-b.X, b.Y, -b.Z), new(board, bh), place, .5f, false, Reach.Far);
        foreach (float x in new[] { -.58f, .58f }) { q.Block(mid + b.X * (x * hw) + up * (h + tall + 1.35f * t) + b.Z * .2f, b, new(5.3f * t, 2.8f * t, .3f), Steel, .5f, Reach.Far); q.SignBoard(mid + b.X * (x * hw) + up * (h + tall + 1.35f * t) + b.Z * .4f, b, new(5 * t, 2.5f * t), first && x < 0 ? 23 : 22, 1, false, Reach.Far); }
        // Bulbs round the top edge and work lamps that throw light on the line.
        int bulbs = (int)(hw * 2 / (1.7f * t)); for (int i = 0; i <= bulbs; i++) q.Lamp(mid + b.X * ((i / (float)bulbs - .5f) * hw * 2) + up * (h - .25f) + b.Z * face, b, new(.26f * t, .26f * t, .2f), Bulb, 3.4f, Reach.Far);
        for (int i = -2; i <= 2; i++) { var p = mid + b.X * (i * hw * .36f) + up * (h - .55f); q.Block(p, b, new(1.5f * t, .4f, .9f), Black, .1f, Reach.Mid); q.Lamp(p - up * .24f, b, new(1.3f * t, .1f, .7f), Bulb, 5, Reach.Mid); q.Glow(p - up * .5f, 7 * t, Bulb, .34f, 0, 0, .004f, Reach.Far); }
        if (first) for (int i = 0; i < 5; i++) { var p = mid + b.X * ((i - 2) * 1.7f) + up * (h - 1.9f) + b.Z * .9f; q.Beam(p + up * 1.2f, p + up * 2, .12f, Steel); q.Block(p - b.Z * .3f, b, new(1.2f, 1.2f, .5f), Black, .1f); q.Lamp(p, b, new(.75f, .75f, .1f), new(1, .55f, .14f), 3); }
        if (ResourceLoader.Exists(Furniture.StencilFont)) c.Root.AddChild(new Label3D { Text = c.Course.Name, Font = GD.Load<Font>(Furniture.StencilFont), FontSize = 160, PixelSize = .0125f * t, Modulate = new(.98f, .90f, .74f), OutlineSize = 0, VisibilityRangeEnd = 700, Transform = new(b, o + up * (bh * .5f + 1.5f * t) + b.Z * .4f) });
        if (!wet) Paint(c, m.At(at)); RunIn(c, m, at, wet, last);
    }
    /// <summary>Five rows of squares on the deck, with a red edge before and after.</summary>
    static void Paint(WorldContext c, in TrackFrame f)
    {
        var b = Tilted(f); int n = (int)MathF.Round(f.Half * 2 / 1.7f); float w = f.Half * 2 / n;
        for (int i = 0; i < n; i++) for (int k = 0; k < 5; k++) { bool on = (i + k) % 2 == 0; c.Kit.Block(On(f, -f.Half + (i + .5f) * w, .012f) + b.Z * ((k - 2) * w), b, new(w, .03f, w), on ? Bone : Black, .30f, Reach.Mid, false, on ? .16f : 0, .5f); }
        foreach (float z in new[] { -3.05f, 3.05f }) c.Kit.Block(On(f, 0, .012f) + b.Z * (z * w), b, new(f.Half * 2, .03f, w * .5f), Red, .3f, Reach.Mid, false, .2f, .5f);
    }
    /// <summary>Lamps and pennants that close up toward the line, so the last seconds feel faster.</summary>
    static void RunIn(WorldContext c, Route m, float at, bool wet, bool last)
    {
        var q = c.Kit; var up = Vector3.Up; float gap = 9; int k = 0;
        for (float d = 12; d < (last ? 460 : 190); d += gap, gap *= last ? 1.10f : 1.16f, k++)
        {
            float s = at - d; if (m.Closed) s = MathX.Wrap(s, m.Length); else if (s < 0) break; var f = m.At(s); if ((f.Kind == SurfaceKind.Water) != wet || f.Kind == SurfaceKind.Gap) continue; var b = Upright(f);
            foreach (float sg in new[] { -1f, 1f })
            {
                var p = On(f, sg * (f.Half + (wet ? 5 : 1.6f + 7 * MathF.Abs(f.Right.Y)))); if (wet) p.Y = c.Sim.Water!.BaseY; if (!wet && (Corridor.Inside(c.Course, SpeedClass.Unlicensed, -1, p.N(), -.4f, out _) || !c.Roads.Clear(p.N(), .2f, p.Y - 1, p.Y + 8, .4f))) continue; float h = wet ? 11 : 7.2f, w = wet ? 3.4f : 2.1f;
                if (wet) q.Pipe(p - up * 6, p + up * 1.8f, 1.1f, k % 2 == 0 ? Red : Bone, .4f, Reach.Far, false, .2f, true); q.Beam(p - up * 2, p + up * h, wet ? .34f : .16f, Steel, .4f, Reach.Far);
                // Pennant: a tapering row of cloth cells, leaning with the wind.
                var fly = (b.X * sg * .55f + b.Z * .8f).Normalized(); var fb = new Basis(fly, up, fly.Cross(up)); for (int i = 0; i < 3; i++) { float y = h * .30f * (1 - i * .27f); q.Block(p + up * (h - h * .17f - i * .1f) + fly * ((i + .5f) * w * .36f), fb, new(w * .36f, y, .05f), (i + k) % 2 == 0 ? Bone : c.Course.Place == Place.Works ? Black : Red, .2f, Reach.Far, false, .30f); }
                var lamp = p + up * (h + .2f); q.Lamp(lamp, b, Vector3.One * (wet ? .7f : .34f), Bulb, 5, Reach.Far); q.Glow(lamp, wet ? 9 : 4.2f, Bulb, .55f, 0, 0, .0035f, Reach.Far);
            }
        }
    }
    static void Crown(WorldContext c, Vector3 p, float t, float s)
    {
        var q = c.Kit; var up = Vector3.Up; var place = c.Course.Place;
        if (place == Place.Works)
        {
            WorksField.Insulator(c, p, 2.6f * t, .6f * t, Reach.Far); q.Add(WorksField.Ring, q.Grime, new(Basis.Identity.Scaled(new(2.1f * t, 1.6f * t, 2.1f * t)), p + up * 3.1f * t), new(.28f, .29f, .24f), new(.1f, 0, .06f, .55f), Reach.Far); q.Glow(p + up * 3.2f * t, 13 * t, new(.62f, .66f, 1), 1, .6f, s > 0 ? .5f : 0, .008f, Reach.Far); return;
        }
        // An iron basket of fire. The Sump and the last race burn it too: it is what a finish is lit with here.
        q.Pipe(p - up * .3f, p + up * .5f * t, .9f * t, Steel, .8f, Reach.Far); q.Pipe(p + up * .5f * t, p + up * 1.3f * t, 1.35f * t, Rust, .9f, Reach.Far); q.Plume(p + up * 1.1f * t, 4.2f * t, 6.5f * t, 0, s * .3f + .5f, .10f); q.Glow(p + up * 3 * t, 15 * t, new(1, .52f, .17f), .9f, 0, 0, .010f, Reach.Far); q.Plume(p + up * 5 * t, 5 * t, 20 * t, 1, s * .2f + .4f, .7f, .4f);
    }
}
