using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Storm charge: warning, strike, aura, pass, grounding, burst, and far-off bolts.</summary>
public partial class FxDirector
{
    /// <summary>Tip of the coil mast in craft space: the model's Mast_Tip marker, or a sensible default.</summary>
    Vector3 MastTip(int craft) => _cs[craft].Mast;
    void FindMasts()
    {
        for (int i = 0; i < _n; i++)
        {
            _cs[i].Mast = new(0, 2.35f, .95f);
            if (_race.Visuals[i].FindChild("Mast_Tip", true, false) is not Node3D m) continue;
            var t = m.Transform; for (var p = m.GetParent(); p is Node3D q && q != _race.Visuals[i]; p = q.GetParent()) t = q.Transform * t;
            _cs[i].Mast = t.Origin;
        }
    }

    // ---------------------------------------------------------------- bolts
    /// <summary>Ends ride a craft when Ca/Cb >= 0: A and B are then craft-space, or world-axis offsets when Loose.</summary>
    struct Bolt { public int Ca, Cb; public Vector3 A, B, Bow; public bool LooseA, LooseB; public float Birth, Life, Width, Jitter, Taper, Core, Seed, Reveal, Rate; public int Mode; public Color C; }
    readonly Bolt[] _bolts = new Bolt[72]; int _boltN;
    void AddBolt(Bolt b, float delay = 0) { b.Birth = _sim.Time + delay; b.Seed = R(1, 90); if (_boltN < _bolts.Length) _bolts[_boltN++] = b; }
    Vector3 End(int craft, Vector3 p, bool loose) => craft < 0 ? p : loose ? Pose(craft).Origin + p : Pose(craft) * p;

    void PresentBolts()
    {
        for (int i = _boltN - 1; i >= 0; i--)
        {
            ref var b = ref _bolts[i]; float t = _now - b.Birth;
            if (t > b.Life) { _bolts[i] = _bolts[--_boltN]; continue; }
            if (t < 0) continue;
            float k = t / b.Life, e;
            if (b.Mode == 1) e = Mathf.Min(k * 8, 1) * Mathf.Min(1, (1 - k) * 3);
            else if (b.Reveal > 0) e = .35f + .65f * k; // leader feeling its way down
            else if (Settings.ReducedFlash) e = .5f * Mathf.Sin(Mathf.Min(1, k * 1.2f + .15f) * Mathf.Pi);
            else e = Mathf.Exp(-k * 4.2f) + .55f * Mathf.Exp(-Mathf.Pow((k - .36f) * 11, 2)); // stroke, then one softer return stroke
            float reveal = b.Reveal > 0 ? Mathf.Lerp(.05f, b.Reveal, k * k) : Mathf.Min(1, t * 30 + .2f);
            float seed = b.Seed + (b.Rate > 0 ? Mathf.Floor(t * b.Rate) * 3.17f : 0);
            WriteBolt(End(b.Ca, b.A, b.LooseA), End(b.Cb, b.B, b.LooseB), seed, b.Width, b.Jitter, reveal, b.Taper, b.Mode, b.Core * e, A(b.C, b.C.A * e), b.Bow);
        }
    }
    void WriteBolt(Vector3 a, Vector3 z, float seed, float width, float jitter, float reveal, float taper, int mode, float core, Color c, Vector3 bow = default)
    {
        var s = _bolt.Next();
        s[0] = a.X; s[1] = a.Y; s[2] = a.Z; s[3] = seed; s[4] = z.X; s[5] = z.Y; s[6] = z.Z; s[7] = width; s[8] = jitter; s[9] = reveal; s[10] = taper; s[11] = mode;
        s[12] = c.R; s[13] = c.G; s[14] = c.B; s[15] = c.A; s[16] = core; s[17] = bow.X; s[18] = bow.Y; s[19] = bow.Z;
    }

