using System.Runtime.InteropServices;
using Godot;
using Vec = System.Numerics.Vector<float>;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Draws the simulation's water. The wave grid lives on the GPU as 64 tiles; only tiles near craft are sent each tick
/// and the rest take turns, so no frame ever uploads the whole field. One ring mesh follows whichever camera draws it.
/// </summary>
public partial class WaterView : Node3D
{
    const int Tile = 128, Side = WaterField.N / Tile, Edge = Tile + 2, Rings = 7, Half = 96;
    readonly RaceSim _sim; readonly WaterField _w; readonly ShaderMaterial _mat;
    readonly Texture2DArray _grid = new(); readonly Image[] _images = new Image[Side * Side];
    readonly byte[] _bytes = new byte[Edge * Edge * 4]; readonly bool[] _dirty = new bool[Side * Side];
    readonly List<ShaderMaterial> _readers = []; readonly float[] _collar = new float[WaterField.N * WaterField.N];
    readonly Vector4[] _wallA = new Vector4[8], _wallB = new Vector4[8];
    readonly WaterDev? _dev; int _next; float _lastTime = -1; double _shown;
    /// <summary>Surface time being drawn, between the last two ticks. Floating scenery uses it too.</summary>
    public float ShownTime => (float)_shown;
    /// <summary>Tiles sent last frame and milliseconds spent, for the developer read-out.</summary>
    public int Sent { get; private set; }
    public double SendMs { get; private set; }

