using Godot;
using K = Sootline.Game.SumpKit;
namespace Sootline.Game;

/// <summary>The drowned oil field's parts. All original, all built from numbers. Origin sits at mean water level; +Y up.</summary>
public static class SumpModels
{
    static Color Dim(Color c, float f) => new(c.R * f, c.G * f, c.B * f, 0);

    /// <summary>Production rig. legs false leaves the deck to stand on course obstacles. Returns where flares burn.</summary>
    public static ArrayMesh Rig(float size, float deckY, bool legs, int seed, out Vector3[] flares)
    {
        var k = new K(); var r = new RandomNumberGenerator { Seed = (ulong)seed + 11 }; float w = size * .5f, d = size * .34f;
        if (legs)
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                {
                    var foot = new Vector3(sx * w * .82f, -14, sz * d * .8f); var top = new Vector3(sx * w * .72f, deckY, sz * d * .7f);
                    k.Tube(foot, top, size * .036f, size * .032f, 10, K.Concrete);
                    k.Tube(foot.Lerp(top, .32f), foot.Lerp(top, .36f), size * .043f, size * .043f, 10, K.Rust); k.Tube(foot.Lerp(top, .88f), top, size * .034f, size * .055f, 10, K.Concrete);
                }
        if (legs)
            foreach (var (a, b) in new[] { (new Vector3(-1, 0, -1), new Vector3(1, 0, -1)), (new(1, 0, -1), new(1, 0, 1)), (new(1, 0, 1), new(-1, 0, 1)), (new(-1, 0, 1), new(-1, 0, -1)) })
            {
                Vector3 P(Vector3 q, float t) => new(q.X * w * Mathf.Lerp(.79f, .73f, t), Mathf.Lerp(3, deckY - 2, t), q.Z * d * Mathf.Lerp(.77f, .71f, t));
                float b0 = size * .011f; k.Tube(P(a, 0), P(b, .55f), b0, b0, 6, K.Rust); k.Tube(P(b, 0), P(a, .55f), b0, b0, 6, K.Rust); k.Tube(P(a, .55f), P(b, .98f), b0, b0, 6, K.Rust); k.Tube(P(b, .55f), P(a, .98f), b0, b0, 6, K.Rust); k.Tube(P(a, .55f), P(b, .55f), b0, b0, 6, K.Rust);
            }
        // Two decks with girders showing underneath.
        k.Box(new(0, deckY + 1.1f, 0), new(size, 2.2f, d * 2), K.Concrete); float up = deckY + 7.6f;
        for (int i = -4; i <= 4; i++) k.Box(new(i * size * .115f, deckY - .7f, 0), new(.7f, 1.4f, d * 1.94f), K.Iron);
        for (int i = -1; i <= 1; i += 2) k.Box(new(0, deckY - .9f, i * d * .7f), new(size * .97f, 1.8f, .9f), K.Rust);
        k.Box(new(-size * .04f, up, 0), new(size * .88f, 1.3f, d * 1.8f), Dim(K.Concrete, .8f));
        for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2) k.Beam(new(-w * .84f + i * size * .125f, deckY + 2, s * d * .86f), new(-w * .84f + i * size * .125f, up, s * d * .86f), .55f, K.Rust);
        // Vessels and pipe runs between the decks.
        for (int i = 0; i < 9; i++) { float x = r.RandfRange(-w * .8f, w * .8f), z = r.RandfRange(-d * .7f, d * .7f), rad = r.RandfRange(.9f, 1.9f); k.Tube(new(x - 3, deckY + 2.4f + rad, z), new(x + 3, deckY + 2.4f + rad, z), rad, rad, 8, i % 3 == 0 ? K.Teal : K.Rust); }
        for (int i = 0; i < 6; i++) { float y = deckY + 2.8f + i % 3 * 1.1f; k.Tube(new(-w * .96f, y, (i < 3 ? -1 : 1) * d * .97f), new(w * .9f, y, (i < 3 ? -1 : 1) * d * .97f), .3f, .3f, 6, i % 2 == 0 ? K.Rust : K.Bone); }
        // Quarters block with lit panels, helideck on its roof.
        var q0 = new Vector3(-size * .27f, up + .6f, 0); float qh = size * .17f, qw = size * .3f, qd = d * 1.3f; k.Box(q0 + new Vector3(0, qh / 2, 0), new(qw, qh, qd), K.Concrete);
        for (int f = 1; f < 3; f++) k.Box(q0 + new Vector3(0, qh * f / 3, 0), new(qw + .8f, .35f, qd + .8f), K.Iron);
        var lamp = new Color(1f, .80f, .50f, 1f); var ws = new Vector2(qw * .10f, qh * .10f);
        k.Lights(q0 + new Vector3(0, qh * .5f, qd / 2 + .06f), Vector3.Right, Vector3.Up, 5, 3, qw * .18f, qh * .30f, ws, lamp, seed); k.Lights(q0 + new Vector3(0, qh * .5f, -qd / 2 - .06f), Vector3.Left, Vector3.Up, 5, 3, qw * .18f, qh * .30f, ws, lamp, seed + 1);
        k.Lights(q0 + new Vector3(-qw / 2 - .06f, qh * .5f, 0), Vector3.Back, Vector3.Up, 4, 3, qd * .22f, qh * .30f, ws, lamp, seed + 2); k.Lights(q0 + new Vector3(qw / 2 + .06f, qh * .5f, 0), Vector3.Forward, Vector3.Up, 4, 3, qd * .22f, qh * .30f, ws, lamp, seed + 3);
        k.Tube(q0 + new Vector3(-qw * .2f, qh + 1.6f, 0), q0 + new Vector3(-qw * .2f, qh + 2.2f, 0), qw * .52f, qw * .52f, 16, K.Iron); for (int i = 0; i < 4; i++) k.Beam(q0 + new Vector3(-qw * .2f, qh, 0), q0 + new Vector3(-qw * .2f, qh + 1.6f, 0) + new Vector3(Mathf.Cos(i * 1.57f), 0, Mathf.Sin(i * 1.57f)) * qw * .4f, .4f, K.Rust);
        // Machinery blocks and stacks.
        k.Box(new(size * .2f, up + size * .05f, d * .45f), new(size * .26f, size * .09f, d * .7f), K.Rust); k.Box(new(size * .33f, up + size * .035f, -d * .4f), new(size * .16f, size * .06f, d * .8f), K.Teal);
        k.Lights(new(size * .2f, up + size * .05f, d * .8f + .05f), Vector3.Right, Vector3.Up, 3, 1, size * .08f, 1, new(size * .03f, size * .022f), lamp, seed + 4);
        for (int i = 0; i < 3; i++) k.Tube(new(size * (.13f + i * .06f), up, d * .5f), new(size * (.13f + i * .06f), up + size * .17f + i, d * .5f), 1f, .8f, 8, K.Iron);
        // Derrick
        var f0 = new Vector3(size * .06f, up + .6f, -d * .12f); float th = size * .62f; k.Lattice(f0, f0 + Vector3.Up * th, size * .15f, size * .035f, 8, size * .0052f, K.Rust);
        k.Box(f0 + Vector3.Up * th, new(size * .05f, 1.2f, size * .05f), K.Iron); k.Box(f0 + Vector3.Up * (th + 1.6f), new(1.1f, 1.1f, 1.1f), K.RedLamp); k.Box(f0 + new Vector3(0, 2.4f, 0), new(size * .13f, 4.4f, size * .13f), K.Iron);
        // Deck crane
        var c0 = new Vector3(size * .40f, up, d * .55f); k.Tube(c0, c0 + Vector3.Up * size * .14f, 1.5f, 1.3f, 8, K.Yellow); var ct = c0 + Vector3.Up * size * .14f; k.Box(ct, new(4, 3, 4), K.Yellow); var tip = ct + new Vector3(size * .10f, size * .20f, size * .30f); k.Lattice(ct, tip, 1.9f, .8f, 9, .2f, K.Yellow); k.Beam(tip, tip + Vector3.Down * size * .17f, .12f, K.Black);
        for (int s = -1; s <= 1; s += 2) { k.Rail(new(-w, deckY + 2.2f, s * d), new(w, deckY + 2.2f, s * d), 1.3f, K.Yellow); k.Rail(new(s * w, deckY + 2.2f, -d), new(s * w, deckY + 2.2f, d), 1.3f, K.Yellow); k.Box(new(s * w, deckY + 1, d), new(1.2f, 1.2f, 1.2f), K.RedLamp); k.Box(new(s * w, deckY + 1, -d), new(1.2f, 1.2f, 1.2f), K.RedLamp); }
        // Underdeck floodlights give the course below something to race through.
        for (int i = -2; i <= 2; i++) k.Box(new(i * size * .18f, deckY - 1.7f, 0), new(2.2f, .4f, 1f), K.Lamp);
        // Flare boom
        var b0f = new Vector3(w * .92f, up, 0); var bt = b0f + new Vector3(size * .46f, size * .30f, size * .06f); k.Lattice(b0f, bt, size * .05f, size * .018f, 9, size * .0045f, K.Rust); k.Tube(b0f, bt, .45f, .45f, 6, K.Iron); k.Tube(bt, bt + new Vector3(.4f, 2.6f, 0), .7f, 1f, 8, K.Black); k.Beam(b0f + Vector3.Up * size * .2f, bt.Lerp(b0f, .3f), .18f, K.Iron); k.Beam(b0f, b0f + Vector3.Up * size * .2f, .7f, K.Iron);
        flares = [bt + new Vector3(.4f, 2.6f, 0)]; return k.Build();
    }

    /// <summary>Dead tanker, bow toward -Z. It lists and has settled by the stern.</summary>
    public static ArrayMesh Tanker(float len, int seed)
    {
        var k = new K(); float beam = len * .085f, deck = len * .068f, keel = -len * .05f; const int N = 22;
        k.At = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(seed % 2 == 0 ? 9 : -12)) * new Basis(Vector3.Right, Mathf.DegToRad(3.2f)), new(0, len * .008f, 0));
        // Loft: half-beam at keel, waterline and deck for each station.
        (float z, float a, float b, float c, float y)[] st = new (float, float, float, float, float)[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N, bow = Mathf.SmoothStep(0, .22f, t), stern = 1 - Mathf.SmoothStep(.88f, 1f, t) * .45f; float sheer = deck + len * .022f * Mathf.Pow(1 - Mathf.Min(1, t * 4), 2);
            st[i] = (-len / 2 + t * len, beam * bow * stern * .86f, beam * Mathf.Pow(bow, .8f) * stern, beam * Mathf.Max(.12f, Mathf.Pow(bow, .55f)) * (1 - Mathf.SmoothStep(.92f, 1f, t) * .25f), sheer);
        }
        for (int i = 0; i < N; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                var p = st[i]; var q = st[i + 1]; float rake = i == 0 ? len * .03f : 0; float wl = len * .018f;
                Vector3 a0 = new(s * p.a, keel, p.z + rake), a1 = new(s * p.b, wl, p.z + rake * .5f), a2 = new(s * p.c, p.y, p.z), b0 = new(s * q.a, keel, q.z), b1 = new(s * q.b, wl, q.z), b2 = new(s * q.c, q.y, q.z);
                bool hole = s > 0 && i is 9 or 10; var low = K.HullRed; var top = i % 5 == 0 ? Dim(K.Iron, .8f) : K.Iron;
                if (s > 0) { k.QuadR(a1, b1, b0, a0, low); if (!hole) k.QuadR(a2, b2, b1, a1, top); else k.QuadR(a1.Lerp(a2, .45f), b1.Lerp(b2, .3f), b1, a1, K.Rust); }
                else { k.QuadR(b1, a1, a0, b0, low); k.QuadR(b2, a2, a1, b1, top); }
                k.Beam(a2 + Vector3.Up * .5f, b2 + Vector3.Up * .5f, .5f, K.Rust, 1f);
                // Draught marks and plate seams catch the eye at speed.
                if (i % 3 == 0) k.Beam(a1 * new Vector3(1.005f, 1, 1), a2 * new Vector3(1.005f, 1, 1), .35f, K.Rust);
            }
        for (int i = 0; i < N; i++) { var p = st[i]; var q = st[i + 1]; if (i is 9 or 10) { k.QuadR(new(-p.c, p.y, p.z), new(-q.c, q.y, q.z), new(0, q.y - 1, q.z), new(0, p.y - 1, p.z), K.Rust); continue; } k.QuadR(new(-p.c, p.y, p.z), new(-q.c, q.y, q.z), new(q.c, q.y, q.z), new(p.c, p.y, p.z), Dim(K.HullRed, .8f)); }
        { var p = st[N]; k.QuadR(new(-p.c, p.y, p.z), new(-p.a, keel, p.z), new(p.a, keel, p.z), new(p.c, p.y, p.z), K.Iron); }
        // Bridge block, funnel, masts, deck pipes.
        float bz = len * .37f, bw = beam * 1.7f, bh = len * .115f; k.Box(new(0, deck + bh * .3f, bz), new(bw, bh * .6f, len * .11f), K.Bone); k.Box(new(0, deck + bh * .78f, bz - len * .012f), new(bw * .8f, bh * .36f, len * .07f), K.Bone); k.Box(new(0, deck + bh * .98f, bz - len * .02f), new(bw * 1.25f, bh * .09f, len * .045f), K.Bone);
        for (int f = 0; f < 3; f++) k.Lights(new(0, deck + bh * (.14f + f * .18f), bz - len * .055f - .05f), Vector3.Left, Vector3.Up, 9, 1, bw * .1f, 1, new(bw * .05f, bh * .07f), new(1f, .75f, .42f, .7f), seed + f, .16f);
        k.Lights(new(0, deck + bh * .84f, bz - len * .047f - .05f), Vector3.Left, Vector3.Up, 11, 1, bw * .068f, 1, new(bw * .055f, bh * .11f), K.Lamp, seed, 0);
        k.Tube(new(0, deck + bh * .5f, bz + len * .035f), new(0, deck + bh * 1.5f, bz + len * .045f), len * .017f, len * .015f, 10, K.HullRed); k.Tube(new(0, deck + bh * 1.28f, bz + len * .043f), new(0, deck + bh * 1.4f, bz + len * .044f), len * .0172f, len * .0168f, 10, K.Bone);
        for (int i = 0; i < 3; i++)
        {
            float z = -len * .3f + i * len * .2f; var foot = new Vector3(0, deck, z); float mh = len * .12f; k.Tube(foot, foot + new Vector3(i - 1, mh, 0), .7f, .45f, 6, K.Rust);
            for (int s = -1; s <= 1; s += 2) k.Beam(foot + Vector3.Up * 3, foot + new Vector3(s * beam * 1.3f, mh * (.62f + .2f * ((seed + i) % 3)), s * len * .05f), .55f, K.Rust); k.Beam(foot + Vector3.Up * mh * .9f, foot + new Vector3(beam * 1.1f, mh * .5f, len * .04f), .1f, K.Black);
        }
        for (int i = -2; i <= 2; i++) k.Tube(new(i * beam * .22f, deck + 1.2f, -len * .36f), new(i * beam * .22f, deck + 1.2f, bz - len * .06f), .45f, .45f, 6, i % 2 == 0 ? K.Rust : K.Teal);
        for (int i = 0; i < 6; i++) k.Box(new(0, deck + .7f, -len * .33f + i * len * .11f), new(beam * 1.5f, 1.2f, 1.6f), K.Rust);
        k.Box(new(0, deck + len * .03f, -len * .47f), new(1.3f, 1.3f, 1.3f), K.RedLamp); k.Beam(new(0, deck, -len * .47f), new(0, deck + len * .03f, -len * .47f), .4f, K.Iron);
        return k.Build();
    }

    /// <summary>Harbour crane leaning out of the water. size is its height.</summary>
    public static ArrayMesh Crane(float size, int seed)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(8 + seed % 3 * 5)) * new Basis(Vector3.Right, Mathf.DegToRad(-4)), new(0, -4, 0)) }; float h = size * .62f;
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) k.Beam(new(x * size * .16f, -6, z * size * .16f), new(x * size * .06f, h * .5f, z * size * .06f), size * .028f, K.Rust);
        for (int i = 0; i < 4; i++) { float a = i * 1.571f + .785f, b = a + 1.571f; Vector3 P(float g, float t) => new(Mathf.Cos(g) * size * Mathf.Lerp(.2f, .09f, t), Mathf.Lerp(2, h * .48f, t), Mathf.Sin(g) * size * Mathf.Lerp(.2f, .09f, t)); k.Beam(P(a, .05f), P(b, .6f), size * .011f, K.Rust); k.Beam(P(a, .6f), P(b, .6f), size * .013f, K.Rust); }
        k.Lattice(new(0, h * .5f, 0), new(0, h, 0), size * .11f, size * .10f, 4, size * .009f, K.Yellow); k.Box(new(0, h + size * .03f, 0), new(size * .16f, size * .08f, size * .2f), K.Yellow); k.Box(new(0, h + size * .035f, size * .19f), new(size * .13f, size * .09f, size * .12f), K.Concrete);
        k.Lights(new(size * .081f, h + size * .035f, -size * .03f), Vector3.Forward, Vector3.Up, 2, 1, size * .06f, 1, new(size * .04f, size * .035f), K.Lamp, seed, 0);
        var j0 = new Vector3(0, h + size * .05f, -size * .08f); var j1 = j0 + new Vector3(0, size * (.18f + seed % 2 * .22f), -size * .75f); k.Lattice(j0, j1, size * .05f, size * .02f, 12, size * .006f, K.Yellow);
        var mast = new Vector3(0, h + size * .3f, size * .03f); k.Beam(new(0, h, 0), mast, size * .02f, K.Rust); k.Beam(mast, j1, size * .005f, K.Black); k.Beam(mast, new(0, h + size * .06f, size * .22f), size * .005f, K.Black); k.Beam(j1, j1 + new Vector3(-size * .05f, -size * .42f, 0), size * .004f, K.Black); k.Box(j1 + new Vector3(-size * .05f, -size * .44f, 0), new(1.4f, 2, 1.4f), K.Yellow); k.Box(j1 + Vector3.Up, new(1f, 1f, 1f), K.RedLamp);
        return k.Build();
    }

    /// <summary>Nodding pump, half sunk and stopped mid stroke. size is its height above water.</summary>
    public static ArrayMesh PumpJack(float size, int seed)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(seed % 2 * 7 - 3)) * new Basis(Vector3.Back, Mathf.DegToRad(5 - seed % 3 * 5)), new(0, -1, 0)) }; float s = size; var top = new Vector3(0, s * .72f, 0);
        for (int x = -1; x <= 1; x += 2) { k.Beam(new(x * s * .16f, -s * .3f, -s * .2f), top, s * .055f, K.Rust); k.Beam(new(x * s * .16f, -s * .3f, s * .25f), top, s * .055f, K.Rust); k.Beam(new(x * s * .13f, s * .2f, -s * .13f), new(x * s * .13f, s * .2f, s * .16f), s * .035f, K.Rust); }
        var tilt = new Basis(Vector3.Right, Mathf.DegToRad(12 - seed % 4 * 9)); var at = k.At; k.At = at * new Transform3D(tilt, top); k.Box(new(0, s * .04f, 0), new(s * .1f, s * .13f, s * 1.25f), K.Yellow);
        for (int i = 0; i < 6; i++) { float a = -.75f + i * .25f, b = a + .25f; Vector3 P(float g, float r) => new(0, Mathf.Sin(g) * r + s * .02f, -s * .32f - Mathf.Cos(g) * r); k.BoxAt(new Transform3D(Basis.LookingAt(P(b, 1) - P(a, 1), Vector3.Right), (P(a, s * .38f) + P(b, s * .38f)) * .5f), new(s * .15f, s * .13f, s * .115f), K.HullRed); }
        k.Beam(new(s * .05f, 0, s * .58f), new(s * .1f, -s * .5f, s * .42f), s * .035f, K.Iron); k.Beam(new(-s * .05f, 0, s * .58f), new(-s * .1f, -s * .5f, s * .42f), s * .035f, K.Iron); k.At = at;
        k.Box(new(s * .14f, s * .2f, s * .46f), new(s * .07f, s * .42f, s * .2f), K.Rust); k.Box(new(-s * .14f, s * .2f, s * .46f), new(s * .07f, s * .42f, s * .2f), K.Rust); k.Box(new(0, s * .06f, s * .66f), new(s * .32f, s * .2f, s * .36f), K.Teal); k.Beam(new(0, -s * .2f, -s * .72f), new(0, s * .42f, -s * .72f), s * .03f, K.Bone); k.Tube(new(0, -s * .3f, -s * .72f), new(0, s * .1f, -s * .72f), s * .06f, s * .06f, 8, K.Iron);
        k.Box(new(0, s * .84f, 0), new(s * .06f, s * .06f, s * .06f), K.RedLamp); return k.Build();
    }

    /// <summary>Floating-roof storage tank, tilted and flooded. size is its diameter.</summary>
    public static ArrayMesh Tank(float size, int seed)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(6 + seed % 3 * 3)), new(0, -size * .1f, 0)) }; float r = size * .5f, h = size * .62f; k.Tube(new(0, -size * .3f, 0), new(0, h, 0), r, r, 28, K.Concrete, false); k.Tube(new(0, h * .99f, 0), new(0, h * 1.14f, 0), r, r * .12f, 28, K.Rust);
        for (int i = 1; i < 5; i++) k.Tube(new(0, h * i / 5, 0), new(0, h * i / 5 + .35f, 0), r + .18f, r + .18f, 28, i == 4 ? K.Yellow : K.Rust);
        for (int i = 0; i < 20; i++) { float a = i * .11f + seed, b = a + .11f; k.Beam(new(Mathf.Cos(a) * (r + .8f), h * i / 20, Mathf.Sin(a) * (r + .8f)), new(Mathf.Cos(b) * (r + .8f), h * (i + 1) / 20, Mathf.Sin(b) * (r + .8f)), 1.3f, K.Iron, .2f); }
        for (int i = 0; i < 24; i++) { float a = i * Mathf.Tau / 24, b = a + Mathf.Tau / 24; Vector3 P(float g, float y) => new(Mathf.Cos(g) * r, h + y, Mathf.Sin(g) * r); if ((i + seed) % 7 == 0) continue; k.Beam(P(a, 1.3f), P(b, 1.3f), .12f, K.Yellow); k.Beam(P(a, 0), P(a, 1.3f), .1f, K.Yellow); }
        return k.Build();
    }

    // ---- solid things on the course. Each fills its collision cylinder and wears a warning band and lamp.
    static void Warn(K k, float r, float y, float h, int sides = 14) { for (int i = 0; i < 4; i++) k.Tube(new(0, y + h * i / 4, 0), new(0, y + h * (i + 1) / 4, 0), r, r, sides, i % 2 == 0 ? K.Yellow : K.Black, false); }
    public static ArrayMesh RigLeg(float r, float h)
    {
        var k = new K(); k.Tube(new(0, -14, 0), new(0, h, 0), r, r * .94f, 16, K.Concrete); Warn(k, r * 1.03f, 3.2f, 5); k.Tube(new(0, 11, 0), new(0, 12.4f, 0), r * 1.16f, r * 1.16f, 16, K.Rust); k.Tube(new(0, h * .9f, 0), new(0, h, 0), r, r * 1.6f, 16, K.Concrete);
        for (int i = 0; i < 4; i++) { float a = i * 1.571f; k.Box(new(Mathf.Cos(a) * r * 1.2f, 11.7f, Mathf.Sin(a) * r * 1.2f), new(.9f, .9f, .9f), K.RedLamp); } k.Beam(new(r * 1.05f, 0, .5f), new(r * 1.05f, h, .5f), .12f, K.Iron); k.Beam(new(r * 1.05f, 0, -.5f), new(r * 1.05f, h, -.5f), .12f, K.Iron); return k.Build();
    }
    public static ArrayMesh Pile(float r, float h, int seed)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(seed % 5 - 2)), Vector3.Zero) }; k.Tube(new(0, -12, 0), new(0, h, 0), r, r * .95f, 10, K.Rust); Warn(k, r * 1.06f, h - 3.2f, 2.4f, 10); k.Tube(new(0, h, 0), new(0, h + .7f, 0), r * 1.2f, r * .5f, 10, K.Iron); k.Box(new(0, h + 1.2f, 0), new(.9f, .9f, .9f), K.RedLamp); return k.Build();
    }
    /// <summary>Snapped-off hull section standing on end, ribs bare.</summary>
    public static ArrayMesh HullStump(float r, float h, int seed)
    {
        var k = new K(); const int N = 18; float Top(int i) => h * (.72f + .28f * Mathf.Sin(i * 1.9f + seed) * Mathf.Sin(i * .7f + seed * 2));
        for (int i = 0; i < N; i++)
        {
            float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; Vector3 P(float g, float y, float f = 1) => new(Mathf.Cos(g) * r * f, y, Mathf.Sin(g) * r * f); float ta = Top(i), tb = Top((i + 1) % N); var c = i % 6 == 0 ? K.Rust : K.HullRed;
            k.QuadR(P(a, 3.6f), P(b, 3.6f), P(b, -10), P(a, -10), K.HullRed); k.QuadR(P(a, ta), P(b, tb), P(b, 3.6f), P(a, 3.6f), i % 5 < 3 ? K.Iron : c); k.QuadR(P(b, tb, .93f), P(a, ta, .93f), P(a, -4, .93f), P(b, -4, .93f), K.Rust); k.QuadR(P(a, ta, .93f), P(b, tb, .93f), P(b, tb), P(a, ta), K.Rust); k.Beam(P(a, -2, 1.01f), P(a, ta + (i % 3 == 0 ? 2.4f : 0), 1.01f), .4f, K.Rust);
        }
        Warn(k, r * 1.02f, 4.2f, 2.4f, N); k.Box(new(0, h * .5f, 0), new(r * 1.7f, .5f, .5f), K.Rust); k.Box(new(0, h * .5f, 0), new(.5f, .5f, r * 1.7f), K.Rust); k.Beam(Vector3.Zero, new(0, h + 2, 0), .5f, K.Iron); k.Box(new(0, h + 2.4f, 0), new(1.2f, 1.2f, 1.2f), K.RedLamp); return k.Build();
    }
    /// <summary>Capsized barge with its wheelhouse out of the water.</summary>
    public static ArrayMesh Wreck(float r, float h, int seed)
    {
        var k = new K { At = new Transform3D(new Basis(Vector3.Up, seed * 1.3f) * new Basis(Vector3.Back, Mathf.DegToRad(16)) * new Basis(Vector3.Right, Mathf.DegToRad(-9)), new(0, 0, 0)) }; k.Box(new(0, h * .05f, 0), new(r * 1.35f, h * .6f, r * 1.75f), K.HullRed); k.Box(new(0, h * .37f, 0), new(r * 1.4f, h * .09f, r * 1.8f), K.Rust); k.Box(new(0, h * .62f, r * .35f), new(r * .85f, h * .5f, r * .6f), K.Bone); k.Box(new(0, h * .9f, r * .35f), new(r, h * .07f, r * .75f), K.Iron);
        k.Lights(new(0, h * .7f, r * .05f - .04f), Vector3.Left, Vector3.Up, 3, 1, r * .26f, 1, new(r * .18f, h * .14f), K.Lamp, seed, .4f); for (int i = 0; i < 4; i++) k.Box(new((i % 2 - .5f) * r * .7f, h * .5f, -r * .3f - i / 2 * r * .32f), new(r * .32f, h * .2f, r * .27f), i % 2 == 0 ? K.Teal : K.Rust); k.Beam(new(0, h * .4f, r * .35f), new(0, h * 1.5f, r * .35f), .35f, K.Iron); k.Box(new(0, h * 1.52f, r * .35f), new(1, 1, 1), K.RedLamp);
        k.At = Transform3D.Identity; Warn(k, r * .98f, .2f, 1.5f); return k.Build();
    }

    // ---- floating marks. Left is a flat-topped red can, right is a pointed green cone, so shape alone tells them apart.
    public static readonly Color Port = new(.62f, .06f, .025f, 0), Starboard = new(.13f, .42f, .20f, 0), PortLamp = new(1f, .13f, .04f, 1), StarLamp = new(.45f, 1f, .55f, 1);
    public static ArrayMesh GateBuoy(bool left)
    {
        var k = new K(); var c = left ? Port : Starboard; var l = left ? PortLamp : StarLamp; k.Tube(new(0, -1.2f, 0), new(0, .5f, 0), 1.9f, 2.3f, 14, K.Black); k.Tube(new(0, .5f, 0), new(0, .95f, 0), 2.3f, 2f, 14, K.Rust);
        if (left)
        {
            for (int i = 0; i < 3; i++) k.Tube(new(0, .95f + i * 1.7f, 0), new(0, 2.65f + i * 1.7f, 0), 1.55f, 1.55f, 14, i == 1 ? K.Bone : c); k.Tube(new(0, 6.05f, 0), new(0, 6.4f, 0), 2f, 2f, 14, c); k.Box(new(0, 7.2f, 0), new(2.6f, 1.2f, 2.6f), l);
        }
        else { k.Tube(new(0, .95f, 0), new(0, 2.8f, 0), 1.9f, 1.36f, 14, c); k.Tube(new(0, 2.8f, 0), new(0, 4.4f, 0), 1.36f, .88f, 14, K.Bone); k.Tube(new(0, 4.4f, 0), new(0, 7f, 0), .88f, .1f, 14, c); k.Tube(new(0, 6.6f, 0), new(0, 8.6f, 0), 1.35f, .05f, 4, l); }
        return k.Build();
    }
    /// <summary>Small lit mark along the edge of the course.</summary>
    public static ArrayMesh EdgeBuoy(bool left)
    {
        var k = new K(); k.Tube(new(0, -.7f, 0), new(0, .35f, 0), 1f, 1.15f, 10, K.Black); var c = left ? Port : Starboard; if (left) k.Tube(new(0, .35f, 0), new(0, 2.1f, 0), .6f, .6f, 8, c); else k.Tube(new(0, .35f, 0), new(0, 2.3f, 0), .85f, .15f, 8, c);
        k.Beam(new(0, 2, 0), new(0, 3, 0), .14f, K.Iron); k.Box(new(0, 3.2f, 0), new(.55f, .55f, .55f), left ? PortLamp : StarLamp); return k.Build();
    }
    /// <summary>Amber means a turn-off, on water as on land. Small lit mark along the edge of an alternate route.</summary>
    public static readonly Color Amber = new(.62f, .33f, .03f, 0), AmberLamp = new(1f, .55f, .10f, 1);
    public static ArrayMesh TurnBuoy()
    {
        var k = new K(); k.Tube(new(0, -.7f, 0), new(0, .35f, 0), 1f, 1.15f, 10, K.Black); k.Tube(new(0, .35f, 0), new(0, 2.4f, 0), .3f, .3f, 8, Amber); k.Box(new(0, 2.7f, 0), new(1.1f, .5f, 1.1f), Amber); k.Beam(new(0, 2.9f, 0), new(0, 3.3f, 0), .14f, K.Iron); k.Box(new(0, 3.5f, 0), new(.55f, .55f, .55f), AmberLamp); return k.Build();
    }
    /// <summary>Floating gantry over the mouth of an alternate route: two lit posts and three lit arrows that point the way in. side is 1 for right.</summary>
    public static ArrayMesh TurnGantry(float half, float side)
    {
        var k = new K(); const float h = 11; foreach (float x in new[] { -half, half })
        {
            k.Tube(new(x, -3, 0), new(x, 1.1f, 0), 2.1f, 2.1f, 12, K.Black); for (int i = 0; i < 5; i++) k.Tube(new(x, 1.1f + i * 2, 0), new(x, 3.1f + i * 2, 0), .75f, .75f, 10, i % 2 == 0 ? Amber : K.Black);
            k.Box(new(x, 6, .85f), new(.3f, 8, .2f), AmberLamp); k.Box(new(x, h + 1.2f, 0), new(1.3f, 1.3f, 1.3f), AmberLamp);
        }
        k.Beam(new(-half, h, 0), new(half, h, 0), .9f, K.Iron); k.Beam(new(-half, h - 1.6f, 0), new(half, h - 1.6f, 0), .4f, K.Iron);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 P(float a, float b) => new(i * 3.6f + side * a, h + 2.6f + b, .2f); void Face(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { k.Quad(a, b, d, e, AmberLamp); k.Quad(e, d, b, a, AmberLamp); }
            Face(P(-1.2f, 1.7f), P(.1f, 1.7f), P(1.5f, 0), P(.2f, 0)); Face(P(.2f, 0), P(1.5f, 0), P(.1f, -1.7f), P(-1.2f, -1.7f));
        }
        return k.Build();
    }
    /// <summary>Sign above the next gate, flat and facing +Z. Left: one solid block arrow. Right: a hollow double arrow. Both point into the gap.</summary>
    public static ArrayMesh NextSign(bool left)
    {
        var k = new K(); float s = left ? 1 : -1; var c = left ? PortLamp : StarLamp; void Chevron(float x, float w, float t) { Vector3 P(float a, float b) => new(s * (x + a), b, 0); void Face(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { k.Quad(a, b, d, e, c); k.Quad(e, d, b, a, c); } Face(P(0, w), P(t, w), P(t + w, 0), P(w, 0)); Face(P(w, 0), P(t + w, 0), P(t, -w), P(0, -w)); }
        if (left) { Chevron(-1.2f, 1.7f, 1.7f); } else { Chevron(-1.9f, 1.7f, .62f); Chevron(-.5f, 1.7f, .62f); } return k.Build();
    }
}
