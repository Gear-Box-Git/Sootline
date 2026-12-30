using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Labels tied to things in the scene: names, grudge tags, rocket warnings, locks and the way to the next gate. Redrawn every frame.</summary>
public partial class HudWorld : Control
{
    readonly Hud _h; readonly string[] _tags; readonly Color[] _tagColours; readonly Rect2[] _placed = new Rect2[20]; int _placedCount;
    float _t, _perfectAge = 9, _blockedAge = 9; int _teach = 3, _shooter = -1, _passTo = -1;
    PlayerPane? _pane; float _toLocal = 1;
    Hud.Metrics M => _h.M;
    public HudWorld(Hud h)
    {
        _h = h; int n = h.Sim.Craft.Length; _tags = new string[n]; Array.Fill(_tags, ""); _tagColours = new Color[n];
        SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
    }
    public void SetTag(int i, string s, Color c) { _tags[i] = s; _tagColours[i] = c; }
    public void Perfect() { _perfectAge = 0; _teach = 0; }
    /// <summary>A block that came too early costs shield, so say what would have been better, a few times.</summary>
    public void Blocked() { _blockedAge = 0; if (_teach > 0) _teach--; }
    public void Clear() => _perfectAge = _blockedAge = 9;
    public void Present(float dt) { _t += dt; _perfectAge += dt; _blockedAge += dt; QueueRedraw(); }

    /// <summary>World point to HUD point. False when behind the camera.</summary>
    bool Project(Vector3 w, out Vector2 p)
    {
        var cam = _pane!.Camera; if (cam.IsPositionBehind(w)) { p = default; return false; }
        p = cam.UnprojectPosition(w) * _toLocal; return true;
    }
    Vector3 PosOf(int i) => _h.Race.Visuals[i].Shown.Origin;

    public override void _Draw()
    {
        _pane ??= GetParent()?.GetParent() as PlayerPane; if (_pane == null || _h.Race.Visuals.Length == 0) return;
        _toLocal = Size.X / Math.Max(1, _pane.View.Size.X); _placedCount = 0;
        if (_h.Me.State == CraftState.Eliminated || !_h.Sim.Started && _h.Sim.Clock < -3.2f) return;
        _passTo = _h.Me.Charged ? _h.Sim.PassTarget(_h.Me) : -1;
        DrawGate(); DrawDemoGate(); LayTags(); DrawNames(); if (_h.Me.Active) { DrawLocks(); DrawThreat(); } DrawPraise();
    }

