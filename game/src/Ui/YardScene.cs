using Godot;
using Sootline.Core;
namespace Sootline.Game;

public enum YardShot : byte { Title, Hub, Part, Shop, Paint, Board, Crew, Bench, Door, Join }

/// <summary>
/// Yard 9 in 3D: the shed, the street in front of it and Seven's craft on blocks. Every menu plays in front of it; the camera moves between fixed places.
/// The still light is baked (tools/art/yard.py). The lamp over the craft and the welder are real lights.
/// </summary>
public partial class YardScene : Node3D, IStageScene
{
    const string Dir = "res://assets/models/yard/";
    public static readonly Vector3 CraftAt = new(0, 1.4f, 0), HookAt = new(-1.2f, 5.5f, 2f);
    readonly Camera3D _cam = new() { Fov = 46, Near = .1f, Far = 400 }; public Camera3D Camera => _cam;
    readonly SpotLight3D _key = new() { Position = new(-1.6f, 5.25f, -1.4f), RotationDegrees = new(-90, 0, 0), SpotRange = 13, SpotAngle = 68, SpotAngleAttenuation = .7f, SpotAttenuation = .7f, LightColor = new("ffc083"), LightEnergy = 11, LightSpecular = .7f, ShadowEnabled = true, ShadowBias = .03f, ShadowBlur = 1.4f, LightSize = .12f };
    readonly OmniLight3D _fill = new() { Position = new(-7.5f, 3.4f, -7), OmniRange = 17, LightColor = new("8fa9b8"), LightEnergy = 1.5f, LightSpecular = .5f, ShadowEnabled = false }, _back = new() { Position = new(5.5f, 4.2f, 6.5f), OmniRange = 13, LightColor = new("ff9a55"), LightEnergy = 2.2f, LightSpecular = .6f };
    readonly OmniLight3D _arc = new() { OmniRange = 13, LightColor = new("b9d4ff"), LightEnergy = 0, LightSpecular = 1, ShadowEnabled = false, OmniAttenuation = 1.1f };
    readonly OmniLight3D _street = new() { Position = new(-6, 6.6f, -15.5f), OmniRange = 17, LightColor = new("ffb26a"), LightEnergy = 0, LightSpecular = .8f };
    GpuParticles3D _sparks = null!; MeshInstance3D _spot = null!; Node3D _hanger = null!, _load = null!; Node3D? _piece; MeshInstance3D _chain = null!, _rain = null!;
    ShaderMaterial _in = null!, _out = null!; readonly List<CraftVisual> _guests = [];
    CraftVisual _seven = null!; float _t, _weld, _flicker = 1, _drop, _dropTo, _move = 1, _moveTime = 1; Vector3 _weldAt; Transform3D _from, _to; float _fovFrom = 46, _fovTo = 46; Action? _landed; YardShot _shot;
    public CraftVisual Seven => _seven; public YardShot Shot => _shot; public string? Hanging { get; private set; }

