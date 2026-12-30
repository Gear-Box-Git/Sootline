using System.Runtime.CompilerServices;
using Godot;
namespace Sootline.Game;

/// <summary>
/// One draw call holding a fixed number of instances. The buffer is allocated once and sent to the GPU only when it changed.
/// Pool batches write each instance once and reuse the oldest slot; live batches are cleared and refilled every frame.
/// </summary>
public sealed class FxBatch
{
    const int Stride = 20;
    public MultiMeshInstance3D Node { get; }
    public ShaderMaterial Material { get; }
    public readonly int Capacity;
    readonly float[] _buf; readonly MultiMesh _mm; readonly bool _live;
    int _next, _count, _shown = -1; bool _dirty; float _aliveUntil = -1;

    public FxBatch(string name, string shader, Mesh mesh, int capacity, bool live, int priority = 0)
    {
        Capacity = capacity; _live = live; _buf = new float[capacity * Stride];
        Material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader"), RenderPriority = priority };
        // Positions are decided in the shader, so culling is told to look at the whole course.
        _mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = capacity, CustomAabb = new(-1e5f, -1e4f, -1e5f, 2e5f, 2e4f, 2e5f) };
        Node = new MultiMeshInstance3D { Name = name, Multimesh = _mm, MaterialOverride = Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false };
    }
    public int Count => _live ? _count : _shown;
    public void Clear() { _count = 0; _dirty = true; }

    /// <summary>Next slot to fill, 20 floats: three transform rows, colour, custom. until is when it dies (pool batches).</summary>
    public Span<float> Next(float until = 0)
    {
        int i;
        if (_live) { if (_count >= Capacity) return _buf.AsSpan((Capacity - 1) * Stride, Stride); i = _count++; }
        else { i = _next; _next = (_next + 1) % Capacity; _count = Math.Max(_count, i + 1); if (until > _aliveUntil) _aliveUntil = until; }
        _dirty = true; return _buf.AsSpan(i * Stride, Stride);
    }
    public void Add(in Transform3D t, Color c, Color custom) => Write(Next(), t, c, custom);
    public static void Write(Span<float> b, in Transform3D t, Color c, Color u)
    {
        var x = t.Basis.X; var y = t.Basis.Y; var z = t.Basis.Z; var o = t.Origin;
        b[0] = x.X; b[1] = y.X; b[2] = z.X; b[3] = o.X; b[4] = x.Y; b[5] = y.Y; b[6] = z.Y; b[7] = o.Y; b[8] = x.Z; b[9] = y.Z; b[10] = z.Z; b[11] = o.Z;
        b[12] = c.R; b[13] = c.G; b[14] = c.B; b[15] = c.A; b[16] = u.R; b[17] = u.G; b[18] = u.B; b[19] = u.A;
    }
    /// <summary>Sends changes and hides the batch when nothing is alive, which saves its draw call in every view.</summary>
    public void Flush(float now)
    {
        bool on = _live ? _count > 0 : now < _aliveUntil;
        if (Node.Visible != on) Node.Visible = on;
        if (!on) { if (!_live) { _next = 0; if (_count > 0) { Array.Clear(_buf, 0, _count * Stride); _count = 0; _dirty = true; } } return; }
        if (_count != _shown) _mm.VisibleInstanceCount = _shown = _count;
        if (_dirty) { RenderingServer.MultimeshSetBuffer(_mm.GetRid(), new ReadOnlySpan<float>(_buf)); _dirty = false; }
    }
}