    // ---------------------------------------------------------------- rivals
    void DrawNames()
    {
        if (!_h.Me.Active) return;
        foreach (var c in _h.Sim.Craft)
        {
            // Alongside, the name would cover the craft itself; let go of it.
            if (_tags[c.Index] != "" || c.Index == _shooter || c.Index == _passTo || !InView(c, 120, out var p, out float d)) continue; float a = Keep((120 - d) / 40, 0, 1) * Keep((d - 7) / 5, 0, 1); if (a > .02f) DrawName(c, p, a * .95f);
        }
    }
    bool InView(Craft c, float reach, out Vector2 p, out float d)
    {
        p = default; d = 0; if (c == _h.Me || c.State is CraftState.Eliminated or CraftState.Waiting) return false;
        var at = PosOf(c.Index); d = at.DistanceTo(PosOf(_h.Me.Index)); return d <= reach && Project(at + _h.Race.Visuals[c.Index].Shown.Basis.Y * 2.3f, out p) && p.X >= 0 && p.X <= Size.X && p.Y >= 0 && p.Y <= Size.Y;
    }
    struct Laid { public int I; public float D, A; public Vector2 P; public Rect2 R; }
    readonly Laid[] _laid = new Laid[16];
    /// <summary>
    /// Grudge tags. All find their place first, nearest craft first, so a stack reads from near to far. Then all pointers are drawn, then all plates: a pointer
    /// may pass behind a plate but never through its words.
    /// </summary>
    void LayTags()
    {
        int n = 0, size = Ui.Px(M.Tag);
        foreach (var c in _h.Sim.Craft)
        {
            if (_tags[c.Index] == "" || n == _laid.Length || !InView(c, 260, out var p, out float d)) continue; float a = Keep((260 - d) / 40, 0, 1); if (a <= .02f) continue;
            int k = n++; for (; k > 0 && _laid[k - 1].D > d; k--) _laid[k] = _laid[k - 1]; _laid[k] = new() { I = c.Index, D = d, A = a, P = p };
        }
        float tip = size * .62f, gap = size * .25f; int kept = 0;
        for (int k = 0; k < n; k++)
        {
            var t = _laid[k]; var sz = Ui.TagSize(_tags[t.I], size); int before = _placedCount;
            t.R = Place(new Rect2(Keep(t.P.X - sz.X * .5f, 6, Size.X - sz.X - 6), Mathf.Max(6, t.P.Y - gap - tip - sz.Y), sz));
            // Off the top there is only the pile itself to cover, so the furthest give way.
            if (t.R.Position.Y < 4 && before > 0 || Blocked(ref t.R, t.P.Y + sz.Y * .4f, true)) { _placedCount = before; continue; }
            _laid[kept++] = t;
        }
        for (int k = kept - 1; k >= 0; k--)
        {
            // It leaves its plate where no lower plate is in the way, if there is such a spot.
            ref var t = ref _laid[k]; float lo = t.R.Position.X + tip, hi = t.R.End.X - tip, x = Keep(t.P.X, lo, hi);
            for (int j = 0; j < k; j++) { ref var q = ref _laid[j].R; if (q.Position.Y < t.R.Position.Y || x < q.Position.X - tip || x > q.End.X + tip) continue; float l = q.Position.X - tip, r = q.End.X + tip; if (l >= lo && (r > hi || x - l < r - x)) x = l; else if (r <= hi) x = r; }
            float w = tip * (k == 0 ? .75f : .5f); Ui.Tri(this, new(x - w, t.R.End.Y - .5f), new(x + w, t.R.End.Y - .5f), new(t.P.X, Mathf.Max(t.R.End.Y + tip * .5f, t.P.Y - gap)), _tagColours[t.I] with { A = t.A });
        }
        for (int k = kept - 1; k >= 0; k--) { ref var t = ref _laid[k]; Ui.Tag(this, _tags[t.I], t.R.GetCenter(), size, _tagColours[t.I], Ui.On(_tagColours[t.I]), t.A); }
    }
    /// <summary>Clamp that settles for the middle when there is no room. Panes can be any shape, and Math.Clamp throws when they are too narrow.</summary>
    static float Keep(float v, float lo, float hi) => lo > hi ? (lo + hi) * .5f : v < lo ? lo : v > hi ? hi : v;
    Rect2 Place(Rect2 r)
    {
        for (int k = 0; k < 4; k++) { bool hit = false; for (int i = 0; i < _placedCount; i++) if (_placed[i].Grow(3).Intersects(r)) { r.Position = new(r.Position.X, _placed[i].Position.Y - r.Size.Y - 6); hit = true; } if (!hit) break; }
        if (_placedCount < _placed.Length) _placed[_placedCount++] = r; return r;
    }
    /// <summary>True when a label would lie on something that matters more. under moves it below that instead, if there is room above floor.</summary>
    bool Blocked(ref Rect2 r, float floor, bool under)
    {
        foreach (var b in _h.Busy) { if (!b.Grow(4).Intersects(r)) continue; if (!under || b.End.Y + 6 + r.Size.Y > floor) return true; r.Position = new(r.Position.X, b.End.Y + 6); }
        return false;
    }
    void DrawName(Craft c, Vector2 p, float a)
    {
        int size = Ui.Px(M.Name); string s = c.Salvage ? _salvage[c.Index] ??= _h.Names[c.Index] + ", salvage" : _h.Names[c.Index]; bool friend = c.Team >= 0 && c.Team == _h.Me.Team; float w = Ui.Width(Ui.Text, s, size), pip = size * .34f, gap = size * .3f;
        var r = Place(new Rect2(p.X - (w + pip + gap) * .5f, p.Y - size * 1.5f, w + pip + gap, size));
        // The pip wears the craft's paint, so the name teaches the colour. Team mates get a shield instead.
        var paint = c.Team >= 0 ? TeamPaint[c.Team & 3] : c.Player >= 0 && _h.Panes > 1 ? Ui.PlayerColour(c.Player) : _paint[c.Index] ??= new Color(Pilots.Get(c.PilotId).Paint).Lightened(.18f);
        // A stack three high is noise: the furthest names give way.
        if (p.Y - r.End.Y > size * 2.4f || r.Position.Y < Size.Y * (_h.Compact && _h.Me.Charged ? .37f : .26f)) { if (_placedCount > 0) _placedCount--; return; } if (Blocked(ref r, 0, false)) return;
        float cy = r.GetCenter().Y; if (friend) Ui.Icon(this, UiIcon.Shield, new(r.Position.X + pip * .4f, cy), size * .62f, Ui.Ally with { A = a }); else { Ui.Slant(this, r.Position.X - 2, cy - size * .38f, pip + 3, size * .76f, size * .2f, Ui.Ink with { A = a * .7f }); Ui.Slant(this, r.Position.X, cy - size * .3f, pip, size * .6f, size * .16f, paint with { A = a }); }
        Ui.Write(this, Ui.Text, s, new(r.Position.X + pip + gap, cy + Ui.Cap(Ui.Text, size) * .5f), size, Ui.Bone with { A = a });
    }
    readonly string?[] _salvage = new string?[20]; readonly Color?[] _paint = new Color?[20];
    static readonly Color[] TeamPaint = [new("ff6a47"), new("ffc68c"), new("8fb8e8"), new("cda3e0")];