    public override void _Ready()
    {
        var set = GD.Load<PackedScene>(Dir + "yard.glb").Instantiate<Node3D>(); AddChild(set);
        ShaderMaterial M(string? light, float wet) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/yard.gdshader") }; m.SetShaderParameter("grunge", GD.Load<Texture2D>("res://assets/textures/world/grunge.png")); m.SetShaderParameter("wet", wet); m.SetShaderParameter("baked", light == null ? 0f : 1f); if (light != null) m.SetShaderParameter("light", GD.Load<Texture2D>(Dir + light)); return m; }
        void Dress(string n, ShaderMaterial m, bool shadow) { var g = set.GetNode<MeshInstance3D>(n); g.MaterialOverride = m; g.CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; }
        Dress("In", _in = M("light_in.png", 0), true); Dress("Out", _out = M("light_out.png", 1), false); var plain = M(null, 0); Dress("Far", plain, false); Dress("Lamps", plain, false);
        AddChild(_key); AddChild(_fill); AddChild(_back); AddChild(_arc); AddChild(_street); AddChild(_cam);
        Sign(new(0, 6.78f, -9.5f), new(6.6f, 1.62f), 8, 1.5f, 180); Sign(new(-8.4f, 3.4f, -9.62f), new(2.0f, 1.0f), 12, .5f, 180); Sign(new(7.4f, 2.9f, -9.62f), new(2.0f, 1.0f), 9, .4f, 180); Sign(new(4.6f, 3.9f, 8.62f), new(2.4f, 1.2f), 4, .25f, 180); Sign(new(10.7f, 3.7f, 2.2f), new(2.2f, 1.1f), 5, .3f, -90);
        AddChild(_seven = CraftVisual.CreateDisplay(MetaRules.Seven, CraftLook.Default(MetaRules.Seven))); _seven.Position = CraftAt; _seven.SetWetness(.04f);
        AddChild(_hanger = new Node3D { Position = HookAt }); _hanger.AddChild(_load = new Node3D());
        _hanger.AddChild(_chain = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .018f, BottomRadius = .018f, Height = 1, RadialSegments = 6, Rings = 1 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new("2a2622"), Roughness = .5f, Metallic = .6f } });
        Weldery(); Rain(); Hang(null); Go(YardShot.Title, true); Tune();
        _cam.Environment = Air();
    }
    public static Godot.Environment Air() => new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(.055f, .042f, .032f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("8c7a66"), AmbientLightEnergy = .16f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
        TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.7f, GlowEnabled = true, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive, GlowHdrThreshold = 1.1f, GlowIntensity = .5f, GlowStrength = 1.05f, GlowBloom = .015f, GlowHdrScale = 1.6f,
    };
    public void Tune()
    {
        int q = Settings.Quality; if (_cam.Environment is { } e) { e.SsrEnabled = q == 2; e.SsrMaxSteps = 40; e.SsrFadeIn = .1f; e.SsrFadeOut = 1.5f; e.SsaoEnabled = q > 0; e.SsaoRadius = 1.1f; e.SsaoIntensity = 2.4f; e.SsaoLightAffect = .35f; }
        _key.ShadowEnabled = q > 0; _rain.Visible = q > 0;
    }

    void Sign(Vector3 at, Vector2 size, int cell, float glow, float yaw)
    {
        var uv = new Vector2(cell % 4 / 4f, cell / 4 / 8f); var tex = GD.Load<Texture2D>("res://assets/textures/world/signs.png");
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = size }, Position = at, RotationDegrees = new(0, yaw, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { AlbedoTexture = tex, Uv1Scale = new(.25f, .125f, 1), Uv1Offset = new(uv.X, uv.Y, 0), Roughness = .6f, EmissionEnabled = true, EmissionTexture = tex, EmissionEnergyMultiplier = glow, Emission = Colors.Black, EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
    }

    // ---------------------------------------------------------------- the welder
    void Weldery()
    {
        var curve = new Curve(); curve.AddPoint(new(0, 1)); curve.AddPoint(new(.6f, .8f)); curve.AddPoint(new(1, 0));
        var pm = new ParticleProcessMaterial { Direction = new(-.5f, .75f, -.5f), Spread = 62, InitialVelocityMin = .8f, InitialVelocityMax = 4.6f, Gravity = new(0, -9.8f, 0), ScaleMin = .5f, ScaleMax = 1.3f, ScaleCurve = new CurveTexture { Curve = curve }, DampingMin = .2f, DampingMax = .8f, CollisionMode = ParticleProcessMaterial.CollisionModeEnum.Disabled };
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/yard_spark.gdshader") };
        AddChild(_sparks = new GpuParticles3D { Amount = 130, Lifetime = 1.0, Explosiveness = .12f, Randomness = .7f, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = new(.028f, .075f), Material = mat }, TransformAlign = GpuParticles3D.TransformAlignEnum.ZBillboardYToVelocity, Emitting = false, VisibilityAabb = new(new(-5, -5, -5), new(10, 10, 10)), LocalCoords = false });
        AddChild(_spot = new MeshInstance3D { Mesh = new QuadMesh { Size = new(.62f, .62f) }, Visible = false, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new(3.4f, 4.2f, 5.6f), AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f), FillTo = new(.5f, 0), Gradient = new Gradient { Offsets = [0, .16f, .4f, 1], Colors = [Colors.White, new(.5f, .5f, .5f), new(.06f, .06f, .06f), Colors.Black] } }, NoDepthTest = false } });
    }
    /// <summary>Welds for a while at a place on the craft. slot picks the place.</summary>
    public void Weld(PartSlot slot, float seconds, bool sound = true)
    {
        _weldAt = CraftAt + slot switch { PartSlot.Main => new(-1.75f, .15f, -.05f), PartSlot.Second => new(1.3f, .2f, .5f), PartSlot.Pod => new(-2.2f, .05f, -.2f), PartSlot.Nose => new(-.42f, .1f, -1.5f), PartSlot.Wing => new(-.75f, -.25f, -2.6f), PartSlot.Fin => new(.15f, .75f, 1.1f), PartSlot.Coil => new(-.45f, .55f, .5f), PartSlot.Rack => new(-.6f, .1f, -.6f), _ => new(-.2f, .9f, 1f) };
        _weld = Math.Max(_weld, seconds); _arc.Position = _weldAt + new Vector3(-.25f, .15f, -.25f); _sparks.Position = _weldAt; _spot.Position = _weldAt + new Vector3(-.05f, 0, -.05f); if (sound) Sound.Ui("weld");
    }
    public bool Welding => _weld > 0;

    // ---------------------------------------------------------------- the crane
    /// <summary>Hangs a part from the hook, or clears it.</summary>
    public void Hang(string? partId)
    {
        Hanging = partId; _piece?.QueueFree(); _piece = null; _drop = _dropTo = 0; _landed = null; _hanger.Position = HookAt; _hanger.Visible = partId != null; if (partId == null) return;
        var p = PartList.Get(partId); _load.AddChild(_piece = PieceFor(p)); _piece.RotationDegrees = p.Slot == PartSlot.Main ? new(4, 62, 0) : new(0, 40, 6);
    }
    /// <summary>Model for a part: a real engine or panel where the craft art has one, else a bench-made stand-in.</summary>
    static Node3D PieceFor(Part p)
    {
        string who = p.Signature ?? MetaRules.Seven; var n = Outfit.Variants(p);
        switch (p.Slot)
        {
            case PartSlot.Main: return CraftVisual.CreateEngine(who);
            case PartSlot.Nose: return CraftVisual.CreatePiece(MetaRules.Seven, "Nose_" + n)!;
            case PartSlot.Wing: return CraftVisual.CreatePiece(MetaRules.Seven, "Wing_" + n, p.Signature == null ? null : CraftLook.Default(who))!;
            case PartSlot.Fin: return CraftVisual.CreatePiece(MetaRules.Seven, "Fin_" + n)!;
            case PartSlot.Pod: return CraftVisual.CreatePiece(MetaRules.Seven, "Pod_" + n, p.Signature == null ? null : CraftLook.Default(who))!;
            case PartSlot.Mast: if (CraftVisual.CreatePiece(who, "Mast") is { } m) return m; break;
            case PartSlot.Second: { var e = CraftVisual.CreateEngine(who); e.Scale = Vector3.One * .68f; return e; }
        }
        // Coils and racks sit inside the hull, so nobody has modelled them on a craft.
        var o = new Node3D(); var pilot = Pilots.Get(who); StandardMaterial3D Mt(string c, float metal = .1f, float rough = .6f) => new() { AlbedoColor = new(c), Metallic = metal, Roughness = rough };
        void Put(Mesh mesh, Vector3 at, Material mt, Vector3 rot = default) => o.AddChild(new MeshInstance3D { Mesh = mesh, Position = at, RotationDegrees = rot, MaterialOverride = mt });
        if (p.Slot == PartSlot.Coil) { for (int i = 0; i < 6; i++) Put(new TorusMesh { InnerRadius = .30f, OuterRadius = .43f, Rings = 32, RingSegments = 12 }, new(0, -.40f + i * .16f, 0), Mt("a8562a", .75f, .35f)); foreach (int s in new[] { -1, 1 }) Put(new CylinderMesh { TopRadius = .52f, BottomRadius = .52f, Height = .08f }, new(0, s * .54f, 0), Mt(pilot.Paint)); Put(new CylinderMesh { TopRadius = .22f, BottomRadius = .22f, Height = 1.2f }, default, Mt("2a2622", .5f)); }
        else
        {
            Put(new BoxMesh { Size = new(1.0f, .10f, 1.3f) }, new(0, -.32f, 0), Mt(pilot.Paint)); foreach (int s in new[] { -1, 1 }) { Put(new BoxMesh { Size = new(.07f, .62f, 1.3f) }, new(s * .5f, 0, 0), Mt(pilot.Paint)); Put(new BoxMesh { Size = new(1.0f, .08f, .08f) }, new(0, .1f, s * .6f), Mt(pilot.Trim)); }
            for (int i = 0; i < 3; i++) { Put(new CylinderMesh { TopRadius = .12f, BottomRadius = .12f, Height = 1.2f }, new(-.3f + i * .3f, -.12f, 0), Mt("d9cfbb"), new(90, 0, 0)); Put(new CylinderMesh { TopRadius = 0, BottomRadius = .12f, Height = .26f }, new(-.3f + i * .3f, -.12f, -.73f), Mt("a5311c"), new(-90, 0, 0)); }
        }
        return o;
    }
    /// <summary>Lowers the hanging part onto the craft, then calls back.</summary>
    public void Lower(Action done) { if (Hanging == null) { done(); return; } _dropTo = 1; _landed = done; Sound.Ui("fit"); }
    /// <summary>Hoists the hanging part up and out of sight.</summary>
    public void Hoist(Action done) { if (Hanging == null) { done(); return; } _dropTo = -1; _landed = done; }

    // ---------------------------------------------------------------- guests
    /// <summary>Parks other craft on the street, in seat order. Null leaves a place empty.</summary>
    public void Park(IReadOnlyList<string?> pilots, Func<string, CraftLook>? look = null)
    {
        for (int i = 0; i < Math.Max(pilots.Count, _guests.Count); i++)
        {
            string? want = i < pilots.Count ? pilots[i] : null; if (i < _guests.Count && _guests[i] is { } old) { if (old.PilotId == want && look == null && _parked == pilots.Count) { old.Visible = true; continue; } old.QueueFree(); _guests[i] = null!; }
            while (_guests.Count <= i) _guests.Add(null!); if (want != null) _parked = pilots.Count; if (want == null) continue;
            var v = CraftVisual.CreateDisplay(want, look?.Invoke(want) ?? CraftLook.Default(want)); AddChild(v); _guests[i] = v; v.SetWetness(.5f); v.DisplayThrottle = .3f;
            v.Position = pilots.Count > 4 ? new(-9.6f + i * 4.8f - (i > 3 ? 4 * 4.8f - 2.2f : 0), 1f, i > 3 ? -12.5f : -16.8f) : pilots.Count == 1 ? new(-.1f, 1f, -15.2f) : pilots.Count == 2 && _shot == YardShot.Crew ? new(2.5f - i * 5.2f, 1f, -11.4f) : new(7.35f - i * 4.9f, 1f, -15.2f); v.RotationDegrees = new(0, pilots.Count > 4 ? 0 : pilots.Count == 1 ? 14 : 9 - i * 6, 0);
        }
    }
    int _parked;
    public void ClearGuests() { foreach (var g in _guests) g?.QueueFree(); _guests.Clear(); }

    // ---------------------------------------------------------------- the camera
    static (Vector3 at, Vector3 to, float fov) Place(YardShot s) => s switch
    {
        YardShot.Title => (new(-6.4f, 1.55f, -20.5f), new(.1f, 3.3f, -6f), 48), YardShot.Hub => (new(-5.9f, 2.15f, -5.9f), new(-.35f, 1.95f, .2f), 48), YardShot.Part => (new(-5.6f, 1.9f, -5.2f), new(-.9f, 2.55f, .6f), 50),
        YardShot.Shop => (new(-6.4f, 2.7f, -3.6f), new(-.1f, 1.6f, .1f), 44), YardShot.Paint => (new(-7.4f, 2.0f, -1.6f), new(.2f, 1.5f, -.2f), 40), YardShot.Board => (new(3.4f, 1.9f, -4.4f), new(-1.4f, 2.3f, 6f), 46),
        YardShot.Crew => (new(0, 2.5f, -27.5f), new(0, 1.95f, -12f), 42), YardShot.Join => (new(0, 3.2f, -29.5f), new(0, -.26f, -15.2f), 42), YardShot.Bench => (new(-6.9f, 1.75f, .4f), new(-10.6f, 1.45f, 3.3f), 46), _ => (new(1.9f, 1.95f, 7.4f), new(-1.1f, 1.8f, -8f), 50),
    };
    public void Go(YardShot s, bool cut = false, float seconds = 1.15f)
    {
        if (!cut && s == _shot) return; bool street(YardShot x) => x is YardShot.Title or YardShot.Crew or YardShot.Join;
        var (at, to, fov) = Place(s); _from = _cam.Transform; _fovFrom = _cam.Fov; _to = new Transform3D(Basis.LookingAt(to - at, Vector3.Up), at); _fovTo = fov; _move = cut ? 1 : 0; _moveTime = Settings.ReducedShake ? .01f : street(s) != street(_shot) ? 1.7f : seconds; _shot = s;
        if (cut) { _cam.Transform = _to; _cam.Fov = fov; }
    }
    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f); _t += dt; if (_move < 1) _move = Math.Min(1, _move + dt / _moveTime);
        float e = _move * _move * _move * (_move * (_move * 6 - 15) + 10); var drift = Settings.ReducedShake ? default : new Vector3(Mathf.Sin(_t * .21f) * .10f, Mathf.Sin(_t * .29f + 1) * .05f, 0); var at = _from.Origin.Lerp(_to.Origin, e); var q = _from.Basis.GetRotationQuaternion().Slerp(_to.Basis.GetRotationQuaternion(), e); _cam.Transform = new(new(q), at + new Basis(q) * drift); _cam.Fov = Mathf.Lerp(_fovFrom, _fovTo, e);
        // The big lamp breathes a little; the mains out here never were steady.
        _flicker = Mathf.Lerp(_flicker, 1 + .025f * Mathf.Sin(_t * 11.3f) * Mathf.Sin(_t * 3.1f), .3f); _key.LightEnergy = 11 * _flicker; bool outside = _cam.Position.Z < -9; _street.LightEnergy = outside ? 3.2f : 0; _rain.Visible = Settings.Quality > 0 && (outside || _cam.Basis.Z.Z > 0 && _shot == YardShot.Door);
        if (_weld > 0) { _weld -= dt; float n = Settings.ReducedFlash ? .8f + .1f * Mathf.Sin(_t * 5) : .55f + .45f * Mathf.Sin(_t * 71) * Mathf.Sin(_t * 43 + 1); float k = Mathf.Clamp(_weld * 6, 0, 1) * n; _arc.LightEnergy = 7 * k; _spot.Visible = true; _spot.Scale = Vector3.One * (.6f + .7f * k); if (!_sparks.Emitting) _sparks.Emitting = true; }
        else if (_sparks.Emitting || _spot.Visible) { _sparks.Emitting = false; _spot.Visible = false; _arc.LightEnergy = 0; }
        if (_hanger.Visible)
        {
            if (_drop != _dropTo) { _drop = Mathf.MoveToward(_drop, _dropTo, dt / (_dropTo < 0 ? .8f : 1.1f)); if (_drop == _dropTo) { var f = _landed; _landed = null; if (_dropTo != 0) _hanger.Visible = false; f?.Invoke(); } }
            float s = _drop < 0 ? 0 : Mathf.SmoothStep(0, 1, _drop), len = Mathf.Lerp(1.35f, 3.4f, s) + Math.Min(0, _drop) * 1.4f, sway = 1 - s; _load.Position = new(0, -len, 0); _chain.Position = new(0, -len * .5f + .3f, 0); _chain.Scale = new(1, Math.Max(.1f, len - .5f), 1);
            _hanger.Position = HookAt + new Vector3(0, 0, -s * 1.1f); _hanger.Rotation = new(Mathf.Sin(_t * .9f) * .022f * sway, Mathf.Sin(_t * .37f) * .12f * sway, Mathf.Sin(_t * .71f + 1) * .018f * sway);
        }
    }
    void Rain()
    {
        const int n = 700; var p = new Vector3[n * 6]; var uv = new Vector2[n * 6]; var c0 = new float[n * 24]; var r = new Rng(5); ReadOnlySpan<Vector2> q = [new(-1, -.5f), new(1, -.5f), new(1, .5f), new(-1, -.5f), new(1, .5f), new(-1, .5f)];
        for (int i = 0; i < n; i++) { float a = r.Next(), b = r.Next(), c = r.Next(); for (int k = 0; k < 6; k++) { int j = i * 6 + k; p[j] = new(q[k].X, q[k].Y, 0); uv[j] = new(q[k].X * .5f + .5f, q[k].Y + .5f); c0[j * 4] = a; c0[j * 4 + 1] = b; c0[j * 4 + 2] = c; } }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = p; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Custom0] = c0; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        AddChild(_rain = new MeshInstance3D { Mesh = m, Position = new(0, 0, -23.2f), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/yard_rain.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-20, 0, -13), new(40, 14, 26)) });
    }
}
