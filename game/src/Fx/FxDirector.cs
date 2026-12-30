using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Rockets, sparks, lightning, spray. Reacts to race events and never changes the race.
/// Everything is a shared world object, so all views see the same thing. Particles are written once at birth, on the
/// 60 Hz tick, and moved by the GPU. Cards, bolts, shields and rockets follow the interpolated craft every frame.
/// At most ten draw calls per view, and batches with nothing alive cost none.
/// </summary>
public partial class FxDirector : Node3D
{
    readonly RaceView _race; readonly RaceSim _sim; readonly int _n;
    readonly FxBatch _streak, _puff, _shard, _decal, _card, _bolt, _shield, _slug, _hound;
    readonly FxBatch[] _all;
    uint _rs = 0x9E3779B9; float _now, _quality = 1;
    /// <summary>Which batches are drawing and how many instances they hold. For the developer read-out.</summary>
    public string Stats => string.Join(" ", _all.Where(b => b.Node.Visible).Select(b => $"{b.Node.Name}:{b.Count}"));

    public FxDirector(RaceView race)
    {
        _race = race; _sim = race.Sim; _n = _sim.Craft.Length; Name = "Fx";
        var quad = FxAssets.Quad;
        _all =
        [
            _decal = new("Decal", "fx_decal", new BoxMesh(), 48, true, -1),
            _slug = new("Slug", "fx_rocket", FxAssets.Rocket(false), 24, true), _hound = new("Hound", "fx_rocket", FxAssets.Rocket(true), 24, true),
            _shard = new("Shard", "fx_debris", FxAssets.Shard(), 384, false),
            _puff = new("Puff", "fx_puff", quad, 3072, false, 1),
            _shield = new("Shield", "fx_shield", new SphereMesh { Radius = 1, Height = 2, RadialSegments = 72, Rings = 36 }, 24, true, 2),
            _streak = new("Streak", "fx_streak", quad, 3072, false, 3),
            _card = new("Card", "fx_plate", quad, 96, true, 4),
            _bolt = new("Bolt", "fx_bolt", FxAssets.Grid(56), 128, true, 5),
        ];
        foreach (var b in _all) AddChild(b.Node);
        foreach (var b in (FxBatch[])[_puff, _card, _decal, _shield]) b.Material.SetShaderParameter("noise", FxAssets.Noise);
        for (int i = 0; i < _lights.Length; i++) AddChild(_lights[i].Node = new OmniLight3D { Visible = false, ShadowEnabled = false, OmniAttenuation = 1.3f, LightSpecular = 1.6f });
        _cs = new CraftFx[_n]; for (int i = 0; i < _n; i++) { var p = Pilots.Get(_sim.Craft[i].PilotId); _cs[i] = new() { Lowered = -9, Hit = -9, Perfect = -9, Cover = -9, CoverHit = -9, ScrapeUntil = -9, DripUntil = -9, Flame = Lin(p.Flame, 1), Paint = Lin(p.Paint, 1), Trim = Lin(p.Trim, 1) }; }
        FindMasts();
        SetMood(_sim.Course.Place);
    }

    /// <summary>Smoke and spray take their light from the place, since they are not lit by the scene.</summary>
    void SetMood(Place p)
    {
        (string lit, string shade, float haze) = p switch { Place.Works => ("#c3c9ae", "#4b5344", .0016f), Place.Sump => ("#e9e2cb", "#6f786c", .0012f), _ => ("#d8c3a0", "#5a5046", .0022f) };
        foreach (var b in _all) b.Material.SetShaderParameter("haze", haze);
        Color l = Lin(lit, 1), s = Lin(shade, 1);
        _puff.Material.SetShaderParameter("lit", new Vector3(l.R, l.G, l.B)); _puff.Material.SetShaderParameter("shade", new Vector3(s.R, s.G, s.B));
    }

    // ---------------------------------------------------------------- per craft memory
    struct CraftFx
    {
        public bool Up, Turbo; public float Raised, Lowered, Hit, Perfect, Cover, CoverHit, ScrapeUntil, ScrapeValue, ScrapeSide, DripUntil, Salute;
        public Vector3 HitDir, PerfectDir, CoverDir, Mast; public Color Flame, Paint, Trim;
    }
    readonly CraftFx[] _cs;