    // ---------------------------------------------------------------- locks
    /// <summary>Half-width on screen of a craft-sized circle around a point.</summary>
    float ScreenRadius(Vector3 w, Vector2 p, float metres) => Project(w + _pane!.Camera.GlobalBasis.X * metres, out var q) ? p.DistanceTo(q) : 40;
    void DrawLocks()
    {
        var me = _h.Me;
        if (me.Charged)
        {
            int t = _passTo; if (t < 0 || !Project(PosOf(t), out var p)) return;
            float r = Keep(ScreenRadius(PosOf(t), p, 3.4f), 26, Size.Y * .2f), spin = Settings.ReducedFlash ? 0 : _t * 2.2f;
            for (int i = 0; i < 3; i++) DrawArc(p, r, spin + i * Mathf.Tau / 3, spin + i * Mathf.Tau / 3 + 1.35f, 18, Ui.Violet, M.Tag * .16f, true);
            return;
        }
        if (me.ShotCount == 0 || me.Shot(0) != PadKind.Hound || me.ShieldUp) return;
        int h = _h.Sim.HoundTarget(me); if (h < 0 || !Project(PosOf(h), out var c) || c.X < 0 || c.X > Size.X || c.Y < 0 || c.Y > Size.Y) return;
        // Four corners closing on the craft that the next Hound will follow.
        float half = Keep(ScreenRadius(PosOf(h), c, 3f), 18, Size.Y * .18f), len = half * .42f, lw = Mathf.Max(3, M.Tag * .11f); var col = Ui.RedText;
        for (int i = 0; i < 4; i++)
        {
            var s = new Vector2(i % 2 == 0 ? -1 : 1, i < 2 ? -1 : 1); var k = c + new Vector2(s.X * half, s.Y * half * .72f);
            DrawLine(k + new Vector2(0, 1.5f), k + new Vector2(-s.X * len, 1.5f), new Color(0, 0, 0, .35f), lw + 2); DrawLine(k, k - new Vector2(s.X * len, 0), col, lw); DrawLine(k - new Vector2(0, -s.Y * lw * .5f), k - new Vector2(0, s.Y * len * .72f), col, lw);
        }
    }

