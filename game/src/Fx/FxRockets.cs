using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Rockets in flight, launches, explosions and shields.</summary>
public partial class FxDirector
{
    static readonly Color SlugGlow = new(3.4f, 2.1f, .8f), HoundGlow = new(3.6f, .42f, .16f), BackGlow = new(2.6f, 2.4f, 2.0f);
    static Color GlowOf(Rocket r) => r.Reflected ? BackGlow : r.Kind == PadKind.Slug ? SlugGlow : HoundGlow;
    /// <summary>Hounds weave around their true path and settle just before they arrive. Drawing only.</summary>
    static Vector3 Weave(Rocket r, float back)
    {
        // Both kinds leave from a rail beside the hull and slide onto their true path, so the one who fired sees them go.
        float t = r.Age - back; var rail = Vector3.Zero; if (!r.Reflected) { var fl = r.Vel.G().Normalized(); rail = (fl.Cross(Vector3.Up).Normalized() * (r.Id % 2 == 0 ? 2.7f : -2.7f) + Vector3.Up * .5f) * Mathf.Exp(-t * 3.2f) * Mathf.Clamp(r.TimeToTarget * 3, 0, 1); }
        if (r.Kind != PadKind.Hound) return rail;
        float a = Mathf.Min(t * 2.5f, 1) * Mathf.Clamp(r.TimeToTarget * 1.4f, 0, 1); var f = r.Vel.G().Normalized(); var s = f.Cross(Vector3.Up).Normalized();
        return (s * Mathf.Sin(t * 8.5f + r.Id * 2.1f) * 1.15f + s.Cross(f) * Mathf.Sin(t * 13f + r.Id) * .45f) * a + rail;
    }

    void PresentRockets(float alpha)
    {
        float back = Tuning.Dt * (1 - alpha);
        foreach (var r in _sim.Rockets)
        {
            var v = r.Vel.G(); var f = v.Normalized(); var p = r.Pos.G() - v * back + Weave(r, back);
            if (r.Kind == PadKind.Hound) f = (f + (Weave(r, back) - Weave(r, back + .03f)) * (12f / v.Length()) * 1.5f).Normalized();
            bool hound = r.Kind == PadKind.Hound; var g = GlowOf(r);
            var b = Sized(Basis.LookingAt(f, Mathf.Abs(f.Y) > .95f ? Vector3.Back : Vector3.Up) * new Basis(Vector3.Back, (r.Age - back) * (hound ? 9 : 3)), 1.15f);
            (hound ? _hound : _slug).Add(new(b, p), Colors.White, new(g.R * 1.3f, g.G * 1.3f, g.B * 1.3f, 1));
            Halo(p - f * (hound ? 1.2f : 1.7f), hound ? 1.7f : 1.3f, A(g, .8f), hound ? 7 : 5);
            var fr = _sim.Course.Routes[r.RouteId].At(r.S); float h = System.Numerics.Vector3.Dot(r.Pos - fr.Pos, fr.Up);
            if (fr.Kind == SurfaceKind.Road && h < 6) Pool(p - fr.Up.G() * h, fr.Up.G(), 7, A(g, .45f), Mathf.Max(h, .5f));
        }
    }

