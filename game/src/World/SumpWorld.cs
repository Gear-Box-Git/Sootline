using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Everything seen on a water course: the sea and the drowned oil field. WorldEnv owns sky, sun and haze. Visual only.
/// Obstacle looks: rigleg, hull (a row becomes one long wreck), tanker, pile, wreck.
/// Landmark looks: rig, tanker, crane, pumpjack, tank, sunkentank, flareboom, wreckyard, lighthouse, smoke.
/// Landmark.Size is deck length for rig, hull length for tanker, height for crane and pumpjack, diameter for tank, and
/// plume height for smoke. YawDeg turns the piece from the course direction. A rig set within the course (Lat inside the
/// half width) gets no legs of its own: its deck stands on the "rigleg" obstacles around it.
/// </summary>
public static class SumpWorld
{
    /// <summary>The lighthouse the last race ends at.</summary>
    public const string LastLight = "The Last Light";
    public static Node3D Build(RaceSim sim)
    {
        var root = new Node3D { Name = "Sump" }; var course = sim.Course;
        var water = new WaterView(sim); var kit = new Dresser(root, course, water, sim.Water!.BaseY, sim.Config.Class);
        kit.Hulls(); foreach (var o in course.Obstacles) if (o.Look != "hull") kit.Solid(o);
        foreach (var m in course.Landmarks) if (course.Main.At(m.S).Kind == SurfaceKind.Water) kit.Mark(m);
        kit.Decks();
        kit.Horizon(); kit.Edges(); kit.Turns(); kit.Finish();
        if (course.Gates.Length > 0) root.AddChild(new GateBuoys(sim, water));
        root.AddChild(water); return root;
    }
    /// <summary>Places scenery and gathers repeated pieces into shared meshes.</summary>
    sealed class Dresser(Node3D root, Course course, WaterView water, float baseY, SpeedClass cls)
    {
        readonly ShaderMaterial _metal = new() { Shader = GD.Load<Shader>("res://shaders/water_metal.gdshader") };
        readonly List<Transform3D> _flames = [], _smoke = [], _beams = []; readonly Dictionary<string, (ArrayMesh mesh, Vector3[] flares)> _cache = [];
        readonly RandomNumberGenerator _r = new() { Seed = (ulong)course.SceneSeed }; int _n;

