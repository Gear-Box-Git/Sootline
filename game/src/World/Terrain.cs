using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Ground heights and mesh. City floor lies in the dark under the decks; the moor of The Works rolls up into hills. No land near open water.</summary>
public sealed class Terrain
{
    const float G = 20; const int ChunkQuads = 16; readonly WorldContext _c; readonly int _nx, _nz; readonly float _x0, _z0;
    readonly float[] _h, _city; readonly bool[] _sea; readonly FastNoiseLite _n;
    public Terrain(WorldContext c)
    {
        _c = c; float pad = 760; _x0 = c.Roads.Min.X - pad; _z0 = c.Roads.Min.Y - pad;
        _nx = (int)((c.Roads.Max.X - c.Roads.Min.X + 2 * pad) / G) + 2; _nz = (int)((c.Roads.Max.Y - c.Roads.Min.Y + 2 * pad) / G) + 2;
        _h = new float[_nx * _nz]; _city = new float[_h.Length]; _sea = new bool[_h.Length];
        _n = new FastNoiseLite { Seed = c.Course.SceneSeed, Frequency = 1f / 150, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, FractalType = FastNoiseLite.FractalTypeEnum.None };
        var pts = c.Roads.Points.Where((_, i) => i % 6 == 0).ToArray(); var near = c.Roads.Points.Where((_, i) => i % 2 == 0).ToArray();
        // Splat road influence instead of searching per node, so long courses stay cheap.
        var w = new float[_h.Length]; var d2 = new float[_h.Length]; var cap = new float[_h.Length]; var sea = new float[_h.Length]; Array.Fill(d2, 1e12f); Array.Fill(cap, 1e6f);
        const int R = 45;
        foreach (var p in pts)
        {
            int ci = (int)((p.P.X - _x0) / G), cj = (int)((p.P.Z - _z0) / G);
            for (int j = Math.Max(0, cj - R); j < Math.Min(_nz, cj + R); j++)
                for (int i = Math.Max(0, ci - R); i < Math.Min(_nx, ci + R); i++)
                {
                    float dx = _x0 + i * G - p.P.X, dz = _z0 + j * G - p.P.Z, q = dx * dx + dz * dz, k = 1 / ((q + 1600) * (q + 1600)); int a = j * _nx + i;
                    w[a] += k; _h[a] += k * p.P.Y; if (p.Zone == Place.Stacks) _city[a] += k; if (p.Kind == SurfaceKind.Water) sea[a] += k; d2[a] = MathF.Min(d2[a], q);
                }
        }
        foreach (var p in near)
        {
            int ci = (int)((p.P.X - _x0) / G), cj = (int)((p.P.Z - _z0) / G);
            for (int j = Math.Max(0, cj - 4); j < Math.Min(_nz, cj + 5); j++)
                for (int i = Math.Max(0, ci - 4); i < Math.Min(_nx, ci + 5); i++)
                {
                    float dx = _x0 + i * G - p.P.X, dz = _z0 + j * G - p.P.Z, q = MathF.Sqrt(dx * dx + dz * dz); int a = j * _nx + i;
                    float drop = p.Zone == Place.Stacks ? 11f : 3.2f; cap[a] = MathF.Min(cap[a], p.P.Y - drop + MathF.Max(0, q - p.Half - 26) * .28f);
                }
        }
        // A dam: still water held on the left of the road, a deep drop on the right.
        foreach (var l in Landmarks.Dams(c.Course))
            for (float s = l.S - l.Size / 2; s < l.S + l.Size / 2; s += 12)
            {
                var f = c.Course.Main.At(s); float k = MathX.SmoothStep(0, 60, l.Size / 2 - MathF.Abs(s - l.S)); int ci = (int)((f.Pos.X - _x0) / G), cj = (int)((f.Pos.Z - _z0) / G);
                for (int j = Math.Max(0, cj - 13); j < Math.Min(_nz, cj + 14); j++)
                    for (int i = Math.Max(0, ci - 13); i < Math.Min(_nx, ci + 14); i++)
                    {
                        var d = new System.Numerics.Vector3(_x0 + i * G, f.Pos.Y, _z0 + j * G) - f.Pos; float al = System.Numerics.Vector3.Dot(d, f.Fwd), lt = System.Numerics.Vector3.Dot(d, f.Right); if (MathF.Abs(al) > 16) continue; int a = j * _nx + i;
                        cap[a] = MathF.Min(cap[a], f.Pos.Y - MathX.Lerp(4, lt > f.Half * .5f ? 46 : 8, k));
                    }
            }
        for (int a = 0; a < _h.Length; a++)
        {
            if (w[a] <= 0) { _sea[a] = true; continue; }
            float x = _x0 + a % _nx * G, z = _z0 + a / _nx * G, d = MathF.Sqrt(d2[a]); _city[a] /= w[a]; float baseY = _h[a] / w[a], s = sea[a] / w[a];
            // Moor: rounded mounds, taller away from the road.
            float bump = MathF.Sqrt(MathF.Abs(_n.GetNoise2D(x, z))), bump2 = MathF.Sqrt(MathF.Abs(_n.GetNoise2D(x * 2.1f + 900, z * 2.1f))), big = .5f + .5f * _n.GetNoise2D(x * .35f + 5000, z * .35f);
            float moor = baseY - 7 + (bump * 30 + bump2 * 13 - 14) * MathX.SmoothStep(22, 110, d) + big * 58 * MathX.SmoothStep(90, 460, d);
            float city = baseY - 17;
            _h[a] = MathF.Min(MathX.Lerp(moor, city, _city[a]), cap[a]);
            // The shore slides under the sea.
            float sy = c.Course.Water?.BaseY ?? -999; if (s > .02f) _h[a] = MathX.Lerp(_h[a], sy - 14, MathX.SmoothStep(.02f, .4f, s));
            _sea[a] = s > .75f;
        }
    }
    public float Height(float x, float z)
    {
        float u = Math.Clamp((x - _x0) / G, 0, _nx - 1.001f), v = Math.Clamp((z - _z0) / G, 0, _nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int a = j * _nx + i;
        return MathX.Lerp(MathX.Lerp(_h[a], _h[a + 1], u), MathX.Lerp(_h[a + _nx], _h[a + _nx + 1], u), v);
    }
    /// <summary>False over open water and beyond the edge of the map.</summary>
    public bool Dry(float x, float z) { int i = (int)((x - _x0) / G), j = (int)((z - _z0) / G); return i >= 0 && j >= 0 && i < _nx - 1 && j < _nz - 1 && !_sea[j * _nx + i] && !_sea[(j + 1) * _nx + i + 1] && Height(x, z) > (_c.Course.Water?.BaseY ?? -999) - 1; }

    public void Emit()
    {
        for (int cz = 0; cz < _nz - 1; cz += ChunkQuads)
            for (int cx = 0; cx < _nx - 1; cx += ChunkQuads)
            {
                int ex = Math.Min(cx + ChunkQuads, _nx - 1), ez = Math.Min(cz + ChunkQuads, _nz - 1), w = ex - cx + 1; bool any = false;
                var v = new Vector3[w * (ez - cz + 1)]; var n = new Vector3[v.Length]; var col = new Color[v.Length]; var idx = new List<int>();
                for (int j = cz; j <= ez; j++)
                    for (int i = cx; i <= ex; i++)
                    {
                        int a = j * _nx + i, k = (j - cz) * w + i - cx; float H(int x, int z) => _h[Math.Clamp(z, 0, _nz - 1) * _nx + Math.Clamp(x, 0, _nx - 1)];
                        v[k] = new(_x0 + i * G, _h[a], _z0 + j * G); n[k] = new Vector3(H(i - 1, j) - H(i + 1, j), 2 * G, H(i, j - 1) - H(i, j + 1)).Normalized(); col[k] = new(_city[a], 1 - _city[a], 0);
                        if (i == ex || j == ez || _sea[a] || _sea[a + 1] || _sea[a + _nx] || _sea[a + _nx + 1]) continue;
                        any = true; idx.AddRange([k, k + 1, k + w + 1, k, k + w + 1, k + w]);
                    }
                if (!any) continue;
                var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
                arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Color] = col; arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
                var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
                _c.Root.AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = _c.Kit.Ground, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            }
    }
}