    /// <summary>Surface under each rocket when last seen, for the explosion after it has left the list.</summary>
    readonly (Vector3 p, Vector3 n, bool water)[] _rocketGround = new (Vector3, Vector3, bool)[32];
    void TickRockets()
    {
        foreach (var r in _sim.Rockets)
        {
            var p = r.Pos.G(); if (!Near(p, 600)) continue;
            var v = r.Vel.G(); var step = v * Tuning.Dt; var f = v.Normalized(); var g = GlowOf(r);
            var fr = _sim.Course.Routes[r.RouteId].At(r.S); _gp = fr.Pos.G(); _gn = fr.Up.G(); _rocketGround[r.Id & 31] = (_gp, _gn, fr.Kind == SurfaceKind.Water);
            if (r.Kind == PadKind.Slug)
            {
                // One ruled line, hot in the middle, with a thin haze.
                p += Weave(r, 0);
                Line(p - f * 1.6f, f * 12, step.Length() * 2.1f, .50f, .36f, A(Mul(g, .85f), .95f), 3);
                Line(p - f * 1.6f, f * 12, step.Length() * 2.1f, .22f, 1.0f, A(Mul(SlugGlow, .24f), .8f), 3);
                if (R() < .8f) Smoke(p - step * R() - f * 2, f * 8, .7f, .32f, 1.6f, A(Grey, .35f));
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    var q = p - step * (i * .5f) + Weave(r, i * .5f * Tuning.Dt) - f * 1.4f;
                    if (r.Reflected) Smoke(q, f * 10 + Dir() * 1.2f, .8f, .5f, 1.6f, A(Bone, .55f), 0);
                    else Smoke(q, f * 14 + Dir() * 1.6f, R(1.2f, 1.9f), R(.55f, .8f), 2.4f, A(Soot * .9f, .95f), .6f, 0, 2.5f);
                }
                Fire(p + Weave(r, 0) - f * 1.5f, f * v.Length() * .7f, .12f, .55f, .3f, r.Reflected ? new(1.2f, 1.3f, 1.5f) : new(1.4f, .7f, .5f));
                if (R() < .5f) Spark(p + Weave(r, 0) - f * 1.4f, v * .4f + Dir() * 7, .4f, .05f, .05f, Mul(g, .8f), 8);
            }
            // Near miss: the moment it passes someone close without touching.
            foreach (var c in _sim.Craft)
            {
                if (c.Index == r.Owner || !c.Active) continue;
                p = r.Pos.G(); var d = (c.Pos - r.Pos).G(); if (d.LengthSquared() > 81) continue;
                var rv = v - c.Vel.G(); float t = d.Dot(rv) / Mathf.Max(1, rv.LengthSquared());
                if (t > 0 || t <= -Tuning.Dt) continue;
                NearMiss?.Invoke(c.Index, (c.Pos - r.Pos).G());
                AddCard(0, -1, new(new Basis(f.Cross(Vector3.Up).Normalized(), f, f.Cross(Vector3.Up).Cross(f).Normalized()), p), .4f, 3.6f, .3f, A(Mul(g, .16f), .8f));
                for (int i = N(9); i > 0; i--) { var o = Dir() * R(.4f, 1.6f); Line(p + o + f * R(-6, 3), v * .55f, R(3, 7), .28f, .05f, A(Mul(Bone, .8f), .6f)); }
            }
        }
    }

    void OnFired(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); var f = c.Fwd.G(); var v = c.Vel.G(); float rail = e.C % 2 == 0 ? 2.5f : -2.5f; var p = c.Pos.G() + f * 3.6f + c.Right.G() * rail + c.Up.G() * .4f; bool slug = (PadKind)(int)e.Value == PadKind.Slug; var g = slug ? SlugGlow : HoundGlow;
        float fl = Flash(c.Pos.G());
        AddCard(6, c.Index, Off(rail, .5f, -3.6f), slug ? 1.7f : 1.3f, slug ? 2.8f : 2.0f, .16f, A(g, .75f * fl)); Light(c.Index, new(rail, 1, -5), Mul(g, .3f), 4 * fl, 14, .18f);
        AddDecal(1, p - _gn * c.Height, _gn, 6, .16f, A(g, (slug ? .3f : .12f) * fl));
        if (slug) { AddCard(0, c.Index, new Transform3D(Basis.Identity, new(rail, 0, 0)) * Hoop(-4.2f, .4f), .3f, 2.0f, .22f, A(Mul(g, .5f), .9f)); for (int i = N(14); i > 0; i--) Spark(p, v + f * R(10, 50) + Dir() * 7, R(.12f, .3f), .045f, .04f, Hot); }
        for (int i = N(slug ? 5 : 12); i > 0; i--) Smoke(p + Dir() * .3f, v * R(.75f, .97f) + Dir() * (slug ? 3 : 5), R(.4f, .9f), R(.5f, .8f), 1.8f, A(slug ? Grey : Soot * 1.8f, .7f), slug ? 0 : .8f);
    }

    /// <summary>Fireball, smoke, sparks, metal, scorch and a short light. big 1 is a rocket hit.</summary>
    void Explode(Vector3 p, Vector3 v, float big, bool sooty, float fl)
    {
        if (!Near(p, 900)) return;
        var warm = sooty ? new Color(3.2f, 1.1f, .4f) : new Color(3.4f, 2.0f, .9f);
        AddCard(6, -1, new(Basis.Identity, p + v * .03f), 3f * big, 5.5f * big, .14f, A(warm, .8f * fl)); Light(-1, p + Vector3.Up * 1.5f, new(1, .62f, .3f), 6 * fl * big, 24 + 8 * big, .4f);
        var q = p - _gn * (p - _gp).Dot(_gn); float lit = Lit(fl), few = Few(lit);
        if (!_water) { AddDecal(0, q, _gn, 9 * big, .5f, A(new(1.5f, .95f, .55f), .85f * lit)); AddDecal(2, q, _gn, 3.6f * big, 7, new(1, 1, 1, .9f)); }
        AddDecal(1, q, _gn, 13 * big, .35f, A(warm, .25f * fl), 2);
        for (int i = N(11 * big * few); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y) * .8f; Fire(p + d * R(.2f, 1.0f) * big, v * R(.6f, .85f) + d * R(5, 15) * big, R(.3f, .62f), R(.9f, 1.7f) * big, 1.1f, Mul(Colors.White, lit), R(0, .05f)); }
        for (int i = N((sooty ? 15 : 9) * big * few); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y); Smoke(p + d * big, v * R(.4f, .8f) + d * R(4, 11) * big + Vector3.Up * 2, R(1.0f, 2.1f), R(1.0f, 1.7f) * big, 1.9f, A(sooty ? Soot * 1.5f : Grey * .55f, .85f), 1.1f * lit, R(.05f, .16f), 3); }
        for (int i = N(52 * big * few); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y) * .9f; Spark(p + d * .5f, v * R(.45f, .9f) + d * R(12, 44) * Mathf.Sqrt(big), R(.3f, .95f), R(.05f, .085f), .055f, Mul(sooty ? new(3.6f, 1.5f, .5f) : Hot, .3f + .7f * lit)); }
        for (int i = N(11 * big); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y); Shard(p, v * R(.5f, .8f) + d * R(8, 24), R(.8f, 1.7f), R(.16f, .5f), new(.09f, .08f, .075f), R(.3f, 1)); }
    }
    /// <summary>Chips of a craft's own paint, primer and trim.</summary>
    void Flecks(int craft, Vector3 p, Vector3 v, float n)
    { ref var s = ref _cs[craft]; for (int i = N(n); i > 0; i--) { float w = R(); Shard(p, v * R(.5f, .9f) + Dir() * R(3, 12) + Vector3.Up * 4, R(.5f, 1.3f), R(.07f, .2f), w < .6f ? s.Paint : w < .8f ? s.Trim : new(.17f, .19f, .16f), 0); } }

    void OnRocketHit(in RaceEvent e)
    {
        var c = _sim.Craft[e.B]; Ground(c); var away = (c.Pos - _sim.Craft[e.A].Pos).G(); var side = away.LengthSquared() > 1 ? -away.Normalized() * 2 : Vector3.Zero;
        Explode(c.Pos.G() + side + Vector3.Up * .4f, c.Vel.G(), 1, true, Flash(c.Pos.G())); Flecks(e.B, c.Pos.G(), c.Vel.G(), 18);
        if (_water) Splash(c, .8f);
    }
    void OnExpired(in RaceEvent e)
    {
        var p = e.Pos.G(); int why = (int)e.Value; if (!Near(p, 600)) return;
        if (why == 2 && e.B >= 0) { var t = _sim.Craft[e.B]; Ground(t); Glance(p, t.Vel.G(), .5f); return; }
        (_gp, _gn, _water) = _rocketGround[e.C & 31];
        if (why == 1) Explode(p, Vector3.Zero, .6f, false, Flash(p) * .6f);
        else for (int i = N(8); i > 0; i--) { Smoke(p, Dir() * 4, R(.5f, 1), .6f, 1.8f, A(Grey, .6f), .4f); Spark(p, Dir() * 14, .35f, .05f, .05f, Hot); }
    }
    void Glance(Vector3 p, Vector3 v, float k)
    { for (int i = N(30 * k); i > 0; i--) Spark(p + Dir(), v * R(.6f, 1) + Dir() * R(6, 26), R(.2f, .5f), .05f, .05f, Mul(Bone, 3)); for (int i = N(8 * k); i > 0; i--) Smoke(p + Dir(), v * .8f + Dir() * 5, R(.4f, .8f), .8f, 1.6f, A(Grey, .6f), .5f); }

    // ---------------------------------------------------------------- shields
    /// <summary>Half-size of the bubble: wide enough for the outboard pod, low enough to keep the road in view.</summary>
    static readonly Vector3 Bubble = new(3.35f, 2.15f, 4.1f);
    Vector3 LocalDir(Craft c, Vector3 world) { var d = world - c.Pos.G(); if (d.LengthSquared() < .01f) d = c.Fwd.G(); d = d.Normalized(); return new(d.Dot(c.Right.G()), d.Dot(c.Up.G()), -d.Dot(c.Fwd.G())); }
    /// <summary>Point on the bubble toward a world position.</summary>
    Vector3 Skin(Craft c, Vector3 l) => c.Pos.G() + (c.Right.G() * l.X * Bubble.X + c.Up.G() * l.Y * Bubble.Y - c.Fwd.G() * l.Z * Bubble.Z) * .95f;

    void OnBlocked(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); ref var s = ref _cs[e.A]; s.Hit = _sim.Time; s.HitDir = LocalDir(c, e.B >= 0 ? _sim.Craft[e.B].Pos.G() : e.Pos.G()); s.HitDir.Y = Mathf.Max(s.HitDir.Y, .15f); s.HitDir = s.HitDir.Normalized();
        if (e.Value > .5f) return; // slams and waves only ring the wall
        var p = Skin(c, s.HitDir); var v = c.Vel.G(); float fl = Flash(c.Pos.G()); AddCard(6, e.A, new(Basis.Identity, Bubble * s.HitDir), 1.6f, 3.0f, .14f, A(Mul(Amber, 2.0f), .8f * fl)); Light(e.A, Vector3.Up * 2, new(1, .8f, .55f), 8 * fl, 18, .3f);
        for (int i = N(34); i > 0; i--) { var d = Dir(); d -= (c.Pos.G() - p).Normalized() * .6f; Spark(p, v * R(.7f, 1) + d * R(8, 26), R(.2f, .55f), .055f, .05f, Hot); }
        for (int i = N(9); i > 0; i--) { Fire(p + Dir() * .5f, v * .9f + Dir() * 7, R(.2f, .4f), R(.7f, 1.2f), 1, Colors.White); Smoke(p + Dir(), v * .8f + Dir() * 6, R(.6f, 1.2f), .9f, 1.7f, A(Grey * .6f, .7f), .7f, .05f); }
    }
    /// <summary>A perfect reflect is bone white, ruled and symmetrical where every other hit is orange and ragged.</summary>
    void OnReflected(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); ref var s = ref _cs[e.A]; s.Perfect = _sim.Time; s.PerfectDir = LocalDir(c, _sim.Craft[e.B].Pos.G()); s.Hit = _sim.Time; s.HitDir = s.PerfectDir;
        var p = Skin(c, s.PerfectDir); var v = c.Vel.G(); var to = (_sim.Craft[e.B].Pos.G() - c.Pos.G()).Normalized(); float fl = Flash(c.Pos.G()); var white = Mul(Bone, 2.6f);
        var x = to.Cross(Vector3.Up).Normalized(); var face = new Basis(x, to, x.Cross(to)); // hoops face the attacker, carried along with the craft
        var l = new Basis(c.Right.G(), c.Up.G(), -c.Fwd.G()).Transposed() * face; var at = Bubble * s.PerfectDir;
        AddCard(1, e.A, new(l, at), 1.4f, 5.2f, .55f, A(white, 1)); AddCard(1, e.A, new(l, at * 1.7f), .6f, 3.0f, .55f, A(white, .9f), .08f); AddCard(1, e.A, new(l, at * 2.6f), .4f, 1.9f, .5f, A(white, .8f), .16f);
        AddCard(6, e.A, new(Basis.Identity, at), 1.8f, 3.2f, .16f, A(white, .45f * fl)); Light(e.A, at * 1.3f + Vector3.Up * 2, new(1, .97f, .9f), 5 * fl, 22, .35f); AddDecal(0, c.Pos.G() - _gn * c.Height + v * .05f, _gn, 12, .45f, A(Mul(Bone, .8f), .7f));
        for (int i = N(40); i > 0; i--) { float a = i * Mathf.Tau / 40; var d = face.X * Mathf.Cos(a) + face.Z * Mathf.Sin(a); Line(p + d * 1.5f, v + d * 30 + to * 12, 2.6f, R(.25f, .4f), .07f, A(Mul(white, .9f), 1)); }
        for (int i = N(10); i > 0; i--) Line(p + Dir() * .7f, v * .3f + to * 120, R(6, 12), .22f, .09f, A(white, .9f));
    }
    void OnCovered(in RaceEvent e)
    {
        Craft g = _sim.Craft[e.A], c = _sim.Craft[e.B]; Ground(c); ref var s = ref _cs[e.B]; s.Cover = _sim.Time; s.CoverHit = _sim.Time; s.CoverDir = LocalDir(c, e.C >= 0 ? _sim.Craft[e.C].Pos.G() : e.Pos.G());
        _cs[e.A].Hit = _sim.Time; _cs[e.A].HitDir = LocalDir(g, c.Pos.G());
        var green = new Color(.45f, .95f, .5f); var p = Skin(c, s.CoverDir); var v = c.Vel.G();
        AddBolt(new() { Ca = e.A, Cb = e.B, A = new(0, 1.2f, 0), B = new(0, 1.2f, 0), Life = 1.1f, Width = .13f, Mode = 1, Core = 1, C = A(green, 1.6f), Bow = new(0, 1.8f, 0) });
        for (int i = N(26); i > 0; i--) Spark(p, v * R(.7f, 1) + Dir() * R(8, 24), R(.2f, .5f), .05f, .05f, Hot);
        for (int i = N(7); i > 0; i--) { Fire(p + Dir() * .5f, v * .9f + Dir() * 7, R(.2f, .4f), R(.7f, 1.1f), 1, Colors.White); Smoke(p, v * .8f + Dir() * 6, R(.6f, 1.1f), .9f, 1.6f, A(Grey * .6f, .7f), .6f, .05f); }
        AddCard(6, e.B, new(Basis.Identity, Bubble * s.CoverDir), 1.6f, 3f, .14f, A(Mul(Amber, 2f), .8f * Flash(c.Pos.G())));
    }

    void TickShields()
    {
        foreach (var c in _sim.Craft)
        {
            ref var s = ref _cs[c.Index]; if (c.ShieldUp == s.Up) continue;
            s.Up = c.ShieldUp;
            if (s.Up) { s.Raised = _sim.Time; s.Hit = -9; continue; }
            s.Lowered = _sim.Time; if (!Near(c.Pos.G()) || c.ShieldTank > 0) continue;
            // Ran dry: the wall falls as flakes.
            Ground(c); for (int i = N(26); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y); Line(Skin(c, d), c.Vel.G() * .96f + d * 3 + Vector3.Down * 3, .5f, R(.3f, .6f), .08f, A(Mul(Bone, 1.3f), .9f)); }
        }
    }
    void PresentShields()
    {
        foreach (var c in _sim.Craft)
        {
            ref var s = ref _cs[c.Index]; var t = Pose(c.Index); t.Basis = new(t.Basis.X * Bubble.X, t.Basis.Y * Bubble.Y, t.Basis.Z * Bubble.Z); t.Origin += Pose(c.Index).Basis.Y * .45f;
            float fade = s.Up ? 1 : 1 - (_now - s.Lowered) / .16f;
            if (fade > 0 && fade <= 1) _shield.Add(t, new(s.HitDir.X, s.HitDir.Y, s.HitDir.Z, 0), new(_now - s.Raised, fade, _now - s.Hit, c.ShieldTank / c.ShieldCapacity));
            float q = _now - s.Perfect; if (q is >= 0 and < .6f) _shield.Add(t, new(s.PerfectDir.X, s.PerfectDir.Y, s.PerfectDir.Z, 1), new(9, 1, q, 1));
            float w = _now - s.Cover; if (w is >= 0 and < 1.1f) _shield.Add(t, new(s.CoverDir.X, s.CoverDir.Y, s.CoverDir.Z, 2), new(9, Mathf.Min(1, (1.1f - w) * 2.5f), w, 1));
        }
    }
}