        void Put(ArrayMesh m, Transform3D t, float far = 0) => root.AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = _metal, Transform = t, VisibilityRangeEnd = far });
        Transform3D Spot(float s, float lat, float yaw)
        {
            var f = course.Main.At(s); var p = (f.Pos + f.Right * lat).G(); p.Y = baseY; var d = new Vector3(f.Fwd.X, 0, f.Fwd.Z).Normalized();
            return new(Basis.LookingAt(d, Vector3.Up) * new Basis(Vector3.Up, Mathf.DegToRad(yaw)), p);
        }
        public void Solid(Obstacle o)
        {
            float r = o.Radius, h = o.Height; int seed = _n++; string key = $"{o.Look}{r}{h}{seed % 3}";
            if (!_cache.TryGetValue(key, out var c))
                _cache[key] = c = (o.Look switch { "pile" => SumpModels.Pile(r, h, seed), "tanker" => SumpModels.HullStump(r, h, seed), "wreck" => SumpModels.Wreck(r, h, seed), _ => SumpModels.RigLeg(r, h) }, []);
            Put(c.mesh, new(new Basis(Vector3.Up, o.Look == "rigleg" ? 0 : seed * 1.7f), new(o.Pos.X, baseY, o.Pos.Z))); water.Collar(new(o.Pos.X, o.Pos.Z), r);
        }
        /// <summary>Joins neighbouring hull sections into one wreck each.</summary>
        public void Hulls()
        {
            var row = new List<Obstacle>(); foreach (var o in course.Obstacles) { if (o.Look != "hull") continue; if (row.Count > 0 && (row[^1].Pos - o.Pos).Length() > o.Radius * 2.2f) { Flush(); } row.Add(o); } Flush();
            void Flush()
            {
                if (row.Count == 0) return; var o = row[0]; var at = new Vector3(o.Pos.X, baseY, o.Pos.Z); int seed = _n++;
                Put(SumpMarks.HullRow([.. row.Select(q => new Vector3(q.Pos.X - o.Pos.X, 0, q.Pos.Z - o.Pos.Z))], o.Radius, o.Height, seed), new(Basis.Identity, at)); foreach (var q in row) water.Collar(new(q.Pos.X, q.Pos.Z), q.Radius); row.Clear();
            }
        }
        /// <summary>A ship under every stretch of road that stands in the sea on a branch.</summary>
        public void Decks()
        {
            foreach (var r in course.Routes) if (!r.IsMain) for (int i = 0; i < r.Samples.Length; i++)
                    {
                        if (r.Samples[i].Kind != SurfaceKind.Road) continue; int j = i; while (j + 1 < r.Samples.Length && r.Samples[j + 1].Kind == SurfaceKind.Road) j++;
                        if (r.Samples.Any(s => s.Kind == SurfaceKind.Water)) { Put(SumpMarks.DeckHull(r, i, j, baseY), Transform3D.Identity); for (int q = i; q <= j; q += 6) { var s = r.Samples[q]; water.Collar(new(s.Pos.X, s.Pos.Z), s.Half + 1); } }
                        i = j;
                    }
        }
        void Burn(Vector3 p, float size) { _flames.Add(new(Basis.Identity.Scaled(Vector3.One * size * .24f), p)); Smoke(p + Vector3.Up * size * .1f, size * 2.6f); }
        public void Mark(Landmark m)
        {
            var t = Spot(m.S, m.Lat, m.YawDeg); int seed = _n++;
            switch (m.Look)
            {
                case "rig":
                    bool over = MathF.Abs(m.Lat) < course.Main.At(m.S).Half; float deck = m.Size * .42f;
                    if (over) foreach (var o in course.Obstacles) if (o.Look == "rigleg" && new Vector2(o.Pos.X - t.Origin.X, o.Pos.Z - t.Origin.Z).Length() < m.Size) deck = o.Height;
                    Rig(m.Size, deck, !over, seed % 3, t); break;
                case "tanker": Put(SumpModels.Tanker(m.Size, seed), t); for (float z = -.42f; z <= .46f; z += .08f) { var p = t * new Vector3(0, 0, z * m.Size); water.Collar(new(p.X, p.Z), m.Size * .085f * Mathf.Min(1, 1.2f + z)); } break;
                case "crane": Put(SumpModels.Crane(m.Size, seed), t); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * .15f); break;
                case "pumpjack": Put(SumpModels.PumpJack(m.Size, seed), t); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * .3f); break;
                case "tank": case "sunkentank": Put(SumpModels.Tank(m.Size, seed), t); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * .5f); break;
                case "flareboom": Put(SumpMarks.FlareBoom(m.Size, seed, out var fl), t); foreach (var f in fl) Burn(t * f, m.Size * 2.1f); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * .3f); break;
                case "lighthouse":
                    // The one the last race runs at stands beyond its finish and is built taller.
                    float big = m.Name == LastLight ? 3.1f : 1; Put(SumpMarks.Lighthouse(m.Size * big, seed, out float lamp), t); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * big * .45f); _beams.Add(new(Basis.Identity.Scaled(Vector3.One * (big > 1 ? 900 : 260)), t.Origin + Vector3.Up * lamp)); break;
                case "wreckyard":
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.Tau / 6 + seed, q = m.Size * (i % 2 == 0 ? .30f : .20f); var o = t * new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q); float len = m.Size * (.42f + .07f * (i % 3));
                        // Every second ship stands on its stern with the bow in the air.
                        var b = new Basis(Vector3.Up, a * 2.3f) * (i % 2 == 0 ? new Basis(Vector3.Right, .55f + .12f * i) : new Basis(Vector3.Back, .25f * (i - 2))); Put(SumpModels.Tanker(len, seed + i), new(b, o + (i % 2 == 0 ? Vector3.Up * len * .10f : Vector3.Down * len * .015f))); water.Collar(new(o.X, o.Z), len * .16f);
                    }
                    break;
                case "smoke": Smoke(t.Origin, m.Size); break;
            }
        }
        void Rig(float size, float deck, bool legs, int seed, Transform3D t)
        {
            string key = $"rig{size:F0}/{deck:F0}/{legs}/{seed}";
            if (!_cache.TryGetValue(key, out var c)) { var m = SumpModels.Rig(size, deck, legs, seed, out var f); _cache[key] = c = (m, f); }
            Put(c.mesh, t); foreach (var f in c.flares) Burn(t * f, size);
            if (legs) for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) { var p = t * new Vector3(x * size * .39f, 0, z * size * .26f); water.Collar(new(p.X, p.Z), size * .04f); }
        }
        void Smoke(Vector3 p, float h) => _smoke.Add(new(Basis.Identity.Scaled(Vector3.One * h), p));

        bool Clear(Vector3 p, float room)
        {
            // Nothing may stand between the last straight and The Last Light, nor crowd its foot.
            foreach (var m in course.Landmarks) if (m.Name == LastLight)
                {
                    var q = Spot(m.S, m.Lat, 0).Origin; var a = course.Main.At(course.Main.Length - 900).Pos.G(); var ab = new Vector2(q.X - a.X, q.Z - a.Z); var ap = new Vector2(p.X - a.X, p.Z - a.Z); float k = Mathf.Clamp(ap.Dot(ab) / ab.LengthSquared(), 0, 1.25f); if ((ap - ab * k).Length() < room + 95) return false;
                }
            foreach (var r in course.Routes) for (int i = 0; i < r.Samples.Length; i += 4) { var s = r.Samples[i]; float d = new Vector2(s.Pos.X - p.X, s.Pos.Z - p.Z).Length(); if (d < s.Half + room) return false; }
            return true;
        }
        /// <summary>Fills the sea beyond the course so there is always a silhouette against the haze.</summary>
        public void Horizon()
        {
            // Only along the wet part: the last race spends most of its length on land.
            var wet = new List<float>(); for (float s = 0; s < course.Main.Length; s += 25) if (course.Main.At(s).Kind == SurfaceKind.Water) wet.Add(s); if (wet.Count == 0) return;
            float Any() => wet[_r.RandiRange(0, wet.Count - 1)]; float share = wet.Count * 25 / 4800f; int rigs = 0, small = 0, near = (int)(6 * share), far = (int)(9 * share), little = (int)(26 * share);
            for (int i = 0; i < 500 && rigs < near + far; i++)
            {
                // The first few stand close enough to loom over the course.
                bool close = rigs < near; var t = Spot(Any(), (_r.Randf() < .5f ? -1 : 1) * (close ? _r.RandfRange(125, 215) : _r.RandfRange(280, 760)), _r.RandfRange(-60, 60)); if (!Clear(t.Origin, close ? 58 : 130) || !Apart(t.Origin, close ? 120 : 200)) continue;
                if (++rigs % 4 == 0) { if (Clear(t.Origin, 100)) Put(SumpModels.Tanker(_r.RandfRange(150, 210), rigs), t); } else Rig(rigs % 2 == 0 ? 62 : 84, rigs % 2 == 0 ? 25 : 34, true, rigs % 3, t);
            }
            for (int i = 0; i < 300 && small < little; i++)
            {
                var t = Spot(Any(), (_r.Randf() < .5f ? -1 : 1) * _r.RandfRange(75, 210), _r.RandfRange(0, 360)); int k = small % 5; if (!Clear(t.Origin, k == 2 ? 62 : 22) || !Apart(t.Origin, 45)) continue; small++; float size = _r.RandfRange(13, 21); string key = $"s{small % 10}";
                if (!_cache.TryGetValue(key, out var c)) _cache[key] = c = (k switch { 0 or 3 => SumpModels.PumpJack(size, small), 1 => SumpModels.Tank(size * 1.3f, small), 2 => SumpModels.Crane(size * 2.7f, small), _ => SumpModels.Wreck(size * .5f, size * .6f, small) }, []);
                Put(c.mesh, t, 1300); water.Collar(new(t.Origin.X, t.Origin.Z), size * .35f);
            }
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + _r.Randf(); var s = course.Main.At(wet[wet.Count * i / 4]).Pos; Smoke(new(s.X + Mathf.Cos(a) * 1500, baseY, s.Z + Mathf.Sin(a) * 1500), _r.RandfRange(420, 700)); }
        }
        bool Apart(Vector3 p, float room) { foreach (var c in root.GetChildren()) if (c is MeshInstance3D m && new Vector2(m.Position.X - p.X, m.Position.Z - p.Z).Length() < room) return false; return true; }

        /// <summary>Small lit marks along both edges, on the water stretches only.</summary>
        public void Edges()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var list = new List<Transform3D>(); int n = Math.Max(4, (int)(course.LapLength / 46));
                for (int i = 0; i < n; i++)
                {
                    float s = course.LapLength * i / n; var f = course.Main.At(s); if (f.Kind != SurfaceKind.Water) continue; var t = Spot(s, side * (f.Half + 1.5f), 0);
                    if (course.Obstacles.Any(o => new Vector2(o.Pos.X - t.Origin.X, o.Pos.Z - t.Origin.Z).Length() < o.Radius + 3) || InMouth(t.Origin)) continue; list.Add(t);
                }
                root.AddChild(Many(SumpModels.EdgeBuoy(side < 0), water.Share(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_float.gdshader") }), list, false));
            }
        }
        bool Open(Route r) => !r.IsMain && r.MinClass <= cls;
        /// <summary>True on the path of an open alternate route, so the marks of the main course do not block the way in or out.</summary>
        bool InMouth(Vector3 p) => course.Routes.Any(r => Open(r) && r.Samples.Any(s => s.Kind == SurfaceKind.Water && new Vector2(s.Pos.X - p.X, s.Pos.Z - p.Z).Length() < s.Half + 3));
        /// <summary>A lit gantry over the mouth of every alternate route on water, and amber marks along both its edges.</summary>
        public void Turns()
        {
            var list = new List<Transform3D>(); Material Float() => water.Share(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_float.gdshader") });
            foreach (var r in course.Routes)
            {
                if (!Open(r)) continue; bool mouth = false; float last = -99;
                for (float s = 0; s < r.Length; s += 4)
                {
                    var f = r.At(s); var m = course.Main.At(course.Main.Project(f.Pos, r.ToMain(s))); float lat = System.Numerics.Vector3.Dot(f.Pos - m.Pos, m.Right); if (f.Kind != SurfaceKind.Water || MathF.Abs(lat) < m.Half + f.Half + 3) continue;
                    Vector3 At(float x) { var p = (f.Pos + f.Right * x).G(); p.Y = baseY; return p; } var b = Basis.LookingAt(new Vector3(f.Fwd.X, 0, f.Fwd.Z).Normalized(), Vector3.Up);
                    if (!mouth && s < r.Length / 2) { root.AddChild(Many(SumpModels.TurnGantry(f.Half + 2.5f, MathF.Sign(lat)), Float(), [new(b, At(0))], true)); mouth = true; last = s; continue; }
                    if (s - last < 46) continue; last = s; foreach (float x in new[] { -f.Half - 1.5f, f.Half + 1.5f }) { var p = At(x); if (!course.Obstacles.Any(o => new Vector2(o.Pos.X - p.X, o.Pos.Z - p.Z).Length() < o.Radius + 3)) list.Add(new(b, p)); }
                }
            }
            if (list.Count > 0) root.AddChild(Many(SumpModels.TurnBuoy(), Float(), list, false));
        }
        public void Finish()
        {
            root.AddChild(Many(new QuadMesh { Size = new(1, 1) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_flame.gdshader"), RenderPriority = 2 }, _flames, false));
            root.AddChild(Many(new QuadMesh { Size = new(1, 1), SubdivideDepth = 14 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_smoke.gdshader"), RenderPriority = 1 }, _smoke, false));
            if (_beams.Count > 0) root.AddChild(Many(new QuadMesh { Size = new(1, 1), SubdivideWidth = 15 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_beam.gdshader"), RenderPriority = 2 }, _beams, false));
        }
    }
    /// <summary>One draw for many copies. Each copy gets its own seed in custom data.</summary>
    internal static MultiMeshInstance3D Many(Mesh mesh, Material mat, List<Transform3D> at, bool shadow)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = at.Count };
        for (int i = 0; i < at.Count; i++) { mm.SetInstanceTransform(i, at[i]); mm.SetInstanceCustomData(i, new Color(i * .381966f % 1f, 0, 0)); }
        return new() { Multimesh = mm, MaterialOverride = mat, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-6000, -60, -6000), new(12000, 1500, 12000)) };
    }
}

/// <summary>Paired lit buoys at every gate, plus a sign over each player's next gate that only that player's view draws.</summary>
public partial class GateBuoys : Node3D
{
    /// <summary>Render layers 17 to 20 belong to players 1 to 4.</summary>
    const int FirstLayer = 16;
    readonly RaceSim _sim; readonly (Transform3D l, Transform3D r)[] _at; (Craft craft, Node3D left, Node3D right)[] _signs; bool _masked;
    public GateBuoys(RaceSim sim, WaterView water)
    {
        _sim = sim; Name = "Gates"; var main = sim.Course.Main; float y = sim.Water!.BaseY;
        _at = [.. sim.Course.Gates.Select(g =>
        {
            var f = main.At(g.S); var b = Basis.LookingAt(new Vector3(f.Fwd.X, 0, f.Fwd.Z).Normalized(), Vector3.Up); Vector3 P(float lat) { var p = (f.Pos + f.Right * lat).G(); p.Y = y; return p; }
            // Two metres outside the scoring line, so a craft that just makes it does not clip the paint.
            return (new Transform3D(b, P(g.Lat - g.HalfGap - 2)), new Transform3D(b, P(g.Lat + g.HalfGap + 2)));
        })];
        var shader = GD.Load<Shader>("res://shaders/water_float.gdshader");
        for (int s = 0; s < 2; s++) AddChild(SumpWorld.Many(SumpModels.GateBuoy(s == 0), water.Share(new ShaderMaterial { Shader = shader }), [.. _at.Select(a => s == 0 ? a.l : a.r)], true));
        var sign = GD.Load<Shader>("res://shaders/water_sign.gdshader"); ArrayMesh ml = SumpModels.NextSign(true), mr = SumpModels.NextSign(false);
        var a = water.Share(new ShaderMaterial { Shader = sign }); a.SetShaderParameter("u_side", 1f); var c = water.Share(new ShaderMaterial { Shader = sign }); c.SetShaderParameter("u_side", -1f);
        // One pair for everybody until it is known who looks on. Then each pane keeps its own.
        _signs = [.. sim.Craft.Select(x =>
        {
            MeshInstance3D Make(Mesh m, Material mat) { var n = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Layers = 1u << FirstLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-30, -10, -30), new(60, 60, 60)) }; AddChild(n); return n; }
            return (x, (Node3D)Make(ml, a), (Node3D)Make(mr, c));
        })];
    }
    public override void _Process(double delta)
    {
        if (!_masked) Mask();
        foreach (var (craft, left, right) in _signs)
        {
            bool on = craft.Active && !craft.Finished && (_masked || craft.Index == 0); left.Visible = right.Visible = on; if (!on) continue;
            var (l, r) = _at[craft.NextGate]; left.Transform = l; right.Transform = r;
        }
    }
    /// <summary>Hides each player's signs from the other players' cameras.</summary>
    void Mask()
    {
        Node? n = this; while (n != null && n is not RaceView) n = n.GetParent();
        if (n is not RaceView race || race.Panes.Length == 0) return;
        foreach (var (craft, left, right) in _signs) { int k = Array.FindIndex(race.Panes, p => p.Craft == craft); if (k < 0) { left.QueueFree(); right.QueueFree(); } else foreach (var m in new[] { left, right }) ((MeshInstance3D)m).Layers = 1u << (FirstLayer + k); }
        _signs = [.. _signs.Where(s => Array.Exists(race.Panes, p => p.Craft == s.Item1))];
        for (int k = 0; k < race.Panes.Length; k++) for (int i = 0; i < 4; i++) race.Panes[k].Camera.SetCullMaskValue(FirstLayer + 1 + i, i == k);
        _masked = true;
    }
}