    // ---------------------------------------------------------------- small helpers
    static readonly StringName NowName = "now";
    float R() { _rs ^= _rs << 13; _rs ^= _rs >> 17; _rs ^= _rs << 5; return (_rs >> 8) / (float)(1 << 24); }
    float R(float a, float b) => a + (b - a) * R();
    Vector3 Dir() { float z = R(-1, 1), a = R(0, Mathf.Tau), r = Mathf.Sqrt(1 - z * z); return new(r * Mathf.Cos(a), z, r * Mathf.Sin(a)); }
    /// <summary>Scales a count by quality and rounds at random, so small rates stay right on average.</summary>
    int N(float n) { n *= _quality; int i = (int)n; return i + (R() < n - i ? 1 : 0); }
    static Color Lin(string hex, float energy) { var c = new Color(hex).SrgbToLinear(); return new(c.R * energy, c.G * energy, c.B * energy, 1); }
    static Color Mul(Color c, float k) => new(c.R * k, c.G * k, c.B * k, c.A);
    static Color A(Color c, float a) => new(c.R, c.G, c.B, a);
    static readonly Color Hot = new(2.5f, 1.55f, .42f), Bone = Lin("#d9cfbb", 1), Amber = Lin("#ffc68c", 1), Violet = new(.46f, .36f, 1.2f), Grey = new(.42f, .40f, .37f), Soot = new(.10f, .092f, .085f), Foam = new(.92f, .96f, .90f), Mist = new(.80f, .86f, .80f);

    /// <summary>Told when lightning should light the whole sky, 0 to 1. The scenery may listen; reduced flash is already applied.</summary>
    public static Action<float>? SkyFlash;
    /// <summary>A rocket went past this craft without touching it. The vector points from the rocket to the craft.</summary>
    public Action<int, Vector3>? NearMiss;
    float _lastFlash = -9;
    /// <summary>Strength allowed for a big flash now. Keeps the whole screen well under three flashes a second, and soft when asked.</summary>
    float Flash(Vector3 at, bool sky = false)
    {
        // Far away it is a spark on the horizon. It must neither be dimmed nor take the turn of a blast beside the player.
        if (!sky && !Near(at, 90)) return Settings.ReducedFlash ? .3f : 1;
        float gap = _sim.Time - _lastFlash;
        if (gap is >= 0 and < .02f) return Settings.ReducedFlash ? .3f : 1; // parts of one event
        if (gap is >= 0 and < 1f) return Settings.ReducedFlash ? .04f : .08f;
        _lastFlash = _sim.Time; return Settings.ReducedFlash ? .3f : 1;
    }

    /// <summary>For the parts of a big effect that stay to show what happened: bolts, fire and scorch light. Dimmer between flashes, and soft when asked.</summary>
    static float Lit(float fl) => Settings.ReducedFlash ? fl > .1f ? .4f : .08f : .12f + .88f * MathF.Min(1, fl);

    /// <summary>Share of the particles for the same. A second blast in the smoke of the first needs few.</summary>
    static float Few(float lit) => .3f + .7f * MathF.Min(1, lit * (Settings.ReducedFlash ? 1.6f : 1));

    // ground under the emitter, so particles land on the road or water
    Vector3 _gp, _gn = Vector3.Up; bool _water;
    void Ground(Craft c)
    {
        var f = _sim.Course.Routes[c.RouteId].At(c.S); _water = f.Kind == SurfaceKind.Water && _sim.Water != null;
        if (f.Kind == SurfaceKind.Gap) { _gp = new(0, -1e4f, 0); _gn = Vector3.Up; }
        else if (_water) { _gp = new(c.Pos.X, _sim.Water!.Height(c.Pos.X, c.Pos.Z, _sim.Time), c.Pos.Z); _gn = Vector3.Up; }
        else { _gp = f.Pos.G(); _gn = f.Up.G(); }
    }
    float GroundY(Vector3 p) => _gp.Y - ((p.X - _gp.X) * _gn.X + (p.Z - _gp.Z) * _gn.Z) / _gn.Y;

