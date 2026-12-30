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
    static readonly PartSlot[] Slots = Enum.GetValues<PartSlot>();
    /// <summary>Pieces won from a rival keep the rival's colours and number.</summary>
    static readonly Dictionary<string, string> Owners = new() { ["Second_3"] = "latch", ["Pod_4"] = "silas", ["Wing_3"] = "nan", ["Coil_2"] = "doc", ["Rack_3"] = "hob", ["Mast_3"] = "quill" };
    static readonly Dictionary<string, Dictionary<string, Mesh>> FarBits = []; static readonly Dictionary<string, (ArrayMesh mesh, string[] owners)> FarMeshes = [];
    static Shader? _paintShader, _flameShader; static Texture2D? _masks, _bumps, _numbers;

    Node3D _model = null!; Node3D? _mast, _skids, _flapL, _flapR, _donor; ShaderMaterial _paint = null!, _flame = null!;
    /// <summary>Every paint on this craft by pilot id: its own first, then the owners of borrowed parts.</summary>
    readonly List<(string who, ShaderMaterial mat)> _coats = []; MeshInstance3D? _far; string _donorKey = ""; float _lod, _wet = .55f;
    readonly List<Node3D> _fans = []; MeshInstance3D _flames = null!; OmniLight3D? _glow;
    Transform3D _prev; Vector3 _flapLRest, _flapRRest;
    float _roll, _rollV, _yaw, _pitch, _sink, _sinkV, _throttle, _turbo, _blink, _damage = -1, _charge, _airL, _airR, _fan, _t, _slamPrev; Vector3 _flapLAt, _flapRAt; bool _wasAir; float _scarRest;

    // ---------- making ----------
    public static CraftVisual Create(Craft c, bool lamp)
    {
        var v = new CraftVisual { Craft = c, Name = "Craft_" + c.PilotId, _t = c.Index * 1.7f };
        v.Build(c.PilotId, CraftLook.Default(c.PilotId) with { HasMast = c.HasMast }, display: false);
        if (lamp)
            v._model.AddChild(v._glow = new OmniLight3D { Position = new(0, .15f, 4.2f), OmniRange = 10, LightColor = new Color(Pilots.Get(c.PilotId).Flame), LightEnergy = 0, ShadowEnabled = false, LightSpecular = .6f, OmniAttenuation = 1.4f });
        v._prev = v.Shown = v.Pose(); v.Transform = v.Shown; return v;
    }
    /// <summary>A craft for menus and the workshop. It idles by itself; place and turn it freely. race gives it the distance model of a racing craft.</summary>
    public static CraftVisual CreateDisplay(string pilotId, CraftLook look, bool race = false)
    {
        var v = new CraftVisual { Name = "Display_" + pilotId }; v.Build(pilotId, look, display: !race); return v;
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
        string who = pilotId == MetaRules.Seven ? Owners.GetValueOrDefault(node, pilotId) : pilotId;
        src.RemoveChild(e); src.Free(); e.Owner = null; e.Visible = true; Dress(e, PaintFor(who, look ?? CraftLook.Default(who)), 0); var o = new Node3D(); o.AddChild(e); e.Position = -e.GetAabb().GetCenter(); return o;
    }
    /// <summary>The model of a part as it hangs from the crane, in the colours of whoever it was won from.</summary>
    public static Node3D CreatePart(Part p) => p.Slot == PartSlot.Main && p.Signature is { } rival ? CreateEngine(rival) : CreatePiece(MetaRules.Seven, NodeName(p.Slot, Outfit.Variants(p)))!;
    static string NodeName(PartSlot s, int i) => i > 0 ? $"{s}_{i}" : s switch { PartSlot.Main => "Engine_Main", PartSlot.Mast => "Mast", _ => $"{s}_0" };
    /// <summary>Loads every model and shader up front so nothing hitches on the grid.</summary>
    public static void Preload() { foreach (var p in Pilots.All) CreateDisplay(p.Id, CraftLook.Default(p.Id), race: true).Free(); }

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
        m.SetShaderParameter("paint", new Color(look.Paint)); m.SetShaderParameter("trim", new Color(look.Trim)); m.SetShaderParameter("livery", look.Livery); m.SetShaderParameter("visor", new Color(p.Visor)); m.SetShaderParameter("flame", new Color(p.Flame));
        m.SetShaderParameter("number_colour", Figures(id, look));
        m.SetShaderParameter("number_cell", Math.Max(0, Array.FindIndex(Pilots.All, x => x.Id == p.Id))); m.SetShaderParameter("age", look.Age);
        SetScar(m, PScarL, look.Left); SetScar(m, PScarR, look.Right); return m;
    }
    /// <summary>Colour of the stencilled number: dark on a pale coat, or it could not be read.</summary>
    static Color Figures(string id, CraftLook look) => new(id is "doc" ? "26343f" : id is "silas" ? look.Trim : new Color(look.Paint).Luminance > .5f ? "1d1a16" : "e4dbc6");
    static void SetScar(ShaderMaterial m, StringName side, Scar s) => m.SetShaderParameter(side, s.Strength <= 0 ? new Color(0, 0, 0, 0) : new Color(new Color(s.Colour), Math.Clamp(s.Strength, 0, 1)));

    /// <summary>Applies a paint material and the distance where the full model ends. Handled per view, so split screens each pick their own detail.</summary>
    static void Dress(Node n, Material m, float lod, Vector3 at = default)
    {
        if (n is Node3D n3) at += n3.Position;
        if (n is MeshInstance3D g)
        {
            g.MaterialOverride = m; g.SetInstanceShaderParameter(POffset, at);
            if (lod > 0) { g.VisibilityRangeEnd = lod; g.VisibilityRangeEndMargin = 2; }
        }
        foreach (var c in n.GetChildren()) Dress(c, m, lod, at);
    }

    void Build(string id, CraftLook look, bool display)
    {
        PilotId = id; Fresh = look; AddChild(_model = Load(id).Instantiate<Node3D>());
        _paint = PaintFor(id, look); _coats.Add((id, _paint)); if (!display) _paint.SetShaderParameter("near_fade", 1f); _flame = new ShaderMaterial { Shader = _flameShader }; _flame.SetShaderParameter("colour", new Color(Pilots.Get(id).Flame));
        StripFar(id, _model); _lod = display ? 0 : Settings.Quality switch { 0 => 24, 1 => 38, _ => 55 }; Dress(_model, _paint, _lod);
        _mast = _model.GetNodeOrNull<Node3D>("Mast"); _skids = _model.GetNodeOrNull<Node3D>("Skids"); _flapL = _model.GetNodeOrNull<Node3D>("Flap_L"); _flapR = _model.GetNodeOrNull<Node3D>("Flap_R");
        _flapLRest = _flapL?.Rotation ?? default; _flapRRest = _flapR?.Rotation ?? default; _flapLAt = _flapL?.Position ?? default; _flapRAt = _flapR?.Position ?? default;
        _model.AddChild(_flames = new MeshInstance3D { Name = "Flames", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = _flame, CustomAabb = new Aabb(new(-4, -3, 0), new(8, 6, 14)) });
        if (!display) _model.AddChild(_far = new MeshInstance3D { Name = "LOD1", VisibilityRangeBegin = _lod, VisibilityRangeBeginMargin = 2 }); _far?.SetInstanceShaderParameter(POffset, Vector3.Zero);
        ApplyLook(look); SetPower();
    }
    /// <summary>Repaints, swaps parts and sets scars. Cheap enough for a workshop button, not meant for every frame.</summary>
    public void ApplyLook(CraftLook look)
    {
        Look = look; _paint.SetShaderParameter("paint", new Color(look.Paint)); _paint.SetShaderParameter("trim", new Color(look.Trim)); _paint.SetShaderParameter("livery", look.Livery); _paint.SetShaderParameter("number_colour", Figures(PilotId, look));
        foreach (var s in Slots)
        {
            // A craft without its own model of a part keeps the piece it has. Slot by slot, exactly one piece shows.
            int want = look.Of(s); if (PilotId != MetaRules.Seven && s != PartSlot.Main) { want = Borrow(s, want, look.Stripped); if (_model.GetNodeOrNull<Node3D>("Own_" + s) is { } own) own.Visible = want == 0; } else if (want > 0 && _model.GetNodeOrNull(NodeName(s, want)) == null) want = 0;
            for (int i = 0; i < 6; i++) if (!(s == PartSlot.Mast && i == 0) && _model.GetNodeOrNull<Node3D>(NodeName(s, i)) is { } n) { n.Visible = i == want; if (n.Visible && PilotId == MetaRules.Seven && Owners.TryGetValue(NodeName(s, i), out var who)) Dress(n, Coat(who), _lod); }
        }
        if (_mast != null) _mast.Visible = look.HasMast && (look.Mast < 2 || PilotId == MetaRules.Seven && _model.GetNodeOrNull($"Mast_{look.Mast}") == null); if (_skids != null) _skids.Visible = look.HasSkids;
        FitEngine(look); Rig(look);
        foreach (var (_, m) in _coats) { m.SetShaderParameter("age", look.Age); SetScar(m, PScarL, look.Left); SetScar(m, PScarR, look.Right); m.SetShaderParameter(PWet, _wet); if (_damage >= 0) m.SetShaderParameter(PDamage, _damage); }
        _flames.Mesh = FlameMesh(); FitFar();
    }
    /// <summary>Paint of a rival whose part is fitted. It takes the same dirt, scars, rain and lightning as our own.</summary>
    ShaderMaterial Coat(string who)
    {
        foreach (var (w, m) in _coats) if (w == who) return m;
        var n = PaintFor(who, CraftLook.Default(who)); n.SetShaderParameter("flame", new Color(Pilots.Get(PilotId).Flame)); /* our fuel burns in it */ if (_far != null) n.SetShaderParameter("near_fade", 1f); _coats.Add((who, n)); return n;
    }
    /// <summary>Bolts on an engine this model does not have itself: one won from another pilot, or a Yard 9 engine on a craft other than Seven's.</summary>
    void FitEngine(CraftLook look)
    {
        var own = _model.GetNode<Node3D>("Engine_Main"); string from = look.EngineFrom ?? PilotId, node = NodeName(PartSlot.Main, look.EngineFrom == null ? look.Main : 0); if (look.EngineFrom == null && (look.Main > 0 && _model.GetNodeOrNull(node) == null || look.Main == 0 && look.Stripped && PartList.Signature(PilotId) is { Slot: PartSlot.Main })) from = MetaRules.Seven;
        bool borrow = from != PilotId; string key = borrow ? from + "/" + node : ""; if (borrow) { own.Visible = false; for (int i = 1; i < 4; i++) if (_model.GetNodeOrNull<Node3D>($"Main_{i}") is { } n) n.Visible = false; }
        if (key == _donorKey) return; _donorKey = key; if (_donor != null) { _model.RemoveChild(_donor); _donor.QueueFree(); _donor = null; } if (!borrow) return;
        var src = Load(from).Instantiate<Node3D>(); var e = src.GetNode<Node3D>(node); var home = src.GetNode<Node3D>("Engine_Main").Position; var noz = src.GetNodeOrNull<Node3D>(node.Replace("Engine_Main", "Main").Insert(0, "Nozzle_")) ?? src.GetNode<Node3D>("Nozzle_Main");
        // The hinge of the air brake sits on top of the engine, so it moves with the size of the can.
        var top = src.GetNodeOrNull<Node3D>("Hinge_L_" + look.Main) is { } h && look.EngineFrom == null ? h.Position : Beside(src.GetNode<Node3D>("Flap_L").Position, src.GetNode<Node3D>("Flap_R").Position, home) - home + e.Position;
        var step = e.Position - home; if (own.Position.X * home.X < 0) step.X = -step.X; var at = own.Position + step; _donorNozzle = new(at.X + noz.Position.X - e.Position.X, at.Y + noz.Position.Y - e.Position.Y, at.Z + noz.Position.Z - e.Position.Z, noz.Scale.X); _donorTop = at + (top - e.Position); _donorHome = e.Position;
        src.RemoveChild(e); src.Free(); e.Owner = null; e.Name = "Donor"; e.Visible = true; e.Position = at; _model.AddChild(_donor = e); Dress(e, look.EngineFrom == null ? _paint : Coat(from), _lod);
    }
    // ---------- yard parts on a rival ----------
    sealed class Bolted { public required string Node; public required Node3D At; public Vector4? Burner, Tip; }
    readonly Dictionary<PartSlot, Bolted> _bolted = [];
    /// <summary>Where Seven's pieces sit on each rival, as a shift from their place on Seven's craft. Flip mirrors a piece to the other side first. Second engines and pods line up by their burners instead.</summary>
    static readonly Dictionary<string, Dictionary<PartSlot, (float x, float y, float z, bool flip)>> Seats = new()
    {
        ["vex"] = new() { [PartSlot.Nose] = (0, -.02f, -1.25f, false), [PartSlot.Wing] = (0, .02f, -.05f, false), [PartSlot.Fin] = (-.13f, .08f, .15f, true), [PartSlot.Coil] = (.05f, .12f, -.2f, false), [PartSlot.Rack] = (-.08f, -.06f, 0, true), [PartSlot.Mast] = (0, -.2f, .28f, false) },
        ["doc"] = new() { [PartSlot.Nose] = (0, 0, -1.2f, false), [PartSlot.Wing] = (0, -.02f, -.05f, false), [PartSlot.Fin] = (0, .22f, .35f, false), [PartSlot.Coil] = (0, .17f, -.2f, false), [PartSlot.Rack] = (-.06f, -.08f, .3f, true), [PartSlot.Mast] = (0, -.02f, -1.45f, false) },
        ["hob"] = new() { [PartSlot.Nose] = (0, -.04f, -1.35f, false), [PartSlot.Wing] = (0, -.04f, .05f, false), [PartSlot.Fin] = (0, -.16f, .3f, false), [PartSlot.Coil] = (.86f, -.6f, .1f, false), [PartSlot.Rack] = (.05f, -.1f, .35f, true), [PartSlot.Mast] = (0, -.25f, -1.5f, false) },
        ["silas"] = new() { [PartSlot.Nose] = (0, 0, -.4f, false), [PartSlot.Wing] = (0, .02f, .05f, false), [PartSlot.Fin] = (-.34f, .02f, .75f, false), [PartSlot.Coil] = (.09f, -.05f, .1f, false), [PartSlot.Rack] = (0, .02f, .15f, false), [PartSlot.Mast] = (0, -.12f, .1f, false) },
        ["latch"] = new() { [PartSlot.Nose] = (0, 0, -.5f, false), [PartSlot.Wing] = (0, .02f, -.5f, false), [PartSlot.Fin] = (0, -.15f, 0, false), [PartSlot.Coil] = (.09f, -.18f, -.35f, false), [PartSlot.Rack] = (-.2f, 0, 0, true), [PartSlot.Mast] = (0, -.28f, .1f, false) },
        ["quill"] = new() { [PartSlot.Nose] = (0, .02f, -.42f, false), [PartSlot.Wing] = (0, 0, .1f, false), [PartSlot.Fin] = (-.05f, .16f, .35f, false), [PartSlot.Coil] = (-.8f, -.5f, -.4f, false), [PartSlot.Rack] = (0, .55f, .1f, false), [PartSlot.Mast] = (0, .2f, -.8f, false) },
        ["nan"] = new() { [PartSlot.Nose] = (0, 0, -.55f, false), [PartSlot.Wing] = (0, -.02f, .1f, false), [PartSlot.Fin] = (-.12f, -.08f, .4f, false), [PartSlot.Coil] = (.09f, -.12f, .1f, false), [PartSlot.Rack] = (0, .08f, .35f, false), [PartSlot.Mast] = (0, .3f, -.5f, false) },
    };
    /// <summary>Bolts one of Seven's modelled pieces on a rival's craft, or takes it off. Returns the number of the rival's own piece to show: 0 for the usual one, -1 for none.</summary>
    int Borrow(PartSlot s, int want, bool stripped)
    {
        bool mine = want > 0 && _model.GetNodeOrNull(NodeName(s, want)) != null, robbed = want == 0 && stripped && PartList.Signature(PilotId)?.Slot == s && s is not (PartSlot.Pod or PartSlot.Mast);
        string node = mine || want == 0 && !robbed ? "" : NodeName(s, want); if (_bolted.TryGetValue(s, out var old)) { if (old.Node == node) return -1; _model.RemoveChild(old.At); old.At.QueueFree(); _bolted.Remove(s); }
        if (node == "") return want == 0 && stripped && PartList.Signature(PilotId)?.Slot == s && s == PartSlot.Mast ? -1 : want;
        var src = Load(MetaRules.Seven).Instantiate<Node3D>(); if (src.GetNodeOrNull<Node3D>(node) is not { } e) { src.Free(); return 0; }
        Transform3D seat; Vector4? burner = null, tip = null;
        if (s is PartSlot.Second or PartSlot.Pod)
        {
            var from = src.GetNode<Node3D>("Nozzle_" + s).Position; var to = _model.GetNode<Node3D>("Nozzle_" + s).Position; bool flip = from.X * to.X < 0;
            seat = Seat(to.X - (flip ? -from.X : from.X), to.Y - from.Y, to.Z - from.Z, flip); var n = src.GetNodeOrNull<Node3D>($"Nozzle_{s}_{want}") ?? src.GetNode<Node3D>("Nozzle_" + s); var at = seat * n.Position; burner = new(at.X, at.Y, at.Z, n.Scale.X);
        }
        else { var (x, y, z, flip) = Seats[PilotId][s]; seat = Seat(x, y, z, flip); }
        if (s == PartSlot.Mast && src.GetNodeOrNull<Node3D>($"Mast_Tip_{want}") is { } top) { var at = seat * top.Position; tip = new(at.X, at.Y, at.Z, 1); }
        src.RemoveChild(e); src.Free(); e.Owner = null; e.Visible = true; var hold = new Node3D { Name = "Bolted_" + s, Transform = seat }; hold.AddChild(e); _model.AddChild(hold);
        Dress(e, Owners.TryGetValue(node, out var who) && who != PilotId ? Coat(who) : _paint, _lod); _bolted[s] = new() { Node = node, At = hold, Burner = burner, Tip = tip }; return -1;
        static Transform3D Seat(float x, float y, float z, bool flip) => new(flip ? Basis.FromScale(new(-1, 1, 1)) : Basis.Identity, new(x, y, z));
    }
    Vector4 _donorNozzle; Vector3 _donorTop, _donorHome;
    static Vector3 Beside(Vector3 a, Vector3 b, Vector3 to) => Math.Abs(a.X - to.X) < Math.Abs(b.X - to.X) ? a : b;
    /// <summary>Moves burners, air brake hinges, fans and the mast tip to the fitted parts.</summary>
    void Rig(CraftLook look)
    {
        Node3D? Mark(string name, int i) => _model.GetNodeOrNull<Node3D>($"{name}_{i}") ?? _model.GetNodeOrNull<Node3D>(name); static Vector4 Burner(Node3D n) => new(n.Position.X, n.Position.Y, n.Position.Z, n.Scale.X);
        Nozzles[0] = _donor != null ? _donorNozzle : Burner(Mark("Nozzle_Main", look.Main)!); Nozzles[1] = Burner(Mark("Nozzle_Second", look.Second)!); Nozzles[2] = Burner(Mark("Nozzle_Pod", look.Pod)!);
        if (_bolted.TryGetValue(PartSlot.Second, out var b2) && b2.Burner is { } n2) Nozzles[1] = n2; if (_bolted.TryGetValue(PartSlot.Pod, out var b3) && b3.Burner is { } n3) Nozzles[2] = n3;
        var l = _model.GetNodeOrNull<Node3D>($"Hinge_L_{look.Main}")?.Position ?? _flapLAt; var r = _model.GetNodeOrNull<Node3D>($"Hinge_R_{look.Second}")?.Position ?? _flapRAt;
        if (_donor != null) { if (Beside(_flapLAt, _flapRAt, _donor.Position) == _flapLAt) l = _donorTop; else r = _donorTop; }
        if (_flapL != null) _flapL.Position = l; if (_flapR != null) _flapR.Position = r; if (Mark("Mast_Tip", look.Mast) is { } tip) MastTip = tip.Position; if (_bolted.TryGetValue(PartSlot.Mast, out var bm) && bm.Tip is { } mt) MastTip = new(mt.X, mt.Y, mt.Z);
        _fans.Clear(); if ((_donor ?? _model.GetNodeOrNull<Node3D>($"Main_{look.Main}") ?? _model.GetNode<Node3D>("Engine_Main")) is { } e && e.GetChildCount() > 0) _fans.Add((Node3D)e.GetChild(0));
        if (((_bolted.TryGetValue(PartSlot.Second, out var bs) ? bs.At.GetChild(0).GetNodeOrNull<Node3D>("Fan") : null) ?? _model.GetNodeOrNull<Node3D>($"Second_{look.Second}/Fan") ?? _model.GetNodeOrNull<Node3D>("Second_0/Fan") ?? _model.GetNodeOrNull<Node3D>("Fan_Second")) is { } f) _fans.Add(f);
    }

    // ---------- far away ----------
    /// <summary>Takes the coarse pieces out of the model and keeps their meshes for <see cref="FitFar"/>.</summary>
    static void StripFar(string id, Node3D model)
    {
        bool first = !FarBits.TryGetValue(id, out var bits); if (first) FarBits[id] = bits = [];
        foreach (var n in model.GetChildren()) if (n is MeshInstance3D g && g.Name.ToString() is var name && name.StartsWith("Far_")) { if (first) bits![name[4..]] = g.Mesh; model.RemoveChild(n); n.Free(); }
    }
    /// <summary>Joins the coarse pieces of whatever is fitted into one mesh, a surface for each owner's paint. Each outfit is built once and kept.</summary>
    void FitFar()
    {
        if (_far == null) return; var bits = FarBits[PilotId]; var use = new List<(string who, string id, string bit, Transform3D at)>();
        foreach (var bit in bits.Keys) if (bit == "Hull" || _model.GetNodeOrNull<Node3D>(bit) is { Visible: true }) use.Add((PilotId == MetaRules.Seven ? Owners.GetValueOrDefault(bit, PilotId) : PilotId, PilotId, bit, Transform3D.Identity));
        if (_donor != null) { int cut = _donorKey.IndexOf('/'); string from = _donorKey[..cut], bit = _donorKey[(cut + 1)..]; if (FarBits.ContainsKey(from) || Warm(from)) use.Add((Look.EngineFrom ?? PilotId, from, bit, new(Basis.Identity, _donor.Position - _donorHome))); }
        if (_bolted.Count > 0 && (FarBits.ContainsKey(MetaRules.Seven) || Warm(MetaRules.Seven))) foreach (var b in _bolted.Values) if (FarBits[MetaRules.Seven].ContainsKey(b.Node)) use.Add((Owners.GetValueOrDefault(b.Node, PilotId), MetaRules.Seven, b.Node, b.At.Transform));
        string key = PilotId + "|" + string.Join(',', use.Select(u => u.id + "." + u.bit));
        if (!FarMeshes.TryGetValue(key, out var made)) FarMeshes[key] = made = JoinFar(use);
        _far.Mesh = made.mesh; for (int i = 0; i < made.owners.Length; i++) _far.SetSurfaceOverrideMaterial(i, Coat(made.owners[i]));
    }
    static bool Warm(string id) { var n = Load(id).Instantiate<Node3D>(); StripFar(id, n); n.Free(); return true; }
    static (ArrayMesh, string[]) JoinFar(List<(string who, string id, string bit, Transform3D at)> use)
    {
        var mesh = new ArrayMesh(); var owners = new List<string>();
        foreach (var g in use.GroupBy(u => u.who))
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var tan = new List<float>(); var col = new List<Color>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var ix = new List<int>();
            foreach (var u in g)
            {
                var a = FarBits[u.id][u.bit].SurfaceGetArrays(0); if (a.Count == 0) continue; int b = pos.Count; foreach (var p in a[(int)Mesh.ArrayType.Vertex].AsVector3Array()) pos.Add(u.at * p);
                bool flip = u.at.Basis.Determinant() < 0; foreach (var p in a[(int)Mesh.ArrayType.Normal].AsVector3Array()) nor.Add(u.at.Basis * p); var ta = a[(int)Mesh.ArrayType.Tangent].AsFloat32Array(); if (flip) for (int i = 0; i < ta.Length; i++) if (i % 4 is 0 or 3) ta[i] = -ta[i]; tan.AddRange(ta); col.AddRange(a[(int)Mesh.ArrayType.Color].AsColorArray()); uv.AddRange(a[(int)Mesh.ArrayType.TexUV].AsVector2Array()); uv2.AddRange(a[(int)Mesh.ArrayType.TexUV2].AsVector2Array());
                var ia = a[(int)Mesh.ArrayType.Index].AsInt32Array(); for (int i = 0; i + 2 < ia.Length; i += 3) { ix.Add(ia[i] + b); ix.Add(ia[flip ? i + 2 : i + 1] + b); ix.Add(ia[flip ? i + 1 : i + 2] + b); }
            }
            if (pos.Count == 0) continue; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); owners.Add(g.Key);
            arr[(int)Mesh.ArrayType.Vertex] = pos.ToArray(); arr[(int)Mesh.ArrayType.Normal] = nor.ToArray(); arr[(int)Mesh.ArrayType.Tangent] = tan.ToArray(); arr[(int)Mesh.ArrayType.Color] = col.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, Mesh.ArrayFormat.FlagCompressAttributes); // packed like the imported meshes, so no new shader pipeline is needed in a race
        }
        return (mesh, [.. owners]);
    }

    /// <summary>Lets the course decide the extras: skids where there is water.</summary>
    public void Dress(Course course) { if (_skids != null && _skids.Visible != (course.Water != null)) { _skids.Visible = !_skids.Visible; FitFar(); } }
    /// <summary>Rubs another craft's paint onto one side. Strength adds up to a full streak; the newest colour wins.</summary>
    public void AddScar(bool left, string colour, float strength)
    {
        var old = left ? Look.Left : Look.Right; var s = new Scar(colour, Math.Min(1, old.Strength * .7f + strength));
        Look = left ? Look with { Left = s } : Look with { Right = s }; foreach (var (_, m) in _coats) SetScar(m, left ? PScarL : PScarR, s);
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
    void Tell(StringName what, float v) { for (int i = 0; i < _coats.Count; i++) _coats[i].mat.SetShaderParameter(what, v); }
    void SetPower()
    {
        _flame.SetShaderParameter(PThrottle, _throttle); _flame.SetShaderParameter(PTurbo, _turbo); Tell(PThrottle, Math.Min(1, _throttle + _turbo * .4f));
        _flames.Visible = _throttle > .02f;
    }

    // ---------- moving ----------
    Transform3D Pose() => new(Conv.BasisOf(Craft.Fwd.G(), Craft.Up.G()), Craft.Pos.G());
    public void BeginTick() => _prev = Pose();
    Vector3 _off;
    /// <summary>The race has put this craft somewhere else by this much, because news came in. The picture goes there gently. A long way is a jump and shown as one.</summary>
    public void Nudge(Vector3 by) { _off += by; if (_off.LengthSquared() > 144) _off = Vector3.Zero; }
    static float Ease(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));

    public void Present(float alpha, float dt)
    {
        var c = Craft; var now = Pose(); _t += dt;
        Shown = _prev.Origin.DistanceSquaredTo(now.Origin) > 400 ? now : _prev.InterpolateWith(now, alpha);
        if (_off != Vector3.Zero) { _off = _off.LengthSquared() < 1e-6f ? Vector3.Zero : _off * Mathf.Exp(-dt * 9); Shown = new(Shown.Basis, Shown.Origin + _off); }
        bool live = c.State is CraftState.Racing or CraftState.Finished; float wreck = c.State == CraftState.Wrecked ? Math.Min(1, c.StateTime * 2) : 0;

        // burners: a finished craft coasts, a wreck goes dark, a hit makes them stutter
        float want = !live ? .12f : c.Finished ? .45f : .28f + .72f * c.Input.Accel * (1 - .8f * c.Input.Brake); if (c.HitSlow > 0 && live) want *= .55f + .45f * Mathf.Sin(_t * 38);
        _throttle = Ease(_throttle, want * (1 - wreck), 9, dt); _turbo = Ease(_turbo, c.TurboOn && live ? 1 : 0, c.TurboOn ? 14 : 6, dt);
        _charge = Ease(_charge, c.Charged ? .75f + .25f * Mathf.Sin(_t * (Settings.ReducedFlash ? 4 : 13)) : 0, 12, dt);
        // protection: a rim pulse under three beats a second, or a steady edge when flashes are reduced
        _blink = Ease(_blink, c.Protect <= 0 || !live ? 0 : Settings.ReducedFlash ? .35f : .5f + .5f * Mathf.Sin(_t * 17), 22, dt);
        SetPower(); Tell(PBlink, _blink); Tell(PCharge, _charge);
        float dmg = c.Salvage ? 1 : 1 - Math.Clamp(c.Hull / c.HullCapacity, 0, 1); if (Math.Abs(dmg - _damage) > .004f) { _damage = dmg; Tell(PDamage, dmg); }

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
    public void SetWetness(float w) { _wet = w; Tell(PWet, w); }
    /// <summary>Damage soot for display craft, 0..1. Racing craft follow their hull.</summary>
    public void SetDamage(float d) { _damage = d; Tell(PDamage, d); }
    /// <summary>For the bench: lightning on a display craft, and the coarse model at any distance.</summary>
    public void SetCharge(float c) => Tell(PCharge, c);
    public void ShowFar() { if (_far == null) return; Hide(_model); _far.Visible = true; _far.VisibilityRangeBegin = 0; static void Hide(Node n) { foreach (var c in n.GetChildren()) { if (c is MeshInstance3D g && g.Name != "Flames" && g.Name != "LOD1") g.VisibilityRangeEnd = .1f; Hide(c); } } }
}
