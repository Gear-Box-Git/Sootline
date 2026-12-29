using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Presents one craft. BeginTick stores the last pose; Present blends toward the current one.</summary>
public partial class CraftVisual : Node3D
{
    /// <summary>Null for display craft made by <see cref="CreateDisplay"/>.</summary>
    public Craft Craft { get; private set; } = null!;
    /// <summary>Interpolated pose used by cameras and effects. Free of roll, bob and wobble.</summary>
    public Transform3D Shown { get; private set; }
    public string PilotId { get; private set; } = "seven";
    public CraftLook Look { get; private set; } = null!;
    /// <summary>The look it was made with, before any scars.</summary>
    public CraftLook Fresh { get; private set; } = null!;
    /// <summary>Tip of the coil mast in craft space, where storm charges land.</summary>
    public Vector3 MastTip { get; private set; } = new(0, 2.4f, 1);
    /// <summary>Burner exits in craft space: main, second, pod. X..Z is the centre, W the radius.</summary>
    public Vector4[] Nozzles { get; } = new Vector4[3];
    /// <summary>Burner power for display craft, 0 cold to 1.</summary>
    public float DisplayThrottle;
    /// <summary>Light the burners throw on the ground, 0 to about 1.7.</summary>
    public float Burn => _throttle * (1 + .7f * _turbo);

    static readonly StringName PThrottle = "throttle", PTurbo = "turbo", PBlink = "blink", PDamage = "damage", PCharge = "charge", PWet = "wetness", POffset = "part_offset",
        PScarL = "scar_left", PScarR = "scar_right";
    static readonly Dictionary<string, PackedScene> Scenes = [];
    static readonly string[] Families = ["Nose_", "Fin_", "Pod_", "Wing_"], NozzleNames = ["Nozzle_Main", "Nozzle_Second", "Nozzle_Pod"];
    static Shader? _paintShader, _flameShader; static Texture2D? _masks, _bumps, _numbers;

    Node3D _model = null!; Node3D? _mast, _skids, _flapL, _flapR, _engine; ShaderMaterial _paint = null!, _flame = null!; ShaderMaterial? _donor;
    readonly List<Node3D> _fans = []; MeshInstance3D _flames = null!; OmniLight3D? _glow;
    Transform3D _prev; Vector3 _flapLRest, _flapRRest;
    float _roll, _rollV, _yaw, _pitch, _sink, _sinkV, _throttle, _turbo, _blink, _damage = -1, _charge, _airL, _airR, _fan, _t, _slamPrev; bool _wasAir; float _scarRest;

    // ---------- making ----------
    public static CraftVisual Create(Craft c)
    {
        var v = new CraftVisual { Craft = c, Name = "Craft_" + c.PilotId, _t = c.Index * 1.7f };
        v.Build(c.PilotId, CraftLook.Default(c.PilotId) with { HasMast = c.HasMast }, display: false);
        if (c.Player >= 0)
            v._model.AddChild(v._glow = new OmniLight3D { Position = new(0, .15f, 4.2f), OmniRange = 10, LightColor = new Color(Pilots.Get(c.PilotId).Flame), LightEnergy = 0, ShadowEnabled = false, LightSpecular = .6f, OmniAttenuation = 1.4f });
        v._prev = v.Shown = v.Pose(); v.Transform = v.Shown; return v;
    }
    /// <summary>A craft for menus and the workshop. It idles by itself; place and turn it freely.</summary>
    public static CraftVisual CreateDisplay(string pilotId, CraftLook look)
    {
        var v = new CraftVisual { Name = "Display_" + pilotId }; v.Build(pilotId, look, display: true); return v;
    }
    /// <summary>Just the main engine, centred on its own middle, for hanging from a crane.</summary>
    public static Node3D CreateEngine(string pilotId, CraftLook? look = null)
    {
        var src = Load(pilotId).Instantiate<Node3D>(); var e = src.GetNode<Node3D>("Engine_Main"); src.RemoveChild(e); src.Free(); e.Owner = null; e.Position = Vector3.Zero;
        Dress(e, PaintFor(pilotId, look ?? CraftLook.Default(pilotId)), 0); return e;
    }
    /// <summary>One loose piece of a craft by node name, such as Fin_1 or Pod_2, centred on its own middle. Null if this craft has no such piece.</summary>
    public static Node3D? CreatePiece(string pilotId, string node, CraftLook? look = null)
    {
        var src = Load(pilotId).Instantiate<Node3D>(); if (src.GetNodeOrNull<MeshInstance3D>(node) is not { } e) { src.Free(); return null; }
        src.RemoveChild(e); src.Free(); e.Owner = null; e.Visible = true; Dress(e, PaintFor(pilotId, look ?? CraftLook.Default(pilotId)), 0, e.Position); var o = new Node3D(); o.AddChild(e); e.Position = -e.GetAabb().GetCenter(); return o;
    }
    /// <summary>Loads every model and shader up front so nothing hitches on the grid.</summary>
    public static void Preload() { foreach (var p in Pilots.All) Load(p.Id); Shared(); }