    /// <summary>Writes one particle. Layout is described in fx_common.gdshaderinc.</summary>
    void Emit(FxBatch b, Vector3 p, Vector3 v, float life, float size, float drag, float grav, Color c, float kind, float z, float w, float delay = 0)
    {
        float vh = Mathf.Sqrt(v.X * v.X + v.Z * v.Z), slope = vh > .1f ? -(v.X * _gn.X + v.Z * _gn.Z) / (_gn.Y * vh) : 0, t = _sim.Time + delay;
        var s = b.Next(t + life);
        s[0] = p.X; s[1] = p.Y; s[2] = p.Z; s[3] = t; s[4] = v.X; s[5] = v.Y; s[6] = v.Z; s[7] = life; s[8] = size; s[9] = drag; s[10] = grav; s[11] = GroundY(p) + .04f;
        s[12] = c.R; s[13] = c.G; s[14] = c.B; s[15] = c.A; s[16] = kind + R() * .998f; s[17] = slope; s[18] = z; s[19] = w;
    }
    void Spark(Vector3 p, Vector3 v, float life, float width, float stretch, Color c, float grav = 16, float drag = .8f) => Emit(_streak, p, v, life, width, drag, grav, c, 0, stretch, c.B > c.R ? 1 : 0);
    /// <summary>A steady line. length is measured along v; the line drifts by v.</summary>
    void Line(Vector3 p, Vector3 v, float length, float life, float width, Color c, int kind = 1) => Emit(_streak, p, v, life, width, 0, 0, c, kind, length / Mathf.Max(.1f, v.Length()), 0);
    void Drop(Vector3 p, Vector3 v, float life, float width, Color c) => Emit(_streak, p, v, life, width, .3f, 26, c, 2, .013f, 0);
    void Smoke(Vector3 p, Vector3 v, float life, float size, float grow, Color c, float heat = 0, float delay = 0, float lift = 1.5f) => Emit(_puff, p, v, life, size, 2.2f, -lift, c, 0, grow, heat, delay);
    void Fire(Vector3 p, Vector3 v, float life, float size, float grow, Color c, float delay = 0) => Emit(_puff, p, v, life, size, 2.6f, -4, c, 1, grow, 0, delay);
    /// <summary>mist: 0 is beads and sheets, 1 is fine haze.</summary>
    void Spray(Vector3 p, Vector3 v, float life, float size, float grow, Color c, float mist, float grav = 22) => Emit(_puff, p, v, life, size, .7f, grav, c, 2, grow, mist);
    void Shard(Vector3 p, Vector3 v, float life, float size, Color c, float heat) => Emit(_shard, p, v, life, size, .5f, 26, c, 0, 1, heat);

    // ---------------------------------------------------------------- cards, decals, lights
    struct Card { public int Craft; public Transform3D At; public float Size0, Size1, Birth, Life, Seed, W; public int Kind; public Color C; }
    readonly Card[] _cards = new Card[64], _decals = new Card[28]; int _cardN, _decalN;
    static void Push(Card[] list, ref int n, in Card c) { if (n < list.Length) list[n++] = c; else { int old = 0; for (int i = 1; i < n; i++) if (list[i].Birth < list[old].Birth) old = i; list[old] = c; } }
    /// <summary>Card kinds: 0 turbo hoop, 1 reflect dial, 2 rejoin scan, 6 flare, 7 halo, 8 sky sheet. craft &gt;= 0 rides that craft.</summary>
    void AddCard(int kind, int craft, Transform3D at, float s0, float s1, float life, Color c, float delay = 0, float px = 0)
        => Push(_cards, ref _cardN, new() { Kind = kind, Craft = craft, At = at, Size0 = s0, Size1 = s1, Birth = _sim.Time + delay, Life = life, C = c, Seed = R(), W = px });
    /// <summary>Decal kinds: 0 shock ring, 1 pool of light, 2 scorch.</summary>
    void AddDecal(int kind, Vector3 p, Vector3 up, float size, float life, Color c, float w = 1, float delay = 0)
        => Push(_decals, ref _decalN, new() { Kind = kind, Craft = -1, At = new(BasisUp(up), p), Size0 = size, Size1 = size, Birth = _sim.Time + delay, Life = life, C = c, Seed = R(), W = w });
    static Basis BasisUp(Vector3 up) { var x = up.Cross(Mathf.Abs(up.Z) > .9f ? Vector3.Right : Vector3.Forward).Normalized(); return new(x, up, x.Cross(up)); }
    static Basis Sized(Basis b, float s) => new(b.X * s, b.Y * s, b.Z * s);
    static Transform3D Off(float x, float y, float z) => new(Basis.Identity, new(x, y, z));
    /// <summary>Card facing along the craft instead of lying flat.</summary>
    static Transform3D Hoop(float z, float y = .2f) => new(new Basis(Vector3.Right, Vector3.Back, Vector3.Down), new(0, y, z));