    // ---------------------------------------------------------------- events
    static readonly float[] StrokeWidth = [1.5f, 1.05f, .7f, .4f, .2f];
    readonly Vector3[] _joint = new Vector3[5];
    void OnStrikeWarn(in RaceEvent e)
    {
        // Thin strands hunt downward for as long as the warning lasts. No flash.
        for (int i = 0; i < 4; i++)
            AddBolt(new() { Ca = e.B, Cb = e.B, LooseA = true, A = SkyPoint(_sim.Craft[e.B], i * 1.7f - 2.5f), B = MastTip(e.B) + new Vector3(R(-2, 2), R(.5f, 3), 0), Life = Tuning.StrikeWarn, Width = .045f, Jitter = 6f, Taper = .5f, Core = .7f, Reveal = R(.72f, .96f), Rate = 5, C = A(Violet, .8f) });
    }
    static Vector3 SkyPoint(Craft c, float side) => c.Fwd.G() * 135 + c.Right.G() * side * 16 + Vector3.Up * 84;

    void OnStrike(in RaceEvent e)
    {
        var c = _sim.Craft[e.B]; Ground(c); var v = c.Vel.G(); float fl = Flash(c.Pos.G(), true), side = R() < .5f ? -1 : 1, life = Settings.ReducedFlash ? 1.1f : .75f, lit = Lit(fl); var tipW = TipOffset(c);
        // Big kinks are joints we choose; the shader adds the small ones. Branches leave from the joints.
        _joint[0] = SkyPoint(c, side * 1.6f);
        for (int i = 1; i < 4; i++) _joint[i] = _joint[0].Lerp(tipW, i / 4f + R(-.04f, .04f)) + c.Right.G() * R(8, 14) * side * (i % 2 == 0 ? 1 : -1) * (1.2f - i * .27f);
        _joint[4] = tipW;
        for (int i = 0; i < 4; i++) AddBolt(new() { Ca = e.B, Cb = e.B, LooseA = true, LooseB = i < 3, A = _joint[i], B = i < 3 ? _joint[i + 1] : MastTip(e.B), Life = life, Width = StrokeWidth[i], Taper = 1 - StrokeWidth[i + 1] / StrokeWidth[i], Jitter = 4.2f - i * 1.1f, Core = 2.6f * lit, C = A(Mul(Violet, 1.5f), lit) });
        for (int i = 0; i < 6; i++)
        {
            int j = 2 + i % 2; var d = (_joint[j] - _joint[j - 1]).Normalized() * R(4, 16) + c.Right.G() * R(10, 34) * (i % 4 < 2 ? 1 : -1) + Vector3.Up * R(-9, 3);
            AddBolt(new() { Ca = e.B, Cb = e.B, LooseA = true, LooseB = true, A = _joint[j], B = _joint[j] + d, Life = life * .8f, Width = StrokeWidth[j] * .6f, Jitter = 3.4f, Taper = 1, Core = 2 * lit, C = A(Mul(Violet, 1.2f), .9f * lit) });
        }
        HullArcs(e.B, 5, life, .06f, lit); SkyFlash?.Invoke(.8f * fl);
        AddCard(6, e.B, new(Basis.Identity, MastTip(e.B)), 2.4f, 4.2f, Settings.ReducedFlash ? .8f : .26f, A(new(1.5f, 1.45f, 2.6f), .8f * fl)); Light(e.B, MastTip(e.B) + Vector3.Up * 3, new(.80f, .80f, 1), 8 * fl, 70, Settings.ReducedFlash ? 1f : .6f);
        AddDecal(1, _gp, _gn, 22, .5f, A(new(.8f, .8f, 1.6f), .5f * fl), 6); AddDecal(0, _gp, _gn, 10, .5f, A(new(.9f, .9f, 1.8f), .8f * lit));
        for (int i = N(46 * Few(lit)); i > 0; i--) Spark(c.Pos.G() + tipW, v * R(.8f, .98f) + Dir() * R(4, 18), R(.3f, .9f), .03f, .05f, Mul(new(2.4f, 2.4f, 4.2f), .3f + .7f * lit), 20);
    }
    /// <summary>Arcs from the mast down onto the hull.</summary>
    void HullArcs(int craft, int n, float life, float width, float lit = 1)
    { for (int i = 0; i < n; i++) AddBolt(new() { Ca = craft, Cb = craft, A = MastTip(craft), B = HullPoint(i), Life = life * R(.7f, 1), Width = width, Jitter = .38f, Taper = .4f, Core = 2 * lit, Rate = 5, C = A(Mul(Violet, 1.3f), lit) }); }
    static readonly Vector3[] Hull = [new(-1.9f, .5f, 2.0f), new(1.8f, .5f, 2.0f), new(-2.6f, .0f, .6f), new(.3f, .6f, -2.2f), new(2.3f, .1f, -.4f), new(0, 1.0f, 2.7f), new(-1.2f, .2f, -2.4f), new(1.2f, .7f, .8f)];
    static Vector3 HullPoint(int i) => Hull[(i % Hull.Length + Hull.Length) % Hull.Length];