    // ---------------------------------------------------------------- rockets
    const float Lead = 1.6f;
    /// <summary>
    /// Teaches the perfect shield. A thick band around the craft is the last 0.2 s before impact. A thin ring closes from outside:
    /// when it touches the band, raise the shield and the rocket goes back.
    /// </summary>
    void DrawThreat()
    {
        var me = _h.Me; Rocket? r = null; _shooter = -1;
        foreach (var k in _h.Sim.Rockets) if (!k.Dead && k.Owner != me.Index && k.Impact[me.Index] < Lead && (r == null || k.Impact[me.Index] < r.Impact[me.Index])) r = k;
        if (r == null || !Project(PosOf(me.Index), out var c)) return;
        _shooter = r.Owner;
        float t = r.Impact[me.Index], a = Keep((Lead - t) / .2f, 0, 1), rin = Keep(ScreenRadius(PosOf(me.Index), c, 2.9f), Size.Y * .08f, Mathf.Min(Size.X, Size.Y) * .16f), band = rin * .2f, w = Mathf.Max(3, M.Tag * .13f);
        c.Y = Mathf.Min(c.Y, Size.Y - rin * 1.45f);
        bool now = t <= Tuning.PerfectWindow, can = me.ShieldTank > Tuning.ShieldMinRaise && !me.ShieldLocked, up = me.ShieldUp;
        // Radius falls linearly with time, so the approach speed is the same every time and can be learned.
        float ring = rin + band * (t / Tuning.PerfectWindow), far = rin + band * (Lead / Tuning.PerfectWindow); ring = Mathf.Min(ring, far);
        var hot = now && can ? Ui.White : Ui.Bone;
        if (can && !up)
        {
            DrawArc(c, rin + band * .5f, 0, Mathf.Tau, 72, new Color(0, 0, 0, .22f * a), band + 6, true);
            DrawArc(c, rin + band * .5f, 0, Mathf.Tau, 72, hot with { A = (now ? .95f : .34f) * a }, band, true);
        }
        if (!now) DrawArc(c, ring, 0, Mathf.Tau, 80, new Color(0, 0, 0, .3f * a), w + 4, true);
        // Red between two pale lines: it has to show on rust, smog and foam alike.
        if (!now) DrawArc(c, ring, 0, Mathf.Tau, 80, Ui.Bone with { A = a * .9f }, w * 2.1f, true);
        DrawArc(c, ring, 0, Mathf.Tau, 80, Ui.Red with { A = a }, w * 1.15f, true);

        // Where it comes from, seen from above: up is ahead, down is behind.
        var to = r.Pos - me.Pos; var dir = new Vector2(System.Numerics.Vector3.Dot(to, me.Right), -System.Numerics.Vector3.Dot(to, me.Fwd)); dir = dir.LengthSquared() > .01f ? dir.Normalized() : Vector2.Down;
        var tip = c + dir * (rin + band * 2.1f); float ah = M.Tag * .8f; var side = dir.Orthogonal();
        Ui.Tri(this, tip + dir * ah * 1.25f, tip + side * ah * .95f, tip - side * ah * .95f, Ui.Ink with { A = .5f * a }); Ui.Tri(this, tip + dir * ah, tip + side * ah * .72f, tip - side * ah * .72f, Ui.Red with { A = a });

        // Who fired. The leader goes to their craft if it is in view, otherwise to the arrow.
        int size = Ui.Px(M.Tag); string who = _h.Names[r.Owner]; var ts = Ui.TagSize(who, size); bool seen = Project(PosOf(r.Owner), out var op) && op.X > 0 && op.X < Size.X && op.Y > 0 && op.Y < Size.Y;
        var tag = seen ? new Vector2(Keep(op.X - ts.X * 1.3f, ts.X, Size.X - ts.X), Mathf.Max(ts.Y * 2, op.Y - ts.Y * 1.6f)) : new Vector2(tip.X - ts.X * .5f - ah * 1.9f, Keep(tip.Y, ts.Y * 2, _h.Safe.End.Y - ts.Y * (_h.PromptUp ? 2.3f : .5f)));
        Ui.Leader(this, new Rect2(tag - ts * .5f, ts), seen ? op : tip + dir * ah * .2f, Ui.Red with { A = a }, Mathf.Max(3, M.Tag * .11f)); Ui.Tag(this, who, tag, size, TagStyle.Red, a);

        // What to do about it.
        string act = up ? "" : !can ? "Shield is empty. Swerve" : now ? ShieldNow() : ShieldSoon(); if (act == "") return;
        var acts = Ui.TagSize(act, size); var am = new Vector2(Mathf.Min(c.X + rin * .8f + band * 2 + acts.X * .5f + size, Size.X - acts.X * .5f - 8), c.Y - rin * .75f);
        Ui.Leader(this, new Rect2(am - acts * .5f, acts), c + new Vector2(.84f, -.54f) * (rin + band * .5f), Ui.Bone with { A = a }, Mathf.Max(3, M.Tag * .1f)); Ui.Tag(this, act, am, size, now ? TagStyle.Bone : can ? TagStyle.Dark : TagStyle.Red, a);
    }
    string _now = "", _soon = ""; int _glyphs = -1;
    void Words() { if (_glyphs == PlayerInput.Version) return; _glyphs = PlayerInput.Version; string g = PlayerInput.Glyph(Math.Max(0, _h.Me.Player), Act.Shield); _now = _h.Panes > 1 ? "Shield now" : "Shield now to throw it back"; _soon = $"{g}: shield when it closes"; }
    string ShieldNow() { Words(); return _now; }
    string ShieldSoon() { Words(); return _soon; }
    void DrawPraise()
    {
        if (!Project(PosOf(_h.Me.Index), out var c)) return; int size = Ui.Px(M.Tag);
        if (_perfectAge < .9f)
        {
            float k = _perfectAge / .9f, r = Size.Y * (.13f + .16f * k); DrawArc(c, r, 0, Mathf.Tau, 80, Ui.White with { A = (1 - k) * .9f }, 10 * (1 - k) + 2, true);
            Praise("Perfect. Sent back", TagStyle.Bone, Mathf.Min(1, (1 - k) * 3));
        }
        else if (_blockedAge < 2 && _teach > 0) Praise("Blocked. Raise it later to throw it back", TagStyle.Dark, Mathf.Min(1, (2 - _blockedAge) * 3));
        void Praise(string s, TagStyle k, float a) { var z = Ui.TagSize(s, size); var r = new Rect2(c - new Vector2(0, Size.Y * .2f) - z * .5f, z); Blocked(ref r, 1e6f, true); Ui.Tag(this, s, r.GetCenter(), size, k, a); }
    }

