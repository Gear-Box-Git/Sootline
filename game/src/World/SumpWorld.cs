using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Everything seen on a water course: sky, sea and the drowned oil field. Visual only.
/// Obstacle looks: rigleg, tanker, pile, wreck. Landmark looks: rig, tanker, crane, pumpjack, tank, smoke.
/// Landmark.Size is deck length for rig, hull length for tanker, height for crane and pumpjack, diameter for tank, and
/// plume height for smoke. YawDeg turns the piece from the course direction. A rig set within the course (Lat inside the
/// half width) gets no legs of its own: its deck stands on the "rigleg" obstacles around it.
/// </summary>
public static class SumpWorld
{
    /// <summary>Direction toward the sun. The shaders hold the same constant.</summary>
    public static readonly Vector3 Sun = new(.4461f, .1736f, -.8780f);

    public static Node3D Build(RaceSim sim)
    {
        var root = new Node3D { Name = "Sump" }; var course = sim.Course;
        root.AddChild(Air()); root.AddChild(SunLight());
        var water = new WaterView(sim); var kit = new Dresser(root, course, water, sim.Water!.BaseY);
        foreach (var o in course.Obstacles) kit.Solid(o);
        foreach (var m in course.Landmarks) kit.Mark(m);
        kit.Horizon(); kit.Edges(); kit.Finish();
        if (course.Gates.Length > 0) root.AddChild(new GateBuoys(sim, water));
        root.AddChild(water); return root;
    }
    static DirectionalLight3D SunLight() => new()
    {
        Basis = Basis.LookingAt(-Sun, Vector3.Up), LightColor = new(1f, .86f, .62f), LightEnergy = 1.7f, ShadowEnabled = true, DirectionalShadowMaxDistance = 260,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, LightAngularDistance = 1.2f, ShadowBlur = 1.5f
    };
    static WorldEnvironment Air() => new()
    {
        Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_sky.gdshader") }, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.5f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.35f, TonemapWhite = 6,
            GlowEnabled = true, GlowIntensity = .55f, GlowStrength = 1.05f, GlowBloom = .04f, GlowHdrThreshold = 1.1f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = .0011f, FogAerialPerspective = 1, FogSkyAffect = 0, FogLightColor = new("8b8c78"),
        }
    };

    /// <summary>Places scenery and gathers repeated pieces into shared meshes.</summary>
    sealed class Dresser(Node3D root, Course course, WaterView water, float baseY)
    {
        readonly ShaderMaterial _metal = new() { Shader = GD.Load<Shader>("res://shaders/water_metal.gdshader") };
        readonly List<Transform3D> _flames = [], _smoke = []; readonly Dictionary<string, (ArrayMesh mesh, Vector3[] flares)> _cache = [];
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
                case "tank": Put(SumpModels.Tank(m.Size, seed), t); water.Collar(new(t.Origin.X, t.Origin.Z), m.Size * .5f); break;
                case "smoke": Smoke(t.Origin, m.Size); break;
            }
        }
        void Rig(float size, float deck, bool legs, int seed, Transform3D t)
        {
            string key = $"rig{size:F0}/{deck:F0}/{legs}/{seed}";
            if (!_cache.TryGetValue(key, out var c)) { var m = SumpModels.Rig(size, deck, legs, seed, out var f); _cache[key] = c = (m, f); }
            Put(c.mesh, t); foreach (var f in c.flares) { var p = t * f; _flames.Add(new(Basis.Identity.Scaled(Vector3.One * size * .24f), p)); Smoke(p + Vector3.Up * size * .1f, size * 2.6f); }
            if (legs) for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) { var p = t * new Vector3(x * size * .39f, 0, z * size * .26f); water.Collar(new(p.X, p.Z), size * .04f); }
        }
        void Smoke(Vector3 p, float h) => _smoke.Add(new(Basis.Identity.Scaled(Vector3.One * h), p));

        bool Clear(Vector3 p, float room)
        {
            foreach (var r in course.Routes) for (int i = 0; i < r.Samples.Length; i += 4) { var s = r.Samples[i]; float d = new Vector2(s.Pos.X - p.X, s.Pos.Z - p.Z).Length(); if (d < s.Half + room) return false; }
            return true;
        }
        /// <summary>Fills the sea beyond the course so there is always a silhouette against the haze.</summary>
        public void Horizon()
        {
            var L = course.LapLength; int rigs = 0, small = 0;
            for (int i = 0; i < 160 && rigs < 9; i++) { var t = Spot(_r.Randf() * L, (_r.Randf() < .5f ? -1 : 1) * _r.RandfRange(260, 760), _r.RandfRange(-60, 60)); if (!Clear(t.Origin, 150) || !Apart(t.Origin, 210)) continue; if (++rigs % 4 == 0) Put(SumpModels.Tanker(_r.RandfRange(150, 210), rigs), t); else Rig(rigs % 2 == 0 ? 62 : 84, rigs % 2 == 0 ? 25 : 34, true, rigs % 3, t); }
            for (int i = 0; i < 240 && small < 30; i++)
            {
                var t = Spot(_r.Randf() * L, (_r.Randf() < .5f ? -1 : 1) * _r.RandfRange(75, 210), _r.RandfRange(0, 360)); if (!Clear(t.Origin, 22) || !Apart(t.Origin, 45)) continue; int k = small++ % 5; float size = _r.RandfRange(12, 19); string key = $"s{small % 10}";
                if (!_cache.TryGetValue(key, out var c)) _cache[key] = c = (k switch { 0 or 3 => SumpModels.PumpJack(size, small), 1 => SumpModels.Tank(size * 1.3f, small), 2 => SumpModels.Crane(size * 2.7f, small), _ => SumpModels.Wreck(size * .5f, size * .6f, small) }, []);
                Put(c.mesh, t, 1500); water.Collar(new(t.Origin.X, t.Origin.Z), size * .35f);
            }
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + _r.Randf(); var s = course.Main.At(L * i / 4).Pos; Smoke(new(s.X + Mathf.Cos(a) * 1500, baseY, s.Z + Mathf.Sin(a) * 1500), _r.RandfRange(420, 700)); }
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
                    if (course.Obstacles.Any(o => new Vector2(o.Pos.X - t.Origin.X, o.Pos.Z - t.Origin.Z).Length() < o.Radius + 3)) continue; list.Add(t);
                }
                root.AddChild(Many(SumpModels.EdgeBuoy(side < 0), water.Share(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_float.gdshader") }), list, false));
            }
        }
        public void Finish()
        {
            root.AddChild(Many(new QuadMesh { Size = new(1, 1) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_flame.gdshader"), RenderPriority = 2 }, _flames, false));
            root.AddChild(Many(new QuadMesh { Size = new(1, 1), SubdivideDepth = 14 }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_smoke.gdshader"), RenderPriority = 1 }, _smoke, false));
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
    readonly RaceSim _sim; readonly (Transform3D l, Transform3D r)[] _at; readonly (Craft craft, Node3D left, Node3D right)[] _signs; bool _masked;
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
        var who = sim.Craft.Where(x => x.Player >= 0).ToArray(); if (who.Length == 0) who = [sim.Craft[0]];
        _signs = [.. who.Select(x =>
        {
            uint layer = 1u << (FirstLayer + Math.Max(0, x.Player)); MeshInstance3D Make(Mesh m, Material mat) { var n = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Layers = layer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-30, -10, -30), new(60, 60, 60)) }; AddChild(n); return n; }
            return (x, (Node3D)Make(ml, a), (Node3D)Make(mr, c));
        })];
    }
    public override void _Process(double delta)
    {
        if (!_masked) Mask();
        foreach (var (craft, left, right) in _signs)
        {
            bool on = craft.Active && !craft.Finished; left.Visible = right.Visible = on; if (!on) continue;
            var (l, r) = _at[craft.NextGate]; left.Transform = l; right.Transform = r;
        }
    }
    /// <summary>Hides each player's signs from the other players' cameras.</summary>
    void Mask()
    {
        Node? n = this; while (n != null && n is not RaceView) n = n.GetParent();
        if (n is not RaceView race || race.Panes.Length == 0) return;
        foreach (var p in race.Panes) for (int i = 0; i < 4; i++) p.Camera.SetCullMaskValue(FirstLayer + 1 + i, i == Math.Max(0, p.Craft.Player));
        _masked = true;
    }
}