    static PackedScene Load(string id) { if (!Scenes.TryGetValue(id, out var s)) Scenes[id] = s = GD.Load<PackedScene>($"res://assets/models/craft/{id}.glb"); return s; }
    static void Shared()
    {
        _paintShader ??= GD.Load<Shader>("res://shaders/craft_paint.gdshader"); _flameShader ??= GD.Load<Shader>("res://shaders/craft_flame.gdshader");
        _masks ??= GD.Load<Texture2D>("res://assets/textures/craft/craft_masks.png"); _bumps ??= GD.Load<Texture2D>("res://assets/textures/craft/craft_normal.png"); _numbers ??= GD.Load<Texture2D>("res://assets/textures/craft/craft_numbers.png");
    }
    static ShaderMaterial PaintFor(string id, CraftLook look)
    {
        Shared(); var p = Pilots.Get(id); var m = new ShaderMaterial { Shader = _paintShader };
        m.SetShaderParameter("masks", _masks!); m.SetShaderParameter("bumps", _bumps!); m.SetShaderParameter("numbers", _numbers!);
        m.SetShaderParameter("paint", new Color(look.Paint)); m.SetShaderParameter("trim", new Color(look.Trim)); m.SetShaderParameter("visor", new Color(p.Visor)); m.SetShaderParameter("flame", new Color(p.Flame));
        m.SetShaderParameter("number_colour", new Color(id is "doc" ? "26343f" : id is "latch" ? "1d1a16" : id is "silas" ? look.Trim : "e4dbc6"));
        m.SetShaderParameter("number_cell", Math.Max(0, Array.FindIndex(Pilots.All, x => x.Id == p.Id))); m.SetShaderParameter("age", look.Age);
        SetScar(m, PScarL, look.Left); SetScar(m, PScarR, look.Right); return m;
    }
    static void SetScar(ShaderMaterial m, StringName side, Scar s) => m.SetShaderParameter(side, s.Strength <= 0 ? new Color(0, 0, 0, 0) : new Color(new Color(s.Colour), Math.Clamp(s.Strength, 0, 1)));

    /// <summary>Applies the one paint material and distance bands. Handled per view, so split screens each pick their own detail.</summary>
    static void Dress(Node n, Material m, float lod, Vector3 at = default)
    {
        if (n is Node3D n3) at += n3.Position;
        if (n is MeshInstance3D g)
        {
            g.MaterialOverride = m; g.SetInstanceShaderParameter(POffset, at);
            if (lod > 0 && n.Name != "Mast" && n.Name != "Skids") { if (n.Name == "LOD1") { g.VisibilityRangeBegin = lod; g.VisibilityRangeBeginMargin = 2; } else { g.VisibilityRangeEnd = lod; g.VisibilityRangeEndMargin = 2; } }
        }
        foreach (var c in n.GetChildren()) Dress(c, m, lod, at);
    }