    struct FxLight { public OmniLight3D Node; public int Craft; public Vector3 At; public float Birth, Life, Energy; }
    readonly FxLight[] _lights = new FxLight[6];
    void Light(int craft, Vector3 at, Color c, float energy, float range, float life)
    {
        int best = 0; float bv = float.MaxValue;
        for (int i = 0; i < _lights.Length; i++) { ref var q = ref _lights[i]; float left = q.Birth + q.Life - _sim.Time; if (left < bv) { bv = left; best = i; } }
        ref var l = ref _lights[best]; l.Craft = craft; l.At = at; l.Birth = _sim.Time; l.Life = life; l.Energy = energy;
        l.Node.LightColor = c; l.Node.OmniRange = range;
    }

    // ---------------------------------------------------------------- frame
    Transform3D Pose(int craft) => craft < 0 ? Transform3D.Identity : _race.Visuals[craft].Shown;
    static bool Dead(in Card c, float t) => t > c.Birth + c.Life;

    /// <summary>Called once per rendered frame, after the craft have been placed. alpha is the blend between the last two ticks.</summary>
    public void Present(float alpha, float dt)
    {
        _now = _sim.Time - Tuning.Dt * (1 - alpha);
        _quality = Settings.Quality switch { 0 => .45f, 1 => .75f, _ => 1f };
        _card.Clear(); _decal.Clear(); _bolt.Clear(); _shield.Clear(); _slug.Clear(); _hound.Clear();
        PresentRockets(alpha); PresentShields(); PresentStorm(); PresentVents(); PresentBolts();
        Cards(_cards, ref _cardN, _card, 1); Cards(_decals, ref _decalN, _decal, 0);
        for (int i = 0; i < _lights.Length; i++)
        {
            ref var l = ref _lights[i]; float k = (_now - l.Birth) / Mathf.Max(l.Life, .01f); bool on = k is >= 0 and < 1 && l.Energy > 0;
            if (l.Node.Visible != on) l.Node.Visible = on;
            if (!on) continue;
            l.Node.GlobalPosition = l.Craft >= 0 ? Pose(l.Craft) * l.At : l.At; l.Node.LightEnergy = l.Energy * (1 - k) * (1 - k);
        }
        foreach (var b in _all) { b.Flush(_now); if (b.Node.Visible) b.Material.SetShaderParameter(NowName, _now); }
    }
    void Cards(Card[] list, ref int n, FxBatch to, int card)
    {
        for (int i = n - 1; i >= 0; i--)
        {
            ref var c = ref list[i];
            if (Dead(c, _now)) { list[i] = list[--n]; continue; }
            float k = (_now - c.Birth) / c.Life; if (k < 0) continue;
            float s = Mathf.Lerp(c.Size0, c.Size1, 1 - (1 - k) * (1 - k));
            var t = c.Craft >= 0 ? Pose(c.Craft) * c.At : c.At;
            t.Basis = card == 1 ? Sized(t.Basis, s) : new(t.Basis.X * 2 * s, t.Basis.Y * 6, t.Basis.Z * 2 * s);
            to.Add(t, c.C, new(c.Kind, k, c.Seed, c.W));
        }
    }
    /// <summary>A halo for this frame only.</summary>
    void Halo(Vector3 p, float size, Color c, float px = 0) => _card.Add(new(Sized(Basis.Identity, size), p), c, new(7, 0, 0, px));
    void Pool(Vector3 p, Vector3 up, float size, Color c, float height)
    { var b = BasisUp(up); _decal.Add(new(new Basis(b.X * 2 * size, b.Y * 5, b.Z * 2 * size), p), c, new(1, 0, 0, height)); }

    /// <summary>Draws one invisible instance of every effect in front of a camera, so the driver has compiled them all before the race. Call after Present.</summary>
    public void Warm(Camera3D cam)
    {
        var at = cam.GlobalTransform * new Transform3D(Basis.Identity.Scaled(Vector3.One * .01f), new(0, 0, -6));
        foreach (var b in _all) { FxBatch.Write(b.Next(_now + .1f), at, new(0, 0, 0, 0), default); b.Flush(_now); b.Material.SetShaderParameter(NowName, _now); }
        foreach (ref var l in _lights.AsSpan()) { l.Node.Visible = true; l.Node.LightEnergy = .001f; l.Node.GlobalPosition = at.Origin; }
    }

    /// <summary>Skips emission nobody can see.</summary>
    bool Near(Vector3 p, float d = 420)
    {
        foreach (var pane in _race.Panes) if (pane.Craft.Pos.G().DistanceSquaredTo(p) < d * d) return true;
        return _race.Panes.Length == 0;
    }
}