    public WaterView(RaceSim sim)
    {
        _sim = sim; _w = sim.Water!; Name = "Water";
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
        var layers = new Godot.Collections.Array<Image>();
        for (int i = 0; i < _images.Length; i++) { Fill(i); layers.Add(_images[i] = Image.CreateFromData(Edge, Edge, false, Image.Format.Rgh, _bytes)); }
        _grid.CreateFromImages(layers);
        _mat.SetShaderParameter("u_detail", WaterDetail.Texture); Share(_mat);
        AddChild(new MeshInstance3D { Mesh = RingMesh(), MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-20000, -60, -20000), new(40000, 160, 40000)) });
        AddChild(new WallSpray(this));
        if (WaterDev.Wanted) AddChild(_dev = new WaterDev(sim, this, _mat));
        Push();
    }

    /// <summary>Lets another material read the live surface through water_field.gdshaderinc, so its vertices can float.</summary>
    public ShaderMaterial Share(ShaderMaterial m)
    {
        m.SetShaderParameter("u_grid", _grid); m.SetShaderParameter("u_origin", new Vector2(_w.Origin.X, _w.Origin.Y)); m.SetShaderParameter("u_cell", _w.Cell);
        m.SetShaderParameter("u_base", _w.BaseY); m.SetShaderParameter("u_cap", Tuning.WaveCap); m.SetShaderParameter("u_wall_half", Tuning.WallHalfWidth);
        m.SetShaderParameter("u_swells", WaterField.Swells.Select(s => new Vector4(s.X, s.Y, s.Z, s.W)).ToArray());
        _readers.Add(m); return m;
    }
    /// <summary>Permanent foam where the sea breaks against something solid. Call before the first frame.</summary>
    public void Collar(Vector2 at, float radius)
    {
        float reach = radius + 5; int N = WaterField.N;
        for (int z = I(at.Y - reach - _w.Origin.Y); z <= I(at.Y + reach - _w.Origin.Y); z++) for (int x = I(at.X - reach - _w.Origin.X); x <= I(at.X + reach - _w.Origin.X); x++)
            {
                float d = new Vector2(_w.Origin.X + (x + .5f) * _w.Cell - at.X, _w.Origin.Y + (z + .5f) * _w.Cell - at.Y).Length() - radius;
                _collar[z * N + x] = Math.Max(_collar[z * N + x], .72f * (1 - MathX.SmoothStep(.5f, 5f, d)));
            }
        int I(float m) => Math.Clamp((int)(m / _w.Cell), 0, WaterField.N - 1);
    }
    public WaterField Field => _w;
    public override void _Process(double delta)
    {
        // Runs after RaceView has ticked. The surface eases between ticks, so it stays smooth above 60 Hz.
        _shown = Math.Clamp(_shown + delta, _sim.Time - Tuning.Dt, _sim.Time);
        if (_sim.Time != _lastTime) Send();
        Push();
    }

    void Push()
    {
        int n = Math.Min(8, _w.Walls.Count);
        for (int i = 0; i < n; i++)
        {
            var w = _w.Walls[i];
            _wallA[i] = new(w.Pos.X, w.Pos.Y, w.Dir.X, w.Dir.Y); _wallB[i] = new(WaterField.WallAmp(w), WaterField.WallThick(w), w.Age, w.Spent ? w.SpentAge : -1);
        }
        foreach (var m in _readers)
        {
            m.SetShaderParameter(UTime, ShownTime); m.SetShaderParameter(USwell, _w.SwellAmp); m.SetShaderParameter(UWalls, n);
            if (n > 0) { m.SetShaderParameter(UWallA, _wallA); m.SetShaderParameter(UWallB, _wallB); }
        }
    }
    static readonly StringName UTime = "u_time_s", USwell = "u_swell", UWalls = "u_walls", UWallA = "u_wall_a", UWallB = "u_wall_b";

    void Send()
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (MathF.Abs(_sim.Time - _lastTime) > .5f) Array.Fill(_dirty, true); // First frame or a skip in time.
        _lastTime = _sim.Time;
        foreach (var c in _sim.Craft)
        {
            if (c.Airborne || c.State is CraftState.Eliminated or CraftState.Waiting) continue;
            // A wake reaches 20 m plus the border texel.
            // In a network race the water belongs to the race as it is known, which is a moment behind the craft on screen.
            float far = _w.Lent ? 28 + MathF.Min(50, c.Speed * .35f) : 28; int x0 = At(c.Pos.X - _w.Origin.X - far), x1 = At(c.Pos.X - _w.Origin.X + far), z0 = At(c.Pos.Z - _w.Origin.Y - far), z1 = At(c.Pos.Z - _w.Origin.Y + far);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) _dirty[z * Side + x] = true;
        }
        _dirty[_next] = true; _dirty[(_next + 27) % _dirty.Length] = true; _next = (_next + 1) % _dirty.Length;
        Sent = 0;
        for (int i = 0; i < _dirty.Length; i++)
        {
            if (!_dirty[i]) continue;
            Fill(i); _images[i].SetData(Edge, Edge, false, Image.Format.Rgh, _bytes); _grid.UpdateLayer(_images[i], i); _dirty[i] = false; Sent++;
        }
        SendMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        int At(float m) => Math.Clamp((int)(m / _w.Cell) / Tile, 0, Side - 1);
    }

    /// <summary>Copies one tile and its border into the staging bytes as half floats, height in the low half of each texel and foam in the high.</summary>
    void Fill(int tile)
    {
        const int N = WaterField.N; var o = MemoryMarshal.Cast<byte, uint>(_bytes.AsSpan()); int w = Vec.Count;
        int tx = tile % Side * Tile - 1, tz = tile / Side * Tile - 1; float[] h = _w.Total, f = _w.Foam, c = _collar; bool inside = tx >= 0 && tx + Edge <= N;
        for (int z = 0; z < Edge; z++)
        {
            int row = Math.Clamp(tz + z, 0, N - 1) * N, x = 0; var line = o.Slice(z * Edge, Edge);
            if (inside)
                for (; x <= Edge - w; x += w) { int i = row + tx + x; (Pack(new Vec(h, i)) | System.Numerics.Vector.ShiftLeft(Pack(System.Numerics.Vector.Max(new Vec(f, i), new Vec(c, i))), 16)).CopyTo(line[x..]); }
            for (; x < Edge; x++) { int i = row + Math.Clamp(tx + x, 0, N - 1); line[x] = System.BitConverter.HalfToUInt16Bits((System.Half)h[i]) | (uint)System.BitConverter.HalfToUInt16Bits((System.Half)Math.Max(f[i], c[i])) << 16; }
        }
    }
    /// <summary>Float to half for ordinary values: scaling by 2^-112 lines the exponents up, then the spare bits are rounded off.</summary>
    static System.Numerics.Vector<uint> Pack(Vec v)
    {
        var bits = System.Numerics.Vector.AsVectorUInt32(v); var sign = System.Numerics.Vector.ShiftRightLogical(bits & new System.Numerics.Vector<uint>(0x80000000), 16);
        var small = System.Numerics.Vector.AsVectorUInt32(System.Numerics.Vector.Abs(v) * new Vec(1.925929944387236e-34f)); return sign | System.Numerics.Vector.ShiftRightLogical(small + new System.Numerics.Vector<uint>(0x1000), 13);
    }
    /// <summary>Best-case milliseconds to pack one tile and to hand it to the driver. The minimum ignores other work on a shared machine.</summary>
    internal (double pack, double send) TimeTile()
    {
        double p = 99, u = 99; for (int i = 0; i < 1500; i++) { long t = System.Diagnostics.Stopwatch.GetTimestamp(); Fill(9 + i % 40); p = Math.Min(p, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds); }
        for (int i = 0; i < 60; i++) { Fill(9); long t = System.Diagnostics.Stopwatch.GetTimestamp(); _images[9].SetData(Edge, Edge, false, Image.Format.Rgh, _bytes); _grid.UpdateLayer(_images[9], 9); u = Math.Min(u, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds); }
        return (p, u);
    }

    /// <summary>Nested square rings. Each has cells twice the size of the one inside it. The shader places and lifts them.</summary>
    static ArrayMesh RingMesh()
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); const int W = Half * 2 + 1;
        for (int r = 0; r < Rings; r++)
        {
            int b = v.Count, hole = r == 0 ? 0 : Half / 2 - 1; float cell = 1 << r;
            for (int z = -Half; z <= Half; z++) for (int x = -Half; x <= Half; x++) { v.Add(new(x, 0, z)); uv.Add(new(cell, Half)); }
            for (int z = -Half; z < Half; z++) for (int x = -Half; x < Half; x++)
                {
                    if (x >= -hole && x < hole && z >= -hole && z < hole) continue;
                    int i = b + (z + Half) * W + x + Half; ix.AddRange([i, i + 1, i + W, i + 1, i + W + 1, i + W]);
                }
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
}