    void Build(string id, CraftLook look, bool display)
    {
        PilotId = id; Fresh = look; AddChild(_model = Load(id).Instantiate<Node3D>());
        _paint = PaintFor(id, look); if (!display) _paint.SetShaderParameter("near_fade", 1f); _flame = new ShaderMaterial { Shader = _flameShader }; _flame.SetShaderParameter("colour", new Color(Pilots.Get(id).Flame));
        if (display && _model.GetNodeOrNull("LOD1") is { } l) { _model.RemoveChild(l); l.Free(); }
        Dress(_model, _paint, display ? 0 : Settings.Quality switch { 0 => 24, 1 => 38, _ => 55 });
        _mast = _model.GetNodeOrNull<Node3D>("Mast"); _skids = _model.GetNodeOrNull<Node3D>("Skids"); _engine = _model.GetNode<Node3D>("Engine_Main");
        _flapL = _model.GetNodeOrNull<Node3D>("Flap_L"); _flapR = _model.GetNodeOrNull<Node3D>("Flap_R");
        _flapLRest = _flapL?.Rotation ?? default; _flapRRest = _flapR?.Rotation ?? default;
        for (int i = 0; i < 3; i++) { var n = _model.GetNode<Node3D>(NozzleNames[i]); Nozzles[i] = new(n.Position.X, n.Position.Y, n.Position.Z, n.Scale.X); }
        if (_model.GetNodeOrNull<Node3D>("Mast_Tip") is { } tip) MastTip = tip.Position;
        _model.AddChild(_flames = new MeshInstance3D { Name = "Flames", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = _flame, CustomAabb = new Aabb(new(-4, -3, 0), new(8, 6, 14)) });
        ApplyLook(look); CollectFans(); SetPower();
    }
    /// <summary>Repaints, swaps parts and sets scars. Cheap enough for a workshop button, not meant for every frame.</summary>
    public void ApplyLook(CraftLook look)
    {
        string? before = Look?.EngineFrom; Look = look;
        _paint.SetShaderParameter("paint", new Color(look.Paint)); _paint.SetShaderParameter("trim", new Color(look.Trim)); _paint.SetShaderParameter("age", look.Age); SetScar(_paint, PScarL, look.Left); SetScar(_paint, PScarR, look.Right);
        foreach (var f in Families) for (int i = 0; i < 3; i++) if (_model.GetNodeOrNull<Node3D>(f + i) is { } n) n.Visible = i == (f[0] switch { 'N' => look.Nose, 'F' => look.Fin, 'P' => look.Pod, _ => look.Wing });
        if (_mast != null) _mast.Visible = look.HasMast; if (_skids != null) _skids.Visible = look.HasSkids;
        if (before != look.EngineFrom) FitEngine(look.EngineFrom);
        _flames.Mesh = FlameMesh();
    }
    /// <summary>Bolts another pilot's engine to our mount.</summary>
    void FitEngine(string? donor)
    {
        string from = donor ?? PilotId; var src = Load(from).Instantiate<Node3D>(); var e = src.GetNode<Node3D>("Engine_Main"); var noz = src.GetNode<Node3D>("Nozzle_Main"); var rel = noz.Position - e.Position; float r = noz.Scale.X;
        src.RemoveChild(e); src.Free(); e.Owner = null; var at = _engine!.Position; _model.RemoveChild(_engine); _engine.QueueFree(); e.Position = at; _model.AddChild(_engine = e);
        _donor = donor == null ? null : PaintFor(donor, CraftLook.Default(donor)); Dress(e, _donor ?? _paint, 0);
        Nozzles[0] = new(at.X + rel.X, at.Y + rel.Y, at.Z + rel.Z, r); CollectFans();
    }
    void CollectFans() { _fans.Clear(); foreach (var p in new[] { "Engine_Main/Fan_Main", "Fan_Second" }) if (_model.GetNodeOrNull<Node3D>(p) is { } f) _fans.Add(f); }

    /// <summary>Lets the course decide the extras: skids where there is water.</summary>
    public void Dress(Course course) { if (_skids != null) _skids.Visible = course.Water != null; }
    /// <summary>Rubs another craft's paint onto one side. Strength adds up to a full streak; the newest colour wins.</summary>
    public void AddScar(bool left, string colour, float strength)
    {
        var old = left ? Look.Left : Look.Right; var s = new Scar(colour, Math.Min(1, old.Strength * .7f + strength));
        Look = left ? Look with { Left = s } : Look with { Right = s }; SetScar(_paint, left ? PScarL : PScarR, s);
    }
    /// <summary>Reads contact events and leaves paint on whoever was touched.</summary>
    public void On(in RaceEvent e, CraftVisual[] all)
    {
        if (e.Kind is not (Ev.SlamHit or Ev.Bump) || e.A < 0 || e.B < 0 || (e.A != Craft.Index && e.B != Craft.Index) || e.A == e.B || (e.Kind == Ev.Bump && _t < _scarRest)) return;
        _scarRest = _t + .4f; // long scrapes raise a bump every tick
        var other = all[e.A == Craft.Index ? e.B : e.A]; float side = (other.Craft.Pos - Craft.Pos).G().Dot(Craft.Right.G());
        AddScar(side < 0, other.Look.Paint, e.Kind == Ev.Bump ? .12f : e.B == Craft.Index ? .45f : .2f);
    }

