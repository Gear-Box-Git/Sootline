using Godot;
namespace Sootline.Game;

/// <summary>How far a piece is drawn. Each range has its own grid of cells, so culling and fading stay cheap.</summary>
public enum Reach { Near, Mid, Far }

/// <summary>
/// Collects thousands of simple parts and turns them into a few MultiMeshes per map cell. All scenery goes through here.
/// COLOR is paint (alpha 0 marks a lamp). Custom data means whatever the material's shader says.
/// </summary>
public sealed class Kit
{
    static readonly float[] CellSize = [110, 260, 640], Range = [300, 760, 3200];
    readonly record struct Key(Reach R, int X, int Z, Mesh Mesh, Material Mat, bool Shadow);
    readonly Dictionary<Key, List<float>> _b = [];
    public static readonly Mesh Box = MakeBox(), Cyl = MakeCyl(12), CylLow = MakeCyl(7), Card = MakeCard(), Ball = new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 14, Rings = 7 };
    public readonly Material Grime = Mat("grime"), Facade = Mat("facade"), Halo = Mat("halo"), Flare = Mat("flare"), Cable = Mat("cable"), Sign = Mat("sign"), Ground = Mat("ground");
    readonly Dictionary<(int, int), SurfaceTool> _cables = [];
    public int Parts { get; private set; }
    /// <summary>Scales draw distance by quality.</summary>
    public float RangeScale = 1;

    public static ShaderMaterial Mat(string name)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/world_{name}.gdshader") };
        m.SetShaderParameter("grunge", GD.Load<Texture2D>("res://assets/textures/world/grunge.png"));
        if (name == "sign") m.SetShaderParameter("atlas", GD.Load<Texture2D>("res://assets/textures/world/signs.png"));
        if (name == "road") m.SetShaderParameter("road", GD.Load<Texture2D>("res://assets/textures/world/road.png"));
        return m;
    }

    public void Add(Mesh mesh, Material mat, in Transform3D t, Color c, Color custom, Reach reach = Reach.Mid, bool shadow = false)
    {
        float s = CellSize[(int)reach]; var k = new Key(reach, (int)MathF.Floor(t.Origin.X / s), (int)MathF.Floor(t.Origin.Z / s), mesh, mat, shadow);
        if (!_b.TryGetValue(k, out var l)) _b[k] = l = [];
        var b = t.Basis; var o = t.Origin; Parts++;
        l.AddRange([b.X.X, b.Y.X, b.Z.X, o.X, b.X.Y, b.Y.Y, b.Z.Y, o.Y, b.X.Z, b.Y.Z, b.Z.Z, o.Z, c.R, c.G, c.B, c.A, custom.R, custom.G, custom.B, custom.A]);
    }
    /// <summary>Painted box. basis columns are unit axes; size in metres.</summary>
    public void Block(Vector3 at, Basis b, Vector3 size, Color c, float rust = .3f, Reach reach = Reach.Mid, bool shadow = false, float glow = 0, float gloss = 0)
        => Add(Box, Grime, new(new Basis(b.X * size.X, b.Y * size.Y, b.Z * size.Z), at), c, new(rust, 0, glow, gloss), reach, shadow);
    /// <summary>Box that is itself a light.</summary>
    public void Lamp(Vector3 at, Basis b, Vector3 size, Color c, float energy, Reach reach = Reach.Mid)
        => Add(Box, Grime, new(new Basis(b.X * size.X, b.Y * size.Y, b.Z * size.Z), at), new(c.R, c.G, c.B, 0), new(0, energy, 0, 0), reach);
    public void Glow(Vector3 at, float size, Color c, float energy, float blink = 0, float phase = 0, float minShare = 0, Reach reach = Reach.Mid)
        => Add(Card, Halo, new(Basis.Identity.Scaled(Vector3.One * size), at), c, new(energy, blink, phase, minShare), reach);
    static Basis Along(Vector3 d) { d = d.Normalized(); var x = (MathF.Abs(d.Y) > .98f ? Vector3.Right : Vector3.Up).Cross(d).Normalized(); return new(x, d.Cross(x), d); }
    public void Beam(Vector3 a, Vector3 b, float thick, Color c, float rust = .5f, Reach reach = Reach.Mid, bool shadow = false, float deep = 0)
    { var ax = Along(b - a); Add(Box, Grime, new(new Basis(ax.X * thick, ax.Y * (deep > 0 ? deep : thick), ax.Z * a.DistanceTo(b)), (a + b) * .5f), c, new(rust, 0, 0, 0), reach, shadow); }
    public void Pipe(Vector3 a, Vector3 b, float r, Color c, float rust = .5f, Reach reach = Reach.Mid, bool shadow = false, float gloss = .15f, bool round = false)
    { var ax = Along(b - a); Add(round ? Cyl : CylLow, Grime, new(new Basis(ax.X * r * 2, ax.Z * a.DistanceTo(b), ax.Y * r * 2), (a + b) * .5f), c, new(rust, 0, 0, gloss), reach, shadow); }
    public void Tower(Vector3 b, Basis yaw, Vector3 size, Color paint, float seed, float lit, float style, float roadAbove, Reach reach = Reach.Far)
        => Add(Box, Facade, new(new Basis(yaw.X * size.X, yaw.Y * size.Y, yaw.Z * size.Z), b + Vector3.Up * size.Y * .5f), paint, new(seed, lit, style, roadAbove), reach);
    public void SignBoard(Vector3 at, Basis b, Vector2 size, int cell, float light = .35f, bool flip = false, Reach reach = Reach.Mid)
        => Add(Card, Sign, new(new Basis(b.X * size.X, b.Y * size.Y, b.Z), at), Colors.White, new(cell, light, flip ? 1 : 0, 0), reach);
    /// <summary>Fire (0), smoke (1) or steam (2), standing on its base point.</summary>
    public void Plume(Vector3 at, float w, float h, int kind, float seed, float lean = .3f, float density = .6f, Reach reach = Reach.Far)
        => Add(Card, Flare, new(Basis.Identity.Scaled(new(w, h, w)), at), Colors.White, new(kind, seed, lean, density), reach);

    public void Wire(Vector3 a, Vector3 b, float sag, float r = .05f, int seg = 12)
    {
        var m = (a + b) * .5f; var k = ((int)MathF.Floor(m.X / 260), (int)MathF.Floor(m.Z / 260));
        if (!_cables.TryGetValue(k, out var st)) { _cables[k] = st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); }
        Vector3 At(int i) { float t = i / (float)seg; return a.Lerp(b, t) - Vector3.Up * sag * 4 * t * (1 - t); }
        for (int i = 0; i < seg; i++)
        {
            Vector3 p = At(i), q = At(i + 1), tp = (At(i + 1) - At(Math.Max(0, i - 1))).Normalized(), tq = (At(Math.Min(seg, i + 2)) - p).Normalized();
            V(p, tp, 0); V(p, tp, 1); V(q, tq, 1); V(p, tp, 0); V(q, tq, 1); V(q, tq, 0);
        }
        void V(Vector3 p, Vector3 n, float u) { st.SetNormal(n); st.SetUV(new(u, r)); st.AddVertex(p); }
    }

    /// <summary>Every part collected so far, for checks.</summary>
    public IEnumerable<(Mesh, Material, Transform3D)> All()
    {
        foreach (var (k, l) in _b) for (int i = 0; i < l.Count; i += 20) yield return (k.Mesh, k.Mat, new(new Basis(new(l[i], l[i + 4], l[i + 8]), new(l[i + 1], l[i + 5], l[i + 9]), new(l[i + 2], l[i + 6], l[i + 10])), new(l[i + 3], l[i + 7], l[i + 11])));
    }

    public void Emit(Node3D root)
    {
        // The far edge of each reach is known to the shader, which lets parts grow in instead of popping up.
        var reached = new Dictionary<(Material, Reach), Material>();
        Material Reached(Material m, Reach r, float range)
        {
            if (m != Grime && m != Sign && m != Halo) return m; if (reached.TryGetValue((m, r), out var got)) return got;
            var own = (ShaderMaterial)m.Duplicate(); own.SetShaderParameter("part_reach", range); return reached[(m, r)] = own;
        }
        foreach (var (k, l) in _b)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = k.Mesh, InstanceCount = l.Count / 20 };
            mm.Buffer = l.ToArray();
            float range = Range[(int)k.R] * RangeScale;
            root.AddChild(new MultiMeshInstance3D
            {
                Multimesh = mm, MaterialOverride = Reached(k.Mat, k.R, range), CastShadow = k.Shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd = range + CellSize[(int)k.R] * .7f, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                ExtraCullMargin = k.Mat == Flare || k.Mat == Halo ? 40 : 0
            });
        }
        foreach (var st in _cables.Values)
            root.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = Cable, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 700 * RangeScale });
        _b.Clear(); _cables.Clear();
    }

    // Unit meshes with white vertex colour, so instance colour is the paint.
    static ArrayMesh Commit(List<Vector3> v, List<Vector3> n, List<Vector2>? uv = null)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray();
        if (uv != null) a[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    static ArrayMesh MakeBox()
    {
        List<Vector3> v = [], n = [];
        foreach (var d in new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward })
        {
            var u = MathF.Abs(d.Y) > .5f ? Vector3.Right : Vector3.Up; var w = d.Cross(u); Vector3 a = (d - u - w) / 2, b = (d + u - w) / 2, c = (d + u + w) / 2, e = (d - u + w) / 2;
            v.AddRange([a, c, b, a, e, c]); for (int i = 0; i < 6; i++) n.Add(d);
        }
        return Commit(v, n);
    }
    static ArrayMesh MakeCyl(int s)
    {
        List<Vector3> v = [], n = [];
        for (int i = 0; i < s; i++)
        {
            float a = i * MathF.Tau / s, b = (i + 1) * MathF.Tau / s; Vector3 p = new(MathF.Cos(a), 0, MathF.Sin(a)), q = new(MathF.Cos(b), 0, MathF.Sin(b)), h = Vector3.Up * .5f;
            v.AddRange([p / 2 - h, q / 2 + h, p / 2 + h, p / 2 - h, q / 2 - h, q / 2 + h]); n.AddRange([p, q, p, p, q, q]);
            v.AddRange([h, p / 2 + h, q / 2 + h]); n.AddRange([Vector3.Up, Vector3.Up, Vector3.Up]);
        }
        return Commit(v, n);
    }
    static ArrayMesh MakeCard()
    {
        Vector3 a = new(-.5f, -.5f, 0), b = new(.5f, -.5f, 0), c = new(.5f, .5f, 0), d = new(-.5f, .5f, 0);
        return Commit([a, c, b, a, d, c], [.. Enumerable.Repeat(Vector3.Back, 6)], [new(0, 1), new(1, 0), new(1, 1), new(0, 1), new(0, 0), new(1, 0)]);
    }
    /// <summary>Solid of revolution, unit height, from (height, radius) pairs. Used for cooling towers and insulators.</summary>
    public static ArrayMesh Lathe(int s, params (float y, float r)[] p)
    {
        List<Vector3> v = [], n = [];
        for (int k = 0; k + 1 < p.Length; k++)
            for (int i = 0; i < s; i++)
            {
                float a = i * MathF.Tau / s, b = (i + 1) * MathF.Tau / s; Vector3 A(float t, int j) => new(MathF.Cos(t) * p[j].r, p[j].y, MathF.Sin(t) * p[j].r);
                float dy = p[k + 1].y - p[k].y, dr = p[k + 1].r - p[k].r; Vector3 N(float t) => new Vector3(MathF.Cos(t) * dy, -dr, MathF.Sin(t) * dy).Normalized();
                v.AddRange([A(a, k), A(b, k + 1), A(a, k + 1), A(a, k), A(b, k), A(b, k + 1)]); n.AddRange([N(a), N(b), N(a), N(a), N(b), N(b)]);
            }
        return Commit(v, n);
    }
}