/// <summary>Tileable ripple slopes, foam lace and grain, made once at load.</summary>
static class WaterDetail
{
    static ImageTexture? _tex;
    public static ImageTexture Texture => _tex ??= Make();
    static ImageTexture Make()
    {
        const int S = 512, Waves = 90; var rng = new Rng(77); var height = new float[S * S]; var sx = new float[S * S]; var sz = new float[S * S];
        var cos = new float[S]; var sin = new float[S]; for (int i = 0; i < S; i++) { cos[i] = MathF.Cos(MathX.Tau * i / S); sin[i] = MathF.Sin(MathX.Tau * i / S); }
        for (int w = 0; w < Waves; w++)
        {
            // Whole-number frequencies make it tile. Short waves are weaker.
            float f = 2 + 34 * MathF.Pow(rng.Next(), 1.7f), ang = rng.Range(0, MathX.Tau); int kx = (int)MathF.Round(MathF.Cos(ang) * f), kz = (int)MathF.Round(MathF.Sin(ang) * f), ph = rng.Int(S);
            float amp = 1f / MathF.Pow(MathF.Max(1, MathF.Sqrt(kx * kx + kz * kz)), 1.15f);
            for (int z = 0; z < S; z++) for (int x = 0; x < S; x++) { int a = (kx * x + kz * z + ph) & (S - 1), i = z * S + x; height[i] += amp * sin[a]; sx[i] += amp * kx * cos[a]; sz[i] += amp * kz * cos[a]; }
        }
        float rms = 0, hr = 0; for (int i = 0; i < sx.Length; i++) { rms += sx[i] * sx[i] + sz[i] * sz[i]; hr += height[i] * height[i]; }
        rms = MathF.Sqrt(rms / sx.Length / 2); hr = MathF.Sqrt(hr / sx.Length);
        const int C = 15; var pt = new Vector2[C * C]; for (int i = 0; i < pt.Length; i++) pt[i] = new(rng.Next(), rng.Next());
        var data = new byte[S * S * 4];
        for (int z = 0; z < S; z++) for (int x = 0; x < S; x++)
            {
                int i = z * S + x; float h = height[i] / hr;
                // Lace: the cracks between foam cells, bent by the ripples so no cell looks drawn.
                float px = (x + .5f) * C / S + sx[i] / rms * .16f, pz = (z + .5f) * C / S + sz[i] / rms * .16f; int cx = (int)MathF.Floor(px), cz = (int)MathF.Floor(pz); float a = 9, b = 9;
                for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++)
                    {
                        var o = pt[(cz + q + C) % C * C + (cx + p + C) % C]; float dx = cx + p + o.X - px, dz = cz + q + o.Y - pz, d = MathF.Sqrt(dx * dx + dz * dz);
                        if (d < a) { b = a; a = d; } else if (d < b) b = d;
                    }
                float lace = 1 - MathX.SmoothStep(0, .42f, b - a), grain = MathX.Clamp01(.5f + h * .24f);
                data[i * 4] = B(.5f + sx[i] / rms * .17f); data[i * 4 + 1] = B(.5f + sz[i] / rms * .17f); data[i * 4 + 2] = B(lace * .75f + grain * .25f); data[i * 4 + 3] = B(grain);
            }
        var img = Image.CreateFromData(S, S, false, Image.Format.Rgba8, data); img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img);
        static byte B(float v) => (byte)Math.Clamp(v * 255f, 0, 255);
    }
}