/// <summary>Meshes and textures the effects are built from. All made here at load time.</summary>
public static class FxAssets
{
    static ImageTexture? _noise; static ArrayMesh? _quad;
    public static ArrayMesh Quad => _quad ??= Grid(1);
    /// <summary>A strip of n segments along UV.x, lying in X/Z from -1 to 1.</summary>
    public static ArrayMesh Grid(int n)
    {
        var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var ix = new int[n * 6];
        for (int i = 0; i <= n; i++) for (int k = 0; k < 2; k++) { uv[i * 2 + k] = new(i / (float)n, k); v[i * 2 + k] = new(i * 2f / n - 1, 0, k * 2 - 1); }
        for (int i = 0; i < n; i++) { int a = i * 2, j = i * 6; ix[j] = a; ix[j + 1] = a + 1; ix[j + 2] = a + 2; ix[j + 3] = a + 2; ix[j + 4] = a + 1; ix[j + 5] = a + 3; }
        return Make(v, null, uv, null, ix);
    }
    public static ArrayMesh Make(Vector3[] v, Vector3[]? n, Vector2[]? uv, Color[]? c, int[]? ix)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = v; if (n != null) a[(int)Mesh.ArrayType.Normal] = n; if (uv != null) a[(int)Mesh.ArrayType.TexUV] = uv;
        if (c != null) a[(int)Mesh.ArrayType.Color] = c; if (ix != null) a[(int)Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    /// <summary>Bent wedge of sheet metal with hard edges.</summary>
    public static ArrayMesh Shard()
    {
        Vector3[] p = [new(-.5f, -.08f, -.4f), new(.45f, .02f, -.5f), new(.5f, .16f, .35f), new(-.35f, -.02f, .5f), new(-.42f, .06f, -.35f), new(.38f, .16f, -.42f), new(.4f, .3f, .3f), new(-.3f, .12f, .42f)];
        int[] f = [0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 5, 1, 0, 4, 5, 1, 6, 2, 1, 5, 6, 2, 7, 3, 2, 6, 7, 3, 4, 0, 3, 7, 4];
        return Flat(p, f, null);
    }
    static ArrayMesh Flat(Vector3[] p, int[] f, Color[]? c)
    {
        var v = new Vector3[f.Length]; var n = new Vector3[f.Length]; var col = c == null ? null : new Color[f.Length];
        for (int i = 0; i < f.Length; i += 3)
        {
            var nn = (p[f[i + 1]] - p[f[i]]).Cross(p[f[i + 2]] - p[f[i]]).Normalized();
            for (int k = 0; k < 3; k++) { v[i + k] = p[f[i + k]]; n[i + k] = nn; if (col != null) col[i + k] = c![f[i]]; }
        }
        return Make(v, n, null, col, null);
    }
    /// <summary>Slug: a long straight canister, four square fins, a hot band. Hound: a fat snub body, cage of hooked fins and a lit eye.</summary>
    public static ArrayMesh Rocket(bool hound)
    {
        var p = new List<Vector3>(); var f = new List<int>(); var c = new List<Color>();
        Color steel = new(.13f, .12f, .11f, 0), bone = new(.62f, .53f, .38f, 0), red = new(.35f, .05f, .03f, 0), hot = new(1, 1, 1, 1);
        // z, radius, colour of the band that starts here
        (float z, float r, Color c)[] prof = hound
            ? [(-1.05f, .10f, hot), (-.98f, .26f, steel), (-.72f, .44f, red), (-.1f, .50f, steel), (.05f, .50f, hot), (.13f, .50f, steel), (.75f, .36f, steel), (.95f, .42f, hot), (.96f, .02f, hot)]
            : [(-1.75f, .02f, hot), (-1.35f, .17f, bone), (-.7f, .24f, hot), (-.55f, .24f, steel), (.7f, .24f, bone), (1.0f, .24f, steel), (1.2f, .19f, steel), (1.35f, .26f, hot), (1.36f, .02f, hot)];
        const int S = 8;
        for (int i = 0; i < prof.Length - 1; i++) for (int k = 0; k < S; k++)
            {
                Vector3 P(int a, int b) { float t = b * Mathf.Tau / S; return new(Mathf.Cos(t) * prof[a].r, Mathf.Sin(t) * prof[a].r, prof[a].z); }
                Tri(P(i, k), P(i + 1, k), P(i + 1, k + 1), prof[i].c); Tri(P(i, k), P(i + 1, k + 1), P(i, k + 1), prof[i].c);
            }
        int fins = hound ? 3 : 4;
        for (int k = 0; k < fins; k++)
        {
            float t = (k + (hound ? .25f : .5f)) * Mathf.Tau / fins; var o = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0); var s = o.Cross(Vector3.Back) * .03f;
            Vector3[] q = hound ? [o * .4f + V(-.2f), o * 1.05f + V(.25f), o * 1.1f + V(1.15f), o * .85f + V(.7f), o * .34f + V(.8f)] : [o * .2f + V(.45f), o * .68f + V(.95f), o * .68f + V(1.4f), o * .2f + V(1.2f)];
            for (int i = 1; i < q.Length - 1; i++) { var cc = i == 1 ? (hound ? red : bone) : steel; Tri(q[0] + s, q[i] + s, q[i + 1] + s, cc); Tri(q[0] - s, q[i + 1] - s, q[i] - s, cc); }
        }
        return Flat([.. p], [.. f], [.. c]);
        static Vector3 V(float z) => new(0, 0, z);
        void Tri(Vector3 a, Vector3 b, Vector3 d, Color col) { foreach (var x in (ReadOnlySpan<Vector3>)[a, b, d]) { f.Add(p.Count); p.Add(x); c.Add(col); } }
    }
    /// <summary>256 px tile. r: billowing cloud. g: fine streaky detail. b: beads of water.</summary>
    public static ImageTexture Noise
    {
        get
        {
            if (_noise != null) return _noise;
            const int N = 256; var d = new byte[N * N * 4]; var rng = new Core.Rng(911);
            var lat = new float[3][]; for (int l = 0; l < 3; l++) { lat[l] = new float[64 * 64]; for (int i = 0; i < 4096; i++) lat[l][i] = rng.Next(); }
            var drops = new (float x, float y, float r)[520]; for (int i = 0; i < drops.Length; i++) drops[i] = (rng.Next() * N, rng.Next() * N, 1.6f + MathF.Pow(rng.Next(), 4) * 9);
            float Val(int l, float x, float y, int period)
            {
                int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                float A(int i, int j) => lat[l][((j % period + period) % period) * 64 + (i % period + period) % period];
                return (A(xi, yi) * (1 - fx) + A(xi + 1, yi) * fx) * (1 - fy) + (A(xi, yi + 1) * (1 - fx) + A(xi + 1, yi + 1) * fx) * fy;
            }
            Parallel.For(0, N, y =>
            {
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N, bill = 0, fine = 0, amp = .5f; int p = 4;
                    for (int o = 0; o < 5; o++) { bill += MathF.Abs(Val(o % 3, u * p, v * p, p) * 2 - 1) * amp; fine += Val((o + 1) % 3, u * Math.Min(p * 2, 64), v * Math.Min(p * 2, 64), Math.Min(p * 2, 64)) * amp; amp *= .5f; p = Math.Min(p * 2, 64); }
                    float b = 0;
                    foreach (var (dx, dy, r) in drops) { float ex = MathF.Abs(x - dx), ey = MathF.Abs(y - dy); ex = MathF.Min(ex, N - ex); ey = MathF.Min(ey, N - ey); float q = 1 - (ex * ex * .35f + ey * ey) / (r * r); if (q > 0) b = MathF.Max(b, MathF.Sqrt(q)); }
                    int i = (y * N + x) * 4;
                    d[i] = B(1 - bill * 1.25f); d[i + 1] = B((fine - .5f) * 1.9f + .5f); d[i + 2] = B(b * .7f + fine * .35f); d[i + 3] = 255;
                }
            });
            var img = Image.CreateFromData(N, N, false, Image.Format.Rgba8, d); img.GenerateMipmaps();
            return _noise = ImageTexture.CreateFromImage(img);
            static byte B(float v) => (byte)Math.Clamp(v * 255, 0, 255);
        }
    }
}
