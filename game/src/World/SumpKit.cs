using Godot;
namespace Sootline.Game;

/// <summary>Small mesh writer for industrial shapes. Colour is paint; alpha is how strongly a face glows (lamps, windows).</summary>
public sealed class SumpKit
{
    readonly List<Vector3> _v = [], _n = []; readonly List<Color> _c = [];
    /// <summary>Applied to everything added after it is set.</summary>
    public Transform3D At = Transform3D.Identity;
    public static readonly Color Rust = new(.23f, .10f, .055f, 0), Iron = new(.105f, .10f, .092f, 0), Concrete = new(.30f, .285f, .25f, 0), Bone = new(.52f, .49f, .41f, 0),
        HullRed = new(.25f, .062f, .038f, 0), Teal = new(.055f, .115f, .10f, 0), Yellow = new(.62f, .36f, .05f, 0), Black = new(.03f, .03f, .028f, 0), Lamp = new(1f, .74f, .40f, 1), RedLamp = new(1f, .10f, .035f, 1);

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color k)
    {
        // Godot's front faces wind clockwise.
        var n = (c - a).Cross(b - a); if (n.LengthSquared() < 1e-9f) return; n = (At.Basis * n).Normalized();
        _v.Add(At * a); _v.Add(At * b); _v.Add(At * c); for (int i = 0; i < 3; i++) { _n.Add(n); _c.Add(k); }
    }
    /// <summary>Corners clockwise seen from the front.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { Tri(a, b, c, k); Tri(a, c, d, k); }
    public void Box(Vector3 centre, Vector3 size, Color k) => BoxAt(new Transform3D(Basis.Identity, centre), size, k);
    public void BoxAt(Transform3D t, Vector3 size, Color k)
    {
        var h = size * .5f; Vector3 P(int x, int y, int z) => t * new Vector3(x * h.X, y * h.Y, z * h.Z);
        Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), k); Quad(P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), P(-1, -1, -1), k);
        Quad(P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), P(-1, -1, 1), k); Quad(P(1, 1, -1), P(-1, 1, -1), P(-1, -1, -1), P(1, -1, -1), k);
        Quad(P(1, 1, 1), P(1, 1, -1), P(1, -1, -1), P(1, -1, 1), k); Quad(P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), P(-1, -1, -1), k);
    }
    /// <summary>Corners counter-clockwise seen from the front.</summary>
    public void QuadR(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) => Quad(d, c, b, a, k);
    static Basis Along(Vector3 d) { var up = Mathf.Abs(d.Normalized().Y) > .99f ? Vector3.Right : Vector3.Up; return Basis.LookingAt(d, up); }
    public void Beam(Vector3 a, Vector3 b, float w, Color k, float h = 0) => BoxAt(new Transform3D(Along(b - a), (a + b) * .5f), new(w, h > 0 ? h : w, a.DistanceTo(b)), k);
    public void Tube(Vector3 a, Vector3 b, float ra, float rb, int sides, Color k, bool caps = true)
    {
        var m = Along(b - a); Vector3 R(int i) { float t = Mathf.Tau * i / sides; return m.X * Mathf.Cos(t) + m.Y * Mathf.Sin(t); }
        for (int i = 0; i < sides; i++)
        {
            Vector3 p = R(i), q = R(i + 1); Quad(a + q * ra, b + q * rb, b + p * rb, a + p * ra, k);
            if (caps) { Tri(b, b + p * rb, b + q * rb, k); Tri(a, a + q * ra, a + p * ra, k); }
        }
    }
    /// <summary>Four-legged lattice mast from a to b, tapering from wa to wb.</summary>
    public void Lattice(Vector3 a, Vector3 b, float wa, float wb, int bays, float bar, Color k)
    {
        var m = Along(b - a); Vector3 P(int c, float t) { float w = Mathf.Lerp(wa, wb, t) * .5f; return a.Lerp(b, t) + m.X * (c is 0 or 3 ? -w : w) + m.Y * (c < 2 ? -w : w); }
        for (int c = 0; c < 4; c++) Beam(P(c, 0), P(c, 1), bar * 1.4f, k);
        for (int i = 0; i < bays; i++) for (int c = 0; c < 4; c++)
            { float t0 = i / (float)bays, t1 = (i + 1f) / bays; int d = (c + 1) % 4; Beam(P(c, t0), P(d, t1), bar, k); if (i > 0) Beam(P(c, t0), P(d, t0), bar, k); }
    }
    public void Rail(Vector3 a, Vector3 b, float h, Color k)
    {
        int n = Mathf.Max(1, (int)(a.DistanceTo(b) / 3.2f)); var u = Vector3.Up * h; Beam(a + u, b + u, .1f, k); Beam(a + u * .5f, b + u * .5f, .07f, k);
        for (int i = 0; i <= n; i++) { var p = a.Lerp(b, i / (float)n); Beam(p, p + u, .09f, k); }
    }
    /// <summary>Rows of lamps or windows on a wall. right and up are unit vectors of the wall.</summary>
    public void Lights(Vector3 centre, Vector3 right, Vector3 up, int cols, int rows, float dx, float dy, Vector2 size, Color k, int seed, float share = .8f)
    {
        for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
            {
                uint h = (uint)(seed * 7919 + y * 131 + x * 31) * 2654435761u; h ^= h >> 14; bool on = (h & 1023) / 1023f < share;
                var c = centre + right * ((x - (cols - 1) * .5f) * dx) + up * ((y - (rows - 1) * .5f) * dy); var r = right * size.X * .5f; var u = up * size.Y * .5f;
                Quad(c - r + u, c + r + u, c + r - u, c - r - u, on ? k : Black);
            }
    }
    public ArrayMesh Build()
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); a[(int)Mesh.ArrayType.Normal] = _n.ToArray(); a[(int)Mesh.ArrayType.Color] = _c.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
}