    // ---------- burners ----------
    /// <summary>All three burners in one mesh: a long coloured cone, a white core and a halo each. The shader does the shaping.</summary>
    ArrayMesh FlameMesh()
    {
        const int N = 12; float[] rings = [0, .05f, .14f, .28f, .45f, .65f, .84f, 1]; var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var pos = new List<Vector3>(); var c0 = new List<float>(); var ix = new List<int>();
        void V(Vector4 n, Vector2 a, float kind, float phase) { pos.Add(new(n.X, n.Y, n.Z)); uv.Add(a); uv2.Add(new(kind, phase)); c0.Add(n.X); c0.Add(n.Y); c0.Add(n.Z); c0.Add(n.W); }
        for (int k = 0; k < 3; k++)
        {
            var n = Nozzles[k];
            for (int kind = 0; kind < 2; kind++)
            {
                int b = pos.Count; foreach (float t in rings) for (int j = 0; j <= N; j++) V(n, new((float)j / N, t), kind, k * 1.3f);
                for (int i = 0; i < rings.Length - 1; i++) for (int j = 0; j < N; j++) { int a = b + i * (N + 1) + j, d = a + N + 1; ix.AddRange([a, a + 1, d, a + 1, d + 1, d]); }
            }
            int q = pos.Count; V(n, new(0, 0), 2, k); V(n, new(1, 0), 2, k); V(n, new(1, 1), 2, k); V(n, new(0, 1), 2, k); ix.AddRange([q, q + 1, q + 2, q, q + 2, q + 3]);
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = pos.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); arr[(int)Mesh.ArrayType.Custom0] = c0.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); return m;
    }
    void SetPower()
    {
        _flame.SetShaderParameter(PThrottle, _throttle); _flame.SetShaderParameter(PTurbo, _turbo); _paint.SetShaderParameter(PThrottle, Math.Min(1, _throttle + _turbo * .4f)); _donor?.SetShaderParameter(PThrottle, _throttle);
        _flames.Visible = _throttle > .02f;
    }

    // ---------- moving ----------
    Transform3D Pose() => new(Conv.BasisOf(Craft.Fwd.G(), Craft.Up.G()), Craft.Pos.G());
    public void BeginTick() => _prev = Pose();
    static float Ease(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));

    public void Present(float alpha, float dt)
    {
        var c = Craft; var now = Pose(); _t += dt;
        Shown = _prev.Origin.DistanceSquaredTo(now.Origin) > 400 ? now : _prev.InterpolateWith(now, alpha);
        bool live = c.State is CraftState.Racing or CraftState.Finished; float wreck = c.State == CraftState.Wrecked ? Math.Min(1, c.StateTime * 2) : 0;

        // burners: a finished craft coasts, a wreck goes dark, a hit makes them stutter
        float want = !live ? .12f : c.Finished ? .45f : .28f + .72f * c.Input.Accel * (1 - .8f * c.Input.Brake); if (c.HitSlow > 0 && live) want *= .55f + .45f * Mathf.Sin(_t * 38);
        _throttle = Ease(_throttle, want * (1 - wreck), 9, dt); _turbo = Ease(_turbo, c.TurboOn && live ? 1 : 0, c.TurboOn ? 14 : 6, dt);
        _charge = Ease(_charge, c.Charged ? .75f + .25f * Mathf.Sin(_t * (Settings.ReducedFlash ? 4 : 13)) : 0, 12, dt);
        // protection: a rim pulse under three beats a second, or a steady edge when flashes are reduced
        _blink = Ease(_blink, c.Protect <= 0 || !live ? 0 : Settings.ReducedFlash ? .35f : .5f + .5f * Mathf.Sin(_t * 17), 22, dt);
        SetPower(); _paint.SetShaderParameter(PBlink, _blink); _paint.SetShaderParameter(PCharge, _charge); _donor?.SetShaderParameter(PBlink, _blink);
        float dmg = 1 - Math.Clamp(c.Hull / c.HullCapacity, 0, 1); if (Math.Abs(dmg - _damage) > .004f) { _damage = dmg; _paint.SetShaderParameter(PDamage, dmg); _donor?.SetShaderParameter(PDamage, dmg); }

        // attitude
        float air = live ? c.Input.AirRight - c.Input.AirLeft : 0, brake = live ? c.Input.Brake : 0, sp = Math.Min(1, c.Speed / 80);
        // The lean is a weight on a spring: it takes a moment to start and swings a hair past, so the craft reads as heavy.
        for (float left = Math.Min(dt, .1f); left > 1e-6f; left -= .0085f) { float h = Math.Min(left, .0085f); _rollV += ((-c.Steer * .46f * (.35f + .65f * sp) - air * .24f - _roll) * 130 - _rollV * 16.5f) * h; _roll += _rollV * h; } _yaw = Ease(_yaw, -c.Steer * .10f - air * .13f, 7, dt);
        float vy = c.Vel.Y - (c.Airborne ? 0 : c.Fwd.Y * c.ForwardSpeed); _pitch = Ease(_pitch, (c.Airborne ? Math.Clamp(vy * .014f, -.30f, .30f) : 0) + _turbo * .035f - brake * .07f, c.Airborne ? 4 : 8, dt);
        // hover spring: landings, slams and kerbs push it down, it rides back up
        if (_wasAir && !c.Airborne) _sinkV -= 3.2f; _wasAir = c.Airborne;
        if (c.SlamAnim > _slamPrev) _sinkV -= 7.5f; _slamPrev = c.SlamAnim;
        _sinkV += (-_sink * 150 - _sinkV * 13) * dt; _sink = Math.Clamp(_sink + _sinkV * dt, -.42f, .35f);
        float slam = Math.Clamp(c.SlamAnim * 2, 0, 1), hop = Mathf.Sin(slam * Mathf.Pi), bob = live && !c.Airborne ? (Mathf.Sin(_t * 2.3f) * .035f + Mathf.Sin(_t * 3.7f + 1) * .02f) * (1.3f - sp * .6f) : 0;
        float wob = c.Wobble, buzz = _turbo * .006f + sp * .003f;
        float roll = _roll + wob * Mathf.Sin(_t * 23) * .24f + Mathf.Sin(_t * 1.7f) * .012f + buzz * Mathf.Sin(_t * 91), yaw = c.SpinAngle + _yaw + wob * Mathf.Sin(_t * 17 + 1) * .12f, pitch = _pitch - hop * .10f + wob * Mathf.Sin(_t * 19 + 2) * .06f + buzz * Mathf.Sin(_t * 77);
        if (wreck > 0) { roll += wreck * .55f * (c.Index % 2 == 0 ? 1 : -1); pitch -= wreck * .14f; }
        var up = new Vector3(0, bob + _sink, 0);
        Transform = Shown * new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, pitch) * new Basis(Vector3.Back, roll), up);

        Flaps(Math.Max(c.Input.AirLeft, Math.Max(brake * .7f, hop)), Math.Max(c.Input.AirRight, Math.Max(brake * .7f, hop)), dt); Spin(_throttle + _turbo, dt);
        if (_glow != null) _glow.LightEnergy = (_throttle * 1.3f + _turbo * 1.6f) * (.92f + .08f * Mathf.Sin(_t * 53));
        Visible = c.State is not (CraftState.Eliminated or CraftState.Waiting);
    }
    void Flaps(float l, float r, float dt)
    {
        _airL = Ease(_airL, l, 16, dt); _airR = Ease(_airR, r, 16, dt);
        if (_flapL != null) _flapL.Rotation = _flapLRest + new Vector3(_airL * -1.0f, 0, 0); if (_flapR != null) _flapR.Rotation = _flapRRest + new Vector3(_airR * -1.0f, 0, 0);
    }
    void Spin(float power, float dt) { _fan = (_fan + (1.5f + 26 * power) * dt) % Mathf.Tau; for (int i = 0; i < _fans.Count; i++) _fans[i].Rotation = new(0, 0, i == 0 ? _fan : -_fan * 1.31f); }

    /// <summary>Only display craft tick themselves. Godot switches processing on when a node becomes ready, so this has to happen here.</summary>
    public override void _Ready() => SetProcess(Craft == null);
    public override void _Process(double delta)
    {
        float dt = (float)delta; _t += dt; _throttle = _t < .5f ? DisplayThrottle : Ease(_throttle, DisplayThrottle, 5, dt); SetPower(); Flaps(0, 0, dt);
        if (DisplayThrottle > 0) { Spin(_throttle * .6f, dt); _model.Position = new(0, Mathf.Sin(_t * 1.9f) * .03f, 0); _model.Rotation = new(0, 0, Mathf.Sin(_t * 1.3f) * .012f); }
        else { _fan += dt * .25f; for (int i = 0; i < _fans.Count; i++) _fans[i].Rotation = new(0, 0, _fan * (i + .6f)); }
    }
    /// <summary>Rain on the paint, 0 dry (Yard 9) to 1.</summary>
    public void SetWetness(float w) { _paint.SetShaderParameter(PWet, w); _donor?.SetShaderParameter(PWet, w); }
    /// <summary>Damage soot for display craft, 0..1. Racing craft follow their hull.</summary>
    public void SetDamage(float d) => _paint.SetShaderParameter(PDamage, d);
}