    void OnPassed(in RaceEvent e)
    {
        var a = _sim.Craft[e.A]; var b = _sim.Craft[e.B]; Ground(b); float fl = Flash(b.Pos.G()), lit = Lit(fl); var mid = ((a.Pos + b.Pos) * .5f).G() + Vector3.Up * 2.4f; var col = A(Mul(Violet, 1.5f), lit);
        for (int i = 0; i < 4; i++) AddBolt(new() { Ca = e.A, Cb = e.B, A = MastTip(e.A), B = MastTip(e.B), Life = .62f - i * .07f, Width = i == 0 ? .26f : .08f, Jitter = i == 0 ? .7f : 1.5f, Core = 2.4f, Rate = i == 0 ? 0 : 6, C = col, Bow = new(R(-1, 1) * i, i * .7f, 0) });
        // Loose ends thrown off both masts.
        for (int i = 0; i < 6; i++) { int c = i % 2 == 0 ? e.A : e.B; AddBolt(new() { Ca = c, Cb = c, A = MastTip(c), B = MastTip(c) + new Vector3(R(-3.4f, 3.4f), R(-1.2f, 3.2f), R(-2, 2)), Life = .45f, Width = .07f, Jitter = .6f, Taper = 1, Core = 2.2f, C = col }); }
        AddCard(6, e.B, new(Basis.Identity, MastTip(e.B)), 1.8f, 3.4f, .26f, A(new(1.5f, 1.45f, 2.6f), .8f * fl)); AddCard(6, e.A, new(Basis.Identity, MastTip(e.A)), 1.0f, 1.8f, .18f, A(new(1.3f, 1.25f, 2.3f), .7f * fl)); Light(-1, mid, new(.8f, .8f, 1), 6 * fl, 36, .45f);
        AddDecal(1, _gp, _gn, 14, .4f, A(new(.8f, .8f, 1.6f), .5f * fl), 4);
        for (int i = N(34); i > 0; i--) { var p = Tip(a).Lerp(Tip(b), R()); Spark(p, b.Vel.G() * R(.8f, 1) + Dir() * R(4, 18), R(.25f, .8f), .03f, .04f, new(2.2f, 2.2f, 4), 20); }
    }
    Vector3 Tip(Craft c) => c.Pos.G() + TipOffset(c);
    Vector3 TipOffset(Craft c) { var m = MastTip(c.Index); return c.Right.G() * m.X + c.Up.G() * m.Y - c.Fwd.G() * m.Z; }