    // ---------------------------------------------------------------- buoy gates
    void DrawGate()
    {
        var sim = _h.Sim; if (sim.Course.Gates.Length == 0 || _h.Me.Finished || !sim.Started) return;
        var g = sim.Course.Gates[_h.Me.NextGate % sim.Course.Gates.Length]; var f = sim.Course.Main.At(g.S);
        // Only a gate that is really next: not one behind the finish of an open course, nor the first buoy while still kilometres inland.
        float s = sim.Course.Routes[_h.Me.RouteId].ToMain(_h.Me.S), ahead = sim.Course.Main.Closed ? MathX.LoopDelta(s, g.S, sim.Course.LapLength) : g.S - s; if (ahead is < -20 or > 700) return;
        if (_gateAt != _h.Me.NextGate) { _gateAt = _h.Me.NextGate; _gatePos = (f.Pos + f.Right * g.Lat + f.Up * 3).G(); }
        Guide(_gatePos);
    }
    int _gateAt = -1; Vector3 _gatePos;
    /// <summary>Gate used by the developer demo, where the course has none.</summary>
    internal void DemoGate(Vector3 at) { _demoGate = at; }
    Vector3? _demoGate;
    void Guide(Vector3 at)
    {
        bool front = Project(at, out var p); float inset = _h.Compact ? 60 : 110; var box = new Rect2(inset, Size.Y * .22f, Size.X - inset * 2, Size.Y * .42f);
        if (front && box.Grow(inset * .5f).HasPoint(p)) return;
        // Off screen: a plate at the edge, level with the horizon, pointing the short way round.
        var local = _pane!.Camera.GlobalTransform.AffineInverse() * at; var dir = new Vector2(local.X, front ? -local.Y * .4f : 0).Normalized(); if (dir == Vector2.Zero) dir = Vector2.Right;
        float h = M.Tag * 1.7f, bob = Settings.ReducedFlash ? 0 : Mathf.Sin(_t * 6) * 5; var c = new Vector2(dir.X < 0 ? box.Position.X : box.End.X, Keep(front ? p.Y : Size.Y * .42f, box.Position.Y, box.End.Y)); int s = Math.Sign(dir.X); if (s == 0) s = 1;
        var r = new Rect2(c - new Vector2(h, h) * .5f, new(h, h)); Ui.Plate(this, r, Ui.PanelColor); Ui.Icon(this, UiIcon.Gate, c, h * .6f, Ui.Amber);
        float x = c.X + s * (h * .72f + bob * s); Ui.Tri(this, new(x + s * h * .42f, c.Y), new(x, c.Y - h * .42f), new(x, c.Y + h * .42f), Ui.Amber);
    }
    internal void DrawDemoGate() { if (_demoGate is { } g) Guide(g); }
}