    void OnGrounded(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); float fl = Flash(c.Pos.G()) * .7f; var v = c.Vel.G();
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.Tau / 9 + R(-.2f, .2f), r = R(5, 9); var foot = new Vector3(Mathf.Cos(a) * r, -c.Height + .1f, Mathf.Sin(a) * r);
            AddBolt(new() { Ca = e.A, Cb = e.A, A = i < 3 ? MastTip(e.A) : new(foot.X * .2f, 0, foot.Z * .25f), B = foot, Life = .5f, Width = .09f, Jitter = .7f, Taper = .7f, Core = 2, Rate = 5, C = A(Mul(Violet, 1.4f), 1) });
        }
        AddDecal(0, _gp, _gn, 13, .55f, A(new(1.1f, 1.1f, 2.4f), Lit(fl))); AddDecal(1, _gp, _gn, 14, .5f, A(new(1, 1, 2.1f), .8f * fl), 1.5f); Light(e.A, Vector3.Up, new(.8f, .82f, 1), 14 * fl, 26, .4f);
        for (int i = N(30); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y) * .4f; Spark(_gp + (c.Pos.G() - _gp) * .9f + d, v * R(.5f, .9f) + d * R(8, 26), R(.3f, .7f), .045f, .05f, new(2.2f, 2.3f, 4), 20); }
    }
    void OnBurst(in RaceEvent e)
    {
        var c = _sim.Craft[e.B]; Ground(c); var p = c.Pos.G() + c.Up.G() * 1.4f; var v = c.Vel.G(); float fl = Flash(c.Pos.G()), lit = Lit(fl);
        Explode(p, v, .55f, true, fl * .5f); Flecks(e.B, p, v, 14); HullArcs(e.B, 8, 1.4f, .06f, lit);
        for (int i = 0; i < 12; i++) { var d = Dir(); d.Y = Mathf.Abs(d.Y); AddBolt(new() { Ca = e.B, Cb = e.B, A = new(0, 1, 0), B = d * R(7, 13), Life = .6f, Width = .15f, Jitter = 1.1f, Taper = 1, Core = 2.4f * lit, C = A(Mul(Violet, 1.6f), lit) }); }
        AddCard(6, e.B, Off(0, 1.4f, 0), 3.4f, 6, Settings.ReducedFlash ? .9f : .3f, A(new(2.2f, 2, 3.6f), fl)); Light(e.B, Vector3.Up * 3, new(.82f, .8f, 1), 10 * fl, 50, .55f); AddDecal(0, _gp, _gn, 17, .7f, A(new(1.2f, 1.1f, 2.6f), lit));
        for (int i = N(60 * Few(lit)); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y); Spark(p, v * R(.6f, .95f) + d * R(10, 40), R(.4f, 1.1f), .06f, .06f, Mul(new(2.4f, 2.2f, 4.4f), .3f + .7f * lit), 18); }
    }

    // ---------------------------------------------------------------- steady states
    void PresentStorm()
    {
        if (!_sim.Course.HasStorm) return;
        var (target, left) = _sim.PendingStrike;
        if (target >= 0)
        {
            // The mast lights up from nothing over the whole warning: a swelling glow and short feelers reaching up.
            float k = 1 - Mathf.Clamp(left / Tuning.StrikeWarn, 0, 1); var t = Pose(target); var tip = t * MastTip(target);
            float mine = _race.InPane(_sim.Craft[target]) ? .55f : 1; Halo(tip, (.4f + 1.8f * k * k) * mine, A(new(1.5f, 1.45f, 2.9f), (.35f + .9f * k) * mine), 6 + 12 * k * mine);
            Pool(_sim.Craft[target].Pos.G() - t.Basis.Y * _sim.Craft[target].Height, t.Basis.Y, 4 + 7 * k, A(new(.8f, .8f, 1.7f), .7f * k), 4);
            for (int i = 0; i < 4; i++) { float s = Mathf.Floor(_now * 6 + i * .25f) * 2.3f + i * 13; WriteBolt(tip, tip + new Vector3(Mathf.Sin(s * 3.1f) * 1.4f, .8f + 2.6f * k, Mathf.Cos(s * 5.3f) * 1.4f) * (.3f + k), s, .035f, .3f, 1, 1, 0, .6f + k, A(Violet, .5f + .6f * k)); }
        }
        foreach (var c in _sim.Craft)
        {
            if (!c.Charged) continue;
            float k = 1 - Mathf.Clamp(c.ChargeLeft / Tuning.ChargeTime, 0, 1), hot = .35f + .65f * k * k; var t = Pose(c.Index); var tip = t * MastTip(c.Index);
            // Breathing speeds up toward the end but stays a swell, never a strobe.
            float breathe = 1 + (Settings.ReducedFlash ? .04f : .16f) * Mathf.Sin(_now * Mathf.Tau * Mathf.Lerp(.7f, 1.9f, k));
            // The driver looks past their own mast for nine seconds, so their ball stays small. Arcs and the light on the road carry the danger.
            float mine = _race.InPane(c) ? .42f : 1; Halo(tip, (1.0f + 1.35f * hot) * breathe * mine, A(new(1.25f, 1.2f, 2.7f), (.55f + .7f * hot) * (_race.InPane(c) ? .55f : 1)), _race.InPane(c) ? 4 : 9);
            Pool(c.Pos.G() - t.Basis.Y * c.Height, t.Basis.Y, 7 + 5 * hot, A(new(.75f, .75f, 1.7f), (.3f + .6f * hot) * breathe), 4);
            int arcs = 3 + (int)(6 * hot);
            for (int i = 0; i < arcs; i++)
            {
                // Each arc holds a shape for a moment and fades across to the next, out of step with the others.
                float rate = 3.5f + i % 3 * .7f, ph = _now * rate + i * .37f, fl = ph - Mathf.Floor(ph), s = Mathf.Floor(ph) * 7.7f + i * 31; int h = (int)(Mathf.Floor(ph) * 3 + i * 5);
                WriteBolt(tip, t * HullPoint(h), s, .035f + .035f * hot, .34f + .3f * hot, 1, .4f, 0, 1.6f, A(Mul(Violet, 1.2f), Mathf.Sin(fl * Mathf.Pi) * (.6f + .6f * hot)));
            }
            if (c.ChargeLeft < 3) for (int i = 0; i < 4; i++)
                { float ph = _now * 3 + i * .25f, fl = ph - Mathf.Floor(ph), s = Mathf.Floor(ph) * 5.1f + i * 17; WriteBolt(t * HullPoint(i * 3), t * new Vector3(Mathf.Sin(s) * 5, -c.Height, Mathf.Cos(s * 1.7f) * 4.5f), s, .05f, .5f, 1, .6f, 0, 1.6f, A(Mul(Violet, 1.3f), Mathf.Sin(fl * Mathf.Pi))); }
        }
    }

    float _skyWait = 3;
    void TickStorm()
    {
        if (!_sim.Course.HasStorm) return;
        foreach (var c in _sim.Craft)
        {
            if (!c.Charged || !Near(c.Pos.G())) continue;
            float k = 1 - c.ChargeLeft / Tuning.ChargeTime; if (R() > .12f + .5f * k) continue;
            Ground(c); Spark(Tip(c), c.Vel.G() * .92f + Dir() * R(3, 10), R(.25f, .6f), .04f, .04f, new(1.8f, 1.8f, 3.4f), 18);
        }
        _skyWait -= Tuning.Dt; if (_skyWait > 0 || _race.Panes.Length == 0) return;
        _skyWait = R(5, 11);
        var me = _race.Panes[(int)(R() * _race.Panes.Length) % _race.Panes.Length].Craft; if (_sim.Course.Routes[me.RouteId].At(me.S).Zone != Place.Works) return;
        SkyBolt(me);
    }
    void SkyBolt(Craft me)
    {
        if (_sim.Time - _lastFlash > .6f) SkyFlash?.Invoke(Settings.ReducedFlash ? .08f : .3f);
        // Far behind the pylons, off to one side: weather, not a threat.
        float a = R(.22f, .75f) * (R() < .5f ? -1 : 1), d = R(480, 760); var f = new Vector3(me.Fwd.X, 0, me.Fwd.Z).Normalized().Rotated(Vector3.Up, a); var foot = me.Pos.G() + f * d; foot.Y -= 30; var side = f.Cross(Vector3.Up);
        var top = foot + Vector3.Up * R(260, 330) + side * R(-70, 70); var mid = foot.Lerp(top, .5f) + side * R(-30, 30); float life = Settings.ReducedFlash ? 1.4f : .8f, w = R(1.0f, 1.7f); var c = A(new(.55f, .55f, 1.0f), Settings.ReducedFlash ? .5f : 1);
        AddBolt(new() { Ca = -1, Cb = -1, A = top, B = mid, Life = life, Width = w, Jitter = 13, Core = 1.5f, C = c }); AddBolt(new() { Ca = -1, Cb = -1, A = mid, B = foot, Life = life, Width = w * .8f, Jitter = 11, Core = 1.5f, C = c });
        for (int i = 0; i < 3; i++) { var s = i == 0 ? mid : mid.Lerp(top, R(.2f, .8f)); AddBolt(new() { Ca = -1, Cb = -1, A = i == 0 ? mid : top, B = i == 0 ? mid + side * R(-80, 80) + Vector3.Down * R(20, 80) : s + side * R(-90, 90), Life = life * .8f, Width = w * .4f, Jitter = 9, Taper = 1, Core = 1, C = c }); }
        AddCard(8, -1, new(Basis.Identity, top), 230, 260, life, A(new(.5f, .52f, .75f), Settings.ReducedFlash ? .25f : .7f));
    }
}
